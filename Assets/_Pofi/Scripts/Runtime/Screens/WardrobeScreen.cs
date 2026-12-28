using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Cosmetics;
using Pofi.Logic.Data;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Dolap / giydirme (FR-SHOP-3, FR-PET-7): yuva sekmeleri, sahip olunan eşyalar. Dokun → giy, tekrar dokun → çıkar.
    /// Pete uymayan eşya gri ve nedenli ("Benli'nin kanatları…"). Uyum kuralları <see cref="CosmeticFit"/>.
    /// </summary>
    public sealed class WardrobeScreen : ScreenBase
    {
        private static string _slot = Slot.Head;



        private SpeechBubble _bubble;
        private PetSpeciesDef _pet;

        private static readonly string[] SlotIcons = { "hat_straw", "glasses_round", "shirt_stripes", "backpack_small", "hand_flag" };
        private static readonly string[] SlotBones = { "head_end", "headfront", "Spine02", "Spine01", "RightHand" };
        private const int Cols = 3, Rows = 3;
        private readonly RectTransform[] _spots = new RectTransform[5];      // yuva düğmeleri (gardırobun yanındaki ahşap askılık)
        private RectTransform _items, _sheet, _sign, _dots, _ring; private Image _ringImg; private float _sw, _tile, _ringA; private int _page; private bool _dragging;
        private Logic.Shop.Occasion _occ; private int _goal, _worn; private bool _occDone; private static int _turn;

        /// <summary>
        /// Okti'nin gardırobu (23 Aralık 2026; eski boşlukta yüzen beyaz dairelerin yerine): Okti odasında durur, sağda bambu çerçeveli büyük
        /// kâğıtta eşyalar, yanında beş yuvalık ahşap askılık. Eşya Okti'nin üstüne sürüklenir (dokunmak da giydirir); sürüklerken takılacağı yer
        /// ışıldar. Okti elle çevrilir, sırt yuvasında kendisi döner. Soldaki tabela dışarıda ne olduğunu söyler: çocuk duruma uygun giysiyi düşünür.
        /// </summary>
        protected override void Build()
        {
            _pet = App.Data.Pet(App.State.PetId); var W = Ui.CanvasWidth(Root); _sw = W >= 1800f ? 790f : 640f; _tile = Mathf.Min(192f, (_sw - 96f - 2f * 18f) / Cols);
            App.Stage.SetRoom(true, App.State.HomePaint); App.Stage.AllowDrag = true;
            PetCamera(Mathf.Clamp((W - _sw - 176f) * 0.5f / W, 0.2f, 0.4f), 0.135f, 0.80f, World.PetModels.RealHeight * World.PetModels.StageScale(App.Growth));      // Okti soldaki boşluğun ortasında, bütün boyuyla
            App.Stage.ShowPet(_pet, App.Growth, App.State.Inventory.Equipped.Values);

            BottomStack.RightRoom = _sw + 44f;      // konuşma balonu dolap kâğıdının üstüne binmesin (27 Aralık 2026)
            _sheet = Ui.Rect(Root, "Sheet", new Vector2(1f, 0.5f), new Vector2(_sw, 800f), new Vector2(-_sw * 0.5f - 34f, -34f)); Page.Sheet(_sheet);
            var rail = Ui.Rect(Root, "Rail", new Vector2(1f, 0.5f), new Vector2(128f, 700f), new Vector2(-_sw - 34f - 58f, -34f));
            Page.Rail(rail);
            for (var i = 0; i < Slot.All.Length; i++)
            {
                var slot = Slot.All[i];
                var b = Candy.Round(rail, Candy.White, SlotIcons[i], 104f, new Vector2(0.5f, 0.5f), new Vector2(0f, 268f - 134f * i), () => { _slot = slot; _page = 0; SpotsTipDone(); Turn(); Fill(); });
                _spots[i] = (RectTransform)b.transform; LongPressInfo.Add(b.gameObject, T("wardrobe.slot." + slot));
            }
            _ring = Ui.Rect(Root, "Ring", Vector2.zero, new Vector2(230f, 230f)); _ringImg = _ring.gameObject.AddComponent<Image>(); _ringImg.sprite = GoldKit.Annulus; _ringImg.raycastTarget = false; _ringImg.color = Color.clear;
            var coins = Candy.Badge(Root, "ui_coin", App.State.Wallet.Available.ToString(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(CoinRight, -24f), 84f, 250f); coins.gameObject.AddComponent<CoinLive>().Init(App, coins);      // fiyatların yanında incisi de görünür
            _items = Ui.Fill(_sheet, "Items"); _bubble = Bubble();
            NavBar(AppPage.Wardrobe);
            _guideVisit = Guide.Is(App.State, App.Level, "wear");
            if (_guideVisit) SpotsTipDone();   // yuva tanıtımının yerine rehber eli
            var tip = !_guideVisit && Onboarding.Pending(App.State, Onboarding.WardrobeSpots);
            if (!_guideVisit && !tip) Ask();      // tanıtım sırasında ikinci bir iş verilmez
            var wear = App.State.Inventory.Owned.Select(App.Data.Item).FirstOrDefault(i => i != null && i.IsWearable && CosmeticFit.Evaluate(_pet, i).Allowed && !App.State.Inventory.Equipped.Values.Contains(i.Id));
            if (tip && wear != null) _slot = wear.Slot;      // el, çocuğun gerçekten giydirebileceği bir eşyayı gösterir
            Fill();
            if (tip && wear != null && _cells.TryGetValue(wear.Id, out var cell))
            {
                System.Func<Vector2> from = () => RectTransformUtility.WorldToScreenPoint(null, cell != null ? cell.position : _spots[0].position), to = () => App.Stage.Camera.WorldToScreenPoint(App.Stage.Pet.position + Vector3.up * 0.8f);
                _coach = Coach.Show(Root, Onboarding.WardrobeSpots, T("tip.wardrobe_spots"), TipGesture.Drag, from, to, 99, null, null, T("tip.wardrobe_spots"), Ui.Icon(wear.Id)); Spotlight.ForDrag(_coach, from, to, 130f);
            }
            else if (tip) SpotsTipDone();
        }

        private void OnDisable() { if (App != null && App.Stage != null) App.Stage.AllowDrag = false; }

        private void Turn() => App.Stage.Face(_slot == Slot.Back ? 148f : _slot == Slot.Hand ? 24f : -10f);

        // ------------------------------------------------------------------ dışarıda ne var?

        private System.Collections.Generic.List<ItemDef> Usable() => App.State.Inventory.Owned.Select(App.Data.Item).Where(i => i != null && i.IsWearable && CosmeticFit.Evaluate(_pet, i).Allowed).ToList();

        private void Ask()
        {
            var mine = Usable(); _occ = Logic.Shop.Occasions.Pick(mine, System.DateTime.Now.DayOfYear, _turn); if (_occ == null) return;
            _goal = Logic.Shop.Occasions.Goal(_occ, mine); _worn = Logic.Shop.Occasions.Worn(_occ, App.State.Inventory.Equipped.Values); _occDone = _worn >= _goal;
            if (_occDone) { _turn++; var next = Logic.Shop.Occasions.Pick(mine, System.DateTime.Now.DayOfYear, _turn); if (next == null || next == _occ) { _occ = null; return; } _occ = next; _goal = Logic.Shop.Occasions.Goal(_occ, mine); _worn = Logic.Shop.Occasions.Worn(_occ, App.State.Inventory.Equipped.Values); _occDone = _worn >= _goal; if (_occDone) { _occ = null; return; } }
            _sign = Ui.Rect(Root, "Outside", new Vector2(0f, 1f), new Vector2(372f, 124f), new Vector2(200f, -82f)); Page.Plaque(_sign); var hit = _sign.GetComponent<Image>(); if (hit != null) hit.raycastTarget = true;
            Ui.IconImage(_sign, _occ.Icon, new Vector2(0f, 0.5f), 102f, new Vector2(66f, 2f)); var t = Ui.Label(_sign, T("occ." + _occ.Id), Th.Font(34), Page.Cream, new Vector2(0f, 0.66f), new Vector2(228f, 50f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(240f, 0f)); t.resizeTextForBestFit = true; t.resizeTextMinSize = 20; t.resizeTextMaxSize = Th.Font(34); t.raycastTarget = false;
            _dots = Ui.Rect(_sign, "Dots", new Vector2(0f, 0.30f), new Vector2(200f, 46f), new Vector2(226f, 0f)); var say = T("occ." + _occ.Id + ".ask"); var b = _sign.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => _bubble.Say(say, 6f)); _sign.gameObject.AddComponent<PressBounce>(); Dots(); _bubble.Say(say, 7f);
        }

        private void Dots()
        {
            if (_dots == null) return; Ui.Clear(_dots); for (var i = 0; i < _goal; i++) { var ic = Ui.IconImage(_dots, "ui_star", new Vector2(0f, 0.5f), 44f, new Vector2(22f + 52f * i, 0f)); if (i >= _worn) foreach (var g in ic.GetComponentsInChildren<Image>()) g.color = new Color(0.32f, 0.20f, 0.10f, 0.55f); }
        }

        /// <summary>Giyilen parça duruma uyuyorsa neden işe yaradığı söylenir; uymuyorsa yalnız "çok yakıştı" (yanlış yoktur).</summary>
        private bool Judge(string id)
        {
            if (_occ == null || _occDone) return false; var was = _worn; _worn = Mathf.Min(_goal, Logic.Shop.Occasions.Worn(_occ, App.State.Inventory.Equipped.Values)); Dots(); if (_worn <= was || !_occ.Fits(id)) return false;
            Bump.Play(_sign, 0.18f); if (_worn < _goal) { _bubble.Say(T("occ." + _occ.Id + ".yes"), 5f); Audio.Sfx.Play(Audio.SfxKind.Chime); return true; }
            _occDone = true; _turn++; Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); World.Whirl.Play(App.Stage.Pet, 1.3f * World.PetModels.StageScale(App.Growth), World.Whirl.Petals, 64); World.RealAssets.Play(App.Stage.Pet, "happy"); _bubble.Say(T("occ.done"), 5f); return true;
        }

        private Coach _coach;
        private readonly System.Collections.Generic.Dictionary<string, RectTransform> _cells = new System.Collections.Generic.Dictionary<string, RectTransform>();
        private bool _guideVisit;   // bu ziyaret rehberin "aksesuarı tak" adımıyla başladı
        private float _guideT;

        /// <summary>
        /// Rehberin giydirme adımı (akış haritası yorumu, 25 Ekim 2026: "el önce gözlük simgesini, sonra ilgili gözlüğü göstersin;
        /// giyinince kapat tuşunu"): sahip olunan ilk aksesuarın yuvası → eşyanın kendisi → takılınca çarpı.
        /// </summary>
        private void Update()
        {
            if ((_guideT -= Time.deltaTime) > 0f) return;
            _guideT = 0.3f;
            if (!_guideVisit) return;
            if (!Guide.Is(App.State, App.Level, "wear")) { GuideToClose(ref _coach, id => id == "wear"); return; }
            var inv = App.State.Inventory;
            var item = inv.Owned.Select(App.Data.Item).Where(i => i != null && i.IsWearable && !i.Fancy).OrderBy(i => i.Price).FirstOrDefault()
                ?? inv.Owned.Select(App.Data.Item).FirstOrDefault(i => i != null && i.IsWearable);
            if (item == null) return;
            var slotIdx = System.Array.IndexOf(Slot.All, item.Slot);
            string key, say; System.Func<Vector2> at;
            if (_slot != item.Slot && slotIdx >= 0)
            {
                var spot = _spots[slotIdx];
                key = "guide_wear_slot"; say = T("guide.wear_slot"); at = () => Ui.ScreenOf(spot);
            }
            else if (_cells.TryGetValue(item.Id, out var cell) && cell != null)
            {
                key = "guide_wear_item"; say = T("guide.wear_item", item.Name); var id = item.Id; at = () => Ui.ScreenOf(_cells.TryGetValue(id, out var c) ? c : null);   // yuvaya yeniden dokununca hücreler yeniden kurulur: el yenisini izler
            }
            else return;
            if (_coach != null && _coach.Id == key) return;
            if (_coach != null) _coach.Done();
            _coach = Coach.Show(Root, key, say, TipGesture.Tap, at, null, 99, Guide.Label(App.State), null, say);
            Spotlight.For(_coach, at, 130f);   // GB21-8
        }

        private void SpotsTipDone()
        {
            if (!Onboarding.Pending(App.State, Onboarding.WardrobeSpots)) return;
            Onboarding.Done(App.State, Onboarding.WardrobeSpots); App.Save();
            if (_coach != null) { _coach.Done(); _coach = null; }
        }

        /// <summary>Sürüklenen eşyanın Okti'de takılacağı yer: ışıldayan halka kemiği izler.</summary>
        private void LateUpdate()
        {
            _ringA = Mathf.MoveTowards(_ringA, _dragging ? 1f : 0f, Time.unscaledDeltaTime * 5f); _ringImg.color = new Color(1f, 0.80f, 0.30f, 0.9f * _ringA); if (_ringA <= 0f) return;
            _ring.anchoredPosition = BoneAt(System.Array.IndexOf(Slot.All, _slot)); _ring.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(Time.unscaledTime * 6f)) * (_slot == Slot.Body || _slot == Slot.Back ? 1.35f : 1f);
        }

        private Vector2 BoneAt(int i)
        {
            var pet = App.Stage.Pet; if (pet == null || i < 0) return Vector2.zero; var ui = new UiFrame(Root); var bone = Find(pet, SlotBones[i]); Vector3 w;
            if (bone != null) w = bone.position; else { var b = World.RealAssets.WorldBounds(pet); w = b.center + Vector3.up * b.extents.y * (i == 0 ? 0.9f : i == 1 ? 0.5f : i == 2 ? -0.1f : i == 3 ? 0f : -0.2f); }
            var sp = App.Stage.Camera.WorldToScreenPoint(w); return new Vector2(ui.X(sp.x), ui.Y(sp.y));
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (var i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        private void Fill()
        {
            var inv = App.State.Inventory;
            for (var i = 0; i < Slot.All.Length; i++) { var on = Slot.All[i] == _slot; _spots[i].GetComponent<Button>().targetGraphic.color = on ? Candy.Orange : Candy.White; _spots[i].localScale = Vector3.one * (on ? 1.12f : 0.96f); }
            Ui.Clear(_items); _cells.Clear(); inv.Equipped.TryGetValue(_slot, out var equipped);
            var plaque = Ui.Rect(_items, "Title", new Vector2(0.5f, 1f), new Vector2(330f, 78f), new Vector2(0f, -12f)); Page.Plaque(plaque); Ui.Label(plaque, T("wardrobe.slot." + _slot), Th.Font(38), Page.Cream, new Vector2(0.5f, 0.5f), new Vector2(300f, 60f), FontStyle.Bold).raycastTarget = false;
            // önce giyilen, sonra sahip olunanlar; ardından dükkândakiler (soluk, fiyatlı). Sahip olunanların hepsi sayfalarda görünür
            var owned = inv.Owned.Select(App.Data.Item).Where(i => i != null && i.IsWearable && i.Slot == _slot).OrderBy(i => i.Id == equipped ? 0 : 1).ToList(); const int per = Cols * Rows;
            var room = (owned.Count + per - 1) / per * per - owned.Count; if (owned.Count == 0) room = per;
            var more = App.Data.Items.Where(i => i.IsWearable && i.Slot == _slot && Logic.Shop.Shelf.OnSale(i) && !inv.Owns(i.Id)).OrderBy(i => i.Level > App.Level ? 1 : 0).ThenBy(i => i.Price).Take(room).ToList();
            var all = owned.Concat(more).ToList(); var pages = Mathf.Max(1, (all.Count + per - 1) / per); _page = Mathf.Clamp(_page, 0, pages - 1); var shown = all.Skip(_page * per).Take(per).ToList(); const float gap = 18f;
            for (var n = 0; n < shown.Count; n++)
            {
                var item = shown[n]; var have = owned.Contains(item); var on = item.Id == equipped; var locked = !have && item.Level > App.Level;
                var cell = Ui.Rect(_items, "Item " + item.Id, new Vector2(0.5f, 1f), new Vector2(_tile, _tile), new Vector2((n % Cols - 1) * (_tile + gap), -72f - _tile * 0.5f - n / Cols * (_tile + gap)));
                var bg = Ui.Panel(cell, on ? new Color(0.90f, 0.58f, 0.14f) : new Color(0.72f, 0.51f, 0.29f), 30f); Ui.Panel(Ui.Rect(cell, "Face", new Vector2(0.5f, 0.5f), new Vector2(_tile - 10f, _tile - 10f), new Vector2(0f, 1f)), on ? new Color(1f, 0.91f, 0.62f) : new Color(0.995f, 0.965f, 0.875f), 26f).raycastTarget = false;
                Ui.IconImage(cell, item.Id, new Vector2(0.5f, have ? 0.52f : 0.58f), _tile * (have ? 0.74f : 0.62f)); if (on) Ui.IconImage(cell, "ui_check", new Vector2(0.90f, 0.90f), 62f); var ok = CosmeticFit.Evaluate(_pet, item).Allowed;
                if (!have || !ok) foreach (var img in cell.GetComponentsInChildren<Image>()) if (img != bg) img.color *= new Color(1f, 1f, 1f, locked || !ok ? 0.5f : 0.88f);      // alınabilen eşya kilitliden belirgin canlı
                if (locked) Candy.Badge(cell, "ui_star", T("wardrobe.level", item.Level), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), 46f, 128f); else if (!have) Candy.Badge(cell, "ui_coin", item.Price.ToString(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), 46f, 128f);
                foreach (var g in cell.GetComponentsInChildren<Graphic>()) if (g != bg) g.raycastTarget = false;
                var d = cell.gameObject.AddComponent<DragItem>(); d.Layer = Root; d.Tapped = () => { if (have) Toggle(item, on); else if (locked) _bubble.Say(T("wardrobe.locked", item.Level)); else { ShopScreen.ShowItem(item); App.Open(AppPage.Shop); } };
                if (have) { d.IconId = item.Id; d.Dragging = p => _dragging = true; d.Cancelled = () => _dragging = false; d.Dropped = p => { _dragging = false; if (on || !App.Stage.PetHit(p)) return false; Toggle(item, false); return true; }; }
                cell.gameObject.AddComponent<PressBounce>(); LongPressInfo.Add(cell.gameObject, item.Name); _cells[item.Id] = cell;
            }
            if (pages > 1) { if (_page > 0) Candy.Round(_items, Candy.Blue, "ui_next", 88f, new Vector2(0f, 0f), new Vector2(70f, 62f), () => { _page--; Fill(); }).transform.localRotation = Quaternion.Euler(0f, 0f, 180f); if (_page < pages - 1) Candy.Round(_items, Candy.Blue, "ui_next", 88f, new Vector2(0f, 0f), new Vector2(166f, 62f), () => { _page++; Fill(); }); }
            if (owned.Count == 0) _bubble.Say(T("wardrobe.empty"));
            // dükkâna kısa yol: her zaman sağ altta; bu bölümde eşya yoksa dikkat çeker (kullanıcı geri bildirimi, 19 Ekim 2026)
            var shop = Candy.Pill(_items, Candy.Green, T("wardrobe.to_shop"), new Vector2(1f, 0f), new Vector2(270f, 88f), new Vector2(-166f, 60f), () => App.Open(AppPage.Shop), null, 32); if (owned.Count == 0) shop.gameObject.AddComponent<Pulse>();
        }

        private void Toggle(ItemDef item, bool on)
        {
            var inv = App.State.Inventory;
            if (on)
            {
                inv.Unequip(item.Slot);
                _bubble.Say(T("wardrobe.removed"));
            }
            else
            {
                var fit = inv.TryEquip(_pet, item);
                if (!fit.Allowed)
                {
                    _bubble.Say(T(fit.ReasonKey, TurkishSuffix.Genitive(App.State.PetName)), 4.5f);
                    return;
                }
                App.Stage.Hop(); SpotsTipDone();
                App.RecordActivity("item_equipped");
            }
            App.Save();
            App.Stage.SetCosmetics(inv.Equipped.Values); Audio.Sfx.Play(on ? Audio.SfxKind.Rustle : Audio.SfxKind.Pop); if (!on) Audio.Haptics.Light();
            if (!Judge(item.Id) && !on) _bubble.Say(T("wardrobe.looks_good"));
            Fill();
        }
    }
}
