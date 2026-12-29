#!/usr/bin/env bash
# Builds the game and runs its automatic test. Usage: selftest.sh <folder for screenshots and log>
# Works on the copy of the project this file belongs to.
set -u
[ $# -eq 1 ] || { echo "usage: selftest.sh <output folder>"; exit 2; }
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../../.." && pwd)"
mkdir -p "$1" && out="$(cd "$1" && pwd)" || exit 2
command -v cygpath >/dev/null && out="$(cygpath -m "$out")"

godot="${GODOT:-}"
if [ -z "$godot" ]; then
  godot="$(find "$HOME" -maxdepth 5 -type f \( -name 'Godot_v4*mono*console.exe' -o -name 'Godot_v4*mono_linux*' \) -not -name '*.zip' 2>/dev/null | sort -V | tail -1)"
fi
[ -f "$godot" ] || { echo "Godot not found: set GODOT to the .NET version of the executable"; exit 2; }

dotnet build "$root/game" --nologo -v quiet || { echo "RESULT: the build failed"; exit 1; }

# Old screenshots must not pass for new ones.
rm -f "$out"/g[0-9]*.png "$out/selftest.log"
timeout 180 "$godot" --path "$root/game" -- --selftest "$out" 2>&1 | tee "$out/selftest.log"
code=${PIPESTATUS[0]}

passed=$(grep -c '^ok ' "$out/selftest.log")
failed=$(grep -c '^FAIL ' "$out/selftest.log")
errors=$(grep -c 'ERROR:' "$out/selftest.log")
echo "RESULT: $passed passed, $failed failed, $errors engine errors, exit code $code, output in $out"
[ "$code" -eq 0 ] && [ "$passed" -gt 0 ] && [ "$failed" -eq 0 ] && [ "$errors" -eq 0 ]
