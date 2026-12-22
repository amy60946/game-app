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
