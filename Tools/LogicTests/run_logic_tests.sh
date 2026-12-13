#!/usr/bin/env bash
# Runs the pure-logic EditMode tests (Combat + AI + Progression + Beasts + World map) WITHOUT Unity, under mono, using a small managed
# stand-in for UnityEngine math (UnityShim.cs). This is an early check only: the official evidence is
# still Unity Test Runner (EditMode + PlayMode). Needs: mono (mcs), curl, unzip.
# Usage: Tools/LogicTests/run_logic_tests.sh [output.xml]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
OUT="$(realpath -m "${1:-$ROOT/Logs/logic-tests.xml}")"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
cd "$WORK"
for pkg in nunit nunitlite; do
  curl -sSLo "$pkg.nupkg" "https://api.nuget.org/v3-flatcontainer/$pkg/3.13.3/$pkg.3.13.3.nupkg"
  mkdir -p "$pkg" && (cd "$pkg" && unzip -qo "../$pkg.nupkg")
  cp "$pkg"/lib/net45/*.dll .
done
S="$ROOT/Assets/_Project/Scripts"; T="$ROOT/Assets/_Project/Tests"
mcs -langversion:7.2 -target:library -out:UnityEngine.dll "$ROOT/Tools/LogicTests/UnityShim.cs"
echo 'public static class Program { public static int Main(string[] a) => new NUnitLite.AutoRun(typeof(Program).Assembly).Execute(a); }' > Main.cs
mcs -langversion:7.2 -nowarn:0649,0414,0169 -out:LogicTests.exe -r:UnityEngine.dll -r:nunit.framework.dll -r:nunitlite.dll \
  "$S"/Core/*.cs "$S"/Combat/Config/*.cs "$S"/Combat/Logic/*.cs "$S/Weapons/WeaponInventory.cs" \
  "$S/AI/BotConfig.cs" "$S/AI/BotBrain.cs" "$S/Player/MovementConfig.cs" "$ROOT/Tools/LogicTests/MovementMathStub.cs" \
  "$S"/Progression/Config/*.cs "$S"/Progression/Logic/*.cs \
  "$S/Beasts/BeastConfig.cs" "$S/Beasts/BeastBrain.cs" "$S/Beasts/BeastPresets.cs" "$S"/World/Logic/*.cs \
  "$T"/Combat/EditMode/*.cs "$T"/AI/EditMode/*.cs "$T"/Survival/EditMode/*.cs "$T"/World/EditMode/*.cs Main.cs
mkdir -p "$(dirname "$OUT")"
LACVIET_ROOT="$ROOT" mono LogicTests.exe --result="$OUT"
