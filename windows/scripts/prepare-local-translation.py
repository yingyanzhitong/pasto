#!/usr/bin/env python3
"""Assemble the Windows x64 translation worker for isolated QA."""

import argparse
import hashlib
import json
import shutil
import tempfile
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile


def checksum(path):
    with path.open("rb") as source:
        return hashlib.file_digest(source, "sha256").hexdigest()


def fetch(asset, cache):
    archive = cache / asset["name"]
    if archive.is_file() and checksum(archive) == asset["sha256"]:
        return archive
    with tempfile.TemporaryDirectory(dir=cache) as scratch:
        download = Path(scratch) / archive.name
        with urlopen(asset["url"], timeout=90) as response, download.open("wb") as target:
            shutil.copyfileobj(response, target)
        if checksum(download) != asset["sha256"]:
            raise ValueError(f"SHA-256 mismatch: {archive.name}")
        download.replace(archive)
    return archive


def assemble(output, cache):
    scripts = Path(__file__).resolve().parent
    manifest = json.loads(scripts.joinpath("local-translation-assets.json").read_text(encoding="utf-8"))
    output.parent.mkdir(parents=True, exist_ok=True)
    cache.mkdir(parents=True, exist_ok=True)
    if output.exists():
        raise FileExistsError(output)
    with tempfile.TemporaryDirectory(dir=output.parent) as scratch:
        worker = Path(scratch) / "translation"
        python = worker / "python"
        site = python / "Lib/site-packages"
        models = worker / "models"
        licenses = worker / "licenses"
        licenses.mkdir(parents=True)
        for asset in manifest:
            archive = fetch(asset, cache)
            match asset["type"]:
                case "python":
                    with ZipFile(archive) as bundle:
                        bundle.extractall(python)
                case "wheel":
                    with ZipFile(archive) as bundle:
                        members = [item for item in bundle.namelist() if not item.endswith("/cudnn64_9.dll")]
                        bundle.extractall(site, members)
                case "model":
                    with ZipFile(archive) as bundle:
                        directory = archive.stem
                        keywords = ("README.md", "sentencepiece.model", "model/config.json",
                                    "model/model.bin", "model/shared_vocabulary.json")
                        bundle.extractall(models, [f"{directory}/{name}" for name in keywords])
                case "license":
                    shutil.copyfile(archive, licenses / archive.name)
                case _:
                    raise ValueError(f"Unknown asset type: {asset['type']}")
        (python / "python313._pth").write_text("python313.zip\n.\nLib\\site-packages\n", encoding="ascii")
        shutil.copyfile(scripts / "local-translation-worker.py", worker / "worker.py")
        shutil.copyfile(scripts / "local-translation-assets.json", worker / "sources.json")
        worker.rename(output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--cache", type=Path, default=Path.home() / ".cache/pasto/translation")
    args = parser.parse_args()
    assemble(args.output.resolve(), args.cache.resolve())
