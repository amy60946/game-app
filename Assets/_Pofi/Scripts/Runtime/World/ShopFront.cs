using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Dükkânın önündeki pazar yeri (26 Aralık 2026, Oguz: "Mağaza önü tasarımsız görünüyor"): kaldırım taşları, hasır paspas, gölgelikli deniz
    /// kabuğu tezgâhı, fıçılar ve kasalar, tomruk bank, çiçekli yarım fıçılar, dükkânın saçağından iki direğe flama ve kâğıt fener, ana patikada yön levhası.
    /// Yerler <see cref="ShopYard"/>'da (yürüme engeli de oradan).
    /// </summary>
    internal static class ShopFront
    {
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static float H(int i) { var x = Mathf.Sin(i * 47.9f + 3.7f) * 43758.5f; return x - Mathf.Floor(x); }
        private const float PoleTop = 3.15f;

        internal static void Preview_yard(Transform t) => Build(t, 0f);

        public static void Build(Transform root, float yaw)
        {
            var t = new GameObject("shop_front").transform; t.SetParent(root, false); t.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);      // +z = kapı yönü
            Craft.Put(t, "shop_paving", Paving, null, false); Craft.Put(t, "shop_mat", Mat, null, false).localPosition = P(0f, 0.045f, 3.62f);
            var poles = new List<Vector3>();
            foreach (var w in ShopYard.Things)
            {
                Transform o = null;
                switch (w.Kind)
                {
                    case ShopYard.Kind.ShellStall: o = FestivalProps.Stall(t, 2); o.localScale = Vector3.one * 0.92f; break;
                    case ShopYard.Kind.Barrels: o = Craft.Put(t, "shop_barrels", Barrels); break;
                    case ShopYard.Kind.Bench: o = Craft.Put(t, "shop_bench", Bench); break;
                    case ShopYard.Kind.FlowerTub: o = Tub(t, w.X > 0f ? 1 : 0); break;
                    case ShopYard.Kind.Pole: o = FestivalProps.Pole(t, PoleTop); poles.Add(P(w.X, PoleTop - 0.08f, w.Z)); break;
                    case ShopYard.Kind.Sign: o = Craft.Put(t, "shop_sign", Sign); break;
                }
                if (o == null) continue;
                o.localPosition = P(w.X, 0f, w.Z); o.localRotation = Quaternion.Euler(0f, w.Yaw, 0f);
            }
            foreach (var q in poles) FestivalProps.Garland(t, P(Mathf.Sign(q.x) * 2.0f, 2.88f, 3.08f), q, 0.22f, 8, 2);      // önü açık kalır: çocuk ve kamera ipin altından geçmez
        }

        /// <summary>Meydanın sınırı: köşeleri yuvarlak dikdörtgen; 0 ortada, 1 kenarda.</summary>
        private static float Edge(float x, float z) { var a = Mathf.Abs(x + 0.35f) / 3.55f; var b = Mathf.Abs(z - 4.75f) / 1.95f; return Mathf.Pow(Mathf.Pow(a, 3.2f) + Mathf.Pow(b, 3.2f), 1f / 3.2f); }

        // düzensiz kaldırım taşları: sıra sıra, her biri başka ton ve biçimde; kenarda seyrekleşir, dükkânın dibine kadar gelir
        private static void Paving(Craft c)
        {
            string[] tone = { "#CDBB97", "#BFAE8C", "#D8C8A6", "#B7A78A", "#C8B189", "#C2B6A0" }; var n = 0;
            for (var r = 0; r < 8; r++)
                for (var q = -8; q <= 8; q++)
                {
                    n++; var x = q * 0.55f + (r % 2 == 0 ? 0f : 0.275f) + (H(n) - 0.5f) * 0.08f; var z = 2.92f + r * 0.49f + (H(n + 200) - 0.5f) * 0.07f; var e = Edge(x, z); if (e > 1f || e > 0.88f && H(n + 400) > 0.62f) continue;
                    var s = Mathf.Lerp(1f, 0.80f, Mathf.InverseLerp(0.75f, 1f, e)); var wide = 0.285f + 0.03f * (H(n + 11) - 0.5f); var a = n * 1.7f; c.With(tone[(int)(H(n + 600) * 5.99f)], Craft.Stone, 0.94f + 0.10f * H(n + 50)).Push(P(x, 0.002f, z), Quaternion.Euler((H(n + 9) - 0.5f) * 2.2f, (H(n + 7) - 0.5f) * 22f, (H(n + 5) - 0.5f) * 2.2f), P(wide * s, 0.05f, 0.252f * s));
                    c.Ball(Vector3.one, 14, 6, d => { var m = Mathf.Sqrt(d.x * d.x + d.z * d.z); if (m < 0.02f) return 1f; var k = Mathf.Atan2(d.z, d.x); return 1f + m * (0.05f * Mathf.Cos(k * 4f + 3.14f) + 0.045f * Mathf.Cos(k * 3f + a) + 0.03f * Mathf.Cos(k * 5f + a * 1.9f)); }).Pop();
                }
        }

        private static void Mat(Craft c)
        {
            string[] ring = { "#E8C98C", "#DE6F50", "#F6ECD6", "#4FA6B0", "#E8C98C", "#F6ECD6" }; c.Push(Vector3.zero, Quaternion.identity, P(1.45f, 1f, 0.72f));
            for (var i = 0; i < 9; i++) c.With(ring[i % 6], Craft.Weave).Push(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Ring(0.05f + 0.088f * i, 0.048f, 44, 5).Pop();
            c.Pop();
        }

        private static void Barrel(Craft c, Vector3 at, float r, float h, string wood)
        {
            c.Push(at); var prof = new List<Vector2>(); for (var i = 0; i <= 10; i++) { var k = i / 10f; prof.Add(new Vector2(r * (0.84f + 0.16f * Mathf.Sin(k * Mathf.PI)), h * k)); } prof.Add(new Vector2(r * 0.76f, h)); prof.Add(new Vector2(r * 0.74f, h - 0.05f));
            c.With(wood, Craft.Wood).Lathe(prof, 26, false, (a, k) => 1f - 0.012f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 0.5f * 14f)), 18f)); c.With("#6B645C", Craft.Shine, 0.9f); foreach (var k in new[] { 0.14f, 0.40f, 0.62f, 0.87f }) c.Push(P(0f, h * k, 0f), Quaternion.Euler(90f, 0f, 0f)).Ring(r * (0.845f + 0.16f * Mathf.Sin(k * Mathf.PI)), 0.017f, 28, 5).Pop();
            c.Pop();
        }

        // iki fıçı (biri hindistan cevizi, biri rulo haritalarla dolu), önünde muz kasası
        private static void Barrels(Craft c)
        {
            Barrel(c, P(-0.30f, 0f, -0.10f), 0.33f, 0.82f, "#A8743F"); Barrel(c, P(0.38f, 0f, -0.18f), 0.29f, 0.70f, "#8E5F36");
            for (var i = 0; i < 6; i++) { var a = i * 1.05f; var m = i == 5; c.With(i % 2 == 0 ? "#7A5230" : "#8C6238", Craft.Weave).Push(P(-0.30f + (m ? 0f : Mathf.Cos(a) * 0.145f), m ? 0.93f : 0.83f, -0.10f + (m ? 0f : Mathf.Sin(a) * 0.145f)), Quaternion.Euler(i * 50f, i * 70f, 0f), P(0.115f, 0.125f, 0.115f)).Ball(Vector3.one, 14, 10).Pop(); }
            for (var i = 0; i < 5; i++) { var a = i * 1.26f + 0.4f; var foot = P(0.38f + Mathf.Cos(a) * 0.08f, 0.45f, -0.18f + Mathf.Sin(a) * 0.08f); var top = foot + P(Mathf.Cos(a) * 0.13f, 0.62f + 0.16f * H(i + 31), Mathf.Sin(a) * 0.13f); c.With(i % 2 == 0 ? "#F3E3BC" : "#E9D3A0", Craft.Cloth).Tube(foot, top, 0.045f, 0.045f, 12); c.With(i % 2 == 0 ? "#DE6F50" : "#4FA6B0", Craft.Cloth).Push(Vector3.Lerp(foot, top, 0.72f), Quaternion.FromToRotation(Vector3.forward, (top - foot).normalized)).Ring(0.047f, 0.010f, 14, 5).Pop(); }
            Crate(c, P(0.10f, 0f, 0.42f), 8f);
        }

        private static void Crate(Craft c, Vector3 at, float yaw)
        {
            c.Push(at, Quaternion.Euler(0f, yaw, 0f)); for (var s = 0; s < 4; s++) { var lng = s % 2 == 0; c.Push(Vector3.zero, Quaternion.Euler(0f, s * 90f, 0f)); for (var k = 0; k < 3; k++) c.With(k % 2 == 0 ? "#C79A62" : "#B68850", Craft.Wood, 0.94f + 0.1f * H(s * 5 + k)).Push(P(0f, 0.07f + k * 0.105f, lng ? 0.20f : 0.28f)).Box(P(lng ? 0.58f : 0.42f, 0.088f, 0.024f), 0.007f).Pop(); c.Pop(); }
            foreach (var x in new[] { -0.265f, 0.265f }) foreach (var z in new[] { -0.185f, 0.185f }) c.With("#9A7040", Craft.Wood).Push(P(x, 0.17f, z)).Box(P(0.036f, 0.34f, 0.036f), 0.008f).Pop();
            c.With("#8A6238", Craft.Wood, 0.8f).Push(P(0f, 0.03f, 0f)).Box(P(0.54f, 0.03f, 0.38f), 0.006f).Pop(); c.With("#D9C08A", Craft.Weave).Push(P(0f, 0.20f, 0f)).Box(P(0.52f, 0.06f, 0.36f), 0.02f).Pop();
            for (var i = 0; i < 9; i++) { var k = i % 5; var b = P(-0.17f + k * 0.085f, 0.27f + (i / 5) * 0.05f, -0.02f + (i / 5) * 0.05f); var path = new List<Vector3>(); for (var q = 0; q <= 8; q++) { var w = q / 8f; path.Add(b + P(0f, 0.115f * Mathf.Sin(w * Mathf.PI), -0.15f + 0.30f * w)); } c.With(i % 3 == 0 ? "#F7D24A" : "#FFE06B", Craft.Shine).Tube(path, w => 0.030f * Mathf.Sin(Mathf.Clamp(w, 0.06f, 0.95f) * Mathf.PI * 0.9f + 0.25f), 9); }
            c.Pop();
        }

        // yarım tomruk bank: kabuklu gövde, düz oturma yüzü, iki kısa ayak, üstünde minder
        private static void Bench(Craft c)
        {
            foreach (var x in new[] { -0.48f, 0.48f }) c.With("#7C5733", Craft.Wood).Tube(P(x, -0.05f, 0f), P(x, 0.26f, 0f), 0.15f, 0.13f, 14); c.Kind = Craft.Wood; c.Shade = 1f; c.Light = 0f;
            c.Sheet(26, 16, (u, w) => { var a = Mathf.PI * (1f + w); return P((u - 0.5f) * 1.55f, 0.44f + 0.20f * Mathf.Sin(a), 0.235f * Mathf.Cos(a)); }, new Vector2(1.55f, 0.7f), true, (u, w) => 0.85f + 0.2f * Mathf.Abs(w - 0.5f), (u, w) => Color.Lerp(UI.Theme.Hex("#6E4C2C"), UI.Theme.Hex("#8E663C"), Mathf.Repeat(w * 7f, 1f)));
            c.With("#D9AE72", Craft.Wood).Push(P(0f, 0.445f, 0f)).Box(P(1.55f, 0.035f, 0.465f), 0.012f).Pop(); foreach (var s in new[] { -1f, 1f }) for (var i = 0; i < 4; i++) c.With(i % 2 == 0 ? "#E2BE86" : "#B98A50", Craft.Wood).Push(P(s * (0.777f + 0.002f * i), 0.44f, 0f), Quaternion.Euler(0f, s * 90f, 0f)).Sheet(18, 1, (u, w) => { var a = Mathf.PI * (1f + u); var r = (1f - i * 0.24f) * (1f - w); return P(-0.232f * Mathf.Cos(a) * r, 0.198f * Mathf.Sin(a) * r, 0f); }, new Vector2(0.4f, 0.2f), false).Pop();
            foreach (var (x, hex) in new[] { (-0.38f, "#4FA6B0"), (0.36f, "#F0795A") }) { c.With(hex, Craft.Cloth).Push(P(x, 0.495f, 0f), Quaternion.Euler(0f, x * 18f, 0f), P(0.225f, 0.055f, 0.195f)).Ball(Vector3.one, 22, 10, d => 0.92f + 0.16f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.z, d.x) * 2f)), 2f)).Pop(); c.With("#FFF1D2", Craft.Cloth).Push(P(x, 0.548f, 0f)).Ball(P(0.022f, 0.012f, 0.022f), 10, 6).Pop(); }
        }

        private static Transform Tub(Transform parent, int i)
        {
            var o = new GameObject("shop_tub").transform; o.SetParent(parent, false); Craft.Put(o, "shop_tub", c => { Barrel(c, Vector3.zero, 0.36f, 0.40f, "#9C6B3C"); c.With("#5A4028", Craft.Soil).Push(P(0f, 0.345f, 0f)).Ball(P(0.28f, 0.045f, 0.28f), 20, 6).Pop(); });
            var f = HideoutProp.Clump(o, "shop_tub" + i, i == 0 ? new[] { PlantKind.Daisy, PlantKind.Marigold, PlantKind.Broadleaf } : new[] { PlantKind.Marigold, PlantKind.Lupin, PlantKind.Daisy }, 0.35f + 0.3f * i, 15, 0.62f, 0.66f, 1f); if (f != null) f.localPosition = P(0f, 0.36f, 0f); return o;
        }

        // ana patikadaki levha: istiridyedeki inciyi gösteren ok biçimli tahta
        private static void Sign(Craft c)
        {
            c.With("#7E5631", Craft.Wood).Tube(new[] { P(0f, -0.3f, 0f), P(0.02f, 0.8f, 0f), P(-0.01f, 1.62f, 0f) }, k => Mathf.Lerp(0.075f, 0.055f, k), 10); c.With("#E8B24A", Craft.Shine).Push(P(-0.01f, 1.68f, 0f)).Ball(Vector3.one * 0.075f, 14, 10).Pop();
            c.Push(P(0f, 1.28f, 0f), Quaternion.Euler(0f, 90f, -3f)); foreach (var f in new[] { 1f, -1f }) { c.With("#C2935D", Craft.Wood); c.Sheet(18, 5, (u, w) => { var x = -0.46f + 1.02f * u; var hh = u < 0.76f ? 0.185f : Mathf.Lerp(0.235f, 0f, (u - 0.76f) / 0.24f); return P(-x, (w - 0.5f) * 2f * hh, f * 0.095f); }, new Vector2(1f, 0.38f), f < 0f); }
            c.With("#FFF6E8", Craft.Shine); foreach (var f in new[] { 1f, -1f }) { c.With("#F7B6C9", Craft.Shine).Push(P(0.10f, -0.02f, f * 0.11f), Quaternion.Euler(f > 0f ? 90f : -90f, 0f, 0f), P(0.13f, 0.03f, 0.11f)).Ball(Vector3.one, 18, 8, d => 1f + 0.06f * Mathf.Cos(Mathf.Atan2(d.z, d.x) * 9f)).Pop(); c.With("#FFFDF6", Craft.Shine, 1f, 0.15f).Push(P(0.10f, 0.0f, f * 0.145f)).Ball(Vector3.one * 0.048f, 14, 10).Pop(); }
            c.Pop();
        }
    }
}
