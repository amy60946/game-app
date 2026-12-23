# Ada Atölyesi: arayüz takımı

Oyunun arayüz parçaları ve simgeleri; hepsi Blender'la kodla çizilir (dış dosya, hazır doku ya da yapay zekâ yok).

- `takim.py` ortak malzemeler (oyma ahşap, halat, pirinç, parşömen, deniz camı, yaprak), şekiller, ışık, kayıt.
- `parcalar.py` düğme, kart, çubuk, kurdele, çerçeveler → `Resources/UI`
- `simgeler.py` 35 simge (256 × 256) → `Resources/Icons`
- `masa.py hepsi|masa|slot` Okti'nin masası (`Resources/Art/page_desk.jpg`) ve numune kutusu (`Resources/UI/slot_case.png`); `--olc` orta alana eşya taşıyor mu diye sayar.
- `denetim.py parca|simge` bakma sayfası: 9 dilim uzatma, yazıyla deneme; simgeler 128 ve 48 px, üç zeminde.
- `hepsi.sh` hepsini çizer ve kurar: `PY=<bpy 4.2 + Pillow + numpy kurulu python> bash art/ui_ada/hepsi.sh`

Tek parça: `$PY art/ui_ada/simgeler.py ui_map` (yalnız geçici klasöre, `UI_TMP`), oyuna yazmak için sona `--kur`.

9 dilim payları (kaynak piksel): `gk_capsule` sol/sağ 94 · `gk_ribbon` sol/sağ 52 · `gk_nameplate` sol/sağ 48 · `gk_parchment` her yan 64 · düğmeler sol/sağ yüksekliğin %48'i, üst/alt %42'si · `ribbon` sol/sağ %27 · `card` kısa kenarın %20'si.
Süs (yaprak, yosun, çivi) payın içinde kalmalı: dışına taşarsa uzayan yerde leke olur.

Simge değişince kapalı boşluğu varsa `art/scripts/icon_holes.py <ad>` çalıştırılır. Deliği kalmayan simgenin maskesini o betik siler; `ui_music`, `ui_voice`, `ui_wardrobe` maskeleri bu yüzden bilerek boş (saydam) duruyor.
