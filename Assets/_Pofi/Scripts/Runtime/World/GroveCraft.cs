using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Ceviz Yakala'nın ağaçları ve meyveleri (23 Aralık 2026): hindistan cevizi palmiyesi, muz, hurma palmiyesi; bütün ceviz, hurma salkımı, kuru yaprak,
    /// Kıskaç'ın el arabası, baş sepeti. Gövdede yaş halkaları, taçta tek tek yaprakçıklar. Taç, gövdeden ayrı parçadır (sallanır).
    /// </summary>
    public static class GroveCraft
    {
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Quaternion R(float x, float y, float z) => Quaternion.Euler(x, y, z);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);
        private static float H(int i) { var x = Mathf.Sin(i * 61.7f + 1.3f) * 43758.5f; return x - Mathf.Floor(x); }

        /// <summary>Tacın gövdeye göre yeri: 0 hindistan cevizi, 1 muz, 2 hurma.</summary>
        public static Vector3 Crown(int kind) => kind == 1 ? P(0.10f, 2.95f, -0.12f) : kind == 2 ? P(-0.22f, 3.95f, -0.20f) : P(0.42f, 4.05f, -0.30f);
        /// <summary>Meyvenin taca göre asılı durduğu yer.</summary>
        public static Vector3 Hang(int kind) => kind == 1 ? P(0f, -0.32f, -0.46f) : kind == 2 ? P(0f, -0.42f, -0.42f) : P(0f, -0.30f, -0.36f);

        public static Transform Palm(int kind, Transform parent, out Transform crown)
        {
            var root = new GameObject("Palm" + kind).transform; root.SetParent(parent, false);
            if (Nature.On && RealAssets.EnvScaled("gr_govde" + kind, root, 1f) != null && (crown = RealAssets.EnvScaled("gr_tac" + kind, root, 1f)) != null)      // gerçekçi ağaçlar: art/gercekci/oyun/koru.py
            {
                crown.localPosition = Crown(kind); if (kind != 2) return root;
                for (var i = 0; i < 6; i++) { var a = (200f + 60f * i) * Mathf.Deg2Rad; var d = RealAssets.EnvScaled("gr_meyve2", crown, 0.86f + 0.10f * H(i), 60f * i); if (d != null) d.localPosition = P(Mathf.Cos(a) * 0.26f, -0.30f - 0.06f * H(i + 3), Mathf.Sin(a) * 0.26f); }
                return root;
            }
            Craft.Put(root, "grove_trunk" + kind, c => Trunk(c, kind)); crown = Craft.Put(root, "grove_crown" + kind, c => { if (kind == 1) Banana(c); else Fronds(c, kind == 2); }, Craft.Sail); crown.localPosition = Crown(kind); return root;
        }

        private static void Trunk(Craft c, int kind)
        {
            var top = Crown(kind); var n = kind == 1 ? 24 : 64; var path = new Vector3[n + 1]; for (var i = 0; i <= n; i++) { var k = i / (float)n; path[i] = P(top.x * k * k, top.y * k, top.z * k * k) + P(0.05f * Mathf.Sin(k * 5f), 0f, 0f) * (1f - k); }
            if (kind == 1) { c.With("#8FAE58", Craft.Cloth).Tube(path, k => Mathf.Lerp(0.20f, 0.115f, k), 14); for (var i = 0; i < 9; i++) { var a = i * 2.4f; var y = 0.1f + 0.25f * i; c.With(i % 2 == 0 ? "#B7A266" : "#9DB866", Craft.Wood).Leaf(P(top.x * 0.1f + Mathf.Cos(a) * 0.15f, y, Mathf.Sin(a) * 0.15f), P(Mathf.Cos(a) * 0.12f, 1f, Mathf.Sin(a) * 0.12f).normalized, P(Mathf.Cos(a), 0f, Mathf.Sin(a)), 0.75f, 0.15f, 0.12f, 5); } return; }
            var rings = kind == 2 ? 20f : 26f; c.Fine = 1.4f; c.With(kind == 2 ? "#8E6640" : "#A98458", Craft.Wood).Tube(path, k => Mathf.Lerp(0.225f, 0.125f, Mathf.Pow(k, 0.7f)) + 0.05f * Mathf.Exp(-k * 14f) + 0.020f * Mathf.Pow(Mathf.Abs(Mathf.Sin(k * rings * Mathf.PI * 0.5f)), 0.5f), 18); c.Fine = 1f;
            // yaş halkaları: eski yaprak izleri, her biri biraz başka tonda ve eğik
            for (var i = 1; i < rings; i++) { var k = i / rings; var at = P(top.x * k * k, top.y * k, top.z * k * k) + P(0.05f * Mathf.Sin(k * 5f), 0f, 0f) * (1f - k); var r = Mathf.Lerp(0.225f, 0.125f, Mathf.Pow(k, 0.7f)) + 0.05f * Mathf.Exp(-k * 14f) + 0.012f; c.With(H(i) > 0.5f ? "#7C5834" : "#C4A174", Craft.Wood).Push(at, R(90f + 7f * (H(i + 5) - 0.5f), 0f, 0f)).Ring(r, 0.013f + 0.006f * H(i + 9), 18, 5).Pop(); }
            if (kind == 2) for (var i = 0; i < 46; i++) { var k = 0.10f + 0.86f * i / 46f; var a = i * 137.5f * Mathf.Deg2Rad; var at = P(top.x * k * k, top.y * k, top.z * k * k); var o = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); var r = Mathf.Lerp(0.22f, 0.13f, k); c.With(i % 3 == 0 ? "#A67C4E" : "#7E5832", Craft.Wood).Push(at + o * r, Quaternion.LookRotation(o, Vector3.up) * R(-52f, 0f, 0f)).Box(P(0.10f, 0.045f, 0.11f), 0.014f).Pop(); }
            for (var i = 0; i < 9; i++) { var a = i * 40f * Mathf.Deg2Rad; c.With("#96734A", Craft.Wood).Tube(new[] { P(Mathf.Cos(a) * 0.17f, 0.16f, Mathf.Sin(a) * 0.17f), P(Mathf.Cos(a) * 0.29f, 0.03f, Mathf.Sin(a) * 0.29f), P(Mathf.Cos(a) * 0.40f, -0.08f, Mathf.Sin(a) * 0.40f) }, k => 0.045f * (1f - 0.55f * k), 7); }
        }

        private static void Fronds(Craft c, bool date)
        {
            var n = date ? 19 : 14; for (var i = 0; i < n; i++)
            {
                var a = (i * 360f / n + 14f * (H(i) - 0.5f)) * Mathf.Deg2Rad; var up = date ? 0.35f + 0.75f * H(i + 3) : 0.22f + 0.55f * H(i + 3); var o = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); var len = (date ? 1.35f : 1.85f) * (0.85f + 0.25f * H(i + 7)); var pts = new Vector3[9]; for (var k = 0; k < 9; k++) { var t = k / 8f; pts[k] = o * len * t * (1f - 0.10f * t) + Vector3.up * (up * len * t - (date ? 0.62f : 0.95f) * len * t * t); }
                var tone = H(i + 11); c.With(Color.Lerp(UI.Theme.Hex("#8DAE4A"), UI.Theme.Hex("#B9C46A"), tone), Craft.Wood).Tube(pts, k => 0.030f * (1f - 0.8f * k), 6); var side = Vector3.Cross(Vector3.up, o); var m = date ? 13 : 15; for (var q = 1; q <= m; q++) { var t = q / (m + 0.6f); var f = t * 8f; var j = Mathf.Min(7, (int)f); var at = Vector3.Lerp(pts[j], pts[j + 1], f - j); var dir = (pts[j + 1] - pts[j]).normalized; var ll = (date ? 0.36f : 0.52f) * Mathf.Sin(Mathf.Clamp01(0.16f + 0.80f * t) * Mathf.PI) + 0.07f; foreach (var s in new[] { -1f, 1f }) c.With(Color.Lerp(UI.Theme.Hex(date ? "#5E8E54" : "#4E9446"), UI.Theme.Hex(date ? "#8DB470" : "#8CC65A"), tone * 0.6f + 0.4f * H(i * 31 + q)), Craft.Cloth).Leaf(at, (dir * 0.75f + side * s * 0.95f + Vector3.down * (date ? 0f : 0.28f)).normalized, Vector3.up, ll, 0.060f, date ? 0.25f : 0.75f, 4); }
            }
            c.With(date ? "#9A7448" : "#8A6A42", Craft.Weave).Push(P(0f, -0.04f)).Ball(P(0.17f, 0.17f, 0.17f), 14, 9).Pop();
            // süs meyveler: taçta her zaman birkaç tane durur
            if (date) for (var i = 0; i < 3; i++) { var a = (200f + 70f * i) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(a) * 0.30f, -0.12f, Mathf.Sin(a) * 0.30f), R(0f, 0f, 0f), Vector3.one * 0.8f); Dates(c); c.Pop(); } else for (var i = 0; i < 4; i++) { var a = (150f + 60f * i) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(a) * 0.23f, -0.20f - 0.04f * (i % 2), Mathf.Sin(a) * 0.23f), R(0f, i * 70f, 0f), Vector3.one * 0.72f); Coconut(c, i % 2 == 0 ? "#7FA04A" : "#8A5A34"); c.Pop(); }
        }
        private static void Banana(Craft c)
        {
            for (var i = 0; i < 9; i++)
            {
                var a = (i * 40f + 12f * H(i)) * Mathf.Deg2Rad; var o = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = Vector3.Cross(Vector3.up, o); var len = 1.45f + 0.35f * H(i + 4); var up = 0.75f + 0.6f * H(i + 2); Vector3 Rib(float t) => o * len * t * (1f - 0.12f * t) + Vector3.up * (up * len * t - 0.95f * len * t * t); var tone = H(i + 8); foreach (var s in new[] { -1f, 1f }) c.With(Color.Lerp(UI.Theme.Hex("#5FA646"), UI.Theme.Hex("#9BD064"), tone), Craft.Cloth).Sheet(16, 4, (u, w) => { var t = 0.10f + 0.90f * u; var wide = 0.30f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.05f + 0.93f * u) * Mathf.PI), 0.55f) * (1f - 0.13f * Mathf.Max(0f, Mathf.Sin(u * 34f + i)) * w); return Rib(t) + side * s * wide * w + Vector3.down * 0.16f * w * w + Vector3.up * 0.012f * Mathf.Sin(u * 60f) * w; }, new Vector2(3f, 1f), s < 0f, (u, w) => 0.86f + 0.10f * Mathf.Sin(u * 60f) + 0.08f * w); var rib = new Vector3[8]; for (var k = 0; k < 8; k++) rib[k] = Rib(k / 7f); c.With("#C8DB86", Craft.Cloth).Tube(rib, k => 0.030f * (1f - 0.75f * k), 6);
            }
            c.With("#7C9A48", Craft.Wood).Tube(new[] { P(0f, 0.02f), P(0.03f, 0.10f, -0.22f), P(0.03f, -0.05f, -0.40f), P(0.02f, -0.45f, -0.46f) }, k => 0.034f, 8); c.With("#8E3F5C", Craft.Cloth).Push(P(0.02f, -0.92f, -0.46f)).Ball(P(0.085f, 0.15f, 0.085f), 12, 9).Pop(); c.With("#7C9A48", Craft.Wood).Tube(P(0.02f, -0.45f, -0.46f), P(0.02f, -0.82f, -0.46f), 0.026f, 0.018f, 7);
            for (var r = 0; r < 2; r++) for (var i = 0; i < 9; i++) { var a = i * 40f * Mathf.Deg2Rad; var b = P(0.02f, -0.50f - 0.16f * r, -0.46f); var o = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); c.With(i % 2 == 0 ? "#D9C84A" : "#B9C24C", Craft.Shine).Tube(new[] { b + o * 0.03f, b + o * 0.10f + P(0f, 0.02f), b + o * 0.13f + P(0f, 0.12f) }, k => 0.030f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.15f + 0.75f * k) * Mathf.PI), 0.5f), 6); }
        }

        private static void Coconut(Craft c, string col, bool gold = false)
        {
            c.With(col, gold ? Craft.Shine : Craft.Wood, 1f, gold ? 0.06f : 0f).Ball(P(0.185f, 0.195f, 0.185f), 24, 15, q => 1f + 0.012f * Mathf.Sin(Mathf.Atan2(q.z, q.x) * 13f + q.y * 9f)); c.With(gold ? "#B97A1E" : "#4A2E1A", Craft.Paint); foreach (var e in new[] { P(-0.052f, 0.085f), P(0.052f, 0.085f), P(0f, 0.005f) }) c.Push(P(e.x, e.y, -Mathf.Sqrt(Mathf.Max(0f, 0.0345f - e.x * e.x - e.y * e.y)) - 0.001f)).Ball(P(0.022f, 0.024f, 0.012f), 9, 6).Pop(); c.With(gold ? "#FFE9A0" : "#B98E5C", Craft.Weave); for (var i = 0; i < 9; i++) { var a = i * 40f * Mathf.Deg2Rad; c.Tube(P(Mathf.Cos(a) * 0.03f, 0.185f, Mathf.Sin(a) * 0.03f), P(Mathf.Cos(a) * 0.075f, 0.235f + 0.02f * H(i), Mathf.Sin(a) * 0.075f), 0.010f, 0.003f, 5); }
        }
        private static void Dates(Craft c)
        {
            c.With("#D69A3C", Craft.Wood).Tube(new[] { P(0f, 0.26f), P(0.01f, 0.14f), P(0f, 0.04f) }, k => 0.020f, 6); for (var i = 0; i < 26; i++) { var a = i * 137.5f * Mathf.Deg2Rad; var y = 0.13f - 0.32f * i / 26f; var r = 0.055f + 0.085f * Mathf.Sin(Mathf.Clamp01((i + 3f) / 28f) * Mathf.PI); var at = P(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); c.With("#D69A3C", Craft.Wood).Tube(P(0f, y + 0.09f), at, 0.007f, 0.005f, 4, false); c.With(i % 3 == 0 ? "#B25A24" : i % 3 == 1 ? "#8E3E1C" : "#C8742C", Craft.Shine).Push(at, R(18f * Mathf.Sin(a), 0f, -18f * Mathf.Cos(a))).Ball(P(0.034f, 0.054f, 0.034f), 9, 7).Pop(); }
        }

        /// <summary>Düşen nesneler: 0 ceviz, 1 muz, 2 hurma, 3 altın ceviz, 4 kuru yaprak.</summary>
        public static Transform Fruit(int kind, Transform parent) => Nature.On && (kind == 0 || kind == 2) && RealAssets.EnvScaled("gr_meyve" + kind, parent, 1f) is Transform real && real != null ? real : kind == 1 ? Scaled(FoodCraft.Build("food_banana", parent), 1.05f) : Craft.Put(parent, "grove_fruit" + kind, c => { if (kind == 0) Coconut(c, "#8A5A34"); else if (kind == 2) { c.Push(Vector3.zero, Quaternion.identity, Vector3.one * 1.15f); Dates(c); c.Pop(); } else if (kind == 3) Coconut(c, "#E9A52A", true); else Dry(c); }, kind == 4 ? Craft.Sail : null);
        private static Transform Scaled(Transform t, float s) { if (t != null) t.localScale = Vector3.one * s; return t; }
        private static void Dry(Craft c) { c.With("#B98A4E", Craft.Wood).Tube(new[] { P(-0.30f, 0f), P(0f, 0.05f), P(0.32f, 0f) }, k => 0.014f * (1f - 0.6f * k), 6); for (var i = 0; i < 9; i++) foreach (var s in new[] { -1f, 1f }) c.With(i % 2 == 0 ? "#C99A56" : "#DDB670", Craft.Cloth).Leaf(P(-0.24f + 0.062f * i, 0.045f * Mathf.Sin(i / 8f * Mathf.PI)), P(0.7f, 0.10f, s).normalized, Vector3.up, 0.21f, 0.034f, 0.45f, 4); }

        /// <summary>Okti'nin başının üstünde tuttuğu geniş sepet; ağzı yukarı, orijin tabanda.</summary>
        public static Transform Basket(Transform parent) => Craft.Put(parent, "grove_basket", c =>
        {
            c.Fine = 2f; c.With("#DDB572", Craft.Weave).Lathe(new[] { Q(0.001f, 0.02f), Q(0.34f, 0f), Q(0.46f, 0.12f), Q(0.55f, 0.30f), Q(0.58f, 0.34f), Q(0.54f, 0.35f), Q(0.50f, 0.28f), Q(0.36f, 0.07f), Q(0.001f, 0.06f) }, 34); c.With("#DE6F50", Craft.Weave).Push(P(0f, 0.20f), Flat).Ring(0.522f, 0.020f, 36, 6).Pop(); c.With("#C49A58", Craft.Weave).Push(P(0f, 0.345f), Flat).Ring(0.565f, 0.032f, 36, 7).Pop(); foreach (var s in new[] { -1f, 1f }) c.With("#C49A58", Craft.Weave).Tube(new[] { P(s * 0.53f, 0.24f, -0.12f), P(s * 0.68f, 0.26f, 0f), P(s * 0.53f, 0.24f, 0.12f) }, k => 0.028f, 7);
        });

        /// <summary>Kıskaç'ın el arabası: siparişler buraya dökülür.</summary>
        public static Transform Cart(Transform parent) => Craft.Put(parent, "grove_cart", c =>
        {
            for (var y = 0; y < 3; y++) { foreach (var z in new[] { -1f, 1f }) c.With(H(y * 3 + (z > 0f ? 1 : 0)) > 0.5f ? "#A87444" : "#BD8A56", Craft.Wood).Push(P(0f, 0.52f + 0.155f * y, z * (0.46f + 0.03f * y)), R(z * -8f, 0f, 0f)).Box(P(1.42f + 0.05f * y, 0.145f, 0.05f), 0.016f).Pop(); foreach (var x in new[] { -1f, 1f }) c.With(H(y * 5 + (x > 0f ? 2 : 0)) > 0.5f ? "#A87444" : "#BD8A56", Craft.Wood).Push(P(x * (0.70f + 0.025f * y), 0.52f + 0.155f * y, 0f)).Box(P(0.05f, 0.145f, 0.94f), 0.016f).Pop(); } c.With("#8E5F36", Craft.Wood).Push(P(0f, 0.45f)).Box(P(1.36f, 0.05f, 0.88f), 0.012f).Pop();
            foreach (var z in new[] { -0.56f, 0.56f }) { c.With("#7A4E2C", Craft.Wood).Push(P(0.25f, 0.34f, z)).Ring(0.30f, 0.042f, 30, 7).Pop(); for (var i = 0; i < 6; i++) { var a = i * 30f; c.With("#B98A56", Craft.Wood).Push(P(0.25f, 0.34f, z), R(0f, 0f, a)).Box(P(0.58f, 0.045f, 0.035f), 0.01f).Pop(); } c.With("#D9A93E", Craft.Shine).Push(P(0.25f, 0.34f, z)).Ball(P(0.062f, 0.062f, 0.062f), 12, 8).Pop(); c.With("#8E5F36", Craft.Wood).Tube(new[] { P(-0.60f, 0.46f, z * 0.72f), P(-1.05f, 0.62f, z * 0.72f), P(-1.35f, 0.66f, z * 0.72f) }, k => 0.036f, 8); } c.With("#7A4E2C", Craft.Wood).Tube(P(-0.55f, -0.02f, 0f), P(-0.50f, 0.46f, 0f), 0.040f, 0.040f, 8);
            c.With("#F6ECD6", Craft.Cloth).Push(P(0f, 0.72f, -0.54f), R(-8f, 0f, 0f)).Box(P(0.62f, 0.30f, 0.02f), 0.008f).Pop(); c.Push(P(0f, 0.72f, -0.555f), R(-8f, 0f, 0f), Vector3.one * 0.62f); Coconut(c, "#8A5A34"); c.Pop();
        });

        public static void Preview_grove(Transform t)
        {
            for (var i = 0; i < 3; i++) { var p = Palm(i, t, out var cr); p.localPosition = P(-3.2f + 3.2f * i, 0f, 1f); var f = Fruit(i, t); f.localPosition = P(-3.2f + 3.2f * i, 0f, 1f) + Crown(i) + Hang(i); } for (var i = 0; i < 5; i++) Fruit(i, t).localPosition = P(-1.2f + 0.6f * i, 0.4f, -1.2f); Cart(t).localPosition = P(-3f, 0f, -0.8f); Basket(t).localPosition = P(2.9f, 0.3f, -1f);
        }
    }
}
