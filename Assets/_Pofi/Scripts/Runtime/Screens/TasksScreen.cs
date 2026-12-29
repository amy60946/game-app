using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Island;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Görevler penceresi (C + D, kullanıcı kararı 24 Ekim 2026: "Ev Görevleri arkada kalmış gibi"). Sekme yok, iki bölüm:
    /// solda büyük, altın <b>Ev Görevleri</b> (ebeveynin gerçek görevleri; FR-TASK-2..5), sağda küçük, mavi <b>Oyun görevleri</b>
    /// (günlük görevler + günlük sandık, S2). Ev görevi kartı (D): "Ailenden" mührü, beceri ve zorluk, üç adımlı yol
    /// (yap → Mavi götürüyor → taş geldi), büyük Güneş Taşı ödülü. Çocuk "Yaptım" / "Yapamam" der, ebeveyn onaylar; coin ve taş
    /// yalnız onaydan sonra gelir. Değişiklik önce yerelde görünür, sonra senkronla gider (çevrimdışı kuyruk).
    /// İlk açılışta bilgilendirme eli sırayla bölümleri anlatır (<see cref="Onboarding.TasksIntro"/>).
    /// Adadaki Görev düğmesi, Evim'deki Görevler ve adadaki pano bu pencereyi açar (<see cref="ScreenBase.QuestPanel"/>).
    /// </summary>
    public sealed partial class TasksScreen : ScreenBase
    {
        // taslak pikseli × 1,5 (GoldKit.K) = tuval birimi
        private const float WinTop = 112f, WinBottom = 22f, WinRim = 9f, WinR = 45f, Pad = 24f, Gap = 24f;
        private const float SecR = 33f, SecRim = 4.5f, SecPad = 18f, EvHeadH = 96f, OyHeadH = 81f, WeekH = 84f, ListPadX = 10f;

        private static readonly Color InkBrown = Theme.Hex("#4A2600"), InkTan = Theme.Hex("#7A4A12"), InkBlue = Theme.Hex("#1F3A66"),
            InkBlueSoft = Theme.Hex("#6A7F9E"), InkGreen = Theme.Hex("#2E8A4A"), RibbonInk = Theme.Hex("#102E86");

        private RectTransform _listArea, _listView, _list, _empty, _week, _evRight, _evTitle, _oyTitle, _quests;
        private bool _narrow;
        private RectTransform _firstDone;   // ilk "Yaptım" (bilgilendirme eli)
        private RectTransform _goBtn;       // "Adaya götür" (taş ipucu)
        private Text _coins, _evSub, _gem;
        private float _evContentW, _oyContentW;
        private bool _filling;

        private int F(int n) => Mathf.RoundToInt(n * Mathf.Clamp(Th.Scale * Th.TextScale, 0.95f, 1.15f));

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            var veil = Ui.Fill(Root, "Veil").gameObject.AddComponent<Image>();
            veil.color = new Color(0f, 0.08f, 0.2f, 0.16f); veil.raycastTarget = false; Bleed.On(veil);
            BuildWindow();
            _coins = Header(T("home.daily"));   // "Görevler" kurdelesi pencerenin sol üst köşesine taşar; coin sağ üstte
            if (App.Backend != null)
            {
                // deneme ebeveyn paneli (yalnız sahte sunucu): pencerenin üstünde, ortada
                var demo = (RectTransform)CornerButton(T("demo.parent_button"), () => ParentGate(OpenDemoPanel), 380f).transform;
                demo.anchorMin = demo.anchorMax = new Vector2(0.5f, 1f);
                demo.pivot = new Vector2(0.5f, 1f);
                demo.anchoredPosition = new Vector2(0f, -14f);
            }
            NavBar(AppPage.Tasks);
            if (Onboarding.Pending(App.State, Onboarding.Board)) { Onboarding.Done(App.State, Onboarding.Board); App.Save(); }
            App.RecordActivity("board_opened");
            Activity.EnsureQuests(App.State, App.Data, App.Levels, App.LocalNow);
            App.Synced += OnSynced;
            Fill();
            QueueIntro();
            LoadGoal();
            _ = App.SyncNow();
        }

        private void OnSynced(SyncReport r)
        {
            if (this == null) return;
            Fill();
            if (r != null && !r.Offline && r.TaskEvents.Count > 0) LoadGoal();   // ebeveyn pano açıkken onayladıysa haftalık hedef de ilerler
        }

        // ------------------------------------------------------------------ pencere iskeleti (bir kez)

        private void BuildWindow()
        {
            var side = Mathf.Max(36f, (Width - 2140f) * 0.5f);
            var winW = Width - side * 2f;
            var innerW = winW - WinRim * 2f;
            _narrow = Width < 1800f;   // iPad 4:3 ve benzeri: sütunlar daralır (TasksScreen.Parts RewardW/ActW)
            var oyW = Mathf.Clamp(winW * 0.27f, _narrow ? 400f : 480f, 560f);
            var evW = innerW - Pad * 2f - oyW - Gap;
            _evContentW = evW - SecRim * 2f - SecPad * 2f;
            _oyContentW = oyW - SecRim * 2f - SecPad * 2f;

            // Okti'nin masası: üstünde yan yana iki büyük kâğıt (23 Aralık 2026; altın pencere kalktı)
            Page.Desk(Root);
            var win = Ui.Rect(Root, "Window", Vector2.zero, Vector2.zero);
            win.anchorMin = Vector2.zero; win.anchorMax = Vector2.one;
            win.offsetMin = new Vector2(side, WinBottom); win.offsetMax = new Vector2(-side, -WinTop);
            var grid = Ui.Fill(win, "Grid");
            grid.offsetMin = new Vector2(WinRim, WinRim); grid.offsetMax = -grid.offsetMin;

            // sol: Ev Görevleri (altın, büyük, hafif ışıma)
            var ev = Ui.Fill(grid, "Home");
            ev.offsetMin = new Vector2(Pad, Pad); ev.offsetMax = new Vector2(-(Pad + oyW + Gap), -Pad);
            var evBody = Sheet(ev);
            var evIn = Ui.Fill(evBody, "In");
            evIn.offsetMin = new Vector2(SecPad, SecPad); evIn.offsetMax = -evIn.offsetMin;
            BuildHomeHead(evIn);
            _listArea = Ui.Fill(evIn, "ListArea");
            _listArea.offsetMax = new Vector2(0f, -(EvHeadH + 12f));
            _list = Ui.ScrollList(_listArea, Vector2.zero, Vector2.one, 16f);
            _listView = (RectTransform)_list.parent;
            _empty = Ui.Fill(_listArea, "Empty");
            BuildEmpty(_empty);
            _empty.gameObject.SetActive(false);
            _week = Ui.Rect(evIn, "Week", Vector2.zero, Vector2.zero);
            _week.anchorMin = new Vector2(0f, 0f); _week.anchorMax = new Vector2(1f, 0f); _week.pivot = new Vector2(0.5f, 0f);
            _week.sizeDelta = new Vector2(0f, WeekH); _week.anchoredPosition = Vector2.zero;
            _week.gameObject.SetActive(false);

            // sağ: Oyun görevleri (mavi, küçük)
            var oy = Ui.Rect(grid, "Game", Vector2.zero, Vector2.zero);
            oy.anchorMin = new Vector2(1f, 0f); oy.anchorMax = new Vector2(1f, 1f); oy.pivot = new Vector2(1f, 0.5f);
            oy.offsetMin = new Vector2(-(Pad + oyW), Pad); oy.offsetMax = new Vector2(-Pad, -Pad);
            var oyBody = Sheet(oy);
            var oyIn = Ui.Fill(oyBody, "In");
            oyIn.offsetMin = new Vector2(SecPad, SecPad); oyIn.offsetMax = -oyIn.offsetMin;
            BuildGameHead(oyIn);
            _quests = Ui.Fill(oyIn, "Quests");
            _quests.offsetMax = new Vector2(0f, -(OyHeadH + 12f));
        }

        private void BuildHomeHead(RectTransform parent)
        {
            var head = TopBand(parent, "HomeHead", EvHeadH);
            var face = Plaque(head, Color.white);
            Ui.IconImage(face, "ui_board", new Vector2(0f, 0.5f), 87f, new Vector2(9f + 43.5f, 0f));
            var title = Ui.Label(face, T("tasks.title"), 42, Page.Cream, new Vector2(0f, 0.5f), new Vector2(400f, 52f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(110f, 13f));
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            title.rectTransform.sizeDelta = new Vector2(title.preferredWidth + 4f, 52f);
            _evTitle = title.rectTransform;
            _evSub = Ui.Label(face, "", 24, new Color(1f, 0.90f, 0.70f, 0.92f), new Vector2(0f, 0.5f), new Vector2(420f, 32f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(110f, -23f));
            _evSub.rectTransform.pivot = new Vector2(0f, 0.5f);
            _evRight = Ui.Fill(face, "Right");
        }

        private void BuildGameHead(RectTransform parent)
        {
            var head = TopBand(parent, "GameHead", OyHeadH);
            var face = Plaque(head, new Color(0.72f, 0.92f, 1.25f));
            Ui.IconImage(face, "ui_star", new Vector2(0f, 0.5f), 63f, new Vector2(9f + 31.5f, 0f));
            var title = Ui.Label(face, T("quests.tab_game"), 35, Color.white, new Vector2(0f, 0.5f), new Vector2(360f, 46f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(82f, 2f));
            title.rectTransform.pivot = new Vector2(0f, 0.5f);
            // Moyo Oyun 2 (iPad 4:3): dar sütunda başlık iki satıra bölünüp üstten kırpılıyordu → simge ile sayı elması arasına
            // tek satır sığacak kadar küçülür (kutu: simgenin sağından elmasın soluna)
            title.rectTransform.sizeDelta = new Vector2(Mathf.Min(_oyContentW - 82f - 78f, title.preferredWidth + 4f), 46f);
            Fit(title, 35);
            InkShadow(title, RibbonInk);
            _oyTitle = title.rectTransform;
            _gem = GoldKit.Gem(face, 51f);
            var g = (RectTransform)_gem.transform.parent;
            g.anchorMin = g.anchorMax = new Vector2(1f, 0.5f);
            g.anchoredPosition = new Vector2(-40f, 2f);
        }

        private static RectTransform Sheet(RectTransform rt)
        {
            Page.Sheet(Ui.Fill(rt, "Paper")); var body = Ui.Fill(rt, "Body"); body.offsetMin = new Vector2(SecRim, SecRim); body.offsetMax = -body.offsetMin; return body;
        }

        /// <summary>Bölüm başlığı: koyu ahşap levha (oyun görevlerinde deniz mavisine boyalı).</summary>
        private static RectTransform Plaque(RectTransform head, Color tint) { Page.Plaque(head).color = tint; return Ui.Fill(head, "Face"); }

        private static RectTransform TopBand(RectTransform parent, string name, float h)
        {
            var rt = Ui.Rect(parent, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, h); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Görev yokken bölüm boş kalmaz: Mavi (postacı) "ailen görev ekleyince haber getiririm" der.</summary>
        private void BuildEmpty(RectTransform parent)
        {
            var box = Ui.Fill(parent, "Box");
            box.offsetMin = new Vector2(ListPadX, 14f); box.offsetMax = new Vector2(-ListPadX, -14f);
            Page.Note(box, Page.Plain); var face = Ui.Fill(box, "Face");
            var mavi = Pic(face, Mavi, "Mavi", new Vector2(0f, 0.5f), new Vector2(190f, 266f), new Vector2(40f + 95f, 0f));
            if (mavi != null) Hover.On(mavi, 6f, 0.03f);
            var textW = _evContentW - ListPadX * 2f - 270f - 40f;
            var t = Ui.Label(face, T("tasks.empty_title"), F(39), Theme.Hex("#4A2C0A"), new Vector2(0f, 0.5f), new Vector2(textW, 60f), FontStyle.Bold, TextAnchor.LowerLeft, new Vector2(270f, 30f));
            t.rectTransform.pivot = new Vector2(0f, 0f);
            var s = Ui.Label(face, T("tasks.empty_sub"), F(28), Theme.Hex("#9A6B30"), new Vector2(0f, 0.5f), new Vector2(textW, 120f), FontStyle.Bold, TextAnchor.UpperLeft, new Vector2(270f, 18f));
            s.rectTransform.pivot = new Vector2(0f, 1f);
        }

        // ------------------------------------------------------------------ içerik (her senkronda)

        private void Fill()
        {
            if (_filling || this == null) return;
            _filling = true;
            try
            {
                _coins.text = App.State.Wallet.Available.ToString();
                FillHome();
                FillStones();
                FillWeek();
                FillGame();
                UpdateIntro();
            }
            finally { _filling = false; }
        }

        private void FillHome()
        {
            _firstDone = null; _welcomeBtn = null;
            Ui.Clear(_list);
            var local = App.LocalNow;
            var today = DemoParent.Day(local);
            var tasks = App.State.Tasks.ForDisplay(local).Where(t => t.Date == today).ToList();
            // hoş geldin görevi (kullanıcı, 26 Ekim 2026): rehberin hediye adımında Mavi'nin kartı en üstte; "Yaptım" → ilk Güneş Taşı
            if (Guide.WelcomeTaskOpen(App.State, App.Level))
                tasks.Insert(0, new ChildTask { TaskId = WelcomeId, Date = today, Title = T("welcome_task.title"), Difficulty = "easy",
                    Status = ChildTaskStatus.Assigned, DueLocalTicks = long.MaxValue });
            _evSub.text = tasks.Count > 0 ? T("tasks.today", tasks.Count) : T("tasks.from_family");
            var empty = tasks.Count == 0;
            _listView.gameObject.SetActive(!empty);
            _empty.gameObject.SetActive(empty);
            if (empty) return;
            // ilk kart onay bekliyorsa üstünde uçan Mavi'ye yer
            var first = tasks[0];
            var top = first.Status == ChildTaskStatus.ChildDone && !first.IsMissed(local) ? 52 : 14;
            // GB20-6: altta ipucu balonu/hapı için pay (son kartın Yaptım/Yapamam düğmeleri balonun altında kalmasın; kaydırınca üstüne çıkar)
            _list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset((int)ListPadX, (int)ListPadX, top, 210);
            // aynı rutinin adımları tek rutin kartında (ortak akislar.md 5.4 adım 8); rutinsiz görevler olduğu gibi
            foreach (var e in Routines.Layout(tasks, local))
            {
                if (e.Routine != null) RoutineCard(e.Routine, local);
                else Card(e.Task, local);
            }
            NextFriend();
        }

        /// <summary>Listenin sonunda sıradaki arkadaş: portresi, adı ve kaç onaylı macera kaldığı (FriendArrivals). Hepsi geldiyse yok.</summary>
        private void NextFriend()
        {
            var id = FriendArrivals.Next(App.State, App.Data);
            if (id == null || Guide.WelcomeTaskOpen(App.State, App.Level)) return;
            var row = Ui.Row(_list, "NextFriend", 104f);
            var bg = Ui.Fill(row, "Bg"); Page.Note(bg, Page.Plain);
            var sp = Ui.Portrait(id);
            if (sp != null)
            {
                var pic = Ui.Rect(row, "Face", new Vector2(0f, 0.5f), new Vector2(84f, 84f), new Vector2(66f, 0f)).gameObject.AddComponent<Image>();
                pic.sprite = sp; pic.preserveAspect = true; pic.raycastTarget = false;
            }
            var w = _evContentW - ListPadX * 2f - 150f;
            var t1 = Ui.Label(row, T("friend.next").Replace("{0}", App.Data.Pet(id).Name), F(30), Page.Ink, new Vector2(0f, 0.5f), new Vector2(w, 42f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(126f, 19f));
            t1.rectTransform.pivot = new Vector2(0f, 0.5f); Fit(t1, F(30));
            var t2 = Ui.Label(row, T("friend.left", FriendArrivals.Left(App.State, App.Data, id)), F(26), Page.InkSoft, new Vector2(0f, 0.5f), new Vector2(w, 38f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(126f, -20f));
            t2.rectTransform.pivot = new Vector2(0f, 0.5f); Fit(t2, F(26));
        }

        // ---- Güneş Taşı (Ö1): Ev Görevleri başlığının sağında sıradaki onarım noktası + "Adaya götür" ----
        private void FillStones()
        {
            Ui.Clear(_evRight);
            _goBtn = null;
            var st = App.State.SunStones;
            var next = App.Data.SunBook.Next(st);
            // Moyo Oyun 4 A (2 Aralık 2026): başlıktaki sayı oyunun üst sayacı ve Moyo ile aynı (harcanabilir); adaya konabilecek taş
            // "Adaya götür" düğmesinin köşesinde ayrı sayı
            var place = SunStoneBook.Available(st);
            var have = SunStoneBook.Counter(st, App.State.Rewards?.KnownSpendable);
            // Sol blok (başlık + alt yazı) ne kadar yer kaplıyor: sağdaki taş bilgisi onun üstüne binmesin. Moyo Oyun 2 (iPad 4:3'te
            // sayaç "Maceralar"ın son harfini ve alt yazıyı örtüyordu): sağ blok bir yer bütçesiyle kurulur. Taş sayısı her zaman;
            // "Adaya götür" sığmazsa yalnız simgeli düğme; ilerleme noktaları ve yer adı sığdıkça eklenir, sığmazsa düşer.
            var room = _evContentW - (110f + Mathf.Max(_evTitle.sizeDelta.x, _evSub.preferredWidth) + 24f) - 28f;
            var x = -28f;   // sağ kenardan sola doğru dizilir

            // elindeki taş sayısı (simge + sayı) her zaman; en son, en solda
            var count = Ui.Label(_evRight, have.ToString(), 36, Page.Cream, new Vector2(1f, 0.5f), new Vector2(80f, 50f), FontStyle.Bold, TextAnchor.MiddleRight);
            count.rectTransform.pivot = new Vector2(1f, 0.5f);
            var haveW = 60f + 6f + Mathf.Min(80f, count.preferredWidth);
            var used = haveW;

            if (next != null && place > 0)
            {
                // yerleştirme adada (kullanıcı, 20 Ekim 2026): çocuk taşı sisli yere (köprü, mağara yolu, fener…) götürür
                var go = SoftBtn(_evRight, T("stones.go"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 64f), new Vector2(x, 2f),
                    () => App.Open(AppPage.Map), 27, "ui_sunstone");
                if (used + 14f + ((RectTransform)go.transform).sizeDelta.x > room)
                {
                    Destroy(go.gameObject);
                    go = SoftBtn(_evRight, "", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(92f, 64f), new Vector2(x, 2f),
                        () => App.Open(AppPage.Map), 27, "ui_sunstone");
                }
                _goBtn = (RectTransform)go.transform;
                var gc = Candy.Count(_goBtn, 40f); gc.text = place.ToString(); ((RectTransform)gc.transform.parent).anchoredPosition += new Vector2(12f, 12f);      // yazının üstüne binmesin
                x -= _goBtn.sizeDelta.x + 14f;
                used += _goBtn.sizeDelta.x + 14f;
            }

            if (next == null)
            {
                var done = Ui.Label(_evRight, T("stones.all_done"), 25, Page.Cream, new Vector2(1f, 0.5f), new Vector2(320f, 40f), FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(x, 2f));
                done.rectTransform.pivot = new Vector2(1f, 0.5f);
                var doneW = Mathf.Min(320f, done.preferredWidth) + 12f;
                if (used + doneW > room) done.gameObject.SetActive(false);
                else x -= doneW;
            }
            else
            {
                var placed = SunStoneBook.PlacedIn(st, next.Id);
                var soft = Mathf.Min(place, Mathf.Max(0, next.Cost - placed));   // adaya konabilecek, henüz konmamış: açık altın
                var left = next.Cost - placed - place;
                var pipW = Mathf.Min(30f, (170f - (next.Cost - 1) * 5f) / next.Cost);
                var pips = PanelKit.Pips(_evRight, next.Cost, placed, soft, pipW, 18f, 5f, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(x, 2f));
                if (next.Cost < 2 || used + pips.sizeDelta.x + 14f > room) pips.gameObject.SetActive(false);   // dar ekran: noktalar düşer (ilerleme adada da görünür)
                else
                {
                    x -= pips.sizeDelta.x + 14f;
                    used += pips.sizeDelta.x + 14f;
                    var name = Ui.Label(_evRight, next.Name, 27, Page.Cream, new Vector2(1f, 0.5f), new Vector2(240f, 36f), FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(x, 13f));
                    var more = Ui.Label(_evRight, left > 0 ? T("stones.more", left) : T("stones.enough"), 21, new Color(1f, 0.87f, 0.62f), new Vector2(1f, 0.5f), new Vector2(240f, 30f), FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(x, -17f));
                    name.rectTransform.pivot = more.rectTransform.pivot = new Vector2(1f, 0.5f);
                    Fit(name, 27); Fit(more, 21);      // uzun yer adı ("Kulübe yerindeki sis") ikinci satıra inip alttaki yazıya binmesin
                    var nameW = Mathf.Min(240f, Mathf.Max(name.preferredWidth, more.preferredWidth));
                    if (used + nameW + 14f > room) { name.gameObject.SetActive(false); more.gameObject.SetActive(false); }   // dar ekran: yer adı düşer
                    else x -= nameW + 14f;
                }
            }

            count.rectTransform.anchoredPosition = new Vector2(x, 2f);
            x -= haveW - 60f;
            Ui.IconImage(_evRight, "ui_sunstone", new Vector2(1f, 0.5f), 60f, new Vector2(x - 30f, 2f));
        }

        // ---- Kişisel haftalık hedef (Y6) ----
        private WeeklyGoal _goal;
        private bool _claiming;
        private int _goalTurn;   // sırası geçen yanıt yeni hedefin üstüne yazılmaz

        private async void LoadGoal()
        {
            var turn = ++_goalTurn;
            var g = App.Goals != null ? await App.Goals.WeeklyGoalAsync() : null;
            if (this == null || turn != _goalTurn) return;
            _goal = g;
            FillWeek();
        }

        private void FillWeek()
        {
            if (_week == null) return;
            Ui.Clear(_week);
            var g = _goal;
            var show = g != null && g.Target.HasValue;   // sunucu önerisi yok ya da bu hafta hedef yok (yalnız ölçüm): satır yok
            _week.gameObject.SetActive(show);
            _listArea.offsetMin = new Vector2(0f, show ? WeekH + 12f : 0f);
            if (!show) return;
            var row = Ui.Fill(_week, "Row");
            Page.Note(row, Page.Plain);
            Ui.IconImage(row, "ui_gift", new Vector2(0f, 0.5f), 66f, new Vector2(20f + 33f, 0f));
            var x = -30f;
            if (g.CanClaim)
            {
                var b = GoBtn(row, T("goal.claim"), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(230f, 64f), new Vector2(x, 2f), ClaimGoal, 28);
                Hover.On(b, 4f, 0.05f);
                x -= 230f + 16f;
            }
            var total = Mathf.Clamp(g.Target.Value, 1, 10);
            var pips = PanelKit.Pips(row, total, Mathf.Min(g.Done, total), 0, 30f, 18f, 5f, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(x, 0f));
            x -= pips.sizeDelta.x + 16f;
            var text = g.Claimed ? T("goal.claimed", g.Target.Value) : g.Reached ? T("goal.reached", g.Target.Value) : g.Done > 0 ? T("goal.short", g.Target.Value, g.Done) : T("goal.none", g.Target.Value);
            var w = _evContentW - 98f + x;
            var t = Ui.Label(row, text, F(26), InkTan, new Vector2(0f, 0.5f), new Vector2(w, WeekH - 8f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(98f, 0f));
            t.rectTransform.pivot = new Vector2(0f, 0.5f);
            Fit(t, F(26));
        }

        private async void ClaimGoal()
        {
            if (_claiming || App.Goals == null) return;
            _claiming = true;
            var app = App; var st = app.State;
            var r = await app.Goals.ClaimWeeklyGoalAsync();
            if (app == null || !ReferenceEquals(st, app.State)) return;   // oturum değişti: yanıt başka çocuğa işlenmez
            if (r != null && r.Ok)
            {
                // sunucu ödülü verdi: çocuk bu arada adaya dönse de XP'si ve haberi gelir
                var level = app.Levels.Level(st.Xp);
                var xp = WeeklyGoal.XpFor(app.Levels.TotalXpFor(level + 1) - app.Levels.TotalXpFor(level));
                Audio.Sfx.Play(Audio.SfxKind.Success);
                Toast.Cheer(app.Overlay.transform, app.Theme, app.Loc.Get("goal.done_toast", r.Stones), true);
                app.GrantXp(xp, Logic.Economy.XpSource.Achievement);
                app.RecordActivity("weekly_goal"); if (this != null) _goal = null;      // eski hedef düğmesi yeni yanıt gelene kadar yeniden çizilmez
            }
            await app.SyncNow();   // taşlar sunucudan gelir
            if (this == null) return;
            _claiming = false;     // düğme ancak liste yenilenirken yeniden açılır
            Fill();
            LoadGoal();
        }

        // ---- Oyun görevleri (sağ, mavi): günlük görevler + günlük sandık (S2) ----
        private void FillGame()
        {
            _firstClaim = null;
            Ui.Clear(_quests);
            Activity.EnsureQuests(App.State, App.Data, App.Levels, App.LocalNow);
            var dq = App.State.DailyQuests;
            var y = 0f;
            var open = 0;
            var rows = Ui.Rect(_quests, "Rows", new Vector2(0.5f, 1f), new Vector2(_oyContentW, 0f)); rows.pivot = new Vector2(0.5f, 1f);
            foreach (var id in dq.Ids)
            {
                var q = App.Data.DailyQuests.FirstOrDefault(x => x.Id == id);
                if (q == null) continue;
                var done = dq.Claimed.Contains(id);
                if (!done) open++;
                y += QuestRow(rows, y, q, done, Logic.Meta.DailyQuests.Progress(q, App.State.Counters)) + 12f;
            }
            if (_questVisit && !Guide.QuestsStep(App.State, App.Level) && _guideCoach != null && _guideCoach.Id == "guide_quests")
            {
                _guideCoach.Done(); _guideCoach = null;
            }
            _gem.transform.parent.gameObject.SetActive(open > 0);
            _gem.text = open.ToString();
            // sandık altta durur: kısa ekranda (iPad, tablet) görevler ona değecekse biraz küçülür
            var room = _quests.rect.height - ChestRow(_quests, open) - 18f;
            if (y - 12f > room && room > 0f)
            {
                var k = Mathf.Max(0.76f, room / (y - 12f));
                rows.localScale = new Vector3(k, k, 1f); rows.sizeDelta = new Vector2(_oyContentW / k, 0f);
            }
        }

        private void OpenChest()
        {
            Activity.EnsureQuests(App.State, App.Data, App.Levels, App.LocalNow);      // pencere gece yarısını geçtiyse dünün sandığı bugün açılmaz
            if (!Logic.Meta.DailyChest.Ready(App.State.DailyQuests)) { Fill(); return; }
            var level = App.Levels.Level(App.State.Xp);
            var prize = Logic.Meta.DailyChest.Open(App.State.DailyQuests, App.Data, App.State.Inventory, level, App.State.ChildId ?? "");
            App.Save();
            var item = prize != null ? App.Data.Item(prize.ItemId) : null;
            PlayChest(item != null ? Ui.Icon(item.Id) : null, () =>
            {
                Audio.Sfx.Play(Audio.SfxKind.Success);
                if (item != null) Toast.Post(App.Overlay.transform, Th, T(prize.Quantity > 1 ? "chest.got_n" : "chest.got", item.Name, prize.Quantity));
            });
            Fill();
        }

        // ---- Zor görevde 2× XP teklifi (Y2) ----
        private void BoostOffer(ChildTask task)
        {
            TaskBoosts.MarkOffered(App.State.Boosts, App.LocalNow);
            App.Save();
            RectTransform root = null;
            var closed = false;   // iki düğmeye aynı karede dokunulursa yalnız ilki sayılır
            void Later() { if (closed) return; closed = true; if (root != null) Destroy(root.gameObject); _ = App.Goals?.RecordBoostAsync(task.Key, false); AskDeclineReason(task); }
            root = Modal(620f, out var box, true, Later);
            var badge = Ui.Rect(box, "Badge", new Vector2(0.5f, 0.76f), new Vector2(220f, 160f));
            Ui.Panel(badge, Theme.Hex("#FFC93C"), 70f);
            Ui.Label(badge, "2×", Th.Font(96), Theme.Hex("#7A3B00"), new Vector2(0.5f, 0.5f), new Vector2(220f, 160f), FontStyle.Bold);
            Hover.On(badge, 5f, 0.1f);
            Ui.Label(box, T("boost.text"), Th.Font(40), Th.Text, new Vector2(0.5f, 0.48f), new Vector2(860f, 160f), FontStyle.Bold);
            Ui.Button(box, Th, T("boost.try"), new Vector2(0.3f, 0.17f), new Vector2(400f, 124f), () =>
            {
                if (closed) return;
                closed = true;
                Destroy(root.gameObject);
                var t = App.State.Tasks.Find(task.Key);
                if (t == null || App.State.Tasks.Mark(t.Key, ChildTaskStatus.Assigned, App.LocalNow, App.UtcNow) != ChangeResult.Ok) { Fill(); return; }   // görev bu arada değişti
                t.Boosted = true;
                _ = App.Goals?.RecordBoostAsync(task.Key, true);
                Audio.Sfx.Play(Audio.SfxKind.Sparkle);
                App.Save();
                Fill();
                _ = App.SyncNow();
            }, true, default, 44, false, Candy.Green);
            Ui.Button(box, Th, T("boost.later"), new Vector2(0.73f, 0.17f), new Vector2(360f, 124f), Later, false, default, 40, false);
        }

        private void Mark(ChildTask task, ChildTaskStatus to)
        {
            // rutinin son adımı mı: işaretlemeden önce sorulur (kutlama; ek coin yok)
            var finishes = to == ChildTaskStatus.ChildDone && Routines.FinishesWith(TodayTasks(), task, App.LocalNow);
            var r = App.State.Tasks.Mark(task.Key, to, App.LocalNow, App.UtcNow);
            if (r != ChangeResult.Ok) { Fill(); return; }
            if (to == ChildTaskStatus.ChildDone || to == ChildTaskStatus.DeclinedByChild)   // "Geri al" ikisi de değil
                App.Telemetry.Track(to == ChildTaskStatus.ChildDone ? "task.done" : "task.cant",
                new Dictionary<string, object> { ["routine"] = !string.IsNullOrEmpty(task.RoutineId) });
            if (to == ChildTaskStatus.ChildDone)
            {
                // "Yaptım" hem ilk gün ipucunu hem penceredeki "Yaptım" tanıtımını tamamlar
                if (Onboarding.Pending(App.State, Onboarding.Mark)) Onboarding.Done(App.State, Onboarding.Mark);
                if (Onboarding.Pending(App.State, Onboarding.TasksDone)) Onboarding.Done(App.State, Onboarding.TasksDone);
            }
            var ask = to == ChildTaskStatus.ChildDone && Logic.App.ChildPush.TaskDone(App.State.Push) && App.PushOfferDue;
            App.Save();
            Fill();
            if (finishes)
            {
                Audio.Sfx.Play(Audio.SfxKind.Success);
                var title = string.IsNullOrWhiteSpace(task.RoutineTitle) ? T("routine.default") : task.RoutineTitle.Trim();
                Toast.Cheer(App.Overlay.transform, Th, T("routine.done_toast", title), true);
            }
            else if (to == ChildTaskStatus.ChildDone) Spark(task);
            if (to == ChildTaskStatus.ChildDone) AdvanceIfOn(Onboarding.TasksDone, Onboarding.Mark);
            if (ask) StartCoroutine(AskPush());
            _ = App.SyncNow();
            if (to != ChildTaskStatus.DeclinedByChild) return;
            // "Yapamam": zor görevde önce 2× teklifi (kabul ederse görev yeniden açılır, neden sorulmaz); yoksa / "Şimdi değil"de kısa neden sorusu
            if (TaskBoosts.ShouldOffer(App.State.Boosts, App.State.Tasks.Find(task.Key), App.LocalNow)) BoostOffer(task);
            else AskDeclineReason(task);
        }

        private bool _askPush;

        /// <summary>
        /// "Şimdi değil" diyen çocuğa ikinci ve son bildirim sorusu (kullanıcı kararı 26 Aralık 2026): ilk "Yaptım"dan hemen sonra, sevinç yazısı
        /// ve sesi bitince. Sıradaki ipucu soruyu bekler. Çocuk pencereyi hemen kapatırsa soru adada, ilk sakin anda çıkar (MapScreen.Push).
        /// </summary>
        private System.Collections.IEnumerator AskPush()
        {
            if (_askPush) yield break;
            _askPush = true;
            for (var calm = 0f; calm < 0.5f;)
            {
                yield return null;
                if (App == null || App.State == null || !App.PushOfferDue) { _askPush = false; yield break; }
                var busy = Toast.Busy || Audio.Voice.Speaking || _coach != null || StageView.Hidden || ChestMoment.AnyMoment || LevelUpCelebration.Showing || Root.Find("Modal") != null;
                calm = busy ? 0f : calm + StageView.Step;
            }
            ChildPushAsk(() => { if (this != null) _askPush = false; });
        }

        /// <summary>
        /// "Yaptım" anında küçük kıvılcım (yeni hikâye): işin becerisine bağlı adalı sevinir, taş ısınır; ışıldaması ailenin onayıyla.
        /// Ödül sözü değil, haber: taş, inci ve yıldız yalnız onayda gelir. Adalıyla henüz tanışılmadıysa genel cümle.
        /// </summary>
        private void Spark(ChildTask task)
        {
            var skill = SkillCatalog.Map(task.Skill);
            var job = App.Data.Story?.Scenes.FirstOrDefault(s => s.Job == skill && skill != null);
            var met = job != null && (string.IsNullOrEmpty(job.After) || App.State.Story.Seen.Contains(job.After));
            Toast.Cheer(App.Overlay.transform, Th, T(met ? "spark." + skill : "spark.any"));
        }

        // ---- "Yapamam" nedeni (ortak rapor.md Karar 12; kullanıcı 2 Aralık 2026: "şimdi başla") ----
        // Tek dokunuş, geçilebilir: Zordu · Vaktim yoktu · İstemedim · Başka. Puan, ceza ya da suçluluk dili yok; geçilirse neden boş kalır.
        // Seçim önce kayda (TaskBoard.Reasons), sunucuya durumdan SONRA gider (SyncCoordinator 1b → child_set_decline_reason).
        private static readonly (string Reason, string Key, string Color)[] DeclineChoices =
        {
            (DeclineReasons.Hard, "decline.hard", "#5B8DEF"), (DeclineReasons.NoTime, "decline.no_time", "#F2A33A"),
            (DeclineReasons.DidNotWant, "decline.did_not_want", "#9B7BE0"), (DeclineReasons.Other, "decline.other", "#4FB8A8"),
        };

        private void AskDeclineReason(ChildTask task)
        {
            var t = App.State.Tasks.Find(task.Key);
            if (t == null || t.Status != ChildTaskStatus.DeclinedByChild) return;
            RectTransform root = null;
            var say = T("decline.ask");
            var closed = false;
            void Close() { closed = true; Audio.Voice.StopIf(say); if (root != null) Destroy(root.gameObject); }
            root = Modal(660f, out var box, true, Close);   // dışarı dokunuş = geç
            ModalTitle(box, T("decline.title"));
            ModalClose(box, Close);
            Ui.FitDown(Ui.Label(box, T("decline.sub"), Th.Font(34), Th.SubtleText, new Vector2(0.5f, 0.79f), new Vector2(880f, 148f), FontStyle.Bold));
            for (var i = 0; i < DeclineChoices.Length; i++)
            {
                var c = DeclineChoices[i];
                var pos = new Vector2(i % 2 == 0 ? 0.27f : 0.73f, i < 2 ? 0.58f : 0.37f);
                Ui.Button(box, Th, T(c.Key), pos, new Vector2(400f, 116f), () =>
                {
                    if (closed) return;
                    Close();
                    if (!App.State.Tasks.SetDeclineReason(task.Key, c.Reason)) return;
                    App.Save();
                    Audio.Sfx.Play(Audio.SfxKind.Tap);
                    Toast.Post(App.Overlay.transform, Th, T("decline.thanks"));
                    _ = App.SyncNow();
                }, true, default, 40, false, Theme.Hex(c.Color));
            }
            Ui.Button(box, Th, T("decline.skip"), new Vector2(0.5f, 0.13f), new Vector2(300f, 96f), Close, false, default, 36, false);
            Audio.Voice.Say(say);
        }

        // ------------------------------------------------------------------ bilgilendirme eli (ilk açılış)

        private sealed class IntroStep
        {
            public string Id, Caption;
            public Func<RectTransform> Target;
            public bool Keep;   // iş yapılınca biter (taş yerleştir, Yaptım'a bas); burada yalnız gösterilir
        }

        private readonly List<IntroStep> _intro = new List<IntroStep>();
        // ------------------------------------------------------------------ hoş geldin görevi (rehberin hediye adımı)
        public const string WelcomeId = "welcome";
        private RectTransform _welcomeBtn;
        private Coach _guideCoach;
        private bool _welcomeBusy, _welcomeVisit;
        private float _welcomeT;

        /// <summary>Tanıtım eli bitince el hoş geldin kartının "Yaptım"ını gösterir; taş alınınca çarpıyı (sıradaki iş adada).</summary>
        private void UpdateWelcomeGuide()
        {
            if (App == null || (_welcomeT -= Time.unscaledDeltaTime) > 0f) return;
            _welcomeT = 0.3f;
            if (Guide.WelcomeTaskOpen(App.State, App.Level)) _welcomeVisit = true;
            if (!_welcomeVisit || _welcomeBusy || Root.Find("Modal") != null) return;
            if (_introAt >= 0 && _introAt < _intro.Count) return;   // önce pencerenin kendi tanıtımı
            if (!Guide.WelcomeTaskOpen(App.State, App.Level)) { GuideToClose(ref _guideCoach, id => id == "gift"); return; }
            if (_welcomeBtn == null || (_guideCoach != null && _guideCoach.Id == "guide_welcome")) return;
            if (_guideCoach != null) _guideCoach.Done();
            var say = T("welcome_task.tip");
            _guideCoach = Coach.Show(Root, "guide_welcome", say, TipGesture.Tap, () => Live(_welcomeBtn), null, 99, Guide.Label(App.State), null, say);   // liste yenilenince düğme de yenilenir
            Spotlight.For(_guideCoach, () => Live(_welcomeBtn), 120f);   // GB21-8
        }

        // ------------------------------------------------------------------ K1 A: rehberin oyun görevi adımı
        private RectTransform _firstClaim;   // ilk hazır görevin "Al"ı
        private bool _questVisit;
        private float _questT;

        /// <summary>
        /// Rehber görev adımındaysa (K1 A) el biten görevin "Al"ını gösterir; ödül alınınca çarpıyı (sıradaki iş, dükkân, adada).
        /// Ev Görevleri bu adımda soluk (iki şey karışmasın).
        /// </summary>
        private void UpdateQuestGuide()
        {
            if (App == null || (_questT -= Time.unscaledDeltaTime) > 0f) return;
            _questT = 0.3f;
            var on = Guide.QuestsStep(App.State, App.Level);
            if (on) _questVisit = true;
            DimHome(on);
            if (!_questVisit || Root.Find("Modal") != null) return;
            if (_introAt >= 0 && _introAt < _intro.Count) return;
            if (!on) { GuideToClose(ref _guideCoach, id => id == "quests"); return; }
            if (_firstClaim == null || (_guideCoach != null && _guideCoach.Id == "guide_quests")) return;
            if (_guideCoach != null) _guideCoach.Done();
            var g = Guide.Get("quests");
            var say = T("guide.quests_claim");
            _guideCoach = Coach.Show(Root, "guide_quests", say + "  " + T("guide.reward", g.Xp), TipGesture.Tap, () => Live(_firstClaim), null, 99, Guide.Label(App.State), null, say);
            Spotlight.For(_guideCoach, () => Live(_firstClaim), 110f);   // GB21-8
        }

        private CanvasGroup _homeDim;

        /// <summary>Ev Görevleri bölümünü soluklaştır (K1 A: rehber oyun görevini anlatırken).</summary>
        private void DimHome(bool dim)
        {
            if (_homeDim == null && !dim) return;
            if (_homeDim == null)
            {
                var ev = _listArea != null ? _listArea.parent?.parent?.parent : null;   // In → Section → Home
                if (ev == null) return;
                _homeDim = ev.gameObject.GetComponent<CanvasGroup>() ?? ev.gameObject.AddComponent<CanvasGroup>();
            }
            _homeDim.alpha = Mathf.MoveTowards(_homeDim.alpha, dim ? 0.4f : 1f, 0.3f);
            _homeDim.interactable = _homeDim.blocksRaycasts = !dim;
        }

        /// <summary>Hoş geldin görevi yapıldı: taş kazanma gösterisi + bilgi kartı, sonra hediye taş (yalnız adada geçer).</summary>
        private void WelcomeDone()
        {
            if (_welcomeBusy) return;
            _welcomeBusy = true;
            if (_guideCoach != null) { _guideCoach.Done(); _guideCoach = null; }
            if (Logic.Island.SunStoneBook.GiveGift(App.State.SunStones)) App.Save();
            StartCoroutine(WelcomeRoutine());
        }

        private System.Collections.IEnumerator WelcomeRoutine()
        {
            yield return StoneReveal();
            yield return new WaitForSeconds(0.4f);
            GiftCard(() =>
            {
                App.RecordActivity("gift_stone");   // rehber: sıradaki adım kulübe yerindeki sis
                _welcomeBusy = false;
                Fill();
            });
        }

        private int _introAt = -1;
        private float _introT;
        private Coach _coach;
        private Vector2 _aim;

        /// <summary>
        /// Pencere kalabalık görünmesin (kullanıcı, 24 Ekim 2026): ilk açılışta el sırayla gösterir. Bir adım dokununca ya da el iki tur
        /// gösterip cümle okunacak kadar bekleyince biter, sonraki gelir. Ardından yerleştirilecek taş varsa "Adaya götür".
        /// İlk gün "Yaptım" ipucu (Mark) penceredeki "Yaptım" adımıyla birleşir: aynı açılışta ikisi birden çıkmaz.
        /// </summary>
        private void QueueIntro()
        {
            _intro.Clear();
            var st = App.State;
            var day = FirstDay.Current(st, App.LocalNow, App.UtcNow);
            if (Guide.QuestsStep(st, App.Level))   // K1 A: yalnız oyun görevleri anlatılır; Ev Görevleri tanıtımı panoya gelince
            {
                if (Onboarding.Pending(st, Onboarding.TasksGame)) AddStep(0, Onboarding.TasksGame, T("tip.tasks_game"), () => _oyTitle, false);
                _introAt = _intro.Count > 0 ? 0 : -1;
                _introT = -0.7f;
                return;
            }
            if (Onboarding.Pending(st, Onboarding.TasksHome)) AddStep(_intro.Count, Onboarding.TasksHome, T("tip.tasks_home"), () => _evTitle, false);
            // Hoş geldin görevi açıkken el yalnız onu gösterir (UpdateWelcomeGuide); ailenin görevine "Yaptım" ipucu karışmaz.
            var welcome = Guide.WelcomeTaskOpen(st, App.Level);
            if (_firstDone != null && !welcome)
            {
                if (Onboarding.Pending(st, Onboarding.TasksDone)) AddStep(_intro.Count, Onboarding.TasksDone, T("tip.tasks_done"), () => _firstDone, false);
                else if (day == FirstDayStep.Mark && Onboarding.Pending(st, Onboarding.Mark)) AddStep(_intro.Count, Onboarding.Mark, T("tip.mark"), () => _firstDone, true);
            }
            if (Onboarding.Pending(st, Onboarding.TasksGame)) AddStep(_intro.Count, Onboarding.TasksGame, T("tip.tasks_game"), () => _oyTitle, false);
            var next = App.Data.SunBook.Next(st.SunStones);
            if (_goBtn != null && next != null && Onboarding.Pending(st, Onboarding.Stone))
                AddStep(_intro.Count, Onboarding.Stone, T("tip.stone_go", next.Name), () => _goBtn, true);
            _introAt = _intro.Count > 0 ? 0 : -1;
            _introT = -0.7f;   // pencere büyüyerek açılırken bekle
        }

        private void AddStep(int at, string id, string caption, Func<RectTransform> target, bool keep) =>
            _intro.Insert(at, new IntroStep { Id = id, Caption = caption, Target = target, Keep = keep });

        /// <summary>Görevler eşitlemeyle sonradan geldiyse "Yaptım" adımı sıradakine eklenir.</summary>
        private void UpdateIntro()
        {
            if (_introAt < 0 || _firstDone == null || !Onboarding.Pending(App.State, Onboarding.TasksDone)) return;
            if (Guide.WelcomeTaskOpen(App.State, App.Level) || Guide.QuestsStep(App.State, App.Level)) return;
            if (_intro.Any(s => s.Id == Onboarding.TasksDone || s.Id == Onboarding.Mark)) return;
            AddStep(Mathf.Min(_introAt + 1, _intro.Count), Onboarding.TasksDone, T("tip.tasks_done"), () => _firstDone, false);
        }

        private void Update()
        {
            UpdateWelcomeGuide();
            UpdateQuestGuide();
            if (_introAt < 0 || _introAt >= _intro.Count || App == null) return;
            if (Root.Find("Modal") != null) return;   // ebeveyn sorusu, 2× teklifi açıkken bekle
            _introT += Time.unscaledDeltaTime;
            if (_introT < 0f) return;
            var s = _intro[_introAt];
            if (_coach == null)
            {
                if (_askPush) return;   // önce bildirim sorusu, sonra sıradaki ipucu
                var rt = s.Target();
                if (rt == null) { NextStep(false); return; }   // gösterilemedi: sonraki açılışta yeniden denenir
                _aim = Center(rt);
                var label = _intro.Count > 1 ? (_introAt + 1) + "/" + _intro.Count : null;
                _coach = Coach.Show(Root, s.Id, s.Caption, TipGesture.Tap, () => Aim(s), null, 2, label);
                Spotlight.For(_coach, () => Aim(s), 150f);   // GB21-8
                _introT = 0f;
                return;
            }
            var tapped = _introT > 0.8f && (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began));
            if (tapped || s.Target() == null || _introT > 5.4f) NextStep();
        }

        private Vector2 Aim(IntroStep s)
        {
            var rt = s.Target();
            if (rt != null) _aim = Center(rt);
            return _aim;
        }

        private Vector2 _live;
        /// <summary>Yenilenen listedeki düğmenin yeri; düğme o an yoksa son görülen yer.</summary>
        private Vector2 Live(RectTransform rt) { if (rt != null) _live = Center(rt); return _live; }

        private static Vector2 Center(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));

        private void NextStep(bool shown = true)
        {
            if (_introAt < 0 || _introAt >= _intro.Count) { _introAt = -1; return; }
            var s = _intro[_introAt];
            if (shown && !s.Keep && Onboarding.Pending(App.State, s.Id)) { Onboarding.Done(App.State, s.Id); App.Save(); }
            if (_coach != null) { _coach.Done(); _coach = null; }
            _introAt++;
            _introT = -0.3f;
            if (_introAt >= _intro.Count) { _introAt = -1; _intro.Clear(); }
        }

        private void AdvanceIfOn(params string[] ids)
        {
            if (_introAt >= 0 && _introAt < _intro.Count && Array.IndexOf(ids, _intro[_introAt].Id) >= 0) NextStep();
        }

        // ------------------------------------------------------------------ deneme ebeveyn paneli (yalnızca sahte sunucu)

        private void OpenDemoPanel()
        {
            var root = Modal(820f, out var box);
            ModalTitle(box, T("demo.title"));
            Ui.Label(box, T("demo.info"), Th.Font(32), Th.SubtleText, new Vector2(0.5f, 0.79f), new Vector2(860f, 110f));
            var pending = Ui.Label(box, T("demo.pending", DemoParent.Pending(App.Backend)), Th.Font(44), Th.Text, new Vector2(0.5f, 0.64f), new Vector2(860f, 70f), FontStyle.Bold);
            Ui.Button(box, Th, T("demo.approve_all"), new Vector2(0.5f, 0.5f), new Vector2(700f, 120f), async () =>
            {
                DemoParent.ApproveAll(App.Backend);
                Destroy(root.gameObject);
                await App.SyncNow();
            });
            Ui.Button(box, Th, T("demo.new_tasks"), new Vector2(0.5f, 0.355f), new Vector2(700f, 100f), async () =>
            {
                DemoParent.EnsureToday(App.Backend, App.LocalNow);
                Destroy(root.gameObject);
                await App.SyncNow();
            }, false, default, 40);
            Ui.Button(box, Th, T("demo.give_rewards"), new Vector2(0.5f, 0.225f), new Vector2(700f, 100f), async () =>
            {
                DemoParent.GiveRewards(App.Backend);
                Destroy(root.gameObject);
                await App.SyncNow();
            }, false, default, 40);
            Ui.Button(box, Th, T("demo.close"), new Vector2(0.5f, 0.09f), new Vector2(400f, 100f), () => Destroy(root.gameObject), false, default, 40);
            pending.name = "Pending";
        }

        private void OnDestroy()
        {
            if (App != null) App.Synced -= OnSynced;
        }
    }
}
