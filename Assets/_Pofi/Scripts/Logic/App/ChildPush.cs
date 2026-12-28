using System;
using System.Threading;
using System.Threading.Tasks;
using Pofi.Logic.Services;

namespace Pofi.Logic.App
{
    /// <summary>Çocuğa anlık bildirimin bu cihazdaki durumu (kayıtta tutulur).</summary>
    [Serializable]
    public sealed class ChildPushState
    {
        public bool Allowed;            // veli kapının arkasında kabul etti ve iOS izni verildi
        public bool Refused;            // veli "İstemiyorum" dedi ya da iOS izni reddedildi: kendiliğinden yeniden sorulmaz
        public int Shown;               // davet kartı kaç kez gösterildi
        public long LastShownUtcTicks;
        public string Token;            // sunucuya en son kaydedilen cihaz anahtarı (çıkışta silmek için)
        public bool Denied;             // cihazın kendi izni kapalıydı (Refused ile birlikte): izin Ayarlar'dan açılırsa kendiliğinden kaydedilir
        public bool Known;              // bu durum bu cihazdaki gerçek izinle karşılaştırıldı (eski kurulumun yedeğinden gelen durum false kalır)
        public int Asker;               // soruyu en son hangi düzen sordu (0–1 = ebeveyn kapılı eski kart, 2 = çocuğun kendisi)
        public bool ParentOn;           // ebeveynin Moyo'daki anahtarının son görülen hâli (kapalıdan açığa geçince bir kez daha sorulabilir)
        public bool ParentSeen;         // anahtar bu kayıtta en az bir kez okundu: ilk okunan "açık" yeni bir istek sayılmaz
        public System.Collections.Generic.List<string> Drop = new System.Collections.Generic.List<string>();   // sunucudan silinmeyi bekleyen anahtarlar (ağ yokken kapatıldı)
        public bool Unsure;             // izin sorusunun yanıtı gelmedi (süre doldu): sonraki oturumda cihazın gerçek izni okunur
        public bool DidTask;            // ilk soruya "Şimdi değil" dedikten sonra bir maceraya "Yaptım" dedi: ikinci ve son sorunun zamanı
    }

    /// <summary>Sunucu çağrıları (ortak veritabani.md: child_push_settings_me, register_push_token, unregister_push_token).</summary>
    public interface IChildPushService
    {
        /// <summary>Ebeveyn Moyo'da "Çocuğa bildirim"i açtı mı; bilinmiyorsa (ağ yok, eski sunucu) null.</summary>
        Task<bool?> ChildPushEnabledAsync(CancellationToken ct = default);
        Task<ServiceError> RegisterPushTokenAsync(string token, CancellationToken ct = default);
        Task<ServiceError> UnregisterPushTokenAsync(string token, CancellationToken ct = default);
    }

    /// <summary>
    /// Çocuğa anlık bildirim, oyun tarafı (K7 B, kullanıcı kararı 2 Kasım 2026; "bildirim fonksiyonunu da yaz" 2 Aralık 2026;
    /// ortak akislar.md "Çocuğa push" ve "Çocuğa hatırlatma"). İlk açılışta ebeveyn kapısının arkasında kısa açıklama gösterilir; veli
    /// kabul ederse iOS izni istenir. Cihaz anahtarı yalnız ebeveyn Moyo'da "Çocuğa bildirim"i açtıysa kaydedilir (varsayılan KAPALI).
    /// Gönderim kuralları (günde en çok 1 haber + veli seçimiyle en çok 3 hatırlatma, sessiz saatler, genel metin) sunucudadır.
    /// Soru ısrar etmez: en çok <see cref="MaxOffers"/> kez. İlki ilk girişte; "Şimdi değil" denirse ikincisi ve sonuncusu çocuk ilk kez
    /// "Yaptım" dediğinde (kullanıcı kararı 26 Aralık 2026: o an ailesinin onayını bekler, haberin ne işe yaradığını anlar). Süreye bağlı
    /// değildir. Veli "İstemiyorum" derse ya da iOS izni reddedilirse kendiliğinden bir daha çıkmaz (Ayarlar'dan açılabilir).
    /// </summary>
    public static class ChildPush
    {
        public const int MaxOffers = 2;
        /// <summary>Sorunun bugünkü düzeni: izni çocuk verir (26 Aralık 2026). Düzen değişince eski kartın sayıları geçmez (<see cref="Renew"/>).</summary>
        public const int Asker = 2;
        public const string ApprovedCounter = "tasks_approved";

