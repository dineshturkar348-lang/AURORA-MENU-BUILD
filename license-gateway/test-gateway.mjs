import assert from 'node:assert/strict';
import http from 'node:http';
import { spawn } from 'node:child_process';
import { once } from 'node:events';

const key = 'AUR-TEST-ABCD';
let scenario = 'valid';
const upstream = http.createServer(async (req, res) => {
  const chunks = [];
  for await (const c of req) chunks.push(c);
  const payload = JSON.parse(Buffer.concat(chunks).toString('utf8'));
  assert.equal(req.method, 'POST');
  assert.equal(req.url, '/api/v1/validate');
  assert.equal(req.headers['x-api-key'], 'test_api_key');
  assert.equal(req.headers['x-api-secret'], 'test_api_secret');
  assert.equal(payload.key, key);
  res.setHeader('content-type', 'application/json');
  if (scenario === 'auth') { res.statusCode = 401; res.end(JSON.stringify({ message: 'Invalid API credentials', success: false })); return; }
  if (scenario === 'invalid') { res.statusCode = 404; res.end(JSON.stringify({ success: false })); return; }
  if (scenario === 'blacklisted') { res.end(JSON.stringify({ success: true, data: {status:'blacklisted', expires_at:'2030-01-01T00:00:00Z'} })); return; }
  if (scenario === 'bad') { res.end(JSON.stringify({ success: true, data: { status: 'active' } })); return; }
  res.end(JSON.stringify({ success: true, data: { key, status: 'active', expires_at: new Date(Date.now() + 86400000).toISOString() } }));
});
upstream.listen(0, '127.0.0.1');
await once(upstream, 'listening');
const upstreamPort = upstream.address().port;
const gatewayPort = await new Promise((resolve, reject) => {
  const s = http.createServer();
  s.listen(0, '127.0.0.1', () => { const p = s.address().port; s.close(() => resolve(p)); });
  s.on('error', reject);
});
const child = spawn(process.execPath, [new URL('./server.mjs', import.meta.url).pathname], {
  env: {
    ...process.env, AURORA_API_KEY: 'test_api_key', AURORA_API_SECRET: 'test_api_secret',
    AURORA_AUTH_MODE: 'x-api-key-secret', AURORA_PORT: String(gatewayPort),
    AURORA_API_BASE: `http://127.0.0.1:${upstreamPort}`,
    AURORA_ALLOW_HTTP_UPSTREAM_FOR_TEST: '1'
  }, stdio: ['ignore', 'pipe', 'pipe']
});
let processOutput = '';
child.stderr.on('data', d => { processOutput += d.toString('utf8'); });
async function check() {
  const r = await fetch(`http://127.0.0.1:${gatewayPort}/health`);
  return r.status === 200;
}
async function post(value) {
  const response = await fetch(`http://127.0.0.1:${gatewayPort}/v1/validate`, {
    method: 'POST', headers: {'content-type':'application/json'}, body: JSON.stringify({ key: value })
  });
  return { status: response.status, body: await response.json() };
}
try {
  let ready = false;
  for (let i=0;i<40;i++) {
    try { if (await check()) { ready = true; break; } } catch { /* server starting */ }
    await new Promise(r => setTimeout(r,50));
  }
  assert.ok(ready, 'gateway started');
  scenario = 'valid';
  let got = await post(key);
  assert.equal(got.status, 200);
  assert.equal(got.body.valid, true);
  assert.equal(got.body.status, 'active');
  assert.ok(Date.parse(got.body.expires_at) > Date.now());
  assert.equal(Object.keys(got.body).length, 3, 'do not leak admin creds');
  scenario = 'auth';
  got = await post(key);
  assert.equal(got.status, 502);
  assert.equal(got.body.error, 'upstream_auth');
  scenario = 'invalid';
  got = await post(key);
  assert.equal(got.status, 200);
  assert.equal(got.body.valid, false);
  scenario = 'blacklisted';
  got = await post(key);
  assert.equal(got.status, 200);
  assert.equal(got.body.valid, false);
  scenario = 'bad';
  got = await post(key);
  assert.equal(got.status, 502);
  assert.equal(got.body.error, 'upstream_response');
  got = await post('bad-key');
  assert.equal(got.status, 400);
  assert.equal(got.body.valid, false);
  assert.ok(!processOutput.includes('test_api_secret'));
  console.log('PASS: 6 gateway integration tests (valid, upstream auth, invalid, blacklisted, malformed, invalid format)');
} finally {
  child.kill('SIGTERM');
  upstream.close();
}
