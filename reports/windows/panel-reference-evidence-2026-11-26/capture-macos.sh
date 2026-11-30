#!/bin/bash
set -euo pipefail
evidence_dir="$(cd "$(dirname "$0")" && pwd)"
repo_root="$(cd "$evidence_dir/../../.." && pwd)"
replica_root="$repo_root/replica"
test_root="$(mktemp -d "${TMPDIR:-/tmp}/pasto-macos-reference.XXXXXX")"
trap 'rm -rf "$test_root"' EXIT
output_dir="${1:?请指定截图输出目录}"
mkdir -p "$output_dir"
output_dir="$(cd "$output_dir" && pwd)"
source "$replica_root/Tests/Native/build-support.sh"
prepare_native_test_core
ui_sources=("$replica_root/Sources/Pasto/UI/"*.swift)
if [[ "${PASTO_REFERENCE_PANEL_REVERSAL:-}" == 1 ]]; then
  # Keep the real controller transition while routing its window offscreen.
  python3 - "$replica_root/Sources/Pasto/UI/ReplicaUIController.swift" "$test_root/ReplicaUIController.swift" <<'PY'
from pathlib import Path
import sys

source = Path(sys.argv[1]).read_text()
begin, body = source.split("    func showPanel() {", 1)
motion, end = body.split("    private func panelDidChangeScreen()", 1)
for old, new in [
    ("let screenFrame = screen.frame", "let screenFrame = panel.frame"),
    ("mainWindowController?.showWindow(nil)", "panel.orderBack(nil)"),
]:
    assert motion.count(old) == 1, old
    motion = motion.replace(old, new)
Path(sys.argv[2]).write_text(begin + "    func showPanel() {" + motion + "    private func panelDidChangeScreen()" + end)
PY
  for index in "${!ui_sources[@]}"; do
    if [[ "${ui_sources[$index]}" == */ReplicaUIController.swift ]]; then
      ui_sources[$index]="$test_root/ReplicaUIController.swift"
    fi
  done
fi
compile_native_test_harness macos-parity-reference \
  -j 4 -F "$binary_root" -framework Sparkle -Xlinker -rpath -Xlinker "$binary_root" \
  "${ui_sources[@]}" \
  "$replica_root/Sources/Pasto/ICloudDriveSyncController.swift" \
  "$replica_root/Sources/Pasto/SourceAppColor.swift" \
  "$replica_root/Sources/Pasto/WindowSharingPolicy.swift" \
  "$replica_root/Sources/Pasto/BackgroundService.swift" \
  "$evidence_dir/CaptureMacReferences.swift"
NSUnbufferedIO=YES "$test_harness" "$output_dir"
