#!/usr/bin/env bash
# Aurora V11 rollout: 1 key entered on website and in-game, one bound iOS ID.
set -Eeuo pipefail
umask 077
if [[ ${EUID:-$(id -u)} -ne 0 ]]; then echo 'Run as root' >&2; exit 1; fi
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
SITE=/root/auroraios
MENU=/root/AuroraBuild/menu
GW=/opt/aurora-license-gateway/server.mjs
if [[ ! -f "$SITE/main.py" || ! -f "$SITE/scripts/proxy.py" || ! -f "$GW" ]]; then
  echo 'Website, proxy or V9 gateway missing; refusing to overwrite' >&2; exit 1
fi
python3 "$HERE/website/apply-v11.py" "$SITE" --check
AURORA_V11_TEST_SITE="$SITE" python3 "$HERE/tests/test_v11_site.py"
node --check "$HERE/license-gateway/server.mjs"
node "$HERE/tests/test_v11_gateway.mjs"

BACKUP="/root/aurora-v11-backup-$(date -u +%Y%m%d_%H%M%S)"
mkdir -m 0700 "$BACKUP"
cp -p "$SITE/main.py" "$BACKUP/main.py"
cp -p "$SITE/scripts/proxy.py" "$BACKUP/proxy.py"
cp -p "$GW" "$BACKUP/gateway.mjs"
# Back up databases without writing new credentials to files or terminal.
if [[ -d "$SITE/db" ]]; then cp -a "$SITE/db" "$BACKUP/db"; fi
printf 'Backups saved at %s\n' "$BACKUP"
ROLLBACK_REQUIRED=1
rollback() {
  local code=$?
  trap - ERR
  if [[ "$ROLLBACK_REQUIRED" == 1 ]]; then
    echo 'ERROR: installation failed, restoring original code and restarting services.' >&2
    cp -p "$BACKUP/main.py" "$SITE/main.py"
    cp -p "$BACKUP/proxy.py" "$SITE/scripts/proxy.py"
    cp -p "$BACKUP/gateway.mjs" "$GW"
    systemctl restart auroraios || true
    systemctl restart aurora-license || true
    echo "Backups (including DB snapshot): $BACKUP" >&2
  fi
  exit "$code"
}
trap rollback ERR
python3 "$HERE/website/apply-v11.py" "$SITE"
"$SITE/.venv/bin/python" -m py_compile "$SITE/main.py" "$SITE/scripts/proxy.py"
install -m 0644 "$HERE/license-gateway/server.mjs" "$GW"
node --check "$GW"
systemctl restart auroraios
systemctl restart aurora-license
healthy=0
for i in $(seq 1 25); do
  if systemctl is-active --quiet auroraios &&
     curl -fsS --max-time 2 http://127.0.0.1:3887/health >/dev/null 2>&1; then
      healthy=1; break
  fi
  sleep 1
done
if [[ $healthy != 1 ]]; then
  echo 'Website or gateway did not become healthy' >&2
  journalctl -u aurora-license -n 20 --no-pager >&2 || true
  journalctl -u auroraios -n 20 --no-pager >&2 || true
  false
fi
ROLLBACK_REQUIRED=0
trap - ERR
printf '\nSUCCESS: V11 website + proxy + gateway installed. Backup: %s\n' "$BACKUP"
printf 'Next: build menu using patched source/AuroraLicense.cs with csc on VPS.\n'
printf 'Do not test a real key with a made-up device_hash (would permanently bind it)!\n'
