# Hapşıran Sis: Moyo Oyun'un hikâyesi (sürüm 2, 23 Aralık 2026)

Kaynak metin `docs/hikaye/senaryo.txt`; oyuna `python3 -I docs/hikaye/kur.py` ile girer (`Resources/Data/story.json`). Metin yalnız senaryoda düzeltilir.
Okunur hâli: https://claude.ai/artifact/GNqoCkeVjrMujWMV5VeCxC

## Ana fikir

Bir sabah ada sise uyandı ve herkesin işi yarım kaldı. Sis hapşırıyor, çünkü sis aslında **korkunca kabaran küçük bulut Pus**.
Okti'nin aklında hep sekiz iş var, hiçbirini bitirmiyor. Çocuk evde bir iş bitirince adada bir **Güneş Taşı** ısınır, ailesi onaylayınca ışıldar.
Taş ücret değil, bitmiş işin ışığıdır. Hikâyenin kötüsü yok: herkesin bir yarımı, herkesin bir korkusu var.

| Kişi | Yarım işi | Beceri | Sis için ne sanıyor |
|---|---|---|---|
| Okti | sekiz iş birden | hepsi | ilk o anlıyor: "sis hapşırdı" |
| Kıskaç | dükkânın tabelası "DÜK…" | Takım Çalışması | çorbasının buharı |
| Mavi | kendi mektubu | Bilgi | yanlış adrese gelmiş paket |
| Tosbi Dede | uyuyakaldığı masal | Dayanıklılık | kendi esnemesi |
| Pıtır | tepenin ardını görmek | Güç | saklambaç (haklı!) |
| Hışır | sonunu unuttuğu şarkı | Odak | Pıtır ne derse |
| Pus | herkese yetecek atkı | Nezaket | "Ben koyunum. Mee!" |
| Bekçi Nur | günlüğündeki cümle: "Feneri ben…" | | |

## Bölümler ve oyun

| Bölüm | Çocuk ne yapar | Gerçek görev | Ne değişir |
|---|---|---|---|
| 1 Hapşıran sis | Kıskaç'a iki hindistan cevizi | gerekmez | ilk bitmiş iş |
| 2 Yarım kulübe | hediye taş, malzeme, kulübe | hoş geldin macerası (onaysız) | Mavi'nin evi, mektup kutusu |
| 3 Ben koyunum | koydaki sis | 1 taş | Pus adada, "koyun" olarak |
| 4 Tosbi Dede'nin köprüsü | köprü | 4 taş | iskele, bekçinin ilk sayfası; son tahtayı Pus yakalar |
| 5 Mağaranın yankısı | ışıklı yol, Kristal Işığı | 6 taş | Pus ışıktan ürker, **kristal** ışığı yumuşatır |
| 6 Bağıran fener | ilk Fener Nöbeti | 10 taş | **dönüm noktası**: çorba kapağı küçük gelir, Pus saklanmaya uçar, Nur döner |
| 7 Saklambaç | her gün Pus'u bulmak, Ada Şenliği (Sv 12) | sürer (yarım işler) | Pus "ben bulutum" der |
| 8 Fısıldayan ışık | zirve (Sv 13), yumuşak fener (kristal Pus'un fikri) | sürer | Pus yağmur bulutu, nöbet listesinde çocuk |

Bölüm bitince **Okti'nin listesi** iner ve biten işin yanına yıldız basılır (`UI/OktiList`); gelecek işler listede yalnız çizgidir.

## Kurallar

- Ana sahneler **tek zincir** (`after`): fener yanmadan sonrası, sonrası olmadan öncesi oynamaz. Testler baştan sona oynatır (`StoryTests`).
- Sonraki bölümün açılışı ertesi gün (`nextDay`); taş hikâyeyi geçtiyse beklemez. Yapılmış işi "yapalım" diyen sahne atlanır (`before`). Pus kayıpken onunla konuşulan yan sahne bekler.
- Rehberi atlayan ve eski kayıtlı oyuncu takılmaz: sayacı olmayan anlar oyunun durumundan anlaşılır (`StoryDirector.Known`). Saat bir haftaya kadar geri alınınca gün yeniden sayılmaz; daha uzun geri dönüş düzeltilmiş saattir, hikâye takılmasın diye yeni gün olur (hikâyede inci ya da taş yok).
- Onay gelmezse hikâye suçlamaz, geri sayım yapmaz: oyunlar, saklambaç, adalı istekleri sürer. Sis geri gelmez, çocuğun yokluğuna bağlanmaz.
- "Yaptım" → o becerinin adalısı sevinir, taş ısınır (`spark.*`). Onay → taş ışıldar, yarım iş ilerler (1, 5, 15, 30 yıldız; günde bir sahne). "Tekrar dene" → "taşın hâlâ sıcak".
- Yarım işler oyun içi dildir; beceri puanı, tanı ya da ölçü değildir. Hiçbir yıldız geri alınmaz.
- Bir sahnede en çok 6 cümle; uzun cümle 14, kısa cümle (8 yaş ve altı) 8 kelime. İkinci sütun kısa, üçüncü sütun yalnız 13+ için farklıysa.
- Eski kayıt: `StoryState.Version` < 2 ise ilerleme oyundaki duruma göre yeniden kurulur, geçmiş sahneler Defter'de; feneri yakmış oyuncu 6. bölümün dönüm noktasını görür.
- Yeni sahne: senaryoya yaz → `kur.py` → testler → `build_voice.py --missing` → ses.

## Araştırma

Uyarlanan dinamikler: herkesin kendi eksiği olması, korkulanın aslında korkan olması, tekrar eden sahnede küçük değişiklik, yanlış açıklamalarla ilerleyen
komik sır, kötü karakter yerine yanlış anlama, iki aşamalı ödül anı, günde bir ana an ve sakin kapanış. Hiçbir eserden karakter, ad, cümle ya da olay
örgüsü alınmadı. Bilerek uzak durulanlar: unutma büyüsü, kalp taşını yerine koyma, konuşan ateş, ölüm yolculuğu, ışığa çekilen soğuk canavar. Kaynaklar belgede.
