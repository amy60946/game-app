# Okti: kodla ahtapot

Okti'nin kısa (`yavru` evresi) ve uzun (`genc` evresi) modeli bu klasörden üretilir. Ücretli araç yok: numpy + scikit-image + Blender (bpy 4.2, Python 3.11).

**Tasarım:** 2 kol + 2 bacak + başın çevresinde 4 kısa baş kolu = 8. Kollar ve bacaklar uca doğru incelir, içlerinde çift sıra vantuz var. Baş arkaya uzanan bir manto, ensede küçük su hunisi, yatay göz bebeği. Dayanak ve ölçülü tarif: çözümleme notu (yerel).

| Dosya | Ne yapar |
|---|---|
| `form.py` | `SPEC['kisa'|'uzun']`: bütün ölçü ve renkler; gövdeyi mesafe alanıyla kurar |
| `sdf.py` | Mesafe alanı, eğri, ağ inceltme araçları |
| `deri.py` | Deri rengi, benek öbekleri, kabartı, vantuz yerleşimi |
| `parcalar.py` | Göz, göz kapakları, dudak, huni |
| `yuksek.py kisa|uzun <önbellek>` | Ayrıntılı ağ (~0,5–0,8 milyon köşe) |
| `oyun.py kisa|uzun <önbellek> <çıktı> <ad>` | Oyun ağı (< 22 bin üçgen), 2048 renk + normal, iskelet ve ağırlık, FBX |
| `hareket.py` | Kliplerin üstüne eklenen hareket: baş kolu salınımı, göz kapağı, el sallama düzeltmesi. Oyundaki C# karşılığı bunu örnek alır |
| `oynat.py` | Klipten kare çizer (denetim) |
| `film.py` | İki modeli yan yana oynatan kısa film |
| `ciz.py` | Ayrıntılı ağı çizer |

**İskelet:** bugünkü Mixamo iskeleti ve bütün klipler aynen kullanılır; dinlenme duruşu değişmez. Yeni kemikler `mixamorig:Head` altındadır: `OktiKolOnL/R1-3`, `OktiKolArkaL/R1-3`, `OktiKapakL/R`, `OktiAgiz`. `oyun.py` iskeleti `Resources/Pets/pet_13_<evre>` FBX'inden okur; yeni model oraya konduktan sonra yeniden üretim için eski iskelet dosyası `OKTI_ISKELET` ortam değişkeniyle verilir.

**Sıra:** `yuksek.py` → `oyun.py` → `oynat.py` ile gözle denetim. Yalnız göz ya da dudak ölçüsü değiştiyse `yuksek.py` yeniden gerekmez (önbellekteki `sp` tazelenir). Her süreç ~3 GB bellek ister: tek tek çalıştır.

## Kol sakallı taslak (`kisa_sakal`, `uzun_sakal`)

Oguz'un 23 Aralık 2026 isteği: kafasından çok sayıda kol çıkan, yine sevimli Okti. Başta 14 kol var: çenede sarkıp ucu dışa kıvrılan 6 ince kol, yanlarda ve arkada 8 kalın kol.
Ölçüler `form.py` `_kollar`; ek kemikler `OktiKolSakal1..5 L/R 1-2`. Baş öne eğilince çene kolları kökten geri döner (`hareket.py`), yoksa göğse girer.
Çözümleme çözümleme notu (yerel), kontrol çözümleme notu (yerel). Kontroldeki düzeltmeler uygulandı, yeniden puanlanmadı. Oyunda, kıyafetle ve telefonda denenmedi; seçim Oguz'da.
