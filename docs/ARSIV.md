# Koddan çıkarılan kapalı özellikler

27 Aralık 2026, Oguz'un kararı: mağaza incelemesinde soru doğurabilecek, çocuğun açamadığı bölümler koddan çıktı. Son hâlleri `arsiv/kapali-ozellikler-2026-12` etiketinde durur (28 Aralık'ta çıkanlar: `arsiv/kapali-ozellikler-2026-12-28`). Neden çıktıkları ve geri koyma adımları: https://claude.ai/artifact/9HRQ2YKJpFWtE1bd5Sb2WB

| Ne | Nereden çıktı | Geri koymak |
|---|---|---|
| Masa oyunları: Renk Eşle, Domino, Kule | `Logic/Cards`, `CardSession`, `CardsScreen`, `Resources/Games` görselleri, `badge_cards_10`, `dq_cards_1`, `card_*` açılışları, `cards.*` yazıları | "Masa oyunları" kaydı geri alınır (`git revert`) |
| Eski düz çizimli küçük oyunlar: Arkadaşa Yardım, Balık Tutma (olta), Yüzme/Sörf/Kayak şeritleri, eski Mağara, Dağ ve Ceviz ekranı | `MiniGameScreen`, `Logic/Fishing`, `Logic/MiniGames` içindeki kurallar, `dq_help_1`, eski `mg.*` yazıları ve 8 ses. Yerlerini 3B oyunlar almıştı, hiçbir yerden açılmıyordu | "Eski küçük oyunlar" kaydı geri alınır; aynı kayıttaki dalış balıkları kalır |
| Çocuğa bildirim kurallarının ilk taslağı | `Notices.cs` içindeki `PushPolicy` ve testi. Kurallar sunucuda (`push-apns`), oyunun akışı `ChildPush` durur | "PushPolicy" kaydı geri alınır |
| Gece düzeni (28 Aralık 2026) | `PetCare.NightCycle` ve buna bağlı kurallar: 21.00–07.00 arası uyuyan arkadaş, gece göğü, yalnız gece ya da gündüz bulunan parıltı eşyaları (`collection.json` `time`), "uyuyor" yazısı ve 5 kaydı. 14 Ekim'den beri kapalıydı, ada hep gündüz | Etiket `arsiv/kapali-ozellikler-2026-12-28`; "Gece düzeni ve görünüm denemesi" kaydı geri alınır |
| Görünüm deneme düğmesi (28 Aralık 2026) | `UI/LookToggle`, `Look.Set/Stylized`, `RealAssets.ApplyLook` (eski ve yeni görünümü karşılaştıran "Stil" düğmesi). 15 Ekim'den beri kapalıydı | Aynı etiket ve kayıt |

Eski kayıttaki ilerleme silinmez: tanınmayan alanlar kayıtta aynen durur (`GameState.Unknown`, test `Cikarilan_oyunlarin_eski_kaydi_acilir_ve_saklanir`).
