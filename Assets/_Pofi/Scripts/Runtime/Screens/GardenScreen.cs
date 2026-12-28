using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Data;
using Pofi.Logic.Garden;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Bahçe (M7, FR-MINI-4; 23 Aralık 2026'da üç boyutlu ve elle yapılır): tohum torbası çukurların üstünden geçirilir, sulama kabı her tohumun
    /// üstünde tutulur, olgun ürün yukarı çekilip sepete konur. Büyüme gerçek zamanda sürer. Kurallar aynı: <see cref="GardenState"/>.
    /// </summary>
    public sealed class GardenScreen : ScreenBase
    {
        private const float TrayH = 214f;

        private sealed class Bed
        {
            public int I; public Transform Root, Soil; public PlotState State = (PlotState)(-1); public string Crop; public float Grow; public int Stage = -1;
            public readonly Transform[] Mound = new Transform[3], Plant = new Transform[3], Fruit = new Transform[3]; public readonly float[] Soak = new float[3]; public readonly bool[] Sown = new bool[3], Picked = new bool[3];
            public ItemDef Sowing; public bool Got; public long PulledFor; public int Pulled; public RectTransform Tag; public Text TagText; public readonly List<Transform> Weeds = new List<Transform>(); public int WeedsAtStart;
            public readonly List<Transform> InBasket = new List<Transform>(); public bool Storing;   // hasat bitene kadar yatak eşitlenmez: saniyelik eşitleme kutlamayı ve sepetin boşalmasını siliyordu (27 Aralık 2026)
        }

        private readonly List<Bed> _beds = new List<Bed>(); private RectTransform _tray; private SpeechBubble _bubble; private Coach _coach; private RectTransform _firstSeed; private Transform _set, _can, _basket, _pack, _pus; private float _spread = 1f, _refresh;
        private float _petTop, _aspect;   // kadraj: arkadaşın boyu (şapkasıyla) ve son ekran oranı
        private enum Hold { None, Can, Pack, Pull, Weed } private Hold _hold; private ItemDef _seed; private int _finger = int.MinValue; private Vector2 _press, _pos; private Bed _bed; private int _k; private float _stretch, _pour; private Transform _fruit; private Vector3 _canHome, _basketAt, _weedHome;
        private struct Drop { public Transform T; public Vector3 V; public float Life; } private readonly Drop[] _drops = new Drop[28]; private int _next; private float _emit, _rain;
        private static readonly HashSet<long> Weeded = new HashSet<long>();   // bu oturumda otları temizlenen ekimler

        /// <summary>Bahçe rehberinin adımı (ipuçları kapalıysa yok): ek 4/6, sula 5/6, topla 6/6.</summary>
        private FeatureTours.GardenStep TourStep => Hints.On(App.State) ? FeatureTours.GardenNow(App.State, Tours) : FeatureTours.GardenStep.None;
        private Camera Cam => App.Stage.Camera;
        private GardenState G => App.State.Garden;
        private ItemDef SeedOf(int i) => i < G.Plots.Count && !string.IsNullOrEmpty(G.Plots[i].SeedId) ? App.Data.Item(G.Plots[i].SeedId) : null;
        private PlotState StateOf(int i) { var s = SeedOf(i); return s == null ? PlotState.Empty : G.Plots[i].StateAt(App.UtcNow, s); }

        protected override void Build()
        {
            G.EnsurePlots(App.Level); App.Stage.AllowDrag = false; _set = App.Stage.SetScene(GardenSet.Build, World.Nature.Begin); App.Stage.ShowPet(App.Data.Pet(App.State.PetId), App.Growth, App.State.Inventory.Equipped.Values);
            _petTop = App.Stage.PetTop; Frame(); _can = GardenSet.Can(_set); _basket = GardenSet.Basket(_set); _can.position = _canHome; _basket.position = _basketAt;
            for (var i = 0; i < _drops.Length; i++) { _drops[i].T = Craft.Put(_set, "garden_drop", c => c.With("#7FD3EE", Craft.Shine, 1.05f, 0.25f).Ball(new Vector3(0.020f, 0.040f, 0.020f), 7, 6), null, false); _drops[i].T.gameObject.SetActive(false); }
            var pad = Ui.Fill(Root, "Pad"); var im = pad.gameObject.AddComponent<Image>(); im.color = new Color(0f, 0f, 0f, 0f); var tp = pad.gameObject.AddComponent<TouchPad>(); tp.Down = Down; tp.Move = Move; tp.Up = Up;
            Header(T("garden.title")); _bubble = Bubble(); _tray = Ui.Rect(Root, "Seeds", new Vector2(0.5f, 0f), new Vector2(880f, TrayH), new Vector2(0f, 18f)); _tray.pivot = new Vector2(0.5f, 0f); InfoBar.Paper(_tray.gameObject.AddComponent<Image>()); BottomStack.Floor = TrayH + 26f; NavBar(AppPage.Map);
            for (var i = 0; i < 6; i++) { var root = new GameObject("Bed" + i).transform; root.SetParent(_set, false); root.localPosition = GardenSet.BedAt(i, _spread); if (i >= G.Plots.Count) { Later(root, i); continue; } _beds.Add(new Bed { I = i, Root = root }); }
            PusRain(); foreach (var b in _beds) Sync(b, true); Seeds(); Guide();
        }

        /// <summary>Üç sütun ve arkadaşın başı her ekranda sığar (Logic/Garden/GardenFrame): kamera gerektiği kadar geri çekilir, kap ve sepet kenara yaklaşır.</summary>
        private void Frame()
        {
            var a = _aspect = Cam.aspect; var tan = Mathf.Tan(GardenFrame.Fov * 0.5f * Mathf.Deg2Rad); var v = GardenFrame.For(a, _petTop); var d = v.Distance; App.Stage.SetCamera(new Vector3(0f, v.Y, v.Z), v.Pitch, GardenFrame.Fov);
            App.Stage.Perform(new Vector3(GardenFrame.PetAt(v, a, App.Stage.PetHeight), 0f, GardenFrame.PetZ), 188f, 0f);
            var edge = (d - 1.5f) * tan * a; var x = Mathf.Min(2.55f, edge - 0.52f); _canHome = new Vector3(-x + 0.05f, 0.36f, -1.86f); _basketAt = new Vector3(x, 0.02f, -1.92f);
        }

        /// <summary>Henüz açılmamış yatak: kazıklı ip ve üstünde kilitli küçük levha.</summary>
        private void Later(Transform root, int i)
        {
            Craft.Put(root, "garden_later", c =>
            {
                float w = GardenSet.BedW * 0.5f, d = GardenSet.BedD * 0.5f; var p = new[] { new Vector3(-w, 0f, -d), new Vector3(w, 0f, -d), new Vector3(w, 0f, d), new Vector3(-w, 0f, d) }; for (var k = 0; k < 4; k++) { c.With("#9C6A3C", Craft.Wood).Tube(p[k] - Vector3.up * 0.05f, p[k] + Vector3.up * 0.30f, 0.036f, 0.030f, 8); var q = p[(k + 1) % 4]; c.With("#E9D7AE", Craft.Weave).Tube(new[] { p[k] + Vector3.up * 0.24f, (p[k] + q) * 0.5f + Vector3.up * 0.15f, q + Vector3.up * 0.24f }, _ => 0.014f, 6); }
                for (var k = 0; k < 16; k++) { var a = k * 2.4f; var at = new Vector3(Mathf.Cos(a * 1.7f) * w * 0.8f, 0f, Mathf.Sin(a * 2.3f) * d * 0.75f); for (var j = 0; j < 3; j++) c.With(j % 2 == 0 ? "#79B354" : "#A5D274", Craft.Cloth).Leaf(at, new Vector3(Mathf.Cos(a + j * 2f) * 0.5f, 1f, Mathf.Sin(a + j * 2f) * 0.5f).normalized, Vector3.up, 0.17f, 0.026f, 0.6f, 4); }
            });
            var tag = Tag("ui_lock", T("garden.opens", 6 + (i - 2) * 2), 210f); tag.gameObject.AddComponent<Follow>().Set(Cam, root, new Vector3(Mathf.Sign(root.localPosition.x - GardenFrame.PetX) * 0.34f, 0.55f, 0.55f), Root);   // arka ipin üstünde (öndeki mısır ve domates binmez), arkadaştan uzağa kaymış
        }

        private RectTransform Tag(string icon, string text, float w) { var r = Ui.Rect(Root, "Tag", new Vector2(0f, 0f), new Vector2(w, 66f), Vector2.zero); r.SetSiblingIndex(1); var bg = r.gameObject.AddComponent<Image>(); InfoBar.Paper(bg); bg.raycastTarget = false; Ui.IconImage(r, icon, new Vector2(0f, 0.5f), 62f, new Vector2(34f, 2f)); var t = Ui.Label(r, text, Th.Font(28), InfoBar.Ink, new Vector2(0.5f, 0.5f), new Vector2(w - 74f, 56f), FontStyle.Bold); t.raycastTarget = false; t.name = "Text";
            // tabela yazıya göre açılır: yazı tek satırda, kâğıdın içinde kalır
            t.horizontalOverflow = HorizontalWrapMode.Overflow; w = Mathf.Max(w, Mathf.Ceil(t.preferredWidth) + 100f); r.sizeDelta = new Vector2(w, 66f); t.rectTransform.sizeDelta = new Vector2(w - 96f, 56f); t.rectTransform.anchoredPosition = new Vector2(22f, 0f); return r; }

        private sealed class Follow : MonoBehaviour
        {
            private Camera _c; private Transform _t; private Vector3 _o; private RectTransform _root; public void Set(Camera c, Transform t, Vector3 o, RectTransform root) { _c = c; _t = t; _o = o; _root = root; LateUpdate(); }
            private void LateUpdate() { if (_t != null) ((RectTransform)transform).anchoredPosition = SafeArea.FromBottomLeft(_root, _c.WorldToScreenPoint(_t.position + _o)); }
        }

        // ------------------------------------------------------------------ yatakların görünüşü

        /// <summary>Yatağı kayıtla eşitler; durum ya da büyüme evresi değişmediyse dokunmaz.</summary>
        private void Sync(Bed b, bool first = false)
        {
            if (b.Storing) return; var st = StateOf(b.I); var seed = SeedOf(b.I); var grow = st == PlotState.Ready ? 1f : st == PlotState.Growing ? Mathf.Clamp01((float)((App.UtcNow - new DateTime(G.Plots[b.I].WateredUtcTicks, DateTimeKind.Utc)).TotalMinutes / Math.Max(1, seed.GrowMinutes))) : 0f; var stage = st == PlotState.Ready ? 2 : st == PlotState.Growing ? grow < 0.35f ? 0 : 1 : -1; b.Grow = grow;
            if (st == PlotState.Growing && b.TagText != null) b.TagText.text = Minutes(b.I, seed); if (st == b.State && stage == b.Stage) return; if (_bed == b && _hold == Hold.Pull) return;
            b.State = st; b.Stage = stage; b.Crop = seed?.Grows; b.Sowing = null; for (var k = 0; k < 3; k++) { Kill(ref b.Mound[k]); Kill(ref b.Plant[k]); Kill(ref b.Fruit[k]); b.Soak[k] = 0f; b.Sown[k] = false; b.Picked[k] = false; } foreach (var w in b.Weeds) if (w != null) Destroy(w.gameObject); b.Weeds.Clear(); if (b.Tag != null) Destroy(b.Tag.gameObject); b.Tag = null; b.TagText = null;
            Soil(b, st == PlotState.Growing || st == PlotState.Ready);
            for (var k = 0; k < 3; k++)
            {
                var at = GardenSet.Hole(k); if (stage < 0) { b.Mound[k] = GardenSet.Dimple(b.Root, st == PlotState.NeedsWater); b.Mound[k].localPosition = at; continue; }
                b.Plant[k] = GardenSet.Plant(b.Crop, stage, b.Root); b.Plant[k].localPosition = at; b.Plant[k].localRotation = Quaternion.Euler(0f, 40f * k + 25f * b.I, 0f); if (stage == 2) Fruit(b, k);
            }
            if (st == PlotState.NeedsWater) { b.Tag = Ui.Rect(Root, "Drop", new Vector2(0f, 0f), new Vector2(96f, 96f), Vector2.zero); b.Tag.SetSiblingIndex(1); var im = Ui.IconImage(b.Tag, "ui_drop", new Vector2(0.5f, 0.5f), 92f); if (im != null) im.gameObject.AddComponent<Pulse>(); b.Tag.gameObject.AddComponent<Follow>().Set(Cam, b.Root, new Vector3(0f, 0.75f, 0f), Root); }
            if (st == PlotState.Growing) { b.Tag = Tag("ui_clock", Minutes(b.I, seed), 190f); b.TagText = b.Tag.Find("Text").GetComponent<Text>(); b.Tag.gameObject.AddComponent<Follow>().Set(Cam, b.Root, new Vector3(0f, 0.10f, -GardenSet.BedD * 0.5f - 0.05f), Root); Weeds(b); }
            if (!first && stage >= 0) for (var k = 0; k < 3; k++) Bump.Play(b.Plant[k], 0.35f);
        }
        private string Minutes(int i, ItemDef seed) => T("garden.growing", Math.Max(1, (int)Math.Ceiling((new DateTime(G.Plots[i].WateredUtcTicks, DateTimeKind.Utc).AddMinutes(seed.GrowMinutes) - App.UtcNow).TotalMinutes)));
        private static void Kill(ref Transform t) { if (t != null) Destroy(t.gameObject); t = null; }
        private void Soil(Bed b, bool wet) { if (b.Soil != null) Destroy(b.Soil.gameObject); b.Soil = GardenSet.Bed(b.Root, wet); }
        private static Transform Crop(string id, Transform parent) => id == "food_watermelon" ? GardenSet.Melon(parent) : FoodCraft.Build(id, parent);
        private void Fruit(Bed b, int k) { var f = GardenSet.Fruit(b.Crop); var t = Crop(b.Crop, b.Root); if (t == null) return; b.Fruit[k] = t; t.localPosition = GardenSet.Hole(k) + f.at; t.localRotation = f.rot; t.localScale = Vector3.one * f.scale; }
        /// <summary>Büyürken bir iki yabani ot: beklerken yapılacak küçük iş (ödülsüz, kaydedilmez).</summary>
        private void Weeds(Bed b)
        {
            var key = G.Plots[b.I].PlantedUtcTicks != 0 ? G.Plots[b.I].PlantedUtcTicks : G.Plots[b.I].WateredUtcTicks; if (Weeded.Contains(key)) return; var n = 1 + (int)(key / 10000000L % 2L); if (b.PulledFor != key) { b.PulledFor = key; b.Pulled = 0; } for (var i = b.Pulled; i < n; i++) { var w = GardenSet.Weed(b.Root); w.localPosition = new Vector3(-0.27f + 0.52f * i, GardenSet.Soil, i == 0 ? 0.20f : -0.26f); b.Weeds.Add(w); } b.WeedsAtStart = n;
        }

        // ------------------------------------------------------------------ tohum tepsisi

        private int Free(ItemDef s) => App.State.Inventory.CountOf(s.Id) - _beds.Count(b => b.Sowing == s);
        private void Seeds()
        {
            Ui.Clear(_tray); _firstSeed = null; var seeds = App.State.Inventory.Counts.Where(kv => kv.Value > 0).Select(kv => App.Data.Item(kv.Key)).Where(it => it != null && it.Category == ItemCategory.Seed).OrderBy(it => it.GrowMinutes).Take(6).ToList();
            if (seeds.Count == 0) { var none = Ui.Label(_tray, T("garden.no_seed"), Th.Font(32), InfoBar.Ink, new Vector2(0.36f, 0.5f), new Vector2(500f, 150f), FontStyle.Bold); none.raycastTarget = false; Candy.Pill(_tray, Candy.Green, T("garden.to_shop"), new Vector2(0.80f, 0.5f), new Vector2(300f, 110f), Vector2.zero, () => App.Open(AppPage.Shop), "ui_shop", 30); return; }
            var cell = Mathf.Min(176f, 850f / seeds.Count); for (var i = 0; i < seeds.Count; i++)
            {
                var it = seeds[i]; var r = Ui.Rect(_tray, it.Id, new Vector2(0.5f, 0.5f), new Vector2(cell - 8f, 186f), new Vector2((i - (seeds.Count - 1) * 0.5f) * cell, 0f)); var hit = r.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0.004f); Ui.IconImage(r, it.Id, new Vector2(0.5f, 0.60f), 132f); var n = Candy.Count(r); n.text = App.State.Inventory.CountOf(it.Id).ToString();
                Ui.IconImage(r, "ui_clock", new Vector2(0.18f, 0.12f), 38f); var time = Ui.Label(r, T("garden.growing", it.GrowMinutes), Th.Font(27), InfoBar.Ink, new Vector2(0.62f, 0.12f), new Vector2(cell * 0.7f, 40f), FontStyle.Bold); time.resizeTextForBestFit = true; time.resizeTextMinSize = 20; time.resizeTextMaxSize = Th.Font(27); time.raycastTarget = false;
                var d = r.gameObject.AddComponent<DragItem>(); d.Layer = Root; d.Dragging = pos => { if (_hold == Hold.None) TakePack(it); if (_hold == Hold.Pack && _seed == it) _pos = pos; }; d.Dropped = pos => { if (_seed == it) DropPack(); return true; }; d.Cancelled = () => { if (_hold == Hold.Pack && _seed == it) { _hold = Hold.None; if (_pack != null) Destroy(_pack.gameObject); _pack = null; } }; d.Tapped = () => _bubble.Say(T("tip.plant"), 4f); if (i == 0) _firstSeed = r;
            }
        }
        private void TakePack(ItemDef it) { EndCoach(); _hold = Hold.Pack; _seed = it; _pack = FoodCraft.Build(it.Id, _set); if (_pack != null) _pack.localScale = Vector3.one * 1.25f; Audio.Sfx.Play(Audio.SfxKind.Rustle); Audio.Haptics.Light(); }
        private void DropPack() { if (_hold != Hold.Pack) return; _hold = Hold.None; if (_pack != null) Destroy(_pack.gameObject); _pack = null; if (_beds.Any(b => b.Sowing != null)) _bubble.Say(T("garden.hole_left"), 4f); else Guide(); Seeds(); }

        private void Sow(Vector3 at)
        {
            foreach (var b in _beds)
            {
                if (b.State != PlotState.Empty || b.Sowing != null && b.Sowing != _seed) continue; for (var k = 0; k < 3; k++)
                {
                    if (b.Sown[k] || Flat(b.Root.TransformPoint(GardenSet.Hole(k)) - at) > 0.25f) continue; if (b.Sowing == null) { if (Free(_seed) <= 0) return; b.Sowing = _seed; }
                    b.Sown[k] = true; Kill(ref b.Mound[k]); b.Mound[k] = GardenSet.Dimple(b.Root, true); b.Mound[k].localPosition = GardenSet.Hole(k); Bump.Play(b.Mound[k], 0.5f); Puff.Dust(b.Mound[k].position + Vector3.up * 0.05f, 0.25f, true); Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
                    if (!b.Sown.All(x => x)) return; var ok = G.Plant(b.I, _seed, App.State.Inventory) == GardenResult.Ok; b.Sowing = null; if (!ok) { b.State = (PlotState)(-1); Sync(b); return; }
                    if (G.Plots[b.I].PlantedUtcTicks == 0) G.Plots[b.I].PlantedUtcTicks = App.UtcNow.Ticks; Onboarding.Done(App.State, Onboarding.Plant); App.Save(); Sync(b); Audio.Sfx.Play(Audio.SfxKind.Success); Speak(T("garden.planted")); App.Stage.Hop(); return;
                }
            }
        }
        private static float Flat(Vector3 d) => new Vector2(d.x, d.z).magnitude;
        private void Speak(string say, string voice = null) { _bubble.Say(say, 5f); Audio.Voice.Say(voice ?? say); }

        // ------------------------------------------------------------------ dokunma

        private Vector3 Ground(Vector2 pos, float y) { var ray = Cam.ScreenPointToRay(pos); return new Plane(Vector3.up, new Vector3(0f, y, 0f)).Raycast(ray, out var k) ? ray.GetPoint(k) : _canHome; }
        private float ScreenDist(Vector2 p, Vector3 w) => Vector2.Distance(p, Cam.WorldToScreenPoint(w)) / Screen.height;

        private void Down(int id, Vector2 pos)
        {
            if (_hold != Hold.None) return; _pos = _press = pos; if (ScreenDist(pos, _can.position - Vector3.up * 0.12f) < 0.12f) { EndCoach(); _finger = id; _hold = Hold.Can; Audio.Sfx.Play(Audio.SfxKind.Splash); Audio.Haptics.Light(); return; }
            Bed best = null; var bk = 0; var d = 0.095f; foreach (var b in _beds) if (b.State == PlotState.Ready) for (var k = 0; k < 3; k++) if (b.Fruit[k] != null && !b.Picked[k]) { var s = ScreenDist(pos, b.Fruit[k].position); if (s < d) { d = s; best = b; bk = k; } }
            if (best != null) { EndCoach(); _finger = id; _hold = Hold.Pull; _bed = best; _k = bk; _stretch = 0f; _fruit = best.Fruit[bk]; Audio.Sfx.Play(Audio.SfxKind.Rustle); return; }
            d = 0.07f; foreach (var b in _beds) foreach (var w in b.Weeds) { var s = ScreenDist(pos, w.position + Vector3.up * 0.08f); if (s < d) { d = s; best = b; _fruit = w; } } if (best != null) { _finger = id; _hold = Hold.Weed; _bed = best; _stretch = 0f; _weedHome = _fruit.localPosition; Audio.Sfx.Play(Audio.SfxKind.Rustle); return; }
            if (ScreenDist(pos, _basket.position + Vector3.up * 0.2f) < 0.11f) { Bump.Play(_basket, 0.12f); return; } if (App.Stage.PetHit(pos)) { App.Stage.Hop(); return; }
            foreach (var b in _beds) { if (ScreenDist(pos, b.Root.position + Vector3.up * 0.3f) > 0.13f) continue; if (b.State == PlotState.Empty) { _bubble.Say(T(_firstSeed != null ? "tip.plant" : "garden.no_seed"), 4f); if (_firstSeed != null) Bump.Play(_firstSeed, 0.2f); } else if (b.State == PlotState.NeedsWater) { _bubble.Say(T("garden.water_tip"), 4f); Bump.Play(_can, 0.2f); } else if (b.State == PlotState.Growing) _bubble.Say(T("garden.grow_wait", Mathf.Max(1, Mathf.CeilToInt((1f - b.Grow) * SeedOf(b.I).GrowMinutes))), 4f); return; }
        }
        private void Move(int id, Vector2 pos) { if (id == _finger) _pos = pos; }
        private void Up(int id, Vector2 pos)
        {
            if (id != _finger) return; _finger = int.MinValue; var h = _hold; _hold = Hold.None; if (h == Hold.Pull && _bed.Picked[_k]) { _bed.Fruit[_k] = null; /* meyve artık yatağın değil: eşitleme uçarken silmesin */ StartCoroutine(Store(_bed, _k, _fruit)); } if (h == Hold.Pull && _bed != null && !_bed.Picked[_k] && _bed.Plant[_k] != null) _bed.Plant[_k].localScale = Vector3.one; if (h == Hold.Weed && _fruit != null) _fruit.localPosition = _weedHome; _bed = null; _fruit = null; if (h == Hold.Can) Guide();
        }

        private void Update()
        {
            var dt = Time.deltaTime; _refresh += dt; if (_refresh > 1f) { _refresh = 0f; if (Mathf.Abs(Cam.aspect - _aspect) > 0.01f) { Frame(); _basket.position = _basketAt; } foreach (var b in _beds) if (b.Sowing == null) { var was = b.State; Sync(b); if (b.State == PlotState.Ready && was == PlotState.Growing && _hold == Hold.None) Guide(); } }
            Canister(dt); if (_hold == Hold.Pack && _pack != null) { var g = Ground(_pos + Vector2.up * Screen.height * 0.05f, GardenSet.Soil); var over = OverEmpty(g); _pack.position = Vector3.Lerp(_pack.position, g + new Vector3(0.10f, 0.52f, 0f), 1f - Mathf.Exp(-22f * dt)); _pack.rotation = Quaternion.Slerp(_pack.rotation, Quaternion.Euler(-20f, 0f, over ? 118f + 9f * Mathf.Sin(Time.time * 17f) : 0f), 1f - Mathf.Exp(-12f * dt)); if (over) Sow(g); }
            if (_hold == Hold.Pull) Pull(dt); if (_hold == Hold.Weed) PullWeed(); Sway(); Drops(dt);
        }

        private bool OverEmpty(Vector3 g) { foreach (var b in _beds) if (b.State == PlotState.Empty && Flat(b.Root.position - g) < 0.95f) return true; return false; }

        /// <summary>Kap tohumun üstündeyken eğilir; her tohum kendi suyunu ister, doyunca filiz çıkar.</summary>
        private void Canister(float dt)
        {
            var held = _hold == Hold.Can; var g = held ? Ground(_pos + Vector2.up * Screen.height * 0.03f, GardenSet.Soil) : _canHome; Bed over = null; if (held) foreach (var b in _beds) if (b.State == PlotState.NeedsWater && Mathf.Abs(g.x - b.Root.position.x) < GardenSet.BedW * 0.55f && Mathf.Abs(g.z - b.Root.position.z) < GardenSet.BedD * 0.70f) over = b;
            _pour = Mathf.MoveTowards(_pour, over != null ? 1f : 0f, dt * 5f); var to = held ? g + new Vector3(0.40f, 0.62f, 0f) : _canHome; _can.position = Vector3.Lerp(_can.position, to, 1f - Mathf.Exp(-(held ? 20f : 9f) * dt)); _can.rotation = Quaternion.Euler(0f, 0f, 34f * _pour + (held ? 2f * Mathf.Sin(Time.time * 6f) : 0f)); if (_pour < 0.6f || over == null) return;
            var rose = _can.TransformPoint(new Vector3(-0.33f, 0.0f, 0f)); _emit += dt * 34f; while (_emit > 1f) { _emit -= 1f; Emit(rose + UnityEngine.Random.insideUnitSphere * 0.05f, new Vector3(UnityEngine.Random.Range(-0.35f, 0.05f), -0.4f, UnityEngine.Random.Range(-0.2f, 0.2f))); }
            for (var k = 0; k < 3; k++)
            {
                if (over.Soak[k] >= 1f || Mathf.Abs(over.Root.TransformPoint(GardenSet.Hole(k)).x - g.x) > 0.27f) continue; over.Soak[k] += dt / 0.65f; if (over.Soak[k] < 1f) return;
                over.Plant[k] = GardenSet.Plant(SeedOf(over.I).Grows, 0, over.Root); over.Plant[k].localPosition = GardenSet.Hole(k); over.Plant[k].localScale = Vector3.one * 0.7f; Bump.Play(over.Plant[k], 0.6f); Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Light(); Puff.Splash(over.Plant[k].position, 0.3f); if (over.Soak.Any(s => s < 1f)) return;
                var touring = TourStep == FeatureTours.GardenStep.Water; if (G.Water(over.I, App.UtcNow) != GardenResult.Ok) return; var mins = Math.Max(1, SeedOf(over.I).GrowMinutes); App.Save(); App.RecordActivity("plants_watered"); Audio.Sfx.Play(Audio.SfxKind.Success); App.Stage.Hop(); Sync(over); if (touring) Speak(T("garden.tour_wait", mins), T("garden.tour_wait.say")); else Speak(T("garden.watered")); return;
            }
        }

        private void Emit(Vector3 at, Vector3 v) { ref var d = ref _drops[_next]; _next = (_next + 1) % _drops.Length; d.T.gameObject.SetActive(true); d.T.position = at; d.V = v; d.Life = 0.9f; }
        private void Drops(float dt)
        {
            if (_rain > 0f) { _rain -= dt; _emit += dt * 40f; while (_emit > 1f) { _emit -= 1f; Emit((_pus != null ? _pus.position : Vector3.up * 2.4f) + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), -0.3f, UnityEngine.Random.Range(-0.5f, 0.4f)), Vector3.down * 1.4f); } if (_pus != null) { _pus.localPosition = new Vector3(Mathf.Lerp(3.4f, -3.4f, _rain / 5f), 2.35f + 0.08f * Mathf.Sin(Time.time * 2f), 0.5f); if (_rain <= 0f) { Destroy(_pus.gameObject); _pus = null; } } }
            for (var i = 0; i < _drops.Length; i++) { ref var d = ref _drops[i]; if (d.Life <= 0f) continue; d.Life -= dt; d.V += Vector3.down * 6f * dt; d.T.position += d.V * dt; if (d.Life <= 0f || d.T.position.y < GardenSet.Soil) { d.Life = 0f; d.T.gameObject.SetActive(false); } }
        }

        /// <summary>Ürün yukarı çekilir: önce gerilir, sonra "pıt" diye çıkar ve parmağı izler. Ağır olanlar (karpuz, balkabağı) daha çok çeker.</summary>
        private void Pull(float dt)
        {
            if (_fruit == null) return; var f = GardenSet.Fruit(_bed.Crop); var rest = GardenSet.Hole(_k) + f.at; if (_bed.Picked[_k]) { var w = Ground(_pos, 0.75f); _fruit.position = Vector3.Lerp(_fruit.position, w, 1f - Mathf.Exp(-20f * dt)); return; }
            var heavy = _bed.Crop == "food_watermelon" || _bed.Crop == "food_pumpkin"; var pull = (_pos - _press) / Screen.height; _stretch = Mathf.Clamp01((Mathf.Max(0f, pull.y) + Mathf.Abs(pull.x) * 0.45f) / (heavy ? 0.17f : 0.115f)); var shake = Mathf.Sin(Time.time * 38f) * 0.012f * _stretch; _fruit.localPosition = rest + new Vector3(pull.x * 0.5f + shake, 0.13f * _stretch * _stretch, 0f); _fruit.localScale = Vector3.Scale(Vector3.one * f.scale, new Vector3(1f - 0.08f * _stretch, 1f + 0.13f * _stretch, 1f - 0.08f * _stretch)); if (_bed.Plant[_k] != null) _bed.Plant[_k].localScale = new Vector3(1f, 1f + 0.10f * _stretch, 1f); if (_stretch < 1f) return;
            _bed.Picked[_k] = true; _fruit.SetParent(_set, true); _fruit.localScale = Vector3.one * f.scale; Bump.Play(_fruit, 0.25f); var root = _bed.Root.TransformPoint(GardenSet.Hole(_k)); Puff.Dust(root + Vector3.up * 0.05f, 0.5f, true); Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light(); if (_bed.Crop == "food_carrot") Kill(ref _bed.Plant[_k]); else if (_bed.Plant[_k] != null) Bump.Play(_bed.Plant[_k], 0.2f);
            if (!_bed.Picked.All(x => x)) return; var tour = TourStep == FeatureTours.GardenStep.Harvest; if (G.Harvest(_bed.I, App.UtcNow, App.Data.Item, App.State.Inventory, out _) != GardenResult.Ok) return; _bed.Got = true; Onboarding.Done(App.State, Onboarding.Harvest); if (tour) { FeatureTours.Mark(App.State, FeatureTours.GardenDone); _tourDone = true; } App.Save(); App.RecordActivity("harvests");
        }
        private bool _tourDone;

        /// <summary>İlk ikisi sepete gider; sonuncuyu Okti kapıp yer. Yatak boşalınca yeni ekime hazırdır.</summary>
        private System.Collections.IEnumerator Store(Bed b, int k, Transform fruit)
        {
            var crop = b.Crop; var last = b.Picked.All(x => x); var slot = b.InBasket.Count; if (last) b.Storing = true; else b.InBasket.Add(fruit); var from = fruit.position; var s0 = fruit.localScale; var to = last ? new Vector3(App.Stage.PetAnchor.position.x, App.Stage.PetHeight * 0.62f, App.Stage.PetAnchor.position.z - 0.55f) : _basket.position + new Vector3(slot % 2 == 0 ? -0.10f : 0.12f, 0.20f, 0f);
            for (var t = 0f; t < 1f && fruit != null; t += Time.deltaTime / 0.5f) { var e = Mathf.SmoothStep(0f, 1f, t); fruit.position = Vector3.Lerp(from, to, e) + Vector3.up * 0.85f * Mathf.Sin(e * Mathf.PI); fruit.localScale = s0 * Mathf.Lerp(1f, 0.62f, e); fruit.Rotate(0f, 260f * Time.deltaTime, 0f, Space.World); yield return null; } if (fruit == null && !last) yield break;
            if (last) { for (var i = 3; i > 0 && fruit != null; i--) { fruit.localScale = s0 * (0.2f * i); Audio.Sfx.Play(Audio.SfxKind.Tap); RealAssets.Play(App.Stage.Pet, "happy"); yield return new WaitForSeconds(0.24f); } if (fruit != null) Destroy(fruit.gameObject); App.Stage.Hop(); } else { fruit.position = to; fruit.SetParent(_basket, true); Bump.Play(_basket, 0.16f); Audio.Sfx.Play(Audio.SfxKind.Coin); }
            if (!last) yield break; if (b.Got) { b.Got = false; var name = App.Data.Item(crop)?.Name; if (_tourDone) { _tourDone = false; Speak(T("garden.tour_done")); } else Speak(T("garden.one_for_okti", GardenState.HarvestYield, name), T("garden.one_for_okti.say")); ConfettiHand.Fire(Root, Cam.WorldToScreenPoint(_basket.position + Vector3.up * 0.3f), new Vector2(0f, 900f), 14); yield return new WaitForSeconds(0.9f); }
            foreach (var c in b.InBasket) if (c != null) Destroy(c.gameObject); b.InBasket.Clear(); b.Storing = false; b.State = (PlotState)(-1); Sync(b); if (_hold == Hold.None) Guide();
        }

        private void PullWeed()
        {
            if (_fruit == null) return; var up = Mathf.Clamp01((_pos - _press).magnitude / (Screen.height * 0.07f)); _fruit.localPosition = _weedHome + Vector3.up * 0.10f * up; _fruit.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(Time.time * 30f) * up); if (up < 1f) return; var b = _bed; b.Weeds.Remove(_fruit); b.Pulled++; Puff.Dust(_fruit.position, 0.4f, true); Destroy(_fruit.gameObject); _fruit = null; _hold = Hold.None; _finger = int.MinValue; _bed = null; Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light(); if (b.Weeds.Count > 0) return;
            Weeded.Add(G.Plots[b.I].PlantedUtcTicks != 0 ? G.Plots[b.I].PlantedUtcTicks : G.Plots[b.I].WateredUtcTicks); Audio.Sfx.Play(Audio.SfxKind.Sparkle); for (var k = 0; k < 3; k++) if (b.Plant[k] != null) Bump.Play(b.Plant[k], 0.25f); Speak(T("garden.weeded"));
        }

        /// <summary>Fideler gerçek büyüme oranına göre boylanır, rüzgârda salınır; olgun ürün hafifçe nabız gibi atar.</summary>
        private void Sway()
        {
            foreach (var b in _beds) for (var k = 0; k < 3; k++)
            {
                var p = b.Plant[k]; if (p == null) continue; p.localRotation = Quaternion.Euler(2.2f * Mathf.Sin(Time.time * 1.3f + k + b.I), 40f * k + 25f * b.I, 2.6f * Mathf.Sin(Time.time * 1.7f + k * 1.4f + b.I)); if (b.State == PlotState.Growing && p.GetComponent<Bump>() == null) p.localScale = Vector3.one * (b.Stage == 0 ? Mathf.Lerp(0.7f, 1.25f, b.Grow / 0.35f) : Mathf.Lerp(0.72f, 1.12f, (b.Grow - 0.35f) / 0.65f));
                var f = b.Fruit[k]; if (f != null && !b.Picked[k] && !(_hold == Hold.Pull && f == _fruit)) { var r = GardenSet.Fruit(b.Crop); f.localPosition = GardenSet.Hole(k) + r.at; f.localScale = Vector3.one * r.scale * (1f + 0.035f * Mathf.Sin(Time.time * 3.4f + k)); }
            }
        }

        // ------------------------------------------------------------------ yağmur, rehber

        /// <summary>Hikâyenin sonunda Pus yağmur bulutu olur (bölüm 8): günde bir kez bahçenin üstünden geçip susuz ekinleri sular.</summary>
        private void PusRain()
        {
            var day = Logic.Economy.XpSystem.DayNumber(App.LocalNow); if (Logic.Story.StoryDirector.Pus(App.State.Story) != Logic.Story.PusMood.Rain || !App.State.Story.CanRain(day)) return;   // + 1: tarih bir gün geri alınınca yeniden yağmaz
            if (G.Rain(App.UtcNow) == 0) return; App.State.Story.Rained(day); App.Save(); _rain = 5f; _pus = RealAssets.EnvFootprint("res_pus", _set, 1.25f, 180f); Audio.Sfx.Play(Audio.SfxKind.Rustle); _bubble.Say(T("garden.rain"), 4f);
        }

        private void EndCoach() { if (_coach != null) { _coach.Done(); _coach = null; } }
        /// <summary>İlk kez yapılacak iş varken el gösterir: torba → çukur, kap → tohum, ürün → yukarı. Bahçe rehberi (4/6, 5/6, 6/6) aynı elleri kullanır.</summary>
        private void Guide()
        {
            EndCoach(); var step = TourStep; var label = FeatureTours.GardenLabel(step, true); Bed Find(PlotState s) => _beds.FirstOrDefault(b => StateOf(b.I) == s); var ready = Find(PlotState.Ready); var dry = Find(PlotState.NeedsWater); var empty = Find(PlotState.Empty); Vector2 At(Vector3 w) => Cam.WorldToScreenPoint(w); Vector2 Of(RectTransform r) => r != null ? RectTransformUtility.WorldToScreenPoint(null, r.position) : Vector2.zero;
            if (ready != null && ready.Fruit[1] != null && (Onboarding.Pending(App.State, Onboarding.Harvest) || step == FeatureTours.GardenStep.Harvest)) { var a = ready.Fruit[1].position; _coach = Coach.Show(Root, Onboarding.Harvest, T("tip.harvest"), TipGesture.Drag, () => At(a), () => At(a + Vector3.up * 0.75f), 99, label, null, T("tip.harvest")); Spotlight.ForDrag(_coach, () => At(a), () => At(a + Vector3.up * 0.5f), 150f); }
            else if (dry != null && (step == FeatureTours.GardenStep.Water || !App.State.Counters.Totals.ContainsKey("plants_watered"))) { var a = _canHome; var to = dry.Root.TransformPoint(GardenSet.Hole(1)); _coach = Coach.Show(Root, "garden_water", T("garden.tour_water"), TipGesture.Drag, () => At(a), () => At(to), 99, label, null, T("garden.tour_water")); Spotlight.ForDrag(_coach, () => At(a), () => At(to), 170f); }
            else if (empty != null && _firstSeed != null && (Onboarding.Pending(App.State, Onboarding.Plant) || step == FeatureTours.GardenStep.Plant)) { var to = empty.Root.TransformPoint(GardenSet.Hole(1)); var it = _firstSeed; var id = it.name; _coach = Coach.Show(Root, Onboarding.Plant, T("tip.plant"), TipGesture.Drag, () => Of(_firstSeed), () => At(to), 99, label, null, T("tip.plant"), Ui.Icon(id)); Spotlight.ForDrag(_coach, () => Of(_firstSeed), () => At(to), 160f); }
        }

        /// <summary>Ayıklama (PofiDebug garden sow|water|grow|state): önizlemede bahçeyi hızla ilerletir.</summary>
        public string DebugStep(string arg)
        {
            switch (arg) { case "sow": var all = App.Data.Items.Where(i => i.Category == ItemCategory.Seed).ToList(); foreach (var b in _beds) if (StateOf(b.I) == PlotState.Empty) { var s = all[b.I % all.Count]; App.State.Inventory.Add(s); G.Plant(b.I, s, App.State.Inventory); } break; case "water": foreach (var b in _beds) G.Water(b.I, App.UtcNow); break; case "half": foreach (var b in _beds) if (SeedOf(b.I) != null) G.Plots[b.I].WateredUtcTicks = App.UtcNow.AddMinutes(-SeedOf(b.I).GrowMinutes * 0.6).Ticks; break; case "grow": foreach (var b in _beds) if (SeedOf(b.I) != null) G.Plots[b.I].WateredUtcTicks = App.UtcNow.AddDays(-1).Ticks; break; case "seeds": foreach (var s in App.Data.Items.Where(i => i.Category == ItemCategory.Seed)) App.State.Inventory.Add(s, 3); break; case "rain": _rain = 5f; _pus = RealAssets.EnvFootprint("res_pus", _set, 1.25f, 180f); break; }
            foreach (var b in _beds) Sync(b); Seeds(); return string.Join(",", _beds.Select(b => b.State.ToString()));
        }

        private void OnDisable() { EndCoach(); if (App != null && App.Stage != null) App.Stage.EndPerform(); }      // Route önce eskiyi kapatır (OnDisable), sonra yeniyi kurar; OnDestroy kare sonunda gelir ve yeni ekranın sahnesini silerdi
    }
}
