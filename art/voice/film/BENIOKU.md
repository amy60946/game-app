# Film dublajı tonundaki sesler (23 Aralık 2026)

Oyundaki bütün konuşmalar bu takımla üretildi: 1.098 satır, 51 dakika. Sesler tariften tasarlandı (VoxCPM2, Apache-2.0), hiçbir gerçek kişinin ya da dublaj sanatçısının sesi kopyalanmadı; filmler yalnız ton tarifi için dinlendi.

| Kim | Ses | Ton |
|---|---|---|
| Anlatıcı | `anlatici_e4` | sıcak erkek masalcı |
| Okti | `okti3` | meraklı çocuk |
| Mavi (ve adsız adalılar) | `mavi3` | neşeli postacı; oyunda ×0,92 (`build_voice.TEMPO`) |
| Kıskaç | `kiskac_s3` | telaşlı esnaf |
| Tosbi Dede | `tosbi2c` | yaşlı bilge; sonda biraz daha yaşlandırılır |
| Pus | `pus` | utangaç bulut |
| Bekçi Nur | `nur6c` | sıcak büyükanne; sonda biraz daha yaşlandırılır |
| Pıtır / Hışır | `pitir4` / `hisirc` | enerjik / uykulu |

Örnekler `ref/`, metinleri `sesler_ref.json`.

## Yeni satır eklenince

1. `python3 -I art/voice/build_voice.py <çalışma> --missing` eksikleri listeler; satırlar `[{key, role, who, text, tts}]` olarak `satirlar_tum.json`'a yazılır.
2. `is_yaz.py satirlar_tum.json tam.jsonl 7` → `uret.py tam.jsonl` (Mac'te, `voxcpm` kurulu python; cümle başına yaklaşık 10 sn).
3. `denet.py tam.jsonl tam.json` yanlış okuma (Whisper), kesik son, uzayan ünlü, hız ve perdeye bakar. `sec.py tam.jsonl tam.json secim.json --liste y11.jsonl 11` sorunluları başka tohumla (11, 13, 17…) yeniden üretilecek listeye yazar ve her satırın en iyi kaydını seçer.
4. `son_isle.py secim.json teslim` uzayan ünlüyü kısaltır, Nur ile Tosbi'yi yaşlandırır, dip sesini temizler, uçları kırpar.
5. `python3 -I art/voice/import_add.py teslim`; sonra `--missing` 0 olmalı.

## Bilinen tuzaklar

- **Uzayan ünlü:** "buharı", "dükkânım", "macera", "misafir", "lazım" gibi alıntı sözcüklerde model uzatır (Oguz'un şikâyeti). `kisalt.py` yalnız uzayan ünlüyü normalin 1,05 katına indirir; daha çok kısaltınca sözcük kırpık duyulur.
- **Hapşırık, "Mee!", horlama** düz okunur: `uret.py`'de `stil` alanıyla (oyunculuk tarifi) yalnız efekt üretilir, `birles.py` cümleyle birleştirir. Hapşıran sis Pus olduğu için hapşırık anlatıcı satırında da Pus'un sesidir.
- **"Önce…" ile başlayan kısa satır** başta fazladan hece alabiliyor: başına "Tamam. " konup üretilir, duraktan kesilir.
- Bellek: `uret.py` KV önbelleğini küçültür ve ara ara kendini yeniden başlatır; yoksa 16 GB'a kadar şişip Mac'i yavaşlatır.
- Astra'nın kör dinlemesinde 14 adım, 30 adımla eşit ya da daha iyi bulundu (8 çiftin 7'si); 14 daha hızlı.
