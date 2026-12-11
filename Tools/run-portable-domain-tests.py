#!/usr/bin/env python3
"""Compile engine-free asmdefs and run an explicit subset of existing NUnit tests.

No Unity stubs, source rewrites, or generated files in the Unity checkout.
This supplements, never substitutes for, the Unity/platform acceptance gates.
"""

import argparse
import hashlib
import json
import os
from pathlib import Path
import signal
import subprocess
import tempfile
import xml.etree.ElementTree as ET


ROOT = Path(__file__).resolve().parents[1]
TEST_BLOCKERS = (
    "UnityEngine", "UnityEditor", "PCShopEmpire3D.Presentation",
    "PCShopEmpire3D.World", "UnityTest", "partial class",
)


def project(path, name, sources, references, test=False):
    xml = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
    props = ET.SubElement(xml, "PropertyGroup")
    for key, value in {
        "TargetFramework": "net10.0", "AssemblyName": name,
        "EnableDefaultCompileItems": "false", "ImplicitUsings": "disable",
        "Nullable": "disable", "LangVersion": "9.0",
        "GenerateAssemblyInfo": "false", "IsPackable": "false",
        "DisableTransitiveProjectReferences": "true",
        "IsTestProject": str(test).lower(),
    }.items():
        ET.SubElement(props, key).text = value
    items = ET.SubElement(xml, "ItemGroup")
    for source in sources:
        ET.SubElement(items, "Compile", Include=str(source))
    for reference in references:
        ET.SubElement(items, "ProjectReference", Include=str(reference))
    if test:
        for package, version in (
            ("Microsoft.NET.Test.Sdk", "17.11.1"),
            ("NUnit", "3.14.0"), ("NUnit3TestAdapter", "4.6.0"),
        ):
            ET.SubElement(items, "PackageReference", Include=package, Version=version)
    path.parent.mkdir(parents=True, exist_ok=True)
    ET.ElementTree(xml).write(path, encoding="utf-8", xml_declaration=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path,
                        help="New output directory outside the Unity checkout")
    args = parser.parse_args()
    if args.output:
        output = args.output.resolve()
        if output == ROOT or ROOT in output.parents:
            parser.error("Output must be outside the Unity checkout")
        output.mkdir(parents=True, exist_ok=False)
    else:
        temp_root = Path(tempfile.gettempdir()).resolve()
        if temp_root == ROOT or ROOT in temp_root.parents:
            parser.error("Temporary directory must be outside the Unity checkout")
        output = Path(tempfile.mkdtemp(prefix="pse-portable-domain-"))
    print(f"PORTABLE_DOMAIN_OUTPUT={output}", flush=True)
    manifest_path = ROOT / "Tools/portable-domain-tests.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))

    definitions = {}
    sources = []
    for asmdef in sorted((ROOT / "Assets/Scripts").rglob("*.asmdef")):
        definition = json.loads(asmdef.read_text(encoding="utf-8"))
        if definition.get("noEngineReferences") is True:
            definitions[definition["name"]] = (asmdef, definition)
    if sorted(definitions) != sorted(manifest["assemblies"]):
        raise RuntimeError("Domain assembly set changed; review portable manifest")
    projects = {name: output / name / f"{name}.csproj" for name in definitions}
    for name, (asmdef, definition) in definitions.items():
        unknown = set(definition["references"]) - definitions.keys()
        if unknown:
            raise RuntimeError(f"{name} requires unsupported assemblies: {unknown}")
        files = sorted(asmdef.parent.rglob("*.cs"))
        sources.extend([asmdef, *files])
        project(projects[name], name, files,
                [projects[ref] for ref in definition["references"]])

    selected = [ROOT / path for path in manifest["test_files"]]
    if not selected or len(selected) != len(set(selected)):
        raise RuntimeError("Empty or duplicate portable test selection")
    for source in selected:
        if not source.is_file() or ROOT not in source.resolve().parents:
            raise RuntimeError(f"Invalid portable test path: {source}")
        blockers = [term for term in TEST_BLOCKERS
                    if term in source.read_text(encoding="utf-8")]
        if blockers:
            raise RuntimeError(f"Portable fixture gained unsupported dependency: {source}: {blockers}")
    excluded = {str(p.relative_to(ROOT)): "Outside explicit portable fixture allowlist"
                for p in sorted((ROOT / "Assets/Tests/EditMode").rglob("*.cs"))
                if p not in selected}
    sources.extend([*selected, manifest_path, Path(__file__).resolve()])
    test_project = output / "Tests" / "PortableTests.csproj"
    project(test_project, "PCShopEmpire3D.EditModeTests", selected,
            list(projects.values()), test=True)
    receipt = {
        "source_commit": subprocess.check_output(
            ["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip(),
        "source_status": subprocess.check_output(
            ["git", "status", "--porcelain"], cwd=ROOT, text=True).splitlines(),
        "assemblies": sorted(definitions),
        "included_tests": [str(p.relative_to(ROOT)) for p in selected],
        "excluded_tests": excluded,
        "source_sha256": {str(p.relative_to(ROOT)): hashlib.sha256(
            p.read_bytes()).hexdigest() for p in sources},
        "scope": "Portable domain subset; NOT Unity EditMode/PlayMode or platform QA",
    }
    (output / "source-receipt.json").write_text(
        json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
    print(f"assemblies={len(definitions)} test_files={len(selected)} "
          f"excluded_test_files={len(excluded)}", flush=True)
    env = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1",
               DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER="1")
    command = ["dotnet", "test", str(test_project), "--configuration", "Release",
               "--results-directory", str(output / "results"),
               "--logger", "trx;LogFileName=portable-domain.trx",
               "--disable-build-servers", "-m:2", "-p:UseSharedCompilation=false"]
    process = subprocess.Popen(command, cwd=output, env=env,
                               start_new_session=(os.name == "posix"))
    try:
        code = process.wait(timeout=300)
    except subprocess.TimeoutExpired:
        # Kill only this invocation's process tree, including compiler/test workers.
        if os.name == "posix":
            try:
                os.killpg(process.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        else:
            subprocess.run(["taskkill", "/PID", str(process.pid), "/T", "/F"],
                           timeout=15, check=False)
        process.wait(timeout=15)
        raise SystemExit("PORTABLE_DOMAIN_FAILED: five-minute deadline exceeded")
    if code:
        raise SystemExit(code)
    tree = ET.parse(output / "results/portable-domain.trx")
    counters = tree.find(".//{*}Counters")
    if counters is None:
        raise SystemExit("PORTABLE_DOMAIN_FAILED: missing test counters")
    counts = counters.attrib
    total, passed = int(counts["total"]), int(counts["passed"])
    if total < manifest["minimum_test_count"] or total != passed:
        raise SystemExit(f"PORTABLE_DOMAIN_FAILED: {counts}")
    changed = [path for path, digest in receipt["source_sha256"].items()
               if hashlib.sha256((ROOT / path).read_bytes()).hexdigest() != digest]
    if changed:
        raise SystemExit(f"PORTABLE_DOMAIN_FAILED: source changed during run: {changed}")
    print(f"PORTABLE_DOMAIN_OK passed={passed} total={total} "
          f"assemblies={len(definitions)}", flush=True)


if __name__ == "__main__":
    main()
