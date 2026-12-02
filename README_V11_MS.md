# Aurora IOS V11 — satu license key di website dan menu; satu iOS device

## Aliran pengguna

1. Pengguna login website `auroraios.online` dengan **key yang sama** yang akan digunakan dalam menu.
2. Pada website, pengguna **Verify IP**. `connected_ips.json` menyimpan IP + key. Proxy hanya menjawab `/fileinfo`, `/assembly` dan konfigurasi jika IP tersambung kepada key yang **aktif, tidak blacklist, belum expired**. Header IP palsu tidak dipercayai untuk proxy direct.
3. Pengguna masuk Free Fire sampai lobby → popup AURORA IOS → masukkan **key yang sama** (bukan dua key lain).
4. Client menghantar `{key, device_hash}` melalui HTTPS ke `license.auroraios.online/v1/validate`. `device_hash = SHA256("aurora-ios-hwid-v11:" + Unity SystemInfo.deviceUniqueIdentifier)`. ID asal tidak dihantar.
5. Gateway admin-auth ke `https://auroraios.online/api/v1/validate-device`. Website mengesahkan IP **sudah** pernah Verify untuk key yang sama, menyemak expiry/status, kemudian mengikat `menu_device_hash` pada aktivasi iOS pertama.
6. Sambungan dari device sama → diterima; device lain → `device_mismatch`, menu kekal terkunci. Countdown menggunakan `expires_at` yang sama dengan website.
7. Admin **Reset HWID** memadam browser binding dan `menu_device_hash`, serta membatalkan IP verified lama; pengguna perlu login/Verify IP semula. **Reset HWID tidak reset expiry.**

## Fail dalam ZIP

- `source/AuroraLicense.cs` — satu-key popup, iOS device hash, status binding; kekalkan layout V10.1.
- `license-gateway/server.mjs` — gateway ke endpoint device-specific; tidak mendedahkan admin credential dalam binary.
- `website/apply-v11.py` — patch **secara selektif** `main.py` dan `scripts/proxy.py` live (tiada full overwrite). Ia menolak source yang tidak sepadan.
- `apply-v11-ubuntu.sh` — backup, ujian offline, patch website, restart website/proxy dan gateway, health test, rollback fail.
- `deploy-menu-v11.sh` — pilihan, tukar `.bytes` ke hex `assembly.txt` dengan backup/atomic overwrite selepas build.
- `tests/` — ujian mock 1-device, IP gate, expiry, blacklist, gateway auth.

## Pemasangan pada VPS Ubuntu (jangan salin prompt `root@...#`)

1. **Upload ZIP** ke `/root/AuroraBuild/menu` dari komputer sendiri (`scp` atau SFTP).
2. Dalam terminal VPS:

```bash
cd /root/AuroraBuild/menu
unzip -o aurora_v11_1key_1device_ip_gate_changed_only.zip
```

3. **Build source iPhone dahulu**, sebelum gateway bertukar ke protokol V11. Ini memastikan tiada error C#:

```bash
node source/build.cjs toolchain && node source/package.cjs
```

4. Bila build lulus, jalankan installer backend (restart sementara website + proxy):

```bash
bash apply-v11-ubuntu.sh
```

5. Semak HTTPS:

```bash
curl -fsS https://license.auroraios.online/health
```

6. **Pilihan**: deploy bytecode baru ke laman proxy sebagai hex. Skrip akan backup fail asal dan semak header magic/saiz sebelum replace. Ia tidak mengubah `fileinfo` (jika loader game memerlukan matching metadata, perlu semak sendiri dahulu):

```bash
bash deploy-menu-v11.sh
```

7. Login website dengan key, Verify IP, buka Free Fire, masuk key sama di popup. Uji pada iPhone asal dan iPhone kedua; yang kedua mesti ditolak walaupun share public IP yang sama (pada **menu**).

**PENTING:** Jangan test license sebenar dengan `device_hash` rekaan daripada curl — ia akan terus bind license pada hash palsu! Uji pertama kali pada iPhone sebenar. Jangan masukkan admin API Key atau Secret ke `.bytes`. Rotate credential yang telah terdedah.

## Batasan yang perlu diketahui

- `SystemInfo.deviceUniqueIdentifier` ialah pengenal peranti yang Unity sediakan (iOS biasanya berdasarkan ID for Vendor), **bukan perkakasan yang tidak boleh dipalsukan**. Ia boleh berubah selepas keadaan tertentu seperti reinstall/pertukaran IDFV dan boleh di-spoof pada peranti yang diubah suai. Untuk jaminan tahap tinggi, gunakan Apple App Attest dan aliran server-side yang mengesahkan attestation.
- **IP public bukan identiti telefon.** Dua telefon di rangkaian Wi-Fi/NAT sama berkongsi IP dan mungkin sama-sama boleh mengunduh fail proxy selepas Verify IP; hanya aplikasi dengan hash yang telah diikat boleh buka **menu**. Menghalang fail proxy sampai ke telefon lain pada IP yang sama memerlukan pengesahan peranti tambahan **sebelum penghantaran fail** (contohnya token peranti yang dibuktikan oleh app/proxy), bukan IP sahaja.
- Website browser fingerprint lama `device_fp` masih digunakan untuk login website; iOS `menu_device_hash` disimpan berasingan sebab Safari tidak boleh membaca IDFV Unity. IP/browser fingerprint lama mungkin berubah jika tukar rangkaian. Gunakan Admin Reset HWID apabila perlu.
- `OPEN_MODE`/open-mode proxy tidak lagi membenarkan bypass IP verify; existing mode `admin/master_admin` tidak boleh guna proxy tanpa license `normal` aktif. Jika admin perlu mod ujian, ubah secara terkawal.
- Tiada live-VPS/iPhone test dijalankan di sini; hasil ujian yang dilaporkan hanyalah offline. Build C# memerlukan compiler `csc` VPS kau. Jangan anggap sudah deploy sehingga ujian live siap.

## Recovery

Installer mencetak lokasi backup `/root/aurora-v11-backup-...` yang mengandungi `main.py`, `proxy.py`, `gateway.mjs`, dan snapshot DB. Jika installer mengesan startup gagal, ia pulihkan source serta restart service secara automatik. Jika sistem telah digunakan selepas pemasangan, **jangan restore DB snapshot tanpa semak data baharu**.
