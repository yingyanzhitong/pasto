#!/usr/bin/env python3
"""将已锁定的 Windows OCR 程序及模型放入发布目录。"""
import argparse
import hashlib
import shutil
import subprocess
from pathlib import Path
from urllib.request import urlopen

UPSTREAM = "https://github.com/tesseract-ocr/tesseract/releases/download/5.5.3/tesseract-ocr-w64-setup-5.5.3.20260724.exe"
UPSTREAM_SHA256 = "bee9e3434bd94fd65387d9be28cd467a41f61b1275383b55b0f59a1331270ae4"
MODELS = {
    "eng": "7d4322bd2a7749724879683fc3912cb542f19906c83bcc1a52132556427170b2",
    "chi_sim": "a5fcb6f0db1e1d6d8522f39db4e848f05984669172e584e8d76b6b3141e1f730",
    "chi_tra": "529c5b5797d64b126065cd55f2bb4c7fd7b15790798091b1ff259941a829330b",
}
MODEL_ROOT = "https://raw.githubusercontent.com/tesseract-ocr/tessdata_fast/4.1.0"
# PE import closure of tesseract.exe in the pinned archive, excluding Windows system libraries.
BINARIES = tuple("""
tesseract.exe libtesseract-5.dll libleptonica-6.dll libLerc.dll libarchive-13.dll
libb2-1.dll libbrotlicommon.dll libbrotlidec.dll libbz2-1.dll libcurl-4.dll
libdeflate.dll libexpat-1.dll libgcc_s_seh-1.dll libgif-7.dll libiconv-2.dll
libidn2-0.dll libintl-8.dll libjbig-0.dll libjpeg-8.dll liblz4.dll liblzma-5.dll
libopenjp2-7.dll libpng16-16.dll libpsl-5.dll libsharpyuv-0.dll libssh2-1.dll
libstdc++-6.dll libtiff-6.dll libunistring-5.dll libwebp-7.dll libwebpmux-3.dll
libwinpthread-1.dll libzstd.dll zlib1.dll
""".split())
DOCUMENTS = ("doc/AUTHORS", "doc/LICENSE", "doc/README.md", "tessdata/configs/tsv", "tessdata/configs/hocr")


def sha256(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def download(url, checksum, cache):
    output = cache / url.rsplit("/", 1)[-1]
    if output.exists() and sha256(output) == checksum:
        return output
    with urlopen(url, timeout=90) as network, output.with_suffix(".download").open("wb") as temporary:
        shutil.copyfileobj(network, temporary)
    temporary = output.with_suffix(".download")
    if sha256(temporary) != checksum:
        raise ValueError(f"OCR 下载校验失败 {output.name}")
    temporary.replace(output)
    return output


def prepare(payload, cache):
    ocr = payload.resolve() / "ocr"
    cache.mkdir(parents=True, exist_ok=True)
    archive = download(UPSTREAM, UPSTREAM_SHA256, cache)
    extractor = shutil.which("7zz") or shutil.which("7z")
    if extractor is None:
        installed = Path(r"C:\Program Files\7-Zip\7z.exe")
        if installed.is_file():
            extractor = str(installed)
        else:
            raise RuntimeError("构建 OCR 组件需要 7-Zip。")
    subprocess.run([extractor, "x", "-y", f"-o{ocr}", str(archive), *BINARIES, *DOCUMENTS],
                   stdout=subprocess.DEVNULL, check=True)
    for language, checksum in MODELS.items():
        model = download(f"{MODEL_ROOT}/{language}.traineddata", checksum, cache)
        shutil.copyfile(model, ocr / "tessdata" / model.name)
    (ocr / "SOURCE.txt").write_text(
        f"Tesseract 5.5.3 Windows build from UB Mannheim (unmodified)\n{UPSTREAM}\nSHA-256 {UPSTREAM_SHA256}\n"
        "Tesseract source and Apache-2.0 license: https://github.com/tesseract-ocr/tesseract/tree/5.5.3\n"
        "Leptonica source and license: https://github.com/DanBloomberg/leptonica\n"
        "Build dependency sources and license metadata: https://github.com/msys2/MINGW-packages\n"
        "GCC runtime license and exception: https://www.gnu.org/licenses/gcc-exception-3.1.html\n"
        f"Unmodified tessdata_fast models (Apache-2.0): {MODEL_ROOT}\n", encoding="utf-8")
    print(f"OCR 组件已准备至 {ocr}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("payload", type=Path)
    parser.add_argument("--cache", type=Path, default=Path.home() / ".cache" / "pasto" / "ocr")
    args = parser.parse_args()
    prepare(args.payload, args.cache)
