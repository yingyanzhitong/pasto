#!/usr/bin/env python3
"""校验实际 Windows 自包含目录及关键原生依赖的 PE 架构。"""

import argparse
import hashlib
import json
import struct
from pathlib import Path
from prepare_ocr import BINARIES, DOCUMENTS, MODELS, sha256


def machine_type(path):
    with path.open("rb") as binary:
        if binary.read(2) != b"MZ":
            raise ValueError(f"{path.name} 缺少 DOS 头")
        binary.seek(0x3C)
        offset = struct.unpack("<I", binary.read(4))[0]
        binary.seek(offset)
        if binary.read(4) != b"PE\0\0":
            raise ValueError(f"{path.name} 缺少 PE 头")
        return struct.unpack("<H", binary.read(2))[0]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    arguments = parser.parse_args()
    verify(arguments.directory.resolve())


def verify(directory):
    binaries = ["Pasto.exe", "pasto-mcp.exe", "e_sqlite3.dll", "coreclr.dll", "PresentationNative_cor3.dll", "wpfgfx_cor3.dll"]
    for name in binaries:
        path = directory / name
        if not path.is_file() or machine_type(path) != 0x8664:
            raise ValueError(f"缺少 x64 依赖 {name}")
    runtime = json.loads((directory / "Pasto.runtimeconfig.json").read_text(encoding="utf-8"))["runtimeOptions"]
    included = {framework["name"] for framework in runtime.get("includedFrameworks", [])}
    if not {"Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App"} <= included:
        raise ValueError("产物未包含所需 .NET 桌面运行时")
    dependencies = json.loads((directory / "Pasto.deps.json").read_text(encoding="utf-8"))
    if not dependencies["runtimeTarget"]["name"].endswith("/win-x64"):
        raise ValueError("依赖目标不是 win-x64")
    mcp_runtime = json.loads((directory / "pasto-mcp.runtimeconfig.json").read_text(encoding="utf-8"))["runtimeOptions"]
    runtime_versions = {framework["name"]: framework["version"] for framework in runtime["includedFrameworks"]}
    if mcp_runtime.get("includedFrameworks") != [{"name": "Microsoft.NETCore.App", "version": runtime_versions["Microsoft.NETCore.App"]}]:
        raise ValueError("MCP 与应用必须使用相同的自包含 .NET 运行时")
    if not (directory / "pasto-mcp.dll").is_file() or not (directory / "pasto-mcp.deps.json").is_file():
        raise ValueError("MCP 可执行文件缺少配套程序集或依赖清单")
    ocr = directory / "ocr"
    for name in BINARIES:
        path = ocr / name
        if not path.is_file() or machine_type(path) != 0x8664:
            raise ValueError(f"缺少 x64 OCR 依赖 {name}")
    for language, checksum in MODELS.items():
        path = ocr / "tessdata" / f"{language}.traineddata"
        if not path.is_file() or sha256(path) != checksum:
            raise ValueError(f"OCR 模型校验失败 {language}")
    if not all((ocr / name).is_file() for name in (*DOCUMENTS, "SOURCE.txt")):
        raise ValueError("OCR 产物缺少配置或来源说明")
    dictionary = directory / "Dictionary"
    for name in ("english.sqlite", "chinese.sqlite"):
        path = dictionary / name
        if not path.is_file():
            raise ValueError(f"缺少离线词库 {name}")
        with path.open("rb") as database:
            if database.read(16) != b"SQLite format 3\0":
                raise ValueError(f"离线词库格式错误 {name}")
    if not all((dictionary / name).is_file() for name in ("WordNet-LICENSE.txt", "CC-BY-SA-4.0.txt", "SOURCES.txt")):
        raise ValueError("离线词库缺少许可或来源说明")
    translation = directory / "translation"
    python = translation / "python/python.exe"
    if not python.is_file() or machine_type(python) != 0x8664:
        raise ValueError("离线翻译缺少 x64 运行时")
    for name in ("worker.py", "sources.json", "licenses/cc-by-LICENSE.txt"):
        if not (translation / name).is_file():
            raise ValueError(f"离线翻译组件缺少 {name}")
    for pair in ("en_zh", "zh_en"):
        model = translation / "models" / f"translate-{pair}-1_9"
        if not all((model / name).is_file() for name in (
            "sentencepiece.model", "model/config.json", "model/model.bin", "model/shared_vocabulary.json", "README.md"
        )):
            raise ValueError(f"离线翻译缺少模型 {pair}")
    for binary in translation.rglob("*"):
        if binary.suffix.lower() in (".dll", ".pyd") and machine_type(binary) != 0x8664:
            raise ValueError(f"离线翻译组件架构错误 {binary.name}")
    files = sorted(path for path in directory.rglob("*") if path.is_file())
    result = {
        "passed": True,
        "architecture": "x64",
        "selfContained": True,
        "files": len(files),
        "sizeMiB": round(sum(path.stat().st_size for path in files) / 1024**2, 2),
        "exeSha256": hashlib.sha256((directory / "Pasto.exe").read_bytes()).hexdigest(),
    }
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
