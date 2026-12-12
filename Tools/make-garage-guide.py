#!/usr/bin/env python3
"""Assemble an offline player guide from one verified Mac window route."""

import argparse
from base64 import b64encode
import hashlib
import html
import json
from pathlib import Path
import re


def build_guide(directory):
    receipt = json.loads((directory / "result.json").read_text())
    if not receipt.get("bench_prompts_checked"):
        raise ValueError("Rehber için --workbench ile tamamlanmış bir deneme gerekiyor.")
    source = receipt["presentation_sha256"]
    if not re.fullmatch(r"[a-f0-9]{64}", source):
        raise ValueError("Uygulama özeti geçersiz.")
    template = Path(__file__).with_name("garage-guide.template.html").read_text()

    # Keep older receipts playable without instructions for unsupported save states.
    paste = receipt.get("cooler_paste_checked")
    cooler = receipt.get("cooler_saves_checked")
    storage = receipt.get("storage_saves_checked")
    memory = receipt.get("memory_saves_checked")
    processor = receipt.get("processor_saves_checked")
    if paste and not cooler:
        raise ValueError("Macun adımları için soğutucu doğrulaması gerekiyor.")
    if cooler and not storage:
        raise ValueError("Soğutucu adımları için SSD doğrulaması gerekiyor.")
    if storage and not memory:
        raise ValueError("M.2 adımları için RAM doğrulaması gerekiyor.")
    if memory and not processor:
        raise ValueError("RAM adımları için işlemci doğrulaması gerekiyor.")
    if not paste:
        template = re.sub(r"/\* paste-start \*/.*?/\* paste-end \*/", "", template, flags=re.S)
    if not cooler:
        template = re.sub(r"/\* cooler-start \*/.*?/\* cooler-end \*/", "", template, flags=re.S)
    else:
        template = template.replace(" Bu prototipte soğutucuyu takmadan önce kaydet.", "")
    if not storage:
        template = re.sub(r"/\* storage-start \*/.*?/\* storage-end \*/", "", template, flags=re.S)
    if not memory:
        template = re.sub(r"/\* memory-start \*/.*?/\* memory-end \*/", "", template, flags=re.S)
    if not processor:
        template = re.sub(r"/\* processor-start \*/.*?/\* processor-end \*/", "", template, flags=re.S)
    if cooler:
        supported = "Anakart, işlemci, RAM, M.2 SSD ve soğutucu"
    elif storage:
        supported = "Anakart, işlemci, RAM ve M.2 SSD"
    elif memory:
        supported = "Anakart, işlemci ve RAM"
    else:
        supported = "Anakart ve işlemci" if processor else "Anakart"
    template = template.replace("@@supported@@", supported)

    def embed(match):
        key = match.group(1)
        if key == "version":
            return html.escape(source[:10])
        filename = key + ".png"
        image = (directory / filename).read_bytes()
        if (not image.startswith(b"\x89PNG\r\n\x1a\n") or
                hashlib.sha256(image).hexdigest() != receipt["screenshots"][filename]):
            raise ValueError("Görüntü doğrulanamadı " + filename)
        return "data:image/png;base64," + b64encode(image).decode("ascii")

    return re.sub(r"@@([a-z0-9-]+)@@", embed, template)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Mac prototipi için çevrimdışı oyuncu rehberi")
    parser.add_argument("directory", type=Path, help="--workbench denemesinin sonuç dizini")
    folder = parser.parse_args().directory
    content = build_guide(folder)
    target = folder / "Garaj-Rehberi.html"
    with target.open("x", encoding="utf-8") as output:
        output.write(content)
    print(target)
