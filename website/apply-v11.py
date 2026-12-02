#!/usr/bin/env python3
"""Patch only the website's device-validation endpoint, reset handling and proxy IP gate.
Refuses to overwrite unknown source. Keeps the rest of Aurora unchanged.
"""
import argparse
import ast
from pathlib import Path
from datetime import datetime, timezone

ROUTE = '''

# AURORA_V11_DEVICE_BIND_START
@app.route('/api/v1/validate-device', methods=['POST'])
def api_validate_device_v11():
    """One license shared by website and iOS; only the first iOS device binds it.

    Admin-authenticated gateway endpoint. It does not accept an IP provided by
    the caller: the proxy performs its own IP verification against connected_ips.
    """
    _, err = _require_api_auth()
    if err:
        return err
    payload = request.get_json(silent=True) or {}
    if not isinstance(payload, dict):
        return jsonify({'success': False, 'valid': False, 'error': 'invalid_request'}), 400
    key = payload.get('key')
    device_hash = payload.get('device_hash')
    if not isinstance(key, str) or len(key) > 128 or not re.fullmatch(r'AUR-[A-Z0-9]+(?:-[A-Z0-9]+)+', key):
        return jsonify({'success': False, 'valid': False, 'error': 'invalid_key'}), 400
    if not isinstance(device_hash, str) or not re.fullmatch(r'[0-9a-f]{64}', device_hash):
        return jsonify({'success': False, 'valid': False, 'error': 'invalid_device'}), 400
    if _is_key_revoked(key):
        return jsonify({'success': True, 'valid': False, 'error': 'revoked'})

    # Same lock as the pre-existing first-use timer. Single process, durable DB.
    with _api_license_validation_lock:
        keys = load_json('keys')
        record = keys.get(key)
        if not isinstance(record, dict) or record.get('type') != 'normal':
            return jsonify({'success': True, 'valid': False, 'error': 'invalid_key'})
        if record.get('blacklisted') or record.get('status') not in (None, '', 'active'):
            return jsonify({'success': True, 'valid': False, 'error': 'inactive'})

        # Website verify-IP step must already have happened for this same key.
        verified = load_json('connected_ips')
        if not isinstance(verified, dict) or not any(
                isinstance(v, dict) and v.get('connected') is True and v.get('key') == key
                for v in verified.values()):
            return jsonify({'success': True, 'valid': False, 'error': 'ip_not_verified',
                            'message': 'Verify IP on website first'})

        old = record.get('menu_device_hash')
        if old is not None and not isinstance(old, str):
            return jsonify({'success': False, 'valid': False, 'error': 'corrupt_binding'}), 503
        if old and not secrets.compare_digest(old, device_hash):
            return jsonify({'success': True, 'valid': False, 'error': 'device_mismatch',
                            'message': 'Key already bound to another iOS device'})
        if not record.get('expires_at'):
            if not _api_start_license_timer(record):
                return jsonify({'success': False, 'valid': False, 'error': 'expiry_unavailable'}), 422
        try:
            expires = datetime.fromisoformat(str(record['expires_at']).replace('Z', '+00:00'))
            if expires.tzinfo is None:
                expires = expires.replace(tzinfo=UTC)
        except (ValueError, TypeError, OverflowError):
            return jsonify({'success': False, 'valid': False, 'error': 'invalid_expiry'}), 503
        if datetime.now(UTC) >= expires:
            return jsonify({'success': True, 'valid': False, 'error': 'expired'})

        if not old:
            record['menu_device_hash'] = device_hash
            record['menu_device_bound_at'] = datetime.now(UTC).isoformat()
        keys[key] = record
        save_json('keys', keys)
        persisted = load_json('keys').get(key)
        if not isinstance(persisted, dict) or persisted.get('menu_device_hash') != device_hash or persisted.get('expires_at') != record['expires_at']:
            return jsonify({'success': False, 'valid': False, 'error': 'persist_failed'}), 503

        return jsonify({'success': True, 'valid': True, 'status': 'active',
                        'device_bound': True, 'expires_at': record['expires_at']})
# AURORA_V11_DEVICE_BIND_END
'''

