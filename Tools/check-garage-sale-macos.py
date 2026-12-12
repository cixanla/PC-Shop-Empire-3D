#!/usr/bin/env python3
"""Replay the first retail sale using macOS window input on a local Unity development build."""

import argparse
import contextlib
import hashlib
import json
import math
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
import time
import uuid

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
NAME = "PC Shop Empire 3D"
SLOT_SECTIONS = ("assembly", "baskets", "cash", "checkout", "decisions", "kit",
                 "offers", "purchases", "quotes", "stock", "visits", "work-orders")
# (key, pointer dx, pointer dy, hold time in ms). The numeric suffixes of step
# captures are stable across runs so that the same views can be compared.
ROUTE = [
    # Turn from spawn, approach while looking, receive, unpack and pick up.
    ("look", 1750, 70, 0), ("look", 1750, 70, 0), ("look", 1750, 70, 0),
    ("w", 375, 125, 55), ("e", 0, 0, 90), ("e", 0, 0, 90), ("e", 0, 0, 90),
    # Walk to the shelf, preview, confirm and publish the price.
    ("look", -1500, -120, 0), ("look", -1500, -120, 0), ("look", -1500, -95, 0),
    ("w", 0, 0, 1030), ("w", 0, 0, 265), ("look", 300, 420, 0),
    ("look", 1220, 470, 0), ("look", 0, 450, 0), ("click",),
    ("g", 0, 0, 85), ("e", 0, 0, 80), ("s", 0, 0, 180), ("wait", 5),
    # Consult, reserve, follow the customer to the register and take payment.
    ("look", -1180, 0, 0), ("e", 0, 0, 90), ("look", 1180, 0, 0),
    ("g", 0, 0, 95), ("wait", 6), ("look", -1350, -210, 0),
    ("look", -1350, -210, 0), ("look", -1350, -210, 0),
    ("w", 0, 0, 530), ("click",), ("click",), ("wait", 5),
]


def require(condition, reason):
    if not condition:
        raise RuntimeError(reason)


def validate_save(path, expected_revision=None):
    """Check the v1 envelope independently. The second player validates domain data."""
    data = path.read_bytes()
    require(data[:8] == b"PSESAVE\0" and data[8:12] == struct.pack("<I", 1), "Kayıt başlığı")
    require(hashlib.sha256(data[:-32]).digest() == data[-32:], "Kayıt özeti")
    # Magic, format, schema, two GUIDs, sequence.
    if expected_revision is not None:
        require(struct.unpack_from("<q", data, 48)[0] == expected_revision + 1, "Kayıt sırası")
    pos = 56

    def integer():
        nonlocal pos
        value, = struct.unpack_from("<I", data, pos)
        pos += 4
        return value

    def blob():
        nonlocal pos
        length = integer()
        require(0 < length <= len(data) - 32 - pos, "Bölüm uzunluğu")
        pos += length
        return data[pos - length:pos]

    blob()  # Build fingerprint.
    blob()  # Catalog fingerprint.
    require(integer() == len(SLOT_SECTIONS), "Kayıt bölüm sayısı")
    for expected in SLOT_SECTIONS:
        require(blob().decode("ascii") == expected, expected)
        version = integer()
        require(version > 0, expected)
        payload = blob()
        if expected == "assembly" and expected_revision is not None:
            require(version == 6 and len(payload) >= 92, "Montaj bölümü")
            stock_revision, = struct.unpack_from("<q", payload)
            cursor = 8
            for part in ("Anakart", "İşlemci", "RAM", "M.2 SSD", "Soğutucu"):
                require(cursor + 16 <= len(payload), part + " eksik")
                length, schema, revision = struct.unpack_from("<IIq", payload, cursor)
                cursor += 4
                require(schema == 1 and 12 <= length < len(payload) - cursor, part + " uzunluğu")
                require(revision == expected_revision, part + " işlem sırası")
                cursor += length
            require(payload[cursor:cursor + 4] == struct.pack("<I", 5), "Montaj geçmişi eksik")
        if expected == "stock" and expected_revision is not None:
            require(len(payload) >= 12 and stock_revision == struct.unpack_from("<q", payload, 4)[0],
                    "Stok ile montaj farklı kayıtlara ait")
    require(pos == len(data) - 32, "Kayıt sonunda beklenmeyen veri")
    return hashlib.sha256(data).hexdigest()


