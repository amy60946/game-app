# Gerçekçi hayvanlar: kaynak ve kullanım

Kaplumbağa (çöl kaplumbağası), martı ve kelebek (kral kelebeği) modellerinin aslı: https://github.com/SkyeShark/eidoverse-video
`work/bestiary/animals_in_progress/models/{desert_tortoise,western_gull,monarch}.glb`, commit `0676dc105387dd164e312ff13547bd31bf3a53f6`.

**Lisans (26 Aralık 2026'da okundu):** yapımcı X'te hayvanların CC0 olduğunu ve ticari kullanılabileceğini yazdı; deponun LICENSE dosyası ise AGPL-3.0 ve
model dosyaları için ayrı bir not yok. Dosya düzeltilmeden App Store'a çıkılmaz; TestFlight'a girmeden önce yeniden okunur. Depodan kod alınmadı.
Lisans metni: https://github.com/SkyeShark/eidoverse-video/blob/0676dc105387dd164e312ff13547bd31bf3a53f6/LICENSE. Buradaki üç model o dosyalardan küçültülerek ve dokusu yeniden pişirilerek türetildi; bizim eserimiz değildir.

## Üretim
- `bash art/gercekci/model/bl.sh art/hayvan/oyun.py <glb klasörü> <çıktı> [kaplumbaga marti kelebek]` → `Assets/_Pofi/Resources/Fauna/hy_*` (model, `_renk`, `_yuzey`). Kaynak GLB'ler depoda yok.
- Duruş denemesi: `dotnet run --project tools/hayvan-kare -- <kare>` → `bl.sh art/hayvan/oynat.py …` (oyundaki kurallar, Unity'siz).

## Oyunda
- Tek ayar: `Fauna.On` (`Logic/Island/FaunaPose.cs`). Kapalıyken ada eski martı ve kelebeklerle kurulur, kaplumbağa çıkmaz. Ayıklama: `PofiDebug fauna 0|1|tortoise [i]|gull [i]|state`.
- Duruş `FaunaPose`, davranış `Tortoise`, yerler `FaunaSpots` (Logic, testli: `FaunaTests`); Unity tarafı `World/FaunaRig`, ışık `Pofi/Hayvan`, içe aktarma `Editor/FaunaImporter`.
- Hafif görüntüde (`ViewQuality.Light`) bir kaplumbağa, sürü başına iki martı; gölge yok.