# The proxy's pre-existing find_connected helper matches only explicit connected IPs.
# Never allow arbitrary 'open_mode' or a private-IP wildcard to bypass verification.
PROXY_FUNCTION = '''    def _check_license(self, client_ip: str) -> bool:
        try:
            g = load_globals()
            if g.get('frozen'):
                self._write(f"LICENSE_DENIED: frozen ip={client_ip}")
                return False
            connection = find_connected(load_json('connected_ips'), client_ip)
            if not isinstance(connection, dict):
                self._write(f"LICENSE_DENIED: unverified ip={client_ip}")
                return False
            key = connection.get('key')
            if not isinstance(key, str) or not key or connection.get('connected') is not True:
                return False
            keys = load_json('keys')
            lic = keys.get(key)
            if not isinstance(lic, dict) or lic.get('type') != 'normal':
                return False
            if lic.get('blacklisted') or lic.get('status') != 'active':
                return False
            end = lic.get('expires_at')
            if not isinstance(end, str) or not end:
                return False
            try:
                expiry = datetime.fromisoformat(end.replace('Z', '+00:00'))
                if expiry.tzinfo is None:
                    expiry = expiry.replace(tzinfo=timezone.utc)
                if datetime.now(timezone.utc) >= expiry:
                    return False
            except (TypeError, ValueError, OverflowError):
                return False
            # Menu HWID is verified independently during in-game license entry.
            self._write(f"LICENSE_OK: verified ip={client_ip}")
            return True
        except Exception as exc:
            self._write(f"LICENSE_ERROR: {type(exc).__name__}")
            return False

'''

def modify_site(s):
    if 'AURORA_V11_DEVICE_BIND_START' in s:
        return s
    anchor = "@app.route('/api/v1/keys', methods=['GET'])"
    if s.count(anchor) != 1 or 'def _api_start_license_timer(' not in s:
        raise RuntimeError('Website is not the expected V9 first-use patched main.py; refusing')
    s = s.replace(anchor, ROUTE + '\n' + anchor, 1)
    # Both admin reset and API reset must clear the iOS device binding too.
    marker = "keys_db[key]['device_fp'] = None"
    if s.count(marker) != 2:
        raise RuntimeError('Expected two HWID reset handlers; refusing')
    import re as _re
    s = _re.sub(r"(?m)^([ ]+)keys_db\[key\]\['device_fp'\] = None$",
        lambda m: m.group(0) + '\n' + m.group(1) + "keys_db[key]['menu_device_hash'] = None\n" + m.group(1) + "keys_db[key]['menu_device_bound_at'] = None", s)
    # HWID reset revokes any old IP verification; user must verify again.
    reset_stamp = "keys_db[key]['hwid_reset_at'] = datetime.now(UTC).isoformat()"
    if s.count(reset_stamp) != 2:
        raise RuntimeError('Unexpected reset handler count; refusing')
    s = _re.sub(r"(?m)^([ ]+)" + _re.escape(reset_stamp) + r"$",
        lambda m: m.group(0) + '\n' + m.group(1) + "connected_ips_v11 = load_json('connected_ips')\n" +
            m.group(1) + "connected_ips_v11 = {ip: rec for ip, rec in connected_ips_v11.items() " +
            "if not (isinstance(rec, dict) and rec.get('key') == key)}\n" +
            m.group(1) + "save_json('connected_ips', connected_ips_v11)", s)
    return s

