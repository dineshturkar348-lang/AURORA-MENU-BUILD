# Aurora IOS V11.1 — Device binding not verified fix

## Punca yang dijumpai

Website V11 `/api/v1/validate-device` mengembalikan `device_bound: true` selepas Verify IP dan bind iPhone.
Gateway V11 mengesahkan `data?.device_bound === true`, **tetapi membuang medan `device_bound` daripada respons berjaya**. Menu iOS V11 pula mewajibkan `device_bound: true`, sebab itu papar `Device binding not verified` walaupun key berjaya diikat.

Pembetulan ini menyampaikan `device_bound:true` **hanya** apabila website mengesahkan ikatan peranti. Ia tidak membuang pengesahan IP/HWID, tidak mengubah key, masa tamat, main.py, proxy.py, assembly.txt, atau source menu.

## Install di VPS

1. Upload fail ZIP ke `/root/AuroraBuild/menu/`.
2. Jalankan dalam SSH:

```bash
cd /root/AuroraBuild/menu
unzip -o aurora_v11_1_device_binding_response_fix_changed_only.zip
bash apply-v11-1-gateway.sh
```

3. Semak:

```bash
systemctl status aurora-license --no-pager
curl -fsS https://license.auroraios.online/health
```

4. Cuba **key yang sama** semula pada **iPhone pertama** selepas website Verify IP. Tidak perlu build semula atau deploy `assembly.txt` untuk fix ini.

Jangan test key sebenar menggunakan `device_hash` rekaan melalui curl (boleh mengikat key kepada device palsu). Jika masih gagal, semak `journalctl -u aurora-license -n 40 --no-pager` (jangan kongsi key, API secret atau hash peranti dalam log).

## Test

`node tests/test_v11_gateway.mjs` — mock regression: kejayaan mesti ada `device_bound:true`, device mismatch dan IP belum verified mesti ditolak, respons lama tanpa bukti mesti ditolak. Tidak menggantikan ujian live iPhone.

## Rollback

Installer menyimpan backup dengan format:
`/opt/aurora-license-gateway/server.mjs.before_v11_1_YYYYMMDD_HHMMSS`.
Skrip cuba rollback secara automatik jika restart/health gagal.