@contextlib.contextmanager
def player(executable, token, folder, phase):
    log = folder / (phase + ".log")
    args = [str(executable), "-screen-fullscreen", "0", "-screen-width", "1280",
            "-screen-height", "720", "-logFile", str(log), "-pse-garage-save-test=" + token]
    with (folder / (phase + "-stdout.log")).open("wb") as stream:
        proc = subprocess.Popen(args, stdout=stream, stderr=stream)
        started = time.monotonic()
        try:
            marker = ("inventory-flow=arrived parcel=sealed" if phase == "sale"
                      else "inventory-flow=resumed parcel=opened")
            while time.monotonic() - started < 45:
                require(proc.poll() is None, "Uygulama erken kapandı")
                if log.exists() and marker in log.read_text(errors="replace"):
                    break
                time.sleep(0.25)
            else:
                raise RuntimeError("Garaj beklenen durumda açılmadı")
            time.sleep(0.8)
            helper = folder / "garage-input"

            def event(action):
                subprocess.run([str(helper), str(proc.pid), action, str(executable.resolve())],
                               check=True, timeout=5)

            def focus_window():
                # Activation is asynchronous. Do not send keys until this exact
                # player's foreground window and reference size are confirmed.
                for _ in range(12):
                    event("focus")
                    time.sleep(0.28)
                    status = subprocess.run([str(helper), str(proc.pid), "window"],
                                            stdout=subprocess.PIPE, timeout=5)
                    if status.returncode == 0:
                        return
                    if status.returncode != 3:
                        status.check_returncode()
                raise RuntimeError("Oyun penceresi öne getirilemedi")

            focus_window()
            yield proc
            require(proc.poll() is None, "Uygulama beklenmedik biçimde kapandı")
            focus_window()
            event("quit")
            require(proc.wait(timeout=18) == 0, "Oyun normal kapanmadı")
        finally:
            if proc.poll() is None:
                proc.terminate()
                try:
                    proc.wait(12)
                except subprocess.TimeoutExpired:
                    proc.kill()
                    proc.wait(5)
            receipt = dict(args=args, pid=proc.pid, exit_code=proc.returncode,
                           elapsed=time.monotonic() - started)
            (folder / (phase + "-process.json")).write_text(json.dumps(receipt, indent=2))


