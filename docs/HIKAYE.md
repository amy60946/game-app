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

## Film

Ana hikâyenin 25 sahnesi film gibi oynar (kullanıcı, 23 Aralık 2026: "2. ile ilerleriz"): adalılar adada durur, söylenen şey gerçekten olur, kamera cümleye göre plan değiştirir, yazı alt banttadır. Yan sahneler (`ex_`, `grow_`, `job_`) konuşma kutusuyla kalır.

- **Metin** `senaryo.txt` → `story.json`; **sahneleniş** `Resources/Data/film.txt`. Cümle eklenir, silinir ya da yer değiştirirse film.txt'deki satır numaraları da değişir; `FilmTests` uyuşmazlığı yakalar.
- **Yer:** `yer: <yer> back:<arkada görünecek yer | sea>`. Köşeyi oyun seçer (`MapScreen.FindSet`); uygun yer yoksa sahne konuşma kutusuyla oynar.
- **Oyuncu:** `ad[@eşya] ileri yan yukarı [gizli]`, metre. `yan` artı ise kameraya yakın. `mark` görünmez hedef, `tower` fenerin ışık odası.
- **Dönüm noktası ekranda görünür** (Astra 6.3 denetimi, 23 Aralık): anlatılan eşya `ride <kim> 0.4 0 0.45` ile elde, yüzün altında ve kameradan yana durur; yapı anlatılıyorsa önce `show`. Özel parçalar: `bridge` (dört tahtası eksik), `bridge1` (biri eksik), `ceiling` (mağara tavanı, yalnız yakın planda), `list8` (sekiz yıldızlı liste).
- **Beden dili** (28 Aralık 2026): `crouch 1` arkadaş çömelir (ayakları yerde kalır; `float` eksi verilmez, ayak yere batar), `touch <kim>` yakındaki kol onun omzuna uzanır, `point back|<kim>` boştaki kol gösterir; `crouch 0`, `touch off`, `point off` bırakır. Kıskaç'ın tuttuğu taş kıskacın ucunda (`ride kiskac 0.44 -0.36 0.34`), iri kapak kenarından tutulur ve yana açılır (tutanın yüzü açık kalır). İnce yaprak (liste, sayfa, mektup, defter) iki elle, kendi kenarlarından ve arkasından tutulur: yazının önünden kol geçmez (`HandHold.Sheet`). Havada duran çanın direği `bellpost`.
- **Baş kadrajda kalır** (28 Aralık 2026, geniş iPhone ekranı): kadraj kesme anındaki yerlerle kurulur; anılan oyuncu sonra yokuşa yürür, yükselir ya da kabarırsa kamera kendiliğinden biraz yukarı bakar, ayaklar sığmazsa görüş açılır (`Logic/Story/FilmFrame`, testli; `MapScreen.Film.cs` `FilmKeep`). film.txt'de bunun için ayar gerekmez. Yer planlarında (`sea`, `up`, `top`, `show`, `vista`, `land`, `high`, `at`) çalışmaz.
- **Altyazı ve sıçrama payı** (28 Aralık 2026): kadraj altyazı bandının o anki yüksekliğini bilir (`StoryPlayer.Band`; iPad'de iki satırlık cümle bandı yükseltir), yakın planda çene bandın üstünde kalır. `cam`'den sonra aynı planda `hop`, `react jump` ya da `react clap` varsa oyuncunun başına baştan yer bırakılır (`Foresee`); betikte ayrıca pay verilmez. `cam show <yapı>` önünde yarım kalan oyuncuyu gizler.
- **Denizde yüzen** her yeni eşya `HullFoam.Float` altına konur (dalgayla iner çıkar, su çizgisinde köpük). Elde taşınan küçük eşya `ride <kişi> <boy> 0 <ileri>` ile verilir: avuçların içine `HandHold` yerleştirir. "Dön" ile "kes" aynı ana yazılabilir: kadraj eşyanın dönmüş yerini kullanır (`FilmActor.HeldAt`).
- **Kabaran Pus** (`puff`) yakın planda en iri hâline göre çerçevelenir (`Foresee`). Başkasının yakın planında başı kadraja sığmayan oyuncu çizilmez. Oyuncunun bastığı ve önündeki eğrelti yatar (`_PofiTread`).
- **Eşyanın duruşu:** `plank` yokuşa kendisi yatar, tekneler suya oturur, yerdeki fenerin ışığı zemine doğru söner. Liste ve sayfayı tutan elin bileği sayfanın arkasındadır, yalnız parmaklar kenardan görünür (`World/HandHold`). Arazideki tek köşelik sivri uçlar yüklenirken törpülenir (`BakedField.Blunt`): `island_v6.bytes` değişmedi.
- **Zamanlama:** `wait 1.2` saniye, `until 0.6` cümlenin %60'ı söylenince (sesi varsa sese, yoksa yazıya göre), `said` cümle bitince. Sesler değişince sahneleniş kendiliğinden uyar.
- **Planlar:** `wide`, `two A B`, `close A`, `low A`, `over A B`, `up kule`, `land`, `high`, `at`, `sea` (açık denize bakış; `fx path sea` altın yol, `sail` gelen tekne), `top kule` (fenerin ışık odası yakından), `show <yer>` (adadaki gerçek yapı, kapısının olduğu yandan), `vista` (oyuncuların omzundan uzağa). `close` bir eşyaysa sonuna yakınlık yazılır (0,4 = daha yakın). Oyuncuların boyundan ve ekran oranından hesaplanır: model ya da ekran değişince elle ayar gerekmez. Sona `yumusak` yazılırsa kesme yerine kayar.
- **Kural:** cümle başına bekleme en çok 7 sn, sahnede yanıp sönen beyaz ışık yok, akşam ışığı ekranı karartmaz, her sahne "Atla" ile geçilir.
- Deneme: `PofiDebug story film <sahne>` · `story filmtext <metin>` (satır sonu `\n`; sahnelenişi yeniden derlemeden değiştirir).

## Araştırma

Uyarlanan dinamikler: herkesin kendi eksiği olması, korkulanın aslında korkan olması, tekrar eden sahnede küçük değişiklik, yanlış açıklamalarla ilerleyen
komik sır, kötü karakter yerine yanlış anlama, iki aşamalı ödül anı, günde bir ana an ve sakin kapanış. Hiçbir eserden karakter, ad, cümle ya da olay
örgüsü alınmadı. Bilerek uzak durulanlar: unutma büyüsü, kalp taşını yerine koyma, konuşan ateş, ölüm yolculuğu, ışığa çekilen soğuk canavar. Kaynaklar belgede.
