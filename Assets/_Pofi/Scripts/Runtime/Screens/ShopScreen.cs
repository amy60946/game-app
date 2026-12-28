using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Data;
using Pofi.Logic.Shop;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Dükkan (FR-SHOP-1..3): kategori sekmeleri, eşya ızgarası. Kilitli eşya "Seviye N'de açılır!" (havuç etkisi),
    /// pete uymayan gri ve nedenli. Satın alma önce yerelde bekleyen harcama olur, senkronla sunucuya gider.
    /// </summary>
    public sealed partial class ShopScreen : ScreenBase
    {
        /// <summary>Gerçek ödüller sekmesi (Ö7): ebeveynin koyduğu ödüller coin'le istenir, ebeveyn verince coin düşer.</summary>
        private const string RealTab = "real";
        private static readonly string[] Tabs = { ItemCategory.Food, ItemCategory.Cleaning, ItemCategory.Clothes, ItemCategory.Accessory, ItemCategory.Seed, ItemCategory.Home, RealTab };
        private static readonly string[] TabIcons = { "food_apple", "clean_soap", "shirt_stripes", "glasses_round", "seed_carrot", "home_lamp", "ui_gift" };
        private const int PerPage = 10;   // E2a: 5 × 2 ızgara
        private const int RewardsPerPage = 5;   // gerçek ödüller tek sırada (10'luk yay ekrandan taşıyor, düğmelere biniyordu)

        /// <summary>"Ev" sekmesi ev eşyalarıyla birlikte dekorları da gösterir.</summary>
        private static bool InTab(string category, string tab) => category == tab || (tab == ItemCategory.Home && category == ItemCategory.Decor);
        private static string _tab = ItemCategory.Food;   // sayfalar arası hatırlanır

        /// <summary>Dükkân "Gerçek ödüller" sekmesiyle açılsın (adadaki Güneş Taşı sayacı, 1 Aralık listesi Moyo Oyun 6).</summary>
        public static void ShowRewards() => _tab = RealTab;

        private static string _want;

        /// <summary>Dükkân bu eşya seçili açılsın (dolapta fiyatlı eşyaya dokununca; 28 Aralık 2026).</summary>
        public static void ShowItem(ItemDef item)
        {
            foreach (var t in Tabs) if (t != RealTab && InTab(item.Category, t)) { _tab = t; _want = item.Id; return; }
        }

        private RectTransform _shelf;
        private Text _coins;
        private Button[] _tabButtons;
        private SpeechBubble _bubble;
        private int _page, _selected;

        protected override void Build()
        {
            // Sahne (23 Aralık 2026): Kıskaç'ın dükkânının içi; Okti solda, seçilen ürün tezgâhtaki döner tablada, ürün listesi önde parşömende
            var def = App.Data.Pet(App.State.PetId);
            App.Stage.AllowDrag = false; BottomStack.PillX = 0.24f;
            PetCamera(0.2f, 0.08f, 0.60f);
            App.Stage.ShowPet(def, App.Growth, App.State.Inventory.Equipped.Values);
            App.Stage.SetScene(t => { _set = World.ShopSet.Build(t, id => { var it = App.Data.Item(id); return it != null && Shelf.OnSale(it); }); return _set.transform; }, s => World.Nature.Room(s, World.ShopSet.WallZ));

            Candy.Caption(Root, T("shop.title"), 64, new Vector2(0.5f, 1f), new Vector2(600f, 90f), new Vector2(0f, -66f));
            _coins = Candy.Badge(Root, "ui_coin", "", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(CoinRight, -24f), 84f, 250f);
            // "Coin nedir?" (hukuk/50 §8: coin para değildir, satın alınamaz; çocuğa kısa, sesli)
            var info = Candy.Round(Root, Candy.White, null, 72f, new Vector2(1f, 1f), new Vector2(MusicButton.BesideClose - 88f, -66f), CoinInfo);      // müzik düğmesinin solunda: altında kalıyor, dokunulamıyordu (28 Aralık 2026)
            Candy.Caption(info.transform, "i", 48, new Vector2(0.5f, 0.52f), new Vector2(72f, 72f));

            // sekmeler halatla asılı tahtanın üstünde
            var board = Ui.Rect(Root, "Signs", new Vector2(0f, 1f), new Vector2(146f, Tabs.Length * 118f + 34f), new Vector2(96f, -96f - (Tabs.Length - 1) * 59f)); Page.Rail(board);
            _tabButtons = new Button[Tabs.Length];
            if (_tab == RealTab && !RewardsOpen) _tab = ItemCategory.Food;
            // özellik yeni açıldıysa dükkân doğrudan Gerçek ödüller sekmesiyle açılır (tanıtım kartı Fill'den sonra)
            if (RewardsOpen && !App.State.SeenTips.Contains(RewardsIntroFlag) && !Guide.Is(App.State, App.Level, "shop") && _want == null) _tab = RealTab;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var cat = Tabs[i];
                _tabButtons[i] = Candy.Round(Root, Candy.White, TabIcons[i], 108f, new Vector2(0f, 1f), new Vector2(96f, -96f - i * 118f),
                    () => OpenTab(cat));
            }
            _realTabBtn = (RectTransform)_tabButtons[Tabs.Length - 1].transform;
            // Gerçek ödüller birkaç seviye sonra açılır (kullanıcı GB17-13): kilitliyken sekme soluk, dokununca hangi seviyede açılacağı
            if (!RewardsOpen) foreach (var img in _tabButtons[Tabs.Length - 1].GetComponentsInChildren<Image>()) img.color *= new Color(1f, 1f, 1f, 0.45f);
            _shelf = Ui.Fill(Root, "Shelf");
            _bubble = Bubble();
            NavBar(AppPage.Shop);
            App.Synced += OnSynced;
            Fill();
            if (_tab == RealTab) { _ = RefreshRewards(); if (!App.State.SeenTips.Contains(RewardsIntroFlag)) RewardsIntro(); else if (RewardsTourOn) { _rewardStep = 0; RewardsTour(); } }
            _guideVisit = Guide.Is(App.State, App.Level, "shop");
            if (_guideVisit) GuideFirstWear();
            else if (_tab != RealTab && SeedTourOn) SeedTour();   // 1 Aralık listesi, Moyo Oyun 2: bahçe için tohum (2/6)
            else if (_tab != RealTab && RewardsOpen && Hints.On(App.State) && FeatureTours.RewardsPending(App.State, id => App.Levels.IsUnlocked(id, App.Level)))
            {
                // Moyo Oyun 8: el "Gerçek ödüller" sekmesini gösterir
                var say = T("rewards.tour_tab");
                _coach = Coach.Show(Root, "rewards_tour_tab", say, TipGesture.Tap, () => ScreenOf(_realTabBtn), null, 99, null, null, say);
                Spotlight.For(_coach, () => ScreenOf(_realTabBtn), 90f);
            }
            else if (_tab != RealTab && Onboarding.Pending(App.State, Onboarding.Shop))
            {
                _coach = Coach.Show(Root, Onboarding.Shop, T("tip.shop"), TipGesture.Tap, () => ScreenOf(_firstCell));   // ızgaranın ilk ürünü
                Spotlight.For(_coach, () => ScreenOf(_firstCell), 110f);   // GB21-8
            }
        }

        private RectTransform _buyBtn, _firstCell;

        public const string RewardsUnlock = "real_rewards", RewardsIntroFlag = "rewards_intro";
        private bool RewardsOpen => App.Levels.IsUnlocked(RewardsUnlock, App.Level);

        private void OpenTab(string cat)
        {
            if (_paid) return;
            if (cat == RealTab && !RewardsOpen) { _bubble.Say(T("rewards.locked", TurkishSuffix.Locative(App.Levels.UnlockLevel(RewardsUnlock)))); return; }
            _tray = null; _paying = null; _tab = cat; _page = 0; _selected = 0; Fill();
            if (cat != RealTab && _coach != null && (_coach.Id == "rewards_tour_pick" || _coach.Id == "rewards_tour_ask")) { _coach.Done(); _coach = null; }   // başka rafta ödül ipucu kalmaz; sekmeye dönünce yeniden çıkar
            if (cat == ItemCategory.Seed && SeedTourOn) { SeedTour(); return; }
            if (cat != RealTab) return;
            _ = RefreshRewards();
            if (_coach != null && _coach.Id == "rewards_tour_tab") { _coach.Done(); _coach = null; }
            if (!App.State.SeenTips.Contains(RewardsIntroFlag)) RewardsIntro();
            else if (RewardsTourOn) { _rewardStep = 0; RewardsTour(); }
        }

        /// <summary>
        /// Gerçek ödüllerin ilk açılışı (kullanıcı GB17-13): üç adımlı kısa kart (görev → Güneş Taşı → ödül seç → İste), sonra el
        /// ilk ödüle ve İste'ye dokunur. İlk istek gidince "ilk isteğin ailene gitti" (ebeveyne de ilk istek olduğu bildirilir).
        /// </summary>
        private void RewardsIntro()
        {
            if (_coach != null) { _coach.Done(); _coach = null; }      // pencere açıkken arkadaki ipucu susar
            var root = Modal(700f, out var box);
            ModalTitle(box, T("rewards.intro_title"));
            var rows = new[] { ("ui_board", "rewards.intro_1"), ("ui_gift", "rewards.intro_2"), ("ui_sunstone", "rewards.intro_3") };
            InfoSteps(box, rows);
            var say = string.Join(" ", rows.Select(r => T(r.Item2)));
            Audio.Voice.Say(say);
            Ui.Button(box, Th, T("rewards.intro_ok"), new Vector2(0.5f, 0.145f), new Vector2(420f, 112f), () =>
            {
                Audio.Voice.StopIf(say);
                Destroy(root.gameObject);
                App.State.SeenTips.Add(RewardsIntroFlag); App.Save();
                _rewardStep = 0;
                RewardsTour();
            });
        }
        // ---- Gerçek ödüller el rehberi (Moyo Oyun 8, kullanıcı 30 Kasım 2026; Logic.App.FeatureTours) ----
        // 1) el bir ödüle ("Bir ödüle dokun"), 2) el "İste"ye (taş yetmiyorsa "Hedefim olsun"a). Biri yapılınca biter.
        private readonly List<RectTransform> _rewardBtns = new List<RectTransform>();
        private RectTransform _askBtn, _realTabBtn;
        private int _rewardStep = -1;   // -1 rehber yok, 0 ödül seç, 1 iste / hedef

        private static Vector2 ScreenOf(RectTransform rt) => rt != null ? RectTransformUtility.WorldToScreenPoint(null, rt.position) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        private bool RewardsTourOn => Hints.On(App.State) && RewardsOpen && App.State.SeenTips.Contains(RewardsIntroFlag)
            && FeatureTours.RewardsPending(App.State, id => App.Levels.IsUnlocked(id, App.Level));

        /// <summary>Rehberin sıradaki eli. Ödül yoksa (aile henüz koymadı) el gösterilmez; kart "henüz ödül yok" der.</summary>
        private void RewardsTour()
        {
            if (_coach != null && _coach.Id.StartsWith("rewards_tour")) { _coach.Done(); _coach = null; }
            if (!RewardsTourOn || _tab != RealTab || _rewardStep < 0 || _coach != null) return;
            var book = App.State.Rewards;
            if (book == null || book.Rewards.Count == 0 || book.Pending != null) return;
            if (_rewardStep == 0 && _rewardBtns.Count > 0)
            {
                var target = _rewardBtns[Mathf.Clamp(_selected, 0, _rewardBtns.Count - 1)];
                var say = T("rewards.tour_pick");
                _coach = Coach.Show(Root, "rewards_tour_pick", say, TipGesture.Tap, () => ScreenOf(target), null, 99, "1/2", null, say);
                Spotlight.For(_coach, () => ScreenOf(target), 150f);
            }
            else if (_rewardStep == 1 && _askBtn != null)
            {
                var enough = book.Spendable >= CurrentReward()?.Cost * _qty;
                var say = T(enough ? "rewards.tour_ask" : "rewards.tour_goal");
                var btn = _askBtn;
                _coach = Coach.Show(Root, "rewards_tour_ask", say, TipGesture.Tap, () => ScreenOf(btn), null, 99, "2/2", null, say);
                Spotlight.For(_coach, () => ScreenOf(btn), 170f);
            }
        }

        private Logic.Rewards.RealReward CurrentReward()
        {
            var list = App.State.Rewards?.Rewards;
            if (list == null || list.Count == 0) return null;
            var i = _page * RewardsPerPage + _selected;
            return i >= 0 && i < list.Count ? list[i] : null;
        }

        // ---- Bahçe rehberinin dükkân adımı (1 Aralık listesi, Moyo Oyun 2; Logic.App.FeatureTours.GardenStep, 2/6) ----
        // el "Tohumlar" sekmesine → en ucuz tohum seçili gelir, el "Al"a → alınınca el çarpıya ("şimdi bahçeye").
        private FeatureTours.GardenStep GardenStepNow() => FeatureTours.GardenNow(App.State, Tours);

        private bool SeedTourOn => Hints.On(App.State) && !_guideVisit && GardenStepNow() == FeatureTours.GardenStep.BuySeed;

        private void SeedTour()
        {
            if (_coach != null && (_coach.Id.StartsWith("garden_") || _coach.Id == Onboarding.Shop)) { _coach.Done(); _coach = null; }
            if (_coach != null) return;
            var label = FeatureTours.GardenLabel(FeatureTours.GardenStep.BuySeed, true);
            if (_tab != ItemCategory.Seed)
            {
                var tabBtn = (RectTransform)_tabButtons[System.Array.IndexOf(Tabs, ItemCategory.Seed)].transform;
                var say = T("garden.tour_tab");
                _coach = Coach.Show(Root, "garden_tab", say, TipGesture.Tap, () => ScreenOf(tabBtn), null, 99, label, null, say);
                Spotlight.For(_coach, () => ScreenOf(tabBtn), 90f);
                return;
            }
            // en ucuz alınabilir tohum seçili gelir (yoksa en ucuzu: "Al" inci yetmediğini kendisi söyler)
            var views = Views();
            var idx = views.FindIndex(v => v.State == BuyCheck.Ok);
            if (idx < 0) idx = views.FindIndex(v => v.State != BuyCheck.LevelLocked);
            if (idx < 0) return;
            _page = idx / PerPage; _selected = idx % PerPage;
            Fill();
            var buy = T("garden.tour_buy");
            _coach = Coach.Show(Root, "garden_buy", buy, TipGesture.Tap, () => ScreenOf(_buyBtn), null, 99, label, null, buy);
            Spotlight.For(_coach, () => ScreenOf(_buyBtn), 140f);
        }

        /// <summary>Tohum alındı: el çarpıya, adada oklar bahçeye (3/6).</summary>
        private void SeedTourBought()
        {
            if (_coach != null && _coach.Id.StartsWith("garden_")) { _coach.Done(); _coach = null; }
            if (!Hints.On(App.State) || GardenStepNow() != FeatureTours.GardenStep.Plant || CloseRect == null || _coach != null) return;
            var say = T("garden.tour_close");
            var rt = CloseRect;
            _coach = Coach.Show(Root, "garden_close", say, TipGesture.Tap, () => ScreenOf(rt), null, 99, FeatureTours.GardenLabel(FeatureTours.GardenStep.Plant, false), null, say);
            Spotlight.For(_coach, () => ScreenOf(rt), 110f);
        }

        private void RewardsTourDone()
        {
            _rewardStep = -1;
            if (_coach != null && _coach.Id.StartsWith("rewards_tour")) { _coach.Done(); _coach = null; }
            FeatureTours.Mark(App.State, FeatureTours.RewardsDone);
            App.Save();
        }

        /// <summary>
        /// Rehberin dükkân adımı (kullanıcı GB17-4): hoş geldin coin'ine yeten ilk aksesuar seçili gelir, Okti'de denenir; el "Al"
        /// düğmesine dokunur. Alınca takılır (giydir adımı da biter) ve dükkânı kullanma alışkanlığı başlar.
        /// </summary>
        private void GuideFirstWear()
        {
            var item = Guide.FirstWear(App.Data, App.State.Wallet.Available);
            if (item == null) return;
            ShopTipDone();
            _tab = Tabs.Contains(item.Category) ? item.Category : ItemCategory.Accessory;
            var views = Views();
            var idx = views.FindIndex(v => v.Item.Id == item.Id);
            if (idx < 0) return;
            _page = idx / PerPage; _selected = idx % PerPage;
            Fill();
            var say = T("guide.shop_pick", item.Name);
            _coach = Coach.Show(Root, "guide_shop", say, TipGesture.Tap, () => _buyBtn != null ? RectTransformUtility.WorldToScreenPoint(null, _buyBtn.position) : new Vector2(Screen.width * 0.7f, Screen.height * 0.2f),
                null, 99, Guide.Label(App.State), null, say);
            Spotlight.For(_coach, () => _buyBtn != null ? RectTransformUtility.WorldToScreenPoint(null, _buyBtn.position) : new Vector2(Screen.width * 0.7f, Screen.height * 0.2f), 140f);   // GB21-8
        }

        private Coach _coach;
        private float _guideT;
        private bool _guideVisit;   // bu ziyaret rehberin dükkân adımıyla başladı

        private float _shelfWidth;
        private static readonly System.Globalization.CultureInfo Turkish = new System.Globalization.CultureInfo("tr-TR");

        private void Update()
        {
            if (_shelf != null && !Mathf.Approximately(_shelfWidth, Ui.CanvasWidth(_shelf))) { if (_tray != null) DrawPay(-1); else Fill(); }
            if ((_guideT -= Time.deltaTime) > 0f) return;
            _guideT = 0.5f;
            // aksesuar alındı: sıradaki iş adada (Okti'ye dokun → Giydir ya da Kıskaç) — el çarpıyı gösterir
            if (_guideVisit && !Guide.Is(App.State, App.Level, "shop")) GuideToClose(ref _coach, id => id == "shop");
        }

        private void ShopTipDone()
        {
            if (!Onboarding.Pending(App.State, Onboarding.Shop)) return;
            Onboarding.Done(App.State, Onboarding.Shop); App.Save();
            if (_coach != null) { _coach.Done(); _coach = null; }
        }

        private void OnSynced(Logic.State.SyncReport r)
        {
            if (this == null || _tray != null) return;   // ödeme sürerken liste yenilenmez
            Fill();
        }

        private System.Collections.Generic.List<ShopView> Views()
        {
            var pet = App.Data.Pet(App.State.PetId);
            return App.Data.Items.Where(i => InTab(i.Category, _tab) && Shelf.OnSale(i)).OrderBy(i => i.Level).ThenBy(i => i.Price)
                .Select(i => ShopRules.View(i, App.Level, App.State.Wallet, App.State.Inventory, pet)).ToList();
        }

        private void Fill()
        {
            _coins.text = App.State.Wallet.Available.ToString();
            for (var i = 0; i < Tabs.Length; i++)
                _tabButtons[i].targetGraphic.color = Tabs[i] == _tab ? Candy.Orange : Candy.White;
            _shelfWidth = Ui.CanvasWidth(_shelf);
            Ui.Clear(_shelf);
            if (_tab == RealTab) { FillRewards(); return; }
            var views = Views();
            var pages = Mathf.Max(1, (views.Count + PerPage - 1) / PerPage);
            if (_want != null) { var at = views.FindIndex(v => v.Item.Id == _want); _want = null; if (at >= 0) { _page = at / PerPage; _selected = at % PerPage; } }
            _page = Mathf.Clamp(_page, 0, pages - 1);
            var start = _page * PerPage;
            var count = Mathf.Min(PerPage, views.Count - start);
            if (count <= 0) { Preview(null); return; }
            _selected = Mathf.Clamp(_selected, 0, count - 1);

            // E2a tezgâh baloncuğu: krem kart içinde 5 × 2 ızgara; her üründe küçük fiyat etiketi. Seç → tek yeşil "Al"
            const float tile = 136f, gap = 14f;
            var cols = Mathf.Min(5, count); var rows = Mathf.CeilToInt(count / (float)cols);
            var w = cols * tile + (cols - 1) * gap + 48f; var down = gap + 16f; var h = rows * tile + (rows - 1) * down + 48f + 20f;      // satır arası geniş: fiyat etiketi alttaki fişe değmesin
            // dar ekranda (iPad 4:3) kart ve "Al" birlikte küçülür: "Al" sağ kenardan taşıyordu, sola kaysa Okti'ye binerdi (tasarım turu 24 Ekim 2026)
            var sw = _shelfWidth;
            var fit = Ui.FitScale(w * 0.5f + 190f + 150f, sw - 64f - 0.58f * sw);   // 64: hap gölgesi + kenar payı (iPad'de kenara 4 px kalıyordu)
            var card = Ui.Rect(_shelf, "Counter", new Vector2(0.58f, 0f), new Vector2(w, h), new Vector2(0f, 60f + h * 0.5f * fit));
            card.localScale = new Vector3(fit, fit, 1f);
            InfoBar.Paper(card.gameObject.AddComponent<Image>());
            for (var k = 0; k < count; k++)
            {
                var v = views[start + k];
                var sel = k == _selected;
                var c = k % cols; var r = k / cols;
                var pos = new Vector2(-w * 0.5f + 24f + c * (tile + gap) + tile * 0.5f, h * 0.5f - 24f - r * (tile + down) - tile * 0.5f);
                var idx = k;
                var cell = Ui.Rect(card, "Item " + v.Item.Id, new Vector2(0.5f, 0.5f), new Vector2(tile, tile), pos);
                if (k == 0) _firstCell = cell;
                // ahşap kenarlı kâğıt fiş; seçili olan bal rengi ve biraz iri
                var bg = Ui.Panel(cell, sel ? new Color(0.90f, 0.58f, 0.14f) : new Color(0.72f, 0.51f, 0.29f), 30f);
                Ui.Panel(Ui.Rect(cell, "Face", new Vector2(0.5f, 0.5f), new Vector2(tile - 9f, tile - 9f), new Vector2(0f, 1f)), sel ? new Color(1f, 0.91f, 0.62f) : new Color(0.995f, 0.965f, 0.875f), 26f).raycastTarget = false;
                if (sel) cell.localScale = Vector3.one * 1.06f;
                Ui.IconImage(cell, v.Item.Id, new Vector2(0.5f, 0.6f), 96f);
                var dim = v.State == BuyCheck.LevelLocked || v.State == BuyCheck.DoesNotFitPet;
                if (dim) foreach (var img in cell.GetComponentsInChildren<Image>()) img.color *= new Color(1f, 1f, 1f, 0.5f);
                // küçük fiyat / durum etiketi
                var tag = v.State == BuyCheck.LevelLocked ? T("shop.level_short", v.LockedUntilLevel)
                    : v.State == BuyCheck.AlreadyOwned ? T("shop.owned") : v.Item.Price.ToString();
                Candy.Badge(cell, v.State == BuyCheck.AlreadyOwned || v.State == BuyCheck.LevelLocked ? "ui_star" : "ui_coin", tag,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), 44f, 118f);
                if (v.Item.IsConsumable && App.State.Inventory.CountOf(v.Item.Id) > 0)
                    Candy.Count(cell).text = App.State.Inventory.CountOf(v.Item.Id).ToString();
                // dokun: seç · Okti'nin üstüne sürükle: almaya başla
                foreach (var g in cell.GetComponentsInChildren<Graphic>()) if (g != bg) g.raycastTarget = false;
                var drag = cell.gameObject.AddComponent<DragItem>(); drag.IconId = v.Item.Id; drag.Layer = Root;
                drag.Tapped = () => { Audio.Sfx.Play(Audio.SfxKind.Tap); _selected = idx; ShopTipDone(); Fill(); };
                drag.Dropped = p => { if (!App.Stage.PetHit(p)) return false; _selected = idx; ShopTipDone(); Fill(); OnTap(v); return true; };
                cell.gameObject.AddComponent<PressBounce>();
                LongPressInfo.Add(cell.gameObject, v.Item.Name);
            }
            if (pages > 1)
            {
                Candy.Pill(card, Candy.White, "<", new Vector2(0f, 0.5f), new Vector2(84f, 84f), new Vector2(-50f, 0f), () => { _page = (_page + pages - 1) % pages; _selected = 0; Fill(); }, null, 44);
                Candy.Pill(card, Candy.White, ">", new Vector2(1f, 0.5f), new Vector2(84f, 84f), new Vector2(50f, 0f), () => { _page = (_page + 1) % pages; _selected = 0; Fill(); }, null, 44);
            }

            // seçilen ürünün adı kartın üstünde; tek yeşil "Al" kartın sağında (alınamıyorsa soluk)
            var cur = views[start + _selected];
            var under = 0f;      // ad tezgâhtaki ürünün altında (kartın ortasında Kıskaç'ın üstüne düşüyordu, 27 Aralık 2026)
            if (_set != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(card, App.Stage.Camera.WorldToScreenPoint(_set.transform.TransformPoint(World.ShopSet.Plate)), null, out var plate)) under = Mathf.Clamp(plate.x, -w * 0.5f + 170f, w * 0.5f - 170f);
            Candy.Caption(card, cur.Item.Name, 44, new Vector2(0.5f, 1f), new Vector2(520f, 64f), new Vector2(under, 40f));
            if (_buyFor != cur.Item.Id) { _buyFor = cur.Item.Id; _buyQty = 1; }
            var most = cur.State == BuyCheck.Ok ? ShopRules.MaxQuantity(cur.Item, App.State.Wallet) : 1;
            cur.Qty = _buyQty = Mathf.Clamp(_buyQty, 1, most);
            var label = cur.State == BuyCheck.AlreadyOwned ? T("shop.owned") : T("shop.buy", cur.Total);
            var buy = Candy.Pill(card, Candy.Green, label, new Vector2(1f, 0f), new Vector2(300f, 116f), new Vector2(190f, 58f), () => OnTap(cur), "ui_coin", 46);
            _buyBtn = (RectTransform)buy.transform;
            if (cur.State != BuyCheck.Ok) buy.targetGraphic.color = new Color(0.72f, 0.72f, 0.72f, 0.9f);
            if (cur.Item.IsConsumable && cur.State == BuyCheck.Ok) QtyPicker(card, cur, most, buy, pages > 1 ? 276f : 184f);
            Preview(cur);
        }

        private int _buyQty = 1; private string _buyFor;

        /// <summary>
        /// Kaç tane alınacak (26 Aralık 2026): "Al"ın üstünde − adet +. Al düğmesindeki toplam hemen değişir; basılı tutunca hızlı sayar. Raf yeniden
        /// kurulmaz (basılı duran düğme yok olmasın), yalnız yazılar değişir. Üst sınır eldeki incidir: yetmeyen adet seçilemez.
        /// </summary>
        private void QtyPicker(RectTransform card, ShopView cur, int most, Button buy, float y)
        {
            var total = buy.transform.Find("Label")?.GetComponent<Text>();
            var plate = Ui.Rect(card, "Qty", new Vector2(1f, 0f), new Vector2(300f, 96f), new Vector2(190f, y));
            Ui.Panel(Ui.Rect(plate, "Well", new Vector2(0.5f, 0.5f), new Vector2(124f, 78f)), new Color(1f, 0.965f, 0.875f, 0.96f), 34f).raycastTarget = false;
            var n = Ui.Label(plate, cur.Qty.ToString(), 52, InfoBar.Ink, new Vector2(0.5f, 0.5f), new Vector2(130f, 76f), FontStyle.Bold);
            Button less = null, more = null;
            void Paint()
            {
                n.text = cur.Qty.ToString(); if (total != null) total.text = T("shop.buy", cur.Total);
                less.targetGraphic.color = cur.Qty > 1 ? Candy.White : new Color(0.80f, 0.78f, 0.74f, 1f);
                more.targetGraphic.color = cur.Qty < most ? Candy.White : new Color(0.80f, 0.78f, 0.74f, 1f);
            }
            bool Step(int d)
            {
                var q = Mathf.Clamp(cur.Qty + d, 1, most); if (q == cur.Qty) return false;
                cur.Qty = _buyQty = q; Paint(); Bump.Play(n.rectTransform, 0.35f); ShopTipDone(); return true;
            }
            less = Candy.Pill(plate, Candy.White, "−", new Vector2(0f, 0.5f), new Vector2(92f, 92f), new Vector2(46f, 0f), null, null, 58);
            more = Candy.Pill(plate, Candy.White, "+", new Vector2(1f, 0.5f), new Vector2(92f, 92f), new Vector2(-46f, 0f), null, null, 58);
            HoldStep.Add(less.gameObject, () => Step(-1)); HoldStep.Add(more.gameObject, () => Step(1));
            Paint();
        }

        /// <summary>Giyilebilir eşya seçilince pette önizleme (henüz alınmadıysa da).</summary>
        private void Preview(ShopView v)
        {
            var eq = App.State.Inventory.Equipped;
            _set?.Show(v?.Item.Id);
            if (v == null || !v.Item.IsWearable || v.State == BuyCheck.DoesNotFitPet) { App.Stage.SetCosmetics(eq.Values); return; }
            var tryOn = eq.Where(kv => kv.Key != v.Item.Slot).Select(kv => kv.Value).Append(v.Item.Id).ToList();
            App.Stage.SetCosmetics(tryOn);
        }

        private void OnTap(ShopView v)
        {
            switch (v.State)
            {
                case BuyCheck.LevelLocked: _bubble.Say(T("shop.locked", TurkishSuffix.Locative(v.LockedUntilLevel))); return;
                case BuyCheck.AlreadyOwned: _bubble.Say(v.Item.IsWearable ? T("shop.tap_pet_to_wear") : T("shop.already_owned")); return;
                case BuyCheck.DoesNotFitPet: _bubble.Say(T(v.Fit.ReasonKey, TurkishSuffix.Genitive(App.State.PetName))); return;
                case BuyCheck.NotEnoughCoins: NotEnough(); return;
            }
            StartPay(v);
        }

        /// <summary>İnciler tamam: eşya alınır, tabladan Okti'ye uçar.</summary>
        private void Purchase(ShopView v)
        {
            var pet = App.Data.Pet(App.State.PetId);
            var r = ShopRules.Buy(v.Item, v.Qty, App.Level, App.State.Wallet, App.State.Inventory, pet, Guid.NewGuid().ToString("N"), App.UtcNow, out _);
            if (r == BuyCheck.Ok)
            {
                App.Save();
                App.Stage.Hop(); _set?.Sold(new Vector3(0f, 0.95f, -0.1f));
                Audio.Sfx.Play(Audio.SfxKind.Coin);
                _bubble.Say(v.Item.IsWearable ? T("shop.bought_wear", v.Item.Name) : v.Qty > 1 ? T("shop.bought_many", v.Qty, v.Item.Name.ToLower(Turkish)) : T("shop.bought", v.Item.Name));
                if (v.Item.IsWearable)
                {
                    App.State.Inventory.TryEquip(pet, v.Item); App.Save();
                    App.RecordActivity("item_equipped");   // alınan aksesuar takılı gelir: rehberin giydir adımı da biter
                    App.RecordActivity("wear_bought");
                }
                if (_coach != null && _coach.Id == "guide_shop") { _coach.Done(); _coach = null; }
                App.RecordActivity("item_bought");
                _buyQty = 1;      // sonraki alışveriş yeniden birden başlar
                Fill();
                if (v.Item.Category == ItemCategory.Seed) SeedTourBought();
                _ = App.SyncNow();
            }
            else { Fill(); if (r == BuyCheck.NotEnoughCoins) NotEnough(); }   // ödeme sırasında bakiye değiştiyse tepsi kapanır
        }

        // ------------------------------------------------------------ gerçek ödüller (Güneş Taşı; ParentApp ile ortak sözleşme)
        // Ebeveyn listeyi ve fiyatı belirler, çocuk taşı yetince ister, ebeveyn onaylar. Aynı anda tek bekleyen istek.
        // "Değiş tokuş" ödülünde (ör. 1 taş = 10 dk) kaç kez istendiği seçilir. Yetmeyen ödül "hedef" yapılır: "N taş kaldı".

        private bool _busy;
        private int _qty = 1;
        private string _qtyFor;

        private static string RewardIcon(string icon)
        {
            switch (icon)
            {
                case "park": case "outdoor": case "trip": return "decor_palm";
                case "movie": case "tv": case "tablet": case "screen": case "game": return "act_play";
                case "treat": case "icecream": case "food": return "food_icecream";
                case "book": case "read": return "home_bookshelf";
                case "toy": return "decor_sandcastle";
                case "money": case "coin": return "ui_coin";
                case "star": return "ui_star";
                default: return "ui_gift";
            }
        }

        private async System.Threading.Tasks.Task RefreshRewards()
        {
            if (App.Sync == null) return;
            await App.SyncNow();   // senkron ödülleri, istekleri ve taş bakiyesini getirir (OnSynced → Fill)
        }

        /// <summary>
        /// Gerçek ödüller sekmesi. Moyo Oyun 9 (kullanıcı 30 Kasım 2026: "seçim sürecinin arkasına bir parşömen koyarsak tasarımlar /
        /// renkler iç içe geçmez"): bütün seçim (taş sayısı, ödüller, ad, İste / Hedefim, açıklama) dükkân sahnesinin önünde altın
        /// kenarlı krem parşömen üstünde. Genişlik ekrana göre (iPad 4:3'te de kenarlara taşmaz); ödüller tek sırada, sığmazsa aralık daralır.
        /// </summary>
        private void FillRewards()
        {
            Preview(null);
            _rewardBtns.Clear(); _askBtn = null;
            var book = App.State.Rewards ?? new Logic.Rewards.RewardBook();
            var pw = Mathf.Min(1300f, _shelfWidth - 120f);
            // telefonda parşömen sağa kayar: soldaki arkadaşın yüzünü örtmesin (iPad'de yer yok, ortada kalır)
            var sheet = Ui.Fill(_shelf, "Rewards"); sheet.anchoredPosition += new Vector2(Mathf.Clamp((_shelfWidth - pw) * 0.5f - 60f, 0f, 155f), 0f);
            const float ph = 700f, pcy = 80f;   // parşömen: ekranın ortasından 80 yukarıda, 700 yüksek (başlığın altı → alt kenarın üstü)
            var parch = Ui.Rect(sheet, "Parchment", new Vector2(0.5f, 0.5f), new Vector2(pw, ph), new Vector2(0f, pcy));
            InfoBar.Paper(parch.gameObject.AddComponent<Image>());
            Candy.Badge(sheet, "ui_sunstone", T("rewards.stones", book.Spendable), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-pw * 0.5f + 70f, pcy + ph * 0.5f - 62f), 64f, 330f);
            if (App.Rewards == null || book.Rewards.Count == 0)
            {
                Candy.Written(sheet, T("rewards.empty"), 44, new Vector2(0.5f, 0.5f), new Vector2(pw - 160f, 200f), new Vector2(0f, 120f));
                return;
            }
            var list = book.Rewards;
            var pages = Mathf.Max(1, (list.Count + RewardsPerPage - 1) / RewardsPerPage);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            var start = _page * RewardsPerPage;
            var count = Mathf.Min(RewardsPerPage, list.Count - start);
            _selected = Mathf.Clamp(_selected, 0, count - 1);
            var pending = book.Pending;
            var edge = pages > 1 ? 150f : 40f;   // sayfa okları parşömenin iki kenarında
            var spacing = count > 1 ? Mathf.Min(270f, (pw - edge * 2f - 220f) / (count - 1)) : 0f;
            for (var k = 0; k < count; k++)
            {
                var rw = list[start + k];
                var sel = k == _selected;
                var off = k - (count - 1) / 2f;
                var pos = new Vector2(off * spacing, 225f);      // tek sıra: yay biçimi dağınık duruyordu (27 Aralık 2026)
                var idx = k;
                var b = Candy.Round(sheet, sel ? new Color(1f, 0.93f, 0.6f) : Candy.White, RewardIcon(rw.Icon), sel ? 210f : 160f, new Vector2(0.5f, 0.5f), pos,
                    () =>
                    {
                        _selected = idx;
                        if (_rewardStep == 0) _rewardStep = 1;   // Moyo Oyun 8: ödül seçildi → el İste'ye
                        Fill();
                    });
                _rewardBtns.Add((RectTransform)b.transform);
                var asked = pending != null && pending.RewardId == rw.Id;
                var tag = asked ? T("rewards.asked_short") : rw.IsExchange ? Logic.Rewards.RewardText.Rate(rw) : rw.Cost.ToString();
                Candy.Badge(b.transform, asked ? "ui_check" : "ui_sunstone", tag, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 6f), 56f, rw.IsExchange ? 260f : 170f);
                if (book.GoalId == rw.Id) Candy.Count(b.transform).text = "★";
            }
            if (pages > 1)
            {
                var ax = Mathf.Min(pw * 0.5f - 80f, _shelfWidth * 0.5f - 55f - 64f);
                Candy.Pill(sheet, Candy.White, "<", new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), new Vector2(-ax, 160f), () => { _page = (_page + pages - 1) % pages; _selected = 0; Fill(); }, null, 56);
                Candy.Pill(sheet, Candy.White, ">", new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), new Vector2(ax, 160f), () => { _page = (_page + 1) % pages; _selected = 0; Fill(); }, null, 56);
            }
            var cur = list[start + _selected];
            if (_qtyFor != cur.Id) { _qtyFor = cur.Id; _qty = book.GoalId == cur.Id ? Mathf.Max(1, book.GoalQuantity) : 1; }      // hedefe dönünce seçtiği adet durur
            _qty = Mathf.Clamp(_qty, 1, cur.MaxQuantity);
            var total = cur.Cost * _qty;
            var title = pending != null && pending.RewardId == cur.Id ? Logic.Rewards.RewardText.Label(pending)      // bekleyen istek: istediği miktar
                : cur.IsExchange ? Logic.Rewards.RewardText.Label(cur.Title, cur.Unit, cur.UnitAmount * _qty) : cur.Title;
            Candy.Written(sheet, title, 48, new Vector2(0.5f, 0.5f), new Vector2(pw - 160f, 70f), new Vector2(0f, 40f));

            if (pending != null && pending.RewardId == cur.Id)
            {
                Candy.Pill(sheet, Candy.White, T("rewards.cancel"), new Vector2(0.5f, 0.5f), new Vector2(420f, 110f), new Vector2(0f, -60f), () => _ = Cancel(pending), null, 44);
                Candy.Written(sheet, T("rewards.waiting"), 32, new Vector2(0.5f, 0.5f), new Vector2(pw - 160f, 60f), new Vector2(0f, -150f), true);
                RewardsTour();
                return;
            }
            if (cur.IsExchange)
            {
                // kaç kez: − adet +
                Candy.Pill(sheet, Candy.White, "−", new Vector2(0.5f, 0.5f), new Vector2(100f, 100f), new Vector2(-330f, -60f), () => SetQuantity(cur, Mathf.Max(1, _qty - 1)), null, 56);
                Candy.Pill(sheet, Candy.White, "+", new Vector2(0.5f, 0.5f), new Vector2(100f, 100f), new Vector2(330f, -60f), () => SetQuantity(cur, Mathf.Min(cur.MaxQuantity, _qty + 1)), null, 56);
            }
            var enough = book.Spendable >= total;
            Button act;
            if (enough)
                act = Candy.Pill(sheet, pending == null ? Candy.Green : Candy.White, T("rewards.ask", total), new Vector2(0.5f, 0.5f), new Vector2(420f, 120f), new Vector2(0f, -60f),
                    () => _ = Ask(cur, _qty), "ui_sunstone", 50);
            else
                act = Candy.Pill(sheet, book.GoalId == cur.Id ? new Color(1f, 0.93f, 0.6f) : Candy.White, T(book.GoalId == cur.Id ? "rewards.goal_set" : "rewards.make_goal"),
                    new Vector2(0.5f, 0.5f), new Vector2(420f, 120f), new Vector2(0f, -60f), () => ToggleGoal(cur), "ui_star", 44);
            _askBtn = act != null ? (RectTransform)act.transform : null;
            var line = pending != null ? T("rewards.one_at_a_time", Logic.Rewards.RewardText.Label(pending))
                : enough ? T("rewards.how") : T("rewards.left", book.StonesLeft(cur, _qty));
            Candy.Written(sheet, line, 32, new Vector2(0.5f, 0.5f), new Vector2(pw - 160f, 60f), new Vector2(0f, -150f), true);
            var goal = book.Goal;
            if (goal != null && goal.Id != cur.Id)
                Candy.Written(sheet, T("rewards.goal_line", goal.Title, book.StonesLeft(goal, book.GoalQuantity)), 28, new Vector2(0.5f, 0.5f), new Vector2(pw - 160f, 50f), new Vector2(0f, -200f));
            RewardsTour();
        }

        /// <summary>Adet değişince, ödül hedef olarak seçiliyse hedefin adedi de değişir (ekrandaki sayı kayıtla aynı kalır).</summary>
        private void SetQuantity(Logic.Rewards.RealReward rw, int quantity)
        {
            _qty = quantity; var book = App.State.Rewards;
            if (book.GoalId == rw.Id && book.GoalQuantity != quantity) { book.GoalQuantity = quantity; App.Save(); }
            Fill();
        }

        private void ToggleGoal(Logic.Rewards.RealReward rw)
        {
            var book = App.State.Rewards;
            book.GoalId = book.GoalId == rw.Id ? null : rw.Id; book.GoalQuantity = _qty;
            if (_rewardStep >= 0 && book.GoalId != null) RewardsTourDone();   // Moyo Oyun 8: taş yetmiyordu, hedef seçildi
            App.Save();
            _bubble.Say(book.GoalId == null ? T("rewards.goal_off") : T("rewards.goal_on", book.StonesLeft(rw, _qty)));
            Fill();
        }

        private async System.Threading.Tasks.Task Ask(Logic.Rewards.RealReward rw, int quantity)
        {
            if (_busy || App.Rewards == null) return;
            var book = App.State.Rewards;
            if (!book.CanRequestMore) { _bubble.Say(T("rewards.one_at_a_time", Logic.Rewards.RewardText.Label(book.Pending))); return; }
            if (book.Spendable < rw.Cost * quantity) { _bubble.Say(T("rewards.left", book.StonesLeft(rw, quantity))); return; }
            _busy = true;
            var app = App; var st = app.State; var goalWas = book.GoalId == rw.Id ? book.GoalQuantity : -1;
            try
            {
                // sunucu aynı ödül için bekleyen isteği geri döndürür: yanıt kaybolup tekrar dokunulsa da ikinci istek açılmaz
                var r = await app.Rewards.RequestAsync(rw.Id, quantity);
                if (app == null || !ReferenceEquals(st, app.State)) return;   // oturum değişti
                if (r.Ok) book.Sent(r.RequestId, rw, quantity);
                if (this == null)
                {
                    // çocuk dükkândan çıktı ama istek gitti: sayaç, hedef ve bakiye yine de işlenir
                    if (r.Ok)
                    {
                        if (book.GoalId == rw.Id && book.GoalQuantity == goalWas) book.GoalId = null;
                        if (!st.SeenTips.Contains("rewards_first_sent")) st.SeenTips.Add("rewards_first_sent");
                        FeatureTours.Mark(st, FeatureTours.RewardsDone);   // ilk istek gitti: tanıtım bir daha çıkmaz
                        if (book.CountOnce(r.RequestId)) app.RecordActivity("reward_requested");
                    }
                    await app.SyncNow();
                    return;
                }
                if (r.Ok)
                {
                    Audio.Sfx.Play(Audio.SfxKind.Coin);
                    App.Stage.Hop();
                    if (_coach != null && (_coach.Id == "rewards_pick" || _coach.Id.StartsWith("rewards_tour"))) { _coach.Done(); _coach = null; }
                    if (FeatureTours.RewardsPending(App.State, id => App.Levels.IsUnlocked(id, App.Level))) RewardsTourDone();   // Moyo Oyun 8: ilk istek gitti
                    var first = r.First || !App.State.SeenTips.Contains("rewards_first_sent");
                    _bubble.Say(first ? T("rewards.first_sent") : T("rewards.asked", rw.Title));
                    if (first) { App.State.SeenTips.Add("rewards_first_sent"); StarSparkles.Around(Root, new Vector2(0.5f, 0.6f), new Vector2(0.2f, 0.15f), 12, 5); }
                    if (book.GoalId == rw.Id && book.GoalQuantity == goalWas) book.GoalId = null;
                    if (book.CountOnce(r.RequestId)) App.RecordActivity("reward_requested");
                }
                else _bubble.Say(T(r.Error == "not_enough_stones" ? "rewards.not_enough_short"
                    : r.Error == "too_many_requests" ? "rewards.too_many"
                    : r.Error == "premium_required" ? "rewards.later"
                    : r.Error == Logic.Rewards.RewardReply.Network ? "rewards.offline" : "rewards.failed"));
                await App.SyncNow();   // _busy senkron bitene kadar açık: hızlı ikinci dokunuş ikinci istek açmaz
            }
            finally { _busy = false; }
        }

        private async System.Threading.Tasks.Task Cancel(Logic.Rewards.RewardRequest q)
        {
            if (_busy || App.Rewards == null) return;
            _busy = true;
            try
            {
                var app = App;
                var r = await app.Rewards.CancelAsync(q.Id); if (r.Ok) q.JustSent = false;
                if (this == null) { if (app != null) await app.SyncNow(); return; }   // taşlar yine de geri gelsin
                _bubble.Say(T(r.Ok ? "rewards.cancelled" : r.Error == Logic.Rewards.RewardReply.Network ? "rewards.offline" : "rewards.failed"));
                await App.SyncNow();
            }
            finally { _busy = false; }
        }

        private void NotEnough()
        {
            var root = Modal(560f, out var box);
            Ui.Label(box, T("shop.not_enough_coins"), Th.Font(48), Th.Text, new Vector2(0.5f, 0.72f), new Vector2(860f, 200f), FontStyle.Bold);
            Ui.Button(box, Th, T("shop.go_to_tasks"), new Vector2(0.5f, 0.3f), new Vector2(640f, 130f), () => App.Open(AppPage.Tasks));
            ModalClose(box, () => Destroy(root.gameObject));
        }

        private void Info(string text)
        {
            var root = Modal(420f, out var box);
            Ui.Label(box, text, Th.Font(46), Th.Text, new Vector2(0.5f, 0.64f), new Vector2(860f, 220f), FontStyle.Bold);
            Ui.Button(box, Th, T("common.ok"), new Vector2(0.5f, 0.2f), new Vector2(360f, 110f), () => Destroy(root.gameObject), false, default, 44);
        }

        /// <summary>İnciler tamamken dükkândan çıkan çocuk eşyasını yine alır: parayı koydu, yalnız gösteri yarıda kaldı.</summary>
        private void OnDisable()
        {
            if (!_paid || _paying == null || App == null || App.State == null) return; var v = _paying; _tray = null; _paying = null; _paid = false; var pet = App.Data.Pet(App.State.PetId);
            if (ShopRules.Buy(v.Item, v.Qty, App.Level, App.State.Wallet, App.State.Inventory, pet, Guid.NewGuid().ToString("N"), App.UtcNow, out _) != BuyCheck.Ok) return;
            App.SaveTogether(() => { if (v.Item.IsWearable) { App.State.Inventory.TryEquip(pet, v.Item); App.RecordActivity("item_equipped"); App.RecordActivity("wear_bought"); } App.RecordActivity("item_bought"); }); _ = App.SyncNow();
        }

        private void OnDestroy()
        {
            if (App != null) App.Synced -= OnSynced;
        }

        /// <summary>Coin ve Güneş Taşı nedir (hukuk/50 §8, kosullar-gameapp): kısa, sesli; dışarı dokununca kapanır.</summary>
        private void CoinInfo()
        {
            RectTransform box;
            var text = T("coin.info");
            var root = Modal(560f, out box, true, null);
            ModalTitle(box, T("coin.info_title"));
            ModalClose(box, () => { Audio.Voice.StopIf(text); Destroy(root.gameObject); });
            var l = Ui.Label(box, text, Th.Font(38), Th.Text, new Vector2(0.5f, 0.5f), new Vector2(820f, 380f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0f, -20f));
            l.resizeTextForBestFit = true; l.resizeTextMinSize = 24; l.resizeTextMaxSize = Th.Font(38);
            VoiceButton.Attach(l.rectTransform);
            Audio.Voice.Say(text, true);
        }
    }
}
