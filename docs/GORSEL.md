# Gerçekçi görünüm (25–26 Aralık 2026)

Oguz'un kararı: her şey gerçekçi, karakterler dahil ("1B"); yeni telefonda tam kalite, eskide kendiliğinden hafif. Referans görseller yalnız hedef kaliteydi: kopyalanmadı, hiçbir araca yüklenmedi.
Değişmeyenler: dış çizgi yok, ekran parlamaz, ada hep gündüz (gece yalnız Fener Nöbeti ve Ay), bloom ve parçacık modülü yok.

**Geri dönüş:** etiket `gorsel-geri-donus-2026-12-25` (0445c88c). "Eski hâline dön" denirse yalnız görsel commit'ler geri alınır. Oyunun içinde de kapanır: yeni görünümün bütün dalları `_PofiSky.w > 0.5` iken çalışır (`World/Nature.On`).

## Kalite kademesi
`Logic/App/ViewQuality` (Tam 2, Orta 1, Hafif 0) + `World/ViewCare`. iPhone 13 Orta açılır. Hafifte `_PofiPlain` = 1. Az bellekli telefonda dokular küçülür (`Core/MemoryCare`).

## Işık ve ortam: `World/Nature`
Her ekran kendi ortamını açar, `OnDisable`'da `End` ile kapatır: `Begin` ada · `Room` oda (`_PofiOda`) · `Cave` mağara (`_PofiOda.w > 1.5`) · `Dive` su altı (`_PofiDip`) · `Night` ve `Beacon` fener nöbeti (`_PofiGece`) · `Space` Ay.
Lambalar `LampsBegin/Lamp/LampsEnd`. Hikâye akşamı `Dusk` + `DuskSun` (altın saat, sonra mor; yüz hep okunur). Portre ışığı `Face`: stüdyo y −420'de kurulur, adanın su yüzü oraya uygulanmaz (yoksa yüz simsiyah çıkar).
Ton eşlemesi gölgelendiricinin içinde (`PofiTon`).
**Özel sahne ışığı ayrı sürüm:** oda, mağara, su altı, gece, uzay ve lambalar yalnız `_POFI_OZEL` açıkken derlenir (`Nature.Special`; `Begin` ve `End` kapatır). Adada kapalı kalmalı: kapalı dallar bile ekran kartını yoruyor, ada 1,5–2 kat yavaşlıyordu. `PofiDoga.hlsl` kullanan yeni gölgelendirici `#pragma multi_compile_fragment _ _POFI_OZEL` yazar; yalnız özel sahnede kullanılıyorsa `#include`'dan önce `#define _POFI_OZEL 1`.

## Kural
- Deniz (`Pofi/Sea`): dibi kendisi yalnız 1,1–2,6 m'den derinde çizer; sığda gerçek taban ağı şart (`Nature.Land`, `OutdoorGame.RealSea`).
- Zemin: iki patikanın arasında "yolun dışındaki çimen" öteki yola düşer, orada orta çimen rengi kullanılır (`PofiGround` `disari`).
- Dere ağzına süs konmaz (`MapWorld.BuildLakeShore`, `Stream.Edge`).
- Env modeli: `Data/env_v6_sizes.json` modelin GERÇEK boyunu tutar. Boy, yön, orijin eski dosyayla ±%2.
- Gölgelendirici seçimi `RealAssets.SetLook`: `kr_*`, `fn_*`, kristaller → `Pofi/Crystal`; Ay kiti (`Moons`) → `Pofi/Moon`; yaprak `_Frond`.
- Arayüz parçalarının dosya adı, boyu ve 9 dilim payı değişmez. Simge değişince `art/scripts/icon_holes.py <ad>`.

