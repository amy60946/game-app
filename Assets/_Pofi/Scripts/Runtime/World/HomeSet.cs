using System;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Okti'nin evinin içi (23 Aralık 2026; eski kum adacığının yerine): tahta zemin, hasır halı, lambri, yuvarlak lombozlardan görünen deniz, hamak, raflar, asılı fenerler, saksılar. Hepsi kodla,
    /// adanın el işi dilinde (Craft). Okti ortada (0, 0, 0), arka duvar z 3,1; kamera −z'den bakar. Ev eşyalarının ızgarası (HomeProps) boş bırakılır.
    /// </summary>
    public static class HomeSet
    {
        internal const float Back = 3.1f; private const float Half = 6.6f, Top = 3.9f; private const string Oak = "#9C6A3C", Dark = "#6E4526", Pale = "#C79A63", Rope = "#CDAE78", Brass = "#C9973E", Plaster = "#F1E1C2";
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);
        private static float H(int i) { var x = Mathf.Sin(i * 127.1f + 3.7f) * 43758.5f; return x - Mathf.Floor(x); }

        public static Transform Build(Transform parent, int paint = 0)
        {
            var root = new GameObject("HomeSet").transform; root.SetParent(parent, false);
            Craft.Put(root, "home_floor3", Floor, null, false); Craft.Put(root, "home_walls", Walls, null, false); Paint(root, paint); Craft.Put(root, "home_rug3", Rug, null, false); foreach (var s in new[] { -1f, 1f }) { var real = Nature.On; var w = Craft.Put(root, real ? "home_window_r" : "home_window", c => Window(c, real), null, false); w.localPosition = P(2.45f * s, 1.92f, Back - 0.10f); if (real) Nature.View(w, P(0f, 0f, 0.05f), 0.66f); }
            var c = Craft.Put(root, "home_curtain", Curtains, Craft.Sail, false); c.localPosition = P(0f, 0f, Back - 0.24f); Craft.Put(root, "home_corner", Corner); Craft.Put(root, "home_shelves", Shelves); var plant = Craft.Put(root, "home_plant", Plant, Craft.Sail); plant.localPosition = P(3.65f, 0f, 2.35f); var plant2 = Craft.Put(root, "home_plant", Plant, Craft.Sail); plant2.localPosition = P(-5.55f, 0f, 1.9f); plant2.localRotation = Quaternion.Euler(0f, 140f, 0f); plant2.localScale = Vector3.one * 0.86f;
            for (var i = 0; i < 3; i++) { var l = Craft.Put(root, "home_lamp3", Lamp, null, false); l.localPosition = P(-1.55f + 1.55f * i + (i == 1 ? 0f : 0f), 3.52f, i == 1 ? 2.75f : 2.1f); l.gameObject.AddComponent<Swing>().Set(1.6f + 0.3f * i, 2.2f, i); } var g = Craft.Put(root, "home_garland", Garland, Craft.Sail, false); g.localPosition = P(0f, 0f, Back - 0.30f); return root;
        }

        private static void Floor(Craft c)
        {
            for (var i = 0; i < 31; i++) { var x = -Half + 0.43f * i; var cut = -1.2f + 3.2f * H(i); foreach (var (a, b) in new[] { (-4.2f, cut), (cut, Back) }) { var k = H(i * 3 + (a < -4f ? 1 : 2)); c.With(Color.Lerp(UI.Theme.Hex("#A87444"), UI.Theme.Hex("#C8955C"), k), Craft.Wood, 0.94f + 0.10f * H(i + 40)).Push(P(x + 0.215f, -0.06f, (a + b) * 0.5f)).Box(P(0.418f, 0.10f, b - a - 0.016f), 0.014f).Pop(); foreach (var z in new[] { a + 0.12f, b - 0.12f }) foreach (var s in new[] { -0.13f, 0.13f }) c.With("#5B4330", Craft.Shine, 0.8f).Push(P(x + 0.215f + s, -0.008f, z)).Ball(P(0.016f, 0.006f, 0.016f), 6, 4).Pop(); } }
            c.With("#3A2616", Craft.Paint, 0.6f).Push(P(0f, -0.16f, -0.5f)).Box(P(Half * 2f + 0.6f, 0.08f, 8f), 0f).Pop();
        }

        private static void Walls(Craft c)
        {
            // üst: badana; hafif el işi dalgası, tavana doğru gölgelenir
            c.With(Plaster, Craft.Lime).Sheet(40, 12, (u, w) => P(Mathf.Lerp(-Half, Half, u), Mathf.Lerp(1.02f, Top, w), Back + 0.012f * Mathf.Sin(u * 61f) * Mathf.Sin(w * 17f)), new Vector2(13f, 3f), false, (u, w) => 1.02f - 0.30f * w * w - 0.10f * Mathf.Abs(u - 0.5f) * 2f, (u, w) => Color.Lerp(UI.Theme.Hex("#F6E8CB"), UI.Theme.Hex("#E6C99A"), w * 0.7f + 0.2f * Mathf.Abs(u - 0.5f)));
            c.With(Pale, Craft.Wood).Push(P(0f, 1.07f, Back - 0.075f)).Box(P(Half * 2f, 0.085f, 0.16f), 0.02f).Pop(); c.With(Dark, Craft.Wood).Push(P(0f, 0.07f, Back - 0.09f)).Box(P(Half * 2f, 0.16f, 0.07f), 0.018f).Pop();
            // direkler: yuvarlak gövde, halat bağ
            foreach (var x in new[] { -6.2f, -3.95f, -0.98f, 0.98f, 3.95f, 6.2f }) { c.With(Oak, Craft.Wood).Tube(new[] { P(x, -0.05f, Back - 0.10f), P(x + 0.03f, 1.3f, Back - 0.11f), P(x - 0.02f, 2.6f, Back - 0.10f), P(x, Top + 0.1f, Back - 0.10f) }, k => 0.115f + 0.012f * Mathf.Sin(k * 9f + x), 10); c.With(Rope, Craft.Weave); for (var i = 0; i < 4; i++) c.Push(P(x, 3.18f + 0.052f * i, Back - 0.10f), Flat).Ring(0.128f, 0.028f, 14, 6).Pop(); }
            c.With(Dark, Craft.Wood).Tube(new[] { P(-Half, 3.42f, Back - 0.16f), P(-2f, 3.45f, Back - 0.17f), P(2f, 3.42f, Back - 0.16f), P(Half, 3.45f, Back - 0.17f) }, k => 0.13f, 10);
            // yan duvar tahtalarının arkası: aradan gök görünmez
            foreach (var s in new[] { -1f, 1f }) c.With("#4A3220", Craft.Wood, 0.6f).Push(P(s * (Half + 0.10f), 1.9f, Back - 3.4f)).Box(P(0.03f, 4.1f, 7.4f), 0f).Pop();
            // tavan mertekleri: kameraya doğru gelir
            for (var i = 0; i < 6; i++) { var x = -5f + 2f * i; c.With(Oak, Craft.Wood, 0.86f).Tube(new[] { P(x, 3.60f, Back), P(x, 3.86f, 1.2f), P(x, 4.2f, -1.4f) }, k => 0.10f, 8); }
            foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < 14; i++) { var z = Back - 0.24f - 0.46f * i; var k = H(i * 7 + (s > 0f ? 50 : 0)); c.With(Color.Lerp(UI.Theme.Hex("#B98A56"), UI.Theme.Hex("#D3A871"), k), Craft.Wood, 0.86f).Push(P(s * (Half + 0.04f), 1.9f, z)).Box(P(0.06f, 3.9f, 0.448f), 0.014f).Pop(); }
        }

        /// <summary>Çocuğun seçtiği duvar boyası (Evi süsle): iki ton, tahta tahta değişir.</summary>
        public static readonly string[][] Paints = { new[] { "#4E9C96", "#6FB8AC" }, new[] { "#D9785C", "#EBA17E" }, new[] { "#D9A441", "#F0C871" }, new[] { "#6E9A58", "#97BD79" }, new[] { "#8E7DB8", "#B3A3D4" }, new[] { "#5A8FC0", "#86B6DC" } };

        public static void Paint(Transform root, int paint)
        {
            if (root == null) return; var i = ((paint % Paints.Length) + Paints.Length) % Paints.Length; var old = root.Find("Wainscot"); if (old != null) { old.name = "Old"; UnityEngine.Object.Destroy(old.gameObject); }
            var t = Craft.Put(root, "home_wains" + i, c => { for (var k = 0; k < 44; k++) { var x = -Half + 0.30f * k; c.With(Color.Lerp(UI.Theme.Hex(Paints[i][0]), UI.Theme.Hex(Paints[i][1]), H(k * 5)), Craft.Wood, 0.92f + 0.12f * H(k + 9)).Push(P(x + 0.15f, 0.52f, Back - 0.045f)).Box(P(0.288f, 1.04f, 0.055f), 0.014f).Pop(); } }, null, false); t.name = "Wainscot";
        }

        private static void Rug(Craft c)
        {
            c.Fine = 1.8f;
            // hasır halı: iç içe örgü şeritler, dalga ve deniz kabuğu motifi, saçaklı kenar
            string[] band = { "#E9D3A2", "#D9694A", "#F0DDB0", "#3E8F9A", "#F0DDB0", "#E0A54A", "#C9A36A" }; float[] r = { 0f, 0.30f, 0.40f, 0.66f, 0.86f, 0.98f, 1.10f, 1.22f }; for (var i = 0; i < band.Length; i++) { float a = r[i], b = r[i + 1]; var y = 0.020f + 0.003f * (i % 2); c.With(band[i], Craft.Weave).Sheet(64, 2, (u, w) => { var t = -u * 2f * Mathf.PI; var q = Mathf.Lerp(a, b, w); return P(Mathf.Cos(t) * q * 1.16f, y, Mathf.Sin(t) * q); }, new Vector2(7f * b, 1.2f * (b - a) * 3f), false, (u, w) => 0.93f + 0.07f * Mathf.Sin(w * 3.14f)); }
            c.With("#3E8F9A", Craft.Cloth); for (var i = 0; i < 16; i++) { var t = i * 22.5f * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(t) * 0.53f * 1.16f, 0.026f, Mathf.Sin(t) * 0.53f), Quaternion.Euler(0f, -t * Mathf.Rad2Deg, 0f)).Ball(P(0.055f, 0.006f, 0.032f), 8, 4).Pop(); }
            c.With("#F6ECD2", Craft.Cloth); for (var i = 0; i < 12; i++) { var t = (i * 30f + 15f) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(t) * 0.76f * 1.16f, 0.026f, Mathf.Sin(t) * 0.76f), Quaternion.Euler(0f, -t * Mathf.Rad2Deg, 0f)).Ball(P(0.035f, 0.006f, 0.05f), 8, 4).Pop(); }
            c.With("#EAD7AC", Craft.Weave); for (var i = 0; i < 88; i++) { var t = i / 88f * 2f * Mathf.PI; var d = P(Mathf.Cos(t) * 1.16f, 0f, Mathf.Sin(t)); c.Tube(new[] { d * 1.20f + P(0f, 0.018f), d * (1.27f + 0.03f * H(i)) + P(0f, 0.012f), d * (1.33f + 0.04f * H(i + 3)) + P(0.02f * (H(i + 8) - 0.5f), 0.006f) }, k => 0.011f, 4, false, false); }
        }

        private static void Window(Craft c, bool real)
        {
            // lombozun dışı: gök, bulut, deniz ve uzak ada (kendi ışığıyla aydınlık)
            if (!real) c.With("#FFFFFF", Craft.Paint, 1.02f, 0.42f).Sheet(44, 14, (u, w) => { var t = u * 2f * Mathf.PI; return P(Mathf.Cos(t) * 0.64f * w, Mathf.Sin(t) * 0.64f * w, 0.05f); }, Vector2.one, true, null, (u, w) =>
            {
                var t = u * 2f * Mathf.PI; float x = Mathf.Cos(t) * w, y = Mathf.Sin(t) * w; var sky = Color.Lerp(UI.Theme.Hex("#CDEBF4"), UI.Theme.Hex("#63B4E4"), Mathf.Clamp01(y * 0.9f + 0.1f)); var cloud = Mathf.Exp(-((x + 0.25f) * (x + 0.25f) * 9f + (y - 0.42f) * (y - 0.42f) * 46f)) + 0.8f * Mathf.Exp(-((x - 0.42f) * (x - 0.42f) * 16f + (y - 0.62f) * (y - 0.62f) * 60f)); sky = Color.Lerp(sky, Color.white, Mathf.Clamp01(cloud * 1.3f));
                if (y > -0.10f) return sky; var sea = Color.Lerp(UI.Theme.Hex("#2A8FB6"), UI.Theme.Hex("#62CDCB"), Mathf.Clamp01((-0.10f - y) * 1.5f)); if (Mathf.Sin(y * 90f + Mathf.Sin(x * 9f) * 2f) > 0.82f) sea = Color.Lerp(sea, Color.white, 0.35f); return y < -0.72f ? UI.Theme.Hex("#EED9A4") : sea;
            });
            if (!real) { c.With("#4F9A6A", Craft.Paint, 0.95f, 0.30f).Push(P(0.20f, -0.035f, 0.035f)).Ball(P(0.20f, 0.075f, 0.01f), 14, 6).Pop(); c.With("#7FB87A", Craft.Paint, 1f, 0.30f).Push(P(0.05f, -0.05f, 0.03f)).Ball(P(0.12f, 0.045f, 0.01f), 12, 6).Pop(); }
            c.With(Oak, Craft.Wood).Ring(0.72f, 0.10f, 40, 9); c.With(Brass, Craft.Shine).Push(P(0f, 0f, -0.05f)).Ring(0.655f, 0.030f, 40, 7).Pop(); for (var i = 0; i < 8; i++) { var t = (i * 45f + 22f) * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(t) * 0.735f, Mathf.Sin(t) * 0.735f, -0.095f)).Ball(P(0.030f, 0.030f, 0.018f), 8, 5).Pop(); }
            c.With(Pale, Craft.Wood); c.Push(P(0f, 0f, -0.01f)).Box(P(1.28f, 0.045f, 0.045f), 0.012f).Pop(); c.Push(P(0f, 0f, -0.01f)).Box(P(0.045f, 1.28f, 0.045f), 0.012f).Pop();
            // pervaz: saksı, kabuk, mum
            c.With(Pale, Craft.Wood).Push(P(0f, -0.86f, -0.10f)).Box(P(1.50f, 0.07f, 0.34f), 0.018f).Pop(); c.With("#C4703F", Craft.Stone).Push(P(-0.44f, -0.83f, -0.12f)).Lathe(new[] { Q(0.001f, 0f), Q(0.075f, 0f), Q(0.105f, 0.15f), Q(0.12f, 0.15f), Q(0.12f, 0.19f), Q(0.095f, 0.19f), Q(0.09f, 0.16f) }, 12).Pop(); for (var i = 0; i < 9; i++) { var t = i * 40f * Mathf.Deg2Rad; c.With(i % 2 == 0 ? "#5E9E48" : "#7AB85A", Craft.Cloth).Leaf(P(-0.44f, -0.66f, -0.12f), P(Mathf.Cos(t) * 0.8f, 1f, Mathf.Sin(t) * 0.8f).normalized, Vector3.up, 0.20f, 0.05f, 0.5f, 4); }
            for (var i = 0; i < 4; i++) { var t = i * 1.7f; var o = P(-0.44f + 0.08f * Mathf.Cos(t), -0.48f + 0.03f * i, -0.12f + 0.07f * Mathf.Sin(t)); c.With(i % 2 == 0 ? "#F27C9A" : "#FFC95E", Craft.Cloth); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.Push(o + P(Mathf.Cos(b) * 0.026f, Mathf.Sin(b) * 0.026f)).Ball(P(0.018f, 0.018f, 0.010f), 6, 4).Pop(); } c.With("#FFF2C0", Craft.Paint).Push(o + P(0f, 0f, -0.008f)).Ball(P(0.012f, 0.012f, 0.010f), 6, 4).Pop(); }
            c.With("#F0B79A", Craft.Shine).Push(P(0.38f, -0.80f, -0.14f), Quaternion.Euler(-70f, 25f, 0f)).Sheet(16, 5, (u, w) => { var t = Mathf.Lerp(-70f, 70f, u) * Mathf.Deg2Rad; var q = 0.15f * w * (1f + 0.05f * Mathf.Cos(u * 50f)); return P(Mathf.Sin(t) * q, Mathf.Cos(t) * q, -0.03f * (1f - w * w) + 0.006f * Mathf.Cos(u * 50f)); }, Vector2.one, true, (u, w) => 0.85f + 0.2f * Mathf.Abs(Mathf.Cos(u * 25f))).Pop();
        }

        private static void Curtains(Craft c)
        {
            foreach (var x0 in new[] { -2.45f, 2.45f }) foreach (var s in new[] { -1f, 1f }) c.With("#F4EBD6", Craft.Cloth).Sheet(16, 10, (u, w) => { var gather = Mathf.Lerp(1f, 0.52f, Mathf.Sin(Mathf.Clamp01(w * 1.25f) * Mathf.PI * 0.5f)); var x = x0 + s * (0.98f - u * 0.50f * gather); return P(x, 2.84f - 1.55f * w, 0.04f * Mathf.Sin(u * 22f) * (0.5f + w)); }, new Vector2(1f, 3f), s > 0f, (u, w) => 0.86f + 0.16f * Mathf.Sin(u * 22f), (u, w) => w > 0.86f || w > 0.76f && w < 0.80f ? UI.Theme.Hex("#4E9C96") : UI.Theme.Hex("#F8EFDC"));
            foreach (var x0 in new[] { -2.45f, 2.45f }) { c.With("#8A5A30", Craft.Wood).Tube(P(x0 - 1.14f, 2.86f), P(x0 + 1.14f, 2.86f), 0.028f, 0.028f, 8); foreach (var s in new[] { -1f, 1f }) { c.With(Brass, Craft.Shine).Push(P(x0 + s * 1.17f, 2.86f)).Ball(P(0.055f, 0.055f, 0.055f), 9, 7).Pop(); c.With("#D9694A", Craft.Cloth).Push(P(x0 + s * 0.86f, 1.62f, -0.02f), Quaternion.Euler(70f, 0f, s * 12f)).Ring(0.115f, 0.026f, 14, 6).Pop(); } }
        }

        private static void Corner(Craft c)
        {
            // sol köşe: iki direk arasında çizgili hamak, yastık ve sarkan battaniye
            Vector3 A = P(-5.75f, 1.55f, 2.55f), B = P(-3.95f, 1.62f, 2.62f); string[] col = { "#E9C46A", "#F4EBD6", "#D9694A", "#F4EBD6", "#3E8F9A", "#F4EBD6" }; for (var i = 0; i < 6; i++) { var z0 = -0.36f + 0.12f * i; c.With(col[i], Craft.Weave).Sheet(18, 2, (u, w) => { var k = 4f * u * (1f - u); var q = Vector3.Lerp(A, B, 0.10f + 0.80f * u); var z = (z0 + 0.12f * w) * (0.25f + 0.75f * k); return q + P(0f, -0.78f * k + 0.9f * z * z, z - 0.10f * k); }, new Vector2(3f, 0.4f), false, (u, w) => 0.95f); c.Sheet(18, 2, (u, w) => { var k = 4f * u * (1f - u); var q = Vector3.Lerp(A, B, 0.10f + 0.80f * u); var z = (z0 + 0.12f * w) * (0.25f + 0.75f * k); return q + P(0f, -0.80f * k + 0.9f * z * z, z - 0.10f * k); }, new Vector2(3f, 0.4f), true, (u, w) => 0.72f); }
            c.With(Rope, Craft.Weave); foreach (var (from, u) in new[] { (A, 0.10f), (B, 0.90f) }) for (var i = 0; i < 5; i++) { var k = 4f * u * (1f - u); var to = Vector3.Lerp(A, B, u) + P(0f, -0.78f * k, (-0.32f + 0.16f * i) * (0.25f + 0.75f * k)); c.Tube(from, to, 0.012f, 0.012f, 5, false); }
            c.With("#3E8F9A", Craft.Cloth).Push(P(-5.28f, 1.20f, 2.42f), Quaternion.Euler(-20f, 10f, 34f)).Ball(P(0.24f, 0.11f, 0.18f), 14, 8).Pop();
            // sandık: demir köşebent, halat kulp, üstünde katlı battaniye
            c.Push(P(-4.85f, 0f, 2.25f), Quaternion.Euler(0f, 12f, 0f)); for (var i = 0; i < 4; i++) c.With(i % 2 == 0 ? "#A87444" : "#9A6638", Craft.Wood).Push(P(0f, 0.08f + 0.125f * i)).Box(P(0.98f, 0.118f, 0.56f), 0.016f).Pop(); c.With("#B47C48", Craft.Wood).Push(P(0f, 0.545f)).Box(P(1.04f, 0.075f, 0.62f), 0.025f).Pop(); c.With("#6B747A", Craft.Shine); foreach (var x in new[] { -0.36f, 0.36f }) c.Push(P(x, 0.28f, 0f)).Box(P(0.07f, 0.565f, 0.585f), 0.01f).Pop(); c.With(Brass, Craft.Shine).Push(P(0f, 0.42f, -0.29f)).Box(P(0.12f, 0.15f, 0.03f), 0.012f).Pop(); foreach (var (col2, y) in new[] { ("#D9694A", 0.62f), ("#F0DDB0", 0.69f), ("#5DA88F", 0.76f) }) c.With(col2, Craft.Cloth).Push(P(0.10f, y, 0f), Quaternion.Euler(0f, 4f * (y * 10f % 3f), 0f)).Box(P(0.56f, 0.068f, 0.40f), 0.03f).Pop(); c.Pop();
        }

        private static void Shelves(Craft c)
        {
            // sağ köşe: ip askılı üç raf; kitap, kavanoz, tekne maketi, deniz yıldızı, küçük küre
            const float X = 5.05f; var z = Back - 0.24f; for (var i = 0; i < 3; i++) { var y = 1.42f + 0.60f * i; c.With(i % 2 == 0 ? Oak : Pale, Craft.Wood).Push(P(X, y, z)).Box(P(1.62f, 0.055f, 0.34f), 0.016f).Pop(); }
            foreach (var s in new[] { -0.72f, 0.72f }) foreach (var dz in new[] { -0.13f, 0.13f }) c.With(Rope, Craft.Weave).Tube(P(X + s, 1.38f, z + dz), P(X + s * 0.96f, 3.30f, z + dz * 0.3f), 0.014f, 0.014f, 5, false);
            string[] bk = { "#D9694A", "#3E8F9A", "#E0A54A", "#6D8C54", "#8A5AA0", "#C4524A", "#4A78B0" }; var x = X - 0.62f; for (var i = 0; i < 7; i++) { var w = 0.055f + 0.03f * H(i); var h = 0.25f + 0.10f * H(i + 5); c.With(bk[i], Craft.Cloth).Push(P(x + w * 0.5f, 1.45f + h * 0.5f, z - 0.02f), Quaternion.Euler(0f, 0f, i == 6 ? -14f : 0f)).Box(P(w, h, 0.22f), 0.010f).Pop(); c.With("#F6E7B8", Craft.Paint).Push(P(x + w * 0.5f, 1.45f + h * 0.72f, z - 0.132f)).Box(P(w * 0.7f, 0.022f, 0.004f), 0f).Pop(); x += w + 0.008f; }
            for (var i = 0; i < 3; i++) { var p = P(X + 0.18f + 0.22f * i, 1.45f, z); string[] jam = { "#E86A5A", "#F2B33D", "#8CC152" }; c.With(jam[i], Craft.Shine, 1.05f, 0.06f).Push(p).Lathe(new[] { Q(0.001f, 0f), Q(0.075f, 0f), Q(0.085f, 0.03f), Q(0.085f, 0.15f), Q(0.062f, 0.19f) }, 12).Pop(); c.With("#F4EBD6", Craft.Cloth).Push(p + P(0f, 0.185f)).Lathe(new[] { Q(0.092f, -0.02f), Q(0.080f, 0.015f), Q(0.05f, 0.03f), Q(0.001f, 0.034f) }, 12).Pop(); c.With("#C4524A", Craft.Weave).Push(p + P(0f, 0.180f), Flat).Ring(0.070f, 0.008f, 12, 4).Pop(); }
            // yelkenli maketi
            c.Push(P(X - 0.30f, 2.055f, z)); c.With("#A65A32", Craft.Wood).Sheet(12, 6, (u, w) => { var k = Mathf.Lerp(-1f, 1f, u); var a = Mathf.Lerp(-90f, 90f, w) * Mathf.Deg2Rad; var q = 0.10f * Mathf.Pow(1f - k * k, 0.6f); return P(k * 0.28f, 0.11f - Mathf.Cos(a) * q * 0.95f, Mathf.Sin(a) * q); }, Vector2.one, true); c.With(Pale, Craft.Wood).Push(P(0f, 0.108f)).Ball(P(0.26f, 0.010f, 0.085f), 14, 4).Pop(); c.With(Dark, Craft.Wood).Tube(P(0f, 0.10f), P(0f, 0.50f), 0.010f, 0.007f, 6); foreach (var f in new[] { true, false }) c.With("#F8EFDC", Craft.Cloth).Sheet(6, 6, (u, w) => P(0.02f + 0.20f * u * (1f - w), 0.15f + 0.33f * w, -0.03f * Mathf.Sin(u * 3.1f) * (1f - w) + (f ? 0f : 0.004f)), Vector2.one, f, null, (u, w) => w > 0.35f && w < 0.5f ? UI.Theme.Hex("#D9694A") : UI.Theme.Hex("#F8EFDC")); c.Pop();
            // küre
            c.With("#4FA3C7", Craft.Shine).Push(P(X + 0.38f, 2.28f, z)).Ball(P(0.135f, 0.135f, 0.135f), 18, 12).Pop(); c.With("#7DB65A", Craft.Cloth); for (var i = 0; i < 6; i++) { var a = i * 2.4f; var d = P(Mathf.Cos(a) * 0.75f, Mathf.Sin(i * 1.9f) * 0.6f, -Mathf.Abs(Mathf.Sin(a))).normalized; c.Push(P(X + 0.38f, 2.28f, z) + d * 0.128f, Quaternion.FromToRotation(Vector3.up, d)).Ball(P(0.055f, 0.012f, 0.040f), 8, 4).Pop(); } c.With(Brass, Craft.Shine).Push(P(X + 0.38f, 2.28f, z), Quaternion.Euler(0f, 0f, 20f)).Ring(0.158f, 0.010f, 24, 5).Pop(); c.Push(P(X + 0.38f, 2.055f, z)).Lathe(new[] { Q(0.001f, 0.09f), Q(0.018f, 0.08f), Q(0.022f, 0.03f), Q(0.08f, 0.012f), Q(0.085f, 0f) }, 12).Pop();
            // üst raf: sepet, deniz yıldızı, mercan
            c.With("#D9B06E", Craft.Weave).Push(P(X - 0.38f, 2.65f, z)).Lathe(new[] { Q(0.001f, 0f), Q(0.13f, 0f), Q(0.17f, 0.10f), Q(0.18f, 0.17f), Q(0.16f, 0.17f), Q(0.14f, 0.08f) }, 14).Pop(); for (var i = 0; i < 5; i++) c.With(i % 2 == 0 ? "#E88B72" : "#F4D9A0", Craft.Cloth).Push(P(X - 0.38f + 0.08f * Mathf.Cos(i * 1.3f), 2.80f, z + 0.07f * Mathf.Sin(i * 1.3f))).Ball(P(0.065f, 0.06f, 0.065f), 9, 7).Pop();
            c.With("#F08A5D", Craft.Cloth); for (var i = 0; i < 5; i++) { var a = (90f + 72f * i) * Mathf.Deg2Rad; var d = P(Mathf.Cos(a), Mathf.Sin(a)); c.Tube(new[] { P(X + 0.30f, 2.83f, z), P(X + 0.30f, 2.83f, z) + d * 0.09f, P(X + 0.30f, 2.83f, z) + d * 0.17f }, k => Mathf.Lerp(0.052f, 0.014f, k), 7); }
        }

        private static void Plant(Craft c)
        {
            c.Fine = 2f;
            // hasır saksıda iri yapraklı bitki
            c.With("#C99A5B", Craft.Weave).Lathe(new[] { Q(0.001f, 0f), Q(0.24f, 0f), Q(0.31f, 0.14f), Q(0.33f, 0.32f), Q(0.30f, 0.46f), Q(0.33f, 0.50f), Q(0.27f, 0.50f), Q(0.25f, 0.42f) }, 18); foreach (var y in new[] { 0.16f, 0.34f }) c.With(y < 0.2f ? "#D9694A" : "#3E8F9A", Craft.Weave).Push(P(0f, y), Flat).Ring(y < 0.2f ? 0.315f : 0.328f, 0.018f, 22, 5).Pop(); c.With("#4A3322", Craft.Stone).Push(P(0f, 0.43f)).Ball(P(0.26f, 0.03f, 0.26f), 14, 5).Pop();
            for (var i = 0; i < 13; i++) { var a = i * 137.5f * Mathf.Deg2Rad; var up = 0.55f + 0.85f * H(i); var o = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); var tip = P(0f, 0.45f) + o * (0.22f + 0.26f * H(i + 4)) + P(0f, up); c.With("#5C8A3E", Craft.Cloth).Tube(new[] { P(0f, 0.42f) + o * 0.05f, Vector3.Lerp(P(0f, 0.42f), tip, 0.55f) + P(0f, 0.10f), tip }, k => 0.016f, 5, false, false); c.With(i % 3 == 0 ? "#3F8F52" : i % 3 == 1 ? "#57A85A" : "#7CC06A", Craft.Cloth, 1.02f).Leaf(tip, (o + P(0f, 0.15f)).normalized, Vector3.up, 0.46f + 0.16f * H(i + 7), 0.17f, 0.75f, 8); }
        }

        private static void Lamp(Craft c)
        {
            // asılı fener: halat, pirinç kapak, ışıklı cam
            c.With(Rope, Craft.Weave).Tube(P(0f, 0.25f), P(0f, -0.52f), 0.013f, 0.013f, 5, false); c.Push(P(0f, -0.98f)); c.With(Brass, Craft.Shine).Lathe(new[] { Q(0.001f, 0.47f), Q(0.03f, 0.45f), Q(0.045f, 0.39f), Q(0.15f, 0.31f), Q(0.16f, 0.28f), Q(0.12f, 0.28f) }, 14); c.With("#FFE2A0", Craft.Shine, 1.15f, 0.75f).Lathe(new[] { Q(0.085f, 0.04f), Q(0.125f, 0.10f), Q(0.125f, 0.22f), Q(0.095f, 0.29f) }, 14); c.With(Brass, Craft.Shine).Lathe(new[] { Q(0.12f, 0.05f), Q(0.14f, 0.02f), Q(0.10f, -0.02f), Q(0.001f, -0.03f) }, 14); for (var i = 0; i < 5; i++) { var a = i * 72f * Mathf.Deg2Rad; var d = P(Mathf.Cos(a), 0f, Mathf.Sin(a)); c.Tube(new[] { d * 0.125f + P(0f, 0.03f), d * 0.148f + P(0f, 0.16f), d * 0.135f + P(0f, 0.29f) }, k => 0.009f, 5, false, false); } c.Pop();
        }

        private static void Garland(Craft c)
        {
            // Okti'nin arkasındaki direkler arasında: ip, resim kartları, kabuk ve küçük bayraklar
            Vector3 At(float u) => P(Mathf.Lerp(-0.92f, 0.92f, u), 2.98f - 0.95f * u * (1f - u), 0f); var line = new Vector3[17]; for (var i = 0; i < 17; i++) line[i] = At(i / 16f); c.With(Rope, Craft.Weave).Tube(line, k => 0.011f, 5, false, false);
            string[] sky = { "#8FD0E8", "#F7C58A", "#A9DDB0" }; for (var i = 0; i < 3; i++) { var p = At(0.2f + 0.3f * i) + P(0f, -0.20f, -0.01f); c.Push(p, Quaternion.Euler(0f, 0f, -7f + 7f * i)); c.With("#FFF8E8", Craft.Paint).Box(P(0.27f, 0.31f, 0.012f), 0.006f); c.With(sky[i], Craft.Paint).Push(P(0f, 0.025f, -0.008f)).Box(P(0.22f, 0.21f, 0.006f), 0f).Pop(); c.With(i == 1 ? "#E0704A" : "#4E9C6A", Craft.Paint).Push(P(-0.02f, -0.02f, -0.012f)).Ball(P(0.075f, 0.05f, 0.004f), 10, 5).Pop(); c.With("#FFE27A", Craft.Paint).Push(P(0.06f, 0.08f, -0.012f)).Ball(P(0.022f, 0.022f, 0.004f), 8, 4).Pop(); c.With("#C98A4A", Craft.Wood).Push(P(0f, 0.17f, -0.006f)).Box(P(0.026f, 0.07f, 0.022f), 0.006f).Pop(); c.Pop(); }
        }

        /// <summary>Tavandan asılı şey: hafif, düzenli salınım.</summary>
        private sealed class Swing : MonoBehaviour
        {
            private float _w, _a, _p; public void Set(float w, float a, float p) { _w = w; _a = a; _p = p; }
            private void Update() { var k = UI.Theme.ReduceMotion ? 0f : 1f; transform.localRotation = Quaternion.Euler(_a * 0.6f * k * Mathf.Sin(Time.time * _w * 0.8f + _p), 0f, _a * k * Mathf.Sin(Time.time * _w + _p * 2f)); }
        }

        public static void Preview_home(Transform t) => Build(t);
    }
}
