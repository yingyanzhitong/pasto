#!/usr/bin/env python3
"""Exercise the Windows x64 offline translation runtime from a published or installed directory."""

import argparse
import json
import subprocess
from pathlib import Path


def test(directory):
    requests = [
        {"source": "en", "target": "zh", "text": "The clipboard keeps a history of what you copy."},
        {"source": "zh", "target": "en", "text": "剪贴板保存你复制过的内容。"},
    ]
    result = subprocess.run(
        [str(directory / "python/python.exe"), "-B", str(directory / "worker.py"), str(directory / "models")],
        input="".join(json.dumps(request) + "\n" for request in requests), encoding="utf-8",
        cwd=directory, capture_output=True, check=True, timeout=45,
    )
    replies = [json.loads(line) for line in result.stdout.splitlines()]
    if len(replies) != 2 or "剪贴板" not in replies[0].get("text", "") or "clipboard" not in replies[1].get("text", "").lower():
        raise RuntimeError(f"Windows offline translation smoke test failed: {replies}")
    print("Windows x64 offline translation: en→zh, zh→en passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    test(parser.parse_args().directory.resolve())
