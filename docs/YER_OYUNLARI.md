# Yer oyunları, günlük döngü ve performans (22 Aralık 2026)

İstek (Oguz): fener oyunu çok basit, mağara ve öteki eksik yerlere Gezegen Koşusu ayarında oyun; grafik iyileştirme (tasarım + hız); tekrar eden döngünün dünyadaki benzerlerine bakılarak kırılması; hikâyenin eksikleri; yenilikçi animasyon; açık kaynak araç araştırması. Kararlar Oguz'un isteğiyle Claude'a bırakıldı.

## Dünyadaki benzerlerden öğrenilenler

| Örnek | İyi yanı | Zayıf yanı | Bizdeki karşılığı |
|---|---|---|---|
| Animal Crossing ([oyun geliştiricilerinin yorumu](https://thenextweb.com/news/we-got-5-game-devs-to-explain-why-animal-crossing-is-so-damn-good), [zaman tasarımı](https://uxdesign.cc/the-value-of-time-in-animal-crossing-14f80dfcde8d)) | Gerçek saat, her gün küçük ve farklı bir şey, müzeye dolan koleksiyon | Kaçırılan gün pişmanlık yaratabilir | Keşif Teknesi gerçek saatle döner, Merak Dolabı dolar; kaçırılan bir şey yok |
| Cozy Grove ([inceleme](https://www.vice.com/en/article/bvx9vw/cozy-grove-is-ok-telling-players-to-log-off-its-delightful)) | "Bugünlük bu kadar" diyebilir | Sabırsız çocuk için yavaş | Tekne yoldayken baskı ve geri sayım yok |
| Finch ([App Store](https://apps.apple.com/app/1528595748), [tasarım eleştirisi](https://ixd.prattsi.org/2025/09/design-critique-finch-ios-app-2/)) | Dost keşfe çıkar, küçük bir hikâyeyle döner | Dönüş yazı ağırlıklı | Tekne gözle görülür: yelken açar, ufukta kaybolur, hatırayla döner |
| My Talking Tom ([App Store](https://apps.apple.com/app/1337578317)) | Bakımın yanında çok sayıda kısa oyun | Reklam ve sürekli tüketim döngüsü | Yer oyunları reklamsız, coin'siz, günlük XP sınırı içinde |
| UNICEF RITEC-8 ([çocuklar için iyi oyun ölçütleri](https://www.unicef.org/childrightsandbusiness/media/1146/file)) | Özerklik, yaratıcılık, duygu, ilişki | | Kaybetme yok, ipucu var, süre baskısı yok |

Bulmaca ve uzamsal oyunla beceri arasındaki ilişki için bulunan çalışmalar yalnız birlikte görülmeyi gösteriyor ([özet](https://psychologicalscience.org/?p=108495)). Bu yüzden hiçbir yerde "zekâ geliştirir" gibi bir iddia kullanılmadı.

## Kararlar

1. **Her yere ayrı bir oyun duygusu.** Gezegen Koşusu refleks oyunu; fener planlama ve yol gösterme, mağara düşünme (ayna ve ışık), koy serbest keşif ve temizlik oldu. Aynı oyunun üç kılığı yapılmadı.
2. **Kaybetme yok.** Fenerde gecikme yalnız yıldız sayısını etkiler, mağarada ipucu, koyda süre yok. XP sınırı mini oyunlarınki; inci ve Güneş Taşı yalnız gerçek görevden.
3. **Fener finali korundu.** İlk nöbet adanın finalidir (eski ödül ve hikâye sayfası aynen); sonra her gece yeniden oynanır.
4. **Sekiz deniz dostu** fener ile koyu bağlar; tanışılanlar adanın açığında da görünür.
5. **Tekrarı kıran döngü: Keşif Teknesi.** Atıştırmalık → yer seç → 2 saat → hatıra + kısa bilgi. 20 hatıra, 5 yer. Mavi yerine tekne seçildi, çünkü Mavi haber ve rehber akışlarını taşıyor.
6. **Bahçe sulama hafifledi:** hikâye bitince Pus günde bir kez bahçeyi sular.
7. **Hikâye:** fenerin yanmasından sonra ada susuyordu; bekçilik sahnesi ve dört ek sahne eklendi. Metinler en çok 6 kısa cümle.
8. **Kayak ve sörf** bu turda açılmadı: aynı şerit oyununun kılıkları olurdu. Yerlerini koruyorlar.

## Araçlar (açık kaynak, API, MCP)

| Araç | Karar | Neden |
|---|---|---|
| Blender `bpy` (GPL, PyPI) | Kullanıldı | 31 model, 32 simge ve LOD'lar kodla üretildi; çıktı bize ait, kredi harcanmadı |
| Playwright + Chrome | Kullanıldı | Ekran görüntüsü ve çizim yükü ölçümü |
| Codex CLI | Kullanıldı | Bağımsız kod incelemesi |
| Unity MCP (resmî ve [mcp-unity](https://github.com/CoderGamester/mcp-unity)) | Kullanılmadı | Açık Unity Editor ister; bu projede derleme GitHub'da |
| Blender MCP | Kullanılmadı | Çalışan Blender ekranı ister; betik aynı işi tekrarlanabilir yapıyor |
| Quaternius / Kenney hazır modeller | Kullanılmadı | Adanın çizim diline uymuyor |
| Çocuk verisi gönderen reklam, analiz ya da yapay zekâ servisi | Kullanılmadı | Oyuna yeni dış servis eklenmedi |

Performansta Unity'nin kendi önerileri izlendi: [URP ayarları](https://docs.unity3d.com/Manual/urp/configure-for-better-performance.html), [ölçüm](https://docs.unity3d.com/Manual/urp/understand-performance.html).

## Performans ölçümü

`tools/preview/perf.js`: web önizlemesi, 1000 × 462, aynı kamera noktaları, 3 sn ortalama.

| Yer | Üçgen önce | Üçgen sonra | Fark | Çizim çağrısı önce → sonra |
|---|---|---|---|---|
| Ev önü (açılış) | 750 bin | 588 bin | −%22 | 421 → 422 |
| Ev | 602 bin | 503 bin | −%16 | 300 → 300 |
| Kumsal | 144 bin | 117 bin | −%19 | 67 → 69 |
| Tapınak | 481 bin | 423 bin | −%12 | 186 → 186 |
| Çam ormanı | 504 bin | 451 bin | −%11 | 216 → 216 |
| Yürürken 1 | 880 bin | 643 bin | −%27 | 469 → 470 |
| Yürürken 2 | 803 bin | 609 bin | −%24 | 413 → 415 |

Yürürken en uzun kare: önce 16,3 ve 28,9 ms, sonra 10,4 ve 10,6 ms (tek koşum; bu değer koşumdan koşuma oynar). Yeni oyunların yükü düşük: fener 29, mağara 52, koy 35 çizim çağrısı; üçgen 40 binin altında (ilk sürümde, süsler eklenmeden ölçüldü).

Sınırlar: çizim çağrısı sayısı azalmadı. Ortalama kare hızı Mac'te değişmedi, çünkü Mac bu yükün çok üstünde. Telefonda kazanç ölçülmedi; TestFlight'ta denenmeli.

![Yeni oyunlar](yer_oyunlari/oyunlar.jpg)
![Ada](yer_oyunlari/ada.jpg)

# Canlı ada turu (22 Aralık 2026, ikinci istek)

İstek: "Oyna" tek tuş olmasın; tasarım, grafik ve animasyon bir üst düzeye çıksın; oyunun bütün döngüsü tamamlansın; ödül anları, deniz, yürüme ve giysiler iyileşsin.

## Ne eklendi

| Alan | Eklenen |
|---|---|
| "Oyna" | Top (yakala, at), baloncuk (basılı tutup şişir, Okti patlatır), saklambaç (kıpırdayan yeri bul). `Logic/Pet/PlayGames`, `UI/PlaySession`; ada ve ev aynı kodu kullanır (`World/PlayActor`). Kaybetme ve puan yok |
| Hareket | Zıplama (`Logic/Island/HopMotion`), denizde ve gölde yüzme, 3 zıplatan mantar (`World/BouncePad`), yüzülerek gidilen adacıkta günlük sürpriz, sudan çıkınca silkelenme |
| Görünüm | Saydam sığ su, kıyı köpüğü, şelale (`World/Waterfall`), bulut gölgesi, Okti'nin ayağında yatan çimen |
| Ödül anları | Basılı tutulan sandık, inci çıkaran istiridye, dönen seviye madalyası, parmakla konfeti (`UI/Moments`) |
| Günün yolu | Beş durak: bakım, oyun, ada işi, yer oyunu, macera (`Logic/Meta/DayPath`). 1, 3, 6 ve 10 tamamlanan günde yeni takım. Seri yok, ara verince hiçbir şey kaybolmaz |
| Giysi | Temel tişört ve şort yeniden kesildi; dört takım (futbolcu, bahçıvan, pijama, dalgıç), `art/code3d/okti_sets.py`. Takımlar satılmaz, `game_items` tablosunda yoktur |

## Araçlar

| Araç | Karar | Neden |
|---|---|---|
| Three.js, React Three Fiber, Rapier, three-mesh-bvh | Kullanılmadı | Tarayıcı içindir; oyun Unity'de. Geçiş oyunu baştan yazmak olurdu. Fikirleri (su, çimen, fizik hissi) Unity gölgelendiricisi ve C# ile yapıldı |
| Blender `bpy` | Kullanıldı | Takımlar, temel giysi, simgeler |
| `arjun988/blender-skills` (MIT) | Kurulmadı | Yaptığı işi depodaki betikler zaten yapıyor |
| LitMotion (MIT) | Eklenmedi | Yeni paket bağımlılığı getiriyor; mevcut geçiş kodu yetiyor |
| C++ çizim motoru | Kullanılmadı | Unity'nin çizimi yeterli; ayrı motor iki platformda bakım yükü |
| ElevenLabs | Kullanılmadı | Ücretli; ses zinciri Marketing'de ve onaylı |
| OpenAI "next generation game development" yazısı | Fikir alındı | Ayak altında yatan çimen, silkelenme, hareket hâlinde model denetimi |

## Ölçüm (Mac, web önizlemesi, 1000 × 462)

Üçer koşum, eski sürümle dönüşümlü. Çizim çağrısı ve üçgen değişmedi (göl 372 → 381, meydan 394 → 403, öteki yerler ±3). Kare hızı farkı koşumlar arası oynamanın içinde. Telefonda ölçülmedi.

# Süzülme ve yaşayan ada (22 Aralık 2026, üçüncü istek)

İstek: iki oyun videosunun tasarım dilini, hareketini ve işlevini referans al. Videolar kare kare izlendi. Yalnız genel fikirler alındı; karakter, model, görsel ya da kod alınmadı.

| Videoda görülen | Oyunda karşılığı |
|---|---|
| Uçurumdan koşup kolları açarak süzülme, geri çekilen kamera, yumuşak iniş | Okti'nin eteği denizanası gibi açılır (`HopMotion.Gliding`, `World/Glide` `GlidePose`). Yerden 1,5 m yüksekten düşerken kendiliğinden; tuşa basınca iner |
| Rüzgârla bulutlara yükselme | Üç yerde yukarı esen rüzgâr (`WindColumn`); yerleri haritadan bulunur (`IslandTerrain.WindSpots`) |
| Yük taşıyan deve kervanı | Yük taşıyan yengeç kervanı (`World/CrabCaravan`), evin güneyindeki kumsalda |
| Kahramanla koşan leopar | Okti'nin peşine takılan yavru yengeç; bir süre sonra ailesine döner |
| Kum parıltısı, ayak izi, toz | `PofiGround` kum taneleri, `PofiPrint` açık kenarlı iz (12 sn), koşarken toz |
| Uzakta mavileşen dağlar | `PofiHaze.hlsl`; kuşbakışı haritada kapalı |
| Alçak gün batımı ışığı | Alınmadı: "ada hep gündüz" kararı geçerli |

Güvenlik kuralı: süzülürken yarın ve yüksekten ağacın üstünden geçilir, ama yalnız meydana yürüyerek ya da yüzerek bağlı yere inilir (`IslandTerrain.Landable`). Çocuk joystick'i bırakırsa Okti en yakın iniş yerine kendiliğinden kayar. Süzülmenin puanı, sayacı ve ödülü yoktur.

## Göz hizası: referans videoya göre görünüş ve his (22 Aralık 2026)

Kullanıcı isteği: ekteki oynanış videosuna (OpenAI'nin oyun geliştirme yazısındaki demo) çok benzer yakınlık, tepki, yürüyüş ve ayrıntı; oyun
baştan değişmez, mevcut oyun referans kapsamında en iyi hâline getirilir. Video hem Claude hem Codex ile kare kare incelendi. Alınan şey
ilkelerdir; karakter, model ve marka alınmadı, video hiçbir üretim aracına verilmedi. Referans bir bilgisayar oyunu (Unreal Engine); bizim
hedef cihaz telefon, bu yüzden aynı his daha ucuz yollarla kurulur.

| Referanstaki his | Bizde nasıl | Nerede |
|---|---|---|
| Kamera yerde, kahraman büyük, ufuk görünür | eğim 24 → 14°, yapı yanında 21°, süzülürken 15°; yokuşta bakış tepeye kalkar; durunca %17 yaklaşır | `MapScreen.TargetCamera`, `CamPitch` |
| Yolu saran sık bitki örtüsü | 7 tür, 6.500 bitki; ağaç altında eğrelti, yol kenarında uzun ot ve çiçek, kıyıda saz; ayak basınca yana yatar | `Logic/Island/Flora` (testli), `World/PlantMeshes`, `World/Undergrowth`, `Pofi/Flora` |
| Oluklu, yosunlu ağaç gövdesi, toprağa giren kök | kabuk gölgelendiricide (doku yok), kökler araziye uyarak kodla | `Pofi/Toon` `_Bark`, `World/TreeRoots` |
| Toprak patika | kenarı girintili, gömülü taşlı, dibi koyu; ağaç altında yaprak döküntüsü; göl kıyısı çamurlu | `Pofi/Ground` `Detailed`, maske `tools/flora-bake` |
| Hacimli bulutlar | bir kez pişmiş 360° resim (`art/sky/pano.html`, Codex yazdı); piksel başına tek okuma | `Resources/Art/sky_clouds`, `Pofi/Sky` `_Pano` |
| Gölde yansıma | çevre bir kez çekilir, su onu dalgacıkla yansıtır; sürekli ikinci çizim yok | `World/LakeMirror` |
| Orman ışığı, havada tozlar | ışık demeti ve polen, iki çizim | `World/ForestLight`, `Pofi/Shaft` |
| Suya dalma | suda Zıpla = yay çizip başüstü dalar, altından geçip neşeyle çıkar; yardan suya atlayınca da | `PetWalker` `_diving`, `_under` |
| Havada halkalar | rüzgârın önünde 5'er halka; geçince esinti. Sıra, süre, puan yok | `Logic/Island/SkyTrail` (testli), `World/SkyRings` |
| "Keşfedildi" anı | adı olan köşeye ilk varışta kısa kurdele; ödül ve eksik listesi yok | `MapScreen.Discovery`, `SeenTips` `found_*` |
| Kahraman oyuncuya bakar | 2,8 sn durunca Okti çocuğa döner; kelebek gelip başına konar | `PetWalker.Viewer`, `World/Butterflies` |

Görünüş ayarı canlı denenir: `PofiDebug camp <yürüyüş°> <yapı°> <süzülme°>`, `PofiDebug mat <gölgelendirici> <özellik> <değer>`
(ör. `mat Pofi/Ground _Detail 0`, `mat Pofi/Sky _Pano 0`, `mat Pofi/Toon _Bark 0`).
Bilerek alınmayanlar: karanlık mağara, yoğun sis, parlama (bloom), kamera sarsıntısı, sıralı ya da süreli halka.

## Tasarım ayrıntısı ve küçük oyunlar (23 Aralık 2026)

Kullanıcı isteği: referans oynanış videosunda saniye saniye işaretlenen ayrıntılar (kökle sarılı kaya, yosunlu geniş gövde, halat köprü, taşlar arasında
akan dere, tek tek görünen çam dalları, su altı, halkalardan geçme, toprak patika, sis) ve bunlardan yola çıkan yeni küçük oyunlar. Analiz Astra 6.3,
geliştirme Claude, denetim yine Astra. İlke alındı; karakter, model, görsel ve kod alınmadı. Her şey kodla üretilir, yeni hazır varlık yok.

### Doğa

| Ayrıntı | Bizde nasıl | Nerede |
|---|---|---|
| Çamda ayrık dallar, dal arasından gök | dallı ağaç kodla; yaprak kartı + gövde tek ağda, dal ucu açık içi koyu | `Logic/Island/TreeShape`, `World/TreeMeshes`, `Pofi/Leaf` |
| Kökle sarılı iri kaya, devrilmiş dev kütük, yar tepesinde çamlar | yerleri kuralla bulunur; patikayı, kapıyı, dereyi kapatmaz | `Logic/Island/{NatureShape,Wilds}`, `World/NatureMeshes`, `Pofi/Nature` |
| Taşlar arasında dere, küçük çağlayan, odun ve halat köprü | derenin yolu haritaya oyulur; köprüler yürünür | `Logic/Island/Stream`, `World/StreamView`, `Pofi/Brook`, `Pofi/Fall` |
| Orman tabanında sis ve ışık demeti | yere yatık sis şeritleri; parlama yok | `World/ForestLight`, `Pofi/Shaft` |
| Kaya tabakası, yosun, çatlak | gürültü tek ortak dokudan | `PofiRock.hlsl` |

### Yerlerin oyunları (hepsi kaybetmesiz, yıldızsız, süresiz; sayaç yalnız "oynandı")

| Yer | Oyun | Ne yapılır | Vay ânı |
|---|---|---|---|
| Dağ | Bulut Basamakları (`ClimbScreen`, hike) | dokun yakına, basılı tut uzağa atla; düşeni Pus tutar | bulutların üstü, zirvede çiçeklenen ada |
| Rüzgâr Tepesi | Halkalı Süzülüş (`SoarScreen`, ski) | parmakla süzül, halkalar kanat izini boyar | izin gökte resim olarak kalması |
| Yelken Sahili | Rüzgâr Postası (`SailScreen`, surf) | tekneyle dağılan sakinlere mektup | yanından geçen balina |
| İskele | Balina Şarkısı (`WhaleScreen`, fishing) | dinle, aynı baloncuklara dokun | balinanın sıçrayışı |
| Kumsal | Kumsal Ustası (`SandScreen`, sand) | kaz, kule dik, süsle; su kanaldan akar | gün batımı, yengeçlerin taşınması |
| Mercan Koyu | derinlik (`ReefScreen.Depths`) | aynı kurallar | yosun ormanı, dağılan sürü, uzaktan geçen balina |
| Fener | gecenin konuğu (`LightWatchScreen.Guest`) | parıltıya ışık tut | balina, fenerler, yıldız yağmuru, yunuslar, ay gökkuşağı (5 gecede bir döner) |

Adada düğmesiz sürprizler: tapınak avlusunda yaprak dansı (`World/LeafDance`: beş öbek → gökte kelebek, balina, kuş, kalp) ve fener yandıktan sonra Pus'un
gezici yağmuru (`World/PusRain`). Kod bağlantısı `MapScreen.Wonders`. Oyunların en güzel ânında anı resmi çekilir (`UI/Memories`): Defter › Günlük'te durur,
yalnız cihazdadır, bağlantı kapanınca silinir.

### Sis hikâyesinin devamı

Yeni sahneler bir yerin oyunu ilk kez oynanınca gelir, sırayı değiştirmez: `ex_sand` (fırtına kumsalı), `ex_sail` (dağılan sakinler adayı göremiyor), `ex_soar` (sis
küçük bulut parçaları), `ex_whale` (balina o gece korkmuş bir buluta şarkı söylemiş), `ex_leaf` (rüzgâr döndü), `ex_peak` (Pus: "Sis bendim"), `ex_rain` (sis adanın
yağmuru oldu).

Ayıklama: `PofiDebug minigame hike|ski|surf|fishing|sand`, sonra `game start|auto 1|at N|state|finish`.

## Bütün oyun aynı dilde (23 Aralık 2026, ikinci tur)

Kullanıcının isteği: logo, giriş, film, portreler, bahçe, ev içi, Ceviz Yakala, dükkân, eşyalar, festival alanı, "Dağ", Rüzgâr Tepesi, geçit, kamp ateşi, dalış, süsleme ve göstergeler dahil eski görünüşte kalan her şey yeni dile geçsin; çocuk her yerde bir becerisini kullansın.

| Yer | Çocuk ne yapıyor | Beceri |
|---|---|---|
| Festival (`FestivalScreen`) | Kıskaç'ın ritmini dinler, davulda tekrar eder, sonra kendi ritmini uydurur | işitsel bellek, sıra |
| Dalış (`DiveScreen`; deniz ve göl) | Gölgeye benzeyen üç eşyayı dipte arar, istiridyeyi uyandırır | görsel eşleme, yön |
| Ceviz Yakala (`CoconutScreen`, `NutOrders`) | Sipariş fişindeki ürünleri yakalar, ötekini bırakır | seçici dikkat, dürtü kontrolü |
| Evi topla (`TidySession`) | Her eşyayı kendi yerine sürükler, kitapları boyuna göre dizer | sınıflama, karşılaştırma |
| Bahçe (`GardenScreen`) | Tohumu, suyu, hasadı parmağıyla sürükler; beklerken ot çeker | sıra, özen |
| Dükkân (`PearlTray`) | İncileri tepsiye dizer, para üstünü görür | toplama, para |
| Dolap (`WardrobeScreen`, `Occasions`) | "Dışarısı yağmurlu, ne giydirsek?" | neden-sonuç |
| Süsleme (`DecorateScreen`) | Eşyayı odaya sürükler, döndürür, duvarı boyar | uzamsal planlama |
| Oyna (`PlaySession`) | Topu çembere nişanlar, aynı baloncuğu seçer, izi sürer | nişan, eşleme, izleme |

Hiçbirinde puan, süre ya da başarı yüzdesi yoktur; sayaçlar yalnız `<id>_played`.

**Dükkân eşyası:** yeni eşya items.json'da `fresh` ile gelir ve sunucunun kataloğu onu tanıyana kadar dükkânda görünmez (`Logic/Shop/Shelf`). Önce ortak `game_items` önerisi.

**Oynanışa dokunmayan küçük sürprizler** (`World/Delights`, `Whirl`, `LeafDance`, `Butterflies`): görev değildir, bir şey istemez, ödül vermez.

**Giriş kartında canlı gösterim** (`UI/GestureDemo`): okumayan çocuk da ne yapacağını görsün diye el, kartın ortasında o oyunun hareketini yapar (gezdir, dokun, basılı tut, vur, yakala). Yeni yer oyunu `IntroArt` içinde bunu çağırır.

**Bulutlar** (`Logic/Island/CloudShape`, `World/Clouds`): altı biçim bir kez örülür, bütün gökyüzü paylaşır. Loblar tek gövdedir; ayrı küre dizilmez (uzaktan boncuk dizisi gibi görünüyordu).

**Uzak hücreler** (`World/FarCells`): 24 m'lik süs hücresinin tamamı uzak görünüm eşiğini geçince içindeki ağaç, çalı ve kayaların uzak hâli tek ağda çizilir (hücre başına en çok üç çizim). Kök yeri, ton, huş, kar ve sonbahar dönüşü köşelerde taşınır (`Pofi/Leaf` `_Cell`): görünüş tek tek çizilenle aynıdır. Yaprak malzemesine yeni bir tür özelliği eklenirse `FarCell.Bake` içindeki `kind`'a da eklenir.

**Günün sürprizleri ve şantiye** (`World/SurpriseModels`): kabuk, kelebek, balon, uçurtma, mantar, kumdan kale, martı; odun, dal, direk ve kiriş. Her biri tek ağ. Hareketleri `Surprises.Update`'te, parça sırası değişmedi.

**Yüzey yönü:** kodla örülen parçada dışa bakması gereken yüz içe bakarsa oyunda delik görünür. `Craft.Lathe` yönünü kendi bulur; `Sheet` için normal = ∂w × ∂u; ince eşya `Craft.Thin` ile iki yüzlü olur.

## Kutlamalar (23 Aralık 2026)

Kullanıcı isteği: örnek videodaki kupalı kutlama gibi, ama onunla sınırlı kalmadan, başarının türüne göre değişen ve sesli kutlamalar. Video kare kare Astra 6.3 ile çözümlendi; alınan şey **kurgu ve hareket dilidir** (görsel, kupa, yazı ve renk alınmadı):

| Videoda | Neden işe yarıyor | Bizde |
|---|---|---|
| Kapalı küçük nesne büyür | merak | kapalı ahşap kapaklı lomboz |
| Yüzleri açılır, kupa fırlar | sürpriz, asıl an | altı kapak çekilir, çocuğun giydirdiği Okti içinden çıkar |
| Hedefi aşıp oturur | canlılık | `Party.Spring` (ahşap %5–7, Okti %13) |
| Yıldız damga gibi iner | vurgu | deniz yıldızı kasnağa konar |
| Kurdele açılır, 23 → 24 | ne başarıldığı | kurdele ortadan açılır, eski seviye yenisine döner |
| Üç ödül sırayla, halkayla | ne kazandığı | rafta seviye hediyesi + açılan yerler |
| Düğme en son, ışık geçişi | bitti duygusu | "Harika!", kasnaktan tek ışık |

**Türüne göre** (`UI/PartyMoments.cs`, `UI/Moments.cs`, `UI/GrowUpCard.cs`, `Screens/LevelUpCelebration.cs`):

| Başarı | Sahne | Süre | Oyunu durdurur mu |
|---|---|---|---|
| Seviye atlama | lomboz | ~3,5 sn, dokununca hızlanır | evet |
| Okti büyüdü | adadaki dönüşüm + iç içe baloncuklar | ~3 sn | evet |
| Aile onayladı (inci) | istiridye: inci yavaşça yükselir, kalp, seyrek taç yaprağı | ~3,3 sn | evet (kısa) |
| Yeni yer açıldı | pusula iner, iğne yeri bulur, tabela | ~4,3 sn | hayır |
| Rozet | halatla inen ağaç madalyon, deniz yıldızı damgası | ~3,7 sn | hayır |
| Yer oyunu bitti | gemi çanı (dokununca yine çalar), Okti sevinir, XP sayarak gelir | ~2,5 sn | sonuç penceresi |
| Görev ödülü ("Al") | birkaç yaprak, iki arp notası | <1 sn | hayır |

Kurallar: en çok 5,5 sn; ekran boyu beyaz patlama, yanıp sönme ve sarsıntı yok; ödül sahneden **önce** kayda geçer; belirsiz ödül (çark, kutu piyangosu) yok; aynı kutlama oturumda yinelendikçe kısalır (`Party.Speed`); "hareketi azalt" açıksa sıçrama ve konfeti azalır. Kısa sahneler `PartyQueue` ile sırayla oynar, büyük sahne sürerken bekler. Sesler `Audio/Sfx.Party.cs` (kodla, hepsi aynı beş notalık dizide). Çizimler `art/ui_ada/kutlama.py` → `Resources/Games/kt_*`, yer simgeleri `simgeler.py yer_*`. Yeni bir kutlama gerekirse `Party` parçalarıyla kurulur. Ayıklama: `PofiDebug moment level 5 | place region_cave | badge | grow | oyster | chest`.
