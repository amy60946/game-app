# Bahçe bitkileri (mısır, çilek, domates)

28 Aralık 2026, Oguz onayı. Kaynak: TreeGen (ProcThreeTree v2.30.0, SamG-Coder, MIT; metin `docs/lisans/TreeGen-MIT.txt`). Kütüphane oyuna girmez, yalnız çıktısı: `Assets/_Pofi/Resources/Env/ek_corn`, `ek_strawberry`, `ek_tomato`.

Bu klasördeki dosyalar o gün kullanılan betiklerdir (yolları genelleştirildi, yeniden çalıştırılmadı).

1. Boş bir çalışma klasöründe: `ptt/` = ProcThreeTree v2.30.0 kaynağı, `npm/package/` = three, `kit/` = bu klasör, `out/` boş.
2. `node kit/sun.cjs <çalışma klasörü>` (127.0.0.1:8797), başka pencerede `PW=<playwright-core yolu> node kit/kos.cjs is.json out`.
   `is.json`: `[["misir_y",{"species":"Maize","seed":7,"detail":"closeup","variant":"young"},1], …]` (Garden Strawberry, Tomato). `young` biçimi telefona uygun hafiflikte.
3. `blender -b --factory-startup -P kit/ekin.py -- out/misir_y.glb env ek_corn 1488 512` (çilek 2200, domates 2600 üçgen): kaynatır, sadeleştirir, iki yüzlü yapar, 512'lik doku + FBX yazar.
4. Çıktı `Resources/Env/`ye, boyları `Data/env_v6_sizes.json`'a; oyunda `World/GardenSet`. Deneme `tools/cihaz/bahce.py`.
