# Bildirimler — çocuk açısından değerlendirme ve karar (22 Ekim 2026)

Klinik sınır geçerlidir: bu belge bir tanı ya da puanlama önermez. Amaç, haberin çocuğa yardım etmesi ve onu baskı altına almamasıdır.

## Soru

Ebeveyn yeni görev girince ya da bir görevi onaylayınca çocuk bunu oyunda görsün mü? Oyun kapalıyken telefona bildirim (push) gitsin mi?

## Yararları

- **Öngörülebilirlik:** Çocuk ondan ne beklendiğini bilir. Bu, 6–12 yaş için kaygıyı azaltır.
- **Hemen geri bildirim:** "Aferin, onaylandı" anı, ödülü davranışa bağlar. Gecikince bu bağ zayıflar.
- **Özerklik:** Görevi çocuk kendi zamanında ve kendi seçimiyle görür ("ne zaman yapacağıma ben karar veririm").

## Riskleri

- **Sürekli dürtme:** Sık bildirim "dışarıdan kontrol" hissi verir. Öz-belirleme kuramına göre bu iç motivasyonu düşürür; görev "yapılacak iş" olur, oyun "iş yeri" olur.
- **Ret ve olumsuz haber:** "Reddedildi" ya da "yapmadın" gibi sözler utanç ve kaçınma doğurur. Çocuk oyunu açmaktan kaçabilir.
- **Kaçırma korkusu ve geri sayım:** "Son 2 saat", seri bozulma uyarısı ve kırmızı sayaç gibi öğeler kaygı yaratır. Kaygıya yatkın çocuklarda bu daha belirgin olabilir.
- **Uyku ve okul:** Gece ya da derste gelen bildirim uykuyu ve dikkati böler.
- **Oyunun bölünmesi:** Mini oyun ortasında gelen haber akışı keser ve can sıkar.

## Karar

### 1. Oyun içi haber: AÇIK (sakin biçimde)

Kural kodda: `Assets/_Pofi/Scripts/Logic/App/Notices.cs`, testi `NoticeTests`.

- **Toplu gösterim:** Bir seferde en çok 3 haber çıkar. Fazlası "+N haber daha" olarak tek satırda özetlenir. Birden çok yeni görev tek cümle olur: "Ev Görevleri panosunda 2 yeni görev var".
- **Önce olumlu haber:** Sıra ödül, onay, yeni görev ve "bir daha deneyebilirsin" şeklindedir. Olumlu haberde pet sevinir ve yumuşak bir ses çalar. Olumsuz haber sessiz ve kısadır.
- **Ret dili yumuşak:** "{görev}: istersen bir daha deneyebilirsin". Ebeveynin notu yalnızca Ev Görevleri panosunda görünür, ekranda büyük harflerle çıkmaz.
- **Baskı dili yok:** "Son", "kaçırdın", "acele et" gibi sözler ve geri sayım kullanılmaz. Büyüyen kırmızı görev sayacı da yoktur.
- **Oyun bölünmez:** Mini oyun, kart oyunu ve etkinlik sırasında haberler kuyrukta bekler. Çocuk adaya, eve ya da bir panoya dönünce gösterilir.
- **Gerçek ödül:** Ödül verilince "Ödülün hazır!" çıkar. Ödül bekletilince "şimdilik bekleyecek · coinlerin sende" çıkar ve coin kaybı yoktur.

### 2. Cihaz bildirimi (push, oyun kapalıyken): KOD HAZIR, KAPALI

- `PushPolicy.Enabled = false` durumunda oyun cihaz anahtarını sunucuya kaydetmez (`register_push_token` çağrılmaz). Bu yüzden çocuğun telefonuna hiçbir bildirim gitmez.
- İleride açılırsa kurallar şunlardır:
  - **Ebeveyn açar:** ParentApp → çocuk ayarı. Varsayılan kapalıdır.
  - **Yalnız olumlu ya da nötr türler:** `task_assigned`, `task_approved`, `reward_given`. Ret, "yapamadı" ve hatırlatma hiçbir zaman push olmaz.
  - **Sessiz saatler:** 20:00–08:00 arası ve okul saatlerinde gönderilmez.
  - **Günlük sınır:** Günde en çok 1 push. Birden çok haber tek bildirimde toplanır.
- Açmadan önce bu kuralların sunucu tarafında da yazılması gerekir. Bu, `ortak` deposunda bir öneri olur: `push-apns` ve çocuk bildirimlerinde sessiz saat, günlük sınır ve ebeveyn izni. Telefon tarafı için Unity'ye Mobile Notifications paketi ve iOS push yetkisi eklenmelidir.