        /// <summary>
        /// Soru şimdi sorulsun mu. İlki ilk açılıştan itibaren (kullanıcı kararı 19 Aralık 2026): iOS izni önceden alınır, cihaz anahtarı ise
        /// yalnız ebeveyn açınca kaydedilir. İkincisi yalnız <see cref="TaskDone"/>'dan sonra.
        /// </summary>
        public static bool ShouldOffer(ChildPushState st)
        {
            if (st == null) return false;
            if (st.Allowed || st.Refused || st.Shown >= MaxOffers) return false;
            return st.Shown <= 0 || st.DidTask;
        }

        /// <summary>Çocuk bir maceraya "Yaptım" dedi: ilk soruyu "Şimdi değil" ile geçtiyse ikinci sorunun sırası gelir. true = kaydedilmeli.</summary>
        public static bool TaskDone(ChildPushState st)
        {
            if (st == null || st.DidTask || st.Allowed || st.Refused || st.Shown <= 0 || st.Shown >= MaxOffers) return false;
            st.DidTask = true;
            return true;
        }

        /// <summary>
        /// Eski, ebeveyn kapılı kartı üç kez kapatan ya da "İstemiyorum" diyen oyuncuya yeni soru hiç çıkmıyordu: iPhone izni hiç sorulmadığı için
        /// Ayarlar › Bildirimler'de oyun da görünmüyordu (26 Aralık 2026, Oguz, Oyun 63). Eski sayılar bir kez silinir ve durum cihazın gerçek
        /// izniyle yeniden karşılaştırılır (<see cref="Check"/>); cihazda verilmiş ya da reddedilmiş izin olduğu gibi kalır. true = kaydedilmeli.
        /// </summary>
        public static bool Renew(ChildPushState st)
        {
            if (st == null || st.Asker >= Asker) return false;
            st.Asker = Asker; st.Known = false; Again(st);
            return true;
        }

        public static void MarkShown(ChildPushState st, DateTime nowUtc)
        {
            st.Asker = Asker;
            st.Shown++;
            st.LastShownUtcTicks = nowUtc.Ticks;
        }

        /// <summary>Veli kabul etti ve iOS izni verildi.</summary>
        public static void Accept(ChildPushState st) { st.Asker = Asker; st.Known = true; st.Allowed = true; st.Refused = false; st.Denied = false; }

        /// <summary>Veli istemedi ya da iOS izni reddedildi.</summary>
        public static void Refuse(ChildPushState st) { st.Asker = Asker; st.Known = true; st.Allowed = false; st.Refused = true; st.Denied = false; }

        /// <summary>iOS / Android izni reddedilmiş: kart kendiliğinden çıkmaz ama izin cihaz ayarından açılırsa anahtar kaydedilir.</summary>
        public static void Deny(ChildPushState st) { Refuse(st); st.Denied = true; }

        /// <summary>Sessiz yenilemede cihazda izin yok çıktı (uygulama silinip yeniden kuruldu, izin kapatıldı): "açık" sayılmaz, davet yeniden çıkabilir.</summary>
        public static bool Lost(ChildPushState st)
        {
            if (!st.Allowed) return false;
            st.Allowed = false; Again(st);
            return true;
        }

        /// <summary>
        /// Durum bu cihazın gerçek izniyle bir kez karşılaştırılır (25 Aralık 2026: yeniden kurulumda yedek "izin verildi / istenmedi /
        /// 3 kez gösterildi" bilgisini de getiriyor, izin hiç sorulmuyordu). <paramref name="why"/>: PushBridge yanıtı; null = izin var.
        /// "unasked" → izin bu cihazda hiç sorulmamış: eski durum silinir, davet kartı baştan çıkar. true = durum kaydedilmeli.
        /// </summary>
        public static bool Check(ChildPushState st, string why)
        {
            if (st == null || st.Known) return false;
            if (why == "failed" || why == "unavailable") return false;   // yanıt yok: sonraki oturumda yeniden
            if (why == "unasked" && (st.Allowed || st.Refused || st.Shown >= MaxOffers))
            {
                st.Allowed = false; st.Refused = false; st.Denied = false; st.Token = null;
                Again(st);
            }
            else if (why == "off" && !st.Refused) Deny(st);              // cihaz ayarından kapalı: soru boşuna çıkmaz, oradan açılınca kendiliğinden kaydedilir
            else if (why == null && st.Unsure && !st.Refused) { st.Allowed = true; st.Denied = false; }      // yanıt geç geldi: izin verilmiş
            st.Known = true; st.Unsure = false;
            return true;
        }

        /// <summary>İzin sorusunun yanıtı alınamadı: "izin verildi" sayılmaz, sonraki oturumda cihaza sorulur (28 Aralık 2026).</summary>
        /// Çocuk az önce "olur" dediği için eski "İstemiyorum" da geçmez: yoksa geç gelen izin hiç kaydedilmiyordu.
        public static void Unanswered(ChildPushState st) { st.Asker = Asker; st.Known = false; st.Unsure = true; st.Refused = false; st.Denied = false; }

