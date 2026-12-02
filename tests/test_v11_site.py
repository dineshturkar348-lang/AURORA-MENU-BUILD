#!/usr/bin/env python3
"""Offline V11 behavior tests; uses no live website, secrets or database."""
import ast
import copy
import os
import sys
import threading
import types
import unittest
import zipfile
from datetime import datetime, timedelta, timezone
from pathlib import Path
from contextlib import contextmanager
from unittest.mock import Mock
import re
import secrets
import importlib.util

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('aurora_patcher', ROOT/'website'/'apply-v11.py')
patcher = importlib.util.module_from_spec(spec); spec.loader.exec_module(patcher)

SITE_DIR = Path(os.environ.get('AURORA_V11_TEST_SITE', '/root/auroraios'))
if SITE_DIR.joinpath('main.py').is_file() and SITE_DIR.joinpath('scripts/proxy.py').is_file():
    original = SITE_DIR.joinpath('main.py').read_text()
    proxy_original = SITE_DIR.joinpath('scripts/proxy.py').read_text()
else:
    local = Path('/mnt/data/aurora_website_api_first_use_fix_changed_only.zip')
    proxy_archive = Path('/mnt/data/auroraios.zip')
    if not (local.is_file() and proxy_archive.is_file()):
        raise SystemExit('Set AURORA_V11_TEST_SITE to a valid Aurora website source directory')
    with zipfile.ZipFile(local) as z:
        original = z.read('auroraios/main.py').decode('utf-8')
    with zipfile.ZipFile(proxy_archive) as z:
        proxy_original = z.read('auroraios/scripts/proxy.py').decode('utf-8')

site = patcher.modify_site(original)
proxy = patcher.modify_proxy(proxy_original)
assert 'AURORA_V11_DEVICE_BIND_START' in site
assert 'AURORA_V11_PROXY_IP_GATE' in proxy
assert patcher.modify_site(site) == site
assert patcher.modify_proxy(proxy) == proxy
ast.parse(site); ast.parse(proxy)


def extract_function(src, name):
    tree = ast.parse(src)
    node = next(n for n in ast.walk(tree) if isinstance(n, ast.FunctionDef) and n.name == name)
    node.decorator_list = []
    module = ast.Module(body=[node], type_ignores=[])
    ast.fix_missing_locations(module)
    return compile(module, '<isolated>', 'exec')

class TestWebsiteBinding(unittest.TestCase):
    def setUp(self):
        self.key = 'AUR-TEST-1234';self.a = 'a'*64;self.b='b'*64
        now=(datetime.now(timezone.utc) + timedelta(days=1)).isoformat()
        self.data = {'keys': {self.key: {'type':'normal','status':'active','blacklisted':False,'expires_at':now}},
                     'connected_ips': {'192.0.2.10': {'connected':True,'key':self.key}}}
        self.request = types.SimpleNamespace(get_json=lambda silent=True: {'key':self.key,'device_hash':self.a})
        n = dict(request=self.request, jsonify=lambda data:data, _require_api_auth=lambda:(True,None),
                 _is_key_revoked=lambda k:False, _api_license_validation_lock=threading.Lock(),
                 load_json=lambda name:copy.deepcopy(self.data[name]),
                 save_json=lambda name,records:self.data.__setitem__(name,copy.deepcopy(records)),
                 _api_start_license_timer=lambda k:True, re=re, secrets=secrets,
                 datetime=datetime,UTC=timezone.utc)
        exec(extract_function(site,'api_validate_device_v11'),n)
        self.validate=n['api_validate_device_v11']
    def test_first_bind_then_same_device(self):
        res=self.validate()
        self.assertEqual(res['valid'],True)
        self.assertEqual(res['device_bound'],True)
        exp=res['expires_at']
        self.assertEqual(self.data['keys'][self.key]['menu_device_hash'],self.a)
        self.assertEqual(self.validate()['expires_at'],exp)
    def test_different_device_denied(self):
        self.validate()
        self.request.get_json=lambda silent=True:{'key':self.key,'device_hash':self.b}
        res=self.validate();self.assertFalse(res['valid']);self.assertEqual(res['error'],'device_mismatch')
        self.assertEqual(self.data['keys'][self.key]['menu_device_hash'],self.a)
    def test_verify_ip_required_before_first_binding(self):
        self.data['connected_ips']={}
        self.assertEqual(self.validate()['error'],'ip_not_verified')
        self.assertNotIn('menu_device_hash',self.data['keys'][self.key])
    def test_expired_blacklisted_paused_denied(self):
        for change in [dict(blacklisted=True),dict(status='paused'),
                       dict(expires_at=(datetime.now(timezone.utc)-timedelta(days=1)).isoformat())]:
            with self.subTest(change=change):
                self.setUp()
                self.data['keys'][self.key].update(change)
                self.assertFalse(self.validate()['valid'])
                self.assertNotIn('menu_device_hash',self.data['keys'][self.key])
    def test_bad_device_format(self):
        self.request.get_json=lambda silent=True:{'key':self.key,'device_hash':'a'*63}
        result=self.validate()
        self.assertEqual(result[1],400)
    def test_admin_reset_modifies_both_bindings(self):
        self.assertEqual(site.count("keys_db[key]['menu_device_hash'] = None"),2)
        self.assertEqual(site.count("save_json('connected_ips', connected_ips_v11)"),2)

class TestProxyGate(unittest.TestCase):
    def setUp(self):
        self.k='AUR-TEST-1234'; self.now=(datetime.now(timezone.utc)+timedelta(days=1)).isoformat()
        self.d={'keys':{self.k:dict(type='normal',status='active',blacklisted=False,expires_at=self.now)},
                'connected_ips':{'192.0.2.3':dict(connected=True,key=self.k)}}
        module=ast.parse(proxy)
        klass = next(n for n in module.body if isinstance(n,ast.ClassDef) and n.name=='RXAProxy')
        target = next(n for n in klass.body if isinstance(n,ast.FunctionDef) and n.name=='_check_license')
        mini=ast.Module(body=[target],type_ignores=[]);ast.fix_missing_locations(mini)
        n=dict(load_globals=lambda:{},load_json=lambda k:self.d.get(k,{}),
               find_connected=lambda records,ip:records.get(ip),datetime=datetime,timezone=timezone)
        exec(compile(mini,'<proxy gate>','exec'),n)
        self.check=n['_check_license']
        self.logger=types.SimpleNamespace(_write=lambda m:None)
    def test_only_valid_verified_ip(self):
        self.assertTrue(self.check(self.logger,'192.0.2.3'))
        self.assertFalse(self.check(self.logger,'192.0.2.4'))
    def test_expired_paused_blacklisted(self):
        for update in [dict(status='paused'),dict(blacklisted=True),dict(expires_at=(datetime.now(timezone.utc)-timedelta(days=1)).isoformat())]:
            with self.subTest(update=update):
                self.setUp(); self.d['keys'][self.k].update(update)
                self.assertFalse(self.check(self.logger,'192.0.2.3'))
    def test_no_open_mode_override_and_no_spoof(self):
        self.assertIn('_open = False  # AURORA_V11',proxy)
        self.assertIn("RXA_TRUST_LOCAL_FORWARD_HEADERS",proxy)

if __name__=='__main__':
    unittest.main(verbosity=2)
