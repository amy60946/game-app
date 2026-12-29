# Gerçekçi hayvanlar: kaynak ve kullanım

Kaplumbağa (çöl kaplumbağası), martı ve kelebek (kral kelebeği) modellerinin aslı: https://github.com/SkyeShark/eidoverse-video
`work/bestiary/animals_in_progress/models/{desert_tortoise,western_gull,monarch}.glb`, commit `0676dc105387dd164e312ff13547bd31bf3a53f6`.

**Lisans kaydı (26 Aralık 2026):**
- Yapımcının sözü: X'te (https://x.com/SkyeSharkie/status/2136258846113120573 altında) hayvanların CC0 olduğunu ve ticari kullanılabileceğini yazdı.
- Deponun o günkü hâli: LICENSE AGPL-3.0; `eidoverse/bestiary/README.md` "kit ve varlıkları deponun lisansıyla" diyor; bu üç model için ayrı bir not yok. Yazılı lisans ile yapımcının sözü henüz aynı değil.
- Proje kararı: yapımcının sözüne dayanılarak TestFlight denemesine girer. App Store incelemesinden önce lisansa yeniden bakılır.
- Depodan kod alınmadı, çalıştırılmadı.

Lisans metni: https://github.com/SkyeShark/eidoverse-video/blob/0676dc105387dd164e312ff13547bd31bf3a53f6/LICENSE. Buradaki üç model o dosyalardan küçültülerek ve dokusu yeniden pişirilerek türetildi; bizim eserimiz değildir.

## Üretim
- `bash art/gercekci/model/bl.sh art/hayvan/oyun.py <glb klasörü> <çıktı> [kaplumbaga marti kelebek]` → `Assets/_Pofi/Resources/Fauna/hy_*` (model, `_renk`, `_yuzey`). Kaynak GLB'ler depoda yok.
- Duruş denemesi: `dotnet run --project tools/hayvan-kare -- <kare>` → `bl.sh art/hayvan/oynat.py …` (oyundaki kurallar, Unity'siz).

## Oyunda
- Tek ayar: `Fauna.On` (`Logic/Island/FaunaPose.cs`). Kapalıyken ada eski martı ve kelebeklerle kurulur, kaplumbağa çıkmaz. Ayıklama: `PofiDebug fauna 0|1|tortoise [i]|gull [i]|state`.
- Duruş `FaunaPose`, davranış `Tortoise`, yerler `FaunaSpots` (Logic, testli: `FaunaTests`); Unity tarafı `World/FaunaRig`, ışık `Pofi/Hayvan`, içe aktarma `Editor/FaunaImporter`.
- Hafif görüntüde (`ViewQuality.Light`) bir kaplumbağa, sürü başına iki martı; gölge yok.

## Denetim (26 Aralık 2026)
- iPhone benzetimi (iPhone Air, Metal, 972cc557): üç hayvan da görünüyor, martılar yaklaşınca kalkıyor, `pink` 0, günlükte hata yok. Benzetim telefonun hızını göstermez.
- Web (Mac, aynı yer, açık / kapalı): kaplumbağanın yanında 578 / 571 bin üçgen, 340 / 338 çizim; martıların yanında 1.002 / 986 bin üçgen.
- Sonradan değişen: kabartma yönü kanatla döner, çayırdaki kaplumbağanın köşesinde iri ot yok (`KeepClear`).
- Deneme komutları: `fauna state`, `fauna tortoise 0|1`, `fauna gull 0..3`, `fauna 0|1` (ada yeniden açılınca).