## Üretim (Blender 4.2, `bash art/gercekci/model/bl.sh <betik> …`)
| Ne | Nerede |
|---|---|
| Kaya, ağaç kabuğu, çimen, balina, deniz canlıları, fener, mağara, Ay | `art/gercekci/model/` |
| Bahçedeki mısır, çilek, domates | `art/gercekci/ekin/` (BENIOKU) |
| Palmiye, koru, ceviz bahçesi | `art/gercekci/oyun/` (PIL gerekir, doğrudan python) |
| Pişmiş gök, uzak adalar, manzara | `art/gercekci/pisir/` |
| Pencere, düğme, simge, kutlama resimleri | `art/gercekci/arayuz/` (kurulum `kur.py --pencere / --simge`, `kutlama.py --kur`) |
| Film ve yükleme resimleri | `art/gercekci/film/` (oyunun içinden çekilir, tarif `sahneler.md`) |
| Arkadaşların tüyü ve derisi | `art/arkadas/kurk.py`, `art/gercekci/model/tel.py`, oyunda `World/FurLayers` |
| Arkadaşların göz kapağı | model yeniden kurulunca sırayla, birer kez: `art/arkadas/kapak_boya.py` (kapalı gözdeki yerinden boyar), `art/arkadas/kapak_normal.py` (FBX'e kapalı gözün normalini yazar; Unity biçimlerin normalini almaz) |
| Adalıların yüzeyi | `art/code3d/adali/yuzey.py` |
| Takılar ve kumaş | `art/code3d/orme.py`, `takilar3.py`, `takilar4.py`; oyunda `Logic/Cosmetics/ItemSurface`, `World/ItemWeave` |

Gerçekçi hayvanlar (kaplumbağa, martı, kelebek; `Resources/Fauna`, `World/FaunaRig`, tek ayar `Fauna.On`): üretim, kaynak ve lisans kaydı `art/hayvan/KAYNAK.md`.

## Mac'te deneme (derleme beklemeden)
- `tools/preview/canli.cjs`: son CI paketini açar, `YAMA="Ground=_RippleStrength"` gibi seçilen gölgelendiriciyi depodaki hâliyle değiştirir. `ZORLA` genel değerleri zorlar, `KAMERA` serbest kamera, `DERIN` derinlik okur (`derinlik.js`). Komut içindeki `;` yerine `§`. `GOLGE` başka gölgelendirici klasörü, `OZEL=0` adanın hafif sürümü, `SINIRSIZ=1` + `DPR=4` tam yükte hız karşılaştırması (`fps`; Mac başka iş yaparken oynar, sırayla ikişer kez ölç).
  Serbest kamerada gök çizilmez ve oyun kendi kamerasına göre eler: önce geniş bir film kamerası açılır (`art/gercekci/film/sahne/ada.txt`).
- `tools/preview/masa.cjs` + `masa_ag.py`: tek modele bakma masası. `tools/esya-bak`: kodla kurulan eşyayı dosyaya döker.
- Paket: `tools/preview/pack.sh`, sonra `sik.py` (önizlemeyi küçültür). iPhone belleği simülatörde `footprint -p <WebContent>` ile ölçülür.

## iPhone sürümü bu Mac'te (26 Aralık 2026)

Web önizlemesi iPhone'un grafik sistemini (Metal) denemez: 62 ve 63'te `Pofi/Craft` yalnız iPhone'da derlenemediği için ev içi, dalış eşyaları ve sepet görünmedi, web'de her şey yerindeydi. Bu yüzden görünüş değişikliği TestFlight'tan önce benzetimde açılır:

1. `gh workflow run ios.yml --repo amy60946/game-app --ref <dal> -f sim=true -f push=true` → `pofi-ios-sim` paketi (imza ve TestFlight yok).
2. `xcodebuild -project Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -derivedDataPath <klasör> ARCHS=arm64 CODE_SIGNING_ALLOWED=NO`
3. `xcrun simctl install <cihaz> <PofiAdas.app>`, sonra `simctl launch --console-pty`. Komutlar uygulamanın `Documents/pofi_cmd.txt` dosyasına yazılır (`Core/SimCommands`, yalnız bu derlemede); `fps`, `mem`, `pink` ölçer.

`Editor/ShaderGuard` derlenemeyen gölgelendiricide işi durdurur, `ShaderMetalTests` bilinen tuzakları yakalar. Benzetim iPhone'un hızını göstermez; akıcılık telefonda ölçülür.

## iPad ve Android sürümü bu Mac'te (26 Aralık 2026)

- iPad: aynı `pofi-ios-sim` uygulaması iPad benzetimine kurulur.
- Android: `gh workflow run ci.yml --repo amy60946/game-app --ref <dal> -f sim=true` → `pofi-android-sim` (yalnız APK, mağaza anahtarıyla imzalanmaz, Play'e gitmez, web önizlemesini yenilemez). Emülatör: ARM64, `-gpu host`; hem `-force-vulkan` hem `-force-gles30` ile açılır (Android telefonlar ikisinden birini kullanır).
- Aynı betikler üç cihazda da çalışır (`tools/cihaz/`; `CIHAZ` = simctl UDID'si ya da adb adı, `KLASOR` = çıktı klasörü): `cihaz.py ac|yolla|resim`, `sayfalar.py` (bütün sayfalar + yerleşim ölçümü), `tur.py oyunlar.txt` (13 oyun), `filmler.py` (25 sahne), `firtina.py <sn> <tohum>` (zorlama).
- `gorevler.py [sayaç…]`: oyun içi her görevin "Git"ine basar, hedefe yürütür, orada yapılacak iş var mı bakar (önce yüksek seviye + `showall 1`). Yeni görev eklenince 0 sorun olmalı.
- `filmler.py [sahne…]`; `SIK=2` ile iki saniyede bir resim (bütün hikâye ~320 kare): açı bozuksa (kayanın içi, kesilen oyuncu) `film.txt` planı düzeltilir. Değişen plan derlemeden denenir: `story filmtext <metin>` + `story film <sahne>`.
- Android: `cihaz.py ac -force-vulkan` ve `ac -force-gles30` ile iki çizim yöntemi ayrı ayrı denenir. Paket `ci.yml` `sim=true` → `pofi-android-sim`. Her derleme başka deneme anahtarıyla imzalanır: yenisi eskisinin üstüne kurulmaz ve sessizce eski sürüm denenir. Önce `adb uninstall com.gameapp.oyun`, sonra `adb install`; çıktıda `Success` aranır.
- Avlusuna girilen geniş yapı tek ağ olsa da kameranın önünü kapatan parçaları `CameraClear.AddParts` ile solar (tapınak); göz hizasındaki asılı süsler `CameraClear.Add(t, 0.15f)`.
- Adadaki yazı ve rozetler göstergelerin arkasına girmez: yer adı ve pano balonu `MapScreen.LabelRoom`, Güneş Taşı rozeti `UpdateStoneBeacon`. Ekranın kenarına yeni bir gösterge konursa ikisine de payı eklenir.
- `PofiDebug layout` (`Core/LayoutCheck`): örtülen, parmağa küçük ya da ekrandan taşan düğme ve kesilen yazı. Yeni sayfa ya da pencere eklenince üç cihazda 0 sorun olmalı.
- Küçük düğmenin dokunma alanı `UI/TouchRoom` ile görünmeden 44 noktaya büyür (kural `Logic/App/TouchArea`, testli: komşu düğmenin üstüne çıkmaz). Yeni düğme için ayrıca iş gerekmez; görünüşü büyütmeden önce buna bakılır.
