#!/usr/bin/env bash
# Aurora V11.1: forward verified device-binding proof from gateway to menu.
# Only changes the final success response in /opt/aurora-license-gateway/server.mjs.
set -Eeuo pipefail
umask 077
if [[ $(id -u) -ne 0 ]]; then echo 'Run as root on the Aurora VPS' >&2; exit 1; fi
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
GW=/opt/aurora-license-gateway/server.mjs
[[ -f "$GW" ]] || { echo "Not found: $GW" >&2; exit 1; }
node --check "$HERE/license-gateway/server.mjs"
node "$HERE/tests/test_v11_gateway.mjs"
STAMP="$(date -u +%Y%m%d_%H%M%S)"
BACKUP="${GW}.before_v11_1_${STAMP}"
cp -p "$GW" "$BACKUP"
echo "Backup: $BACKUP"
RESTORE=1
rollback() {
  local code=$?
  trap - ERR
  if [[ $RESTORE == 1 ]]; then
    echo 'ERROR during V11.1 install: restoring old gateway' >&2
    cp -p "$BACKUP" "$GW"
    systemctl restart aurora-license || true
  fi
  exit "$code"
}
trap rollback ERR
python3 - "$GW" <<'PY'
import os, pathlib, stat, sys, tempfile
path=pathlib.Path(sys.argv[1])
content=path.read_text()
old="    return send(res, 200, { valid: true, status: 'active', expires_at: result.expires_at });"
new="    // Forward device proof only after upstream device_bound === true was checked above.\n    return send(res, 200, { valid: true, status: 'active', device_bound: true, expires_at: result.expires_at });"
if content.count(old)==1:
    content=content.replace(old,new)
elif content.count("return send(res, 200, { valid: true, status: 'active', device_bound: true, expires_at: result.expires_at });")==1 and content.count(old)==0:
    print('Gateway already patched, checking service.')
    sys.exit(0)
else:
    raise SystemExit('V11 gateway success response not recognized; refusing modification')
fd, tmp=tempfile.mkstemp(prefix='.v11_1_gateway_',dir=str(path.parent))
try:
    with os.fdopen(fd,'w') as f:
        f.write(content)
        f.flush()
        os.fsync(f.fileno())
    st=path.stat()
    os.chmod(tmp,stat.S_IMODE(st.st_mode))
    os.chown(tmp,st.st_uid,st.st_gid)
    os.replace(tmp,path)
except BaseException:
    if os.path.exists(tmp):os.unlink(tmp)
    raise
print('PATCHED: gateway now returns device_bound:true only for verified iOS device')
PY
node --check "$GW"
systemctl restart aurora-license
healthy=0
for i in $(seq 1 20); do
  if systemctl is-active --quiet aurora-license && curl -fsS --max-time 2 http://127.0.0.1:3887/health >/dev/null 2>&1; then healthy=1; break; fi
  sleep 1
done
[[ "$healthy" == 1 ]] || { echo 'Gateway health check failed' >&2; false; }
RESTORE=0
trap - ERR
printf '\nSUCCESS: V11.1 gateway response fixed; Aurora website/proxy/menu files untouched.\n'
printf 'Retry the SAME license key on the original bound iPhone (do not Reset HWID).\n'
