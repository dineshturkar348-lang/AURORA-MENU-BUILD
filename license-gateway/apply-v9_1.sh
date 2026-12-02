#!/usr/bin/env bash
set -euo pipefail
if (( EUID != 0 )); then echo 'Run as root.' >&2; exit 1; fi
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TARGET='/opt/aurora-license-gateway/server.mjs'
[[ -f "$TARGET" ]] || { echo "Active gateway missing: $TARGET" >&2; exit 1; }
node --check "$HERE/server.mjs"
node "$HERE/test-gateway.mjs"
STAMP="$(date +%Y%m%d_%H%M%S)"
BACKUP="${TARGET}.before-v9_1.${STAMP}"
cp -p "$TARGET" "$BACKUP"
install -m 0644 "$HERE/server.mjs" "$TARGET"
if ! systemctl restart aurora-license; then
  cp -p "$BACKUP" "$TARGET"
  systemctl restart aurora-license || true
  echo "Restart failed; restored $BACKUP" >&2
  exit 1
fi
if ! curl --fail --silent --show-error --max-time 5 http://127.0.0.1:3887/health; then
  cp -p "$BACKUP" "$TARGET"
  systemctl restart aurora-license || true
  echo "Health failed; restored $BACKUP" >&2
  exit 1
fi
printf '\nUpdated live gateway. Backup: %s\n' "$BACKUP"
printf 'Environment credentials, nginx configuration and SSL are unchanged.\n'
