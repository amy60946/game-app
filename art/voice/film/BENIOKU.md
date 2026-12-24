# Film dublajı tonundaki sesler (23 Aralık 2026)

Oyundaki bütün konuşmalar bu takımla üretildi: 1.098 satır, 51 dakika (24 Aralık'ta dört yeni arkadaşla 1.310 satır, 63 dakika). Sesler tariften tasarlandı (VoxCPM2, Apache-2.0), hiçbir gerçek kişinin ya da dublaj sanatçısının sesi kopyalanmadı; filmler yalnız ton tarifi için dinlendi.

| Kim | Ses | Ton |
|---|---|---|
| Anlatıcı | `anlatici_e4` | sıcak erkek masalcı |
| Okti | `okti3` | meraklı çocuk |
| Mavi (ve adsız adalılar) | `mavi3` | neşeli postacı; oyunda ×0,92 (`build_voice.TEMPO`) |
| Kıskaç | `kiskac_s3` | telaşlı esnaf |
| Tosbi Dede | `tosbi2c` | yaşlı bilge; sonda biraz daha yaşlandırılır |
| Pus | `pus` | utangaç bulut |
| Bekçi Nur | `nur6c` | sıcak büyükanne; sonda biraz daha yaşlandırılır |
| Çıt / Seki | `cit4` / `seki2` | minik ve atik / güneşli ve sportif (24 Aralık) |
| Tını / Kömür | `tini1` / `komur1` | yumuşak ve hayalci / kalın ve iyi kalpli (24 Aralık) |
| Pıtır / Hışır | `pitir4` / `hisirc` | enerjik / uykulu |

Örnekler `ref/`, metinleri `sesler_ref.json`.

## Yeni satır eklenince

Hepsi bu klasörden (`cd art/voice/film`) çalışır. Üretim `voxcpm`, denetim `faster-whisper`, `transformers`, `librosa`, `praat-parselmouth` kurulu python ister; modeller ilk çalıştırmada iner (yaklaşık 10 GB). `ffmpeg` yolda olmalı.

1. `python3 liste.py` kaydı olmayan satırları `satirlar_tum.json`'a yazar (`--hepsi`: bütün satırlar).
2. `python3 is_yaz.py satirlar_tum.json tam.jsonl 7`, sonra `python uret.py tam.jsonl` (cümle başına yaklaşık 10 sn).
3. `python denet.py tam.jsonl tam.json` yanlış okuma (Whisper), kesik son, uzayan ünlü, hız ve perdeye bakar. `python3 sec.py tam.jsonl tam.json secim.json --liste y11.jsonl 11` sorunluları başka tohumla (11, 13, 17…) yeniden üretilecek listeye yazar ve her satırın en iyi kaydını seçer; liste `uret.py` ve `denet.py`'den geçirilip `sec.py` yeniden çalıştırılır.
   Arkadaş adı geçen satırlarda `python3 ad.py yaz` adı net duyulmayanları `y_ad.jsonl`'a yazar; üretip denetledikten sonra `python3 ad.py sec` adı duyulan kaydı seçer.
4. Hapşırık gibi oyunculuklu satır varsa: `python uret.py efekt.jsonl`, sonra `python birles.py` (parçaları `oyunlu/`'da birleştirir).
5. `python son_isle.py secim.json teslim` uzayan ünlüyü kısaltır, Nur ile Tosbi'yi yaşlandırır, dip sesini temizler, uçları kırpar.
6. `python3 -I ../import_add.py teslim`; sonra `python3 -I ../build_voice.py /tmp/yok --missing` 0 demeli.

## Bilinen tuzaklar

- **Uzayan ünlü:** "buharı", "dükkânım", "macera", "misafir", "lazım" gibi alıntı sözcüklerde model uzatır (Oguz'un şikâyeti). `kisalt.py` yalnız uzayan ünlüyü normalin 1,05 katına indirir; daha çok kısaltınca sözcük kırpık duyulur.
- **Hapşırık, "Mee!", horlama** düz okunur: `uret.py`'de `stil` alanıyla (oyunculuk tarifi) yalnız efekt üretilir, `birles.py` cümleyle birleştirir. Hapşıran sis Pus olduğu için hapşırık anlatıcı satırında da Pus'un sesidir.
- **"Önce…" ile başlayan kısa satır** başta fazladan hece alabiliyor: başına "Tamam. " konup üretilir, duraktan kesilir.
- Bellek: `uret.py` KV önbelleğini küçültür ve ara ara kendini yeniden başlatır; yoksa 16 GB'a kadar şişip Mac'i yavaşlatır.
- Astra'nın kör dinlemesinde 14 adım, 30 adımla eşit ya da daha iyi bulundu (8 çiftin 7'si); 14 daha hızlı.
- **Arkadaş adları:** kısa adlar komşu sözcükle karışabiliyor ("Seki şu" → "sekiz şu", "Çıt ışığın" → "çık ışığın"). Hikâyede arkadaşın adsız sözleri bütün arkadaşlarda aynı kayıttır (Okti'nin sesi): anahtar metinden üretilir, dört ses için oyunda kod değişikliği gerekir.
- **"Seki geldi. Sekiz işe…"**: Whisper bu kısa cümlede adı hep "8" diye yazar. Arkadaş adları ipucu olarak verilince (`initial_prompt`) on iki denemenin hepsinde "Seki" duyuldu; kayıt hatası değildir.
- **Düz ya da aceleci cümle:** `is_yaz.py` çıktısındaki satıra `stil` alanı eklenir (ör. `warm storyteller, slow and expressive, clear stress on the name`); aynı ses kalır, okuyuş yavaşlar ve canlanır. Tınısı kayan denemeler olur (perde ortancasına bak, dinlet). Virgül yerine üç nokta sözcüğü rahatlatır. "Seki" se-Kİ okunur; "Sekiğ" yazımı vurguyu artırır ama son heceyi uzatabilir. `vurgu.py` bir sözcüğün hece süresini ve perdesini ölçer, tek başına karar verdirmez.
