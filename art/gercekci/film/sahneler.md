# Giriş filmi ve yükleme resimleri: çekim tarifi

Resimler çizilmez, oyunun kendisinden çekilir (26 Aralık 2026). Oyunun görünümü değişince yeniden çekilir, böylece film ile ada hiç ayrı düşmez.

1. CI önizlemesini paketle (`tools/preview/pack.sh`) ve `tools/preview/canli.cjs` ile aç: pencere 1376 × 774, `DPR=2`, gösterge kapalı.
2. Aşağıdaki yere ışınlan, sahne metnini gönder (`python3 art/gercekci/film/sahne.py art/gercekci/film/sahne/<ad>.txt` komutu yazar), sonra `dbg story film ch1_open`.
   Komutlar `;` ile ayrılır; komutun içindeki `;` yerine `§` yazılır.
3. `shot <ad>` resmi, `derin <ad>` (ortam `DERIN=1`) derinliği yazar.
4. `python -B art/gercekci/film/resim.py <çekim klasörü> <çıktı> [ad…]`: bak, beğenirsen `--kur` ile `Resources/Art`'a yaz; ardından `art/scripts/film_soft.py`.

| Resim | resim.py adı | Yer (`dbg tp`) | Sahne | Not |
|---|---|---|---|---|
| film_1_ada | ada | 4 −20 60 | ada | kamera `__kamera=[285,34,-125,212,6,-5,40]`, derinlik; gök sonradan (kamera taşınınca oyun göğü çizmez) |
| film_2_firtina | firtina | 4 −20 60 | ada | kamera `[300,9,95,240,13,20,42]`; gece: `ZORLA="_PofiGece=1 0.085 0.13 0.25;_MainLightColor=0.30 0.40 0.62 1"`; şimşek, bulut, dalga resim.py'de |
| film_3_sis | sis | film 1'in karesi + −78 −22 215 | pus | Pus ayrı çekilir, sis derinlikten |
| film_4_misafir | gelis | −78 −22 215 | gelis | sabah: `ZORLA="_PofiDusk=1.05 0.78 0.62 0.30;_MainLightColor=1.32 1.05 0.72 1"` |
| load_beach | kumsal | −78 −22 215 | kumsal | |
| load_okti | magara | `dbg minigame cave` | yok | kamera `[-1202.0,1.25,-5.0,-1204.35,0.85,-1.2,42]`, derinlik |
| load_lighthouse | fener | 57 30 20 | fener2 | altın saat: `ZORLA="_PofiDusk=1.05 0.70 0.57 0.55;_MainLightColor=1.30 0.95 0.55 1"` |
| load_palms | dere | −28 −8 200 | dere | |
| load_residents | adalilar | −60 −50 120 | grup | yedi adalı |

Her resim filmdeki cümlesine uymalı (`UI/FilmPlayer`, `story.json`); yükleme ipuçları `story.json` `arts`.
