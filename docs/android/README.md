# Pofi Adası (Moyo Oyun) — Android

Plan belgesi: "Moyo ekosistemi: Android geçiş planı" (https://claude.ai/artifact/XWnAEzZGqA27AVp35LCQ8y).
Durum (11 Aralık 2026): başlangıç kodu hazır; Unity derlemesi ve gerçek cihaz denemesi yapılmadı.

## Yol

Aynı Unity projesi. `.github/workflows/ci.yml` › `build-android` (GameCI, Linux) zaten vardı (imzasız deneme APK'sı);
şimdi imza secret'ları varsa Google Play'e yüklenecek **imzalı AAB** üretir. Elle: Actions → CI → Run workflow →
"Android de derlensin mi?" işaretli.

**Google Play dahili testi (24 Aralık 2026, kullanıcı isteği: yükleme kendiliğinden olsun):** Actions → CI → Run workflow →
dal seç → "Android'i derle ve Google Play dahili testine yükle" işaretli. Derler, AAB'nin beklenen yükleme anahtarıyla
imzalandığını denetler (`tools/ci/android-signature.sh`), `com.gameapp.oyun` dahili testine yükler (`tools/android/play_upload.py`).
- Yalnız elle başlatılan çalışmada; push ile Play'e bir şey gitmez. Başka kanala yüklemez, mağaza yayını Play Console'da elle.
- Anahtar dosyası yok: GitHub işi Google'a anahtarsız girer (Workload Identity Federation). GitHub › game-app › Settings ›
  Secrets and variables › Actions › **Variables**: `PLAY_WIF_PROVIDER` ve `PLAY_SERVICE_ACCOUNT` (gizli değildir). Hizmet hesabının
  Play Console'da yalnız test kanallarına sürüm izni olur. Kurulum parent-app `docs/android/README.md` madde 6.
- Mağaza değişikliği incelemedeyken yükleme hata verir (incelemeyi iptal etmemek için).
- Yükleme takılırsa yalnız `play-internal` işini yeniden başlat ("Re-run failed jobs"); oyun yeniden derlenmez.
- **Mağaza sürümü:** Google Play'de herkese (üretime) çıkacak sürüm "Mağaza sürümü" de işaretlenerek derlenir: deneme kodları ve
  deneme paneli kapanır. Play Console'da sürümün adı "Mağaza sürümü <no>" olur; "Yalnız test <no> (deneme kodları açık)" adlı
  sürüm üretime çıkarılmaz.
- `play_upload.py`, `test_play_upload.py` ve `play-requirements.txt` üç uygulamada aynıdır, kaynağı parent-app `tools/android/`:
  burada elle değiştirilmez, oradan kopyalanır.

## Neler hazır

| Yer | Ne |
| --- | --- |
| `Editor/ProjectSetup.cs` | Android paket adı `com.gameapp.oyun` (kullanıcı kararı 11 Aralık 2026), IL2CPP + ARM64 (Play 64 bit ister), hedef API kurulu en yüksek, minSdk 26 (vardı), yatay ekran (vardı) |
| `Editor/BuildScript.cs` | GameCI'ın imza argümanları gelirse AAB + `bundleVersionCode` = iş numarası; gelmezse deneme APK'sı |
| `ci.yml` › `build-android` | `ANDROID_KEYSTORE_B64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD` secret'larını GameCI'a verir |
| `Plugins/Android/PofiNative.androidlib` | Java: kısa titreşim (izinsiz, `performHapticFeedback`) ve Android Keystore AES-GCM ile şifreli saklama |
| `Runtime/Audio/Haptics.cs` | Android'de yerel titreşimi çağırır (yerel parça yoksa sessizce kapanır) |
| `Runtime/Core/AndroidSecureStore.cs` | oturum belirteci Android'de şifreli; eski PlayerPrefs değeri ilk okumada taşınır. `GameBootstrap` artık `SecureStoreFactory.Create()` kullanır (iOS ve web'de yine PlayerPrefs) |

- **QR ile bağlanma (20 Aralık 2026):** uygulama içi ZXing okuyucusu (`Plugins/Android/…/PofiQr.java` + `PofiQrActivity.java`, `com.journeyapps:zxing-android-embedded`; 22 Aralık 2026'dan beri, eski Google Play hizmetleri okuyucusunun yerine): okuma cihazda, ağa çıkmaz, görüntü kaydedilmez; kamera izni yalnız giriş ekranında ebeveyn kapısından sonra okuyucu açılınca istenir (ortak `hukuk/11` §7.1). Telefonun kendi kamerasıyla okutulan `pofiadasi://baglan?kod=…` bağlantısını `PofiLinkActivity` oyuna iletir (kod yalnız kutuya yazılır).
- **Çocuğa bildirim (20 Aralık 2026):** Firebase Cloud Messaging (`PofiPush.java`, `Core/PushBridge.cs`). Firebase'de **Android uygulaması `com.gameapp.oyun`** eklenmeli ve indirilen `google-services.json` game-app'te secret `ANDROID_GOOGLE_SERVICES_JSON` olmalı; yoksa bildirim kapalı. Anahtar yalnız veli izniyle istenir (`firebase_messaging_auto_init_enabled` false); Firebase ölçümü ve teslim istatistiği kapalı.

## Google Play'e özel

- **Aileler programı:** hedef kitle çocuk olduğu için Play Console › Uygulama içeriği › Hedef kitle ve içerik: yaş grupları,
  "Aileler için tasarlandı" politikası. Oyunda üçüncü taraf reklam / analitik SDK'si yok (CLAUDE.md kuralı); öyle kalmalı.
- **Reklam kimliği (27 Aralık 2026'da bakıldı):** pakette `AD_ID` izni yok; Firebase'in ölçüm ve reklam ayarları manifestte kapalı. Aileler politikası
  çocuk uygulamasında bu izni istemememizi söylüyor: izin bir eklentiyle gelirse `ci.yml` mağaza paketini durdurur.
- **Bildirim paketi (Firebase Cloud Messaging, 27 Aralık 2026'da bakıldı):** reklam ya da ölçüm paketi değil; Google'ın Firebase ve API şartlarında
  çocuk uygulamasında kullanımı yasaklayan bir hüküm bulunamadı (açık bir "çocuk için uygundur" cümlesi de yok). Kendiliğinden başlamaz
  (`firebase_messaging_auto_init_enabled=false`): kimlik yalnız ebeveyn Moyo'da bildirimi açınca oluşur. Veri güvenliği formunda "Cihaz veya diğer
  kimlikler" (Firebase kurulum kimliği; amaç: uygulama işlevi) işaretlenir. Kaynak: support.google.com/googleplay/android-developer/answer/9893335,
  firebase.google.com/docs/android/play-data-disclosure.
- **Veri güvenliği formu:** ortak `hukuk/00-olgular.md`'deki oyun verileriyle doldurulur.
- **Ses:** iOS'taki "sessiz düğmesine rağmen müzik" ayarının Android karşılığı yok, gerek de yok (medya ses düzeyi).

## Denenecekler (ilk derlemeden sonra, gerçek telefonda)

- Düşük ve orta düzey telefonda kare hızı (URP ayarları, gölge, su), ısınma
- Dokun-yürü ve iki başparmak (joystick + kamera), çentikli ekranlarda güvenli alan
- Titreşim, müzik, giriş kodu ve oturumun uygulama kapanıp açılınca sürmesi (şifreli depo)
- Geri tuşu: açık panel kapanmalı, oyun kendiliğinden kapanmamalı (Unity'de `Escape` tuşu olarak gelir; ayrı iş)

## Senin yapacakların

Moyo'daki hesap adımlarının aynısı (parent-app `docs/android/README.md`), bu depo için: yükleme anahtarı
(`keytool -genkeypair -v -keystore pofi-upload.jks -alias pofi -keyalg RSA -keysize 2048 -validity 10000`) ve dört
secret. Firebase gerekmez (oyunda bildirim yok).
