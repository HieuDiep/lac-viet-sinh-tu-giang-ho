#!/usr/bin/env bash
# Renders a top-down preview of the Hạ Long map (terrain colours, hillshade, water, landmarks, placements, spawns)
# from the pure map logic, without Unity. Needs mono (mcs) and python3 with numpy + pillow.
# Usage: Tools/MapPreview/run_map_preview.sh [out.png]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$(realpath -m "${1:-$ROOT/Logs/map_preview.png}")"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
cd "$WORK"
mcs -langversion:7.2 -target:library -out:UnityEngine.dll "$ROOT/Tools/LogicTests/UnityShim.cs"
mcs -langversion:7.2 -r:UnityEngine.dll -out:preview.exe "$ROOT"/Assets/_Project/Scripts/World/Logic/*.cs "$ROOT/Tools/MapPreview/MapPreview.cs"
mono preview.exe
mkdir -p "$(dirname "$OUT")"
python3 "$ROOT/Tools/MapPreview/render_map.py" "$OUT" "$ROOT"
echo "Preview: $OUT"
