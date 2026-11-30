#!/usr/bin/env python3
"""在 macOS 或 Linux 宿主构建固定槽位的 Windows 桌面测试盘。"""

import argparse
import fcntl
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import xml.etree.ElementTree as ET


WINDOWS = Path(__file__).resolve().parents[1]
MAX_MEDIA = 2 * 1024**3
MEDIA_OVERHEAD = 16 * 1024**2
DISK_RESERVE = 1024**3
TEST_FILES = (
    "Pasto.Windows.Tests.dll", "Pasto.Windows.Tests.exe",
    "Pasto.Windows.Tests.deps.json", "Pasto.Windows.Tests.runtimeconfig.json",
)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def archive_digest(archive, name):
    with subprocess.Popen(
        ["7zz", "x", "-so", "-spd", str(archive), name], stdout=subprocess.PIPE,
    ) as extract:
        rendered = hashlib.file_digest(extract.stdout, "sha256").hexdigest()
        if extract.wait() or rendered == hashlib.sha256(b"").hexdigest():
            raise ValueError(f"无法从 {archive.name} 读取 {name}")
        return rendered


def ensure_unmounted(output):
    if output.is_symlink():
        raise ValueError(f"测试盘路径不能是符号链接：{output}")
    if output.exists():
        use = subprocess.run(["lsof", "-t", str(output)], capture_output=True)
        if use.returncode != 1 or use.stdout or use.stderr:
            raise ValueError(f"测试盘正在使用或无法检查。请从虚拟机弹出后重试：{output}")


def build(output_dir, installer, tests, baseline):
    output = output_dir / "pasto-qa-current.iso"
    staging = output_dir / ".pasto-qa-build"
    owner = staging / ".pasto-qa-work"
    if staging.is_symlink():
        raise ValueError(f"临时路径不能是符号链接：{staging}")
    if staging.exists():
        if not owner.is_file() or owner.is_symlink():
            raise ValueError(f"临时路径已被占用：{staging}")
        shutil.rmtree(staging)
    ensure_unmounted(output)
    files = {
        "setup.exe": installer,
        "run.ps1": WINDOWS / "scripts/run-qa.ps1",
        "test-installer.ps1": WINDOWS / "scripts/test-installer.ps1",
        **{name: tests / name for name in TEST_FILES},
    }
    if baseline:
        files["baseline.exe"] = baseline
        for name in ("Microsoft.Windows.SDK.NET.dll", "WinRT.Runtime.dll", "UglyToad.PdfPig.dll"):
            files[name] = tests / name
        files.update({path.name: path for path in tests.glob("UglyToad.PdfPig.*.dll")})
    for path in files.values():
        if not path.is_file():
            raise ValueError(f"缺少测试盘所需文件：{path}")
    estimate = sum(path.stat().st_size for path in files.values()) + MEDIA_OVERHEAD
    if estimate > MAX_MEDIA:
        raise ValueError("测试盘预计超过 2 GiB，请检查打包输入。")
    if shutil.disk_usage(output_dir).free < estimate + DISK_RESERVE:
        raise ValueError("生成测试盘后的可用空间预计不足 1 GiB。")
    app_hashes = {name: digest(tests / name) for name in ("Pasto.dll", "Pasto.Core.dll")}
    for name, expected in app_hashes.items():
        if archive_digest(installer, name) != expected:
            raise ValueError(f"{name} 与安装包版本不一致，请重新编译 Windows 测试工程。")

    staging.mkdir()
    try:
        owner.touch()
        media = staging / "media"
        media.mkdir()
        for name, source in files.items():
            (media / name).symlink_to(source.resolve(strict=True))
        manifest = {"sha256": {name: digest(source) for name, source in sorted(files.items())},
                    "installed": app_hashes}
        (media / "qa-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
        pending = staging / output.name
        subprocess.run(["mkisofs", "-quiet", "-f", "-V", "PASTOQA", "-J", "-r",
                        "-iso-level", "3", "-o", str(pending), str(media)], check=True)
        if pending.stat().st_size > MAX_MEDIA:
            raise ValueError("测试盘超过 2 GiB。")
        subprocess.run(["7zz", "t", "-bso0", str(pending)], check=True)
        for name, expected in manifest["sha256"].items():
            if archive_digest(pending, name) != expected:
                raise ValueError(f"测试盘文件哈希不匹配：{name}")
        ensure_unmounted(output)
        pending.replace(output)
    finally:
        if staging.is_dir():
            shutil.rmtree(staging)
    print(f"{output} ({output.stat().st_size:,} bytes, SHA256 {digest(output)})")


def main():
    version = ET.parse(WINDOWS / "src/Pasto.Windows/Pasto.Windows.csproj").findtext("PropertyGroup/Version")
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--installer", type=Path,
                        default=WINDOWS / f"dist/Pasto-Windows-{version}-x64-Setup.exe")
    parser.add_argument("--tests", type=Path, default=WINDOWS / (
        "tests/Pasto.Windows.Tests/bin/Release/net10.0-windows10.0.19041.0/win-x64"))
    parser.add_argument("--output-dir", type=Path,
                        default=Path.home() / ".local/share/pasto-qa/windows11-arm64")
    parser.add_argument("--baseline", type=Path, help="可选，仅对比时放入一个基线安装包。")
    args = parser.parse_args()
    try:
        args.output_dir.mkdir(parents=True, exist_ok=True)
        output_dir = args.output_dir.resolve()
        with (output_dir / ".pasto-qa.lock").open("a") as lock:
            try:
                fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError as error:
                raise ValueError("另一个测试盘构建正在运行。") from error
            build(output_dir, args.installer.resolve(), args.tests.resolve(),
                  args.baseline.resolve() if args.baseline else None)
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        parser.exit(1, f"{error}\n")


if __name__ == "__main__":
    main()
