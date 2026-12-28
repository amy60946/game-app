using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Bahçenin içi (23 Aralık 2026; eski kart ızgarasının yerine): tahta kenarlı altı yatak, çit, seracık, korkuluk, arı kovanı, su kabağı.
    /// Bitkiler büyümenin gerçek oranına göre boylanır; olgun ürün <see cref="FoodCraft"/>'taki yiyeceğin kendisidir.
    /// </summary>
    public static class GardenSet
    {
        private const string Oak = "#9C6A3C", Dark = "#6E4526", Pale = "#C79A63", Rope = "#CDAE78", Leafy = "#5E9E54", Lime = "#86C06A", Coral = "#DE6F50", Sea = "#3E8F9A", Sun = "#F0B84A", Cream = "#F6ECD6";
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Quaternion R(float x, float y, float z) => Quaternion.Euler(x, y, z);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);
        private static float H(int i) { var x = Mathf.Sin(i * 73.1f + 0.9f) * 43758.5f; return x - Mathf.Floor(x); }

        public const float BedW = 1.62f, BedD = 1.02f, Soil = 0.27f;
        /// <summary>Yatağın yeri: üç sütun, iki sıra (0–2 ön, 3–5 arka).</summary>
        public static Vector3 BedAt(int i, float spread = 1f) => P((i % 3 - 1) * 2.02f * spread, 0f, i < 3 ? -0.55f : 1.15f);
        /// <summary>Yataktaki üç çukurun yatak içindeki yeri.</summary>
        public static Vector3 Hole(int k) => P((k - 1) * 0.50f, Soil + 0.015f, k == 1 ? 0.10f : -0.06f);

        public static Transform Bed(Transform parent, bool wet) => Craft.Put(parent, wet ? "garden_bed_wet" : "garden_bed", c =>
        {
            for (var y = 0; y < 2; y++) { var h = 0.075f + 0.145f * y; foreach (var z in new[] { -1f, 1f }) c.With(H(y * 7 + (z > 0f ? 1 : 0)) > 0.5f ? "#A87444" : "#B98450", Craft.Wood).Push(P(0f, h, z * BedD * 0.5f), R(0f, 0f, 0.5f * (H(y + 3) - 0.5f))).Box(P(BedW + 0.10f, 0.138f, 0.075f), 0.018f).Pop(); foreach (var x in new[] { -1f, 1f }) c.With(H(y * 5 + (x > 0f ? 2 : 6)) > 0.5f ? "#A06D3E" : "#B98450", Craft.Wood).Push(P(x * BedW * 0.5f, h, 0f)).Box(P(0.075f, 0.138f, BedD - 0.05f), 0.018f).Pop(); }
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) { c.With(Dark, Craft.Wood).Tube(P(x * (BedW * 0.5f + 0.02f), -0.05f, z * (BedD * 0.5f + 0.01f)), P(x * (BedW * 0.5f + 0.02f), 0.36f, z * (BedD * 0.5f + 0.01f)), 0.062f, 0.056f, 9); c.With(Pale, Craft.Wood).Push(P(x * (BedW * 0.5f + 0.02f), 0.365f, z * (BedD * 0.5f + 0.01f))).Ball(P(0.058f, 0.016f, 0.058f), 10, 5).Pop(); }
            // toprak: üç sıra tümsek, nemliyken koyu
            c.With("#FFFFFF", Craft.Soil).Sheet(34, 22, (u, w) => { var x = (u - 0.5f) * (BedW - 0.06f); var z = (w - 0.5f) * (BedD - 0.06f); var e = Mathf.Min(1f, Mathf.Min(0.5f - Mathf.Abs(u - 0.5f), 0.5f - Mathf.Abs(w - 0.5f)) * 9f); return P(x, Soil - 0.05f + 0.05f * e + 0.020f * Mathf.Sin(z * 21f) * e + 0.012f * Mathf.Sin(x * 23f + z * 11f) * Mathf.Sin(z * 31f - x * 7f), z); }, new Vector2(2f, 1.4f), false, (u, w) => 0.88f + 0.14f * Mathf.Sin((w - 0.5f) * (BedD - 0.06f) * 21f), (u, w) => { var k = H((int)(u * 34f) * 31 + (int)(w * 22f)); return wet ? Color.Lerp(UI.Theme.Hex("#4E3220"), UI.Theme.Hex("#66432A"), k) : Color.Lerp(UI.Theme.Hex("#8E6440"), UI.Theme.Hex("#A87C52"), k); });
            for (var i = 0; i < 12; i++) c.With(wet ? "#5A3C28" : "#A98660", Craft.Soil).Push(P((H(i) - 0.5f) * 1.4f, Soil + 0.012f, (H(i + 20) - 0.5f) * 0.82f), R(0f, i * 40f, 0f)).Ball(P(0.022f + 0.014f * H(i + 40), 0.013f, 0.020f), 7, 5).Pop();
        }, null);

        /// <summary>Ekim çukuru; dolunca üstü kapanır (tümsek).</summary>
        public static Transform Dimple(Transform parent, bool sown) => Craft.Put(parent, sown ? "garden_sown" : "garden_dimple", c =>
        {
            if (sown) { c.With("#7A5436", Craft.Stone).Ball(P(0.115f, 0.050f, 0.100f), 16, 7, q => 1f + 0.08f * Mathf.Sin(q.x * 11f) * Mathf.Cos(q.z * 9f)); return; }
            c.With("#5A3A24", Craft.Stone, 0.75f).Push(P(0f, 0.008f)).Ball(P(0.092f, 0.010f, 0.080f), 18, 5).Pop(); c.With("#B08258", Craft.Stone).Push(P(0f, 0.010f), Flat).Ring(0.108f, 0.026f, 20, 6).Pop();
        }, null, false);

        private static void Frond(Craft c, Vector3 at, Vector3 dir, float len, float leaf, int n, string a, string b)
        {
            c.With("#5C9A42", Craft.Cloth).Tube(new[] { at, at + dir * len * 0.5f + P(0f, len * 0.06f), at + dir * len }, k => 0.012f * (1f - 0.5f * k), 5, false, false); var side = Vector3.Cross(dir, P(0.21f, 0.2f, 1f)).normalized; for (var k = 1; k <= n; k++) foreach (var s in new[] { -1f, 1f }) c.With(k % 2 == 0 ? a : b, Craft.Cloth).Leaf(at + dir * len * k / (n + 0.4f), (dir * 0.8f + side * s).normalized, Vector3.Cross(side, dir), leaf * (1.15f - 0.4f * k / n), leaf * 0.42f, 0.5f, 4);
        }

        /// <summary>Bitki, boy 1'e göre: 0 fide, 1 orta, 2 olgun yapraklar (ürün ayrı konur, <see cref="Fruits"/>).</summary>
        /// <summary>Bahçedeki ekin. Mısır, çilek ve domatesin gerçek görünümlü modeli var (Env/ek_*, 28 Aralık 2026); ötekiler ve tohum hâli kodla örülür.</summary>
        public static Transform Plant(string crop, int stage, Transform parent)
        {
            if (stage <= 0) return Drawn(crop, stage, parent);
            var root = new GameObject("bitki").transform; root.SetParent(parent, false);
            if (RealAssets.EnvScaled(crop.Replace("food_", "ek_"), root, stage == 2 ? 1f : 0.66f) != null) return root;
            Object.DestroyImmediate(root.gameObject); return Drawn(crop, stage, parent);
        }

        private static Transform Drawn(string crop, int stage, Transform parent) => Craft.Put(parent, "plant_" + crop + stage, c =>
        {
            if (stage == 0) { c.With("#7FBE58", Craft.Cloth).Tube(new[] { P(0f, -0.02f), P(0.012f, 0.07f), P(0f, 0.13f) }, k => 0.011f, 6); foreach (var s in new[] { -1f, 1f }) c.With("#8FD068", Craft.Cloth).Leaf(P(0f, 0.125f), P(s, 0.55f, -0.15f).normalized, Vector3.up, 0.135f, 0.062f, 0.5f, 6); c.With("#A6DE7C", Craft.Cloth).Leaf(P(0f, 0.13f), P(0.1f, 1f, 0.35f).normalized, Vector3.back, 0.075f, 0.032f, 0.3f, 4); return; }
            var big = stage == 2 ? 1f : 0.66f; switch (crop)
            {
                case "food_carrot": for (var i = 0; i < (stage == 2 ? 11 : 7); i++) { var t = i * 137.5f * Mathf.Deg2Rad; Frond(c, P(0f, 0f), P(Mathf.Cos(t) * 0.52f, 1f, Mathf.Sin(t) * 0.52f).normalized, 0.40f * big * (0.8f + 0.35f * H(i)), 0.085f, 5, "#5FA848", "#7CC05C"); } if (stage == 2) c.With("#EE8232", Craft.Cloth).Push(P(0f, 0.005f)).Ball(P(0.082f, 0.045f, 0.082f), 16, 7).Pop(); break;
                case "food_corn": var h = 0.98f * big; c.With("#7DB352", Craft.Cloth).Tube(new[] { P(0f, -0.02f), P(0.012f, h * 0.5f), P(0f, h) }, k => Mathf.Lerp(0.034f, 0.016f, k), 8); for (var i = 0; i < 8; i++) { var t = i * 150f * Mathf.Deg2Rad; c.With(i % 2 == 0 ? "#67A948" : "#83C15C", Craft.Cloth).Leaf(P(0f, h * (0.10f + 0.105f * i)), P(Mathf.Cos(t), 0.95f, Mathf.Sin(t)).normalized, Vector3.up, 0.42f * big, 0.062f, 1.15f, 9); } c.With("#E8CF8A", Craft.Cloth); for (var i = 0; i < 7; i++) { var t = i * 51f * Mathf.Deg2Rad; c.Tube(P(0f, h), P(Mathf.Cos(t) * 0.07f, h + 0.13f * big, Mathf.Sin(t) * 0.07f), 0.009f, 0.005f, 5); } break;
                case "food_tomato": case "food_strawberry":
                    var low = crop == "food_strawberry"; if (!low) { c.With(Pale, Craft.Wood).Tube(P(0.03f, -0.05f, 0.03f), P(0.03f, 0.86f, 0.03f), 0.018f, 0.015f, 7); c.With("#6FA548", Craft.Cloth).Tube(new[] { P(0f, -0.02f), P(-0.02f, 0.25f * big), P(0.02f, 0.52f * big), P(0f, 0.76f * big) }, k => Mathf.Lerp(0.024f, 0.012f, k), 7); c.With(Rope, Craft.Weave).Push(P(0.015f, 0.44f * big, 0.015f), Flat).Ring(0.034f, 0.007f, 12, 4).Pop(); }
                    for (var i = 0; i < (low ? 9 : 11); i++) { var t = i * 137.5f * Mathf.Deg2Rad; var y = low ? 0.02f : (0.10f + 0.060f * i) * big; var d = P(Mathf.Cos(t), low ? 0.75f : 0.45f, Mathf.Sin(t)).normalized; var len = (low ? 0.20f : 0.17f) * big; c.With("#6FA548", Craft.Cloth).Tube(P(0f, y), P(0f, y) + d * len, 0.009f, 0.007f, 5, false); for (var k = -1; k <= 1; k++) { var dd = (d + Vector3.Cross(Vector3.up, d) * k * 0.8f + P(0f, low ? -0.25f : 0f)).normalized; c.With((i + k) % 2 == 0 ? "#58A04A" : "#76BC5E", Craft.Cloth).Leaf(P(0f, y) + d * len, dd, Vector3.up, 0.155f * big, 0.080f, 0.55f, 6); } }
                    if (stage == 1) for (var i = 0; i < 4; i++) { var t = i * 97f * Mathf.Deg2Rad; var o = P(Mathf.Cos(t) * 0.17f, low ? 0.17f : 0.22f + 0.10f * i, Mathf.Sin(t) * 0.15f - 0.03f); c.With(low ? "#FFFFFF" : "#FFE27A", Craft.Cloth); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.Push(o + P(Mathf.Cos(b) * 0.024f, Mathf.Sin(b) * 0.024f, 0f)).Ball(P(0.018f, 0.018f, 0.009f), 7, 5).Pop(); } c.With("#F0B84A", Craft.Paint).Push(o + P(0f, 0f, -0.008f)).Ball(P(0.013f, 0.013f, 0.009f), 6, 4).Pop(); } break;
                default: // karpuz ve balkabağı: yerde uzayan sarmaşık
                    for (var i = 0; i < 4; i++) { var t = (i * 90f + 35f) * Mathf.Deg2Rad; var o = P(Mathf.Cos(t), 0f, Mathf.Sin(t) * 0.7f); var len = 0.34f * big; var v = new[] { P(0f, 0.01f), o * len * 0.4f + P(0f, 0.07f), o * len * 0.8f + P(0.03f, 0.04f), o * len + P(0.05f, 0.05f) }; c.With("#6FA548", Craft.Cloth).Tube(v, k => 0.013f, 6, false); for (var k = 0; k < 3; k++) { var at = Vector3.Lerp(v[0], v[3], 0.25f + 0.35f * k) + P(0f, 0.06f); var a = (i * 90f + k * 130f) * Mathf.Deg2Rad; c.With("#6FA548", Craft.Cloth).Tube(at - P(0f, 0.05f), at + P(0f, 0.04f), 0.007f, 0.006f, 4, false); for (var q = -1; q <= 1; q++) { var dd = P(Mathf.Cos(a + q * 0.85f), 0.42f, Mathf.Sin(a + q * 0.85f)).normalized; c.With((k + q) % 2 == 0 ? "#5BA24C" : "#79BD5E", Craft.Cloth).Leaf(at + P(0f, 0.03f), dd, Vector3.up, 0.165f * big, 0.095f, 0.5f, 6); } } }
                    if (stage == 1) foreach (var x in new[] { -0.16f, 0.14f }) { for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.With("#FFD24E", Craft.Cloth).Leaf(P(x, 0.13f, -0.08f), P(Mathf.Cos(b), 0.9f, Mathf.Sin(b)).normalized, Vector3.up, 0.075f, 0.038f, 0.5f, 4); } } break;
            }
        }, null);

        /// <summary>Olgun ürünün bitkideki yeri ve boyu (çekilecek/koparılacak yiyecek modeli).</summary>
        public static (Vector3 at, float scale, Quaternion rot) Fruit(string crop) => crop == "food_carrot" ? (P(0f, -0.10f), 0.78f, R(0f, 0f, 38f)) : crop == "food_corn" ? (P(0.075f, 0.56f, -0.05f), 0.72f, R(0f, 0f, 2f)) : crop == "food_tomato" ? (P(-0.04f, 0.40f, -0.14f), 0.56f, R(6f, 20f, 0f)) : crop == "food_strawberry" ? (P(0.03f, 0.13f, -0.17f), 0.60f, R(-14f, 0f, 8f)) : crop == "food_watermelon" ? (P(0f, 0.12f, -0.12f), 0.62f, R(0f, 0f, 0f)) : (P(0f, 0.13f, -0.12f), 0.88f, R(0f, 30f, 0f));

        /// <summary>Tarladaki bütün karpuz (dilimi mutfakta).</summary>
        public static Transform Melon(Transform parent) => Craft.Put(parent, "garden_melon", c => { c.With("#FFFFFF", Craft.Shine).Sheet(44, 18, (u, w) => { var t = -u * 2f * Mathf.PI; var a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, w); return P(Mathf.Cos(t) * 0.21f * Mathf.Cos(a), Mathf.Sin(a) * 0.185f, Mathf.Sin(t) * 0.21f * Mathf.Cos(a)); }, Vector2.one, true, (u, w) => 0.82f + 0.22f * w, (u, w) => Mathf.Sin(u * 16f * Mathf.PI + 0.9f * Mathf.Sin(w * 26f)) > 0.05f ? UI.Theme.Hex("#2F7A3A") : UI.Theme.Hex("#8ECB5E")); c.With("#7A8A3C", Craft.Wood).Tube(new[] { P(0f, 0.175f), P(0.02f, 0.225f), P(0.06f, 0.235f) }, k => 0.012f, 6); });

        /// <summary>Sulama kabı: ağzı −x yönünde, kulbu üstte; elde tutma noktası orijin.</summary>
        public static Transform Can(Transform parent) => Craft.Put(parent, "garden_can", c =>
        {
            c.Push(P(0.10f, -0.16f)); c.With(Sea, Craft.Shine).Lathe(new[] { Q(0.001f, -0.16f), Q(0.165f, -0.16f), Q(0.172f, -0.13f), Q(0.150f, 0.10f), Q(0.158f, 0.115f), Q(0.132f, 0.115f), Q(0.128f, 0.02f) }, 26); c.With("#9BE2EC", Craft.Shine, 1.05f, 0.2f).Push(P(0f, 0.05f)).Ball(P(0.13f, 0.006f, 0.13f), 20, 4).Pop(); foreach (var y in new[] { -0.125f, 0.085f }) c.With("#C9973E", Craft.Shine).Push(P(0f, y), Flat).Ring(y < 0f ? 0.172f : 0.153f, 0.009f, 26, 5).Pop(); c.With(Sea, Craft.Shine).Tube(new[] { P(-0.13f, -0.08f), P(-0.25f, -0.02f), P(-0.36f, 0.10f), P(-0.40f, 0.135f) }, k => Mathf.Lerp(0.045f, 0.026f, k), 10); c.With("#C9973E", Craft.Shine).Push(P(-0.415f, 0.150f), R(0f, 0f, 48f)).Lathe(new[] { Q(0.026f, -0.02f), Q(0.066f, 0.03f), Q(0.066f, 0.042f), Q(0.001f, 0.050f) }, 18).Pop(); c.With(Oak, Craft.Wood).Tube(new[] { P(0.12f, 0.10f), P(0.10f, 0.26f), P(-0.02f, 0.29f), P(-0.12f, 0.24f), P(-0.13f, 0.10f) }, k => 0.020f, 8); for (var i = 0; i < 3; i++) { c.With(i == 1 ? "#FFE27A" : "#FFC4D2", Craft.Cloth); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.Push(P(-0.07f + 0.07f * i + Mathf.Cos(b) * 0.021f, -0.03f + 0.02f * (i % 2) + Mathf.Sin(b) * 0.021f, -0.160f + 0.012f * Mathf.Abs(i - 1))).Ball(P(0.016f, 0.016f, 0.008f), 7, 5).Pop(); } } c.Pop();
        });

        /// <summary>Toplama sepeti.</summary>
        public static Transform Basket(Transform parent) => Craft.Put(parent, "garden_basket", c =>
        {
            c.Fine = 2f; c.With("#D9B06E", Craft.Weave).Lathe(new[] { Q(0.001f, 0.02f), Q(0.24f, 0f), Q(0.31f, 0.13f), Q(0.34f, 0.26f), Q(0.36f, 0.29f), Q(0.32f, 0.30f), Q(0.29f, 0.24f), Q(0.25f, 0.08f), Q(0.001f, 0.06f) }, 28); c.With(Coral, Craft.Weave).Push(P(0f, 0.20f), Flat).Ring(0.332f, 0.016f, 30, 5).Pop(); c.With("#C49A58", Craft.Weave).Tube(new[] { P(-0.34f, 0.26f), P(-0.27f, 0.52f), P(0f, 0.63f), P(0.27f, 0.52f), P(0.34f, 0.26f) }, k => 0.024f, 8); c.With("#F6ECD6", Craft.Cloth); for (var i = 0; i < 9; i++) { var t = i * 40f * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(t) * 0.20f, 0.12f, Mathf.Sin(t) * 0.20f)).Ball(P(0.12f, 0.05f, 0.10f), 9, 6).Pop(); }
        });

        /// <summary>Tarlada biten yabani ot: yukarı çekilince çıkar.</summary>
        public static Transform Weed(Transform parent) => Craft.Put(parent, "garden_weed", c => { for (var i = 0; i < 7; i++) { var t = i * 51f * Mathf.Deg2Rad; c.With(i % 2 == 0 ? "#8A9A4A" : "#A8B45C", Craft.Cloth).Leaf(P(0f, 0f), P(Mathf.Cos(t) * 0.7f, 1f, Mathf.Sin(t) * 0.7f).normalized, Vector3.up, 0.20f + 0.06f * H(i), 0.035f, 0.8f, 5); } c.With("#D8C8A0", Craft.Cloth); for (var i = 0; i < 4; i++) c.Tube(new[] { P(0f, 0f), P(0.03f * (i - 1.5f), -0.06f), P(0.05f * (i - 1.5f), -0.12f - 0.02f * H(i)) }, k => 0.007f * (1f - 0.6f * k), 4, false); });

        // ---------------------------------------------------------------- çevre

        public static Transform Build(Transform parent)
        {
            var root = new GameObject("GardenSet").transform; root.SetParent(parent, false); if (Nature.On) root.gameObject.AddComponent<RealGarden>().Make(root); else Craft.Put(root, "garden_ground", Ground, null, false); Craft.Put(root, "garden_fence", Fence); Craft.Put(root, "garden_house", Greenhouse).localPosition = P(-3.7f, 0f, 3.6f); Craft.Put(root, "garden_scare", Scarecrow, Craft.Sail).localPosition = P(-0.75f, 0f, 3.05f); var h = Craft.Put(root, "garden_hive", Hive); h.localPosition = P(3.65f, 0f, 3.0f); Craft.Put(root, "garden_barrel", Barrel).localPosition = P(-3.55f, 0f, 1.0f); if (!Nature.On) { Craft.Put(root, "garden_wild", Wild, Craft.Sail, false); Craft.Put(root, "garden_hills", Hills, null, false); }
            for (var i = 0; i < 4; i++) { var b = Craft.Put(root, i == 3 ? "garden_bfly" : "garden_bee", i == 3 ? (System.Action<Craft>)Butterfly : Bee, Craft.Sail, false); b.gameObject.AddComponent<Flit>().Set(i == 3 ? P(-1.2f, 1.3f, 0.6f) : P(3.4f, 1.25f, 2.4f), i == 3 ? 2.6f : 0.75f, i); } return root;
        }

        internal static float GroundY(float x, float z) => 0.05f * Mathf.Sin(x * 0.7f) * Mathf.Sin(z * 0.6f) + Mathf.Max(0f, z - 4.2f) * 0.13f + Mathf.Max(0f, Mathf.Abs(x) - 5f) * 0.08f - 0.02f;
        private static void Ground(Craft c)
        {
            c.With("#FFFFFF", Craft.Cloth).Sheet(70, 54, (u, w) => { var x = (u - 0.5f) * 22f; var z = Mathf.Lerp(-6f, 11f, w); return P(x, GroundY(x, z), z); }, new Vector2(22f, 17f), false, null, (u, w) => { var x = (u - 0.5f) * 22f; var z = Mathf.Lerp(-6f, 11f, w); var n = 0.5f + 0.25f * Mathf.Sin(x * 2.1f + Mathf.Sin(z * 1.7f) * 1.4f) + 0.25f * Mathf.Sin(z * 2.7f - x * 0.9f); var g = Color.Lerp(UI.Theme.Hex("#6FA84E"), UI.Theme.Hex("#93C266"), n); var path = Mathf.Min(Mathf.Abs(z - 0.32f) - 0.30f, Mathf.Min(Mathf.Abs(Mathf.Abs(x) - 1.01f) - 0.20f, Mathf.Abs(z + 1.75f) - 0.42f)); if (Mathf.Abs(x) > 3.1f && Mathf.Abs(z + 1.75f) > 0.5f) path = 1f; var k = Mathf.Clamp01(0.5f - (path + 0.07f * Mathf.Sin(x * 5f + z * 3f)) * 3.4f); return Color.Lerp(g, Color.Lerp(UI.Theme.Hex("#D9B77C"), UI.Theme.Hex("#E9CD96"), n), k); });
            for (var i = 0; i < 30; i++) { var x = (H(i) - 0.5f) * 6.4f; var z = i % 2 == 0 ? 0.32f + 0.3f * (H(i + 50) - 0.5f) : -1.75f + 0.5f * (H(i + 50) - 0.5f); var r = 0.10f + 0.09f * H(i + 90); c.With(i % 3 == 0 ? "#C9BDA8" : "#D8CDB6", Craft.Stone).Push(P(x, GroundY(x, z) + 0.012f, z), R(0f, i * 31f, 0f)).Ball(P(r, 0.028f, r * 0.8f), 10, 5).Pop(); }
        }
        private static void Fence(Craft c)
        {
            void Rail(Vector3 a, Vector3 b) { var n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.36f)); for (var i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); var y = GroundY(p.x, p.z); var h = 0.78f + 0.12f * H(i + (int)(a.x * 7f)); var yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg - 90f; c.With(i % 3 == 0 ? "#F4E8CC" : i % 3 == 1 ? "#EADBB8" : "#FBF2DC", Craft.Wood).Push(P(p.x, y + h * 0.5f, p.z), R(0f, yaw, 2.5f * (H(i + 7) - 0.5f))).Box(P(0.155f, h, 0.045f), 0.016f).Push(P(0f, h * 0.5f + 0.02f), R(0f, 0f, 45f)).Box(P(0.105f, 0.105f, 0.043f), 0.012f).Pop().Pop(); } foreach (var y in new[] { 0.24f, 0.56f }) c.With("#D8C49A", Craft.Wood).Tube(a + P(0f, y + GroundY(a.x, a.z), 0.045f), b + P(0f, y + GroundY(b.x, b.z), 0.045f), 0.028f, 0.028f, 7); }
            Rail(P(-5.2f, 0f, 4.4f), P(5.2f, 0f, 4.4f)); Rail(P(-5.2f, 0f, 4.4f), P(-5.2f, 0f, -0.4f)); Rail(P(5.2f, 0f, 4.4f), P(5.2f, 0f, -0.4f));
            for (var i = 0; i < 46; i++) { var x = -5f + 10f * H(i); var t = i * 2.4f; c.With(i % 2 == 0 ? Leafy : Lime, Craft.Cloth).Leaf(P(x, 0.35f + 0.45f * H(i + 9), 4.34f), P(Mathf.Cos(t), Mathf.Sin(t) * 0.6f, -0.8f).normalized, Vector3.up, 0.20f, 0.10f, 0.5f, 4); if (i % 4 == 0) { c.With(i % 8 == 0 ? "#FF9FB4" : "#C9A2E8", Craft.Cloth); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.Push(P(x + Mathf.Cos(b) * 0.045f, 0.62f + 0.2f * H(i + 3) + Mathf.Sin(b) * 0.045f, 4.27f)).Ball(P(0.034f, 0.034f, 0.014f), 7, 5).Pop(); } c.With("#FFE27A", Craft.Paint).Push(P(x, 0.62f + 0.2f * H(i + 3), 4.255f)).Ball(P(0.022f, 0.022f, 0.012f), 7, 5).Pop(); } }
        }
        private static void Greenhouse(Craft c)
        {
            const float W = 1.05f, D = 0.8f, B = 1.15f, T = 1.85f; c.With("#A79A88", Craft.Stone); for (var i = 0; i < 22; i++) { var u = i / 22f * 4f; var s = (int)u; var f = u - s; var p = s == 0 ? P(Mathf.Lerp(-W, W, f), 0.09f, -D) : s == 1 ? P(W, 0.09f, Mathf.Lerp(-D, D, f)) : s == 2 ? P(Mathf.Lerp(W, -W, f), 0.09f, D) : P(-W, 0.09f, Mathf.Lerp(D, -D, f)); c.Push(p, R(0f, i * 40f, 0f)).Ball(P(0.18f, 0.12f, 0.13f), 9, 6).Pop(); }
            c.With("#FFFFFF", Craft.Shine, 1.02f, 0.16f); System.Func<float, float, Color> sky = (u, w) => Color.Lerp(UI.Theme.Hex("#5F8C93"), UI.Theme.Hex("#C9E0E4"), 0.25f + 0.55f * w + 0.22f * Mathf.Sin(u * 5f + w * 3f));
            // camın ardında bitkiler: dipte yapraklar, üstte buğulu aydınlık, çapraz gök yansıması
            System.Func<float, float, Color> glass = (u, w) =>
            {
                var top = 0.44f + 0.16f * Mathf.Sin(u * 15f + 0.6f) + 0.09f * Mathf.Sin(u * 37f + 1.3f); var leaf = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(top - 0.10f, top + 0.10f, w));
                var tone = 0.5f + 0.5f * Mathf.Sin(u * 53f + Mathf.Sin(w * 31f) * 2.2f); var inside = Color.Lerp(UI.Theme.Hex("#7FA39A"), UI.Theme.Hex("#BCD6CE"), w); var c0 = Color.Lerp(inside, Color.Lerp(UI.Theme.Hex("#27502E"), UI.Theme.Hex("#6E9C46"), tone), leaf * 0.85f);
                var band = Mathf.Repeat(u * 1.9f + w * 0.8f, 1f); var shine = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.20f, band)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.34f, 0.46f, band)); return Color.Lerp(c0, UI.Theme.Hex("#DCEDEE"), 0.10f + 0.34f * shine);
            };
            c.Sheet(44, 18, (u, w) => P(Mathf.Lerp(-W, W, u), Mathf.Lerp(0.15f, B, w), -D), Vector2.one, false, null, glass); foreach (var s in new[] { -1f, 1f }) { c.Sheet(36, 18, (u, w) => P(s * W, Mathf.Lerp(0.15f, B, w), Mathf.Lerp(-D, D, u)), Vector2.one, s < 0f, null, glass); c.Sheet(6, 4, (u, w) => P(Mathf.Lerp(-W - 0.06f, W + 0.06f, u), Mathf.Lerp(B, T, w), s * Mathf.Lerp(D + 0.06f, 0f, w)), Vector2.one, s > 0f, null, sky); c.Sheet(2, 5, (u, w) => P(s * W, Mathf.Lerp(B, T, w), Mathf.Lerp(-D, D, u) * (1f - w)), Vector2.one, s < 0f, null, sky); }
            foreach (var x in new[] { -W, -W * 0.36f, W * 0.36f, W }) { c.With("#F4EBD6", Craft.Wood).Push(P(x, (B + 0.1f) * 0.5f, -D - 0.02f)).Box(P(0.065f, B, 0.06f), 0.014f).Pop(); foreach (var s in new[] { -1f, 1f }) c.Tube(P(x, B, s * (D + 0.07f)), P(x, T + 0.02f, 0f), 0.030f, 0.030f, 6); } foreach (var y in new[] { 0.62f, B }) c.With("#F4EBD6", Craft.Wood).Push(P(0f, y, -D - 0.02f)).Box(P(W * 2f + 0.06f, 0.055f, 0.06f), 0.014f).Pop(); foreach (var s in new[] { -1f, 1f }) foreach (var y in new[] { 0.62f, B }) c.Push(P(s * (W + 0.01f), y, 0f)).Box(P(0.06f, 0.055f, D * 2f), 0.014f).Pop(); c.With(Coral, Craft.Wood).Tube(P(-W - 0.12f, T + 0.03f), P(W + 0.12f, T + 0.03f), 0.042f, 0.042f, 8);
            for (var i = 0; i < 3; i++) { var x = -0.66f + 0.66f * i; c.With(i == 1 ? "#4FA39E" : "#C8794A", Craft.Stone).Push(P(x, 0f, -D - 0.32f)).Lathe(new[] { Q(0.001f, 0f), Q(0.10f, 0f), Q(0.135f, 0.17f), Q(0.15f, 0.17f), Q(0.15f, 0.21f), Q(0.12f, 0.21f), Q(0.11f, 0.17f) }, 14).Pop(); for (var k = 0; k < 9; k++) { var t = k * 137.5f * Mathf.Deg2Rad; c.With(k % 2 == 0 ? Leafy : Lime, Craft.Cloth).Leaf(P(x, 0.18f, -D - 0.32f), P(Mathf.Cos(t) * 0.7f, 1f, Mathf.Sin(t) * 0.7f).normalized, Vector3.up, 0.24f, 0.06f, 0.6f, 5); } }
        }
        /// <summary>Kareli kumaş: her iki köşede bir kare biter; renk sınırı yumuşak geçmez, dikiş gibi keskin durur.</summary>
        private static float Check(float t, int n) { var k = Mathf.Clamp(Mathf.RoundToInt(t * n * 2f), 0, n * 2); var f = t * n * 2f - k; return (k / 2 + (k % 2 == 0 ? 0.02f : 0.98f) + f * 0.5f) / n; }
        private static void Scarecrow(Craft c)
        {
            c.With(Oak, Craft.Wood).Tube(P(0f, -0.1f), P(0f, 1.38f), 0.045f, 0.040f, 8); c.Tube(P(-0.62f, 1.05f), P(0.62f, 1.05f), 0.034f, 0.034f, 8); foreach (var g in new[] { false, true }) c.With("#FFFFFF", Craft.Cloth).Sheet(56, 18, (u, w) => { u = Check(u, 28); w = Check(w, 9); var t = -u * 2f * Mathf.PI; var q = Mathf.Lerp(0.30f, 0.19f, w) * (g ? 0.94f : 1f) * (1f + 0.05f * Mathf.Sin(u * 38f) * (1f - w)); return P(Mathf.Cos(t) * q, Mathf.Lerp(0.52f, 1.14f, w) + 0.012f * Mathf.Sin(u * 57f) * (1f - w), Mathf.Sin(t) * q * 0.72f); }, new Vector2(4f, 2.8f), !g, null, (u, w) => { var a = Mathf.RoundToInt(u * 56f) / 2 % 2; var b = Mathf.RoundToInt(w * 18f) / 2 % 2; return UI.Theme.Hex(a + b == 0 ? "#F6E7D2" : a + b == 1 ? "#EE9C82" : "#D9603F"); });
            c.With("#C9A36B", Craft.Weave); var ip = new Vector3[28]; for (var i = 0; i < 28; i++) { var t = i / 28f * 2f * Mathf.PI; ip[i] = P(Mathf.Cos(t) * 0.258f, 0.80f + 0.006f * Mathf.Sin(t * 3f), Mathf.Sin(t) * 0.188f); } c.Tube(ip, k => 0.013f, 6, true); foreach (var u in new[] { -1f, 1f }) c.Tube(new[] { P(-0.06f, 0.80f, -0.186f), P(-0.06f + u * 0.030f, 0.755f, -0.205f), P(-0.06f + u * 0.038f, 0.70f, -0.212f) }, k => 0.009f, 5); c.With("#5E8FB0", Craft.Cloth).Push(P(0.10f, 0.68f, -0.196f), R(8f, -14f, 9f)).Box(P(0.105f, 0.115f, 0.014f), 0.004f); c.With("#FFF3D6", Craft.Cloth); for (var i = 0; i < 4; i++) { var q = (45f + 90f * i) * Mathf.Deg2Rad; c.Tube(P(Mathf.Cos(q) * 0.050f, Mathf.Sin(q) * 0.055f, -0.009f), P(Mathf.Cos(q) * 0.078f, Mathf.Sin(q) * 0.082f, -0.007f), 0.0045f, 0.0045f, 4, false); } c.Pop();
            c.With("#E8C878", Craft.Weave); for (var i = 0; i < 16; i++) { var t = i * 22.5f * Mathf.Deg2Rad; c.Tube(P(Mathf.Cos(t) * 0.12f, 1.17f, Mathf.Sin(t) * 0.09f), P(Mathf.Cos(t) * 0.225f, 1.11f + 0.03f * Mathf.Sin(i * 2.4f), Mathf.Sin(t) * 0.175f), 0.008f, 0.004f, 4, false); }
            foreach (var s in new[] { -1f, 1f }) { foreach (var g in new[] { false, true }) c.With("#FFFFFF", Craft.Cloth).Sheet(20, 22, (u, w) => { var t = u * 2f * Mathf.PI; var q = Mathf.Lerp(0.088f, 0.112f, w) * (g ? 0.90f : 1f) * (1f + 0.055f * Mathf.Sin(w * 21f + 1.6f * Mathf.Sin(t + s)) + 0.05f * Mathf.Sin(t * 5f) * w * w); return P(s * Mathf.Lerp(0.13f, 0.535f, w), 1.06f - 0.022f * Mathf.Sin(w * 3.1f) + Mathf.Sin(t) * q, Mathf.Cos(t) * q * 0.92f); }, new Vector2(1.6f, 1.4f), s > 0f == g, null, (u, w) => UI.Theme.Hex(w > 0.88f ? "#F6E7D2" : "#DE6A48")); c.With("#E8C878", Craft.Weave); for (var i = 0; i < 8; i++) { var t = i * 45f * Mathf.Deg2Rad; c.Tube(P(s * 0.52f, 1.05f), P(s * 0.70f, 1.03f + Mathf.Sin(t) * 0.07f, Mathf.Cos(t) * 0.07f), 0.010f, 0.005f, 4, false); } }
            c.With("#EBCB92", Craft.Cloth).Push(P(0f, 1.36f)).Ball(P(0.185f, 0.195f, 0.175f), 18, 12).Pop(); c.With("#4A3322", Craft.Shine); foreach (var x in new[] { -0.062f, 0.062f }) c.Push(P(x, 1.385f, -0.162f)).Ball(P(0.020f, 0.024f, 0.010f), 8, 5).Pop(); c.With(Coral, Craft.Cloth); foreach (var x in new[] { -0.105f, 0.105f }) c.Push(P(x, 1.33f, -0.143f)).Ball(P(0.030f, 0.022f, 0.012f), 8, 5).Pop(); c.With("#7A4A2A", Craft.Cloth).Tube(new[] { P(-0.055f, 1.315f, -0.165f), P(0f, 1.290f, -0.172f), P(0.055f, 1.315f, -0.165f) }, k => 0.008f, 5); c.With("#E9762A", Craft.Cloth).Tube(P(0f, 1.352f, -0.16f), P(0f, 1.345f, -0.27f), 0.024f, 0.006f, 8); c.Fine = 2f; c.With("#E2BC6C", Craft.Weave).Push(P(0.01f, 1.50f), R(-6f, 0f, 7f)).Lathe(new[] { Q(0.36f, -0.02f), Q(0.24f, 0.015f), Q(0.175f, 0.02f), Q(0.155f, 0.15f), Q(0.09f, 0.21f), Q(0.001f, 0.22f) }, 26).Lathe(new[] { Q(0.001f, 0.0f), Q(0.24f, 0.0f), Q(0.36f, -0.024f) }, 26, true).Pop(); c.Fine = 1f; c.With(Sea, Craft.Cloth).Push(P(0.01f, 1.535f), R(84f, 0f, 7f)).Ring(0.172f, 0.017f, 24, 5).Pop(); c.With(Sun, Craft.Cloth).Push(P(0f, 1.155f), Flat).Ring(0.165f, 0.042f, 18, 7).Pop();
        }
        private static void Hive(Craft c)
        {
            foreach (var x in new[] { -0.24f, 0.24f }) foreach (var z in new[] { -0.2f, 0.2f }) c.With(Dark, Craft.Wood).Tube(P(x * 1.1f, -0.05f, z * 1.1f), P(x, 0.42f, z), 0.032f, 0.030f, 7); c.With(Pale, Craft.Wood).Push(P(0f, 0.44f)).Box(P(0.72f, 0.055f, 0.62f), 0.016f).Pop(); c.With("#E8B94E", Craft.Weave); for (var i = 0; i < 6; i++) c.Push(P(0f, 0.53f + 0.105f * i), Flat).Ring(0.285f * Mathf.Sqrt(1f - Mathf.Pow(i / 6.3f, 2f)) - 0.045f + 0.02f, 0.068f, 26, 9).Pop(); c.Push(P(0f, 1.135f)).Ball(P(0.075f, 0.055f, 0.075f), 12, 7).Pop(); c.With("#4A3322", Craft.Stone).Push(P(0f, 0.60f, -0.325f)).Ball(P(0.055f, 0.050f, 0.016f), 14, 7).Pop(); c.With("#F2A62C", Craft.Shine, 1.05f, 0.1f).Push(P(0f, 0.555f, -0.33f)).Ball(P(0.034f, 0.020f, 0.012f), 9, 5).Pop(); c.With("#8E9AA0", Craft.Stone); for (var i = 0; i < 6; i++) c.Push(P(-0.4f + 0.16f * i, 0.03f, -0.36f - 0.05f * H(i)), R(0f, i * 50f, 0f)).Ball(P(0.08f, 0.05f, 0.065f), 8, 5).Pop();
        }
        private static void Barrel(Craft c)
        {
            c.With("#A87444", Craft.Wood).Lathe(new[] { Q(0.001f, 0.01f), Q(0.30f, 0f), Q(0.355f, 0.22f), Q(0.36f, 0.42f), Q(0.31f, 0.72f), Q(0.28f, 0.72f), Q(0.30f, 0.62f) }, 28, false, (a, y) => 1f + 0.010f * Mathf.Abs(Mathf.Sin(a * 7f))); foreach (var (y, r) in new[] { (0.13f, 0.345f), (0.56f, 0.350f) }) c.With("#6B747A", Craft.Shine).Push(P(0f, y), Flat).Ring(r, 0.014f, 28, 5).Pop(); c.With("#5FC4D2", Craft.Shine, 1.05f, 0.18f).Push(P(0f, 0.64f)).Ball(P(0.295f, 0.008f, 0.295f), 26, 4).Pop(); c.With("#4F9A4A", Craft.Cloth); for (var i = 0; i < 2; i++) c.Push(P(-0.10f + 0.18f * i, 0.652f, -0.05f + 0.12f * i)).Ball(P(0.085f, 0.006f, 0.075f), 14, 4).Pop(); c.With("#FFC4D2", Craft.Cloth); for (var k = 0; k < 6; k++) { var b = k * 60f * Mathf.Deg2Rad; c.Leaf(P(0.08f, 0.655f, 0.07f), P(Mathf.Cos(b), 0.9f, Mathf.Sin(b)).normalized, Vector3.up, 0.085f, 0.036f, 0.3f, 4); } c.With("#C9973E", Craft.Shine).Tube(P(0f, 0.20f, -0.33f), P(0f, 0.20f, -0.44f), 0.026f, 0.022f, 8); c.Tube(P(0f, 0.20f, -0.40f), P(0f, 0.27f, -0.40f), 0.012f, 0.012f, 6);
        }
        private static void Wild(Craft c)
        {
            for (var i = 0; i < 210; i++) { var x = (H(i) - 0.5f) * 16f; var z = -4.2f + 11.5f * H(i + 300); if (Mathf.Abs(x) < 3.3f && z > -2.3f && z < 2.1f) continue; var o = P(x, GroundY(x, z), z); if (i % 4 != 0) { for (var k = 0; k < 4; k++) { var t = (k * 95f + i * 40f) * Mathf.Deg2Rad; c.With((i + k) % 2 == 0 ? "#79B354" : "#9ACB6C", Craft.Cloth).Leaf(o, P(Mathf.Cos(t) * 0.45f, 1f, Mathf.Sin(t) * 0.45f).normalized, Vector3.up, 0.19f + 0.10f * H(i + k), 0.028f, 0.6f, 4); } } else { string[] col = { "#FF9FB4", "#FFE27A", "#FFFFFF", "#C9A2E8", "#FF8A5C" }; var h = 0.16f + 0.10f * H(i + 5); c.With("#79B354", Craft.Cloth).Tube(o, o + P(0f, h), 0.007f, 0.006f, 4, false); for (var k = 0; k < 6; k++) { var b = k * 60f * Mathf.Deg2Rad; c.With(col[i / 4 % 5], Craft.Cloth).Leaf(o + P(0f, h), P(Mathf.Cos(b), 0.55f, Mathf.Sin(b)).normalized, Vector3.up, 0.070f, 0.034f, 0.4f, 3); } c.With("#F0B84A", Craft.Paint).Push(o + P(0f, h + 0.008f)).Ball(P(0.020f, 0.014f, 0.020f), 7, 5).Pop(); } }
        }
        private static void Hills(Craft c)
        {
            // çitin ardı: yuvarlak ağaç taçları ve çalılar (uzak, yumuşak)
            for (var i = 0; i < 22; i++) { var x = -10.5f + 21f * i / 21f + 0.5f * (H(i) - 0.5f); var z = 6.0f + 2.8f * H(i + 40); var r = 0.75f + 0.75f * H(i + 80); var y = GroundY(x, z) + r * (i % 2 == 0 ? 0.55f : 1.15f); if (i % 2 == 1) c.With("#8A5E38", Craft.Wood).Tube(P(x, GroundY(x, z) - 0.2f, z), P(x, y, z), 0.13f, 0.10f, 8); for (var k = 0; k < 5; k++) { var t = k * 72f * Mathf.Deg2Rad; c.With(Color.Lerp(UI.Theme.Hex("#5C9C50"), UI.Theme.Hex("#8CC46C"), H(i * 5 + k)), Craft.Cloth).Push(P(x + Mathf.Cos(t) * r * 0.42f, y + (k % 2) * r * 0.30f, z + Mathf.Sin(t) * r * 0.36f)).Ball(P(r * 0.62f, r * 0.55f, r * 0.60f), 14, 9, q => 1f + 0.06f * Mathf.Sin(q.x * 13f + q.y * 9f) * Mathf.Cos(q.z * 12f)).Pop(); } }
        }
        private static void Bee(Craft c) { c.With(Sun, Craft.Cloth).Ball(P(0.052f, 0.040f, 0.040f), 12, 8); c.With("#4A3322", Craft.Cloth); foreach (var x in new[] { -0.018f, 0.016f }) c.Push(P(x, 0f), R(0f, 90f, 0f)).Ring(0.036f, 0.0075f, 14, 5).Pop(); c.Push(P(0.048f, 0.006f)).Ball(P(0.022f, 0.022f, 0.022f), 9, 7).Pop(); c.With("#EAF8FF", Craft.Shine, 1.1f, 0.2f); foreach (var s in new[] { -1f, 1f }) c.Push(P(-0.004f, 0.048f, s * 0.030f), R(s * 40f, 0f, 0f)).Ball(P(0.026f, 0.005f, 0.044f), 9, 4).Pop(); }
        private static void Butterfly(Craft c) { c.With("#4A3322", Craft.Cloth).Ball(P(0.045f, 0.011f, 0.011f), 9, 6); foreach (var s in new[] { -1f, 1f }) { c.With("#FF9F6B", Craft.Cloth, 1.08f, 0.1f).Leaf(P(0.012f, 0.004f), P(0.45f, 0.65f, s).normalized, Vector3.up, 0.125f, 0.062f, 0.1f, 5); c.With("#FFD27A", Craft.Cloth, 1.08f, 0.1f).Leaf(P(-0.010f, 0.004f), P(-0.55f, 0.55f, s).normalized, Vector3.up, 0.095f, 0.050f, 0.1f, 5); } }

        private sealed class Flit : MonoBehaviour
        {
            private Vector3 _c; private float _r, _p; public void Set(Vector3 c, float r, int i) { _c = c; _r = r; _p = i * 1.9f; }
            private void Update() { var t = Time.time * (_r > 1f ? 0.42f : 0.95f) + _p; var a = _c + new Vector3(Mathf.Sin(t) * _r, 0.22f * Mathf.Sin(t * 2.7f), Mathf.Sin(t * 1.6f + _p) * _r * 0.55f); var d = a - transform.localPosition; transform.localPosition = a; if (d.sqrMagnitude > 1e-7f) transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(8f * Mathf.Sin(Time.time * 22f + _p), Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, 0f), 0.2f); }
        }

        public static void Preview_garden(Transform t)
        {
            Build(t); string[] crop = { "food_carrot", "food_corn", "food_tomato", "food_strawberry", "food_watermelon", "food_pumpkin" }; for (var i = 0; i < 6; i++) { var b = new GameObject("b").transform; b.SetParent(t, false); b.localPosition = BedAt(i); Bed(b, i != 0); for (var k = 0; k < 3; k++) { var st = i == 0 ? k : 2; var pl = Plant(crop[i], st, b); pl.localPosition = Hole(k); if (st < 2) continue; var f = Fruit(crop[i]); var fr = crop[i] == "food_watermelon" ? Melon(b) : FoodCraft.Build(crop[i], b); fr.localPosition = Hole(k) + f.at; fr.localRotation = f.rot; fr.localScale = Vector3.one * f.scale; } }
            var can = Can(t); can.localPosition = P(-1.2f, 0.55f, -2.0f); var bs = Basket(t); bs.localPosition = P(1.6f, 0f, -2.0f); Weed(t).localPosition = P(0.2f, 0.05f, -2f);
        }
    }
}
