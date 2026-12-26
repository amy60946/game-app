using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Serbest dalışta aranan eski eşyalar (23 Aralık 2026) ve dipteki dev istiridye. Hepsi kodla, adanın el işi dilinde: pirinç, ahşap, taş; üstlerinde midye ve yosun. Gölgeden tanınsın diye
    /// her birinin dış çizgisi ayrıdır. Boy ≈ 0,8–1 m; orijin tabanda, önü −z.
    /// </summary>
    public static class SeaFinds
    {
        public const int Count = Logic.Places.DiveTrip.Kinds;
        public static readonly string[] Ids = { "anchor", "amphora", "shell", "bottle", "wheel", "lantern", "key", "spyglass", "teapot", "bell" };
        private const string Brass = "#C9973E", Dark = "#8A6428", Iron = "#5C6A70", Wood = "#8C5A34", Rope = "#C8A970", Clay = "#C4703F", Moss = "#4E7F45";

        public static Transform Build(int kind, Transform parent)
        {
            kind = ((kind % Count) + Count) % Count; return Craft.Put(parent, "seafind_" + Ids[kind], c =>
            {
                c.Thin = true;
                switch (kind)
                {
                    case 0: Anchor(c); break; case 1: Amphora(c); break; case 2: Shell(c); break; case 3: Bottle(c); break; case 4: Wheel(c); break;
                    case 5: Lantern(c); break; case 6: Key(c); break; case 7: Spyglass(c); break; case 8: Teapot(c); break; default: Bell(c); break;
                }
            });
        }

        // midye, yosun ve kum birikintisi: eşya uzun zamandır burada
        private static void Crust(Craft c, params Vector3[] at)
        {
            var i = 0; foreach (var p in at) { var r = 0.030f + 0.012f * (i % 3); if (i % 2 == 0) { c.With("#D9D3C2", Craft.Stone, 0.95f).Push(p, Quaternion.Euler(20f * (i % 4) - 30f, 40f * i, 15f)).Lathe(new[] { new Vector2(r, 0f), new Vector2(r * 0.85f, r * 0.6f), new Vector2(r * 0.35f, r * 1.1f), new Vector2(r * 0.22f, r * 0.7f) }, 7).Pop(); } else c.With(Moss, Craft.Cloth, 0.9f).Push(p).Ball(new Vector3(r * 1.5f, r * 0.7f, r * 1.3f), 7, 5).Pop(); i++; }
        }

        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);      // halka yatay: şişe boynu, çan kuşağı
        private static List<Vector3> Arc(float r, float a0, float a1, int n, Vector3 o, bool side = false) { var l = new List<Vector3>(); for (var i = 0; i <= n; i++) { var a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; l.Add(o + (side ? P(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r) : P(Mathf.Cos(a) * r, Mathf.Sin(a) * r))); } return l; }

        private static void Anchor(Craft c)
        {
            c.With(Iron, Craft.Stone, 1.05f); c.Tube(P(0f, 0.10f), P(0f, 0.98f), 0.062f, 0.045f, 8); c.Tube(Arc(0.42f, 200f, 340f, 12, P(0f, 0.47f)), k => Mathf.Lerp(0.040f, 0.068f, Mathf.Sin(k * Mathf.PI)), 8);
            foreach (var s in new[] { -1f, 1f }) { var tip = P(0.395f * s, 0.326f); c.Push(tip, Quaternion.Euler(0f, 0f, -s * 20f)); c.Box(P(0.20f, 0.05f, 0.13f), 0.015f); c.Tube(P(0.02f * s, 0f), P(0.05f * s, 0.17f), 0.055f, 0.008f, 6); c.Pop(); }
            c.With(Wood, Craft.Wood); c.Tube(P(-0.30f, 0.84f), P(0.30f, 0.84f), 0.040f, 0.040f, 8); c.With(Iron, Craft.Shine); c.Push(P(0f, 1.07f), Quaternion.identity).Ring(0.085f, 0.022f, 14, 6).Pop();
            c.With(Rope, Craft.Weave); for (var i = 0; i < 3; i++) c.Push(P(0f, 0.77f + 0.045f * i), Flat).Ring(0.066f, 0.024f, 10, 5).Pop(); c.Tube(new[] { P(0.05f, 0.80f, -0.03f), P(0.20f, 0.62f, -0.09f), P(0.17f, 0.36f, -0.12f), P(0.33f, 0.14f, -0.15f), P(0.55f, 0.04f, -0.10f) }, k => 0.022f, 6);
            Crust(c, P(-0.24f, 0.10f, -0.05f), P(-0.10f, 0.07f, -0.05f), P(0.05f, 0.45f, -0.05f), P(0.18f, 0.09f, -0.05f), P(-0.05f, 0.28f, -0.05f));
        }

        private static void Amphora(Craft c)
        {
            c.With(Clay, Craft.Stone).Lathe(new[] { P2(0.03f, 0f), P2(0.12f, 0.03f), P2(0.24f, 0.22f), P2(0.29f, 0.44f), P2(0.25f, 0.62f), P2(0.12f, 0.75f), P2(0.085f, 0.84f), P2(0.10f, 0.90f), P2(0.145f, 0.93f), P2(0.145f, 0.965f), P2(0.09f, 0.965f), P2(0.07f, 0.86f) }, 18, false, null, k => 1f);
            foreach (var s in new[] { -1f, 1f }) c.Tube(new[] { P(0.09f * s, 0.88f), P(0.24f * s, 0.91f), P(0.32f * s, 0.80f), P(0.29f * s, 0.66f), P(0.22f * s, 0.60f) }, k => 0.030f, 7);
            c.With("#F0E2C0", Craft.Paint); for (var i = 0; i < 2; i++) c.Push(P(0f, 0.50f + 0.075f * i), Flat).Ring(0.283f - 0.014f * i, 0.012f, 20, 5).Pop(); for (var i = 0; i < 10; i++) { var a = i * 36f * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(a) * 0.293f, 0.415f, Mathf.Sin(a) * 0.293f)).Ball(P(0.022f, 0.030f, 0.022f), 6, 5).Pop(); }
            Crust(c, P(0.20f, 0.26f, -0.13f), P(-0.17f, 0.18f, -0.12f), P(0.05f, 0.62f, -0.24f), P(-0.10f, 0.10f, -0.13f), P(-0.24f, 0.52f, -0.13f));
        }

        private static Vector2 P2(float r, float y) => new Vector2(r, y);

        private static void Shell(Craft c)
        {
            // sarmal deniz kabuğu: logaritmik sarımlar, uzun ağız, kahverengi kuşaklar, içi pembe sedef (simgesiyle aynı eğri: art/gercekci/arayuz/buluntu.py shell_spiral)
            const float end = 6.2f * 2f * Mathf.PI, grow = 0.118f, size = 0.50f, face = -0.92f; var tilt = Quaternion.Euler(0f, 0f, -13f);
            Vector3 Raw(float q, float s, float r)
            {
                var e = Mathf.Exp(grow * (q - end)); float sn = Mathf.Sin(s), cs = Mathf.Cos(s), low = Mathf.Max(0f, -sn), rib = 1f + 0.05f * Mathf.Sin(q * 9f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(s - 0.4f)), 2f);
                var x = (0.36f + r * rib * cs) * e; var a = q - end + face; return tilt * P(1.55f * (1f - e) + r * rib * sn * 1.45f * e - 0.45f - 0.35f * e * low * low, x * Mathf.Sin(a), x * Mathf.Cos(a)) * size;
            }
            var floor = 0f; for (var i = 0; i < 90; i++) for (var j = 0; j < 12; j++) floor = Mathf.Min(floor, Raw(end - i * 0.12f, j * 0.5236f, 0.43f).y);
            Vector3 F(float q, float s, float r) => Raw(q, s, r) - P(0f, floor + 0.012f);
            Color pale = UI.Theme.Hex("#FBEAD0"), sand = UI.Theme.Hex("#E9B98A"), band = UI.Theme.Hex("#A9653A");
            c.With("#FFFFFF", Craft.Shine).Sheet(150, 44, (u, w) => F(end * Mathf.Lerp(0.12f, 1f, u), w * 2f * Mathf.PI, 0.43f), new Vector2(8f, 1f), false, (u, w) => 0.94f + 0.06f * Mathf.Sin(u * 420f),
                (u, w) => Color.Lerp(Color.Lerp(sand, pale, 0.5f + 0.5f * Mathf.Sin(u * 61f + w * 5f)), band, 0.62f * Mathf.SmoothStep(0f, 1f, Mathf.Sin(w * 2f * Mathf.PI * 5f + 0.9f * Mathf.Sin(u * 47f)) * 1.1f - 0.1f)));
            c.With("#FFFFFF", Craft.Shine).Sheet(26, 26, (u, w) => F(end - 2.1f * (1f - u), w * 2f * Mathf.PI, 0.405f), new Vector2(1f, 1f), true, null, (u, w) => Color.Lerp(UI.Theme.Hex("#C9485F"), UI.Theme.Hex("#FBCDC2"), u));
            var lip = new Vector3[36]; for (var i = 0; i < 36; i++) lip[i] = F(end, i * Mathf.PI / 18f, 0.418f); c.With("#FBDCCB", Craft.Shine).Tube(lip, k => 0.018f, 8, true);
        }

        private static void Bottle(Craft c)
        {
            c.Push(P(-0.42f, 0.17f), Quaternion.Euler(0f, 0f, -80f));
            c.With("#F3E3B6", Craft.Cloth).Push(P(0f, 0.12f)).Tube(P(0f, 0f), P(0f, 0.36f), 0.085f, 0.085f, 10).Pop(); c.With("#D8483B", Craft.Cloth).Push(P(0f, 0.30f), Flat).Ring(0.088f, 0.016f, 12, 5).Pop();
            c.With("#7CC7A8", Craft.Shine, 1.05f).Lathe(new[] { P2(0.02f, 0.02f), P2(0.15f, 0f), P2(0.175f, 0.04f), P2(0.175f, 0.10f) }, 16); c.Lathe(new[] { P2(0.175f, 0.50f), P2(0.15f, 0.58f), P2(0.075f, 0.66f), P2(0.062f, 0.84f), P2(0.078f, 0.86f), P2(0.078f, 0.90f), P2(0.05f, 0.90f) }, 16);
            for (var i = 0; i < 8; i++) { var a = i * 45f * Mathf.Deg2Rad; c.Tube(P(Mathf.Cos(a) * 0.172f, 0.08f, Mathf.Sin(a) * 0.172f), P(Mathf.Cos(a) * 0.172f, 0.52f, Mathf.Sin(a) * 0.172f), 0.012f, 0.012f, 5, false); } c.Push(P(0f, 0.30f), Flat).Ring(0.174f, 0.011f, 18, 5).Pop();      // cam kaburgalar arasından mektup görünür
            c.With("#A8713F", Craft.Wood).Tube(P(0f, 0.86f), P(0f, 0.98f), 0.050f, 0.060f, 9); c.With(Rope, Craft.Weave); for (var i = 0; i < 3; i++) c.Push(P(0f, 0.70f + 0.035f * i), Flat).Ring(0.074f, 0.017f, 10, 5).Pop(); c.Pop(); Crust(c, P(-0.30f, 0.05f, -0.15f), P(-0.10f, 0.33f, -0.03f), P(0.05f, 0.08f, -0.14f));
        }

        private static void Wheel(Craft c)
        {
            c.Push(P(0f, 0.52f), Quaternion.Euler(-10f, 0f, 0f)); c.With(Wood, Craft.Wood).Ring(0.33f, 0.052f, 28, 8); foreach (var z in new[] { -0.045f, 0.045f }) c.With(Brass, Craft.Shine).Push(P(0f, 0f, z)).Ring(0.33f, 0.018f, 28, 5).Pop(); c.Push(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)); c.With(Brass, Craft.Shine).Lathe(new[] { P2(0.001f, 0.08f), P2(0.06f, 0.075f), P2(0.105f, 0.04f), P2(0.105f, -0.04f), P2(0.06f, -0.075f), P2(0.001f, -0.08f) }, 14); c.Pop();
            for (var i = 0; i < 8; i++) { if (i == 5) continue; var a = i * 45f * Mathf.Deg2Rad; var d = P(Mathf.Cos(a), Mathf.Sin(a)); c.With("#A56C3E", Craft.Wood).Tube(new[] { d * 0.08f, d * 0.20f, d * 0.33f, d * 0.40f, d * 0.46f, d * 0.515f }, k => 0.024f + 0.014f * Mathf.Abs(Mathf.Sin(k * 9.4f)), 7); }      // bir kolu kırık: eski gemi
            c.Pop(); Crust(c, P(-0.30f, 0.35f, -0.06f), P(0.28f, 0.42f, -0.06f), P(0.02f, 0.18f, -0.06f), P(0.20f, 0.78f, -0.02f), P(-0.15f, 0.25f, -0.05f));
        }

        private static void Lantern(Craft c)
        {
            c.With(Dark, Craft.Shine).Lathe(new[] { P2(0.001f, 0f), P2(0.20f, 0f), P2(0.215f, 0.05f), P2(0.16f, 0.09f), P2(0.16f, 0.13f) }, 14); c.With("#FFE9A6", Craft.Shine, 1.1f, 0.55f).Lathe(new[] { P2(0.10f, 0.13f), P2(0.145f, 0.22f), P2(0.145f, 0.42f), P2(0.10f, 0.50f) }, 14); c.With(Brass, Craft.Shine); for (var i = 0; i < 6; i++) { var a = i * 60f * Mathf.Deg2Rad; var d = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); c.Tube(new[] { d * 0.17f + P(0f, 0.10f), d * 0.185f + P(0f, 0.31f), d * 0.15f + P(0f, 0.53f) }, k => 0.014f, 5); } c.Push(P(0f, 0.31f), Flat).Ring(0.182f, 0.012f, 18, 5).Pop();
            c.With(Dark, Craft.Shine).Lathe(new[] { P2(0.20f, 0.51f), P2(0.21f, 0.54f), P2(0.13f, 0.63f), P2(0.075f, 0.66f), P2(0.085f, 0.72f), P2(0.03f, 0.76f), P2(0.001f, 0.77f) }, 14); c.With(Iron, Craft.Shine).Tube(Arc(0.23f, 8f, 172f, 14, P(0f, 0.60f)), k => 0.015f, 6); c.With("#A56C3E", Craft.Wood).Tube(P(-0.07f, 0.83f), P(0.07f, 0.83f), 0.028f, 0.028f, 7); Crust(c, P(0.13f, 0.08f, -0.14f), P(-0.10f, 0.57f, -0.12f), P(-0.16f, 0.05f, -0.10f));
        }

        private static void Key(Craft c)
        {
            c.Push(P(-0.34f, 0.24f), Quaternion.Euler(0f, 0f, -14f)); c.With(Brass, Craft.Shine); for (var i = 0; i < 3; i++) { var a = (90f + i * 90f) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(a) * 0.115f, Mathf.Sin(a) * 0.115f), Quaternion.identity).Ring(0.085f, 0.030f, 16, 7).Pop(); }
            c.Tube(P(0.02f, 0f), P(0.80f, 0f), 0.040f, 0.036f, 9); foreach (var x in new[] { 0.10f, 0.16f, 0.56f }) c.Push(P(x, 0f), Quaternion.Euler(0f, 90f, 0f)).Ring(0.046f, 0.017f, 12, 6).Pop(); c.Push(P(0.67f, -0.10f)).Box(P(0.06f, 0.17f, 0.045f), 0.012f).Pop(); c.Push(P(0.77f, -0.085f)).Box(P(0.06f, 0.14f, 0.045f), 0.012f).Pop(); c.Push(P(0.72f, -0.145f)).Box(P(0.15f, 0.035f, 0.045f), 0.010f).Pop(); c.Pop(); Crust(c, P(-0.18f, 0.17f, -0.05f), P(0.12f, 0.15f, -0.05f), P(-0.42f, 0.13f, -0.04f));
        }

        private static void Spyglass(Craft c)
        {
            c.Push(P(-0.44f, 0.13f), Quaternion.Euler(0f, 0f, -72f)); c.With("#7A3B2E", Craft.Cloth).Tube(P(0f, 0f), P(0f, 0.36f), 0.115f, 0.105f, 14); c.With(Brass, Craft.Shine); c.Tube(P(0f, 0.36f), P(0f, 0.64f), 0.085f, 0.080f, 13); c.Tube(P(0f, 0.64f), P(0f, 0.90f), 0.062f, 0.058f, 12);
            foreach (var (y, r) in new[] { (0.01f, 0.122f), (0.06f, 0.118f), (0.35f, 0.112f), (0.63f, 0.088f), (0.89f, 0.066f) }) c.Push(P(0f, y), Flat).Ring(r, 0.020f, 16, 6).Pop(); c.With("#BFEAF2", Craft.Shine, 1.1f, 0.2f).Push(P(0f, -0.012f), Quaternion.Euler(180f, 0f, 0f)).Lathe(new[] { P2(0.10f, 0f), P2(0.06f, 0.025f), P2(0.001f, 0.033f) }, 14).Pop(); c.Pop(); Crust(c, P(-0.20f, 0.30f, -0.05f), P(0.05f, 0.30f, -0.05f), P(0.30f, 0.40f, -0.04f));
        }

        private static void Teapot(Craft c)
        {
            c.With("#4F9FA8", Craft.Shine).Lathe(new[] { P2(0.001f, 0f), P2(0.15f, 0f), P2(0.16f, 0.03f), P2(0.27f, 0.16f), P2(0.285f, 0.28f), P2(0.22f, 0.40f), P2(0.14f, 0.44f) }, 18); c.With("#3B7F8C", Craft.Shine).Lathe(new[] { P2(0.15f, 0.435f), P2(0.15f, 0.46f), P2(0.09f, 0.51f), P2(0.03f, 0.53f), P2(0.03f, 0.55f), P2(0.05f, 0.58f), P2(0.03f, 0.615f), P2(0.001f, 0.62f) }, 16);
            c.With("#4F9FA8", Craft.Shine).Tube(new[] { P(0.23f, 0.17f), P(0.36f, 0.20f), P(0.43f, 0.32f), P(0.47f, 0.44f), P(0.54f, 0.475f) }, k => Mathf.Lerp(0.072f, 0.034f, k), 9); c.With("#A56C3E", Craft.Wood).Tube(new[] { P(-0.22f, 0.38f), P(-0.37f, 0.42f), P(-0.46f, 0.31f), P(-0.40f, 0.17f), P(-0.26f, 0.13f) }, k => 0.032f, 8);
            for (var i = 0; i < 7; i++) { var a = i * 51.4f * Mathf.Deg2Rad; var o = P(Mathf.Cos(a) * 0.286f, 0.25f, Mathf.Sin(a) * 0.286f); c.With("#F7F0DC", Craft.Paint); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; var t = P(-Mathf.Sin(a), 0f, Mathf.Cos(a)); c.Push(o + t * Mathf.Cos(b) * 0.030f + P(0f, Mathf.Sin(b) * 0.030f)).Ball(P(0.017f, 0.017f, 0.017f), 6, 4).Pop(); } c.With("#F2B33D", Craft.Paint).Push(o).Ball(P(0.018f, 0.018f, 0.018f), 6, 4).Pop(); } Crust(c, P(0.14f, 0.08f, -0.15f), P(-0.16f, 0.36f, -0.12f), P(-0.05f, 0.06f, -0.17f));
        }

        private static void Bell(Craft c)
        {
            c.With(Brass, Craft.Shine).Lathe(new[] { P2(0.001f, 0.66f), P2(0.08f, 0.655f), P2(0.15f, 0.60f), P2(0.185f, 0.48f), P2(0.21f, 0.30f), P2(0.27f, 0.16f), P2(0.335f, 0.09f), P2(0.335f, 0.06f), P2(0.27f, 0.065f), P2(0.20f, 0.20f) }, 20); c.With(Dark, Craft.Shine); foreach (var (y, r) in new[] { (0.14f, 0.287f), (0.47f, 0.190f), (0.51f, 0.182f) }) c.Push(P(0f, y), Flat).Ring(r, 0.014f, 22, 5).Pop(); c.With(Iron, Craft.Stone).Push(P(0.03f, 0.055f)).Ball(P(0.075f, 0.065f, 0.075f), 10, 7).Pop();
            c.With(Dark, Craft.Shine).Push(P(0f, 0.73f), Quaternion.identity).Ring(0.075f, 0.026f, 14, 6).Pop(); c.With(Rope, Craft.Weave).Tube(new[] { P(0f, 0.78f), P(0.10f, 0.85f), P(0.26f, 0.74f), P(0.34f, 0.46f), P(0.42f, 0.18f), P(0.60f, 0.03f) }, k => 0.026f, 6); Crust(c, P(0.20f, 0.16f, -0.20f), P(-0.12f, 0.40f, -0.15f), P(-0.24f, 0.12f, -0.18f), P(0.10f, 0.58f, -0.10f));
        }

        /// <summary>Dev istiridye (≈ 2,6 m): alt kabuk sabit, üst kabuk <paramref name="lid"/> ile açılır; içi sedef.</summary>
        public static Transform Clam(Transform parent, out Transform lid)
        {
            var root = new GameObject("clam").transform; root.SetParent(parent, false); Craft.Put(root, "clam_low", c => { c.Thin = true; Half(c, false); }); lid = new GameObject("lid").transform; lid.SetParent(root, false); lid.localPosition = P(0f, 0.42f, 0.95f); var u = Craft.Put(lid, "clam_top", c => { c.Thin = true; Half(c, true); }); u.localPosition = P(0f, 0f, -0.95f); return root;
        }

        private static void Half(Craft c, bool top)
        {
            const int nu = 60, nv = 12; Vector3 F(float u, float w, float lift) { var a = Mathf.Lerp(-196f, 16f, u) * Mathf.Deg2Rad; var rib = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 7f)); var r = (1.42f + 0.20f * rib * w) * w; var h = (0.52f + 0.13f * rib) * (1f - w * w) * -1f + 0.10f * rib * w; var y = (top ? -h : h) + lift; return P(Mathf.Cos(a) * r * 1.05f, y, 0.95f + Mathf.Sin(a) * r * 1.25f); }
            var o = top ? 0f : 0.42f; float Rib(float u, float w) => 0.62f + 0.42f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 7f)) - 0.12f * Mathf.Abs(Mathf.Sin(w * 26f)); c.With("#8FA7A0", Craft.Stone).Sheet(nu, nv, (u, w) => F(u, 0.03f + 0.97f * w, o), new Vector2(4f, 1.6f), top, Rib, (u, w) => Color.Lerp(UI.Theme.Hex("#6D8C84"), UI.Theme.Hex("#D9CDB0"), w));      // dış yüz
            c.With("#F6E2EA", Craft.Shine, 1.05f, 0.10f).Sheet(nu, nv, (u, w) => F(u, 0.03f + 0.95f * w, o + (top ? -0.07f : 0.07f)), new Vector2(3f, 1.2f), !top, (u, w) => 0.86f + 0.16f * w, (u, w) => Color.Lerp(UI.Theme.Hex("#BFE4EA"), UI.Theme.Hex("#FBD5DF"), w));                                    // sedef iç
            c.With("#7D5BA6", Craft.Cloth, 1.05f); var lip = new List<Vector3>(); for (var i = 0; i <= 120; i++) { var u = i / 120f; lip.Add(F(u, 0.90f + 0.035f * Mathf.Sin(u * 66f), o + (top ? -0.06f : 0.07f)) + P(0f, 0.030f * Mathf.Cos(u * 66f))); } c.Tube(lip, k => 0.050f, 7);      // kıvrımlı manto
            if (top) for (var i = 0; i < 12; i++) { var p = F(0.08f + 0.075f * i, 0.45f + 0.4f * ((i * 7) % 5) / 5f, 0.05f); if (i % 2 == 0) { c.With(i % 4 == 0 ? "#E88B72" : "#D9D3C2", Craft.Stone).Push(p).Lathe(new[] { P2(0.10f, -0.03f), P2(0.075f, 0.07f), P2(0.035f, 0.10f), P2(0.02f, 0.05f) }, 8).Pop(); } else c.With(Moss, Craft.Cloth).Push(p).Ball(P(0.15f, 0.05f, 0.13f), 9, 6).Pop(); }
            else
            {
                c.With("#6B5A44", Craft.Stone).Push(P(0f, 0.46f, 0.98f)).Ball(P(0.62f, 0.17f, 0.20f), 14, 8).Pop();      // menteşe
                c.With("#8E6FC0", Craft.Cloth, 1f, 0.06f).Push(P(0f, 0.40f, 0.42f)).Ball(P(1.12f, 0.26f, 0.92f), 30, 12, d => 1f + 0.05f * Mathf.Sin(d.x * 11f) * Mathf.Sin(d.z * 9f)).Pop();      // yumuşak gövde: kabuğun arası boş kalmaz
                for (var i = 0; i < 26; i++) { var a = i * 2.4f; var r = 0.20f + 0.72f * Mathf.Sqrt(i / 26f); var x = Mathf.Cos(a) * r * 1.05f; var z = Mathf.Sin(a) * r * 0.80f; var h = 0.26f * Mathf.Sqrt(Mathf.Max(0.02f, 1f - r * r * 0.95f)); c.With(i % 3 == 0 ? "#6FE0D0" : "#C9B2F0", Craft.Shine, 1.1f, 0.35f).Push(P(x, 0.41f + h, 0.42f + z)).Ball(P(0.045f, 0.022f, 0.045f), 7, 5).Pop(); }
            }
        }

        /// <summary>Yerel önizleme (tools değil, geliştirme): bütün eşyalar yan yana.</summary>
        public static void Preview_finds(Transform t) { for (var i = 0; i < Count; i++) { var f = Build(i, t); f.localPosition = P((i % 5 - 2) * 1.35f, i < 5 ? 1.35f : 0f, 0f); } }
        public static void Preview_clam(Transform t) { Clam(t, out var lid); lid.localRotation = Quaternion.Euler(48f, 0f, 0f); }
    }
}
