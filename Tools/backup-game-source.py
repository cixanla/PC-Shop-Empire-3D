#!/usr/bin/env python3
"""Preserve changed game source and Git history in a verified private release."""
import argparse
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
        backup(options.proposal)
