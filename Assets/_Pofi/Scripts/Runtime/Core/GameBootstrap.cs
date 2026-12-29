using System;
using System.Linq;
using System.Threading.Tasks;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Data;
using Pofi.Logic.Economy;
using Pofi.Logic.Island;
using Pofi.Logic.Pet;
using Pofi.Logic.Progression;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;
using Pofi.Screens;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Açılış sahnesindeki tek bileşen ve uygulamanın kökü: veriyi yükler, servisleri kurar,
    /// 3B sahneyi ve arayüzü koddan oluşturur, <see cref="AppFlow"/> kararına göre ekran değiştirir.
    /// Sahne dosyası düzenlenmez (CLAUDE.md "kod olarak proje").
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static EventBus Events { get; private set; }
        /// <summary>Çalışan uygulama kökü (canlı portre ve bilgi şeridi Okti'nin giysilerini buradan okur).</summary>
        public static GameBootstrap Instance { get; private set; }

        public GameData Data { get; private set; }
        public Localization Loc { get; private set; }
        public PetNameRules NameRules { get; private set; }
        public StarterKit Starter { get; private set; }
        public LevelTable Levels { get; private set; }
        public IslandMap Map { get; private set; }
        /// <summary>Pişmiş v6 adası (Resources/Data/island_v6.bytes + island_v6_layout.json); yoksa null (eski prosedürel ada).</summary>
        public BakedIsland Island { get; private set; }

        /// <summary>Açık mini oyunun kimliği (bkz. GameHold.Playable).</summary>
        public string MiniGameId { get; private set; }
        /// <summary>Oyun ekranları her turun başında çağırır (kullanım sayımı, ortak akislar.md §9.2).</summary>
        public void GameStarted() => Telemetry.GameStarted(Logic.Analytics.UsageNames.Game(Page, MiniGameId));
        public StatDecayConfig Decay { get; } = StatDecayConfig.Default;
        public IAuthService Auth => Router;
        /// <summary>Giriş: deneme kodları sahte arka uca, diğer kodlar gerçek sunucuya (Resources/Data/server.json).</summary>
        public RoutedAuthService Router { get; private set; }
        public ServerConfig Server { get; private set; }
        /// <summary>Gerçek sunucuya bağlı oturum mu? (değilse sahte arka uç: önizleme, deneme kodları, test erişimi)</summary>
        public bool OnServer => Router != null && Router.IsServer;
        public ISecureStore Store { get; private set; }
        public ChildSession Session { get; private set; }
        public GameState State { get; private set; }
        public Theme Theme { get; private set; } = Theme.Default;
        public Stage Stage { get; private set; }
        public Canvas Canvas { get; private set; }
        public Canvas Overlay { get; private set; }
        public string BuildLabel { get; private set; }

        /// <summary>Sahte sunucu (deneme kodlarıyla girişte). Gerçek sunucu oturumunda null. Ebeveyn rolü: <see cref="DemoParent"/>.</summary>
        public MockBackend Backend { get; private set; }

        /// <summary>Gerçek ödüller (Ö7): gerçek sunucu ya da sahte sunucu; oturum yoksa null.</summary>
        public Logic.Rewards.IRewardService Rewards => (Logic.Rewards.IRewardService)_remote ?? Backend;
        /// <summary>Görev ekleri: 2× XP teklif kaydı (Y2), haftalık hedef (Y6).</summary>
        public Logic.Tasks.IGoalService Goals => (Logic.Tasks.IGoalService)_remote ?? Backend;
        /// <summary>Posta kutusu (H2): ParentApp mesajları.</summary>
        public Logic.Mail.IMailService Mail => (Logic.Mail.IMailService)_remote ?? Backend;
        /// <summary>Okunmamış ebeveyn mesajı (adadaki kutunun bayrağı). <see cref="RefreshMail"/> günceller.</summary>
        public int MailUnread { get; private set; }

        public async System.Threading.Tasks.Task<System.Collections.Generic.List<Logic.Mail.MailMessage>> RefreshMail()
        {
            var svc = Mail;
            if (svc == null) return null;
            var epoch = _sessionEpoch; var ct = _sessionCts.Token; var ask = ++_mailAsk;
            System.Collections.Generic.List<Logic.Mail.MailMessage> list;
            try { list = await svc.MessagesAsync(100, ct); }
            catch (OperationCanceledException) when (epoch != _sessionEpoch) { return null; }
            catch (Exception e) { Debug.LogException(e); return null; }
            if (epoch != _sessionEpoch) return null;   // geç yanıt başka oturuma uygulanmaz
            if (list != null && ask > _mailGot) { _mailGot = ask; _mailNow = list; MailUnread = Logic.Mail.MailBox.UnreadCount(list.Where(m => _mailRead == null || m.CreatedAt > _mailRead.Value)); }      // geç gelen eski yanıt okunmuş mektubun bayrağını geri kaldırmaz
            // 1 Aralık listesi, Moyo Oyun 5: yeni mektubun haberini adada Mavi getirir (her mektup bir kez). Posta açıkken haber verilmez.
            if (list != null && State != null && ask == _mailGot)      // geç gelen eski yanıt, yeni mektubun "söylendi" işaretini silmesin
            {
                var fresh = Logic.Mail.MailBox.Tell(State.Gifts, list);
                if (fresh.Count > 0)
                {
                    Save();
                    if (Page != AppPage.Mail)
                        Notices.Add(new[]
                        {
                            fresh.Count == 1
                                ? new Logic.App.Notice { Key = "notice.mail_one", Args = new object[] { FromLabel(fresh[0].FromName) }, Happy = true }
                                : new Logic.App.Notice { Key = "notice.mail_many", Args = new object[] { fresh.Count }, Happy = true },
                        });
                }
            }
            return list;
        }

        private System.Collections.Generic.List<Logic.Mail.MailMessage> _mailNow;
        /// <summary>Gösterilen en yeni mektuba kadar okundu; yanıt beklenirken gelen daha yeni mektup okunmamış kalır.</summary>
        public void MailRead(DateTime? until) { if (until != null && (_mailRead == null || until > _mailRead)) _mailRead = until; MailUnread = until == null || _mailNow == null ? 0 : Logic.Mail.MailBox.UnreadCount(_mailNow.Where(m => m.CreatedAt > _mailRead.Value)); }
        private int _mailAsk, _mailGot; private DateTime? _mailRead;

        public Logic.Mail.IGiftService Gifts => (Logic.Mail.IGiftService)_remote ?? Backend;

        // ------------------------------------------------------------------ çocuğa anlık bildirim (K7 B; Logic.App.ChildPush)
        // Yalnız gerçek sunucu oturumunda, iOS uygulamasında ve derleme "push" işaretiyle yapıldıysa (server.json push: bildirim
        // yetkisi o zaman eklenir). Ebeveynin Moyo'daki anahtarı oturumda en çok 10 dakikada bir okunur.

        /// <summary>Bu derlemede ve bu oturumda çocuğa bildirim akışı çalışabilir mi.</summary>
        public bool PushAvailable => PushTest || (Server != null && Server.Push && OnServer && _remote != null && PushBridge.Native);
        /// <summary>Ayıklama (`PofiDebug push test`): deneme koduyla girilen oyunda da bildirim sorusunun bütün akışı denenir; sunucuya bir şey gitmez.</summary>
        public bool PushTest;
        /// <summary>Ebeveyn Moyo'da "Çocuğa bildirim"i açtı (son okunan değer).</summary>
        public bool PushEnabledByParent { get; private set; }
        private DateTime _pushReadAt = DateTime.MinValue;
        private bool _pushRegistered;   // bu oturumda cihaz anahtarı kaydedildi
        private Task _pushSending;      // anahtar kaydı yolda: çıkış onu bekler, yoksa az sonra kaydedilen anahtar önceki çocukta kalırdı
        private bool _pushChecking;     // cihazın gerçek izni soruluyor: yanıt gelmeden davet çıkmaz (izin isteği yarıda kesilirdi)

        /// <summary>Davet kartı şimdi gösterilebilir mi (ada sakin bir andayken MapScreen sorar).</summary>
        /// İzin ilk açılışta istenir (kullanıcı kararı 19 Aralık 2026); ebeveynin anahtarını beklemez, anahtar kaydı bekler (RegisterPush).
        public bool PushOfferDue => PushAvailable && State != null && !_pushChecking
            && Logic.App.ChildPush.ShouldOffer(State.Push ?? (State.Push = new Logic.App.ChildPushState()));

        private async Task RefreshChildPush()
        {
            if (!PushAvailable || _remote == null || State == null || UtcNow - _pushReadAt < TimeSpan.FromMinutes(10)) return;
            _pushReadAt = UtcNow; var epoch = _sessionEpoch;
            var mine = State.Push ?? (State.Push = new Logic.App.ChildPushState());
            if (Logic.App.ChildPush.Renew(mine)) Save();   // eski, ebeveyn kapılı kartın sayıları yeni soruyu engellemez
            if (!mine.Known)   // izin durumu eski kurulumdan kalmış olabilir: ebeveynin anahtarını beklemeden cihaza sorulur (soru açılmaz)
            {
                var answer = new TaskCompletionSource<string>();
                PushBridge.Request(false, (token, why) => answer.TrySetResult(token != null ? null : why), false);
                _pushChecking = true; string state;
                try { state = await answer.Task; } finally { _pushChecking = false; }
                if (State == null || State.Push != mine) return;
                if (Logic.App.ChildPush.Check(mine, state)) Save();
            }
            await DropPushKeys(mine);
            if (State == null || State.Push != mine || epoch != _sessionEpoch) return;
            bool? on;
            try { on = await _remote.ChildPushEnabledAsync(); }
            catch (Exception e) { Debug.LogException(e); return; }
            if (on == null || State == null || epoch != _sessionEpoch) return;   // yanıt önceki çocuğun oturumuna ait olabilir
            PushEnabledByParent = on.Value;
            if (Logic.App.ChildPush.ParentSwitch(State.Push ?? (State.Push = new Logic.App.ChildPushState()), on.Value)) Save();
            if (!on.Value) { _pushRegistered = false; return; }   // ebeveyn kapattı: sunucu anahtarları sildi, yeniden açarsa yeniden kaydedilir
            var st = State.Push ?? (State.Push = new Logic.App.ChildPushState());
            if (!_pushRegistered && Logic.App.ChildPush.ShouldRegister(st, true))
                PushBridge.Request(false, (token, why) => { if (epoch == _sessionEpoch && State?.Push == st && Logic.App.ChildPush.ShouldRegister(st, true)) _ = RegisterPush(token, why, null); }, true);      // beklerken "İstemiyorum" dendiyse ya da çocuk değiştiyse yanıt uygulanmaz (27 Aralık 2026)
        }

        /// <summary>
        /// Veli kapının arkasında "İzin ver" dedi: iOS sorusu açılır, izin verilirse cihaz anahtarı kaydedilir.
        /// <paramref name="done"/>: "ok" | "denied" (iOS izni yok) | "later" (izin var, anahtar şimdi alınamadı: sonraki açılışta yeniden).
        /// </summary>
        public void AcceptChildPush(Action<string> done)      // "gone": bu arada karar ya da oturum değişti, yanıt geçmez
        {
            if (!PushAvailable || State == null) { done?.Invoke("later"); return; }
            var asked = _sessionEpoch; var ask = ++_pushAsk;
            PushBridge.Request(true, (token, why) => { if (asked == _sessionEpoch && ask == _pushAsk) _ = RegisterPush(token, why, done); else done?.Invoke("gone"); }, PushEnabledByParent);
        }

        private int _pushAsk;

        /// <summary>Veli kapının arkasında "İstemiyorum" dedi: kart kendiliğinden bir daha çıkmaz.</summary>
        public void RefuseChildPush()
        {
            _pushAsk++;      // bekleyen "olur" sorusunun geç gelen yanıtı bu kararı geri çevirmesin
            if (State == null) return;
            var st = State.Push ?? (State.Push = new Logic.App.ChildPushState());
            Logic.App.ChildPush.Refuse(st);
            Logic.App.ChildPush.Forget(st);   // daha önce kaydedilmiş anahtar varsa sunucudan silinir; ağ yoksa sırada bekler
            _pushRegistered = false;
            Save();
            _ = DropPushKeys(st);
        }

        /// <summary>Kullanılmayacak anahtarları sunucudan siler; ağ yoksa liste kayıtta kalır, sonraki okumada yeniden denenir.</summary>
        private async Task DropPushKeys(Logic.App.ChildPushState st)
        {
            var epoch = _sessionEpoch;
            try { if (await Logic.App.ChildPush.DropAsync(st, _remote) && epoch == _sessionEpoch && State?.Push == st) Save(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private async Task RegisterPush(string token, string why, Action<string> done)
        {
            if (State == null) { done?.Invoke("later"); return; }
            var st = State.Push ?? (State.Push = new Logic.App.ChildPushState());
            if (token == null)
            {
                if (why == "denied") { Logic.App.ChildPush.Deny(st); Save(); done?.Invoke("denied"); return; }
                if (why == "off" || why == "unasked") { if (Logic.App.ChildPush.Lost(st)) Save(); done?.Invoke("denied"); return; }   // bu cihazda izin yok: davet yeniden çıkabilir
                if (done != null) { if (why == "nokey") Logic.App.ChildPush.Accept(st); else Logic.App.ChildPush.Unanswered(st); Save(); }   // nokey: izin var, anahtar gelmedi (ağ). Yanıt hiç gelmediyse izin verilmiş sayılmaz
                done?.Invoke("later");
                return;
            }
            Logic.App.ChildPush.Accept(st);
            // Cihaz anahtarı yalnız ebeveyn Moyo'da "Çocuğa bildirim"i açtıysa sunucuya gider (veli izni olmadan veri işlenmez;
            // hukuk_notlari 32 Ek 19 Aralık). Açınca RefreshChildPush (en çok 10 dakikada bir) kaydeder.
            if (!PushEnabledByParent) { Save(); done?.Invoke("wait"); return; }
            if (token.Length == 0) { Save(); _pushReadAt = DateTime.MinValue; done?.Invoke("ok"); return; }      // ebeveyn tam o sırada açtı: anahtar ilk okumada alınır
            var remote = _remote; var epoch = _sessionEpoch;
            var err = Logic.Services.ServiceError.Network;
            if (remote != null && Logic.App.ChildPush.PlatformOf(token) != null)
            {
                var sending = remote.RegisterPushTokenAsync(token); _pushSending = sending;
                try { err = await sending; }
                catch (Exception e) { Debug.LogException(e); }
                if (_pushSending == sending) _pushSending = null;
            }
            if (err == Logic.Services.ServiceError.None) Logic.App.ChildPush.Registered(st, token);      // çıkış ve "İstemiyorum" bu anahtarı bulup siler
            if (State == null || epoch != _sessionEpoch) { done?.Invoke("later"); return; }
            if (st.Refused)   // beklerken "İstemiyorum" dendi: az önce kaydedilen anahtar geri alınır
            {
                Logic.App.ChildPush.Forget(st); Save(); _ = DropPushKeys(st);
                done?.Invoke("denied"); return;
            }
            if (err == Logic.Services.ServiceError.None) _pushRegistered = true;
            Save();
            done?.Invoke(err == Logic.Services.ServiceError.None ? "ok" : "later");
        }

        private float _tapPoll;
        /// <summary>
        /// Hatırlatma bildirimine dokunulduysa (kullanıcı kararı 19 Aralık 2026) Maceralar açılır. Yerel taraf türü saklar; saniyede bir
        /// okunur (uygulama kapalıyken dokunulduysa açılış bitene, pet hazır olana ve sakin bir ana kadar bekler).
        /// </summary>
        private void CheckPushTap()
        {
            if (!PushBridge.Taps || !Foreground.Ready) return;      // bildirime dokununca oyun daha yeni öne geliyor
            _tapPoll += Time.unscaledDeltaTime;
            if (_tapPoll < 1f) return;
            _tapPoll = 0f;
            if (AppFlow.Decide(Session, State) != AppScreen.Home || !CalmMoment) return;
            var kind = PushBridge.TakeTap();
            if (kind == "task_reminder" && Page != AppPage.Tasks) Open(AppPage.Tasks);
        }

        /// <summary>Çıkışta / bağlantı kapanınca: bu cihazın anahtarı sunucudan silinir (en iyi çaba), cihazdaki durum sıfırlanır.</summary>
        private async Task DropPushToken()
        {
            var st = State?.Push;
            var remote = _remote;
            if (PushBridge.Taps) PushBridge.TakeTap();   // Bekleyen dokunma başka hesaba taşınmasın.
            _pushRegistered = false; PushEnabledByParent = false; _pushReadAt = DateTime.MinValue;
            if (remote == null || st == null) return;
            var sending = _pushSending;
            if (sending != null) { await Task.WhenAny(sending, Task.Delay(6000)); await Task.Yield(); }      // yoldaki kayıt bitsin: RegisterPush anahtarı yazar, aşağıda silinir
            Logic.App.ChildPush.Forget(st);      // anahtar çocuğun kaydında kalmaz; ağ yoksa silinecekler listesinde bekler
            try { await Logic.App.ChildPush.DropAsync(st, remote); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Yeni eşyalar sunucu kataloğuna girince rafa çıkar; katalog oturumda bir kez okunur, ağ yoksa yeni eşya görünmez.</summary>
        private async System.Threading.Tasks.Task RefreshShelf()
        {
            if (!(_remote is Logic.Shop.IShelfService svc)) { Logic.Shop.Shelf.Known = null; return; } if (Logic.Shop.Shelf.Known != null && Logic.Shop.Shelf.Known.Count > 0) return; Logic.Shop.Shelf.Known = new System.Collections.Generic.HashSet<string>(); var epoch = _sessionEpoch;
            try { var ids = await svc.ShelfAsync(_sessionCts.Token); if (epoch == _sessionEpoch && ids != null) Logic.Shop.Shelf.Known = new System.Collections.Generic.HashSet<string>(ids); }
            catch (OperationCanceledException) { } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Posta kutusunda açılmayı bekleyen ebeveyn hediyeleri (adadaki kutunun bayrağı da kalkar). <see cref="RefreshGifts"/> günceller.</summary>
        public System.Collections.Generic.List<Logic.Mail.ParentGift> PendingGifts { get; private set; } = new System.Collections.Generic.List<Logic.Mail.ParentGift>();

        /// <summary>
        /// Ebeveyn hediyeleri (ortak 20261027140000): sunucudaki açık hediyeler okunur; açılmış ama kapatılamamışlar yeniden kapatılır,
        /// yeni gelenlerin haberi bir kez verilir (adada Mavi getirir). Sunucuda işlev yoksa ya da ağ yoksa sessizce geçer.
        /// </summary>
        public async System.Threading.Tasks.Task RefreshGifts()
        {
            var svc = Gifts;
            if (svc == null || State == null) return;
            var epoch = _sessionEpoch; var ct = _sessionCts.Token;
            System.Collections.Generic.List<Logic.Mail.ParentGift> list;
            try { list = await svc.PendingGiftsAsync(ct); }
            catch (OperationCanceledException) when (epoch != _sessionEpoch) { return; }
            catch (Exception e) { Debug.LogException(e); return; }
            if (list == null || State == null || epoch != _sessionEpoch) return;   // geç yanıt başka oturuma uygulanmaz
            foreach (var g in Logic.Mail.GiftBook.NeedsClaim(State.Gifts, list))
            {
                try { await svc.ClaimGiftAsync(g.Id, ct); }
                catch (OperationCanceledException) when (epoch != _sessionEpoch) { return; }
                catch (Exception e) { Debug.LogException(e); }
            }
            if (State == null || epoch != _sessionEpoch) return;
            PendingGifts = Logic.Mail.GiftBook.Unopened(State.Gifts, list, id => Data.Item(id) != null);
            var fresh = Logic.Mail.GiftBook.Tell(State.Gifts, PendingGifts);
            if (fresh.Count == 0) return;
            Save();
            Notices.Add(new[]
            {
                fresh.Count == 1
                    ? new Logic.App.Notice { Key = "notice.gift_one", Args = new object[] { FromLabel(fresh[0].FromName) }, Happy = true }
                    : new Logic.App.Notice { Key = "notice.gift_many", Args = new object[] { fresh.Count }, Happy = true },
            });
        }

        /// <summary>Hediyeyi aç: eşya envantere (seviye kilidi yok), kayıt, sonra sunucuda kapat (gitmezse sonraki eşitlemede).</summary>
        public bool OpenGift(Logic.Mail.ParentGift g)
        {
            if (State == null || g == null || !PendingGifts.Exists(x => x.Id == g.Id)) return false;   // yalnız bu oturumun listesindeki hediye
            if (!Logic.Mail.GiftBook.Open(State, Data, g)) return false;
            PendingGifts.RemoveAll(x => x.Id == g.Id);
            RecordActivity("gift_opened");
            Save();
            // Sunucuda kapatma yedekten SONRA: senkron yedeği yazar, ardından RefreshGifts kapatır (GiftState.Unsaved)
            _ = SyncNow();
            return true;
        }

        /// <summary>Hediyeyi gönderenin adı (boşsa "Ailen").</summary>
        public string FromLabel(string name) => string.IsNullOrWhiteSpace(name) ? Loc.Get("mailgift.from_family") : name.Trim();
        public SyncCoordinator Sync { get; private set; }
        public AppPage Page { get; private set; } = AppPage.Map;   // ana merkez ada (14 Ekim 2026)

        /// <summary>
        /// Petin adada en son durduğu yer (x, z, yön, kamera açısı). Bir pencere açılıp çarpıyla kapanınca pet buradan devam eder
        /// (22 Ekim 2026, kullanıcı: "oyun akışını bozmayalım"). Yalnız bu oturumda tutulur; uygulama yeniden açılınca son bölgenin kapısı.
        /// </summary>
        public MapSpot? MapSpot { get; set; }

        /// <summary>Her senkrondan sonra (görev olayları, kazanılan coin).</summary>
        public event Action<SyncReport> Synced;

        private ScreenBase _screen;
        private MemoryCare _memory;   // gezilen ekranların görselleri birikmesin (Android "Out of memory", 25 Aralık 2026)
        public AppScreen CurrentScreen { get; private set; }
        private float _autosave, _autosync;

        /// <summary>Oyun içi haberler (yeni görev, onay, ödül): sakin anda gösterilir (Logic/App/Notices).</summary>
        public NoticeInbox Notices { get; } = new NoticeInbox();

        /// <summary>Mini oyun, kart oyunu, etkinlik ve giriş sırasında haber gösterilmez (oyun bölünmez).</summary>
        private bool CalmMoment => Page == AppPage.Map || Page == AppPage.Home || Page == AppPage.Tasks || Page == AppPage.Shop
                                   || Page == AppPage.Wardrobe || Page == AppPage.Garden || Page == AppPage.Album;
        private bool _syncing;
        private bool _syncAgain;   // senkron sürerken yeni istek geldi (ör. "Yaptım"): bitince bir tur daha
        private SupabaseGameService _remote;      // gerçek sunucu oturumunda
        private bool _remoteChecked;              // sunucu yedeğine bakıldı mı (bakılmadan senkron/yedekleme yok)
        private int _sessionEpoch;                // her giriş/çıkışta artar: eski oturumun geç dönen işi uygulanmaz
        private System.Threading.CancellationTokenSource _sessionCts = new System.Threading.CancellationTokenSource();
        private bool _backupWarned;
        private bool _welcomeRetried;             // çevrimdışı beslemenin hoş geldin incisi: oturum başına bir yeniden deneme               // "oyunu güncelle" haberi bu oturumda bir kez
        private IHttp _http;

        /// <summary>Birinci taraf kullanım ölçümü (canlıya alma §4; ortak akislar.md §9 GameApp olayları). Yalnız gerçek sunucuda gönderilir.</summary>
        public readonly Logic.Analytics.Telemetry Telemetry = new Logic.Analytics.Telemetry(() => DateTime.UtcNow);
        private bool _firstTouch;

        /// <summary>track_* için platform (sunucu yalnız ios/android/web kabul eder; düzenleyicide boş).</summary>
        private static string TelemetryPlatform =>
            Application.platform == RuntimePlatform.IPhonePlayer ? "ios"
            : Application.platform == RuntimePlatform.Android ? "android"
            : Application.platform == RuntimePlatform.WebGLPlayer ? "web" : null;

        /// <summary>Bekleyen oturum bildirimi ve olaylar (ağ yoksa kuyrukta kalır).</summary>
        private async Task FlushTelemetry()
        {
            if (!OnServer || _remote == null || Session == null) return;
            try { await Telemetry.FlushAsync(_remote, TelemetryPlatform, BuildLabel); }
            catch (Exception e) { Debug.LogException(e); }
        }

        private DateTime _notifReadAt;

        /// <summary>
        /// Sunucunun çocuğa yazdığı bildirim satırları (yeni görev, onay, mesaj) en çok 5 dakikada bir okundu sayılır:
        /// oyun aynı haberleri her eşitlemede kendisi gösterir (ortak akislar.md §7).
        /// </summary>
        private async Task MarkNotificationsRead()
        {
            if (!OnServer || _remote == null || UtcNow - _notifReadAt < TimeSpan.FromMinutes(5)) return;
            _notifReadAt = UtcNow;
            try { await _remote.MarkNotificationsReadAsync(); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>İpuçlarını kapat (çocuk "Geç" → "Kapat" ya da Defter): açık ipuçları susar; rehber ilerlemesi eylemle sürer.</summary>
        public void TurnHintsOff()
        {
            if (State == null) return;
            Hints.TurnOff(State);
            Save();
            Coach.SilenceAll();
            Telemetry.Track("tips.off");
            Toast.Post(Overlay.transform, Theme, Loc.Get("coach.skip_done"));
        }

        /// <summary>İpuçlarını yeniden aç; temel tanıtım ipuçları baştan gösterilir.</summary>
        public void TurnHintsOn()
        {
            if (State == null) return;
            Hints.Replay(State);
            Save();
            Telemetry.Track("tips.on");
            Toast.Post(Overlay.transform, Theme, Loc.Get("howto.replayed"));
        }

        private static string SaveKey(string childId) => "pofi.save." + childId;
        private const string SpareSave = ".okunamayan";   // okunamayan kaydın kopyası (SaveMend.Open)
        private static string ServerKey(string childId) => "pofi.mockserver." + childId;

        private async void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.lodBias = 1f;   // uzak görünüm eşikleri (RealAssets.AddLod) her platformda aynı
            Events = new EventBus();
            Instance = this;
            gameObject.AddComponent<AndroidBack>().Init(this);   // yalnız Android'de çalışır
            _memory = gameObject.AddComponent<MemoryCare>();
            gameObject.AddComponent<TouchRoom>();                // küçük düğmelere görünmeyen dokunma payı
#if POFI_SIM
            gameObject.AddComponent<SimCommands>();              // Mac'teki iPhone benzetimi: komutlar dosyadan
#endif

            Data = GameData.Load(ReadData);
            Loc = new Localization(ReadData("tr.json")) { Hero = () => State?.PetName };
            NameRules = new PetNameRules(ReadData("name_blocklist.json"));
            Starter = new StarterKit(ReadData("start.json"));
            Levels = new LevelTable(Data.Levels);
            Map = new IslandMap(ReadData("regions.json"), Levels);
            var field = Resources.Load<TextAsset>("Data/island_v6");
            var layout = Resources.Load<TextAsset>("Data/island_v6_layout");
            if (field != null && layout != null)
            {
                try { Island = BakedIsland.Load(field.bytes, layout.text); }
                catch (Exception e) { Debug.LogException(e); Island = null; }
            }
            Store = SecureStoreFactory.Create();   // iOS: Keychain (SecureStore), Android: Android Keystore (AndroidSecureStore)
            Server = ServerConfig.Parse(ReadOptional("server.json"));
            _http = new UnityHttp();
            var server = Server.IsConfigured ? new SupabaseAuthService(Server.Url, Server.PublishableKey, _http, Store) : null;
            Router = new RoutedAuthService(new MockAuthService(Store), server, Store, Server.DemoCodes);
            // K6 A: ipuçları herkes için "Geç" ile kapanır, Defter › Nasıl oynanır'dan açılır (Logic.App.Hints)
            Coach.Quiet = () => State != null && !Hints.On(State);
            Coach.Text = k => Loc.Get(k);
            Coach.HintsOffRequested = TurnHintsOff;
            var build = Resources.Load<TextAsset>("build_number");
            BuildLabel = GameVersion.Display(build != null ? build.text.Trim() : null);

            World.ViewCare.Begin();                                  // giriş ve seçim ekranı da cihazın kademesiyle çizilir
            Stage = Stage.Create(Theme.Sky);
            Stage.ItemLookup = Data.Item;
            Ui.EnsureEventSystem();
            Canvas = Ui.CreateCanvas("Canvas", 0);
            Overlay = Ui.CreateCanvas("Overlay", 10);
            Audio.Haptics.InitAudioSession();                        // iOS: sessiz düğmesine rağmen ses (WebGL'de index.html yapar)
            Audio.AudioGuard.Begin();                                // görüşme, Siri, kulaklık değişimi: ses kendiliğinden geri gelir
            Foreground.Init(gameObject);                             // öne dönüşte gelen iş ekran oturunca çalışır
            DeepLink.Init();                                         // pofiadasi://baglan?kod= (QR; giriş ekranı kodu kutuya yazar)
            Audio.Music.Init(Audio.Music.DefaultVolume);           // arka plan müziği (ilk dokunuşta duyulur)
            var safeOverlay = Ui.Fill(Overlay.transform, "Safe");     // iPhone çentiği: köşe düğmeleri güvenli alanda
            safeOverlay.gameObject.AddComponent<SafeArea>();
            MusicButton.Create(safeOverlay, this);
            LongPressInfo.UseLayer(Overlay.transform);              // E4 uzun bas bilgi baloncukları en üstte
#if !UNITY_WEBGL || UNITY_EDITOR
            var cover = ShowLoadingCover();                          // Y1–Y5 (WebGL'de index.html gösterir)
#endif

            ChildSession restored = null;
            try { restored = await Auth.RestoreAsync(); } catch (Exception e) { Debug.LogException(e); }      // açılış hiçbir koşulda yarıda kalmaz: giriş ekranı gelir
            if (restored != null) OnSignedIn(restored, route: false);
            Route();
            // ilk ekrana kadar geçen süre (hedef iPhone 11'de < 10 sn; canlıya alma 2.2)
            Telemetry.Track("app.open", new System.Collections.Generic.Dictionary<string, object>
            {
                ["first_screen_ms"] = (int)(Time.realtimeSinceStartup * 1000f), ["signed_in"] = restored != null,
                ["cv"] = Logic.Analytics.UsageNames.ContractVersion,
            });
#if !UNITY_WEBGL || UNITY_EDITOR
            if (cover != null) cover.Close();
#endif
        }

        private const string LoadArtKey = "pofi.loadart", LoadChapterKey = "pofi.loadart.chapter";

        /// <summary>Açılış görseli: ulaşılan bölümden (son oturumda kaydedilir), bir öncekinden farklı; görseli olmayan atlanır.</summary>
        private LoadingCover ShowLoadingCover()
        {
            var book = Data.Story;
            if (book == null) return null;
            var st = new Logic.Story.StoryState { LastArt = PlayerPrefs.GetString(LoadArtKey, "") };
            var chapter = PlayerPrefs.GetInt(LoadChapterKey, 0);
            var missing = new System.Collections.Generic.HashSet<string>();
            for (var i = 0; i < 12; i++)
            {
                var def = Logic.Story.LoadingArts.Pick(book, st, chapter, Environment.TickCount + i * 7919, id => !missing.Contains(id));
                if (def == null) break;
                var art = Ui.Art("Art/" + def.Id);
                if (art == null) { missing.Add(def.Id); continue; }
                PrefsStore.TryWrite(() => PlayerPrefs.SetString(LoadArtKey, def.Id));
                return LoadingCover.Show(Overlay.transform, Theme, art, def.Tip);
            }
            return LoadingCover.Show(Overlay.transform, Theme, null, null);
        }

        /// <summary>Bir sonraki açılışın görsel havuzu: çocuğun ulaştığı bölüm.</summary>
        private void RememberChapter()
        {
            if (Data.Story == null || State == null) return;
            PrefsStore.TryWrite(() => PlayerPrefs.SetInt(LoadChapterKey, Data.Story.ChapterFor(State.Story)));
        }

        private static string ReadData(string file)
        {
            var asset = Resources.Load<TextAsset>("Data/" + System.IO.Path.GetFileNameWithoutExtension(file));
            if (asset == null) throw new Exception("Veri dosyası bulunamadı: " + file);
            return asset.text;
        }

        private static string ReadOptional(string file)
        {
            var asset = Resources.Load<TextAsset>("Data/" + System.IO.Path.GetFileNameWithoutExtension(file));
            return asset != null ? asset.text : null;
        }

        public DateTime UtcNow => DateTime.UtcNow;
        public DateTime LocalNow => DateTime.Now;

        public int Level => State != null ? Levels.Level(State.Xp) : 1;   // ulaşılan en yüksek seviye düşmez (yaş grubu büyüyünce)
        public GrowthStage Growth => Levels.StageFor(Level);

        /// <summary>Girişten sonra: tema, çocuğa ait kayıt (yoksa yeni) ve ekran.</summary>
        public void OnSignedIn(ChildSession session, bool route = true)
        {
            NewSessionScope();   // önceki oturumun süren senkronu iptal, geç yanıtları atılır
            Session = session; UI.Memories.Owner = session.ChildId;
            MapSpot = null;   // başka çocuk / yeni oturum: kapıdan başla
            Theme = Theme.For(session.AgeBand);
            Levels.UseBand(session.AgeBand);   // seviye eşikleri yaş grubuna göre (S1)
            var spare = SaveKey(session.ChildId) + SpareSave;
            var saved = SaveMend.Open(Store.Get(SaveKey(session.ChildId)), Store.Get(spare), v => Store.Set(spare, v), () => Store.Delete(spare));
            Adopt(AppFlow.BelongsTo(saved, session) ? saved : GameState.NewFor(session.ChildId, UtcNow));
            Levels.Remember(State.Xp);   // eski kayıtlarda en yüksek seviye yok: bugünkü seviye taban olur

            if (OnServer)
            {
                Backend = null;
                // Servis yalnız kendi oturumunun belirteciyle istek atar: oturum değiştiyse istek hiç gönderilmez
                var epoch = _sessionEpoch;
                _remote = new SupabaseGameService(Server.Url, Server.PublishableKey, _http,
                    SessionToken.Bind(() => epoch == _sessionEpoch, () => Router.Server.AccessToken), Store);
                _remoteChecked = false;
                Sync = new SyncCoordinator(_remote, _remote, _remote, Data, _remote) { Levels = Levels, Clock = () => LocalNow };
            }
            else
            {
                _remote = null;
                _remoteChecked = true;
                Backend = new MockBackend(Data);
                Backend.Import(Store.Get(ServerKey(session.ChildId)));
                DemoParent.EnsureToday(Backend, LocalNow);
                DemoParent.EnsureRewards(Backend);
                DemoParent.EnsureMail(Backend, UtcNow);
                Sync = new SyncCoordinator(Backend, Backend, Backend, Data, Backend) { Levels = Levels, Clock = () => LocalNow };
            }
            // sunucunun listesi gelene kadar yeni eşya ne satılır ne sandıktan çıkar; null yalnız sahte arka uçta ("süzme yok")
            Logic.Shop.Shelf.Known = _remote is Logic.Shop.IShelfService ? Logic.Shop.Shelf.Known ?? new System.Collections.Generic.HashSet<string>() : null;
            Page = AppPage.Map;
            _ = SyncNow();
            if (route) Route();
        }

        private void Adopt(GameState state)
        {
            State = state;
            State.Stats ??= PetStats.New(UtcNow); SaveMend.Settle(State, Data);
            Theme.TextScale = State.Settings.TextScale;
            Theme.ReduceMotion = State.Settings.ReduceMotion;
            Audio.Sfx.Volume = State.Settings.SfxVolume;
            Audio.Voice.Enabled = State.Settings.VoiceOn;   // sesli okuma: herkeste açık, kayıttaki tercih
            Audio.Voice.Persist = on => { if (State == null) return; State.Settings.VoiceOn = on; Save(); };
            Audio.Voice.Alias = t => Loc?.SpokenFor(t);   // değişen bilgili cümle (görev/ebeveyn adı) genel eşiyle okunur (GB20)
            Stage.SetSky(Theme.Sky);
            State.Stats.Tick(UtcNow, Decay);
            FirstDay.Start(State, UtcNow);   // ilk gün akışı (Ö5); pet'i olan eski oyuncuda kapanır
            var migrated = PetRoster.Migrate(State, Data);           // emekli pet → Okti (ilerleme korunur)
            migrated |= PetRoster.FixName(State, Starter, Data);     // ad karakterin kendi adı; eski kayıttaki ad da
            migrated |= FriendArrivals.Sync(State, Data);            // adaya gelen arkadaşlar (onaylı macera sayısıyla)
            if (migrated) Save();
            Guide.Configure(Data);           // ilk aksesuar önerisi katalogdan
            Guide.Start(State, Level);       // rehberli zincir; Sv3'ü geçmiş ve hiç başlamamış oyuncuda kapanır
        }

        /// <summary>
        /// Gerçek sunucu: erişim anahtarını tazele; ilk kez ise sunucudaki kayıt yedeğine bak (telefon değiştiyse onu al).
        /// false = sunucuya ulaşılamadı, bu tur senkron yapılmaz (yerel kayıt sunucudakinin üstüne yazılmasın).
        /// </summary>
        private async Task<bool> PrepareServer()
        {
            if (!OnServer || _remote == null) return true;
            var session = Session; var epoch = _sessionEpoch; var ct = _sessionCts.Token;
            await Router.Server.EnsureFreshAsync();
            if (epoch != _sessionEpoch || State == null) return false;
            if (Router.Server.RefreshRejected) return false;   // oturum sunucuda bitti: senkron yok, CheckRevoked giriş ekranına döndürür
            if (_remoteChecked) return true;
            var xpBefore = State.Xp.TotalXp;
            var r = await SaveRestore.CheckAsync(_remote, session.ChildId, State.HasPet, State.LastSavedUtcTicks, ct, UtcNow.Ticks, xpBefore, State.Healed);
            if (!r.Reached || epoch != _sessionEpoch || State == null) return false;
            _remoteChecked = true;
            var mend = r.Mend ?? (State.Healed && State.Xp.TotalXp != xpBefore ? r.Adopt : null);
            if (mend != null) { SaveMend.From(State, mend); Save(); Route(); }   // cihazda boş çıkan bölümler yedekten geri geldi; ekran yeni hâliyle kurulur
            else if (r.Adopt == null && !r.Unreadable) State.MendParts = null;   // geri alınacak yedek yok
            if (r.Unreadable && Sync != null) Sync.BackupLocked = true;   // sunucudaki yedek bu sürümde okunamıyor: üstüne yazılmaz
            // Yanıt beklenirken çocuk XP kazandıysa karar eski anlık görüntüye göreydi: yedek alınmaz, sonraki açılışta yeniden bakılır
            if (r.Adopt != null && State.Xp.TotalXp == xpBefore)
            {
                SaveMend.Carry(State, r.Adopt, true);      // bu cihazda kazanılıp daha gönderilmeyenler kaybolmaz
                r.Adopt.Push = State.Push ?? new Logic.App.ChildPushState();   // bildirim izni bu cihazındır, yedekten gelmez
                Adopt(r.Adopt);
                // Zaman ancak alınan yedek yerele gerçekten yazıldıysa işlenir (kapanma ya da dolu depolama: yeniden karşılaştırılır)
                if (SaveChecked() && r.AdoptedUpdatedAt != null && _remote is ISaveServerClock clock)
                    clock.MarkSeen(session.ChildId, r.AdoptedUpdatedAt);
                Route();
            }
            return true;
        }

        /// <summary>Senkron sunucuya ulaşamadıysa: ebeveyn cihaz bağlantısını kaldırmış olabilir (FR-AUTH-4).</summary>
        private async Task<bool> CheckRevoked(int epoch)
        {
            if (!OnServer || epoch != _sessionEpoch) return false;
            AuthErrorKind kind;
            try { kind = await Auth.ValidateAsync(); }
            catch (Exception e) { Debug.LogException(e); return false; }
            if (!OnServer || epoch != _sessionEpoch) return false;   // yanıt başka oturuma ait: hiçbir şey silinmez
            if (kind == AuthErrorKind.SessionEnded)
            {
                // Oturum sunucuda bitti (yenileme reddedildi): kayıt cihazda kalır, kodla yeniden girilince sürer
                Save();
                try { await Auth.SignOutAsync(); } catch (Exception e) { Debug.LogException(e); }
                ClearSession();
                Route();
                Toast.Post(Overlay.transform, Theme, Loc.Get("auth.session_ended"));
                return true;
            }
            if (kind != AuthErrorKind.Revoked) return false;
            Toast.Post(Overlay.transform, Theme, Loc.Get("auth.revoked"));
            ForgetDevice();
            return true;
        }

        /// <summary>
        /// Bağlantı kapandı (ebeveyn cihazı kaldırdı ya da aile/çocuk silindi): bu cihazdaki çocuk verisi silinir
        /// (ortak hukuk/42 satır 30, akislar.md §2.1 ve §6). Sunucuda yedek varsa yeniden bağlanınca geri gelir (SaveRestore).
        /// </summary>
        private async void ForgetDevice()
        {
            var id = Session?.ChildId;
            var push = State?.Push; Logic.App.ChildPush.Forget(push);
            var dropped = Logic.App.ChildPush.DropAsync(push, _remote);      // istek oturum kapanmadan yola çıkar: sonra belirteç verilmiyor, anahtar sunucuda kalıyordu
            if (PushBridge.Taps) PushBridge.TakeTap();   // Bekleyen dokunma başka hesaba taşınmasın.
            _pushRegistered = false; PushEnabledByParent = false; _pushReadAt = DateTime.MinValue;
            ClearSession();            // önce: otomatik kayıt silinen kaydı yeniden yazmasın
            UI.Memories.Forget(id);    // anı resimleri de yalnız bu çocuğun
            if (id != null) { Store.Delete(SaveKey(id)); Store.Delete(SaveKey(id) + SpareSave); Store.Delete(ServerKey(id)); Store.Delete(SupabaseGameService.SeenKeyPrefix + id); }
            Store.Delete(SupabaseGameService.LocalSaveKey);
            PrefsStore.TryWrite(() =>
            {
                PlayerPrefs.DeleteKey(LoadArtKey);
                PlayerPrefs.DeleteKey(LoadChapterKey);
                PlayerPrefs.Save();
            });
            Route();
            // bu cihaza artık bildirim gelmesin (en iyi çaba: oturum iptal edildiyse sunucu reddeder; anahtarı sunucu da siler)
            var epoch = _sessionEpoch;
            try { await dropped; }
            catch (Exception e) { Debug.LogException(e); }
            if (epoch != _sessionEpoch) return;      // beklerken başka çocuk girdi: onun oturumu kapatılmaz (eski belirtecin yerine yenisi yazıldı)
            try { await Auth.SignOutAsync(); }   // oturum belirteci ve çocuk kaydı (Keychain)
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Görevleri, harcamaları ve bakiyeyi sunucuyla eşitler. Aynı anda tek senkron.</summary>
        public async Task<SyncReport> SyncNow()
        {
            if (Sync == null || State == null) return null;
            if (_syncing) { _syncAgain = true; return null; }
            _syncAgain = false;
            _syncing = true;
            SyncReport report;
            var epoch = _sessionEpoch; var ct = _sessionCts.Token;
            try
            {
                report = await PrepareServer() && epoch == _sessionEpoch
                    ? await Sync.SyncAsync(State, LocalNow, UtcNow, ct) : new SyncReport { Offline = true };
            }
            catch (OperationCanceledException) when (epoch != _sessionEpoch) { report = null; }   // oturum değişti: sonuç atılır
            catch (Exception e) { Debug.LogException(e); report = null; }
            finally { _syncing = false; }
            var again = _syncAgain;
            _syncAgain = false;
            _autosync = 0f;
            if (epoch != _sessionEpoch)
            {
                // Senkron başka bir çocuğun (ya da kapanmış) oturumuna aitti: hiçbir sonucu uygulanmaz
                if (again && State != null) _ = SyncNow();
                return null;
            }
            if (report == null || State == null)
            {
                if (again && State != null) _ = SyncNow();   // eşitleme hatayla bitti: o sırada gelen istek ("Yaptım") beklemesin
                return report;
            }
            if (report.Offline && await CheckRevoked(epoch)) return report;
            if (epoch != _sessionEpoch || State == null) return null;   // denetim sürerken oturum değişti
            if (!report.Offline) { _ = FlushTelemetry(); _ = MarkNotificationsRead(); }
            if (Session != null && Backend != null) Store.Set(ServerKey(Session.ChildId), Backend.Export());
            Save();
            _ = RefreshMail();   // posta kutusu bayrağı (H2)
            _ = RefreshShelf();
            _ = RefreshGifts();  // ebeveyn hediyeleri (ParentApp, 27 Ekim 2026)
            if (!report.Offline) _ = RefreshChildPush();   // çocuğa bildirim: ebeveynin anahtarı + cihaz anahtarı (K7 B)
            if (report.CoinsEarned > 0 && !OysterMoment.Play(Overlay.transform, Loc.Get("tasks.earned", report.CoinsEarned), report.CoinsEarned, () => { if (this != null) ShowDeferredLevelUp(); })) CoinBurst.Play(Overlay.transform, Theme, Loc.Get("tasks.earned", report.CoinsEarned), report.CoinsEarned);
            if (report.SunStonesEarned > 0)
            {
                Toast.Cheer(Overlay.transform, Theme, Loc.Get("stones.earned", report.SunStonesEarned));
                StartCoroutine(FlyStones(report.SunStonesEarned));   // O1
            }
            var shown = 0;
            foreach (var rw in report.RealTaskRewards)
            {
                if (rw.Skill == null || shown++ >= 3) continue;   // çok onay birden gelirse ekran dolmasın
                var skill = Logic.Tasks.SkillCatalog.Label(rw.Skill);
                Toast.Cheer(Overlay.transform, Theme, rw.NewTier > 0 ? Loc.Get("skill.tier." + rw.NewTier, skill) : Loc.Get("skill.star", skill, rw.Stars));
            }
            Notices.Add(NoticeDigest.Build(report.TaskEvents, report.RewardEvents, LocalNow));
            if (report.RealTaskXp > 0) XpGained?.Invoke(report.RealTaskXp);
            // görünmez günlük pay doldu (M7): sınır değil, ulaşılmış hedef gibi sıcak bir haber
            if (report.RealTaskGoalReached) Toast.Cheer(Overlay.transform, Theme, Loc.Get("tasks.xp_goal"));
            if (report.SelfStarted > 0) { Toast.Cheer(Overlay.transform, Theme, Loc.Get("tasks.self_started")); RecordActivity("self_started", report.SelfStarted); }
            CelebrateLevel(report.LevelUp);
            if (!string.IsNullOrEmpty(report.AgeBand)) ApplyAgeBand(Logic.Profile.AgeBandProfile.Parse(report.AgeBand), report.AgeBand);
            var approved = 0;
            foreach (var ev in report.TaskEvents) if (ev.Kind == Logic.Tasks.TaskEventKind.Approved) approved++;
            if (approved > 0) RecordActivity("tasks_approved", approved);
            if (FriendArrivals.Sync(State, Data)) Save();   // yeni arkadaş geldi: adada sakin anda karşılanır (MapScreen.Friends)
            if (!report.Offline && !_welcomeRetried && !_welcomeBusy && WelcomeRetry.Due(State)) { _welcomeRetried = true; ClaimWelcome(); }   // çevrimdışı ilk beslemenin hoş geldin incisi
            if (report.RejectedSpends.Count > 0) Toast.Post(Overlay.transform, Theme, Loc.Get("shop.spend_rejected"));   // satın alma sunucuda reddedildi
            if (report.BackupLocked && !_backupWarned) { _backupWarned = true; Toast.Post(Overlay.transform, Theme, Loc.Get("save.update_needed")); }
            else if (report.BackupTooLarge && !_backupWarned) { _backupWarned = true; Toast.Post(Overlay.transform, Theme, Loc.Get("save.too_large")); }
            Synced?.Invoke(report);
            // Senkron sürerken gelen istek (yeni "Yaptım" kuyrukta kalmış olabilir): bir tur daha
            if (again) _ = SyncNow();
            return report;
        }

        /// <summary>
        /// Yaş grubu sunucuda değişti (ebeveyn seçti ya da doğum günü; ortak 20261023040000): önce ulaşılan seviye kaydedilir
        /// (seviye düşmez), sonra eşikler, tema ve saklanan oturum yeni gruba geçer. Açık ekran olduğu gibi kalır.
        /// </summary>
        private void ApplyAgeBand(Logic.Profile.AgeBand band, string raw)
        {
            if (Session == null || State == null || Session.AgeBand == band) return;
            Levels.Remember(State.Xp);
            Session = new ChildSession(Session.ChildId, Session.DisplayName, band, Session.Avatar);
            Theme = Theme.For(band);
            Theme.TextScale = State.Settings.TextScale;
            Theme.ReduceMotion = State.Settings.ReduceMotion;
            Stage.SetSky(Theme.Sky);
            Levels.UseBand(band);
            var up = Levels.Check(State.Xp, 0);      // yeni grubun eşikleri daha düşükse seviye yükselir: hediyesi ve kutlaması atlanmaz (28 Aralık 2026)
            if (up != null) up.Gifts = LevelGifts.Claim(State, Data, up);
            Router?.Server?.RememberAgeBand(raw);
            Save();
            CelebrateLevel(up);
        }

        /// <summary>Haritadaki bölgeye gir. Henüz yapılmamış yerler için petin söyleyeceği cümle <paramref name="say"/>'e gider.</summary>
        public void Enter(RegionDef region, Action<string> say)
        {
            switch (IslandMap.KindOf(region.Target, out var arg))
            {
                case RegionTargetKind.Page:
                    Open(arg == "shop" ? AppPage.Shop : arg == "tasks" ? AppPage.Tasks : arg == "wardrobe" ? AppPage.Wardrobe
                        : arg == "garden" ? AppPage.Garden : arg == "album" ? AppPage.Album
                        : arg == "festival" ? AppPage.Festival : arg == "lighthouse" ? AppPage.Lighthouse : AppPage.Home);
                    break;
                case RegionTargetKind.MiniGame:
                    if (!OpenMiniGame(arg)) say(Loc.Get("map.soon", region.Name));
                    break;
                default:
                    say(Loc.Get("map.soon", region.Name));
                    break;
            }
        }

        /// <summary>Küçük oyunu açar; tanınmayan kimlik hiçbir şey açmaz.</summary>
        public bool OpenMiniGame(string id)
        {
            if (!GameHold.Playable(id)) return false;
            MiniGameId = id;
            Open(AppPage.MiniGame);
            return true;
        }

        /// <summary>XP kazancı (mini oyun, masa oyunu…): günlük sınır, seviye atlama ve kutlama burada.</summary>
        /// <summary>XP kazanıldı (miktar): arayüz "+N ★" gösterir.</summary>
        public event System.Action<int> XpGained;
        /// <summary>Yeni rozet kazanıldı (adet): adada pet sevinir, kupa göstergesi yaylanır (XP takibi M4).</summary>
        public event System.Action<int> BadgeEarned;
        /// <summary>Günün son oyun içi görevi bitti: günlük sandık açılabilir (S2); Görev düğmesi parlar.</summary>
        public event System.Action ChestReady;

        public XpResult GrantXp(int amount, XpSource source)
        {
            var r = Progress.Grant(State, Levels, Session.AgeBand, amount, source, LocalNow);
            if (r.LevelUp != null) r.LevelUp.Gifts = LevelGifts.Claim(State, Data, r.LevelUp);   // hediye XP ile aynı kayıtta: kutlama ertelenip oyun kapansa da kaybolmaz
            Save();
            if (r.Grant.Granted > 0) XpGained?.Invoke(r.Grant.Granted);
            CelebrateLevel(r.LevelUp);
            return r;
        }

        /// <summary>
        /// Seviye atlandı: şimdi ya da ekran boşalınca kutlanır. Eşitlemeden gelen seviye de aynı kapıdan geçer: ebeveyn onayı mini oyunun
        /// ortasında gelince kutlama oyunun üstüne açılıyor, bekleyen kutlamayı da siliyordu (27 Aralık 2026).
        /// </summary>
        private void CelebrateLevel(LevelUp up)
        {
            if (up == null) return;
            Data.SunBook.FilterLevelUp(up);   // Güneş Taşı ile açılan içerik seviye kutlamasında yer almaz
            GameHold.FilterLevelUp(up, Map);  // beklemedeki oyunlar da (GB17-18)
            Telemetry.Track("level.up", new System.Collections.Generic.Dictionary<string, object> { ["level"] = up.To });
            if (LevelUpWaits) _deferredUp = LevelUp.Merge(_deferredUp, up); else LevelUpCelebration.Show(this, up);
        }

        /// <summary>Mini oyun ya da kart oyunu sonucu, istiridye, hikâye, film ya da başka kutlama ekrandayken seviye kutlaması bekler (kullanıcı GB17-7).</summary>
        private bool LevelUpWaits => DefersLevelUp(Page) || OysterMoment.Showing || StageView.Hidden || LevelUpCelebration.Showing || GrowUpCard.Showing;

        private LevelUp _deferredUp;
        private static bool DefersLevelUp(AppPage p) => p == AppPage.MiniGame || p == AppPage.Lighthouse || p == AppPage.Festival;

        /// <summary>Güneş Taşı uçuşu: ada görünene kadar bekler, o sırada sayaç eski sayıda kalır.</summary>
        private System.Collections.IEnumerator FlyStones(int n)
        {
            RewardFlight.Reserve("sunstone", n);
            while (StageView.Hidden) yield return null;
            RewardFlight.Reserve("sunstone", -n);
            if (State != null) RewardFlight.Fly(Overlay.transform, "sunstone", "ui_sunstone", n, new Vector2(Screen.width * 0.5f, Screen.height * 0.42f));
        }

        /// <summary>Ertelenmiş seviye kutlaması (oyundan dönüşte).</summary>
        private void ShowDeferredLevelUp()
        {
            if (_deferredUp == null || State == null || LevelUpWaits) return;
            var up = _deferredUp; _deferredUp = null;
            LevelUpCelebration.Show(this, up);
        }

        // ------------------------------------------------------------ hoş geldin coin'i (kullanıcı GB17-4, 24 Ekim 2026)
        // İlk beslemede bir kez 20 coin (ortak claim_welcome_coins): rehberin "dükkândan ilk aksesuarını al" adımı takılmasın.
        // Sunucu bir kez verir; işlev henüz yoksa ya da ağ yoksa sonraki beslemede yeniden denenir.
        public const string WelcomeFlag = Guide.WelcomeFlag;
        private bool _welcomeBusy;

        private async void ClaimWelcome()
        {
            if (_welcomeBusy || State == null || State.SeenTips.Contains(WelcomeFlag)) return;
            var svc = (IWelcomeService)_remote ?? Backend;
            if (svc == null) return;
            _welcomeBusy = true;
            var state = State;
            WelcomeResponse r = null;
            try { r = await svc.ClaimWelcomeAsync(); }
            catch (Exception e) { Debug.LogException(e); }
            finally { _welcomeBusy = false; }
            if (r == null || State == null || State != state) return;
            if (r.Ok || r.AlreadyClaimed) State.SeenTips.Add(WelcomeFlag);
            var got = r.Ok && r.Balance >= 0 ? State.Wallet.Gift(r.Balance, r.Coins) : 0;      // fazlası (o sırada gelen onay) eşitlemeyle kutlanır
            if (Session != null && Backend != null) Store.Set(ServerKey(Session.ChildId), Backend.Export());
            Save();
            if (got <= 0) return;      // eşitleme bu inciyi zaten getirip kutladıysa ikinci kez kutlanmaz
            CoinBurst.Play(Overlay.transform, Theme, Loc.Get("welcome.coins", r.Coins), r.Coins);
        }

        /// <summary>
        /// Oyuncu eylemi kaydı: sayaç → rozet ve günlük görev. Kazanılan rozet/görev XP'si verilir ve bildirim gösterilir.
        /// </summary>
        /// <summary>GB20-5: görev penceresinde dokunulan oyun görevinin sayacı; ada açılınca çocuk oraya yönlendirilir.</summary>
        public string QuestGo;
        /// <summary>GB20-5a: ilk biten oyun görevinden sonra adada el bir kez Görev düğmesini gösterir.</summary>
        public bool QuestWherePending;
        public const string QuestWhereFlag = Guide.QuestWhereFlag;

        public void RecordActivity(string counter, int n = 1)
        {
            if (State == null) return;
            Telemetry.Track("act." + counter, n > 1 ? new System.Collections.Generic.Dictionary<string, object> { ["n"] = n } : null);
            if (counter == "pet_fed") ClaimWelcome();   // ilk beslemede hoş geldin coin'i (bir kez)
            var r = Activity.Record(State, Data, Levels, counter, n, LocalNow);
            var day = State.PathLastDay;
            Logic.Meta.DayPath.CloseDay(State, Data, LocalNow);      // günün yolu bittiyse gün hemen sayılır (uygulama kapansa da kaybolmaz)
            if (State.PathLastDay != day) Save();
            Logic.Story.Diary.Record(State.Story, State.Counters, LocalNow);   // H5: günün 2–3 anısı (puan yok)
            foreach (var b in r.NewBadges) { Toast.Cheer(Overlay.transform, Theme, Loc.Get("badge.earned", b.Name)); BadgeMoment.Show(Overlay.transform, b.Name); }
            if (r.NewBadges.Count > 0) BadgeEarned?.Invoke(r.NewBadges.Count);
            // K1 A: biten görev ödülünü kendiliğinden vermez; haber + Görev düğmesi zıplar, çocuk Görevler'de "Al"a dokunur
            foreach (var q in r.QuestsReady) Toast.Cheer(Overlay.transform, Theme, Loc.Get("quest.ready", Loc.ForFriend(q.Text)));
            // GB20-5a: ilk biten görevde el Görev'i gösterir (rehberin görev adımını geçmiş ya da rehbersiz oyuncu; rehber kendi gösterir)
            if (r.QuestsReady.Count > 0 && !State.SeenTips.Contains(QuestWhereFlag) && !Guide.Active(State, Level)) QuestWherePending = true;
            if (r.BadgeXp > 0) GrantXp(r.BadgeXp, XpSource.Achievement);
            // rehberli zincir (Sv1–3): sırası gelen adım bu eylemle bittiyse kısa kutlama + XP
            foreach (var g in Guide.OnActivity(State, Level, counter))
            {
                Telemetry.Track("guide.step", new System.Collections.Generic.Dictionary<string, object> { ["step"] = g.Id });
                Toast.Cheer(Overlay.transform, Theme, Loc.Get("guide.done", g.Xp));
                Audio.Sfx.Play(Audio.SfxKind.Success);
                GrantXp(g.Xp, XpSource.Achievement);
            }
            Save();
        }

        /// <summary>
        /// Oyun görevinin ödülünü al (K1 A, Görevler penceresindeki "Al"): XP + haber; günün son görevi alındıysa sandık hazır.
        /// Rehberin görev adımı bununla biter. Alındıysa true.
        /// </summary>
        public bool ClaimQuest(string questId)
        {
            if (State == null) return false;
            Activity.EnsureQuests(State, Data, Levels, LocalNow);      // pencere gece yarısı açık kaldıysa dünün görevi bugüne yazılmaz
            var r = Activity.ClaimQuest(State, Data, Levels, questId);
            if (r.QuestsDone.Count == 0) return false;
            Telemetry.Track("quest.claim", new System.Collections.Generic.Dictionary<string, object> { ["quest"] = questId });
            Toast.Cheer(Overlay.transform, Theme, Loc.ForFriend(r.QuestsDone[0].Text) + "  " + Loc.Get("xp.gain", r.QuestXp));
            Audio.Sfx.Play(Audio.SfxKind.Success);
            State.SeenTips.Add(QuestWhereFlag);   // görevlerin yerini artık biliyor
            QuestWherePending = false;
            GrantXp(r.QuestXp, XpSource.DailyQuest);
            if (r.ChestReady) { Toast.Post(Overlay.transform, Theme, Loc.Get("chest.ready")); ChestReady?.Invoke(); }
            RecordActivity(Guide.QuestClaimed);
            return true;
        }

        /// <summary>Okti ile oyun ritmi (K2 B): iki sayılan top oyunu arası 20 sn, getiri 12 → 8 → 5; yalnız oturumda.</summary>
        public PlayRhythm PlayRhythm { get; private set; } = new PlayRhythm();

        /// <summary>Top oyunu bitti (adada ya da evde): mutluluk + "oyna" sayacı (görev "3 kez oyna" gerçek oyunu sayar).</summary>
        public CareResult FinishBallGame()
        {
            if (State == null) return CareResult.Resting;
            var r = PetCare.Play(State.Stats, PlayRhythm.Take(UtcNow));
            if (r == CareResult.Ok) { Save(); RecordActivity("pet_played"); }
            return r;
        }

        /// <summary>Okşama (K2 B): küçük mutluluk (en sık 6 sn'de bir); kalpler ve ses her seferinde (çağıran gösterir).</summary>
        public void PetStroke()
        {
            if (State == null) return;
            var g = PlayRhythm.Pet(UtcNow);
            if (g <= 0f) return;
            PetCare.Pet(State.Stats, g);
            RecordActivity("pet_petted");
        }

        /// <summary>Alt menüden sayfa aç (yalnızca pet hazırsa).</summary>
        /// <summary>Açık ekranda karartmalı kutu (onay, ebeveyn kapısı) var mı: Android geri tuşu onu kendi düğmesine bırakır.</summary>
        public bool HasModal
        {
            get
            {
                if (_screen == null) return false;
                var m = _screen.transform.Find("Modal");
                return m != null && m.gameObject.activeInHierarchy;
            }
        }

        public void Open(AppPage page)
        {
            Page = page;
            Route();
        }

        /// <summary>
        /// Arkadaş seçiminden adaya (26 Aralık 2026, Oguz iPhone 13: "karakteri seçip oyuna bir türlü giremedim, takılıyor ekran"): ada tek seferde
        /// kurulur ve telefonda birkaç saniye sürer. Önce yükleme görseli çizilir, seçim ekranı bellekten bırakılır, ada onun arkasında kurulur.
        /// </summary>
        public void EnterIsland() { if (!_entering) StartCoroutine(Enter()); }
        private bool _entering, _building, _routeMissed;

        private System.Collections.IEnumerator Enter()
        {
            _entering = true; LoadingCover cover = null;
            try { cover = ShowLoadingCover(); } catch (Exception e) { Debug.LogException(e); }
            yield return null; yield return null;      // görsel ekrana gelsin
            if (_screen != null) { _screen.gameObject.SetActive(false); Destroy(_screen.gameObject); _screen = null; }
            if (_memory != null) yield return _memory.SweepNow();
            Page = AppPage.Map; _building = true; Route(); _building = false; _routeMissed = false;
            yield return null; yield return null;
            if (cover != null) cover.Close();
            _entering = false;
            if (_routeMissed) Route();      // ada kurulurken oturum kapandı ya da kayıt değişti: istek kaybolmaz
        }

        private bool _signingOut;

        public async void SignOut()
        {
            if (_signingOut) return;   // ağ yavaşken ikinci dokunuş, sonradan açılan yeni oturumu kapatmasın
            _signingOut = true;
            try
            {
                Save();
                await FlushTelemetry();
                await DropPushToken();   // bu cihaza artık bildirim gelmesin (oturum kapanmadan önce: çağrı oturum ister)
                Telemetry.Restart();
                await Auth.SignOutAsync();
            }
            catch (Exception e) { Debug.LogException(e); }   // çıkış yine tamamlanır
            finally { _signingOut = false; }
            if (Session == null) return;                     // bu arada oturum zaten kapandı (bağlantı kaldırıldı)
            Save();                                          // beklerken oynanan da kayda geçer
            ClearSession();
            Route();
        }

        private void ClearSession()
        {
            // Çıkışta bu çocuğun sunucu yedek zamanı da unutulur (yeniden girişte sunucu ile baştan karşılaştırılır)
            if (Session?.ChildId != null) Store.Delete(SupabaseGameService.SeenKeyPrefix + Session.ChildId);
            Toast.Clear(); NewSessionScope(); Telemetry.Restart();      // oturum kapandı: bekleyen kullanım olayları sonraki çocuğun hesabıyla gönderilmez
            _deferredUp = null; PartyQueue.CancelAll(Overlay != null ? Overlay.transform : null);      // önceki çocuğun kutlaması sonrakine geçmez
            Session = null;
            State = null;
            MapSpot = null;
            Backend = null;
            Sync = null;
            _remote = null;
            Theme = Theme.Default;
            Stage.SetSky(Theme.Sky);
        }

        /// <summary>Oturum sınırı: süren istekler iptal edilir, sonuçları atılır (başka çocuğun oturumuna geçmez).</summary>
        private void NewSessionScope()
        {
            _sessionEpoch++;
            try { _sessionCts.Cancel(); } catch (ObjectDisposedException) { }
            _sessionCts.Dispose();
            _sessionCts = new System.Threading.CancellationTokenSource();
            _backupWarned = false;
            _welcomeRetried = false;
            PendingGifts = new System.Collections.Generic.List<Logic.Mail.ParentGift>();   // önceki çocuğun hediyeleri görünmez
            MailUnread = 0; _mailNow = null; _mailRead = null; PlayRhythm = new PlayRhythm();      // önceki çocuğun mektubu ve oyun ritmi sonrakine geçmez
            Notices.Clear(); QuestGo = null; QuestWherePending = false;                      // önceki çocuğun haberi ve hedefi sonrakine gösterilmez
            _pushRegistered = false; PushEnabledByParent = false; _pushReadAt = DateTime.MinValue;   // bildirim anahtarı her çocukta yeniden sorulur
        }

        private int _saveHold;

        /// <summary>
        /// Birlikte anlamlı değişiklikler (ödülün alındı işareti + XP + sayaç) tek kayıtta yazılır: arada uygulama kapanırsa ya hepsi vardır
        /// ya hiçbiri; "alındı" yazılıp ödülün kaybolduğu bir ara kayıt oluşmaz.
        /// </summary>
        public void SaveTogether(Action change)
        {
            _saveHold++;
            try { change(); }
            finally { _saveHold--; Save(); }
        }

        public void Save() => SaveChecked();

        /// <summary>Kaydeder; kayıt depoya gerçekten yazıldıysa true (WebGL'de dolu depolama yazmayı sessizce geri alır).</summary>
        private bool SaveChecked()
        {
            if (_saveHold > 0) return false;   // SaveTogether sonunda bir kez yazar
            if (Session == null || State == null) return false;
            var key = SaveKey(Session.ChildId);
            var json = SaveCodec.Serialize(State, UtcNow);
            Store.Set(key, json);
            RememberChapter();   // sonraki açılışın yükleme görseli havuzu
            _autosave = 0f;
            return Store.Get(key) == json;
        }

        public void Route()
        {
            if (_entering && !_building) { _routeMissed = true; if (State == null && _screen != null) _screen.gameObject.SetActive(false); return; }      // ada yükleme kapağı arkasında kurulmak üzere: arada gelen eşitleme ikinci kez kurmasın
            var next = AppFlow.Decide(Session, State);
            CurrentScreen = next;
            BottomStack.PillX = 0.5f; BottomStack.Floor = BottomStack.RightRoom = 0f;   // alt kenardaki yazılar: her ekran kendi alt düğmesi varsa yükseltir
            Telemetry.Screen(Logic.Analytics.UsageNames.Screen(next, Page));
            if (_screen != null)
            {
                _screen.gameObject.SetActive(false);   // Destroy kare sonunda olur; eski ekran bir kare bile görünmesin
                Destroy(_screen.gameObject);
            }
            if (_memory != null) _memory.ScreenChanging(next == AppScreen.Home ? Page : next == AppScreen.PetSelect ? AppPage.Friend : AppPage.Settings);
            Stage.SetPetVisible(true);
            Stage.SetHomeItems(null, false);   // ev eşyaları yalnızca ev ekranında
            Stage.Idle();
            Stage.SetBackdrop(null);
            Stage.SetRoom(false); Stage.SetScene(null); World.SeasonLook.Clear();      // kış karı yalnız adada: bahçe, dükkân ve oyunlar kendi rengiyle
            Stage.Swiped = null;
            Stage.StrokePet = false; Stage.Petted = null;   // okşama yalnız evde (K2 B; ada kendi girişini kullanır)
            MusicButton.Place(MusicButton.DefaultX);   // pencere çarpısı yanına kaymışsa geri al
            Audio.Voice.Stop();                         // ekran değişince önceki ekranın cümlesi susar
            MusicButton.SetVisible(true);              // adada gizlenir (avatar menüsünde)
            var root = Ui.Fill(Canvas.transform, "Screen " + next);
            root.gameObject.AddComponent<SafeArea>();                // iPhone çentiği / ev çubuğu
            switch (next)
            {
                case AppScreen.Login: _screen = root.gameObject.AddComponent<LoginScreen>(); break;
                case AppScreen.PetSelect: _screen = root.gameObject.AddComponent<PetSelectScreen>(); break;
                default:
                    switch (Page)
                    {
                        case AppPage.Tasks: _screen = root.gameObject.AddComponent<TasksScreen>(); break;
                        case AppPage.Shop: _screen = root.gameObject.AddComponent<ShopScreen>(); break;
                        case AppPage.Wardrobe: _screen = root.gameObject.AddComponent<WardrobeScreen>(); break;
                        case AppPage.Map: _screen = root.gameObject.AddComponent<MapScreen>(); break;
                        case AppPage.MiniGame:   // Oyun Kulübesi koşusu kendi 3B ekranında (25 Ekim 2026)
                            if (MiniGameId == Logic.Runner.RunnerTheme.Id) _screen = root.gameObject.AddComponent<RunnerScreen>();
                            else if (MiniGameId == "cave") _screen = root.gameObject.AddComponent<CrystalScreen>();   // 22 Aralık 2026: yerlerin kendi 3B oyunları
                            else if (MiniGameId == "swim") _screen = root.gameObject.AddComponent<ReefScreen>();
                            else if (MiniGameId == "dive" || MiniGameId == "dive_lake") _screen = root.gameObject.AddComponent<DiveScreen>();      // kıyıdan ya da gölden serbest dalış
                            else if (MiniGameId == "hike") _screen = root.gameObject.AddComponent<ClimbScreen>();     // 23 Aralık 2026: dağ, tepe, sahil, iskele
                            else if (MiniGameId == "ski") _screen = root.gameObject.AddComponent<SoarScreen>();
                            else if (MiniGameId == "surf") _screen = root.gameObject.AddComponent<SailScreen>();
                            else if (MiniGameId == "fishing") _screen = root.gameObject.AddComponent<WhaleScreen>();
                            else if (MiniGameId == "sand") _screen = root.gameObject.AddComponent<SandScreen>();      // kumsaldaki kova (bölge değil, MapScreen.Wonders)
                            else _screen = root.gameObject.AddComponent<CoconutScreen>();      // 23 Aralık 2026: sipariş oyunu
                            break;
                        case AppPage.Garden: _screen = root.gameObject.AddComponent<GardenScreen>(); break;
                        case AppPage.Album: _screen = root.gameObject.AddComponent<AlbumScreen>(); break;
                        case AppPage.Friend: _screen = root.gameObject.AddComponent<PetSelectScreen>(); break;
                        case AppPage.Mail: _screen = root.gameObject.AddComponent<MailScreen>(); break;
                        case AppPage.Settings: _screen = root.gameObject.AddComponent<SettingsScreen>(); break;
                        case AppPage.Decorate: _screen = root.gameObject.AddComponent<DecorateScreen>(); break;
                        case AppPage.Lighthouse: _screen = root.gameObject.AddComponent<LightWatchScreen>(); break;
                        case AppPage.Festival: _screen = root.gameObject.AddComponent<FestivalScreen>(); break;
                        default: _screen = root.gameObject.AddComponent<HomeScreen>(); break;
                    }
                    break;
            }
            _screen.Init(this);
            ShowDeferredLevelUp();
        }

        private int _warmSound;
        private void Update()
        {
            if (_warmSound >= 0 && Time.frameCount % 4 == 0 && !Audio.Sfx.WarmParty(_warmSound++)) _warmSound = -1;      // kutlama sesleri açılışta, karelere yayılarak hazırlanır
            if (_deferredUp != null) ShowDeferredLevelUp();      // önceki kutlama, istiridye ya da hikâye bitince
            if (!_firstTouch && (Input.touchCount > 0 || Input.GetMouseButtonDown(0)))
            {
                _firstTouch = true;
                Telemetry.Track("app.first_touch", new System.Collections.Generic.Dictionary<string, object> { ["ms"] = (int)(Time.realtimeSinceStartup * 1000f) });
            }
            _autosave += Time.unscaledDeltaTime;
            if (_autosave > 30f) Save();
            CheckPushTap();
            if (State != null && State.HasPet)
            {
                _autosync += Time.unscaledDeltaTime;
                if (_autosync > 20f && !_syncing) { _autosync = 0f; _ = SyncNow(); }   // eşitleme sürerken her karede "bir tur daha" istenmez
                if (Notices.Count > 0 && CalmMoment && Foreground.Ready)
                {
                    var told = false; System.Collections.Generic.List<Logic.App.Notice> wait = null;
                    foreach (var n in Notices.Drain(CalmMoment))
                    {
                        // yeni ev görevi, ebeveynin "Tekrar dene"si, hediye: adadaysa haberi postacı Mavi getirir (kullanıcı, 24 Ekim 2026)
                        var mavi = MaviKey(n.Key);
                        if (mavi != null && Page == AppPage.Map)
                        {
                            var map = FindAnyObjectByType<Screens.MapScreen>();
                            // Mavi haberleri tek tek söyler: aynı eşitlemede gelen ikinci haber birincinin üstüne yazılmaz, şerit kapanınca gelir
                            if (map != null && (told || map.MaviTelling)) { (wait ??= new System.Collections.Generic.List<Logic.App.Notice>()).Add(n); continue; }
                            // mektup ve hediye haberine dokununca Posta açılır (Moyo Oyun 5); macera haberine dokununca Görevler
                            var toMail = n.Key.StartsWith("notice.mail_") || n.Key.StartsWith("notice.gift_");
                            if (map != null && map.MaviNews(Loc.Get(mavi, n.Args), toMail ? () => Open(AppPage.Mail) : (System.Action)null)) { told = true; continue; }
                        }
                        if (n.Happy) { Toast.Cheer(Overlay.transform, Theme, Loc.Get(n.Key, n.Args), true); Audio.Sfx.Play(Audio.SfxKind.Success); }
                        else Toast.Post(Overlay.transform, Theme, Loc.Get(n.Key, n.Args));
                    }
                    if (wait != null) Notices.Add(wait);
                }
            }
        }

        /// <summary>Adada postacı Mavi'nin söylediği haber (yoksa null: haber kısa bilgi olarak çıkar).</summary>
        private static string MaviKey(string notice)
        {
            switch (notice)
            {
                case "notice.new_task_one": return "mavi.news_one";
                case "notice.new_task_many": return "mavi.news_many";
                case "notice.retry_one": return "mavi.retry_one";
                case "notice.retry_one_note": return "mavi.retry_one_note";
                case "notice.retry_many": return "mavi.retry_many";
                case "notice.gift_one": return "mavi.gift_one";
                case "notice.gift_many": return "mavi.gift_many";
                case "notice.mail_one": return "mavi.mail_one";
                case "notice.mail_many": return "mavi.mail_many";
                default: return null;
            }
        }

        /// <summary>Tarayıcıdan otomatik test komutu (SendMessage). Bkz. <see cref="DebugCommands"/>.</summary>
        public void PofiDebug(string line) => DebugCommands.Run(this, line);

        private void OnApplicationPause(bool paused)
        {
            if (paused) { Save(); Telemetry.Pause(); _ = FlushTelemetry(); return; }
            Telemetry.Resume();                 // uzun aradan sonra yeni oturum (sonraki gönderimde bildirilir), açık ekran yeniden yazılır
            Foreground.Run(() => { if (State != null && State.HasPet) _ = SyncNow(); });   // öne gelince yeni görev/mesaj hemen gelsin
            Audio.Haptics.InitAudioSession();   // iOS: Unity öne gelince oturumu "ambient"e çeviriyor; playback'e geri al
            Audio.Music.Resume();
        }
        private void OnApplicationQuit() => Save();
    }

    /// <summary>Adada petin yeri ve bakışı (bkz. <see cref="GameBootstrap.MapSpot"/>).</summary>
    public readonly struct MapSpot
    {
        public readonly float X, Z, Heading, CamYaw;
        public MapSpot(float x, float z, float heading, float camYaw) { X = x; Z = z; Heading = heading; CamYaw = camYaw; }
    }
}
