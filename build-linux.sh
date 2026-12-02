#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
for tool in node mono; do
  command -v "$tool" >/dev/null 2>&1 || { echo "Missing $tool"; exit 1; }
done
if command -v csc >/dev/null 2>&1; then
  export CSC="$(command -v csc)"
elif command -v mono-csc >/dev/null 2>&1; then
  export CSC="$(command -v mono-csc)"
else
  echo "Missing C# compiler (install mono-devel)"; exit 1
fi
node source/build.cjs toolchain
node source/package.cjs
node source/test.cjs --quick
printf '\nOutput: %s\n' "$(pwd)/source/dist/Assembly-CSharp-patch.bytes"
