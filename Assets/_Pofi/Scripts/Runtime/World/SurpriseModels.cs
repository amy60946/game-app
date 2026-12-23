using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Günün küçük sürprizleri ve şantiye yığını, ada işçiliğiyle (23 Aralık 2026): her parça tek ağ. Önceki hâli düz renkli küre ve silindirdi
    /// (altı mantar 36 ayrı çizim ediyordu).
    /// </summary>
    internal static class SurpriseModels
    {
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 R(float r, float y) => new Vector2(r, y);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f), Side = Quaternion.Euler(0f, 90f, 0f);

        // ------------------------------------------------------------ deniz kabukları

        public static void Shells(Transform g)
        {
            var spiral = SeaFinds.Build(2, g); spiral.localScale = Vector3.one * 0.34f; spiral.localPosition = P(-0.30f, -0.01f, 0.08f); spiral.localRotation = Quaternion.Euler(0f, 40f, 0f);
            Fan(g, "s_fan_a", "#F7B7A6", "#D9705E", P(0.24f, 0.02f, -0.14f), Quaternion.Euler(-16f, 150f, 0f), 1.15f); Fan(g, "s_fan_b", "#FBE8C4", "#D9A15E", P(0.05f, 0.015f, 0.32f), Quaternion.Euler(-10f, -30f, 4f), 0.92f); Fan(g, "s_fan_c", "#DCCBF0", "#8E74B8", P(0.36f, 0.015f, 0.24f), Quaternion.Euler(-12f, 70f, -5f), 0.76f);
            Craft.Put(g, "s_pebbles", c => { for (var i = 0; i < 9; i++) { var a = i * 2.4f; var r = 0.12f + 0.045f * i; c.With(i % 3 == 0 ? "#C9BBA4" : i % 3 == 1 ? "#A9A49C" : "#E4D3B4", Craft.Stone).Push(P(Mathf.Cos(a) * r, 0.012f, Mathf.Sin(a) * r), Quaternion.Euler(0f, i * 50f, 0f)).Ball(P(0.030f, 0.018f, 0.024f), 8, 5).Pop(); } });
        }

        /// <summary>Tarak kabuğu: yelpaze kaburgalar, dalgalı kenar, büyüme halkaları, menteşede iki kulak.</summary>
        private static void Fan(Transform g, string key, string light, string dark, Vector3 at, Quaternion q, float s)
        {
            Color a = UI.Theme.Hex(light), b = UI.Theme.Hex(dark);
            var t = Craft.Put(g, key, c =>
            {
                Vector3 F(float u, float v)
                {
                    var ang = Mathf.Lerp(-74f, 74f, u) * Mathf.Deg2Rad; var rib = Mathf.Cos(u * Mathf.PI * 18f); var r = v * (0.165f * (0.80f + 0.20f * Mathf.Cos(ang)) + 0.007f * rib * v);
                    return P(Mathf.Sin(ang) * r, 0.062f * Mathf.Sin(Mathf.Min(1f, v * 1.08f) * Mathf.PI * 0.86f + 0.22f) + 0.0055f * rib * v, Mathf.Cos(ang) * r - 0.07f);
                }
                c.With("#FFFFFF", Craft.Shine).Sheet(72, 12, F, new Vector2(1f, 1f), false, (u, v) => 0.86f + 0.14f * Mathf.Cos(u * Mathf.PI * 18f), (u, v) => Color.Lerp(b, a, Mathf.Clamp01(v * 1.1f - 0.16f + 0.24f * Mathf.Sin(v * 30f))));
                foreach (var x in new[] { -1f, 1f }) c.With(dark, Craft.Shine).Push(P(0.024f * x, 0.016f, -0.082f), Quaternion.Euler(0f, 24f * x, 0f)).Box(P(0.042f, 0.012f, 0.028f), 0.005f).Pop();
            }, Craft.TwoSided); t.localPosition = at; t.localRotation = q; t.localScale = Vector3.one * s;
        }

        // ------------------------------------------------------------ kelebek

        /// <summary>Gövde + "wing0" (sol) ve "wing1" (sağ) menteşeleri; kanat çırpması SurpriseView'da.</summary>
        public static void Butterfly(Transform g)
        {
            Craft.Put(g, "s_fly_body", c =>
            {
                c.With("#3B2A26", Craft.Cloth).Tube(new[] { P(0f, -0.012f, -0.125f), P(0f, 0f, -0.05f), P(0f, 0.004f, 0.02f), P(0f, 0.004f, 0.065f) }, k => 0.010f + 0.013f * Mathf.Sin(Mathf.Clamp01(k * 1.05f) * Mathf.PI), 9); c.With("#5A4038", Craft.Cloth).Push(P(0f, 0.008f, 0.085f)).Ball(P(0.020f, 0.019f, 0.021f), 10, 7).Pop();
                foreach (var x in new[] { -1f, 1f }) { c.With("#3B2A26", Craft.Paint).Tube(new[] { P(0.008f * x, 0.018f, 0.098f), P(0.030f * x, 0.052f, 0.140f), P(0.056f * x, 0.060f, 0.175f) }, k => 0.0028f, 5); c.With("#F2B33D", Craft.Paint).Push(P(0.057f * x, 0.060f, 0.177f)).Ball(Vector3.one * 0.0075f, 7, 5).Pop(); c.With("#1E1A22", Craft.Shine).Push(P(0.014f * x, 0.014f, 0.096f)).Ball(Vector3.one * 0.0075f, 7, 5).Pop(); }
            });
            for (var i = 0; i < 2; i++)
            {
                var s = i == 0 ? -1f : 1f; var hinge = new GameObject("wing" + i).transform; hinge.SetParent(g, false); hinge.localPosition = P(0.012f * s, 0.008f, 0.02f);
                Craft.Put(hinge, "s_fly_wing" + i, c => { Wing(c, s, 6f, 74f, 0.305f, 0.030f, "#F58A2C", "#FFC65A", 0.020f); Wing(c, s, 86f, 168f, 0.215f, -0.010f, "#F7A53A", "#FFE08A", 0.004f); }, Craft.TwoSided);
            }
        }

        // kanat: damarlı, kenarı koyu, kenarda beyaz benekler. a0..a1: önden arkaya açı
        private static void Wing(Craft c, float s, float a0, float a1, float len, float z, string deep, string light, float y)
        {
            Color d = UI.Theme.Hex(deep), l = UI.Theme.Hex(light), edge = UI.Theme.Hex("#3A2430"), white = UI.Theme.Hex("#FFF6E4");
            Vector3 F(float u, float v) { var a = Mathf.Lerp(a0, a1, u) * Mathf.Deg2Rad; var r = v * len * (0.60f + 0.40f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.10f + u * 0.86f) * Mathf.PI), 0.7f)) * (1f + 0.022f * Mathf.Sin(u * 40f) * v); return P(s * Mathf.Sin(a) * r, y + 0.030f * Mathf.Sin(v * 2.4f) + 0.004f * Mathf.Cos(u * 22f) * v, Mathf.Cos(a) * r * 0.86f + z); }
            c.With("#FFFFFF", Craft.Cloth).Sheet(34, 16, F, new Vector2(0.6f, 0.6f), s < 0f, null, (u, v) =>
            {
                if (v > 0.80f) return v < 0.95f && Mathf.Abs(Mathf.Repeat(u * 7f, 1f) - 0.5f) < 0.17f && Mathf.Abs(v - 0.875f) < 0.045f ? white : edge; var vein = Mathf.Abs(Mathf.Repeat(u * 5f, 1f) - 0.5f) > 0.45f && v > 0.18f; return vein ? Color.Lerp(edge, d, 0.35f) : Color.Lerp(d, l, Mathf.Clamp01(1.25f - Mathf.Abs(v - 0.46f) * 3.2f));
            });
        }

        // ------------------------------------------------------------ balon, uçurtma

        public static void Balloon(Transform g)
        {
            Craft.Put(g, "s_balloon", c =>
            {
                var prof = new List<Vector2>(); for (var i = 0; i <= 18; i++) { var k = i / 18f; var a = k * Mathf.PI; prof.Add(R(Mathf.Max(0.004f, 0.315f * Mathf.Sin(a) * (0.80f + 0.20f * k)), -0.40f + 0.79f * (0.5f - 0.5f * Mathf.Cos(a)))); }
                c.With("#FF6B5E", Craft.Shine).Lathe(prof, 30, false, null, k => 0.80f + 0.24f * k);
                c.With("#D9483F", Craft.Shine).Push(P(0f, -0.415f)).Lathe(new[] { R(0.050f, -0.028f), R(0.034f, -0.012f), R(0.012f, 0.002f), R(0.024f, 0.022f) }, 12).Pop(); c.With("#FFF1DC", Craft.Shine, 1f, 0.35f).Push(P(-0.150f, 0.190f, -0.195f), Quaternion.Euler(-32f, 38f, 24f)).Ball(P(0.022f, 0.046f, 0.008f), 10, 7).Pop();
                var path = new List<Vector3>(); for (var i = 0; i <= 22; i++) { var k = i / 22f; path.Add(P(Mathf.Sin(k * 9f) * 0.045f * k, -0.43f - 0.88f * k, Mathf.Cos(k * 7f) * 0.03f * k)); } c.With("#F3E3C4", Craft.Weave).Tube(path, k => 0.0065f, 5);
                c.With("#F7C948", Craft.Cloth); foreach (var s in new[] { -1f, 1f }) c.Push(P(0.055f * s, -0.46f, 0f), Quaternion.Euler(0f, 0f, 24f * s)).Ball(P(0.052f, 0.028f, 0.016f), 10, 6).Pop();
            });
        }

        public static void Kite(Transform g)
        {
            const float top = 0.50f, wide = 0.42f, low = -0.62f, cross = 0.10f; string[] cloth = { "#2E9BE6", "#FFC93C", "#F2604C", "#5CC46B" };
            Craft.Put(g, "s_kite", c =>
            {
                Vector3[] rim = { P(0f, top), P(wide, cross), P(0f, low), P(-wide, cross) }; var mid = P(0f, cross, -0.055f);
                for (var i = 0; i < 4; i++) { var a = rim[i]; var b = rim[(i + 1) % 4]; c.With(cloth[i], Craft.Cloth).Sheet(8, 8, (u, v) => Vector3.Lerp(mid, Vector3.Lerp(a, b, u), v) + P(0f, 0f, -0.030f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(u * Mathf.PI)), new Vector2(1.2f, 1.2f)); }
                c.With("#F7EBD2", Craft.Weave); for (var i = 0; i < 4; i++) c.Tube(rim[i], rim[(i + 1) % 4], 0.0095f, 0.0095f, 6); c.With("#A9713F", Craft.Wood).Tube(P(0f, top + 0.03f, 0.008f), P(0f, low - 0.03f, 0.008f), 0.013f, 0.012f, 7).Tube(P(-wide - 0.02f, cross, 0.018f), P(wide + 0.02f, cross, 0.018f), 0.012f, 0.012f, 7);
                c.With("#F7EBD2", Craft.Paint).Push(P(0f, cross, -0.066f), Quaternion.Euler(0f, 0f, 0f)).Ball(P(0.062f, 0.062f, 0.012f), 14, 7).Pop(); c.With("#2E9BE6", Craft.Cloth).Push(P(0f, cross, -0.076f)).Ball(P(0.034f, 0.034f, 0.008f), 12, 6).Pop();
            }, Craft.TwoSided);
            Craft.Put(g, "s_kite_tail", c =>
            {
                Vector3 T(float k) => P(0.075f * Mathf.Sin(k * 7f) * (0.4f + k), low - 0.60f * k, 0.02f * Mathf.Sin(k * 5f)); var path = new List<Vector3>(); for (var i = 0; i <= 16; i++) path.Add(T(i / 16f)); c.With("#F7EBD2", Craft.Weave).Tube(path, k => 0.006f, 5);
                for (var i = 0; i < 5; i++) { var at = T(0.16f + 0.20f * i); c.With(cloth[(i + 2) % 4], Craft.Cloth); foreach (var s in new[] { -1f, 1f }) c.Leaf(at, P(s, 0.22f * (i % 2 == 0 ? 1f : -1f)).normalized, Vector3.back, 0.105f, 0.050f, 0.1f, 4); c.Push(at).Ball(Vector3.one * 0.014f, 7, 5).Pop(); }
            }, Craft.TwoSided);
        }

        // ------------------------------------------------------------ mantar halkası, kumdan kale

        /// <summary>Halkanın tek mantarı: benekli şapka, altında lameller, sapta etek, dipte ot.</summary>
        public static void Mushroom(Transform g, int i, float k)
        {
            var v = i % 3; var t = Craft.Put(g, "s_mush" + v, c =>
            {
                var lean = 0.030f * (v - 1); c.With("#F6EAD2", Craft.Paint).Tube(new[] { P(0f, -0.02f), P(lean * 0.4f, 0.11f), P(lean, 0.27f) }, u => 0.062f - 0.024f * Mathf.Sin(u * Mathf.PI * 0.62f), 12); c.Push(P(lean * 0.8f, 0.195f)).Lathe(new[] { R(0.040f, 0.022f), R(0.070f, 0.004f), R(0.082f, -0.022f), R(0.070f, -0.014f), R(0.040f, 0.004f) }, 14).Pop();
                c.Push(P(lean, 0.265f), Quaternion.Euler(4f * (v - 1), 0f, -9f * (v - 1))); c.With(v == 1 ? "#F0803C" : "#E2473B", Craft.Shine).Lathe(new[] { R(0.206f, 0f), R(0.214f, 0.020f), R(0.198f, 0.062f), R(0.158f, 0.108f), R(0.092f, 0.142f), R(0.003f, 0.154f) }, 26, false, null, u => 0.84f + 0.20f * u);
                c.With("#F9EDD6", Craft.Paint).Lathe(new[] { R(0.040f, 0.030f), R(0.120f, 0.022f), R(0.206f, 0f) }, 26, false, null, u => 0.66f + 0.20f * u); for (var n = 0; n < 20; n++) { var a = n * 18f * Mathf.Deg2Rad; c.With("#E3CFA9", Craft.Paint).Tube(P(Mathf.Cos(a) * 0.045f, 0.022f, Mathf.Sin(a) * 0.045f), P(Mathf.Cos(a) * 0.196f, 0f, Mathf.Sin(a) * 0.196f), 0.0035f, 0.0045f, 4, false); }
                for (var n = 0; n < 9; n++) { var a = n * 2.4f + v; var q = n == 0 ? 0.10f : 0.30f + 0.62f * (n / 9f); var rr = 0.205f * Mathf.Sin(q * 1.45f); var h = 0.154f * Mathf.Cos(q * 1.45f) + 0.004f; var o = P(Mathf.Cos(a) * rr * 0.75f, h + 0.05f, Mathf.Sin(a) * rr * 0.75f).normalized; c.With("#FFF6E6", Craft.Cloth).Push(P(Mathf.Cos(a) * rr, h, Mathf.Sin(a) * rr), Quaternion.FromToRotation(Vector3.up, o)).Ball(P(0.024f - 0.008f * (n % 3) * 0.5f, 0.009f, 0.022f), 9, 5).Pop(); }
                c.Pop(); for (var n = 0; n < 8; n++) { var a = n * 45f * Mathf.Deg2Rad + v; c.With(n % 2 == 0 ? "#6FAE3C" : "#8CC44C", Craft.Paint).Leaf(P(Mathf.Cos(a) * 0.075f, -0.01f, Mathf.Sin(a) * 0.075f), P(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.5f).normalized, P(Mathf.Cos(a), 0f, Mathf.Sin(a)), 0.10f + 0.02f * (n % 3), 0.018f, 0.35f, 4); }
            }, Craft.TwoSided); t.localScale = Vector3.one * k; t.localRotation = Quaternion.Euler(0f, i * 77f, 0f);
        }

        public static void Castle(Transform g)
        {
            Craft.Put(g, "s_castle", c =>
            {
                const string sand = "#E8C98C", wet = "#C9A366", dark = "#7E5F38";
                c.With(wet, Craft.Stone).Lathe(new[] { R(0.72f, -0.03f), R(0.66f, 0.035f), R(0.60f, 0.02f), R(0.57f, 0.03f) }, 30, false, (a, k) => 1f + 0.018f * Mathf.Sin(a * 5f)); c.With(sand, Craft.Stone).Lathe(new[] { R(0.57f, 0.02f), R(0.54f, 0.16f), R(0.50f, 0.20f), R(0.001f, 0.21f) }, 30, false, (a, k) => 1f + 0.012f * Mathf.Sin(a * 7f));
                void Tower(Vector3 at, float r, float h, bool cone)
                {
                    c.Push(at); c.With(sand, Craft.Stone).Lathe(new[] { R(r * 1.12f, 0f), R(r, h * 0.45f), R(r * 0.94f, h * 0.86f), R(r * 1.12f, h * 0.90f), R(r * 1.12f, h), R(r * 0.86f, h), R(r * 0.86f, h * 0.95f), R(0.001f, h * 0.95f) }, 18); c.With(wet, Craft.Stone).Push(P(0f, h * 0.44f), Flat).Ring(r * 1.0f, 0.014f, 18, 5).Pop();
                    for (var i = 0; i < 6; i++) { var a = i * 60f; c.With(sand, Craft.Stone).Push(P(0f, h), Quaternion.Euler(0f, a, 0f)).Push(P(0f, 0.026f, r)).Box(P(r * 0.52f, 0.056f, r * 0.26f), 0.010f).Pop().Pop(); }
                    if (cone) c.With("#DDB673", Craft.Stone).Push(P(0f, h * 0.95f)).Lathe(new[] { R(r * 0.80f, 0f), R(r * 0.46f, r * 0.95f), R(0.014f, r * 1.75f) }, 14).Pop(); c.With(dark, Craft.Paint, 0.8f); for (var i = 0; i < 2; i++) c.Push(P(0f, h * 0.68f), Quaternion.Euler(0f, 55f + 170f * i, 0f)).Push(P(0f, 0f, r * 0.965f)).Ball(P(0.022f, 0.036f, 0.010f), 9, 6).Pop().Pop(); c.Pop();
                }
                for (var i = 0; i < 4; i++) { var a = (45f + 90f * i) * Mathf.Deg2Rad; var at = P(Mathf.Cos(a) * 0.38f, 0.18f, Mathf.Sin(a) * 0.38f); Tower(at, 0.125f, 0.34f + 0.05f * (i % 2), i % 2 == 0); }
                for (var i = 0; i < 4; i++) { c.Push(P(0f, 0.18f), Quaternion.Euler(0f, 90f * i, 0f)); c.With(sand, Craft.Stone).Push(P(0f, 0.10f, 0.275f)).Box(P(0.42f, 0.20f, 0.075f), 0.014f).Pop(); for (var k = -1; k <= 1; k++) c.Push(P(0.12f * k, 0.218f, 0.275f)).Box(P(0.062f, 0.046f, 0.070f), 0.010f).Pop(); if (i == 2) { c.With(dark, Craft.Paint, 0.75f).Push(P(0f, 0.075f, 0.306f)).Ball(P(0.058f, 0.092f, 0.014f), 12, 8).Pop(); c.With("#F6E3C2", Craft.Shine); for (var k = 0; k < 7; k++) { var q = Mathf.Lerp(-10f, 190f, k / 6f) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(q) * 0.075f, 0.085f + Mathf.Sin(q) * 0.095f, 0.316f)).Ball(P(0.015f, 0.013f, 0.010f), 7, 5).Pop(); } } c.Pop(); }
                Tower(P(0f, 0.18f), 0.165f, 0.60f, false); c.With("#A9713F", Craft.Wood).Tube(P(0f, 0.70f), P(0f, 1.24f), 0.012f, 0.010f, 6);
                for (var i = 0; i < 10; i++) { var a = i * 36f * Mathf.Deg2Rad; c.With(i % 3 == 0 ? "#F4A79A" : i % 3 == 1 ? "#FFF3DA" : "#C9B6E4", Craft.Shine).Push(P(Mathf.Cos(a) * 0.565f, 0.115f, Mathf.Sin(a) * 0.565f), Quaternion.Euler(0f, -i * 36f, 0f)).Ball(P(0.014f, 0.026f, 0.026f), 8, 6).Pop(); }
            });
            var flag = Craft.Put(g, "s_castle_flag", c => c.With("#F2604C", Craft.Cloth).Sheet(8, 4, (u, v) => P(0.012f + 0.24f * u, 1.22f - 0.15f * Mathf.Lerp(v, 0.5f, u * 0.92f), 0.018f * Mathf.Sin(u * 6f)), new Vector2(1f, 1f)), Craft.TwoSided); flag.localPosition = Vector3.zero;
        }

        // ------------------------------------------------------------ şantiye: odun, dal, taş, direk

        /// <summary>Kabuklu tomruk (x boyunca, 0,96 m): iki ucunda yaş halkaları.</summary>
        public static Transform Log(Transform p, int i) => Craft.Put(p, "site_log" + i % 3, c => Trunk(c, 0.48f, 0.138f, i % 3));

        private static void Trunk(Craft c, float half, float r, int v)
        {
            c.With(v == 1 ? "#7A5233" : v == 2 ? "#8C6240" : "#6E4A2E", Craft.Wood); var path = new List<Vector3>(); for (var n = 0; n <= 8; n++) { var k = n / 8f; path.Add(P(Mathf.Lerp(-half, half, k), 0.008f * Mathf.Sin(k * 6f + v), 0.008f * Mathf.Cos(k * 5f + v))); } c.Tube(path, k => r * (1f + 0.045f * Mathf.Sin(k * 13f + v * 2f)), 14, false, false);
            foreach (var s in new[] { -1f, 1f }) { var end = path[s < 0f ? 0 : 8]; c.With("#E7C48C", Craft.Paint).Cap(end + P(0.001f * s, 0f), P(s, 0f), r * 1.0f, 14); c.With("#B98852", Craft.Paint); for (var n = 1; n < 4; n++) c.Push(end + P(0.002f * s, 0f), Side).Ring(r * 0.24f * n, 0.005f, 14, 4).Pop(); c.With("#5E3F27", Craft.Wood).Push(end, Side).Ring(r * 0.985f, 0.016f, 14, 5).Pop(); }
            c.With("#5E3F27", Craft.Wood).Tube(P(half * 0.3f, r * 0.7f), P(half * 0.42f, r * 1.45f), 0.036f, 0.026f, 8); c.With("#E7C48C", Craft.Paint).Cap(P(half * 0.42f, r * 1.452f), P(0.12f * half, r * 0.75f).normalized, 0.026f, 8); c.With("#6F9A3E", Craft.Cloth); for (var n = 0; n < 5; n++) { var q = (n * 47f + v * 80f) % 110f - 55f; var up = P(0f, Mathf.Cos(q * Mathf.Deg2Rad), Mathf.Sin(q * Mathf.Deg2Rad)); c.Push(P(half * (-0.72f + 0.14f * n + 0.05f * v), 0f) + up * r * 0.97f, Quaternion.FromToRotation(Vector3.up, up)).Ball(P(0.030f + 0.014f * (n % 3), 0.012f, 0.022f + 0.008f * (n % 2)), 9, 5).Pop(); }
        }

        /// <summary>Budaklı ince dal (y boyunca, 1,1 m), ucunda birkaç yaprak.</summary>
        public static Transform Branch(Transform p, int i) => Craft.Put(p, "site_branch" + i % 2, c =>
        {
            var v = i % 2 == 0 ? 1f : -1f; c.With("#6B4A30", Craft.Wood).Tube(new[] { P(0f, -0.55f), P(0.030f * v, -0.20f), P(-0.014f * v, 0.16f), P(0.036f * v, 0.55f) }, k => Mathf.Lerp(0.040f, 0.017f, k), 8); c.Tube(P(0.012f * v, -0.05f), P(0.17f * v, 0.19f, 0.05f), 0.018f, 0.008f, 6).Tube(P(-0.010f * v, 0.20f), P(-0.13f * v, 0.38f, -0.04f), 0.014f, 0.006f, 6);
            for (var n = 0; n < 7; n++) { var tip = n < 3 ? P(0.17f * v, 0.19f, 0.05f) : n < 5 ? P(-0.13f * v, 0.38f, -0.04f) : P(0.036f * v, 0.55f); var a = n * 2.1f; c.With(n % 2 == 0 ? "#7DB84A" : "#5F9A3C", Craft.Paint).Leaf(tip, P(Mathf.Cos(a), 0.6f, Mathf.Sin(a)).normalized, P(-Mathf.Sin(a), 0.4f, Mathf.Cos(a)).normalized, 0.105f, 0.044f, 0.2f, 4); }
        }, Craft.TwoSided);

        /// <summary>Köşe direği: yükseldikçe uzar; dibi toprağa çakılı, başı halat sargılı.</summary>
        public static Transform Post(Transform p, float h)
        {
            var n = Mathf.Max(3, Mathf.RoundToInt(h * 20f)); var y = n / 20f; return Craft.Put(p, "site_post" + n, c =>
            {
                c.With("#8C6240", Craft.Wood).Tube(new[] { P(0f, -0.08f), P(0.010f, y * 0.35f), P(-0.008f, y * 0.7f), P(0f, y) }, k => 0.086f - 0.012f * k, 12, false, false); c.With("#E7C48C", Craft.Paint).Cap(P(0f, y + 0.001f), Vector3.up, 0.074f, 12); c.With("#B98852", Craft.Paint).Push(P(0f, y + 0.002f), Flat).Ring(0.044f, 0.005f, 12, 4).Ring(0.020f, 0.005f, 10, 4).Pop();
                c.With("#C8A970", Craft.Weave); for (var i = 0; i < 4 && y > 0.4f; i++) c.Push(P(0f, y - 0.10f - 0.030f * i), Flat).Ring(0.078f, 0.018f, 14, 5).Pop(); c.With("#9A7B52", Craft.Stone).Lathe(new[] { R(0.21f, -0.03f), R(0.16f, 0.035f), R(0.085f, 0.055f) }, 14);
            });
        }

        /// <summary>Üst kiriş (x boyunca, 2,66 m): köşelerde halat bağı.</summary>
        public static Transform Beam(Transform p) => Craft.Put(p, "site_beam", c => { Trunk(c, 1.33f, 0.068f, 1); c.With("#C8A970", Craft.Weave); foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < 3; i++) c.Push(P(1.25f * s + 0.030f * (i - 1), 0f), Side).Ring(0.074f, 0.017f, 12, 5).Pop(); });

        // ------------------------------------------------------------ yerel önizleme

        public static void Preview_surprise(Transform t)
        {
            Transform G(float x, float y, float z) { var g = new GameObject("g").transform; g.SetParent(t, false); g.localPosition = P(x, y, z); return g; }
            Shells(G(-1.5f, 0f, -0.9f)); Butterfly(G(-0.6f, 0.45f, -0.9f)); Balloon(G(1.75f, 1.35f, 0.5f)); Kite(G(0.75f, 1.35f, 0.5f)); Castle(G(0.55f, 0f, -0.75f)); for (var i = 0; i < 3; i++) Mushroom(G(-1.7f + 0.5f * i, 0f, 0.35f), i, 1f); var b = SeaFinds.Build(3, G(1.7f, 0f, -0.9f)); b.localScale = Vector3.one * 0.62f; var gull = Delights.Flying(G(-0.5f, 1.5f, 0.6f)); gull.localRotation = Quaternion.Euler(-20f, 150f, 0f);
        }

        public static void Preview_site(Transform t)
        {
            int[] row = { 0, 0, 0, 1, 1, 2 }; float[] col = { -1f, 0f, 1f, -0.5f, 0.5f, 0f }; for (var i = 0; i < 6; i++) Log(t, i).localPosition = P(-1f, 0.16f + row[i] * 0.245f, 0.2f + col[i] * 0.285f); for (var i = 0; i < 4; i++) { var b = Branch(t, i); b.localPosition = P(0.4f + 0.12f * i, 0.10f + 0.05f * i, 0.1f); b.localRotation = Quaternion.Euler(0f, 25f * (i % 2 == 0 ? 1f : -1f), 86f); } Post(t, 1.3f).localPosition = P(1.5f, 0f, 0f); var m = Beam(t); m.localPosition = P(0f, 1.35f, 0.3f);
        }
    }
}