def bench_aim(frame, target):
    """Aim from the current view, without reading the player's position or scene."""
    with Image.open(frame) as image:
        require(image.size == (1280, 776), "Tezgâh penceresi değişti")
        pixels = image.load()
        points = []
        for x in range(260, 960, 2):
            for y in range(282, 596, 2):
                r, g, b = pixels[x, y][:3]
                # The dark green PCB and the cyan strip below the mounting point.
                if target == "board":
                    match = r < 6 and 9 <= g < 16 and 8 <= b < 15 and g >= r + 4
                else:
                    match = g > 180 and r < 150 and b > 182
                if match:
                    points.append((x, y))
    require(70 <= len(points) <= 900, "Anakart veya montaj noktası bulunamadı")
    cx, cy = (sorted(axis)[len(points) // 2] for axis in zip(*points))
    # Offset from the visible surface to the PCB center or from the strip to the socket.
    dx, dy = (-20, -10) if target == "board" else (0, -62)
    x = round(math.degrees(math.atan2(cx + dx - 640, 460)) / 0.024)
    y = round(math.degrees(math.atan2(cy + dy - 416, 496)) / 0.024)
    return max(-1900, min(1900, x)), max(-490, min(490, y))


def read_bench_prompt(evidence, name, two_lines=False):
    """Measure the visible action before sending input or comparing glyphs."""
    with Image.open(evidence / (name + ".png")) as image:
        require(image.size == (1280, 776), "Tezgâh görüntüsü değişti")
        pixels = image.load()
        mask = {}
        for x in range(143, 1152):
            for y in range(697 if two_lines else 711, 744):
                level = min(pixels[x, y][:3])
                if level >= 178:
                    mask[x, y] = level
    text = {p for p, v in mask.items() if v > 178}
    require(len(text) > 1000, "Eylem metni yok " + name)
    xs = [x for x, _ in text]
    return max(xs) - min(xs) + 1, (text, mask)


def require_bench_prompt(evidence, name, width, two_lines=False):
    actual, glyphs = read_bench_prompt(evidence, name, two_lines)
    require(abs(actual - width) <= 4, f"Beklenmeyen eylem {name} ({actual} px)")
    return glyphs


def check_bench_prompts(evidence, resume_mount=False, resume_processor=False,
                        resume_memory=False, resume_storage=False, resume_cooler=False):
    """Compare visible prompts on the standard Turkish development HUD."""
    # Bounding widths are calibrated to the 1280 × 720 game view. Also compare
    # the glyph masks within this run to catch missing transitions or a lost key.
    def prompt(name, width):
        return require_bench_prompt(evidence, name, width)

    def matches(expected, actual):
        # A translucent HUD can round several independent stroke edges across
        # the 178 threshold. Require a solid neighbour and a clear opposite
        # side for each crossing. Never ignore a missing solid text pixel.
        a, levels_a = expected
        b, levels_b = actual
        edges = a ^ b
        if len(edges) > 5:
            return False
        for x, y in edges:
            if {levels_a.get((x, y)), levels_b.get((x, y))} != {178, 179}:
                return False
            if not any(
                    min(levels_a.get((x + dx, y + dy), 0), levels_b.get((x + dx, y + dy), 0)) >= 240
                    and (x - dx, y - dy) not in a and (x - dx, y - dy) not in b
                    for dx, dy in ((0, 1), (0, -1), (1, 0), (-1, 0))):
                return False
        return True

    carrying = prompt("held", 460)
    prompt("aligned", 365)
    loose = prompt("seated", 379)
    tight = prompt("secured", 393)
    if resume_mount:
        require(matches(loose, prompt("loose-return", 379)), "Gevşek vida geri gelmedi")
        require(matches(tight, prompt("tight-return", 393)), "Sıkılı vida geri gelmedi")
    if resume_processor:
        prompt("cpufocus", 381)
        held = prompt("cpuheld", 534)
        prompt("cpualigned", 500)
        seated = prompt("cpuseated", 482)
        retained = prompt("cpuretained", 517)
        require(matches(seated, prompt("open-return", 482)), "İşlemci açık mandalla yüklenmedi")
        require(matches(retained, prompt("closed-return", 517)), "İşlemci kilitli yüklenmedi")
        if resume_memory:
            prompt("ramfocus", 324)
            module = prompt("ramheld", 557)
            prompt("ramaligned", 497)
            unlocked = prompt("ramseated", 538)
            locked = prompt("ramretained", 585)
            require(matches(unlocked, prompt("ramopen-return", 538)), "RAM açık mandallarla yüklenmedi")
            require(matches(locked, prompt("ramclosed-return", 585)), "RAM kilitli yüklenmedi")
            if resume_storage:
                prompt("ssd-aim", 414)
                device = prompt("ssd-held", 530)
                prompt("ssd-preview", 630)
                loose_drive = prompt("ssd-installed", 502)
                tight_drive = prompt("ssd-tight", 486)
                require(matches(loose_drive, prompt("ssdopen-return", 502)), "Gevşek SSD geri gelmedi")
                require(matches(tight_drive, prompt("ssdclosed-return", 486)), "Sıkılı SSD geri gelmedi")
                require(matches(tight_drive, prompt("ssd-locked", 486)), "Sıkılı SSD yerinde kalmadı")
                if resume_cooler:
                    prompt("cooler-focus", 519)
                    prompt("cooler-held", 546)
                    prompt("cooler-preview", 567)
                    prompt("cooler-rotate", 587)
                    free = prompt("cooler-seated", 636)
                    require(matches(free, prompt("cooleropen-return", 636)), "Soğutucu gevşek yüklenmedi")
                    # The locked prompt wraps onto two lines at the reference resolution.
                    fixed = require_bench_prompt(evidence, "cooler-tight", 616, two_lines=True)
                    for name in ("coolerclosed-return", "cooler-locked"):
                        require(matches(fixed, require_bench_prompt(evidence, name, 616, two_lines=True)),
                                "Sabit soğutucu yerinde kalmadı")
                    require(matches(free, prompt("cooler-undone", 636)), "Soğutucu gevşemedi")
                    spent = prompt("cooler-extracted", 343)
                    blocked = prompt("cooler-spent", 311)
                    require(matches(blocked, prompt("cooler-blocked", 311)), "Eski macunla montaj engellenmedi")
                    require(matches(spent, prompt("cooler-cancelled", 343)), "Sökülen soğutucu ele dönmedi")
                    return
                require(matches(loose_drive, prompt("ssd-undone", 502)), "SSD gevşemedi")
                require(matches(device, prompt("ssd-extracted", 530)), "SSD ele alınamadı")
                return
            require(matches(locked, prompt("ramblocked", 585)), "RAM kilidi sökmeyi engellemedi")
            require(matches(unlocked, prompt("ramunlatched", 538)), "RAM mandalları açılmadı")
            require(matches(module, prompt("ramremoved", 557)), "Aynı RAM ele alınamadı")
            return
        require(matches(retained, prompt("blocked", 517)), "İşlemci kilidi sökmeyi engellemedi")
        require(matches(seated, prompt("unlatched", 482)), "İşlemci mandalı açılmadı")
        require(matches(held, prompt("cpuremoved", 534)), "Aynı işlemci ele alınamadı")
        return
    require(matches(tight, prompt("locked", 393)), "Vida sıkılıyken sökme engellenmedi")
    require(matches(loose, prompt("loosened", 379)), "Vida gevşemedi")
    require(matches(carrying, prompt("detached", 460)), "Anakart tekrar ele alınamadı")


def drive(app, evidence, workbench=False, resume_mount=False, resume_processor=False,
          resume_memory=False, resume_storage=False, resume_cooler=False):
    executable = app / "Contents" / "MacOS" / NAME
    assembly = app / "Contents/Resources/Data/Managed/PSE.Presentation.dll"
    require(executable.is_file() and assembly.is_file(), "Mac geliştirme uygulaması bulunamadı")
    player_data = assembly.read_bytes()
    require(all(s.encode("utf-16le") in player_data for s in ("-pse-garage-save-test=", "garage-tests")),
            "Geçici kayıt desteği doğrulanamadı. Oyun açılmadı.")
    token = uuid.uuid4().hex
    temp = subprocess.check_output(["getconf", "DARWIN_USER_TEMP_DIR"], text=True).strip()
    slot = Path(temp) / "Cixanla" / NAME / "garage-tests" / token
    slot.mkdir(parents=True, exist_ok=False)
    helper = evidence / "garage-input"
    subprocess.run(["swiftc", str(ROOT / "Tools/garage-input-macos.swift"), "-o", str(helper)],
                   timeout=90, check=True)

    def control(*action):
        require(proc.poll() is None, "Oyun işlemi kapandı")
        return subprocess.check_output([str(helper), str(proc.pid), *map(str, action)],
                                       text=True, timeout=6).strip()

    def capture(name):
        window = control("window")
        require(window.isdecimal() and int(window) > 0, "Test penceresi seçilemedi")
        subprocess.run(["/usr/sbin/screencapture", "-x", "-o", "-l" + window,
                        str(evidence / (name + ".png"))], timeout=6, check=True)

    def wait_for_view(name):
        # Unity can report scene readiness while the window still presents a blank frame.
        # Detect both the guide's turquoise edge and the center reticle before sending input.
        for _ in range(12):
            capture(name)
            with Image.open(evidence / (name + ".png")) as frame:
                require(frame.size == (1280, 776), "Beklenmeyen pencere ölçeği")
                r, g, b = frame.getpixel((17, 100))[:3]
                center = frame.getpixel((640, 416))[:3]
                if g > 170 and b > 165 and g > r + 40 and min(center) > 225:
                    time.sleep(0.35)
                    return
            time.sleep(0.35)
        raise RuntimeError("Garaj görüntüsü hazır değil. Giriş gönderilmedi.")

    with player(executable, token, evidence, "sale") as proc:
        wait_for_view("start")
        for index, action in enumerate(ROUTE):
            if action[0] == "wait":
                time.sleep(action[1])
            else:
                control(*action)
                time.sleep(0.55 if action[0] == "click" else 0.35)
            capture("step" + str(index))
        require(not list(slot.glob("*.pse-save")), "Manuel işlem öncesinde kayıt var")
        control("esc", 0, 0, 110)
        time.sleep(0.8)
        capture("paused")
        control("f5", 0, 0, 110)
        time.sleep(1)
        capture("saved")
        files = list(slot.glob("*.pse-save"))
        require(len(files) == 1, "Satış kaydı oluşmadı. Son ekranı inceleyin.")
        fingerprint = validate_save(files[0])

    with player(executable, token, evidence, "reload") as proc:
        wait_for_view("reopened")
        control("esc", 0, 0, 110)
        time.sleep(0.8)
        capture("review")

    def walk_to_bench(prefix):
        # Walk around the cartons to the left end of the bench.
        for key, ms in (("d", 600), ("w", 910), ("a", 987), ("w", 647)):
            control(key, 0, 0, ms)
            time.sleep(0.44)
        for tilt in (495, 495, 455):
            control("look", 0, tilt, 0)
            time.sleep(0.44)
        for target in (("socket",) if prefix else ("board", "socket")):
            for attempt in range(2):
                name = prefix + target + str(attempt)
                capture(name)
                x, y = bench_aim(evidence / (name + ".png"), target)
                if abs(x) + abs(y) > 15:
                    control("look", x, y, 0)
                time.sleep(0.44)
            if target == "board":
                act("e", "held")

    def act(key, name):
        if key == "click":
            control("click")
        else:
            control(key, 0, 0, 95)
        time.sleep(0.44)
        capture(name)

    def look(x, y):
        control("look", x, y, 0)
        time.sleep(0.44)

    def seat_processor():
        # From the fastener, look down at the small package in front of the black mat.
        look(-517, 460)
        look(0, 464)
        capture("cpufocus")
        # A slightly shorter walk can put the adjacent DIMM under the reticle.
        # Correct that one known offset once, then fail closed before picking up.
        width, _ = read_bench_prompt(evidence, "cpufocus")
        adjust = abs(width - 324) <= 4
        if adjust:
            print("RAM odakta, işlemciye yöneliniyor")
            look(-80, 120)
            capture("cpufocus")
        require_bench_prompt(evidence, "cpufocus", 381)
        act("e", "cpuheld")
        if adjust:
            look(80, -120)
        look(517, -460)
        look(0, -464)
        look(45, 12)
        act("click", "cpualigned")
        act("g", "cpuseated")

    def seat_memory():
        # Start over the locked processor. Aim at the loose DIMM, then A2 on its left.
        look(-379, 481)
        look(0, 481)
        capture("ramfocus")
        require_bench_prompt(evidence, "ramfocus", 324)
        act("e", "ramheld")
        look(211, -487)
        look(0, -487)
        act("click", "ramaligned")
        act("g", "ramseated")

    def seat_storage():
        # Return from A2 to the board centre, then aim down at the loose N4.
        for x, y in ((123, 0), (52, 490), (0, 447), (0, 56)):
            look(x, y)
        capture("ssd-aim")
        require_bench_prompt(evidence, "ssd-aim", 414)
        act("e", "ssd-held")
        require_bench_prompt(evidence, "ssd-held", 530)
        for x, y in ((88, -490), (0, -490), (0, -62)):
            look(x, y)
        act("click", "ssd-preview")
        require_bench_prompt(evidence, "ssd-preview", 630)
        act("g", "ssd-installed")
        require_bench_prompt(evidence, "ssd-installed", 502)

    def seat_cooler():
        # Aim from the M.2 screw at the T-90 on the bench, then back at the socket.
        for x, y in ((475, 490), (0, 320), (95, 108)):
            look(x, y)
        capture("cooler-focus")
        require_bench_prompt(evidence, "cooler-focus", 519)
        act("e", "cooler-held")
        require_bench_prompt(evidence, "cooler-held", 546)
        look(-570, -490)
        look(0, -428)
        act("click", "cooler-preview")
        require_bench_prompt(evidence, "cooler-preview", 567)
        act("r", "cooler-rotate")
        require_bench_prompt(evidence, "cooler-rotate", 587)
        act("g", "cooler-seated")
        require_bench_prompt(evidence, "cooler-seated", 636)

    def save_mount(phase, revision, prior):
        require(validate_save(files[0], revision - 1) == prior, "Kayıt erken değişti")
        act("esc", phase + "-menu")
        act("f5", phase + "-saved")
        current = validate_save(files[0], revision)
        require(current != prior and validate_save(Path(str(files[0]) + ".previous")) == prior,
                "Önceki kayıt korunmadı")
        return current

    def remove_board():
        act("e", "locked")
        act("click", "loosened")
        act("e", "detached")

    fingerprints = [fingerprint]
    if workbench:
        with player(executable, token, evidence, "workbench") as proc:
            wait_for_view("garage")
            walk_to_bench("")
            act("click", "aligned")
            act("g", "seated")
            if resume_mount:
                fingerprint = save_mount("loose", 1, fingerprint)
                fingerprints.append(fingerprint)
            else:
                act("click", "secured")
                remove_board()
        if resume_mount:
            for phase, state in (("loose", "SeatedUnsecured"), ("tight", "SeatedSecured")):
                with player(executable, token, evidence, phase) as proc:
                    wait_for_view(phase + "-opening")
                    log = (evidence / (phase + ".log")).read_text(errors="replace")
                    require("motherboard-state=" + state in log and "assembly=ready" in log and
                            "motherboard-identity=stable" in log, "Montaj geri yüklenemedi")
                    walk_to_bench(phase + "-")
                    capture(phase + "-return")
                    if phase == "loose":
                        act("click", "secured")
                        fingerprint = save_mount("tight", 2, fingerprint)
                        fingerprints.append(fingerprint)
                    elif resume_processor:
                        seat_processor()
                        fingerprint = save_mount("open", 3, fingerprint)
                        fingerprints.append(fingerprint)
                    else:
                        remove_board()
        if resume_processor:
            for phase, state in (("open", "ProcessorSeatedOpen"), ("closed", "ProcessorRetained")):
                with player(executable, token, evidence, phase) as proc:
                    wait_for_view(phase + "-opening")
                    log = (evidence / (phase + ".log")).read_text(errors="replace")
                    require(all(label in log for label in (
                        "processor-state=" + state, "assembly=ready", "processor-identity=stable",
                        "processor-retention=ready", "motherboard-state=SeatedSecured")),
                        "İşlemci veya mandal geri yüklenemedi")
                    walk_to_bench(phase + "-")
                    look(45, 12)
                    capture(phase + "-return")
                    if phase == "open":
                        act("click", "cpuretained")
                        fingerprint = save_mount("closed", 4, fingerprint)
                        fingerprints.append(fingerprint)
                    elif resume_memory:
                        seat_memory()
                        fingerprint = save_mount("ramopen", 5, fingerprint)
                        fingerprints.append(fingerprint)
                    else:
                        act("e", "blocked")
                        act("click", "unlatched")
                        act("e", "cpuremoved")
        if resume_memory:
            for phase, state in (("ramopen", "MemoryModuleSeatedOpen"), ("ramclosed", "MemoryModuleRetained")):
                with player(executable, token, evidence, phase) as proc:
                    wait_for_view(phase + "-opening")
                    log = (evidence / (phase + ".log")).read_text(errors="replace")
                    require(all(label in log for label in (
                        "memory-state=" + state, "assembly=ready", "dimm-identity=stable",
                        "dimm-dual-latch=ready", "processor-state=ProcessorRetained",
                        "motherboard-state=SeatedSecured")), "RAM veya çift mandal geri yüklenemedi")
                    walk_to_bench(phase + "-")
                    look(-123, 0)
                    capture(phase + "-return")
                    if phase == "ramopen":
                        act("click", "ramretained")
                        fingerprint = save_mount("ramclosed", 6, fingerprint)
                        fingerprints.append(fingerprint)
                    elif resume_storage:
                        seat_storage()
                        fingerprint = save_mount("ssdopen", 7, fingerprint)
                        fingerprints.append(fingerprint)
                    else:
                        act("e", "ramblocked")
                        act("click", "ramunlatched")
                        act("e", "ramremoved")
        if resume_storage:
            for phase, state in (("ssdopen", "StorageDeviceSeatedUnsecured"),
                                 ("ssdclosed", "StorageDeviceSecured")):
                with player(executable, token, evidence, phase) as proc:
                    wait_for_view(phase + "-opening")
                    log = (evidence / (phase + ".log")).read_text(errors="replace")
                    require(all(label in log for label in (
                        "storage-state=" + state, "m2-identity=stable", "m2-captive-screw=ready",
                        "m2-slot=ready", "assembly=ready", "processor-state=ProcessorRetained",
                        "memory-state=MemoryModuleRetained", "motherboard-state=SeatedSecured")),
                        "M.2 SSD veya önceki montaj yüklenmedi")
                    walk_to_bench(phase + "-")
                    look(8, -97)
                    capture(phase + "-return")
                    require_bench_prompt(evidence, phase + "-return", 502 if phase == "ssdopen" else 486)
                    if phase == "ssdopen":
                        act("click", "ssd-tight")
                        require_bench_prompt(evidence, "ssd-tight", 486)
                        fingerprint = save_mount("ssdclosed", 8, fingerprint)
                        fingerprints.append(fingerprint)
                    else:
                        act("e", "ssd-locked")
                        if resume_cooler:
                            seat_cooler()
                            fingerprint = save_mount("cooleropen", 9, fingerprint)
                            fingerprints.append(fingerprint)
                        else:
                            act("click", "ssd-undone")
                            act("e", "ssd-extracted")
            if resume_cooler:
                for phase, state in (("cooleropen", "CoolerSeatedUnsecured"), ("coolerclosed", "CoolerRetained")):
                    with player(executable, token, evidence, phase) as proc:
                        wait_for_view(phase + "-opening")
                        log = (evidence / (phase + ".log")).read_text(errors="replace")
                        require(all(label in log for label in (
                            "processor-cooler-state=" + state, "cooler-tim=spent", "assembly=ready",
                            "storage-state=StorageDeviceSecured", "processor-state=ProcessorRetained",
                            "memory-state=MemoryModuleRetained", "motherboard-state=SeatedSecured")),
                            "Soğutucu veya önceki montaj yüklenmedi")
                        walk_to_bench(phase + "-")
                        look(26, 8)
                        capture(phase + "-return")
                        if phase == "cooleropen":
                            require_bench_prompt(evidence, phase + "-return", 636)
                            act("click", "cooler-tight")
                            require_bench_prompt(evidence, "cooler-tight", 616, two_lines=True)
                            fingerprint = save_mount("coolerclosed", 10, fingerprint)
                            fingerprints.append(fingerprint)
                        else:
                            require_bench_prompt(evidence, phase + "-return", 616, two_lines=True)
                            act("e", "cooler-locked")
                            act("click", "cooler-undone")
                            act("e", "cooler-extracted")
                            act("click", "cooler-spent")
                            act("g", "cooler-blocked")
                            act("click", "cooler-cancelled")
            count = 11 if resume_cooler else 9
            require(len(set(fingerprints)) == count, "Kayıt zinciri eksik")
            require(validate_save(Path(str(files[0]) + ".previous"), count - 2) == fingerprints[-2],
                    "Önceki montaj kaydı değişti")
        check_bench_prompts(evidence, resume_mount, resume_processor, resume_memory, resume_storage, resume_cooler)
    require(list(slot.glob("*.pse-save")) == files and validate_save(files[0]) == fingerprint,
            "Yükleme kaydı değiştirdi")
    result = dict(human=False, input="macOS keyboard and mouse events", sections=SLOT_SECTIONS,
                  bench_prompts_checked=workbench, mounted_saves_checked=resume_mount,
                  processor_saves_checked=resume_processor, memory_saves_checked=resume_memory,
                  storage_saves_checked=resume_storage, cooler_saves_checked=resume_cooler,
                  cooler_paste_checked=resume_cooler,
                  save_history_sha256=fingerprints,
                  save_sha256=fingerprint, save_bytes=files[0].stat().st_size,
                  presentation_sha256=hashlib.sha256(player_data).hexdigest(),
                  screenshots={p.name: hashlib.sha256(p.read_bytes()).hexdigest()
                               for p in evidence.glob("*.png")})
    (evidence / "result.json").write_text(json.dumps(result, indent=2))
    print("GARAGE_WINDOW_ROUTE_OK human=false", fingerprint)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Mac garaj satış rotası (1280 × 720, Retina 2x)")
    parser.add_argument("--app", type=Path, default=ROOT.parent / "Builds/Local/macOS" / (NAME + ".app"))
    parser.add_argument("--workbench", action="store_true", help="Yüklemeden sonra anakartı tak, sık, gevşet ve sök")
    parser.add_argument("--resume-mount", action="store_true",
                        help="Anakartı gevşek ve sıkılı kaydedip ayrı süreçlerde aç ve sök")
    parser.add_argument("--resume-processor", action="store_true",
                        help="İşlemciyi tak, açık ve kapalı mandalla ayrı kayıtlardan açıp sök")
    parser.add_argument("--resume-memory", action="store_true",
                        help="İşlemci kilitliyken RAM’i tak, mandalları açık ve kapalı yükleyip sök")
    parser.add_argument("--resume-storage", action="store_true",
                        help="İlk satıştan M.2 SSD’ye ilerle, gevşek ve sıkılı vidayla yükleyip sök")
    parser.add_argument("--resume-cooler", action="store_true",
                        help="İlk satıştan soğutucuya ilerle, 180° yönle kaydet, sabitle, yükle ve sök")
    options = parser.parse_args()
    require(sys.platform == "darwin", "Bu araç macOS gerektirir")
    output = ROOT.parent / "TestResults"
    output.mkdir(exist_ok=True)
    directory = Path(tempfile.mkdtemp(prefix="garage-window-", dir=output))
    print(directory, flush=True)
    storage = options.resume_storage or options.resume_cooler
    memory = options.resume_memory or storage
    processor = options.resume_processor or memory
    mount = options.resume_mount or processor
    drive(options.app.resolve(), directory, options.workbench or mount, mount, processor, memory, storage, options.resume_cooler)
