#!/bin/zsh
set -euo pipefail
cd "$(dirname "$0")"
for command in node csc mono; do
  if ! command -v "$command" >/dev/null 2>&1; then
    echo "ERROR: $command tak dijumpai. Install Homebrew, Node.js dan Mono dahulu."
    echo "brew install node mono"
    exit 1
  fi
done
node source/build.cjs toolchain
node source/package.cjs
node source/test.cjs --quick
printf '\nBuild siap. Output: %s\n' "$(pwd)/source/dist/Assembly-CSharp-patch.bytes"
