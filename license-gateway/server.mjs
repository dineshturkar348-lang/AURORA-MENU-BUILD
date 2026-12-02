// AURORA IOS V9 — public validation-only gateway (Node.js >= 18).
// NEVER put upstream admin API credentials in mobile code or responses.
import http from 'node:http';
import { Buffer } from 'node:buffer';
import { createHmac } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';

const apiKey = process.env.AURORA_API_KEY || '';
const apiSecret = process.env.AURORA_API_SECRET || '';
const mode = process.env.AURORA_AUTH_MODE || 'x-api-key-secret';
const port = Number(process.env.AURORA_PORT || '3887');
const host = process.env.AURORA_BIND || '127.0.0.1';
const base = process.env.AURORA_API_BASE || 'https://auroraios.online';
// Explicit opt-in: begin a license's duration on the first successful gateway validation.
// Requires a persistent, private, writable state directory and an unambiguous duration.
const startOnFirstValidation = process.env.AURORA_START_ON_FIRST_VALIDATE === '1';
const stateDir = process.env.AURORA_LICENSE_STATE_DIR || '';
if (startOnFirstValidation && (!stateDir || !stateDir.startsWith('/'))) throw new Error('AURORA_LICENSE_STATE_DIR must be an absolute path when activation is enabled');
// Stable private HMAC key; rotating upstream API credentials must NOT reset
// activation timers or change the state record filenames.
const statePepper = startOnFirstValidation ? readFileSync(join(stateDir, '.pepper')) : null;
if (startOnFirstValidation && statePepper.length < 32) throw new Error('Activation state pepper must be >= 32 bytes');
const authModes = new Set(['x-api-key-secret', 'bearer-key-secret', 'bearer-key', 'basic-key-secret']);
if (!apiKey || !apiSecret) throw new Error('AURORA_API_KEY and AURORA_API_SECRET required in server environment');
if (!authModes.has(mode)) throw new Error('Unsupported AURORA_AUTH_MODE');
if (!(Number.isInteger(port) && port >= 1 && port <= 65535)) throw new Error('Invalid port');
const url = new URL('/api/v1/validate-device', base);
const testHttp = process.env.AURORA_ALLOW_HTTP_UPSTREAM_FOR_TEST === '1';
if (!(url.protocol === 'https:' || (testHttp && url.protocol === 'http:' && ['127.0.0.1', 'localhost'].includes(url.hostname))))
  throw new Error('Upstream API must use HTTPS');