## Kimin ne yapması gerekir

- **Kullanıcı:** Push'u açmak isterse karar verir. Önerimiz, önce oyun içi haberlerin bir süre denenmesidir.
- **ParentApp penceresi (push açılırsa):** çocuk başına "telefona haber" ayarı.

## Güncelleme — çocuğa anlık bildirim, oyun tarafı (2 Aralık 2026)

Kullanıcı kararı K7 B (2 Kasım 2026) ve "bildirim fonksiyonunu da yaz" (2 Aralık 2026). Yukarıdaki "KOD HAZIR, KAPALI" bölümünün
yerine geçer. Kurallar sunucuda (ortak `akislar.md` "Çocuğa push"): varsayılan kapalı, yalnız ebeveyn Moyo'da açarsa, günde en çok
bir, sessiz saatlerde hiç, metin genel ("Adada yeni bir haber var!").

Oyunun yaptığı (yalnız iOS uygulaması, yalnız "push" işaretli derleme):

1. Her eşitlemede (en çok 10 dakikada bir) `child_push_settings_me()` okunur.
2. **26 Aralık 2026 kullanıcı kararı: izni çocuk verir.** İlk girişte, arkadaş seçildikten sonra ve ada açılmadan önce tek kısa
   pencere: "Sana adadan haber gönderelim mi?" (çocuk Moyo'yu bilmez, metinde adı geçmez; ailenin onayı yalnız "Evet, gönder"den sonraki
   kısa yazıda). Aynı boyda iki düğme: yeşil "Evet, gönder" → iOS / Android'in kendi sorusu; açık renkli, kolay okunan "Şimdi değil". "Ebeveynine göster" ve ebeveyn sorusu (çarpma) kalktı. Eski kayıt ve yeniden kurulumda adada, iki
   ipucu arasında sorulur. **En çok iki kez (kullanıcı kararı 26 Aralık 2026, akşam):** "Şimdi değil" diyene ikinci ve son soru,
   beklemeden, çocuk ilk kez "Yaptım" dediğinde (`ChildPush.TaskDone`, `TasksScreen.AskPush`: sevinç yazısı ve sesi bitince). "Evet, gönder" diyene ya da
   cihazın iznini reddedene yeniden sorulmaz. Ebeveyn Moyo'daki anahtarı kapalıyken açarsa istek yenidir: bir kez daha sorulur.
   Deneme koduyla bütün akış: `PofiDebug push test new`.
   Eski "Ebeveynine göster" kartının sayıları bu soruyu engellemez: `ChildPush.Renew` onları bir kez siler (63'te eski oyuncuya soru hiç çıkmıyordu,
   izin istenmediği için oyun iPhone Ayarlar › Bildirimler'de de görünmüyordu). iPhone'da verilmiş ya da reddedilmiş izin korunur.
3. Oyun Kids Category dışında olduğundan Apple 1.3'teki ebeveyn kapısı şartı uygulanmaz; Kids'e geçilirse kapı geri gelmelidir.
4. İzin tek başına bildirim başlatmaz: cihaz anahtarı yalnız ebeveyn Moyo'da "Çocuğa bildirim"i açtıysa `register_push_token(anahtar, 'child', 'ios')` ile kaydedilir; her oturumda yenilenir.
5. "Şimdi değil" diyen sonradan açabilir: adada profil menüsü › **Haberler** (yalnız izin verilmemişken görünür) aynı çocuk sorusunu açar; çarpma sorusu çıkmaz ve sorulan iki sorunun sayısına girmez (26 Aralık 2026). Cihazın izni kapatılmışsa nereden açılacağını söyler. Veli için Ayarlar › "Çocuğa bildirim" satırı durur (Ayarlar'ın tamamı ebeveyn sorusunun arkasında). Çıkışta anahtar `unregister_push_token` ile silinir.

Kod: `Logic/App/ChildPush.cs` (kurallar, testli), `Runtime/Core/PushBridge.cs` + `Plugins/iOS/PofiNative.mm` `PofiPush*` (iOS),
`GameBootstrap` (ayar okuma, kayıt), `ScreenBase.ChildPushAsk` (çocuğa soru), `PetSelectScreen` ve `MapScreen.Push.cs` (ne zaman), `ScreenBase.ChildPushExplain` (Ayarlar'daki veli açıklaması).

Henüz denenmedi: yerel (iOS) kod ve bildirim yetkisi ilk kez "push" işaretli TestFlight derlemesinde doğrulanır
(`docs/TESTFLIGHT.md` "Çocuğa bildirim"). Bildirimin çalışması için ayrıca Moyo'daki ebeveyn anahtarı gerekir.

