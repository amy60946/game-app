using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Yiyecek, temizlik malzemesi ve tohum torbaları, adanın el işi dilinde (23 Aralık 2026). Orijin ortada, en uzun kenar ~0,4 m; önü −z.
    /// Dükkân, çanta ve tepsideki simgeler bu modellerden çekilir; Okti'nin yediği ve bahçede toplanan ürün aynı modeldir.
    /// </summary>
    public static class FoodCraft
    {
        private const string Coral = "#DE6F50", Sea = "#3E8F9A", Sun = "#F0B84A", Leafy = "#5E9E54", Lime = "#86C06A", Cream = "#F6ECD6", Oak = "#9C6A3C", Rope = "#CDAE78";
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Quaternion R(float x, float y, float z) => Quaternion.Euler(x, y, z);
        private static readonly Quaternion Flat = Quaternion.Euler(90f, 0f, 0f);
        private static float H(int i) { var x = Mathf.Sin(i * 57.3f + 2.1f) * 43758.5f; return x - Mathf.Floor(x); }

        internal static readonly Dictionary<string, System.Action<Craft>> Items = new Dictionary<string, System.Action<Craft>>
        {
            ["food_apple"] = Apple, ["food_coconut"] = Coconut, ["food_bread"] = Bread, ["food_watermelon"] = Watermelon, ["food_carrot"] = Carrot, ["food_fish"] = Fish, ["food_icecream"] = IceCream, ["food_corn"] = Corn, ["food_tomato"] = Tomato,
            ["food_strawberry"] = Strawberry, ["food_pumpkin"] = Pumpkin, ["food_banana"] = Banana, ["food_simit"] = Simit, ["food_honey"] = Honey, ["food_soup"] = Soup,
            ["clean_soap"] = Soap, ["clean_bubble_bath"] = BubbleBath, ["clean_sponge"] = Sponge, ["clean_brush"] = Brush, ["clean_shampoo"] = Shampoo,
            ["seed_carrot"] = c => Pack(c, "#F2C27A", Carrot, 0.42f, 28f), ["seed_corn"] = c => Pack(c, "#9CC8A0", Corn, 0.42f, 20f), ["seed_tomato"] = c => Pack(c, "#8FC4D8", Tomato, 0.50f, 0f), ["seed_watermelon"] = c => Pack(c, "#F4B6A6", Watermelon, 0.44f, 0f), ["seed_strawberry"] = c => Pack(c, "#C9E0A0", Strawberry, 0.46f, 10f), ["seed_pumpkin"] = c => Pack(c, "#C4B2E0", Pumpkin, 0.44f, 0f),
        };

        public static Transform Build(string id, Transform parent) => Items.TryGetValue(id, out var f) ? Craft.Put(parent, "food_" + id, c => { c.Thin = true; f(c); }) : null;

        /// <summary>Boyuna dilimli meyve gövdesi (elma, domates, balkabağı): alttan üste, dilim araları hafif gömük.</summary>
        private static void Pome(Craft c, float r, float h, int lobes, float deep, float dimple, System.Func<float, float, Color> tint) => c.Sheet(40, 16, (u, w) =>
        {
            var t = -u * 2f * Mathf.PI; var a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, w); var q = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 0.82f) * r * (1f - deep * Mathf.Pow(Mathf.Abs(Mathf.Cos(t * lobes * 0.5f)), 6f) * Mathf.Cos(a)); var y = Mathf.Sin(a) * h - (w > 0.5f ? dimple * Mathf.Exp(-q * q / (r * r * 0.05f)) : -dimple * 0.5f * Mathf.Exp(-q * q / (r * r * 0.04f)));
            return P(Mathf.Cos(t) * q, y, Mathf.Sin(t) * q);
        }, new Vector2(1f, 1f), true, (u, w) => 0.80f + 0.24f * w, tint);
        private static Color Mix(string a, string b, float k) => Color.Lerp(UI.Theme.Hex(a), UI.Theme.Hex(b), Mathf.Clamp01(k));
        /// <summary>Yastık biçimi (yumuşak köşeli kutu): sabun, şişe tabanı.</summary>
        private static float Pillow(Vector3 q) => Mathf.Pow(Mathf.Pow(Mathf.Abs(q.x), 4.5f) + Mathf.Pow(Mathf.Abs(q.y), 4.5f) + Mathf.Pow(Mathf.Abs(q.z), 4.5f) + 0.0001f, -1f / 4.5f);
        private static void Stem(Craft c, float y, float h, string col = "#6E4A28") => c.With(col, Craft.Wood).Tube(new[] { P(0f, y), P(0.012f, y + h * 0.5f), P(0.035f, y + h) }, k => 0.013f + 0.004f * k, 7);

        private static void Apple(Craft c)
        {
            c.With("#FFFFFF", Craft.Shine); Pome(c, 0.185f, 0.165f, 0, 0f, 0.055f, (u, w) => { var s = Mathf.Sin(u * 80f + Mathf.Sin(w * 9f) * 2f); return Color.Lerp(Mix("#C9342C", "#E8553C", w), UI.Theme.Hex("#F4B24E"), Mathf.Clamp01((w - 0.62f) * 1.9f) * (0.55f + 0.25f * s)); }); Stem(c, 0.10f, 0.13f); c.With("#FFFFFF", Craft.Cloth).With("#69B04E", Craft.Cloth).Leaf(P(0.015f, 0.165f), P(0.9f, 0.42f, -0.35f).normalized, Vector3.up, 0.20f, 0.095f, 0.45f, 8);
        }
        private static void Tomato(Craft c)
        {
            c.With("#FFFFFF", Craft.Shine); Pome(c, 0.195f, 0.150f, 6, 0.06f, 0.040f, (u, w) => Mix("#CF3526", "#F06A3E", w * 1.05f)); c.With("#4F9444", Craft.Cloth); for (var i = 0; i < 6; i++) { var t = i * 60f * Mathf.Deg2Rad; c.Leaf(P(0f, 0.132f), P(Mathf.Cos(t), 0.52f, Mathf.Sin(t)).normalized, Vector3.up, 0.16f, 0.048f, 0.75f, 6); } Stem(c, 0.12f, 0.09f, "#5B8A3C");
        }
        private static void Pumpkin(Craft c)
        {
            c.With("#FFFFFF", Craft.Cloth); Pome(c, 0.225f, 0.155f, 9, 0.17f, 0.045f, (u, w) => Mix("#D9731F", "#F6A43C", 0.35f + 0.5f * w + 0.15f * Mathf.Sin(u * 57f))); c.With("#6E8A3C", Craft.Wood).Tube(new[] { P(0f, 0.09f), P(0.01f, 0.17f), P(0.055f, 0.225f), P(0.085f, 0.225f) }, k => Mathf.Lerp(0.034f, 0.020f, k), 8); c.With(Leafy, Craft.Cloth).Leaf(P(0.02f, 0.14f), P(-0.8f, 0.35f, -0.55f).normalized, Vector3.up, 0.20f, 0.13f, 0.6f, 8); c.With("#7FA848", Craft.Cloth).Tube(new[] { P(0.02f, 0.15f, -0.02f), P(0.12f, 0.17f, -0.09f), P(0.17f, 0.12f, -0.13f), P(0.20f, 0.14f, -0.12f), P(0.19f, 0.17f, -0.10f) }, k => 0.007f, 5);
        }
        private static void Strawberry(Craft c)
        {
            c.With("#FFFFFF", Craft.Shine).Sheet(32, 16, (u, w) => { var t = -u * 2f * Mathf.PI; var q = 0.165f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.04f + w * 0.90f) * Mathf.PI), 0.62f) * Mathf.Lerp(0.50f, 1.05f, w); if (w <= 0f) q = 0f; return P(Mathf.Cos(t) * q, -0.20f + 0.35f * w, Mathf.Sin(t) * q); }, Vector2.one, true, (u, w) => 0.84f + 0.2f * w, (u, w) => Mix("#C9222E", "#F0503E", w)); c.With("#FFE08A", Craft.Shine); for (var j = 0; j < 6; j++) for (var i = 0; i < 9; i++) { var w = 0.20f + 0.115f * j; var t = (i + (j % 2) * 0.5f) * 40f * Mathf.Deg2Rad; var q = 0.165f * Mathf.Pow(Mathf.Sin((0.04f + w * 0.90f) * Mathf.PI), 0.62f) * Mathf.Lerp(0.50f, 1.05f, w); c.Push(P(Mathf.Cos(t) * q, -0.20f + 0.35f * w, Mathf.Sin(t) * q)).Ball(P(0.0085f, 0.013f, 0.0085f), 6, 4).Pop(); } c.With("#5AA048", Craft.Cloth); for (var i = 0; i < 8; i++) { var t = i * 45f * Mathf.Deg2Rad; c.Leaf(P(0f, 0.145f), P(Mathf.Cos(t), 0.22f, Mathf.Sin(t)).normalized, Vector3.up, 0.155f, 0.055f, 0.9f, 6); } Stem(c, 0.14f, 0.09f, "#5B8A3C");
        }
        private static void Carrot(Craft c)
        {
            c.Push(Vector3.zero, R(0f, 0f, -38f)); c.With("#FFFFFF", Craft.Cloth).Sheet(26, 22, (u, w) => { var t = -u * 2f * Mathf.PI; var q = 0.088f * Mathf.Pow(w, 0.55f) * (1f + 0.045f * Mathf.Sin(w * 46f)) * (w > 0.93f ? 1f - (w - 0.93f) * 8f : 1f); return P(Mathf.Cos(t) * q, -0.26f + 0.38f * w, Mathf.Sin(t) * q); }, Vector2.one, true, (u, w) => 0.90f + 0.12f * Mathf.Sin(w * 46f + 1f), (u, w) => Mix("#E9762A", "#F7973F", w)); for (var i = 0; i < 9; i++) { var t = i * 137f * Mathf.Deg2Rad; var o = P(Mathf.Cos(t) * 0.35f, 1f, Mathf.Sin(t) * 0.35f).normalized; c.With("#5C9A42", Craft.Cloth).Tube(P(0f, 0.105f), P(0f, 0.105f) + o * 0.16f, 0.010f, 0.006f, 5, false); for (var k = 0; k < 4; k++) foreach (var s in new[] { -1f, 1f }) c.With(k % 2 == 0 ? "#66AE4C" : Lime, Craft.Cloth).Leaf(P(0f, 0.105f) + o * (0.07f + 0.04f * k), (o + Vector3.Cross(o, P(0.3f, 0.2f, 1f)).normalized * s * 0.9f).normalized, o, 0.075f, 0.030f, 0.4f, 3); } c.Pop();
        }
        private static void Corn(Craft c)
        {
            c.Push(Vector3.zero, R(0f, 0f, -16f)); c.With("#FFFFFF", Craft.Shine).Sheet(44, 34, (u, w) => { var t = -u * 2f * Mathf.PI; var q = 0.088f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(w * 1.86f - 0.86f), 3.2f)), 0.5f); var bump = Mathf.Abs(Mathf.Sin(u * 11f * Mathf.PI)) * Mathf.Abs(Mathf.Sin(w * 15f * Mathf.PI)); return P(Mathf.Cos(t) * (q * (0.92f + 0.13f * bump)), -0.17f + 0.42f * w, Mathf.Sin(t) * (q * (0.92f + 0.13f * bump))); }, Vector2.one, true, (u, w) => 0.74f + 0.32f * Mathf.Abs(Mathf.Sin(u * 11f * Mathf.PI)) * Mathf.Abs(Mathf.Sin(w * 15f * Mathf.PI)), (u, w) => Mix("#F2B62E", "#FFE07A", H((int)(u * 11f) * 7 + (int)(w * 15f)))); for (var i = 0; i < 5; i++) { var t = (i * 72f + 20f) * Mathf.Deg2Rad; var o = P(Mathf.Cos(t), 0f, Mathf.Sin(t)); c.With(i % 2 == 0 ? "#6FAE4A" : "#8CC45E", Craft.Cloth).Leaf(P(0f, -0.20f) + o * 0.045f, (o * 0.42f + Vector3.up).normalized, -o, 0.34f + 0.05f * H(i), 0.125f, 0.35f, 8); } c.With("#7FA848", Craft.Wood).Tube(P(0f, -0.27f), P(0f, -0.17f), 0.026f, 0.036f, 8); c.Pop();
        }
        private static void Watermelon(Craft c)
        {
            // dilim: kabuk, beyaz şerit, kırmızı et, çekirdek
            c.Push(P(0f, 0.10f), R(0f, 0f, 180f)); const float D = 0.052f; foreach (var s in new[] { -1f, 1f }) c.With("#FFFFFF", Craft.Shine).Sheet(28, 10, (u, w) => { var t = Mathf.Lerp(0f, Mathf.PI, u); return P(Mathf.Cos(t) * 0.25f * w, Mathf.Sin(t) * 0.25f * w, s * D); }, Vector2.one, s < 0f, null, (u, w) => w > 0.93f ? UI.Theme.Hex("#3F8A3E") : w > 0.86f ? UI.Theme.Hex("#DDF0B8") : w > 0.80f ? UI.Theme.Hex("#FBD7C6") : Mix("#F2564E", "#E8413F", w)); c.With("#FFFFFF", Craft.Shine).Sheet(30, 3, (u, w) => { var t = Mathf.Lerp(0f, Mathf.PI, u); return P(Mathf.Cos(t) * 0.25f, Mathf.Sin(t) * 0.25f, Mathf.Lerp(D, -D, w)); }, Vector2.one, false, null, (u, w) => Mathf.Sin(u * 46f) > 0.1f ? UI.Theme.Hex("#2F7436") : UI.Theme.Hex("#7CBB52")); c.With("#F2564E", Craft.Shine).Push(P(0f, -0.002f, 0f)).Box(P(0.43f, 0.004f, D * 2f), 0f).Pop(); c.With("#3A2320", Craft.Shine); foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < 7; i++) { var t = (24f + 22f * i) * Mathf.Deg2Rad; var q = i % 2 == 0 ? 0.16f : 0.095f; c.Push(P(Mathf.Cos(t) * q, Mathf.Sin(t) * q, s * (D + 0.002f)), R(0f, 0f, t * Mathf.Rad2Deg - 90f)).Ball(P(0.009f, 0.016f, 0.004f), 7, 4).Pop(); } c.Pop();
        }
        private static void Coconut(Craft c)
        {
            c.Push(Vector3.zero, R(-34f, 0f, 8f)); c.With("#7A5030", Craft.Weave).Lathe(new[] { Q(0.001f, -0.19f), Q(0.10f, -0.165f), Q(0.17f, -0.09f), Q(0.195f, 0f), Q(0.185f, 0.045f) }, 24, false, (a, y) => 1f + 0.02f * Mathf.Sin(a * 13f + y * 40f)); c.With("#FFFDF2", Craft.Shine).Lathe(new[] { Q(0.186f, 0.045f), Q(0.162f, 0.048f), Q(0.148f, 0f), Q(0.10f, -0.07f), Q(0.001f, -0.095f) }, 24, true); c.With("#EAF8F4", Craft.Shine, 1.02f, 0.1f).Push(P(0f, -0.015f)).Ball(P(0.148f, 0.004f, 0.148f), 22, 4).Pop(); c.With(Coral, Craft.Paint).Tube(new[] { P(0.05f, -0.03f, 0.02f), P(0.10f, 0.17f, 0.06f), P(0.16f, 0.21f, 0.05f) }, k => 0.010f, 7); c.With("#FFC4D2", Craft.Cloth); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; c.Push(P(-0.15f + Mathf.Cos(b) * 0.032f, 0.065f, -0.07f + Mathf.Sin(b) * 0.032f)).Ball(P(0.026f, 0.011f, 0.026f), 8, 5).Pop(); } c.With("#FFE27A", Craft.Paint).Push(P(-0.15f, 0.074f, -0.07f)).Ball(P(0.013f, 0.010f, 0.013f), 7, 5).Pop(); c.Pop();
        }
        private static void Bread(Craft c)
        {
            c.Push(Vector3.zero, R(-8f, 26f, 0f)); c.With("#FFFFFF", Craft.Cloth).Sheet(34, 18, (u, w) => { var k = Mathf.Lerp(-1f, 1f, w); var t = -u * 2f * Mathf.PI; var q = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(k), 2.6f)), 0.5f); var cut = Mathf.Max(0f, Mathf.Sin(k * 9f + 0.6f) - 0.72f) * 0.10f * Mathf.Max(0f, Mathf.Sin(-t)); return P(k * 0.25f, Mathf.Sin(-t) * (Mathf.Sin(-t) > 0f ? 0.115f : 0.075f) * q - cut, Mathf.Cos(t) * 0.115f * q); }, new Vector2(2f, 2f), false, null, (u, w) => { var up = Mathf.Sin(u * 2f * Mathf.PI); var k = Mathf.Lerp(-1f, 1f, w); return Mathf.Sin(k * 9f + 0.6f) > 0.72f && up > 0.25f ? UI.Theme.Hex("#F8DFA6") : Mix("#E3AE62", "#B8702C", up * 0.75f + 0.15f); }); c.Pop();
        }
        private static void Simit(Craft c)
        {
            c.Push(Vector3.zero, R(62f, 0f, 0f)); for (var k = 0; k < 2; k++) { var o = k * Mathf.PI; var path = new Vector3[37]; for (var i = 0; i < 37; i++) { var t = i / 36f * 2f * Mathf.PI; var tw = t * 6f + o; path[i] = P(Mathf.Cos(t) * (0.155f + 0.022f * Mathf.Cos(tw)), Mathf.Sin(t) * (0.155f + 0.022f * Mathf.Cos(tw)), 0.022f * Mathf.Sin(tw)); } c.With(k == 0 ? "#B8692A" : "#C97C36", Craft.Cloth).Tube(path, _ => 0.036f, 10, true, false); } c.With("#FFEBC0", Craft.Shine); for (var i = 0; i < 110; i++) { var t = i * 137.5f * Mathf.Deg2Rad; var a = -0.5f + 2.6f * H(i); var q = 0.155f + 0.056f * Mathf.Cos(a); c.Push(P(Mathf.Cos(t) * q, Mathf.Sin(t) * q, -0.058f * Mathf.Sin(a)), R(0f, 0f, H(i + 9) * 180f)).Ball(P(0.011f, 0.006f, 0.006f), 5, 4).Pop(); } c.Pop();
        }
        private static void Banana(Craft c)
        {
            for (var i = 0; i < 3; i++) { c.Push(P(0f, 0f, 0.03f * (i - 1)), R(0f, 24f * (i - 1), 6f * (i - 1))); c.With(i == 1 ? "#F9D24A" : "#F4C63C", Craft.Shine).Tube(new[] { P(0.02f, 0.19f), P(-0.055f, 0.10f), P(-0.085f, -0.02f), P(-0.045f, -0.14f), P(0.045f, -0.20f) }, k => 0.044f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(0.10f + 0.82f * k) * Mathf.PI), 0.42f), 8); c.With("#6B4A24", Craft.Wood).Push(P(0.052f, -0.202f)).Ball(P(0.017f, 0.013f, 0.015f), 7, 5).Pop(); c.Pop(); } c.With("#7A5A2A", Craft.Wood).Tube(P(0.015f, 0.17f), P(0.045f, 0.245f), 0.030f, 0.024f, 8);
        }
        private static void Fish(Craft c)
        {
            // tabakta ızgara balık: limon dilimi, maydanoz
            c.Push(P(0f, -0.06f), R(-30f, 0f, 0f)); c.With("#F7F1E2", Craft.Shine).Lathe(new[] { Q(0.001f, -0.02f), Q(0.16f, -0.02f), Q(0.25f, 0.018f), Q(0.255f, 0.028f), Q(0.24f, 0.026f), Q(0.16f, -0.004f), Q(0.001f, -0.006f) }, 34); c.With(Sea, Craft.Shine).Push(P(0f, 0.024f), Flat).Ring(0.235f, 0.006f, 34, 4).Pop(); c.Push(P(-0.015f, 0.045f, 0f)); c.With("#FFFFFF", Craft.Shine).Sheet(26, 14, (u, w) => { var k = Mathf.Lerp(-1f, 1f, u); var t = -w * 2f * Mathf.PI; var q = 0.078f * Mathf.Pow(Mathf.Max(0f, 1f - k * k), 0.62f) * (1f - 0.25f * k); return P(-k * 0.165f, Mathf.Sin(t) * q * 0.50f, Mathf.Cos(t) * q); }, Vector2.one, true, null, (u, w) => { var g = Mathf.Sin(u * 44f + w * 6f) > 0.80f && u > 0.22f && u < 0.85f; return g ? UI.Theme.Hex("#8A5630") : Mix("#7FA6B4", "#DDE9E6", 0.5f + 0.5f * Mathf.Sin(w * 2f * Mathf.PI)); }); foreach (var f in new[] { true, false }) c.With("#6E97A8", Craft.Cloth).Sheet(6, 6, (u, w) => P(-0.155f - 0.075f * u, f ? 0.004f : 0f, (w - 0.5f) * (0.03f + 0.13f * u)), Vector2.one, f); c.With("#FFFFFF", Craft.Shine).Push(P(0.115f, 0.026f, 0.012f)).Ball(P(0.015f, 0.008f, 0.015f), 10, 5).Pop(); c.With("#26323A", Craft.Shine).Push(P(0.117f, 0.033f, 0.012f)).Ball(P(0.008f, 0.004f, 0.008f), 8, 4).Pop(); c.Pop(); for (var i = 0; i < 2; i++) { c.Push(P(0.095f + 0.055f * i, 0.032f + 0.008f * i, -0.120f + 0.045f * i), R(-14f, 0f, 0f)); c.With("#F6D13E", Craft.Shine).Ball(P(0.050f, 0.010f, 0.050f), 18, 5); c.With("#FFF3A8", Craft.Shine).Push(P(0f, 0.004f)).Ball(P(0.041f, 0.009f, 0.041f), 18, 5).Pop(); c.Pop(); } for (var i = 0; i < 7; i++) { var t = i * 51f * Mathf.Deg2Rad; c.With(i % 2 == 0 ? Leafy : Lime, Craft.Cloth).Leaf(P(-0.11f, 0.028f, -0.12f), P(Mathf.Cos(t), 0.5f, Mathf.Sin(t)).normalized, Vector3.up, 0.065f, 0.036f, 0.5f, 4); } c.Pop();
        }
        private static void IceCream(Craft c)
        {
            c.With("#E2A658", Craft.Weave).Lathe(new[] { Q(0.001f, -0.27f), Q(0.018f, -0.26f), Q(0.105f, -0.015f), Q(0.112f, 0.008f), Q(0.09f, 0.008f) }, 20); void Scoop(Vector3 at, float r, string col) { c.With(col, Craft.Cloth).Push(at).Ball(P(r, r * 0.92f, r), 18, 12, q => 1f + 0.035f * Mathf.Sin(q.x * 9f + q.y * 7f) * Mathf.Cos(q.z * 8f)); for (var i = 0; i < 11; i++) { var t = i / 11f * 2f * Mathf.PI; c.Push(P(Mathf.Cos(t) * r * 0.93f, -r * 0.42f - 0.010f * H(i), Mathf.Sin(t) * r * 0.93f)).Ball(P(r * 0.30f, r * 0.24f, r * 0.26f), 8, 6).Pop(); } c.Pop(); } Scoop(P(0f, 0.055f), 0.115f, "#F9A7B8"); Scoop(P(-0.012f, 0.195f), 0.100f, "#FFF0C6"); c.With("#7A4A2A", Craft.Shine).Push(P(-0.012f, 0.225f)).Ball(P(0.088f, 0.072f, 0.088f), 18, 10, q => q.y < -0.1f ? 1f + 0.10f * Mathf.Sin(Mathf.Atan2(q.z, q.x) * 5f) : 1f).Pop(); string[] sp = { "#6FD0C4", Coral, Sun, "#FFFFFF", "#B79AE0" }; for (var i = 0; i < 16; i++) { var t = i * 137.5f * Mathf.Deg2Rad; var a = 0.30f + 0.85f * H(i); var d = P(Mathf.Cos(t) * Mathf.Cos(a), Mathf.Sin(a), Mathf.Sin(t) * Mathf.Cos(a)); c.With(sp[i % 5], Craft.Shine).Push(P(-0.012f, 0.225f) + Vector3.Scale(d, P(0.09f, 0.074f, 0.09f)), R(H(i + 4) * 90f, H(i) * 180f, 70f)).Ball(P(0.006f, 0.015f, 0.006f), 5, 4).Pop(); } c.With("#D92F3A", Craft.Shine).Push(P(0f, 0.325f)).Ball(P(0.034f, 0.033f, 0.034f), 12, 9).Pop(); c.With("#5B8A3C", Craft.Wood).Tube(new[] { P(0f, 0.35f), P(0.012f, 0.39f), P(0.04f, 0.41f) }, k => 0.005f, 5);
        }
        private static void Honey(Craft c)
        {
            c.With("#F2A62C", Craft.Shine, 1.06f, 0.10f).Lathe(new[] { Q(0.001f, -0.20f), Q(0.115f, -0.195f), Q(0.155f, -0.14f), Q(0.165f, -0.02f), Q(0.14f, 0.06f), Q(0.105f, 0.085f) }, 26); c.With(Cream, Craft.Cloth).Lathe(new[] { Q(0.150f, 0.055f), Q(0.142f, 0.075f), Q(0.118f, 0.095f), Q(0.112f, 0.125f), Q(0.001f, 0.135f) }, 26, false, (a, y) => y < 0.07f ? 1f + 0.05f * Mathf.Sin(a * 13f) : 1f); c.With(Coral, Craft.Weave).Push(P(0f, 0.092f), Flat).Ring(0.119f, 0.011f, 26, 5).Pop(); c.With("#FFF6DC", Craft.Paint).Push(P(0f, -0.05f, -0.158f), R(4f, 0f, 0f)).Ball(P(0.088f, 0.070f, 0.010f), 20, 5).Pop(); c.With(Sun, Craft.Paint).Push(P(0f, -0.052f, -0.169f)).Ball(P(0.036f, 0.026f, 0.006f), 12, 5).Pop(); c.With("#4A3322", Craft.Paint); foreach (var x in new[] { -0.012f, 0.012f }) c.Push(P(x, -0.052f, -0.174f)).Box(P(0.009f, 0.044f, 0.003f), 0f).Pop(); foreach (var s in new[] { -1f, 1f }) c.With("#DDF3F6", Craft.Paint).Push(P(s * 0.018f, -0.020f, -0.170f), R(0f, 0f, -s * 32f)).Ball(P(0.013f, 0.022f, 0.004f), 8, 4).Pop(); c.Push(P(0.10f, 0.15f, -0.05f), R(0f, 0f, -34f)); c.With("#B07C49", Craft.Wood).Tube(P(0f, -0.02f), P(0f, 0.20f), 0.010f, 0.011f, 7); for (var i = 0; i < 4; i++) c.Push(P(0f, 0.19f + 0.022f * i)).Ball(P(0.036f - 0.004f * Mathf.Abs(i - 1.5f), 0.010f, 0.036f - 0.004f * Mathf.Abs(i - 1.5f)), 12, 5).Pop(); c.With("#F2A62C", Craft.Shine, 1.06f, 0.1f).Push(P(0.015f, 0.215f, -0.01f)).Ball(P(0.034f, 0.026f, 0.034f), 10, 7).Pop(); c.Pop();
        }
        private static void Soup(Craft c)
        {
            c.Push(P(0f, -0.05f), R(-26f, 0f, 0f)); c.With("#4FA39E", Craft.Shine).Lathe(new[] { Q(0.001f, -0.13f), Q(0.085f, -0.13f), Q(0.09f, -0.10f), Q(0.18f, -0.03f), Q(0.225f, 0.06f), Q(0.232f, 0.075f), Q(0.212f, 0.075f), Q(0.195f, 0.045f) }, 32); c.With(Cream, Craft.Paint); for (var i = 0; i < 18; i++) { var t = i * 20f * Mathf.Deg2Rad; c.Push(P(Mathf.Cos(t) * 0.214f, 0.022f, Mathf.Sin(t) * 0.214f)).Ball(P(0.012f, 0.012f, 0.012f), 7, 5).Pop(); } c.With("#F0A04A", Craft.Shine, 1.03f, 0.08f).Push(P(0f, 0.05f)).Ball(P(0.198f, 0.006f, 0.198f), 30, 4).Pop(); c.With("#FFE8C0", Craft.Shine).Push(P(0.01f, 0.058f, 0.01f), Flat).Ring(0.085f, 0.007f, 24, 4, 0f, 290f).Pop(); (float x, float z, string col)[] bits = { (-0.08f, -0.06f, "#E9762A"), (0.07f, -0.09f, "#E9762A"), (0.11f, 0.05f, Lime), (-0.11f, 0.05f, "#FFE07A"), (0.01f, 0.11f, Lime), (-0.02f, -0.02f, "#FFE07A") }; foreach (var b in bits) c.With(b.col, Craft.Cloth).Push(P(b.x, 0.058f, b.z)).Ball(P(0.024f, 0.012f, 0.024f), 9, 5).Pop(); for (var i = 0; i < 4; i++) { var t = i * 90f * Mathf.Deg2Rad; c.With(Leafy, Craft.Cloth).Leaf(P(0.02f, 0.060f, 0.02f), P(Mathf.Cos(t), 0.25f, Mathf.Sin(t)).normalized, Vector3.up, 0.055f, 0.032f, 0.4f, 4); } c.With(Oak, Craft.Wood).Tube(new[] { P(0.12f, 0.055f, 0.03f), P(0.21f, 0.12f, 0.06f), P(0.32f, 0.21f, 0.09f) }, k => 0.013f + 0.004f * k, 8); c.Pop();
        }

        // ---------------------------------------------------------------- temizlik

        private static void Bubble(Craft c, Vector3 at, float r) { c.With("#E8FAFF", Craft.Shine, 1.05f, 0.25f).Push(at).Ball(P(r, r, r), 12, 9).Pop(); c.With("#FFFFFF", Craft.Paint, 1f, 0.6f).Push(at + P(-0.35f, 0.42f, -0.80f) * r).Ball(P(r * 0.22f, r * 0.16f, r * 0.10f), 7, 5).Pop(); }
        private static void Soap(Craft c)
        {
            c.Push(Vector3.zero, R(-24f, 14f, 0f)); c.With("#9FD8C8", Craft.Shine).Push(P(0f, -0.02f)).Ball(P(0.185f, 0.066f, 0.122f), 30, 16, Pillow).Pop(); c.With("#C6ECDF", Craft.Shine).Push(P(0f, 0.046f)).Ball(P(0.125f, 0.010f, 0.078f), 24, 4).Pop(); c.With("#7FC4B0", Craft.Shine).Push(P(0f, 0.052f, 0.004f), R(90f, 0f, 0f)).Sheet(12, 4, (u, w) => { var t = Mathf.Lerp(-72f, 72f, u) * Mathf.Deg2Rad; var q = 0.075f * w; return P(Mathf.Sin(t) * q, Mathf.Cos(t) * q - 0.036f, -0.010f * (1f - w * w) + 0.003f * Mathf.Cos(u * 38f)); }, Vector2.one, false, (u, w) => 0.86f + 0.18f * Mathf.Abs(Mathf.Cos(u * 19f))).Pop(); c.Pop(); Bubble(c, P(0.16f, 0.12f, 0f), 0.062f); Bubble(c, P(0.08f, 0.185f, 0.02f), 0.040f); Bubble(c, P(0.215f, 0.215f, 0.02f), 0.030f); Bubble(c, P(-0.17f, 0.10f, 0.03f), 0.036f);
        }
        private static void BubbleBath(Craft c)
        {
            foreach (var g in new[] { false }) c.With("#C98BD0", Craft.Shine, 1.04f, 0.08f).Lathe(new[] { Q(0.001f, -0.24f), Q(0.115f, -0.235f), Q(0.135f, -0.18f), Q(0.135f, 0.02f), Q(0.10f, 0.09f), Q(0.055f, 0.115f), Q(0.052f, 0.15f) }, 26); c.With("#F6E6F8", Craft.Shine).Lathe(new[] { Q(0.062f, 0.145f), Q(0.064f, 0.20f), Q(0.05f, 0.215f), Q(0.001f, 0.218f) }, 20); c.With("#FFF6E2", Craft.Paint).Lathe(new[] { Q(0.1365f, -0.15f), Q(0.1375f, -0.15f), Q(0.1375f, -0.01f), Q(0.1365f, -0.01f) }, 26); c.With("#5FB6D0", Craft.Paint).Push(P(0f, -0.09f, -0.138f)).Ball(P(0.036f, 0.036f, 0.006f), 16, 5).Pop(); c.Push(P(0.052f, -0.05f, -0.129f)).Ball(P(0.020f, 0.020f, 0.006f), 12, 5).Pop(); c.Push(P(-0.048f, -0.055f, -0.131f)).Ball(P(0.015f, 0.015f, 0.006f), 12, 5).Pop(); for (var i = 0; i < 9; i++) { var t = i * 40f * Mathf.Deg2Rad; Bubble(c, P(Mathf.Cos(t) * 0.165f, -0.215f + 0.03f * H(i), Mathf.Sin(t) * 0.150f), 0.050f + 0.020f * H(i + 3)); } Bubble(c, P(0.14f, 0.12f), 0.036f); Bubble(c, P(0.10f, 0.235f), 0.024f);
        }
        private static void Sponge(Craft c)
        {
            c.Push(Vector3.zero, R(-22f, 20f, 0f)); c.With("#F7CE58", Craft.Stone).Box(P(0.36f, 0.115f, 0.24f), 0.035f); c.With("#5FB088", Craft.Weave).Push(P(0f, 0.070f)).Box(P(0.355f, 0.036f, 0.235f), 0.014f).Pop(); c.With("#C99A2E", Craft.Stone, 0.8f); for (var i = 0; i < 26; i++) { var x = -0.15f + 0.30f * H(i); var y = -0.038f + 0.074f * H(i + 30); c.Push(P(x, y, -0.121f)).Ball(P(0.010f + 0.010f * H(i + 60), 0.009f + 0.007f * H(i + 61), 0.004f), 7, 4).Pop(); } for (var i = 0; i < 8; i++) c.Push(P(0.181f, -0.036f + 0.07f * H(i + 90), -0.09f + 0.18f * H(i + 91))).Ball(P(0.004f, 0.011f, 0.013f), 7, 4).Pop(); c.Pop(); Bubble(c, P(-0.13f, 0.14f), 0.055f); Bubble(c, P(-0.05f, 0.175f, 0.02f), 0.036f); Bubble(c, P(0.10f, 0.150f), 0.044f); Bubble(c, P(-0.20f, 0.215f), 0.026f);
        }
        private static void Brush(Craft c)
        {
            c.Push(Vector3.zero, R(0f, 0f, 34f)); c.With("#B47C48", Craft.Wood).Tube(new[] { P(0f, -0.28f), P(0.012f, -0.14f), P(0f, 0.02f) }, k => 0.026f + 0.006f * Mathf.Sin(k * 5f), 10); c.Push(P(0f, 0.12f)).Ball(P(0.092f, 0.140f, 0.030f), 22, 10).Pop(); c.With(Coral, Craft.Cloth).Push(P(0.012f, -0.25f), R(0f, 0f, 0f)).Ring(0.036f, 0.008f, 14, 5).Pop(); c.With("#FFF3D8", Craft.Cloth); for (var j = 0; j < 7; j++) for (var i = 0; i < 5; i++) { var x = -0.056f + 0.028f * i; var y = 0.035f + 0.029f * j; var k = 1f - Mathf.Pow((y - 0.12f) / 0.125f, 2f) - Mathf.Pow(x / 0.080f, 2f); if (k < 0f) continue; c.With((i + j) % 2 == 0 ? "#FFF3D8" : "#BDE6E0", Craft.Cloth).Tube(P(x, y, -0.018f), P(x * 1.12f, y + (y - 0.12f) * 0.12f, -0.105f), 0.012f, 0.009f, 6); } c.Pop(); Bubble(c, P(0.10f, 0.02f, -0.02f), 0.050f); Bubble(c, P(0.165f, 0.09f), 0.032f); Bubble(c, P(-0.21f, 0.02f), 0.028f);
        }
        private static void Shampoo(Craft c)
        {
            // deniz kabuğu biçimli şampuan şişesi
            foreach (var s in new[] { -1f, 1f }) c.With("#FFFFFF", Craft.Shine).Sheet(34, 10, (u, w) => { var t = Mathf.Lerp(-104f, 104f, u) * Mathf.Deg2Rad; var q = 0.215f * w * (1f + 0.035f * Mathf.Cos(u * 62f)); return P(Mathf.Sin(t) * q * 0.96f, Mathf.Cos(t) * q - 0.09f, s * (0.075f * Mathf.Sqrt(Mathf.Max(0f, 1f - w * w)) + 0.010f + 0.006f * Mathf.Cos(u * 62f) * w)); }, Vector2.one, s > 0f, (u, w) => 0.84f + 0.20f * (0.5f + 0.5f * Mathf.Cos(u * 62f)), (u, w) => Mix("#F3A6A0", "#FAD4B4", w)); c.With("#F0958C", Craft.Shine).Push(P(0f, -0.145f)).Ball(P(0.105f, 0.036f, 0.066f), 22, 10, Pillow).Pop(); c.With(Cream, Craft.Shine).Push(P(0f, 0.125f)).Lathe(new[] { Q(0.042f, 0f), Q(0.042f, 0.035f), Q(0.054f, 0.036f), Q(0.054f, 0.085f), Q(0.001f, 0.092f) }, 18).Pop(); c.With("#FFF9EC", Craft.Paint).Push(P(0f, -0.005f, -0.083f)).Ball(P(0.050f, 0.050f, 0.010f), 18, 5).Pop(); c.With("#5FB6D0", Craft.Paint).Push(P(0f, -0.012f, -0.094f)).Ball(P(0.020f, 0.024f, 0.005f), 12, 5).Pop(); c.Push(P(0f, 0.014f, -0.094f), R(0f, 0f, 45f)).Box(P(0.020f, 0.020f, 0.006f), 0f).Pop(); Bubble(c, P(0.20f, 0.12f), 0.040f); Bubble(c, P(-0.19f, 0.15f), 0.030f);
        }

        // ---------------------------------------------------------------- tohum torbası

        /// <summary>Bez kese: ağzı halatla büzülü, önünde ürünün küçük modeli, dibinde birkaç tohum.</summary>
        private static void Pack(Craft c, string band, System.Action<Craft> crop, float scale, float turn)
        {
            c.Fine = 1.6f; c.With("#D9BC8A", Craft.Weave).Sheet(34, 18, (u, w) => { var t = -u * 2f * Mathf.PI; var q = w < 0.10f ? 0.150f * w / 0.10f : w < 0.72f ? Mathf.Lerp(0.150f, 0.185f, Mathf.Sin((w - 0.10f) / 0.62f * Mathf.PI)) : w < 0.86f ? Mathf.Lerp(0.150f, 0.070f, Mathf.SmoothStep(0f, 1f, (w - 0.72f) / 0.14f)) : Mathf.Lerp(0.070f, 0.120f, (w - 0.86f) / 0.14f); q *= 1f + (w > 0.66f ? 0.09f : 0.015f) * Mathf.Sin(t * 9f); return P(Mathf.Cos(t) * q, -0.21f + 0.46f * w, Mathf.Sin(t) * q * 0.80f); }, new Vector2(1f, 0.5f), true, (u, w) => 0.90f + 0.12f * Mathf.Sin(u * 57f) * (w > 0.6f ? 1f : 0.2f)); c.Fine = 1f; c.With("#6B5236", Craft.Stone, 0.7f).Push(P(0f, 0.215f)).Ball(P(0.085f, 0.012f, 0.070f), 14, 4).Pop(); c.With(Rope, Craft.Weave); for (var i = 0; i < 2; i++) c.Push(P(0f, 0.172f + 0.020f * i), Flat).Ring(0.074f, 0.013f, 20, 5).Pop(); foreach (var s in new[] { -1f, 1f }) c.Tube(new[] { P(s * 0.01f, 0.180f, -0.066f), P(s * 0.055f, 0.205f, -0.092f), P(s * 0.075f, 0.165f, -0.098f), P(s * 0.065f, 0.120f, -0.115f) }, k => 0.0085f, 5);
            c.With(band, Craft.Cloth).Push(P(0f, -0.030f, -0.132f), R(2f, 0f, 0f)).Ball(P(0.128f, 0.118f, 0.016f), 26, 6).Pop(); c.With(Cream, Craft.Weave).Push(P(0f, -0.030f, -0.146f), R(2f, 0f, 0f)).Ring(0.121f, 0.007f, 30, 4).Pop(); c.Push(P(0f, -0.035f, -0.165f), R(0f, 0f, turn), Vector3.one * scale * 0.96f); crop(c); c.Pop(); c.With("#E8C27A", Craft.Shine); for (var i = 0; i < 6; i++) c.Push(P(-0.15f + 0.058f * i, -0.205f, -0.165f - 0.03f * H(i)), R(0f, 50f * i, 0f)).Ball(P(0.017f, 0.011f, 0.012f), 7, 5).Pop();
        }

        public static void Preview_food(Transform t) { var i = 0; foreach (var id in Items.Keys) { var r = Build(id, t); r.localPosition = P(-1.6f + 0.53f * (i % 7), 1.6f - 0.55f * (i / 7), 0f); i++; } }
    }
}