        /// <summary>
        /// Bu cihazın anahtarı artık kullanılmayacak (istemedi, çıkış yaptı): sunucu silindiğini onaylayana kadar <see cref="ChildPushState.Drop"/>
        /// listesinde bekler. Ağ yokken kapatılan bildirim eskiden sürebiliyordu (28 Aralık 2026).
        /// </summary>
        public static void Forget(ChildPushState st)
        {
            if (st == null || string.IsNullOrEmpty(st.Token)) return;
            if (st.Drop == null) st.Drop = new System.Collections.Generic.List<string>();
            if (!st.Drop.Contains(st.Token)) st.Drop.Add(st.Token);
            if (st.Drop.Count > MaxDrop) st.Drop.RemoveAt(0);
            st.Token = null;
        }
        private const int MaxDrop = 8;

        /// <summary>Anahtar sunucuya kaydedildi: silinecekler listesinde bekliyorsa oradan çıkar (yoksa sonraki okumada yeni kayıt silinirdi).</summary>
        public static void Registered(ChildPushState st, string token) { st.Drop?.RemoveAll(t => t == token); st.Token = token; }

        /// <summary>Bekleyen anahtarları sunucudan siler; ağ yoksa ya da sunucu geri çevirdiyse kalan sonraki denemeye durur. true = kayıt değişti.</summary>
        public static async Task<bool> DropAsync(ChildPushState st, IChildPushService remote, CancellationToken ct = default)
        {
            if (st?.Drop == null || st.Drop.Count == 0 || remote == null) return false;
            var changed = false;
            foreach (var token in st.Drop.ToArray())
                if (PlatformOf(token) == null || await remote.UnregisterPushTokenAsync(token, ct) == ServiceError.None) { st.Drop.Remove(token); changed = true; }
            return changed;
        }

        /// <summary>Soru baştan: ilki de ikincisi de yeniden sorulabilir.</summary>
        private static void Again(ChildPushState st) { st.Shown = 0; st.LastShownUtcTicks = 0; st.DidTask = false; }

        /// <summary>
        /// Ebeveynin Moyo'daki anahtarı okundu. Kapalıdan açığa geçtiyse istek yeni: çocuk istemediyse de bir kez daha sorulur. İlk okumada
        /// zaten açıksa yeni bir istek değildir (yoksa "Şimdi değil"in hemen ardından yeniden soruluyordu). Cihaz izni reddedilmişse yeniden
        /// sorulmaz: telefon izin penceresini ikinci kez açmaz; ayarlardan açılınca kendiliğinden kaydedilir. true = kaydedilmeli.
        /// </summary>
        public static bool ParentSwitch(ChildPushState st, bool on)
        {
            var first = !st.ParentSeen && !st.ParentOn;
            if (st.ParentSeen && st.ParentOn == on) return false;
            var opened = on && !st.ParentOn && !first;
            st.ParentSeen = true; st.ParentOn = on;
            if (opened && !st.Allowed && !st.Denied) { st.Refused = false; if (st.Shown > 0) { st.Shown = 1; st.DidTask = true; } }
            return true;
        }

        /// <summary>
        /// Cihaz anahtarı (yeniden) kaydedilsin mi: izin verildiyse ve ebeveynin anahtarı açıksa her oturumda bir kez. Ebeveyn kapatıp
        /// yeniden açınca sunucu anahtarları silmiş olur; anahtar da zamanla değişebilir. Kayıt sunucuda tekrarlanabilir (upsert).
        /// </summary>
        public static bool ShouldRegister(ChildPushState st, bool enabledByParent) => st != null && (st.Allowed || st.Denied) && enabledByParent;

        /// <summary>APNs cihaz anahtarı: onaltılık, en az 64 karakter (32 bayt).</summary>
        public static bool ValidToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length < 64 || token.Length > 400) return false;
            foreach (var c in token)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }

        /// <summary>
        /// Android (FCM) cihaz anahtarı: büyük/küçük harf, rakam, ":", "_", "-"; en az bir ":" (proje önekiyle gelir). Sunucu
        /// (register_push_token) en çok 300 karakter alır.
        /// </summary>
        public static bool ValidFcmToken(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length < 100 || token.Length > 300 || token.IndexOf(':') < 0) return false;
            foreach (var c in token)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == ':' || c == '_' || c == '-')) return false;
            return true;
        }

        /// <summary>Anahtarın platformu: "ios" (APNs, onaltılık), "android" (FCM) ya da null (geçersiz).</summary>
        public static string PlatformOf(string token) => ValidToken(token) ? "ios" : ValidFcmToken(token) ? "android" : null;
    }
}
