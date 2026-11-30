#!/usr/bin/env python3
"""用 NSIS 将已验证的 win-x64 自包含目录封装为当前用户安装程序。"""
import argparse
import hashlib
import os
from pathlib import Path
from importlib.util import module_from_spec, spec_from_file_location
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


def nsis_literal(value):
    return str(value).replace("$", "$$").replace('"', '$\\"')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--payload", type=Path, default=ROOT / "dist/win-x64")
    parser.add_argument("--output-dir", type=Path, default=ROOT / "dist")
    nsis = shutil.which("makensis")
    if not nsis and os.name == "nt":
        candidate = Path(os.environ.get("ProgramFiles(x86)", r"C:\Program Files (x86)")) / "NSIS/makensis.exe"
        if candidate.is_file():
            nsis = str(candidate)
    parser.add_argument("--makensis", default=nsis)
    args = parser.parse_args()
    if not args.makensis:
        parser.error("找不到 makensis。请安装 NSIS 3 并加入 PATH，或指定 --makensis。")
    spec = spec_from_file_location("verify_publish", ROOT / "scripts/verify-publish.py")
    verifier = module_from_spec(spec)
    spec.loader.exec_module(verifier)
    payload = args.payload.resolve()
    verifier.verify(payload)
    version = ET.parse(ROOT / "src/Pasto.Windows/Pasto.Windows.csproj").findtext("PropertyGroup/Version")
    args.output_dir.mkdir(parents=True, exist_ok=True)
    output = args.output_dir.resolve() / f"Pasto-Windows-{version}-x64-Setup.exe"
    with tempfile.TemporaryDirectory(prefix="pasto-installer-") as temporary:
        include = Path(temporary) / "uninstall-files.nsh"
        files = sorted(path for path in payload.rglob("*") if path.is_file())
        lines = [f'Delete "$INSTDIR\\{nsis_literal(path.relative_to(payload).as_posix().replace(chr(47), chr(92)))}"' for path in files]
        directories = sorted((path for path in payload.rglob("*") if path.is_dir()), key=lambda path: len(path.parts), reverse=True)
        lines += [f'RMDir "$INSTDIR\\{nsis_literal(path.relative_to(payload).as_posix().replace(chr(47), chr(92)))}"' for path in directories]
        include.write_text("\n".join(lines) + "\n", encoding="utf-8-sig")
        prefix = "/" if os.name == "nt" else "-"
        defines = {
            "VERSION": version,
            "OUTPUT": output,
            "PAYLOAD": payload,
            "APP_ICON": ROOT / "src/Pasto.Windows/Assets/Pasto.ico",
            "UNINSTALL_FILES": include,
        }
        subprocess.run([args.makensis, f"{prefix}V2", *[f"{prefix}D{key}={value}" for key, value in defines.items()],
                        str(ROOT / "installer/Pasto.nsi")], check=True)
    if verifier.machine_type(output) != 0x14C:
        raise ValueError("安装引导程序不是预期的 NSIS PE 格式")
    checksum = hashlib.sha256(output.read_bytes()).hexdigest()
    output.with_suffix(output.suffix + ".sha256").write_text(f"{checksum}  {output.name}\n", encoding="utf-8")
    print(f"已生成 {output}（{output.stat().st_size / 1024**2:.2f} MiB）")
    print(f"SHA256 {checksum}")


if __name__ == "__main__":
    main()
