#!/usr/bin/env python3
"""Preserve changed game source and Git history in a verified private release."""
import argparse
import collections
import datetime
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tarfile
import tempfile
import xml.etree.ElementTree as ET
import zipfile

GAME = Path(__file__).resolve().parents[1]
PRIVATE_REPO = "cixanla/PC-Shop-Empire-3D-Backup"
SUPPORT = Path.home() / "Library/Application Support/PCShopEmpire3D/Recovery"
SOURCE_AREAS = {"Assets", "Docs", "Packages", "ProjectSettings", "SourceAssets", "Tools",
                "LegacyReference", ".agents", ".github"}
TRANSIENT = re.compile(r"Assets/InitTestScene[0-9a-f-]{36}\.unity(?:\.meta)?$")
SENSITIVE = {".env", "auth.json", ".npmrc", ".pypirc"}
SECRET_EXT = {".key", ".agekey", ".pem", ".p12", ".pfx", ".ulf", ".mobileprovision"}


def run(*arguments, **kwargs):
    return subprocess.run(arguments, check=True, timeout=600, **kwargs)


def output(*arguments):
    return run(*arguments, stdout=subprocess.PIPE).stdout


def sha(path):
    digest = hashlib.sha256()
    with path.open("rb") as source:
        for chunk in iter(lambda: source.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def git(*args):
    return output("git", "-C", GAME, *args)


def verify_destination(gh):
    info = json.loads(output(gh, "api", "repos/" + PRIVATE_REPO))
    if not info["private"] or info["full_name"] != PRIVATE_REPO or info["archived"]:
        raise RuntimeError("Özel kurtarma deposunun kimliği doğrulanamadı.")
    members = json.loads(output(gh, "api", "repos/" + PRIVATE_REPO + "/collaborators?per_page=100"))
    if {member["login"] for member in members} != {info["owner"]["login"]}:
        raise RuntimeError("Özel kurtarma deposunun erişim listesi değişti.")


def manifest(proposal):
    tracked = git("ls-files", "-z").decode().split("\0")
    untracked = git("ls-files", "--others", "--exclude-standard", "-z").decode().split("\0")
    paths = {p for p in tracked if p}
    for path in filter(None, untracked):
        file = Path(path)
        if (file.parts[0] in SOURCE_AREAS and "__pycache__" not in file.parts
                and file.suffix != ".pyc" and not TRANSIENT.fullmatch(path)):
            paths.add(path)
    files = {}
    for path in sorted(paths):
        file = GAME / path
        if file.name in SENSITIVE or file.name.startswith(".env.") or file.suffix.lower() in SECRET_EXT:
            raise RuntimeError("Kaynak listesinde özel anahtar veya kimlik dosyası var.")
        if file.is_symlink():
            raise RuntimeError("Kaynakta sembolik bağlantı için açık bir paketleme kuralı gerekiyor.")
        files[path] = sha(file) if file.is_file() else None
    return {"head": git("rev-parse", "HEAD").decode().strip(),
            "branch": git("branch", "--show-current").decode().strip(),
            "refs": git("for-each-ref", "--format=%(objectname) %(refname)", "refs/heads", "refs/tags").decode().splitlines(),
            "index": hashlib.sha256(git("diff", "--cached", "--binary", "--full-index")).hexdigest(),
            "files": files, "proposal": sha(proposal) if proposal else None}


def private_release(gh, tag, title):
    listing = output(gh, "release", "list", "-R", PRIVATE_REPO, "--limit", "100", "--json", "tagName")
    if tag not in {r["tagName"] for r in json.loads(listing)}:
        run(gh, "release", "create", tag, "-R", PRIVATE_REPO, "--title", title, "--latest=false",
            "--notes", "Özel kurtarma kopyası. Kaynak eşliği paket içindeki SHA-256 dökümüyle doğrulanabilir.")


def store_and_read_back(gh, tag, asset, directory):
    verify_destination(gh)
    data = json.loads(output(gh, "release", "view", tag, "-R", PRIVATE_REPO, "--json", "assets"))["assets"]
    existing = next((a for a in data if a["name"] == asset.name), None)
    if existing is None:
        run(gh, "release", "upload", tag, str(asset), "-R", PRIVATE_REPO)
    readback = directory / "readback"
    readback.mkdir(exist_ok=True)
    run(gh, "release", "download", tag, "-R", PRIVATE_REPO, "--pattern", asset.name, "--dir", readback)
    result = readback / asset.name
    if sha(result) != sha(asset):
        raise RuntimeError("Uzak kopyanın SHA-256 değeri farklı.")
    return result


def publish_pending_domain_sources(gh, head):
    # The uncommitted domain overlay is separate from the encrypted full recovery package.
    # Include only Unity C# / assembly definitions and the portable test selection.
    roots = ("Assets/Scripts", "Assets/Tests", "Tools/portable-domain-tests.json")
    changed = git("diff", "--no-renames", "--name-only", "-z", head, "--", *roots)
    new = git("ls-files", "--others", "--exclude-standard", "-z", "--", *roots)
    paths = sorted({name for name in (changed + new).decode().split("\0") if name and
                    (name == roots[-1] or Path(name).suffix in {".cs", ".asmdef"})})
    if not paths:
        return None
    with tempfile.TemporaryDirectory(prefix="domain-overlay-", dir=SUPPORT) as temp:
        directory = Path(temp)
        asset = directory / "domain-overlay.zip"
        files = {}
        with zipfile.ZipFile(asset, "w", compression=zipfile.ZIP_DEFLATED) as archive:
            for name in paths:
                source = GAME / name
                if source.is_symlink() or source.resolve() != source:
                    raise RuntimeError("Bağlantılı kaynak dosyası bulut paketine eklenemez.")
                if not source.exists():
                    files[name] = None
                    continue
                content = source.read_bytes()
                files[name] = hashlib.sha256(content).hexdigest()
                archive.writestr(name, content)
            manifest_bytes = json.dumps({"head": head, "files": files}, sort_keys=True).encode()
            archive.writestr("manifest.json", manifest_bytes)
        digest = hashlib.sha256(manifest_bytes).hexdigest()
        state = SUPPORT / "domain-overlay.json"
        if state.is_file() and json.loads(state.read_text()).get("digest") == digest:
            return digest
        tag = "domain-overlay-" + digest
        private_release(gh, tag, "Yayımlanmamış oyun kodu " + digest[:12])
        # ZIP timestamps may differ when retrying after upload. Verify its contents.
        assets = json.loads(output(gh, "release", "view", tag, "-R", PRIVATE_REPO, "--json", "assets"))["assets"]
        if not any(row["name"] == asset.name for row in assets):
            run(gh, "release", "upload", tag, asset, "-R", PRIVATE_REPO)
        readback = directory / "returned"
        run(gh, "release", "download", tag, "-R", PRIVATE_REPO, "--pattern", asset.name, "--dir", readback)
        with zipfile.ZipFile(readback / asset.name) as archive:
            if archive.read("manifest.json") != manifest_bytes or any(
                hashlib.sha256(archive.read(path)).hexdigest() != value for path, value in files.items() if value is not None
            ):
                raise RuntimeError("Buluttan okunan kaynak değişikliği farklı.")
        receipt = {"head": head, "digest": digest, "paths": paths}
        temporary = state.with_suffix(".tmp")
        temporary.write_text(json.dumps(receipt, indent=2))
        os.replace(temporary, state)
        return digest


def publish_validation_signal(gh):
    # The validation worker may only use a commit already present on the game remote.
    game_url = "https://github.com/cixanla/PC-Shop-Empire-3D.git"
    listing = output("git", "ls-remote", "--heads", game_url).decode().splitlines()
    published = {line.split("\t", 1)[0] for line in listing}
    ancestors = git("rev-list", "--first-parent", "HEAD").decode().splitlines()
    head = next((oid for oid in ancestors if oid in published), None)
    if not head:
        # Keep the last published revision usable while a new branch is still local.
        # A previously pushed tip can remain reachable after the upstream branch moves.
        receipt = SUPPORT / "source-state.json"
        if receipt.is_file():
            last = json.loads(receipt.read_text()).get("head")
            if last in published:
                head = last
    if not head or not re.fullmatch(r"[a-f0-9]{40}", head):
        raise RuntimeError("Bulut işçisine verilecek yayımlanmış kaynak sürümü bulunamadı.")
    verify_destination(gh)
    signal = {"head": head, "sent": int(datetime.datetime.now(datetime.timezone.utc).timestamp())}
    overlay = publish_pending_domain_sources(gh, head)
    if overlay:
        signal["domain_overlay"] = overlay
    run(gh, "variable", "set", "PCSHOP_GAME_SIGNAL", "--repo", PRIVATE_REPO,
        "--body", json.dumps(signal, separators=(",", ":")))


def verified_portable_results(receipt_path, trx_path, head):
    receipt = json.loads(receipt_path.read_bytes())
    report = ET.parse(trx_path)
    counters = report.find(".//{*}Counters")
    results = report.findall(".//{*}UnitTestResult")
    if (receipt["source_commit"] != head or counters is None or not results
            or any(int(counters.get(name, -1)) != len(results) for name in ("total", "executed", "passed"))
            or any(row.get("outcome") != "Passed" for row in results)):
        raise RuntimeError("Bulut sürümü veya taşınabilir test sonuçları doğrulanamadı.")
    return receipt, len(results)


def receive_cloud_proposals(gh):
    inbox = SUPPORT / "cloud-inbox"
    inbox.mkdir(exist_ok=True)
    workflow = ".github/workflows/mac-offline-validation.yml"
    endpoint = "repos/" + PRIVATE_REPO + "/actions/artifacts?per_page=100"
    pages = json.loads(output(gh, "api", "--paginate", "--slurp", endpoint))
    for page in pages:
        for artifact in page["artifacts"]:
            pending = re.fullmatch(r"pending-(?:drill-|offline-)([a-f0-9]{64})", artifact["name"])
            patch = re.fullmatch(r"(return|generated|draft)-(?:drill-|offline-)([a-f0-9]{40})", artifact["name"])
            baseline = re.fullmatch(r"(?:drill-|offline-)([a-f0-9]{40})", artifact["name"])
            if artifact["expired"] or not (pending or patch or baseline):
                continue
            if baseline:
                names = {"source-receipt.json", "results/portable-domain.trx"}
            elif pending:
                names = {"pending-manifest.json", "pending-domain/source-receipt.json", "pending-domain/results/portable-domain.trx"}
            else:
                head = patch.group(2)
                tested = patch.group(1) != "draft"
                names = ({"base.txt", "candidate.patch", "source-receipt.json", "portable-domain.trx", "SHA256SUMS"}
                         if tested else {"base.txt", "candidate.patch", "receipt.json"})
            artifact_id = int(artifact["id"])
            destination = inbox / str(artifact_id)
            if destination.exists():
                continue
            run_id = int(artifact["workflow_run"]["id"])
            status = json.loads(output(gh, "api", f"repos/{PRIVATE_REPO}/actions/runs/{run_id}"))
            if status["path"] != workflow or status["head_branch"] != "main" or status["conclusion"] != "success":
                continue
            if not 0 < artifact["size_in_bytes"] <= 8 * 1024 * 1024:
                raise RuntimeError("Bulut dönüş paketinin boyutu geçersiz.")
            with tempfile.TemporaryDirectory(dir=inbox) as temp:
                stage = Path(temp)
                archive_path = stage / "return.zip"
                with archive_path.open("wb") as stream:
                    run(gh, "api", f"repos/{PRIVATE_REPO}/actions/artifacts/{artifact_id}/zip", stdout=stream)
                if "sha256:" + sha(archive_path) != artifact["digest"]:
                    raise RuntimeError("Sunucudan indirilen önerinin özeti uyuşmuyor.")
                with zipfile.ZipFile(archive_path) as archive:
                    file_names = [info.filename for info in archive.infolist() if not info.is_dir()]
                    if (collections.Counter(file_names) != collections.Counter(names)
                            or sum(row.file_size for row in archive.infolist()) > 32 * 1024 * 1024):
                        raise RuntimeError("Bulut dönüş paketi beklenen dosyaları içermiyor.")
                    for name in names:
                        (stage / name).parent.mkdir(parents=True, exist_ok=True)
                        (stage / name).write_bytes(archive.read(name))
                if baseline:
                    head = baseline.group(1)
                    _, passed = verified_portable_results(stage / "source-receipt.json", stage / "results/portable-domain.trx", head)
                    result = {"artifact": artifact_id, "run": run_id, "base": head, "passed": passed,
                              "archive_digest": artifact["digest"], "kind": "baseline"}
                    (stage / "readback.json").write_text(json.dumps(result, indent=2))
                    os.rename(stage, destination)
                    print("Bulutun oyun sürümü için test sonuçları alındı", json.dumps(result), flush=True)
                    continue
                if pending:
                    manifest_path = stage / "pending-manifest.json"
                    record = json.loads(manifest_path.read_bytes())
                    if sha(manifest_path) != pending.group(1):
                        raise RuntimeError("Bekleyen oyun kaynağının bulut test sonucu doğrulanamadı.")
                    receipt, passed = verified_portable_results(stage / "pending-domain/source-receipt.json",
                        stage / "pending-domain/results/portable-domain.trx", record["head"])
                    for name, digest in record["files"].items():
                        if name in receipt["source_sha256"] and receipt["source_sha256"][name] != digest:
                            raise RuntimeError("Test edilen dosyanın içeriği Mac sürümünden farklı.")
                    result = {"artifact": artifact_id, "run": run_id, "base": record["head"],
                              "domain_overlay": pending.group(1), "passed": passed,
                              "archive_digest": artifact["digest"]}
                    (stage / "readback.json").write_text(json.dumps(result, indent=2))
                    os.rename(stage, destination)
                    print("Yayımlanmamış oyun kodunun bulut test sonucu alındı", json.dumps(result), flush=True)
                    continue
                if (stage / "base.txt").read_text().strip() != head:
                    raise RuntimeError("Bulut önerisinin taban sürümü farklı.")
                digest = sha(stage / "candidate.patch")
                result = {"artifact": artifact_id, "run": run_id, "base": head, "patch_sha256": digest,
                          "archive_digest": artifact["digest"], "tested": tested}
                if tested:
                    hashes = {name: sha(stage / name) for name in names - {"SHA256SUMS"}}
                    expected = sorted(value + "  " + name for name, value in hashes.items())
                    if sorted((stage / "SHA256SUMS").read_text().splitlines()) != expected:
                        raise RuntimeError("Bulut çıktılarının içerik doğrulaması başarısız.")
                    _, result["passed"] = verified_portable_results(stage / "source-receipt.json",
                                                                     stage / "portable-domain.trx", head)
                else:
                    draft = json.loads((stage / "receipt.json").read_text())
                    if draft["base"] != head or draft["patch_sha256"] != digest or draft["compiled"] is not False:
                        raise RuntimeError("Taslak yamanın kaynağı doğrulanamadı.")
                    result["model"] = draft["model"]
                (stage / "readback.json").write_text(json.dumps(result, indent=2))
                os.rename(stage, destination)
                print("Bulut önerisi incelemeye hazır", json.dumps(result), flush=True)


def backup(proposal):
    gh = shutil.which("gh") or str(Path.home() / ".local/bin/gh")
    age = SUPPORT / "bin/age"
    key = SUPPORT / "keys/recovery.agekey"
    state_path = SUPPORT / "source-state.json"
    previous = json.loads(state_path.read_text()) if state_path.exists() else {}
    inventory = manifest(proposal)
    fingerprint = hashlib.sha256(json.dumps(inventory, sort_keys=True).encode()).hexdigest()
    if previous.get("fingerprint") == fingerprint:
        return
    verify_destination(gh)
    if not key.is_file() or key.stat().st_mode & 0o077:
        raise RuntimeError("Yerel özel kurtarma anahtarının erişim ayarını kontrol edin.")
    with tempfile.TemporaryDirectory(prefix="pcshop-source-", dir=SUPPORT) as temp:
        scratch = Path(temp)
        def save(name, value):
            (scratch / name).write_bytes(value)
        save("manifest.json", json.dumps(inventory, indent=2, ensure_ascii=False).encode())
        save("index.patch", git("diff", "--cached", "--binary", "--full-index"))
        save("working.patch", git("diff", "--binary", "--full-index"))
        run("git", "-C", GAME, "bundle", "create", scratch / "history.bundle", "--branches", "--tags", "HEAD")
        package = scratch / "source.tar.gz"
        with tarfile.open(package, "w:gz", compresslevel=2) as archive:
            for name in ("manifest.json", "history.bundle", "index.patch", "working.patch"):
                archive.add(scratch / name, name)
            for path, digest in inventory["files"].items():
                if digest is not None:
                    archive.add(GAME / path, "Game/" + path, recursive=False)
            if proposal:
                archive.add(proposal, "work-in-progress/quote-save.patch")
        if inventory != manifest(proposal):
            raise RuntimeError("Paketleme sırasında kaynak değişti. Sonraki çalışmada yeniden denenecek.")
        encrypted = scratch / "source.tar.gz.age"
        run(age, "-R", SUPPORT / "keys/recipient.txt", "-o", encrypted, package)
        stamp = datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
        tag = "source-" + stamp + "-" + fingerprint[:10]
        private_release(gh, tag, "Oyun kaynağı " + stamp)
        downloaded = store_and_read_back(gh, tag, encrypted, scratch)
        recovered = scratch / "restored.tar.gz"
        run(age, "-d", "-i", key, "-o", recovered, downloaded)
        if sha(recovered) != sha(package):
            raise RuntimeError("Çözülen paketin özeti tutmuyor.")
        with tarfile.open(recovered) as archive:
            for path, digest in inventory["files"].items():
                if digest is not None and hashlib.sha256(archive.extractfile("Game/" + path).read()).hexdigest() != digest:
                    raise RuntimeError("Geri okunan oyun dosyası farklı: " + path)
            extracted = scratch / "restored.bundle"
            with extracted.open("wb") as target:
                shutil.copyfileobj(archive.extractfile("history.bundle"), target)
            if proposal and hashlib.sha256(archive.extractfile("work-in-progress/quote-save.patch").read()).hexdigest() != inventory["proposal"]:
                raise RuntimeError("Geri okunan çalışma taslağı farklı.")
        bare = scratch / "restored.git"
        run("git", "clone", "--mirror", "--quiet", extracted, bare)
        run("git", "-C", bare, "fsck", "--full", "--no-dangling", stdout=subprocess.DEVNULL)
        refs = output("git", "-C", bare, "for-each-ref", "--format=%(objectname) %(refname)", "refs/heads", "refs/tags").decode().splitlines()
        if refs != inventory["refs"]:
            raise RuntimeError("Geri yüklenen Git dal veya etiketleri farklı.")
        receipt = {"fingerprint": fingerprint, "head": inventory["head"], "files": sum(x is not None for x in inventory["files"].values()),
                   "refs": len(refs), "sha256": sha(downloaded), "proposal": inventory["proposal"], "release": tag}
        next_state = state_path.with_suffix(".tmp")
        next_state.write_text(json.dumps(receipt, indent=2))
        os.replace(next_state, state_path)
        print(json.dumps(receipt), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--proposal", type=Path, help="Kaynak sürümüne göre hazırlanmış özel teklif yaması")
    options = parser.parse_args()
    os.umask(0o077)
    SUPPORT.mkdir(parents=True, exist_ok=True)
    with (SUPPORT / "source.lock").open("a") as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise SystemExit(0)
        try:
            gh = shutil.which("gh") or str(Path.home() / ".local/bin/gh")
            publish_validation_signal(gh)
            receive_cloud_proposals(gh)
        finally:
            backup(options.proposal)
