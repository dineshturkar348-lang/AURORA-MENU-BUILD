# Aurora IOS V9 — Gateway License (changed files sahaja)

## Masalah asal

`POST https://auroraios.online/api/v1/validate` tanpa authentication memulangkan HTTP 401:
`{"message":"Invalid API credentials","success":false}`.
Ini bermakna API menolak credential (belum membuktikan key pengguna salah). Jangan masukkan API Key + Secret pentadbir dalam source C# atau IFix bytes.

## Apa yang ada dalam ZIP

- `source/AuroraLicense.cs` — compile fix `System.Object.ReferenceEquals`, kemudian tukar URL client ke `https://license.auroraios.online/v1/validate`. Butang license, Account, 8 bahasa dan fitur UI lain tidak diubah.
- `license-gateway/server.mjs` — Node.js 18+ validation-only gateway; API Key/Secret kekal dalam environment server.
- `license-gateway/install-ubuntu.sh` — installer service systemd + nginx di Ubuntu, minta API Key/Secret secara input tersembunyi, tidak simpan dalam source.
- `license-gateway/aurora-license.nginx.conf` — route domain khusus, tiada admin endpoint.
- `license-gateway/test-gateway.mjs` — 6 integration tests menggunakan mock API; tiada credential sebenar digunakan.

## 1. Upload ZIP ke VPS DULU

Command `unzip` sebelumnya gagal sebab ZIP memang belum dihantar ke VPS. Contoh dari terminal komputer/Mac (bukan VPS):

```bash
scp ~/Downloads/aurora_v9_gateway_license_fix_changed_only.zip root@180.93.193.70:/root/AuroraBuild/menu/
```

Pada VPS, **jangan taip `root@linux...#`**, itu cuma prompt:

```bash
cd /root/AuroraBuild/menu
ls -lh aurora_v9_gateway_license_fix_changed_only.zip
unzip -o aurora_v9_gateway_license_fix_changed_only.zip
```

## 2. Setup backend VPS

**PENTING:** API Key dan API Secret yang pernah dikongsi dalam chat perlu di-rotate pada dashboard dahulu. Gunakan credential BAHARU pada installer. Installer tidak meminta license key pengguna, hanya API Key/Secret pentadbir.

```bash
cd /root/AuroraBuild/menu
bash license-gateway/install-ubuntu.sh
```

Installer akan meminta kedua-dua credential secara input tersembunyi (taip/paste, kemudian Enter). Credential disimpan hanya di `/etc/aurora-license-gateway.env` (mode 0600, root) dan digunakan oleh proses backend sahaja; tidak masuk dalam `.bytes`. Ia menyalin binary Node supaya service boleh dilancar walaupun Node asal dipasang melalui nvm di bawah `/root`.

```bash
systemctl status aurora-license --no-pager
curl -fsS http://127.0.0.1:3887/health
```

Expected: `{"ok":true}`.

## 3. DNS + SSL (WAJIB)

Buat DNS **A record**:

```text
Name: license
Type: A
Value: 180.93.193.70  # tukar jika IP VPS semasa berlainan
```

Tunggu DNS betul-betul resolve ke VPS, pastikan TCP 80/443 boleh diakses, kemudian di VPS:

```bash
certbot --nginx -d license.auroraios.online --redirect
curl -fsS https://license.auroraios.online/health
```

Dapat `{"ok":true}` melalui **HTTPS** sebelum deploy ke iPhone. Gateway tidak boleh digunakan selagi DNS/SSL belum siap; jangan tukar ke HTTP untuk mobile.

## 4. Uji API melalui gateway

`YOUR_ISSUED_KEY` ialah **license pelanggan**, BUKAN admin API Key:

```bash
curl -sS -w '\nHTTP %{http_code}\n' -X POST \
  'https://license.auroraios.online/v1/validate' \
  -H 'Content-Type: application/json' \
  --data '{"key":"YOUR_ISSUED_KEY"}'
```

**Jangan share secret atau license key pada orang lain.** Command di atas menyimpan key kalau ditaip dalam sejarah shell; padam history selepas test atau guna mekanisme input rahsia yang sesuai.

Hasil yang betul (contoh, tarikh ilustrasi):

```json
{"valid":true,"status":"active","expires_at":"2027-01-01T00:00:00.000Z"}
```

Jika `502` `upstream_auth`, API asal masih menolak authentication. Format header API upstream **belum dapat disahkan** melalui dokumentasi awam. Installer guna `x-api-key-secret` sebagai default. Untuk cuba mode lain, ubah **satu mode pada satu masa** dalam `/etc/aurora-license-gateway.env`:

```text
AURORA_AUTH_MODE=x-api-key-secret   # X-API-Key + X-API-Secret (default)
AURORA_AUTH_MODE=bearer-key-secret  # Authorization: Bearer <API Key> + X-API-Secret
AURORA_AUTH_MODE=bearer-key         # Authorization: Bearer <API Key>
AURORA_AUTH_MODE=basic-key-secret   # HTTP Basic(API Key:API Secret)
```

Kemudian:

```bash
systemctl restart aurora-license
journalctl -u aurora-license -n 25 --no-pager
```

Jika semua mode beri `upstream_auth`, perlu dokumentasi header tepat daripada pembangun API. **Jangan disable validation, dan jangan embed admin credentials dalam iPhone.**

Jika `502` `upstream_response`, authentication mungkin sudah lepas tetapi bentuk respons JSON expiry/validity sebenar berbeza. Backend sengaja fail-closed dan memerlukan pengesahan eksplisit untuk aktifkan license.

## 5. Build patch selepas test gateway berjaya

```bash
cd /root/AuroraBuild/menu
node source/build.cjs toolchain && node source/package.cjs
```

Output sedia ada: `source/dist/Assembly-CSharp-patch.bytes`.

## 6. Ujian tempatan tanpa credential sebenar

```bash
node license-gateway/test-gateway.mjs
```

Ujian memeriksa valid, 401 admin authentication, invalid key, blacklist, expiry kosong/format salah dan input buruk.

## Batasan & keselamatan

- **Kod server siap, tetapi belum dipasang pada VPS sebenar**: tiada akses SSH/admin daripada chat ini. DNS, HTTPS dan secret baru mesti disediakan pengguna pada VPS.
- Mode header API upstream **belum disahkan**; test gateway berjaya menggunakan mock, bukan API live.
- Admin API Key dan Secret yang dibocorkan patut segera di-rotate.
- Jangan dedahkan port 3887 (bind loopback sahaja). Jangan expose endpoints create/delete/pause/reset-hwid kepada client.
- Client menggunakan `PlayerPrefs` untuk simpan license key: sesuai hanya untuk demo, bukan storan sensitif tahan reverse-engineering. For production gunakan token ditandatangani, token luput singkat dan secure storage (Keychain).
- Gateway menyemak license setiap kali client panggilnya. UI lama polling ~30 saat. iOS `Application.Quit()` mungkin tidak menutup paksa app, jadi gate mesti kekal fail-closed.
- Jika API original mengikat license kepada IP peranti, gateway akan mengubah IP yang dilihat API upstream menjadi IP VPS. Perlu dukungan eksplisit backend untuk HWID/device binding; jangan terus forward `X-Forwarded-For` ke API tanpa dokumen dan polisi yang jelas.
- Jangan jalankan build jika SSL belum aktif, sebab client sekarang menggunakan URL HTTPS gateway baharu.
