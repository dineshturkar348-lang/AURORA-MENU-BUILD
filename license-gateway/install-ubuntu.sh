#!/usr/bin/env bash
# Install validation gateway on Ubuntu VPS. Needs root and DNS A record later.
set -euo pipefail
umask 077
if (( EUID != 0 )); then echo 'Run as root: sudo bash license-gateway/install-ubuntu.sh' >&2; exit 1; fi
if ! command -v node >/dev/null 2>&1; then echo 'Node.js 18+ is required.' >&2; exit 1; fi
NODE_BIN="$(readlink -f "$(command -v node)")"
if ! "$NODE_BIN" -e 'process.exit(Number(process.versions.node.split(".")[0])>=18?0:1)'; then echo 'Node.js 18+ is required.' >&2; exit 1; fi
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
if [[ ! -f "$HERE/server.mjs" ]]; then echo 'Missing server.mjs' >&2; exit 1; fi

printf '\nAURORA IOS V9 — Install license gateway\n'
printf 'Enter NEW/ROTATED API credentials; they will not be shown or stored in the mobile patch.\n'
read -r -s -p 'Aurora admin API key: ' API_KEY; printf '\n'
read -r -s -p 'Aurora admin API secret: ' API_SECRET; printf '\n'
if [[ -z "$API_KEY" || -z "$API_SECRET" || "$API_KEY" == *[$'\n\r']* || "$API_SECRET" == *[$'\n\r']* ]]; then
  echo 'Credentials missing/invalid' >&2; exit 1
fi
# EnvironmentFile values are unquoted; Aurora key/secret are expected to be
# alphanumeric with _ / - only. Reject unsafe strings instead of interpolating.
if [[ ! "$API_KEY" =~ ^[A-Za-z0-9_-]+$ || ! "$API_SECRET" =~ ^[A-Za-z0-9_-]+$ ]]; then
  echo 'Credential characters not supported by installer; configure env file securely by hand.' >&2; exit 1
fi
install -d -m 0755 /opt/aurora-license-gateway
install -m 0644 "$HERE/server.mjs" /opt/aurora-license-gateway/server.mjs
# nvm installations under /root cannot be launched as an unprivileged service;
# make a standalone copy of the installed Node binary outside /root.
install -m 0755 "$NODE_BIN" /usr/local/bin/aurora-license-node
if ! id auroralic >/dev/null 2>&1; then
  useradd --system --no-create-home --home-dir /opt/aurora-license-gateway --shell /usr/sbin/nologin auroralic
fi
{
  printf 'AURORA_API_KEY=%s\n' "$API_KEY"
  printf 'AURORA_API_SECRET=%s\n' "$API_SECRET"
  printf 'AURORA_AUTH_MODE=x-api-key-secret\n'
  printf 'AURORA_API_BASE=https://auroraios.online\n'
  printf 'AURORA_PORT=3887\n'
  printf 'AURORA_BIND=127.0.0.1\n'
} > /etc/aurora-license-gateway.env
chmod 0600 /etc/aurora-license-gateway.env
unset API_KEY API_SECRET

cat > /etc/systemd/system/aurora-license.service <<'UNIT'
[Unit]
Description=Aurora IOS validation-only license gateway
After=network-online.target
Wants=network-online.target
[Service]
Type=simple
User=auroralic
Group=auroralic
WorkingDirectory=/opt/aurora-license-gateway
EnvironmentFile=/etc/aurora-license-gateway.env
ExecStart=/usr/local/bin/aurora-license-node /opt/aurora-license-gateway/server.mjs
Restart=on-failure
RestartSec=3
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=strict
ProtectHome=true
CapabilityBoundingSet=
RestrictSUIDSGID=true
[Install]
WantedBy=multi-user.target
UNIT
systemctl daemon-reload
systemctl enable aurora-license.service
systemctl restart aurora-license.service

if ! command -v nginx >/dev/null 2>&1 || ! command -v certbot >/dev/null 2>&1; then
  apt-get update
  DEBIAN_FRONTEND=noninteractive apt-get install -y nginx certbot python3-certbot-nginx
fi
install -m 0644 "$HERE/aurora-license.nginx.conf" /etc/nginx/sites-available/aurora-license
ln -sfn /etc/nginx/sites-available/aurora-license /etc/nginx/sites-enabled/aurora-license
nginx -t
systemctl enable --now nginx
systemctl reload nginx

printf '\nGateway installed and running on 127.0.0.1:3887. Local health:\n'
curl -fsS http://127.0.0.1:3887/health || true
printf '\n\nNEXT: Point license.auroraios.online DNS A record to this VPS IP.\n'
printf 'Then issue SSL: certbot --nginx -d license.auroraios.online --redirect\n'
printf 'Check: curl -fsS https://license.auroraios.online/health\n'
printf 'Only deploy mobile bytes after HTTPS works and gateway validates an actual license.\n'
