using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kıskaç'ın dükkânının içi (23 Aralık 2026): tahta duvar, denize bakan lomboz, raflarda gerçek ürün modelleri, tezgâh, terazi, fener, ağ ve cam şamandıralar.
    /// Okti kökte (0, 0, 0), kamera −z'den bakar. Seçilen ürün tezgâhtaki döner tablada iri durur (<see cref="Show"/>).
    /// </summary>
    public sealed class ShopSet : MonoBehaviour
    {
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Quaternion R(float x, float y, float z) => Quaternion.Euler(x, y, z);
        private static float H(int i) { var x = Mathf.Sin(i * 53.3f + 2.1f) * 43758.5f; return x - Mathf.Floor(x); }
        internal const float WallZ = 3.3f; private const float Top = 1.26f; public static readonly Vector3 Plate = new Vector3(2.25f, Top + 0.13f, 1.35f);

        private Transform _item, _table, _lamp, _crab, _scale; private string _id; private float _pop = 1f, _hop, _yaw; private Vector3 _flyTo; private Transform _fly; private float _flyK;

        /// <param name="sold">Bu eşya şu an satılıyor mu (sunucu listesinde olmayan yeni eşya rafta da durmaz).</param>
        public static ShopSet Build(Transform parent, System.Func<string, bool> sold = null)
        {
            var root = new GameObject("ShopSet").transform; root.SetParent(parent, false); var s = root.gameObject.AddComponent<ShopSet>(); s.Make(root, sold); return s;
        }

        private void Make(Transform root, System.Func<string, bool> sold)
        {
            var real = Nature.On; Craft.Put(root, real ? "shop_wall_r" : "shop_wall", c => Wall(c, real)); if (real) Nature.View(root, P(2.25f, 2.42f, WallZ + 0.14f), 0.96f); Craft.Put(root, "shop_floor", Floor, null, false); Craft.Put(root, "shop_counter", Counter); Craft.Put(root, "shop_hang", Hang, Craft.Sail); Craft.Put(root, "shop_inside_barrels", Barrels);
            // raflar: gerçek ürünler (dükkânda ne satılıyorsa o durur)
            var goods = new[] { ("food_bread", -2.55f, 1.96f), ("food_honey", -1.95f, 1.96f), ("food_simit", -1.35f, 1.96f), ("clean_shampoo", -0.80f, 1.96f), ("clean_soap", -0.30f, 1.96f), ("food_pumpkin", -2.4f, 2.82f), ("seed_carrot", -1.75f, 2.82f), ("seed_strawberry", -1.30f, 2.82f), ("seed_corn", -0.85f, 2.82f), ("clean_brush", -0.3f, 2.82f), ("food_soup", 3.85f, 1.96f), ("food_banana", 4.40f, 1.96f), ("clean_sponge", 4.95f, 1.96f), ("food_watermelon", 5.55f, 1.96f), ("food_tomato", 3.95f, 2.82f), ("food_apple", 4.45f, 2.82f), ("food_corn", 4.9f, 2.82f), ("food_carrot", 5.5f, 2.82f) };
            var spare = new[] { "food_apple", "food_carrot", "food_bread", "food_corn", "food_tomato" }; var sp = 0; foreach (var (want, x, y) in goods) { var id = sold == null || sold(want) ? want : spare[sp++ % spare.Length]; var g = FoodCraft.Build(id, root); if (g == null) continue; Fit(g, 0.40f); g.localPosition = P(x, y, WallZ - 0.30f) - Vector3.up * Low(g); g.localRotation = R(0f, 180f + 30f * (H((int)(x * 10f) + 99) - 0.5f), 0f) * g.localRotation; }
            _table = Craft.Put(root, "shop_table", c => { c.With("#8E5F36", Craft.Wood).Lathe(new[] { Q(0.001f, 0f), Q(0.36f, 0f), Q(0.38f, 0.04f), Q(0.34f, 0.08f), Q(0.001f, 0.08f) }, 32); c.With("#E8C27E", Craft.Wood).Push(P(0f, 0.075f)).Lathe(new[] { Q(0.44f, 0f), Q(0.46f, 0.025f), Q(0.44f, 0.05f), Q(0.001f, 0.05f) }, 36).Pop(); c.With("#D9A93E", Craft.Shine).Push(P(0f, 0.11f), R(90f, 0f, 0f)).Ring(0.445f, 0.014f, 40, 6).Pop(); }); _table.localPosition = P(Plate.x, Top, Plate.z);
            _lamp = Craft.Put(root, "shop_lamp", Lantern); _lamp.localPosition = P(0.95f, 3.62f, 1.7f); _scale = Craft.Put(root, "shop_scale", Scale); _scale.localPosition = P(3.95f, Top, 1.45f); Craft.Put(root, "shop_pearls", Pearls).localPosition = P(1.05f, Top, 1.22f);
            _crab = RealAssets.Env("res_kiskac", root, 1.2f); if (_crab != null) { _crab.localPosition = P(3.15f, 0.80f, 2.25f); _crab.localRotation = R(0f, 192f, 0f); }
        }

        private static Bounds BoundsOf(Transform t) { var b = new Bounds(); var any = false; foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } return b; }
        private static void Fit(Transform t, float size) { var b = BoundsOf(t); var m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)); if (m > 0.001f) t.localScale *= size / m; }
        private static float Low(Transform t) => BoundsOf(t).min.y - t.position.y;

        /// <summary>Seçilen ürün tablaya konur (giyilecek şey de burada döner, Okti ayrıca üstünde dener).</summary>
        public void Show(string id)
        {
            if (_id == id) return; _id = id; if (_item != null) Destroy(_item.gameObject); _item = null; if (id == null) return; var hold = new GameObject("Item").transform; hold.SetParent(transform, false); hold.localPosition = Plate;
            var t = FoodCraft.Build(id, hold); if (t == null) t = HomeCraft.Build(id, hold); if (t == null) t = RealAssets.ItemFootprint(id, hold, 0.8f); if (t == null) { Destroy(hold.gameObject); return; } Fit(t, 0.84f); t.localPosition += P(0f, -Low(t), 0f); var b = BoundsOf(t); t.localPosition -= P(b.center.x - hold.position.x, 0f, b.center.z - hold.position.z); _item = hold; _pop = 0f; _yaw = 200f;
        }

        /// <summary>Alındı: ürün tabladan Okti'ye (ya da çantaya) uçar, Kıskaç zıplar.</summary>
        public void Sold(Vector3 to)
        {
            _hop = 1f; if (_item == null) return; if (_fly != null) Destroy(_fly.gameObject); _fly = _item; _item = null; _id = null; _flyK = 0f; _flyTo = to;
        }
        public void Nod() => _hop = Mathf.Max(_hop, 0.6f);

        private void Update()
        {
            var t = Time.time; var dt = Time.deltaTime; _pop = Mathf.MoveTowards(_pop, 1f, dt * 2.6f); _hop = Mathf.MoveTowards(_hop, 0f, dt * 1.5f); _yaw += dt * Mathf.Lerp(420f, 26f, Mathf.Clamp01(_pop * 1.4f)); if (_table != null) _table.localRotation = R(0f, _yaw, 0f);
            if (_item != null) { var s = _pop < 1f ? 1f + 0.22f * Mathf.Sin(_pop * Mathf.PI * 2.2f) * (1f - _pop) - (1f - _pop) * (1f - _pop) : 1f; _item.localScale = Vector3.one * Mathf.Max(0.01f, s); _item.localRotation = R(0f, _yaw, 0f); _item.localPosition = Plate + P(0f, 0.012f + 0.012f * Mathf.Sin(t * 1.8f)); }
            if (_fly != null) { _flyK += dt / 0.65f; var k = Mathf.Clamp01(_flyK); _fly.localPosition = Vector3.Lerp(Plate, _flyTo, k) + Vector3.up * 2.6f * k * (1f - k); _fly.localScale = Vector3.one * Mathf.Lerp(1f, 0.25f, k * k); _fly.Rotate(0f, dt * 420f, 0f); if (_flyK >= 1f) { Puff.Pop(_fly.position, 0.16f, new Color(1f, 0.9f, 0.6f)); Destroy(_fly.gameObject); _fly = null; } }
            if (_lamp != null) _lamp.localRotation = R(1.6f * Mathf.Sin(t * 0.9f), 0f, 2.2f * Mathf.Sin(t * 1.25f)); if (_scale != null) _scale.localRotation = R(0f, 8f, 0f);
            if (_crab != null) { _crab.localPosition = P(3.15f, 0.80f + 0.30f * Mathf.Abs(Mathf.Sin(_hop * Mathf.PI * 2f)) * _hop, 2.25f); _crab.localRotation = R(0f, 192f + 9f * Mathf.Sin(t * 0.7f), 3f * Mathf.Sin(t * 1.9f)); }
        }

        // ------------------------------------------------------------ oda

        private static void Wall(Craft c, bool real)
        {
            var tones = new[] { "#B98A5A", "#A97B4C", "#C39665", "#9F7245", "#B58452" }; const float wx = 2.25f, wy = 2.42f, wr = 0.80f;
            for (var i = 0; i < 15; i++) { var y = -0.05f + 0.31f * i; for (var k = 0; k < 6; k++) { var x0 = -6.4f + 2.75f * k + (i % 2 == 0 ? 0f : -1.2f); var x1 = x0 + 2.73f; var mid = y + 0.155f; var dy = Mathf.Abs(mid - wy); var cut = dy < wr + 0.05f ? Mathf.Sqrt(Mathf.Max(0f, (wr + 0.05f) * (wr + 0.05f) - dy * dy)) : 0f; void Plank(float a, float b) { if (b - a < 0.05f) return; c.With(tones[(i * 3 + k * 2) % 5], Craft.Wood).Push(P((a + b) * 0.5f, mid, WallZ + 0.012f * H(i * 7 + k))).Box(P(b - a, 0.295f, 0.06f), 0.012f).Pop(); foreach (var e in new[] { a + 0.09f, b - 0.09f }) c.With("#5E4630", Craft.Shine).Push(P(e, mid + 0.07f, WallZ - 0.032f)).Ball(P(0.014f, 0.014f, 0.008f), 7, 4).Pop(); } if (cut > 0f && x0 < wx + cut && x1 > wx - cut) { Plank(x0, Mathf.Min(x1, wx - cut)); Plank(Mathf.Max(x0, wx + cut), x1); } else Plank(x0, x1); } }
            c.With("#4A3220", Craft.Wood, 0.8f).Push(P(1.6f, 2f, WallZ + 0.26f)).Box(P(17f, 5.4f, 0.04f), 0.01f).Pop(); c.With("#A8753F", Craft.Wood).Push(P(wx, wy, WallZ - 0.045f)).Sheet(48, 3, (u, w) => { var a = -u * Mathf.PI * 2f; var r = Mathf.Lerp(wr - 0.04f, wr + 0.30f, w); return P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.02f * w); }, new Vector2(10f, 0.6f), false, (u, w) => 0.86f + 0.14f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 12f))).Pop();
            foreach (var x in new[] { -3.4f, 0.55f, 3.42f, 6.5f }) c.With("#7F5632", Craft.Wood).Push(P(x, 2.1f, WallZ - 0.09f)).Box(P(0.17f, 4.7f, 0.15f), 0.025f).Pop();
            // lomboz: pirinç çerçeve, dışarıda deniz ve gök
            if (!real) { c.With("#FFFFFF", Craft.Paint, 1f, 0.35f).Push(P(wx, wy, WallZ + 0.16f)).Sheet(40, 10, (u, w) => { var a = u * Mathf.PI * 2f; return P(Mathf.Cos(a) * 1.05f * w, Mathf.Sin(a) * 1.05f * w); }, Vector2.one, true, null, (u, w) => { var y = Mathf.Sin(u * Mathf.PI * 2f) * w; return y < -0.18f ? Color.Lerp(UI.Theme.Hex("#2F9DB8"), UI.Theme.Hex("#5CC6CC"), Mathf.InverseLerp(-0.18f, -1f, y)) : Color.Lerp(UI.Theme.Hex("#DDF2FA"), UI.Theme.Hex("#86C8F0"), Mathf.InverseLerp(-0.18f, 1f, y)); }).Pop(); for (var i = 0; i < 5; i++) c.With("#FFFFFF", Craft.Paint, 1f, 0.4f).Push(P(wx - 0.36f + 0.17f * i, wy + 0.30f + 0.05f * Mathf.Sin(i * 2f), WallZ + 0.14f)).Ball(P(0.15f, 0.085f + 0.03f * (i % 2), 0.01f), 14, 8).Pop();
            c.With("#5F9C4C", Craft.Paint, 1f, 0.2f).Push(P(wx + 0.35f, wy - 0.17f, WallZ + 0.135f)).Ball(P(0.34f, 0.11f, 0.008f), 16, 8).Pop(); }
            c.With("#D9A93E", Craft.Shine).Push(P(wx, wy, WallZ - 0.06f)).Ring(wr, 0.075f, 48, 10).Ring(wr - 0.09f, 0.03f, 48, 7).Pop(); for (var i = 0; i < 10; i++) { var a = i * 36f * Mathf.Deg2Rad; c.With("#F2D27C", Craft.Shine).Push(P(wx + Mathf.Cos(a) * wr, wy + Mathf.Sin(a) * wr, WallZ - 0.14f)).Ball(P(0.03f, 0.03f, 0.018f), 9, 6).Pop(); }
            c.With("#D9A93E", Craft.Shine).Tube(P(wx - wr + 0.1f, wy, WallZ - 0.02f), P(wx + wr - 0.1f, wy, WallZ - 0.02f), 0.022f, 0.022f, 8).Tube(P(wx, wy - wr + 0.1f, WallZ - 0.02f), P(wx, wy + wr - 0.1f, WallZ - 0.02f), 0.022f, 0.022f, 8);
            foreach (var (a, b) in new[] { (-3.1f, 0.35f), (3.6f, 6.3f) }) foreach (var y in new[] { 1.92f, 2.78f }) { c.With("#D6A768", Craft.Wood).Push(P((a + b) * 0.5f, y, WallZ - 0.30f)).Box(P(b - a, 0.06f, 0.50f), 0.016f).Pop(); c.With("#F6ECD6", Craft.Cloth).Sheet(60, 3, (u, w) => P(Mathf.Lerp(a, b, u), y - 0.02f - 0.15f * w * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * (b - a) * 5.2f))), WallZ - 0.555f), new Vector2(6f, 0.4f), true); c.With("#DE6F50", Craft.Cloth).Sheet(60, 2, (u, w) => { var e = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * (b - a) * 5.2f)); return P(Mathf.Lerp(a, b, u), y - 0.02f - 0.15f * e + 0.028f * w, WallZ - 0.558f); }, new Vector2(6f, 0.2f)); foreach (var x in new[] { a + 0.35f, b - 0.35f }) c.With("#8E5F36", Craft.Wood).Tube(new[] { P(x, y - 0.42f, WallZ - 0.05f), P(x, y - 0.24f, WallZ - 0.16f), P(x, y - 0.03f, WallZ - 0.44f) }, k => 0.032f, 7); }
        }
        private static void Floor(Craft c)
        {
            c.With("#4A3220", Craft.Wood, 0.8f).Push(P(1f, -0.08f, 1f)).Box(P(17f, 0.02f, 10f), 0.005f).Pop();
            for (var i = 0; i < 36; i++) { var x = -7.48f + 0.47f * i; for (var k = 0; k < 3; k++) { var z = -3.2f + 2.5f * k + (i % 2 == 0 ? 0f : -1.1f); c.With(i % 3 == 0 ? "#C79A68" : i % 3 == 1 ? "#B98956" : "#D2A874", Craft.Wood, 0.92f + 0.1f * H(i * 3 + k)).Push(P(x, -0.03f, z + 1.24f), R(0f, 90f, 0f)).Box(P(2.47f, 0.06f, 0.455f), 0.01f).Pop(); } }
            c.Push(P(0f, 0.012f, 0f)); var ring = new[] { "#E8C98C", "#DE6F50", "#F6ECD6", "#4FA6B0", "#E8C98C" }; for (var i = 0; i < 9; i++) c.With(ring[i % 5], Craft.Weave).Push(Vector3.zero, R(90f, 0f, 0f)).Ring(0.10f + 0.115f * i, 0.062f, 52, 5).Pop(); c.Pop();
        }

        private static void Counter(Craft c)
        {
            for (var i = 0; i < 17; i++) c.With(i % 3 == 0 ? "#5BB0B4" : i % 3 == 1 ? "#4FA2A8" : "#69BDBE", Craft.Wood).Push(P(0.75f + 0.275f * i, 0.60f, 0.98f)).Box(P(0.262f, 1.16f, 0.06f), 0.018f).Pop(); foreach (var y in new[] { 0.10f, 1.08f }) c.With("#8E5F36", Craft.Wood).Push(P(2.95f, y, 0.94f)).Box(P(4.75f, 0.13f, 0.07f), 0.02f).Pop();
            c.With("#E0B376", Craft.Wood).Push(P(2.95f, Top - 0.045f, 1.42f)).Box(P(5.0f, 0.09f, 1.15f), 0.03f).Pop(); c.With("#C7925A", Craft.Wood).Push(P(2.95f, Top - 0.045f, 0.835f)).Box(P(5.04f, 0.115f, 0.05f), 0.022f).Pop();
            for (var i = 0; i < 8; i++) { var x = 0.95f + 0.57f * i; c.With(i % 2 == 0 ? "#F6ECD6" : "#FFD9B8", Craft.Shine).Push(P(x, 0.62f, 0.925f), R(0f, 0f, 0f)); for (var k = 0; k < 7; k++) { var a = (-60f + 20f * k) * Mathf.Deg2Rad; c.Tube(P(0f, -0.07f, 0f), P(Mathf.Sin(a) * 0.13f, -0.07f + Mathf.Cos(a) * 0.16f, 0.004f), 0.016f, 0.030f, 7); } c.Pop(); }
        }
        private static void Barrels(Craft c)
        {
            foreach (var (x, z, s) in new[] { (-2.0f, 1.55f, 1f), (-2.95f, 1.15f, 0.9f) }) { c.Push(P(x, 0f, z), R(0f, x * 40f, 0f), Vector3.one * s); for (var i = 0; i < 14; i++) { var a = i * 360f / 14f; c.With(i % 2 == 0 ? "#B07C48" : "#9C6B3A", Craft.Wood).Push(Vector3.zero, R(0f, a, 0f)).Sheet(3, 10, (u, w) => { var r = 0.40f + 0.10f * Mathf.Sin(w * Mathf.PI); var b = (u - 0.5f) * 25f * Mathf.Deg2Rad; return P(Mathf.Sin(b) * r, w * 0.98f, -Mathf.Cos(b) * r); }, new Vector2(0.4f, 2f), false, (u, w) => 0.78f + 0.22f * Mathf.Sin(u * Mathf.PI)).Pop(); } foreach (var y in new[] { 0.16f, 0.82f }) c.With("#6E6A64", Craft.Shine).Push(P(0f, y), R(90f, 0f, 0f)).Ring(0.465f, 0.022f, 36, 6).Pop(); c.With("#7A5230", Craft.Wood).Push(P(0f, 0.86f)).Ball(P(0.40f, 0.05f, 0.40f), 20, 6).Pop(); for (var i = 0; i < 16; i++) { var a = i * 137.5f * Mathf.Deg2Rad; var r = 0.085f * Mathf.Sqrt(i); var red = x > -2.5f; c.With(red ? (i % 4 == 0 ? "#F0B04A" : "#D9483B") : (i % 3 == 0 ? "#F2A33C" : "#F6B955"), Craft.Shine).Push(P(Mathf.Cos(a) * r, 0.98f + 0.12f * (1f - r * 2.6f), Mathf.Sin(a) * r)).Ball(P(0.115f, 0.105f, 0.115f), 13, 9).Pop(); c.With("#6B8E3C", Craft.Cloth).Leaf(P(Mathf.Cos(a) * r, 1.08f + 0.12f * (1f - r * 2.6f), Mathf.Sin(a) * r), P(0.6f, 0.7f, 0.2f).normalized, Vector3.up, 0.09f, 0.03f, 0.4f, 3); } c.Pop(); }
        }

        /// <summary>Tavandan sarkanlar: kiriş, palmiye saçağı, balık ağı, cam şamandıralar, bayrak dizisi.</summary>
        private static void Hang(Craft c)
        {
            foreach (var z in new[] { 0.7f, 2.3f }) c.With("#7F5632", Craft.Wood).Push(P(1.6f, 3.78f, z)).Box(P(11.5f, 0.20f, 0.20f), 0.03f).Pop(); for (var i = 0; i < 120; i++) { var x = -4.2f + 0.098f * i; c.With(i % 3 == 0 ? "#C9A45C" : i % 3 == 1 ? "#DDBB74" : "#B48F4C", Craft.Weave).Leaf(P(x, 3.70f, 0.62f), P(0.10f * Mathf.Sin(i * 1.7f), -1f, -0.18f).normalized, Vector3.back, 0.46f + 0.22f * H(i), 0.055f, 0.12f, 3); }
            float Net(float x) => 3.58f - 0.62f * Mathf.Sin(Mathf.Clamp01((x + 3.3f) / 3.4f) * Mathf.PI); for (var k = 0; k < 9; k++) { var pts = new Vector3[17]; for (var i = 0; i < 17; i++) { var x = -3.3f + 3.4f * i / 16f; pts[i] = P(x, Mathf.Lerp(3.62f, Net(x), k / 8f), 2.18f - 0.10f * k / 8f); } c.With("#D9C79A", Craft.Weave).Tube(pts, q => 0.009f, 4); } for (var i = 1; i < 22; i++) { var x = -3.3f + 3.4f * i / 22f; c.With("#D9C79A", Craft.Weave).Tube(P(x, 3.62f, 2.18f), P(x + 0.05f, Net(x), 2.08f), 0.008f, 0.008f, 4); }
            foreach (var (x, y, col, r) in new[] { (-2.7f, 2.98f, "#7CC9B4", 0.155f), (-1.75f, 2.82f, "#8FC7E8", 0.185f), (-0.75f, 2.95f, "#F2C46A", 0.14f) }) { c.With(col, Craft.Shine, 1f, 0.08f).Push(P(x, y, 1.92f)).Ball(P(r, r, r), 20, 13).Pop(); c.With("#C9A45C", Craft.Weave).Push(P(x, y, 1.92f)).Ring(r * 1.03f, 0.011f, 28, 5).Push(Vector3.zero, R(0f, 90f, 0f)).Ring(r * 1.03f, 0.011f, 28, 5).Pop().Pop().Tube(P(x, y + r, 1.92f), P(x, y + r + 0.35f, 2.05f), 0.011f, 0.011f, 5); }
            var flag = new[] { "#F2845C", "#F6D26B", "#6CC0B8", "#F6ECD6" }; float Sag(float k) => 3.52f - 0.34f * 4f * k * (1f - k); for (var i = 0; i < 15; i++) { var k = (i + 0.5f) / 15f; var x = Mathf.Lerp(0.7f, 6.6f, k); var y = Sag(k); c.With(flag[i % 4], Craft.Cloth).Sheet(4, 4, (u, w) => P(x + (u - 0.5f) * 0.27f * (1f - w), y - 0.31f * w, 2.02f - 0.03f * Mathf.Sin(w * 3f + i)), new Vector2(0.5f, 0.5f), true); } var rope = new Vector3[25]; for (var i = 0; i < 25; i++) rope[i] = P(Mathf.Lerp(0.55f, 6.75f, i / 24f), Sag(i / 24f), 2.02f); c.With("#C9A45C", Craft.Weave).Tube(rope, k => 0.013f, 5);
        }
        private static void Lantern(Craft c)
        {
            c.With("#6E5A40", Craft.Weave).Tube(P(0f, 0.15f), P(0f, -0.42f), 0.014f, 0.014f, 6); c.With("#C9963A", Craft.Shine).Push(P(0f, -0.50f)).Lathe(new[] { Q(0.001f, 0.09f), Q(0.07f, 0.06f), Q(0.17f, 0f), Q(0.17f, -0.03f) }, 24).Pop(); c.With("#FFE3A0", Craft.Paint, 1f, 0.75f).Push(P(0f, -0.68f)).Ball(P(0.125f, 0.15f, 0.125f), 18, 12).Pop(); for (var i = 0; i < 6; i++) { var a = i * 60f * Mathf.Deg2Rad; c.With("#C9963A", Craft.Shine).Tube(new[] { P(Mathf.Cos(a) * 0.15f, -0.52f, Mathf.Sin(a) * 0.15f), P(Mathf.Cos(a) * 0.17f, -0.68f, Mathf.Sin(a) * 0.17f), P(Mathf.Cos(a) * 0.14f, -0.84f, Mathf.Sin(a) * 0.14f) }, k => 0.010f, 5); } c.Push(P(0f, -0.90f)).Lathe(new[] { Q(0.15f, 0.06f), Q(0.17f, 0.03f), Q(0.12f, 0f), Q(0.001f, 0f) }, 24).Pop();
        }

        /// <summary>Pirinç terazi: iki kefe, birinde inciler.</summary>
        private static void Scale(Craft c)
        {
            c.With("#8E5F36", Craft.Wood).Box(P(0.52f, 0.07f, 0.28f), 0.02f); c.With("#D9A93E", Craft.Shine).Tube(P(0f, 0.03f), P(0f, 0.66f), 0.030f, 0.022f, 12).Push(P(0f, 0.68f)).Ball(P(0.045f, 0.045f, 0.045f), 14, 9).Pop().Tube(new[] { P(-0.36f, 0.56f), P(-0.18f, 0.63f), P(0f, 0.64f), P(0.18f, 0.65f), P(0.36f, 0.62f) }, k => 0.018f, 8); foreach (var (x, y) in new[] { (-0.36f, 0.56f), (0.36f, 0.62f) }) { for (var i = 0; i < 3; i++) { var a = (i * 120f + 30f) * Mathf.Deg2Rad; c.With("#B98A2E", Craft.Shine).Tube(P(x, y), P(x + Mathf.Cos(a) * 0.15f, y - 0.32f, Mathf.Sin(a) * 0.15f), 0.006f, 0.006f, 4); } c.With("#E8BE58", Craft.Shine).Push(P(x, y - 0.37f)).Lathe(new[] { Q(0.001f, 0f), Q(0.10f, 0.012f), Q(0.165f, 0.055f), Q(0.155f, 0.058f), Q(0.09f, 0.022f), Q(0.001f, 0.012f) }, 28).Pop(); }
            for (var i = 0; i < 5; i++) { var a = i * 72f * Mathf.Deg2Rad; c.With("#F4EFF6", Craft.Shine, 1f, 0.06f).Push(P(-0.36f + Mathf.Cos(a) * 0.055f, 0.245f, Mathf.Sin(a) * 0.055f)).Ball(P(0.036f, 0.036f, 0.036f), 11, 8).Pop(); }
        }
        /// <summary>Tezgâhtaki istiridye: Kıskaç'ın inci kutusu.</summary>
        private static void Pearls(Craft c)
        {
            foreach (var up in new[] { false, true }) c.With(up ? "#E8A6A0" : "#F0C0B4", Craft.Shine).Push(P(0f, up ? 0.07f : 0.05f, up ? 0.15f : 0f), R(up ? -62f : 0f, 0f, 0f)).Sheet(30, 8, (u, w) => { var a = Mathf.Lerp(-20f, 200f, u) * Mathf.Deg2Rad; var r = 0.27f * w * (1f + 0.05f * Mathf.Cos(u * 70f) * w); return P(Mathf.Cos(a) * r, (up ? 0.09f : -0.05f) * (1f - w * w), -Mathf.Sin(a) * r * (up ? -0.9f : 0.9f) + (up ? 0f : 0.12f)); }, new Vector2(3f, 1f), true, (u, w) => 0.86f + 0.14f * Mathf.Cos(u * 70f)).Pop(); for (var i = 0; i < 11; i++) { var a = i * 137.5f * Mathf.Deg2Rad; var r = 0.05f * Mathf.Sqrt(i); c.With(i % 4 == 0 ? "#F6E2E8" : "#F7F3EE", Craft.Shine, 1f, 0.05f).Push(P(Mathf.Cos(a) * r, 0.085f + 0.035f * (1f - r * 5f), Mathf.Sin(a) * r * 0.8f)).Ball(P(0.042f, 0.042f, 0.042f), 12, 8).Pop(); }
        }

        public static void Preview_shop(Transform t) { var s = Build(t); s.Show("food_honey"); s._pop = 1f; s.Update(); }
    }
}
