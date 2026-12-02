#!/usr/bin/env bash
# Optional deploy after *successful* build + website/gateway rollout.
set -euo pipefail
umask 077
PROJECT=/root/AuroraBuild/menu
SOURCE="$PROJECT/source/dist/Assembly-CSharp-patch.bytes"
TARGET=/root/auroraios/data/modes/mod_menu/assembly.txt
if [[ ! -s "$SOURCE" || ! -f "$TARGET" ]]; then
  echo 'Missing newly built .bytes or current assembly.txt; refusing' >&2; exit 1
fi
python3 - "$SOURCE" "$TARGET" <<'PY'
import os, sys, hashlib, time, tempfile, shutil
source, target=sys.argv[1:]
with open(source,'rb') as f: data=f.read()
if len(data)<100000 or data[:8]!=bytes.fromhex('cba2b40db219a366'):
    raise SystemExit('Invalid or unexpectedly small IFix .bytes; no overwrite')
backup=target+'.before_v11_'+time.strftime('%Y%m%d_%H%M%S',time.gmtime())
shutil.copy2(target,backup)
newpath=None
try:
    with tempfile.NamedTemporaryFile(mode='w',encoding='ascii',dir=os.path.dirname(target),prefix='.assembly-v11-',delete=False) as f:
        newpath=f.name
        f.write(data.hex())
        f.flush();os.fsync(f.fileno())
    os.chmod(newpath,0o600)
    os.replace(newpath,target)
except Exception:
    if newpath and os.path.exists(newpath):os.unlink(newpath)
    raise
print('Deployed:',len(data),'bytes; SHA256',hashlib.sha256(data).hexdigest())
print('Backup:',backup)
print('Proxy hot-reloads assembly.txt on the next matching request.')
PY