function upstreamHeaders() {
  const h = { 'content-type': 'application/json', accept: 'application/json', 'cache-control': 'no-store' };
  if (mode === 'x-api-key-secret') { h['x-api-key'] = apiKey; h['x-api-secret'] = apiSecret; }
  else if (mode === 'bearer-key-secret') { h.authorization = `Bearer ${apiKey}`; h['x-api-secret'] = apiSecret; }
  else if (mode === 'bearer-key') h.authorization = `Bearer ${apiKey}`;
  else if (mode === 'basic-key-secret') h.authorization = `Basic ${Buffer.from(`${apiKey}:${apiSecret}`).toString('base64')}`;
  return h;
}
function send(res, status, obj) {
  const s = JSON.stringify(obj);
  res.writeHead(status, {
    'content-type': 'application/json; charset=utf-8',
    'content-length': Buffer.byteLength(s),
    'cache-control': 'no-store, private',
    'x-content-type-options': 'nosniff'
  });
  res.end(s);
}
const badStatuses = new Set(['expired', 'paused', 'blacklisted', 'banned', 'revoked', 'disabled', 'inactive', 'blocked', 'invalid', 'suspended']);
const goodStatuses = new Set(['active', 'valid', 'enabled']);
const invalidKeys = ['valid', 'is_valid', 'active'];
function pick(objs, names) {
  for (const obj of objs) {
    if (!obj || typeof obj !== 'object' || Array.isArray(obj)) continue;
    for (const name of names) if (Object.hasOwn(obj, name) && obj[name] !== undefined && obj[name] !== null) return obj[name];
  }
  return undefined;
}
function recordObjects(body) {
  const result = [body];
  for (const outer of [body?.data, body?.result, body?.license]) {
    if (outer && typeof outer === 'object' && !Array.isArray(outer)) {
      result.unshift(outer);
      for (const child of [outer.license, outer.key_data, outer.details]) {
        if (child && typeof child === 'object' && !Array.isArray(child)) result.unshift(child);
      }
    }
  }
  return result;
}
function expiryDate(value) {
  if (typeof value === 'number' && Number.isFinite(value)) {
    const ms = value > 1e11 ? value : value * 1000;
    const d = new Date(ms);
    return Number.isFinite(d.getTime()) ? d : null;
  }
  if (typeof value === 'string' && value.length && value.length < 128) {
    if (/^\d{10,13}$/.test(value)) return expiryDate(Number(value));
    const trimmed = value.trim();
    const iso = /^\d{4}-\d\d-\d\d[ T]\d\d:\d\d:\d\d(?:\.\d+)?$/.test(trimmed) ? trimmed.replace(' ', 'T') + 'Z' : trimmed;
    const ms = Date.parse(iso);
    return Number.isFinite(ms) ? new Date(ms) : null;
  }
  return null;
}
// Some providers issue a license with expires_at=null until first activation.
// Only derive an expiry when the provider supplies an actual first-use timestamp
// AND an unambiguous, finite duration. Never use creation time or "now" as a
// substitute, and never treat null expiry as permanent access.
function expiryFromStart(records, start) {
  if (!(start instanceof Date) || !Number.isFinite(start.getTime())) return null;
  const durations = ['duration_months', 'duration_days', 'duration_hours'];
  const values = durations.map(name => pick(records, [name]));
  const amounts = [];
  for (const value of values) {
    if (value === undefined || value === null || value === '') { amounts.push(0); continue; }
    if (typeof value !== 'number' && !(typeof value === 'string' && /^\d{1,5}$/.test(value))) return null;
    const n = Number(value);
    if (!Number.isSafeInteger(n) || n < 0 || n > 3650 * 24) return null;
    amounts.push(n);
  }
  const [months, days, hours] = amounts;
  if (!(months || days || hours)) return null;
  // Do not silently double count when upstream sends more than one duration field.
  if ([months, days, hours].filter(x => x > 0).length !== 1) return null;
  if (months > 120 || days > 3650 || hours > 87600) return null;
  const result = new Date(start.getTime());
  if (months) {
    const originalDay = result.getUTCDate();
    result.setUTCDate(1);
    result.setUTCMonth(result.getUTCMonth() + months);
    const targetMonth = result.getUTCMonth();
    result.setUTCMonth(targetMonth + 1, 0);
    result.setUTCDate(Math.min(originalDay, result.getUTCDate()));
  } else result.setTime(result.getTime() + days * 86400000 + hours * 3600000);
  return Number.isFinite(result.getTime()) ? result : null;
}
function expiryFromFirstUse(records) {
  const start = expiryDate(pick(records, ['first_used_at', 'firstUsedAt']));
  return start ? expiryFromStart(records, start) : null;
}
// Store only a salted/HMAC digest of the key and an expiry. Never store raw license
// keys in the mobile binary, journal or persistent state. Atomic create means
// concurrent first validations cannot reset the clock.
function licenseStateFilename(key) {
  const digest = createHmac('sha256', statePepper).update(key).digest('hex');
  return join(stateDir, `${digest}.json`);
}
function readActivation(key) {
  if (!startOnFirstValidation) return null;
  let raw;
  try { raw = readFileSync(licenseStateFilename(key), 'utf8'); }
  catch (err) { if (err.code === 'ENOENT') return null; throw err; }
  const saved = JSON.parse(raw);
  const exp = expiryDate(saved?.expires_at);
  if (saved?.schema !== 1 || !exp) throw new Error('Corrupt activation record');
  return exp;
}
function activationExpiry(records, key) {
  // Must have a clear duration, otherwise fail closed rather than inventing a TTL.
  const now = new Date();
  const proposed = expiryFromStart(records, now);
  if (!proposed) return null;
  const existing = readActivation(key);
  if (existing) return existing;
  const file = licenseStateFilename(key);
  try {
    writeFileSync(file, JSON.stringify({ schema: 1, expires_at: proposed.toISOString() }), { flag: 'wx', mode: 0o600 });
    return proposed;
  } catch (err) {
    if (err.code === 'EEXIST') return readActivation(key);
    throw err;
  }
}
function normalize(body, key) {
  if (!body || typeof body !== 'object' || Array.isArray(body)) return { kind: 'bad_format' };
  // Some servers respond 200 but include an authentication error payload.
  const msg = String(body.message ?? body.error ?? '').slice(0, 200);
  if (/invalid api credentials|missing api credentials|invalid api key|unauthorized api|api authentication/i.test(msg)) return { kind: 'bad_credentials' };
  const records = recordObjects(body);
  const statusValue = pick(records, ['status', 'license_status', 'state']);
  const state = typeof statusValue === 'string' ? statusValue.toLowerCase().trim() : '';
  const flag = pick(records, invalidKeys);
  const success = body.success === true;
  const blacklisted = pick(records, ['blacklisted', 'is_blacklisted']);
  const denied = badStatuses.has(state) || blacklisted === true || flag === false || body.success === false;
  const claimedKey = pick(records, ['license_key', 'key']);
  if (typeof claimedKey === 'string' && claimedKey.startsWith('AUR-') && claimedKey !== key) return { kind: 'bad_format' };
  if (denied) return { kind: 'invalid' };
  if (!(flag === true || (success && goodStatuses.has(state)))) return { kind: 'bad_format' };
  const suppliedExpiry = pick(records, ['expires_at', 'expiresAt', 'expiry', 'expires', 'expiration', 'expires_on', 'expiry_date', 'expired_at', 'expiration_date', 'expire_at']);
  let exp = expiryDate(suppliedExpiry) || ((suppliedExpiry == null || suppliedExpiry === '') ? expiryFromFirstUse(records) : null);
  // A key with no first-use timestamp can start its clock at its first *valid*
  // gateway validation, if that policy is explicitly enabled on the VPS.
  const firstUsedRaw = pick(records, ['first_used_at', 'firstUsedAt']);
  if (!exp && (suppliedExpiry == null || suppliedExpiry === '') && firstUsedRaw == null && startOnFirstValidation)
    exp = activationExpiry(records, key);
  // Provider expiration / first-use expiration takes priority, but never extends
  // an existing local activation clock for the same key.
  if (exp && startOnFirstValidation) {
    const locallyActivated = readActivation(key);
    if (locallyActivated && locallyActivated.getTime() < exp.getTime()) exp = locallyActivated;
  }
  if (!exp) return { kind: 'expiry_missing' };
  const seconds = (exp.getTime() - Date.now()) / 1000;
  if (seconds <= 0) return { kind: 'invalid' };
  if (seconds > 10 * 365.25 * 86400) return { kind: 'bad_format' };
  return { kind: 'valid', expires_at: exp.toISOString() };
}

