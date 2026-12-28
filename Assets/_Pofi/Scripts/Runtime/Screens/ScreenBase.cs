using Pofi.Core;
using Pofi.Logic.App;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>Tüm ekranların tabanı: arayüz bu nesnenin altına kurulur, ekran değişince birlikte silinir.</summary>
    public abstract class ScreenBase : MonoBehaviour
    {
        protected GameBootstrap App;
        protected Theme Th => App.Theme;
        protected RectTransform Root => (RectTransform)transform;

        private FeatureTours.World _tours;

        /// <summary>Sonradan açılan özelliklerin tanıtımı için dünya bilgisi (Logic.App.FeatureTours; saat her okumada güncel).</summary>
        protected FeatureTours.World Tours
        {
            get
            {
                if (_tours == null)
                    _tours = new FeatureTours.World
                    {
                        Unlocked = id => App.Levels.IsUnlocked(id, App.Level),
                        Repaired = id => App.Data.SunBook.IsRepaired(App.State.SunStones, id),
                        Item = App.Data.Item,
                    };
                _tours.Now = App.UtcNow;
                return _tours;
            }
        }

        public void Init(GameBootstrap app)
        {
            App = app;
            Build();
            // P1: pencere dokunulan düğmeden büyüyerek açılır; P4: Okti pencerenin kenarından bakar
            if (App.Page != AppPage.Map)
            {
                var fromTap = Time.unscaledTime - PressBounce.LastTime < 0.8f;
                _grow = WindowGrow.Open(Root, fromTap ? PressBounce.LastPos : (Vector2?)null);
                if (PeekPages.Contains(App.Page) && App.State != null) OktiPeek.Add(Root, App.State.PetId);
            }
        }

        private WindowGrow _grow;
        private static readonly System.Collections.Generic.HashSet<AppPage> PeekPages = new System.Collections.Generic.HashSet<AppPage>
            { AppPage.Tasks, AppPage.Album, AppPage.Mail };   // bahçede ve dükkânda arkadaş zaten sahnede (iki baş görünüyordu)

        protected abstract void Build();

        protected string T(string key, params object[] args) => App.Loc.Get(key, args);

        protected Text Footer() =>
            Ui.Label(Root, App.BuildLabel, Th.Font(26), new Color(1f, 1f, 1f, 0.85f), new Vector2(0.5f, 0.018f), new Vector2(1000f, 40f));

        /// <summary>Yatay düzen ölçüleri (tuval yüksekliği her zaman 1080; genişlik ≥ 1920).</summary>
        public const float NavHeight = 120f, HeaderHeight = 120f;

        /// <summary>Tuvalin güncel genişliği (yatay telefonda ~1920–2340).</summary>
        protected float Width => Root.rect.width > 1f ? Root.rect.width : 1920f;

        /// <summary>Ekran genişliğinde, alttan <paramref name="bottom"/> yukarıda, <paramref name="height"/> yüksekliğinde şerit.</summary>
        protected RectTransform Strip(string name, float bottom, float height)
        {
            var rt = Ui.Rect(Root, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, height);
            rt.anchoredPosition = new Vector2(0f, bottom);
            return rt;
        }

        /// <summary>Başlık ve alt menü arasında kalan içerik alanı (kenarlardan <paramref name="side"/> boşluk).</summary>
        protected RectTransform ContentArea(string name, float side = 40f, float top = HeaderHeight, float bottom = NavHeight)
        {
            var rt = Ui.Area(Root, name, Vector2.zero, Vector2.one);
            rt.offsetMin = new Vector2(side, bottom + 10f);
            rt.offsetMax = new Vector2(-side, -(top + 10f));
            return rt;
        }

        /// <summary>Ortada sabit genişlikte, başlık ile alt menü arasını dolduran sütun (listeler için).</summary>
        protected RectTransform CenterColumn(string name, float width, float top = HeaderHeight, float bottom = NavHeight, bool backdrop = false)
        {
            var rt = Ui.Rect(Root, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-width / 2f, bottom + 10f);
            rt.offsetMax = new Vector2(width / 2f, -(top + 10f));
            if (backdrop) Ui.Panel(rt, new Color(0.05f, 0.2f, 0.42f, 0.38f), Th.Radius).raycastTarget = false;   // sahne üstünde okunurluk
            return rt;
        }

        /// <summary>Sağ alt köşeye (alt menünün üstüne) yerleştirilmiş düğme.</summary>
        protected Button CornerButton(string text, System.Action onClick, float width = 420f)
        {
            var b = Ui.Button(Root, Th, text, new Vector2(1f, 0f), new Vector2(width, 90f), onClick, false, default, 34, false);
            var rt = (RectTransform)b.transform;
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-36f, NavHeight + 20f);
            return b;
        }

        /// <summary>
        /// Pencereyi kapat (22 Ekim 2026, kullanıcı): sol alttaki "Ada" düğmesi kaldırıldı; her pencerenin sağ üst köşesinde çarpı.
        /// Evin alt sayfaları (defter, ayarlar, süsle) Evim'e, diğerleri adaya döner; adada pet kaldığı yerden devam eder
        /// (<see cref="GameBootstrap.MapSpot"/>). Adanın kendisinde düğme yok. Coin rozeti ve müzik düğmesi çarpının soluna kayar.
        /// </summary>
        protected void NavBar(AppPage current)
        {
            var back = AppFlow.BackTarget(App.Page);   // Android geri tuşuyla aynı kural (Core/AndroidBack.cs)
            if (back == null) return;
            var target = back.Value;
            CloseRect = (RectTransform)CloseButton(Root, () => { if (_grow != null) _grow.Close(() => App.Open(target)); else App.Open(target); }).transform;
            MusicButton.Place(MusicButton.BesideClose);
        }

        /// <summary>Sağ üstteki kapat düğmesi (NavBar kurduysa).</summary>
        protected RectTransform CloseRect;

        /// <summary>
        /// Rehberin sıradaki adımı bu pencerede değilse el kapat düğmesini gösterir (akış haritası yorumları, 25 Ekim 2026: "oynadıktan,
        /// giyindikten sonra el kapat tuşunu göstersin"). <paramref name="here"/>: adım bu pencerede mi yapılır. Gösterdiyse true.
        /// </summary>
        protected bool GuideToClose(ref Coach coach, System.Func<string, bool> here)
        {
            var g = Guide.Current(App.State, App.Level);
            if (g == null || CloseRect == null || here(g.Id) || LevelUpCelebration.Showing) return false;
            if (coach != null && coach.Id == "guide_close") return true;
            if (coach != null) coach.Done();
            var say = T("guide.close");
            var rt = CloseRect;
            coach = Coach.Show(Root, "guide_close", say, TipGesture.Tap, () => RectTransformUtility.WorldToScreenPoint(null, rt.position), null, 99, Guide.Label(App.State), null, say);
            Spotlight.For(coach, () => RectTransformUtility.WorldToScreenPoint(null, rt.position), 110f);   // GB21-8
            return true;
        }

        /// <summary>Sağ üst köşede kırmızı yuvarlak çarpı düğmesi (v3 "close" görseli; yoksa iki çubukla çizilir).</summary>
        public static Button CloseButton(Transform parent, System.Action onClick, float size = 100f)
        {
            var red = new Color(0.93f, 0.27f, 0.33f);
            var b = Candy.Round(parent, red, null, size, new Vector2(1f, 1f), new Vector2(-24f - size / 2f, -66f), onClick, null);
            b.name = "Close";
            var body = b.transform.Find("Body");
            if (body != null) body.GetComponent<Image>().color = red;   // v3 yuvarlak gövde beyaz; kırmızıya boyanır
            var cross = Skin.Plain("close");
            if (cross != null)
            {
                var ic = Ui.Rect(b.transform, "X", new Vector2(0.5f, 0.53f), new Vector2(size * 0.5f, size * 0.5f));
                var img = ic.gameObject.AddComponent<Image>();
                img.sprite = cross; img.preserveAspect = true; img.raycastTarget = false;
                ic.gameObject.AddComponent<Shadow>().effectColor = new Color(0.45f, 0f, 0.05f, 0.35f);
                return b;
            }
            for (var i = 0; i < 2; i++)
            {
                var bar = Ui.Rect(b.transform, "X" + i, new Vector2(0.5f, 0.52f), new Vector2(size * 0.52f, size * 0.13f));
                bar.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 45f : -45f);
                var img = bar.gameObject.AddComponent<Image>();
                img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.color = Color.white; img.raycastTarget = false;
                bar.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.2f);
            }
            return b;
        }

        /// <summary>Pencerelerde coin rozetinin sağ kenarı (çarpı düğmesinin solunda).</summary>
        public const float CoinRight = -150f;

        private void TaskBadge(Transform button)
        {
            var badge = Ui.Rect(button, "Badge", new Vector2(0.92f, 0.92f), new Vector2(56f, 56f));
            Ui.Panel(badge, Th.Danger, 28f).raycastTarget = false;
            var text = Ui.Label(badge, "", Th.Font(30), Color.white, new Vector2(0.5f, 0.5f), new Vector2(56f, 56f), FontStyle.Bold);
            var live = badge.gameObject.AddComponent<TaskBadgeView>();
            live.Init(App, text);
        }

        /// <summary>Üst başlık şeridi + sağda coin rozeti. Coin metnini döndürür.</summary>
        protected Text Header(string title)
        {
            // E dili (23 Ekim 2026): başlık sol üstte mavi kurdelede; coin sağ üstte rozet
            var t = Candy.Ribbon(Root, title, new Vector2(0f, 1f), Vector2.zero, 124f, 50);
            var rr = (RectTransform)t.transform.parent;
            rr.anchoredPosition = new Vector2(rr.sizeDelta.x * 0.5f + 20f, -70f);
            var coins = Candy.Badge(Root, "ui_coin", App.State.Wallet.Available.ToString(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(CoinRight, -20f), 84f, 250f);
            coins.gameObject.AddComponent<CoinLive>().Init(App, coins);   // coin sayısı her zaman görünür ve güncel (festival vb. ekranlarda boş kalıyordu)
            return coins;
        }

        protected Text CoinPill(Transform parent, Vector2 anchor)
        {
            var coin = Ui.Rect(parent, "Coins", anchor, new Vector2(230f, 84f));
            Ui.Panel(coin, Theme.Hex("#FFD23F"), 42f).raycastTarget = false;
            var dot = Ui.Rect(coin, "Icon", new Vector2(0.2f, 0.5f), new Vector2(54f, 54f));
            if (Ui.IconImage(coin, "ui_coin", new Vector2(0.2f, 0.5f), 70f) != null) Object.Destroy(dot.gameObject);
            else Ui.Panel(dot, Theme.Hex("#F5A300"), 27f).raycastTarget = false;
            return Ui.Label(coin, App.State.Wallet.Available.ToString(), Th.Font(46), Theme.Hex("#5A3B00"), new Vector2(0.62f, 0.5f), new Vector2(150f, 80f), FontStyle.Bold);
        }

        /// <summary>
        /// Ekranı karartan ortalanmış kutu (onay, ebeveyn kapısı, panel). Kökü döndürür; kutuya .GetChild(0) ile erişilir.
        /// P5 (23 Ekim 2026): kutunun dışına dokununca kapanır (vazgeç ile aynı); <paramref name="closeOutside"/> false ise kapanmaz.
        /// </summary>
        protected RectTransform Modal(float height, out RectTransform box, bool closeOutside = true, System.Action onOutside = null)
        {
            var root = Ui.Fill(Root, "Modal"); var mark = root.gameObject.AddComponent<ModalMark>();
            var shade = root.gameObject.AddComponent<Image>(); shade.color = new Color(0f, 0.08f, 0.2f, 0.5f); Bleed.On(shade);
            box = Ui.Rect(root, "Box", new Vector2(0.5f, 0.5f), new Vector2(960f, Mathf.Min(height, 980f)));
            Candy.Shell(box, new Color(1f, 0.99f, 0.96f)).raycastTarget = true;   // kabarık beyaz kutu
            box.GetComponent<Image>().raycastTarget = true;
            if (closeOutside)
            {
                var outside = root.gameObject.AddComponent<Button>();
                outside.transition = Selectable.Transition.None;
                // dışarı dokunuş: pencerenin kendi kapanışı varsa o (ör. ebeveyn sorusu sürüklemeyi geri açar), yoksa yalnız kapanır
                System.Action shut = () => { if (root == null) return; if (onOutside != null) onOutside(); else Destroy(root.gameObject); }; mark.Back = shut; outside.onClick.AddListener(() => shut());
                box.gameObject.AddComponent<ClickSink>();   // kutunun içine dokunuş dışarıya taşmasın
            }
            return root;
        }

        /// <summary>
        /// Çocuğa bildirim sorusu (kullanıcı kararı 26 Aralık 2026: izni çocuk verir; "ebeveynine göster" ve ebeveyn sorusu kalktı).
        /// Tek kısa pencere, aynı boyda iki düğme: "Evet, gönder" → cihazın kendi izin sorusu; "Şimdi değil" → sonra yeniden sorulabilir. Bildirimi
        /// yine yalnız ebeveyn Moyo'da "Çocuğa bildirim"i açarak başlatır, cihaz anahtarı da ancak o zaman sunucuya gider.
        /// <paramref name="onDone"/>: soru bitti (yanıt ne olursa olsun bir kez); cihazın sorusu ekrandayken çağrılmaz.
        /// <paramref name="chosen"/>: çocuk kendisi açtı (profil menüsü › Haberler): cihazın izni önceden kapatılmışsa nereden açılacağı söylenir.
        /// </summary>
        protected void ChildPushAsk(System.Action onDone, bool chosen = false)
        {
            var app = App; var th = Th;
            if (app.State.Push == null) app.State.Push = new Logic.App.ChildPushState();
            if (!chosen) { Logic.App.ChildPush.MarkShown(app.State.Push, app.UtcNow); app.Save(); }
            var say = T("push.ask_text");
            var ok = T("push.ask_ok"); var wait = T("push.ask_wait"); var no = T(!chosen ? "push.ask_no" : Application.platform == RuntimePlatform.Android ? "push.denied_android" : "push.denied");
            var root = Modal(480f, out var box, false);
            var closed = false;   // aynı karede ikinci dokunuş yanıtı iki kez saymasın
            bool Close() { if (closed) return false; closed = true; Audio.Voice.StopIf(say); if (root != null) Destroy(root.gameObject); return true; }
            ModalTitle(box, T("push.ask_title"));
            Ui.Label(box, say, Th.Font(42), Th.Text, new Vector2(0.5f, 0.6f), new Vector2(880f, 150f), FontStyle.Bold);
            var size = new Vector2(400f, 116f);   // iki yanıt aynı boyda; "Evet, gönder" oyunun yeşil düğmesi (kullanıcı, 26 Aralık 2026)
            Ui.Button(box, Th, T("push.ask_yes"), new Vector2(0.27f, 0.17f), size, () =>
            {
                if (!Close()) return;
                StartCoroutine(AskDevice(app, th, ok, wait, no, onDone));
            }, true, default, 38, false, Candy.Green);
            Ui.Button(box, Th, T("push.ask_later"), new Vector2(0.73f, 0.17f), size, () => { if (Close()) onDone?.Invoke(); }, false, default, 38, false, Candy.White);
            Audio.Voice.Say(say);
        }

        /// <summary>Cihazın izin sorusu açıkken oyun odakta değildir; yanıt gelince ya da soru kapandıktan kısa süre sonra (anahtar ağdan geç gelebilir) sürer.</summary>
        private System.Collections.IEnumerator AskDevice(Core.GameBootstrap app, Theme th, string ok, string wait, string no, System.Action onDone)
        {
            var answered = false; var asked = false; var t = 0f;
            app.AcceptChildPush(r =>
            {
                answered = true;
                if (r != "gone" && app != null && app.Overlay != null) Toast.Post(app.Overlay.transform, th, r == "denied" ? no : r == "ok" ? ok : wait);
            });
            while (!answered && t < (asked ? 1.5f : 5f))
            {
                yield return null;
                if (!Application.isFocused) { asked = true; t = 0f; } else t += StageView.Step;
            }
            onDone?.Invoke();
        }

        /// <summary>
        /// Çocuğa anlık bildirim açıklaması (K7 B). YALNIZ ebeveyn kapısının arkasında çağrılır (Ayarlar); çocuğa sorulan pencere <see cref="ChildPushAsk"/>.
        /// "İzin ver" → iOS'un bildirim sorusu → cihaz anahtarı (ebeveyn Moyo'da açtıysa) sunucuya; "İstemiyorum" → davet bir daha
        /// kendiliğinden çıkmaz.
        /// Metinler veliye yazılmıştır (taslak; ortak hukuk_notlari 31), seslendirilmez.
        /// </summary>
        protected void ChildPushExplain()
        {
            RectTransform root = null;
            void Close() { if (root != null) Destroy(root.gameObject); }
            var app = App; var th = Th;
            root = Modal(780f, out var box, false);
            ModalTitle(box, T("push.title"));
            ModalClose(box, Close);
            Ui.Label(box, T("push.text"), Th.Font(31), Th.Text, new Vector2(0.5f, 0.56f), new Vector2(860f, 400f));
            var on = T("push.on"); var wait = T("push.on_wait"); var denied = T(Application.platform == RuntimePlatform.Android ? "push.denied_android" : "push.denied"); var later = T("push.later"); var off = T("push.off");
            Ui.Button(box, Th, T("push.allow"), new Vector2(0.3f, 0.12f), new Vector2(400f, 116f), () =>
            {
                Close();
                app.AcceptChildPush(r => { if (r != "gone" && app != null && app.Overlay != null) Toast.Post(app.Overlay.transform, th, r == "ok" ? on : r == "wait" ? wait : r == "denied" ? denied : later); });
            }, true, default, 40, false, Candy.Green);
            Ui.Button(box, Th, T("push.refuse"), new Vector2(0.72f, 0.12f), new Vector2(360f, 116f), () =>
            {
                Close();
                app.RefuseChildPush();
                Toast.Post(app.Overlay.transform, th, off);
            }, false, default, 36, false);
        }

        /// <summary>E dili: pencere başlığı kutunun üst kenarına oturan mavi kurdele.</summary>
        protected Text ModalTitle(RectTransform box, string title) => Candy.Ribbon(box, title, new Vector2(0.5f, 1f), new Vector2(0f, 4f));

        /// <summary>E dili: kutunun sağ üst köşesine taşan 3B kırmızı çarpı.</summary>
        protected Button ModalClose(RectTransform box, System.Action onClose)
        {
            var b = CloseButton(box, onClose, 96f);
            ((RectTransform)b.transform).anchoredPosition = new Vector2(-14f, -14f);
            var mark = box.GetComponentInParent<ModalMark>(); if (mark != null) mark.Back = onClose;      // Android geri tuşu = çarpı
            return b;
        }

        /// <summary>
        /// Görevler penceresi (C + D, kullanıcı kararı 24 Ekim 2026): tek pencere, iki bölüm — solda büyük altın Ev Görevleri
        /// (ebeveynin gerçek görevleri), sağda küçük mavi Oyun görevleri (günlük görevler + sandık). Sekme yok; adadaki Görev
        /// düğmesi, Evim'deki Görevler ve adadaki pano aynı pencereyi açar (<see cref="TasksScreen"/>).
        /// </summary>
        protected void QuestPanel() => App.Open(AppPage.Tasks);

        /// <summary>Sandık açılış gösterisi; adada 3B (MapScreen), başka ekranda hemen biter.</summary>
        protected virtual void PlayChest(Sprite prize, System.Action done)
        {
            ChestMoment.Play(App, prize, null, done);
        }

        /// <summary>Bugün henüz tamamlanmamış oyun içi görev sayısı (Görev rozeti).</summary>
        protected int OpenQuests()
        {
            Logic.App.Activity.EnsureQuests(App.State, App.Data, App.Levels, App.LocalNow);
            return System.Linq.Enumerable.Count(App.State.DailyQuests.Ids, id => !App.State.DailyQuests.Claimed.Contains(id));
        }

        /// <summary>Ebeveyn sorusu (FR-SET-1): doğru cevapta <paramref name="onPass"/> çalışır.</summary>
        private static readonly Logic.Safety.GateLock _gateLock = new Logic.Safety.GateLock();

        protected void ParentGate(System.Action onPass, System.Action<string> onFail = null)
        {
            var wait = _gateLock.Remaining(System.DateTime.UtcNow);
            if (wait > System.TimeSpan.Zero) { onFail?.Invoke(T("gate.wait", (int)System.Math.Ceiling(wait.TotalSeconds))); return; }
            var drag = App.Stage.AllowDrag;
            App.Stage.AllowDrag = false;
            // giriş ekranında (QR izni) henüz oturum yok: soru zaten her bantta aynı zorlukta
            var ch = Logic.Safety.ParentGate.Create(App.Session != null ? App.Session.AgeBand : Logic.Profile.AgeBand.C, new System.Random());
            RectTransform root = null;
            var closed = false;   // iki seçeneğe aynı karede dokunulursa yalnız ilki sayılır
            void Close() { if (closed) return; closed = true; if (root != null) Destroy(root.gameObject); App.Stage.AllowDrag = drag; }
            root = Modal(860f, out var box, true, Close);
            ModalTitle(box, T("gate.title"));
            ModalClose(box, Close);
            Ui.Label(box, T("gate.hint"), Th.Font(34), Th.SubtleText, new Vector2(0.5f, 0.84f), new Vector2(880f, 60f));
            Ui.Label(box, ch.Prompt, Th.Font(48), Th.Text, new Vector2(0.5f, 0.69f), new Vector2(880f, 140f), FontStyle.Bold);
            for (var i = 0; i < ch.Options.Count; i++)
            {
                var v = ch.Options[i];
                var anchor = new Vector2(i % 2 == 0 ? 0.28f : 0.72f, i < 2 ? 0.47f : 0.29f);
                Ui.Button(box, Th, v.ToString(), anchor, new Vector2(360f, 130f), () =>
                {
                    if (closed) return;
                    Close();
                    if (v == ch.Answer) { _gateLock.Pass(); onPass(); }
                    else { _gateLock.Fail(System.DateTime.UtcNow); onFail?.Invoke(T("gate.wrong")); }
                }, false, default, 56, false);
            }
        }

        /// <summary>
        /// Kamerayı, petin ekranda istenen yerde durması için konumlar: yatay merkez <paramref name="x01"/>,
        /// ayaklar <paramref name="feet01"/>, kafa üstü <paramref name="top01"/> (0–1 ekran oranları). Ekran en-boy oranına uyar.
        /// </summary>
        protected void PetCamera(float x01, float feet01, float top01, float height = World.PetModels.RealHeight)
        {
            var cam = App.Stage.Camera;
            const float fov = 34f;
            var tanV = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var aspect = Mathf.Max(1.2f, (float)Screen.width / Mathf.Max(1, Screen.height));
            var tFeet = (feet01 - 0.5f) * 2f * tanV;
            var tTop = (top01 - 0.5f) * 2f * tanV;
            var d = height / Mathf.Max(0.05f, tTop - tFeet);
            var cy = -tFeet * d;
            var cx = -(x01 - 0.5f) * 2f * tanV * aspect * d;
            App.Stage.SetCamera(new Vector3(cx, cy, -d), 0f, fov);
            if (cam != null) cam.fieldOfView = fov;
        }

        /// <summary>Konuşma balonu (petin üstünde); kısa süre sonra kaybolur.</summary>
        protected SpeechBubble Bubble() => SpeechBubble.Create(Root, Th);

        // ------------------------------------------------------------------ Güneş Taşı kazanma (hoş geldin görevi, 26 Ekim 2026)

        /// <summary>Güneş Taşı kazanma gösterisi (≈2,6 sn): ışınlar + taş + kurdele, sonra taş sayaca uçar (RewardFlight).</summary>
        protected System.Collections.IEnumerator StoneReveal()
        {
            var root = Ui.Fill(App.Overlay.transform, "StoneReveal"); OwnedBy.Set(root, this);
            var veil = root.gameObject.AddComponent<Image>(); veil.color = new Color(0.02f, 0.06f, 0.14f, 0f); veil.raycastTarget = true;
            var rays = Ui.Rect(root, "Rays", new Vector2(0.5f, 0.55f), new Vector2(900f, 900f));
            var ri = rays.gameObject.AddComponent<RawImage>(); ri.texture = LevelUpCelebration.RaysTex(); ri.raycastTarget = false; ri.color = new Color(1f, 0.8f, 0.3f, 0f);
            var halo = Ui.Rect(root, "Halo", new Vector2(0.5f, 0.55f), new Vector2(420f, 420f));
            var hi = halo.gameObject.AddComponent<Image>(); hi.sprite = Ui.Rounded; hi.type = Image.Type.Sliced; hi.pixelsPerUnitMultiplier = 0.25f;
            hi.color = new Color(1f, 0.9f, 0.55f, 0f); hi.raycastTarget = false;
            var stone = Ui.Rect(root, "Stone", new Vector2(0.5f, 0.55f), new Vector2(300f, 300f));
            var si = stone.gameObject.AddComponent<Image>(); si.sprite = Ui.Icon("ui_sunstone"); si.preserveAspect = true; si.raycastTarget = false;
            stone.localScale = Vector3.zero;
            Audio.Sfx.Pearl(); Audio.Sfx.Harp(0); Audio.Haptics.Medium();
            Text title = null, sub = null;
            for (var t = 0f; t < 2.0f; t += Time.unscaledDeltaTime)
            {
                veil.color = new Color(0.02f, 0.06f, 0.14f, Mathf.Min(0.45f, t * 1.6f));
                ri.color = new Color(1f, 0.8f, 0.3f, Mathf.Clamp01(t / 0.4f) * 0.42f);
                rays.localRotation = Quaternion.Euler(0f, 0f, -t * 22f);
                // 0 → 1,3 (0,3 sn) → 1, sonra hafif nefes ve dönme
                var s = t < 0.3f ? Mathf.SmoothStep(0f, 1.3f, t / 0.3f) : t < 0.48f ? Mathf.Lerp(1.3f, 1f, (t - 0.3f) / 0.18f) : 1f + Mathf.Sin((t - 0.48f) * 4f) * 0.04f;
                stone.localScale = Vector3.one * s;
                stone.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.4f) * 6f);
                var hp = Mathf.Repeat(t / 0.9f, 1f);
                halo.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.5f, hp);
                hi.color = new Color(1f, 0.9f, 0.55f, (1f - hp) * 0.45f);
                if (title == null && t > 0.45f)
                {
                    title = Candy.Ribbon(root, T("gift.reveal"), new Vector2(0.5f, 0.55f), new Vector2(0f, -215f), 120f, 54);
                    title.transform.parent.gameObject.AddComponent<PopIn>();
                    var sp = RectTransformUtility.WorldToScreenPoint(null, stone.position);
                    PartyBits.Burst(root, sp, PartyBits.Warm, 16, new Vector2(0f, 380f), 520f, 2.6f); Party.Ring(stone, new Color(1f, 0.82f, 0.4f), 380f, 0.5f); Party.Sweep(si);
                    Audio.Sfx.Chord();
                }
                if (sub == null && t > 0.8f)
                {
                    sub = Candy.Caption(root, T("gift.reveal_sub"), 40, new Vector2(0.5f, 0.55f), new Vector2(1300f, 64f), new Vector2(0f, -310f));
                    Audio.Voice.Say(T("gift.reveal") + " " + T("gift.reveal_sub"));
                }
                yield return null;
            }
            // taş sayaca süzülür: büyük görsel küçülürken aynı yerden uçan taş çıkar
            var from = RectTransformUtility.WorldToScreenPoint(null, stone.position);
            RewardFlight.Fly(App.Overlay.transform, "sunstone", "ui_sunstone", 1, from, 150f, Audio.SfxKind.Success, true);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                stone.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t);
                var a = 1f - t;
                veil.color = new Color(0.02f, 0.06f, 0.14f, 0.45f * a);
                ri.color = new Color(1f, 0.8f, 0.3f, 0.42f * a);
                if (title != null) title.transform.parent.localScale = Vector3.one * a;
                if (sub != null) sub.color = new Color(sub.color.r, sub.color.g, sub.color.b, a);
                yield return null;
            }
            Destroy(root.gameObject);
        }

        /// <summary>
        /// Üç adımlı bilgi kartının satırları (hoş geldin Güneş Taşı, gerçek ödül tanıtımı): sıra numarası + simge + cümle.
        /// Moyo Oyun 3 (kullanıcı 30 Kasım 2026: "bilgilendirme panolarındaki yazı boyutlarını optimize et"): cümle kutusu simgeden
        /// kartın sağ iç kenarına kadar; yazı kutuya sığacak boyu kendisi bulur (uzun cümle ya da "büyük yazı" ayarı taşmaz, satırlar
        /// birbirine girmez), kısa cümlede en çok 36 punto. 960 genişlikte kutu içindir.
        /// </summary>
        protected void InfoSteps(RectTransform box, (string icon, string key)[] rows)
        {
            const float left = 262f, right = 58f;   // cümlenin sol kenarı (simgenin sağı) ve kartın sağ iç payı
            var w = box.sizeDelta.x - left - right;
            for (var i = 0; i < rows.Length; i++)
            {
                var y = 0.72f - i * 0.19f;
                Ui.Label(box, (i + 1).ToString(), Th.Font(52), Theme.Hex("#C26A08"), new Vector2(0.09f, y), new Vector2(80f, 90f), FontStyle.Bold);
                Ui.IconImage(box, rows[i].icon, new Vector2(0.2f, y), 92f);
                var l = Ui.Label(box, T(rows[i].key), Th.Font(36), Th.Text, new Vector2(0f, y), new Vector2(w, 108f), FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(left + w * 0.5f, 0f));
                l.lineSpacing = 0.92f;
                l.resizeTextForBestFit = true; l.resizeTextMinSize = 22; l.resizeTextMaxSize = Mathf.Min(Th.Font(36), 42);
            }
        }

        /// <summary>Bilgi kartı (E dili; ödül tanıtımıyla aynı düzen): hoş geldin taşı · sisi dağıtır · sonrakiler gerçek görevden.</summary>
        protected void GiftCard(System.Action done)
        {
            var root = Modal(640f, out var box, false);
            ModalTitle(box, T("gift.title"));
            InfoSteps(box, new[] { ("ui_gift", "gift.l1"), ("ui_sunstone", "gift.l2"), ("ui_board", "gift.l3") });
            var say = T("gift.l1") + " " + T("gift.l2") + " " + T("gift.l3");
            Audio.Voice.Say(say);
            var closed = false;
            Ui.Button(box, Th, T("gift.ok"), new Vector2(0.5f, 0.1f), new Vector2(420f, 120f), () =>
            {
                if (closed) return;
                closed = true;
                Audio.Voice.StopIf(say);
                Destroy(root.gameObject);
                done?.Invoke();
            });
        }
    }

    /// <summary>
    /// Üst katmandaki geçici örtü (taş gösterisi, büyüme parlaması) onu açan ekranla birlikte gider: ekran gösterinin ortasında
    /// kapanırsa sahnesi yarım kalır, örtü ekranda kalıp dokunuşları yutardı.
    /// </summary>
    public sealed class OwnedBy : MonoBehaviour
    {
        private MonoBehaviour _owner;
        public static void Set(Component c, MonoBehaviour owner) => c.gameObject.AddComponent<OwnedBy>()._owner = owner;
        private void LateUpdate() { if (_owner == null || !_owner.isActiveAndEnabled) Destroy(gameObject); }
    }

    /// <summary>Görevler sekmesindeki sayaç: yapılmayı bekleyen görev sayısı; senkron sonrası kendini günceller.</summary>
    public sealed class TaskBadgeView : MonoBehaviour
    {
        private GameBootstrap _app;
        private Text _text;
        private float _t;

        public void Init(GameBootstrap app, Text text) { _app = app; _text = text; Refresh(); }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t > 0.5f) { _t = 0f; Refresh(); }
        }

        private void Refresh()
        {
            if (_app == null || _app.State == null) return;
            var open = 0;
            foreach (var t in _app.State.Tasks.Tasks)
                if (t.Status == Logic.Tasks.ChildTaskStatus.Assigned && !t.IsMissed(_app.LocalNow)) open++;
            _text.text = open.ToString();
            var img = GetComponent<Image>();
            if (img != null) img.enabled = open > 0;
            _text.enabled = open > 0;
        }
    }

    /// <summary>Coin rozeti metnini güncel tutar (alışveriş, onay, senkron sonrası).</summary>
    public sealed class CoinLive : MonoBehaviour
    {
        private GameBootstrap _app;
        private Text _text;
        private int _shown = -1;
        public void Init(GameBootstrap app, Text text) { _app = app; _text = text; }
        private void Update()
        {
            if (_app == null || _app.State == null) return;
            var n = _app.State.Wallet.Available;
            if (n != _shown) { _shown = n; _text.text = n.ToString(); }
        }
    }

    /// <summary>
    /// Okti'nin ve oyunun söyledikleri. 23 Aralık 2026'dan beri balon ekranın ortasında değil, alt kenardaki bilgi şeridinde
    /// (<see cref="InfoBar"/>; kullanıcı: "alt kenarda görünmeli ki ekranı kapatmasın"). Adalı konuşuyorsa yanında canlı portresi.
    /// </summary>
    public sealed class SpeechBubble : MonoBehaviour
    {
        private InfoBar _bar;

        public static SpeechBubble Create(Transform parent, Theme th)
        {
            var bar = InfoBar.Create(parent, th);
            var b = bar.gameObject.AddComponent<SpeechBubble>();
            b._bar = bar;
            return b;
        }

        /// <param name="who">Konuşan adalı (kiskac, mavi…): portresi çıkar. null: Okti zaten ekranda, yalnız yazı.</param>
        public void Say(string text, float seconds = 3.5f, string who = null) => _bar.Show(text, seconds, who);
        public bool Showing => _bar.Showing;
        public void Hide() => _bar.Hide();
    }

    /// <summary>Dokunuşu yutar: üstteki kapatma düğmesine (Modal dışı) taşmasın.</summary>
    public sealed class ClickSink : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { }

    }
}