def modify_proxy(s):
    if 'AURORA_V11_PROXY_IP_GATE' in s:
        return s
    begin = '    def _check_license(self, client_ip: str) -> bool:\n'
    end = '    def request(self, flow: http.HTTPFlow) -> None:\n'
    if s.count(begin) != 1 or s.count(end) != 1 or not s.index(begin) < s.index(end):
        raise RuntimeError('Unknown proxy implementation; refusing')
    if 'from datetime import datetime' not in s:
        s = 'from datetime import datetime, timezone\n' + s
    start, finish = s.index(begin), s.index(end)
    s = s[:start] + '    # AURORA_V11_PROXY_IP_GATE\n' + PROXY_FUNCTION + s[finish:]
    # The response handler must not bypass the IP gate in open mode.
    switch = "_open = OPEN_MODE or bool(load_globals().get('open_mode', False))"
    if s.count(switch) != 1:
        raise RuntimeError('Unknown proxy open-mode gate; refusing')
    s = s.replace(switch, "_open = False  # AURORA_V11: always require verified IP", 1)
    # The optional config endpoint also carries runtime feature information.
    # It is handled before response() so must be gated at request() as well.
    config_branch = "        if _is_cheat_config_request(flow):\n            body = _load_packed_cheat_config()"
    if s.count(config_branch) != 1:
        raise RuntimeError('Unknown config endpoint; refusing')
    s = s.replace(config_branch, "        if _is_cheat_config_request(flow):\n" +
        "            if not self._check_license(get_original_client_ip(flow)):\n" +
        "                flow.response = http.Response.make(403, b'IP not verified', " +
        "{'Content-Type':'text/plain'})\n" +
        "                return\n" +
        "            body = _load_packed_cheat_config()", 1)
    # Ignore spoofed forwarded-for/real-ip headers unless explicitly trusting
    # a localhost reverse-proxy hop (not the default for the raw proxy ports).
    head = 'def get_original_client_ip(flow: http.HTTPFlow) -> str:\n'
    tail = 'def _is_private(ip: str) -> bool:\n'
    if s.count(head) != 1 or s.count(tail) != 1:
        raise RuntimeError('Unknown client-IP resolver; refusing')
    first, last = s.index(head), s.index(tail)
    resolver = '''def get_original_client_ip(flow: http.HTTPFlow) -> str:
    # AURORA_V11: untrusted clients may not spoof X-Forwarded-For.
    peer = flow.client_conn.peername[0] if flow.client_conn.peername else 'unknown'
    peer_s = canonical_ip(peer) or str(peer)
    if peer_s in ('127.0.0.1', '::1') and os.environ.get('RXA_TRUST_LOCAL_FORWARD_HEADERS') == '1':
        headers = flow.request.headers
        for name in ('x-real-ip', 'x-forwarded-for', 'cf-connecting-ip'):
            val = canonical_ip(headers.get(name, '').split(',')[0])
            if val:
                return val
    return peer_s


'''
    s = s[:first] + resolver + s[last:]
    return s

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('site_root', help='e.g. /root/auroraios')
    ap.add_argument('--check', action='store_true')
    args = ap.parse_args()
    root = Path(args.site_root).resolve()
    website = root/'main.py'
    proxy = root/'scripts/proxy.py'
    if not website.is_file() or not proxy.is_file():
        raise SystemExit('Website main.py/proxy.py not found; refusing')
    olds = (website.read_text(), proxy.read_text())
    news = (modify_site(olds[0]), modify_proxy(olds[1]))
    for label, script in zip(('main.py','proxy.py'), news):
        ast.parse(script, filename=label)
    if args.check:
        print('PASS: site and proxy patch anchors + Python syntax')
        return
    timestamp = datetime.now(timezone.utc).strftime('%Y%m%d_%H%M%S')
    for path, old, new in zip((website,proxy), olds, news):
        if new == old:
            print('ALREADY PATCHED:', path)
            continue
        backup = path.with_name(path.name + '.before_v11_' + timestamp)
        backup.write_text(old)
        try:
            path.write_text(new)
        except Exception:
            path.write_text(old)
            raise
        print('PATCHED:', path, '| BACKUP:', backup)

if __name__ == '__main__':
    main()