// Simple per-IP sliding window plus global concurrent cap. The service binds
// to loopback; X-Real-IP is supplied by nginx only, never directly by clients.
const windows = new Map();
const windowMs = 60000;
let inFlight = 0;
function limited(ip) {
  const now = Date.now();
  const old = windows.get(ip) || [];
  const alive = old.filter(t => now - t < windowMs);
  alive.push(now);
  windows.set(ip, alive);
  if (windows.size > 10000) for (const [k, v] of windows) if (now - v[v.length - 1] > windowMs) windows.delete(k);
  return alive.length > 12;
}
async function readRequest(req) {
  let length = 0;
  const chunks = [];
  for await (const chunk of req) {
    length += chunk.length;
    if (length > 2048) throw new Error('too_large');
    chunks.push(chunk);
  }
  try { return JSON.parse(Buffer.concat(chunks).toString('utf8')); }
  catch { throw new Error('bad_json'); }
}
const server = http.createServer(async (req, res) => {
  if (req.url === '/health' && req.method === 'GET') return send(res, 200, { ok: true });
  if (req.url !== '/v1/validate' || req.method !== 'POST') return send(res, 404, { valid: false, message: 'Not found' });
  if (!req.headers['content-type']?.toLowerCase().startsWith('application/json')) return send(res, 415, { valid: false, message: 'Use JSON' });
  const ip = String(req.headers['x-real-ip'] || req.socket.remoteAddress || '').slice(0, 64);
  if (limited(ip) || inFlight >= 20) return send(res, 429, { valid: false, message: 'Too many requests' });
  let body;
  try { body = await readRequest(req); }
  catch { return send(res, 400, { valid: false, message: 'Invalid JSON' }); }
  const key = typeof body?.key === 'string' ? body.key.trim().toUpperCase() : '';
  if (!/^AUR-[A-Z0-9]{3,20}(?:-[A-Z0-9]{3,20}){1,5}$/.test(key) || key.length > 128)
    return send(res, 400, { valid: false, message: 'Invalid license format' });
  const deviceHash = typeof body?.device_hash === 'string' ? body.device_hash : '';
  if (!/^[0-9a-f]{64}$/.test(deviceHash)) return send(res, 400, { valid: false, message: 'Missing or invalid device identifier' });
  inFlight++;
  try {
    const response = await fetch(url, {
      method: 'POST',
      headers: upstreamHeaders(),
      body: JSON.stringify({ key, device_hash: deviceHash }),
      signal: AbortSignal.timeout(7000),
      redirect: 'error'
    });
    if (response.status === 401 || response.status === 403) {
      console.error('Upstream rejected API credentials: check AURORA_AUTH_MODE and rotated credentials');
      return send(res, 502, { valid: false, error: 'upstream_auth', message: 'License gateway configuration error' });
    }
    if ([400, 404, 410, 422].includes(response.status)) return send(res, 200, { valid: false, message: 'License not found or inactive' });
    if (response.status !== 200) return send(res, 502, { valid: false, error: 'upstream_error', message: 'License provider unavailable' });
    const raw = await response.text();
    if (raw.length > 16384) return send(res, 502, { valid: false, error: 'upstream_response', message: 'Invalid license provider response' });
    let data;
    try { data = JSON.parse(raw); } catch { return send(res, 502, { valid: false, error: 'upstream_response', message: 'Invalid license provider response' }); }
    // Require explicit confirmation from the *device-binding* API endpoint.
    // A 200 from the legacy key-only endpoint must NEVER unlock the iOS UI.
    if (data?.valid === false) {
      const known = new Set(['device_mismatch','ip_not_verified','revoked','expired','inactive','invalid_key']);
      const why = known.has(data.error) ? data.error : 'license_denied';
      const message = why === 'device_mismatch' ? 'License already linked to another device' :
                      why === 'ip_not_verified' ? 'Verify IP on website before entering key' :
                      'License invalid, paused or expired';
      return send(res, 200, { valid: false, error: why, message });
    }
    if (data?.device_bound !== true) return send(res, 502, {
      valid: false, error: 'missing_device_proof', message: 'Device binding not confirmed by provider'
    });
    const result = normalize(data, key);
    if (result.kind === 'bad_credentials') return send(res, 502, { valid: false, error: 'upstream_auth', message: 'License gateway configuration error' });
    if (result.kind === 'expiry_missing') {
      // Metadata only: no license keys, credential values, or timestamps.
      console.error('Provider reports valid license without usable expiry', {
        firstUsePresent: !!pick(recordObjects(data), ['first_used_at', 'firstUsedAt']),
        durationFieldsPresent: ['duration_days','duration_hours','duration_months'].filter(k => pick(recordObjects(data), [k]) != null)
      });
      return send(res, 502, { valid: false, error: 'upstream_expiry_missing', message: 'License has no usable expiry from provider' });
    }
    if (result.kind === 'bad_format') return send(res, 502, { valid: false, error: 'upstream_response', message: 'Unsupported license provider response' });
    if (result.kind === 'invalid') return send(res, 200, { valid: false, message: 'License invalid or expired' });
    // Forward the provider's verified device-binding proof to the client.
    // This branch is reachable only after the upstream returned device_bound === true.
    return send(res, 200, { valid: true, status: 'active', device_bound: true, expires_at: result.expires_at });
  } catch (e) {
    console.error('License validation request or local state failed:', e?.name || 'Error');
    return send(res, 502, { valid: false, error: 'upstream_unavailable', message: 'License provider unavailable' });
  } finally { inFlight--; }
});
server.requestTimeout = 12000;
server.headersTimeout = 12000;
server.listen(port, host, () => console.log(`Aurora license gateway listening on ${host}:${port} (${mode})`));
