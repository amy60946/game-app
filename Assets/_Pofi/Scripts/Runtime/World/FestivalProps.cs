using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Ada festivalinin eşyaları (23 Aralık 2026): dört ada davulu, kâğıt fener, flama ipi, çizgili tezgâh, kâğıt güneşli tak ve yuvarlak sahne.
    /// Aynı parçalar hem adadaki festival meydanında hem de Ada Orkestrası oyununda kullanılır.
    /// </summary>
    internal static class FestivalProps
    {
        /// <summary>Şerit renkleri: davul, fener ve halka aynı rengi taşır (yerleri ve biçimleri de farklı: renk seçemeyen çocuk da ayırt eder).</summary>
        public static readonly string[] Lane = { "#F2654A", "#FFC23A", "#2FB3B0", "#B07BE0" };
        public const float DrumTop = 0.92f;

        private static List<Vector3> Circle(float r, float y, int n, float phase = 0f) { var l = new List<Vector3>(); for (var i = 0; i < n; i++) { var a = (i + phase) * Mathf.PI * 2f / n; l.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); } return l; }

        /// <summary>Ada davulu: 0 ağaç gövdesi · 1 hindistan cevizi ikilisi · 2 bambu çıngırak · 3 deniz kabuğu zili. Vurulacak yüz <see cref="DrumTop"/> yüksekliğinde.</summary>
        public static Transform Drum(Transform parent, int kind) => Craft.Put(parent, "drum" + kind, c =>
        {
            var hex = Lane[kind % 4];
            if (kind == 0 || kind == 1)
            {
                var wide = kind == 1; var prof = wide ? new[] { new Vector2(0.20f, 0.10f), new Vector2(0.44f, 0.22f), new Vector2(0.58f, 0.46f), new Vector2(0.60f, 0.68f), new Vector2(0.55f, 0.88f) } : new[] { new Vector2(0.40f, 0.02f), new Vector2(0.36f, 0.22f), new Vector2(0.42f, 0.50f), new Vector2(0.52f, 0.78f), new Vector2(0.55f, 0.88f) };
                c.With(wide ? "#7A4B2C" : "#A86B3C", Craft.Wood).Lathe(prof, 34, false, (a, y) => 1f + (wide ? 0.012f * Mathf.Sin(a * 17f) : 0.006f * Mathf.Sin(a * 11f)), k => Mathf.Lerp(0.55f, 1.02f, k));
                // boyalı kuşak: dalga motifi
                for (var q = 0; q < 2; q++) { var band = new List<Vector3>(); var y0 = wide ? 0.52f : 0.36f; for (var i = 0; i < 72; i++) { var a = i * Mathf.PI / 36f; var r = Mathf.Lerp(wide ? 0.595f : 0.385f, wide ? 0.605f : 0.44f, q) + 0.008f; var y = y0 + q * 0.14f + 0.035f * Mathf.Sin(a * 9f + q * 3f); band.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r)); } c.With(q == 0 ? hex : "#FFF1D2", Craft.Paint).Tube(band, _ => 0.024f, 6, true); }
                // deri yüz, çember, zikzak ip
                c.With("#F6E3BE", Craft.Cloth).Lathe(new[] { new Vector2(0.565f, 0.84f), new Vector2(0.575f, 0.90f), new Vector2(0.53f, DrumTop), new Vector2(0.30f, DrumTop + 0.012f), new Vector2(0f, DrumTop + 0.016f) }, 34, false, null, k => Mathf.Lerp(0.78f, 1.05f, k)); c.With(hex, Craft.Cloth).Push(Vector3.up * (DrumTop + 0.018f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.27f, 0.018f, 40, 6).Ring(0.36f, 0.010f, 40, 6).Pop();
                c.With("#D9B27A", Craft.Weave).Tube(Circle(0.585f, 0.86f, 44), _ => 0.032f, 8, true).Tube(Circle(wide ? 0.42f : 0.40f, wide ? 0.215f : 0.14f, 40), _ => 0.028f, 8, true);
                var zig = new List<Vector3>(); for (var i = 0; i < 24; i++) { var a = i * Mathf.PI / 12f; var up = i % 2 == 0; var r = up ? 0.60f : wide ? 0.45f : 0.42f; zig.Add(new Vector3(Mathf.Cos(a) * r, up ? 0.84f : wide ? 0.23f : 0.16f, Mathf.Sin(a) * r)); } for (var i = 0; i < 24; i++) { var p = zig[i]; var n = zig[(i + 1) % 24]; var m = (p + n) * 0.5f; var o = new Vector3(m.x, 0f, m.z).normalized * (wide ? 0.10f : 0.02f); c.Tube(new[] { p, m + o, n }, _ => 0.013f, 5); }
                for (var i = 0; i < 6; i++) { var a = i * Mathf.PI / 3f + 0.3f; var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); c.With(i % 2 == 0 ? hex : "#FFF1D2", Craft.Cloth).Leaf(p * 0.60f + Vector3.up * 0.83f, p * 0.35f + Vector3.down, p, 0.24f, 0.085f, 0.1f, 3); }
                if (wide) for (var i = 0; i < 3; i++) { var a = i * Mathf.PI * 2f / 3f + 0.5f; c.With("#8C6239", Craft.Wood).Tube(new Vector3(Mathf.Cos(a) * 0.36f, 0.24f, Mathf.Sin(a) * 0.36f), new Vector3(Mathf.Cos(a) * 0.52f, 0f, Mathf.Sin(a) * 0.52f), 0.05f, 0.04f, 8); }
            }
            else if (kind == 2)
            {
                // bambu çıngırak: sehpa üstünde boyları giden beş boru
                foreach (var s in new[] { -1f, 1f }) { c.With("#8C6239", Craft.Wood).Tube(new Vector3(s * 0.52f, 0f, 0.26f), new Vector3(s * 0.46f, 0.80f, 0.04f), 0.045f, 0.04f, 9).Tube(new Vector3(s * 0.52f, 0f, -0.26f), new Vector3(s * 0.46f, 0.80f, -0.04f), 0.045f, 0.04f, 9).Tube(new Vector3(s * 0.50f, 0.30f, -0.17f), new Vector3(s * 0.50f, 0.30f, 0.17f), 0.03f, 0.03f, 8); }
                foreach (var z in new[] { -0.24f, 0.24f }) c.With("#D9B27A", Craft.Weave).Tube(new Vector3(-0.58f, 0.80f, z), new Vector3(0.58f, 0.80f, z), 0.035f, 0.035f, 8);
                for (var i = 0; i < 5; i++) { var x = -0.44f + i * 0.22f; var len = 0.52f - i * 0.05f; c.With(i % 2 == 0 ? "#CFE08A" : "#E7D27E", Craft.Wood).Tube(new Vector3(x, 0.875f, -len), new Vector3(x, 0.875f, len), 0.088f, 0.088f, 14); foreach (var z in new[] { -0.55f, 0.1f, 0.6f }) c.With("#A9B75E", Craft.Wood).Push(new Vector3(x, 0.875f, z * len)).Ring(0.089f, 0.010f, 16, 5).Pop(); foreach (var z in new[] { -1f, 1f }) c.With("#4E4526", Craft.Wood).Cap(new Vector3(x, 0.875f, z * (len + 0.002f)), Vector3.forward * z, 0.064f, 14); c.With(hex, Craft.Cloth).Push(new Vector3(x, 0.875f, 0f)).Ring(0.092f, 0.020f, 16, 6).Pop(); }
            }
            else
            {
                // deniz kabuğu zili: üç ayaklı sehpada dilimli kocaman tarak kabuğu
                for (var i = 0; i < 3; i++) { var a = i * Mathf.PI * 2f / 3f + 0.5f; c.With("#8C6239", Craft.Wood).Tube(new[] { new Vector3(Mathf.Cos(a) * 0.46f, 0f, Mathf.Sin(a) * 0.46f), new Vector3(Mathf.Cos(a) * 0.14f, 0.46f, Mathf.Sin(a) * 0.14f), new Vector3(Mathf.Cos(a) * -0.06f, 0.80f, Mathf.Sin(a) * -0.06f) }, _ => 0.040f, 8); }
                c.With("#E8B24A", Craft.Shine).Push(Vector3.up * 0.82f).Ball(new Vector3(0.09f, 0.05f, 0.09f), 14, 8).Pop();
                c.Kind = Craft.Shine; c.Shade = 1f; c.Light = 0f; c.Sheet(60, 10, (u, w) => { var a = u * Mathf.PI * 2f; var rib = 0.5f + 0.5f * Mathf.Cos(a * 14f); var r = w * (0.60f + 0.025f * rib); return new Vector3(Mathf.Cos(a) * r, DrumTop - 0.02f - 0.09f * w * w + 0.022f * rib * w, Mathf.Sin(a) * r); }, new Vector2(3f, 0.6f), true, (u, w) => 0.8f + 0.25f * (0.5f + 0.5f * Mathf.Cos(u * Mathf.PI * 28f)), (u, w) => Color.Lerp(Color.Lerp(UI.Theme.Hex("#FFF4E4"), UI.Theme.Hex(hex), Mathf.SmoothStep(0f, 1f, w)), Color.white, Mathf.Repeat(w * 4f, 1f) < 0.14f ? 0.5f : 0f));
                c.With("#F7D9E8", Craft.Shine).Tube(Circle(0.605f, DrumTop - 0.105f, 60), _ => 0.018f, 7, true); c.With("#FFFFFF", Craft.Shine).Push(Vector3.up * (DrumTop + 0.02f)).Ball(Vector3.one * 0.075f, 16, 11).Pop();
            }
        });

        /// <summary>Kâğıt fener: kaburgalı balon, bambu ağızlık, püskül; içi ışıklı.</summary>
        public static Transform Lantern(Transform parent, int lane, float light = 0.42f) => Craft.Put(parent, "lantern" + lane + (light > 0.2f ? "" : "_off"), c =>
        {
            float R(float y) => Mathf.Lerp(0.10f, 0.285f, Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(y / 0.275f, 2f))));      // uçlar bambu ağızlığa kapanır
            var hex = Lane[lane % 4]; var prof = new List<Vector2>(); for (var i = 0; i <= 14; i++) { var k = i / 14f; var y = 0.274f * Mathf.Sin(Mathf.Lerp(-0.5f, 0.5f, k) * Mathf.PI * 0.98f); prof.Add(new Vector2(R(y) + (i % 2 == 0 ? 0.008f : -0.004f), y)); }
            c.With(hex, Craft.Cloth, 1f, light).Lathe(prof, 26, false, null, k => 0.78f + 0.3f * Mathf.Sin(k * Mathf.PI));
            // dört yüzünde açık renk ada motifi: üç yaprak, balonun eğrisine yapışık (düz yaprağın ortası balonun içinde kalıyordu)
            for (var i = 0; i < 4; i++) for (var q = -1; q <= 1; q++)
            {
                var a = i * Mathf.PI * 0.5f; var d = new Vector2(q * 0.75f, 1f).normalized;
                Vector3 P(float u, float w) { var x = (u * 2f - 1f) * 0.036f * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(w), 0.75f) * Mathf.PI); var at = new Vector2(0f, -0.09f) + d * (0.18f * w) + new Vector2(d.y, -d.x) * x; var r = R(at.y) + 0.013f; var b = a + at.x / 0.28f; return new Vector3(Mathf.Cos(b) * r, at.y, Mathf.Sin(b) * r); }
                c.With("#FFF3D0", Craft.Cloth, 1f, light * 1.2f).Sheet(4, 9, P, new Vector2(0.075f, 0.18f));
            }
            c.With("#A8743F", Craft.Wood).Push(Vector3.up * 0.275f, Quaternion.Euler(90f, 0f, 0f)).Ring(0.105f, 0.022f, 20, 7).Pop().Push(Vector3.down * 0.275f, Quaternion.Euler(90f, 0f, 0f)).Ring(0.105f, 0.022f, 20, 7).Pop();
            c.With("#D9B27A", Craft.Weave).Tube(new[] { new Vector3(-0.10f, 0.29f, 0f), new Vector3(0f, 0.40f, 0f), new Vector3(0.10f, 0.29f, 0f) }, _ => 0.010f, 5); c.With("#E8B24A", Craft.Shine).Push(Vector3.down * 0.33f).Ball(Vector3.one * 0.034f, 10, 7).Pop();
            for (var i = 0; i < 7; i++) { var a = i * 0.9f; c.With(i % 2 == 0 ? hex : "#FFF1D2", Craft.Cloth).Tube(new Vector3(Mathf.Cos(a) * 0.012f, -0.35f, Mathf.Sin(a) * 0.012f), new Vector3(Mathf.Cos(a) * 0.035f, -0.52f, Mathf.Sin(a) * 0.035f), 0.009f, 0.006f, 4); }
        }, Craft.Sail, false);

        /// <summary>İki nokta arasında flama ipi; <paramref name="lamps"/> kadar küçük fenerle.</summary>
        public static Transform Garland(Transform parent, Vector3 a, Vector3 b, float sag, int flags, int lamps = 0)
        {
            var go = new GameObject("garland"); go.transform.SetParent(parent, false); var d = b - a; Vector3 At(float k) => a + d * k + Vector3.down * (sag * 4f * k * (1f - k)); var c = new Craft(); var rope = new List<Vector3>(); for (var i = 0; i <= 16; i++) rope.Add(At(i / 16f)); c.With("#C79C62", Craft.Weave).Tube(rope, _ => 0.022f, 5); var n = Vector3.Cross(Vector3.up, d).normalized;
            for (var i = 0; i < flags; i++)
            {
                var k = (i + 0.5f) / flags; var p = At(k); var t = (At(k + 0.02f) - p).normalized; var w = d.magnitude / flags * 0.40f; var h = w * 2.1f; var hex = new[] { "#F2654A", "#FFF1D2", "#FFC23A", "#2FB3B0", "#F79AC0", "#B07BE0" }[i % 6]; c.Kind = Craft.Cloth; c.Shade = 1f; c.Light = 0f; var ii = i;
                c.Sheet(4, 5, (u, v) => p + t * ((u - 0.5f) * 2f * w * (1f - v * 0.92f)) + Vector3.down * (0.01f + v * h) + n * (0.06f * Mathf.Sin(v * 2.4f + ii)), new Vector2(w * 2f, h), false, null, (u, v) => v < 0.16f ? Color.Lerp(UI.Theme.Hex(hex), Color.white, 0.55f) : UI.Theme.Hex(hex));
            }
            var m = c.Mesh("garland"); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Craft.Sail; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<OwnMesh>().M = m;
            for (var i = 0; i < lamps; i++) { var l = Lantern(go.transform, i % 4, 0.5f); l.localPosition = At((i + 0.5f) / lamps) + Vector3.down * 0.42f; Turn.Add(l, Vector3.forward, 0f, 6f, 0.22f); }
            return go.transform;
        }

        private sealed class OwnMesh : MonoBehaviour { public Mesh M; private void OnDestroy() { if (M != null) Destroy(M); } }

        /// <summary>Bambu direk: tepesinde yaldızlı top, dibinde taşlar.</summary>
        public static Transform Pole(Transform parent, float h) => Craft.Put(parent, "pole" + Mathf.RoundToInt(h * 10f), c =>
        {
            c.With("#C9A55A", Craft.Wood).Tube(new Vector3(0f, -0.3f, 0f), new Vector3(0.02f, h, 0f), 0.075f, 0.055f, 11); for (var y = 0.4f; y < h - 0.1f; y += 0.55f) c.With("#A98642", Craft.Wood).Push(Vector3.up * y, Quaternion.Euler(90f, 0f, 0f)).Ring(0.072f, 0.013f, 14, 5).Pop();
            c.With("#E8B24A", Craft.Shine).Push(Vector3.up * (h + 0.08f)).Ball(Vector3.one * 0.12f, 16, 11).Pop(); c.With("#F2654A", Craft.Cloth).Push(Vector3.up * (h - 0.10f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.075f, 0.030f, 16, 6).Pop();
            for (var i = 0; i < 5; i++) { var a = i * 1.26f; c.With(i % 2 == 0 ? "#CDBE9E" : "#A9A296", Craft.Stone).Push(new Vector3(Mathf.Cos(a) * 0.2f, 0.03f, Mathf.Sin(a) * 0.2f), Quaternion.Euler(0f, i * 47f, 0f), new Vector3(0.14f, 0.10f, 0.12f)).Ball(Vector3.one, 10, 7).Pop(); }
        });

        /// <summary>Yılbaşı direği: oturmuş ahşap, sarmal kurdele, tepesinde çam çelengi ve fiyonk, dibinde taşlar.</summary>
        public static Transform WinterPost(Transform parent, float h) => Craft.Put(parent, "winter_post" + Mathf.RoundToInt(h * 10f), c =>
        {
            Vector3 Mid(float y) => new Vector3(0.018f * Mathf.Sin(y * 2.1f), y, 0.014f * Mathf.Cos(y * 1.7f)); float Rad(float y) => Mathf.Lerp(0.072f, 0.052f, y / h);
            var core = new List<Vector3>(); for (var i = 0; i <= 7; i++) core.Add(Mid(Mathf.Lerp(-0.3f, h, i / 7f))); c.With("#8A6240", Craft.Wood).Tube(core, k => Rad(Mathf.Lerp(-0.3f, h, k)), 10);
            // kurdele: dipten çelenge kadar dört tur
            c.With("#C8382F", Craft.Cloth).Sheet(44, 2, (u, v) => { var y = Mathf.Lerp(0.22f, h - 0.50f, u) + (v - 0.5f) * 0.085f; var a = u * Mathf.PI * 8f; var r = Rad(y) + 0.007f + 0.004f * Mathf.Sin(v * Mathf.PI); return Mid(y) + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }, new Vector2(1.9f, 0.085f), true);
            // çelenk: iki sıra çam iğnesi, arada kızıl meyveler
            var w = Mid(h - 0.30f); var rnd = new System.Random(5); float Rn() => (float)rnd.NextDouble();
            c.With("#5B4632", Craft.Weave).Push(w, Quaternion.Euler(90f, 0f, 0f)).Ring(0.105f, 0.020f, 16, 5).Pop();
            for (var i = 0; i < 84; i++) { var a = i * Mathf.PI * 2f / 42f; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = new Vector3(-o.z, 0f, o.x); c.With(i % 3 == 0 ? "#3F7A45" : i % 3 == 1 ? "#2F6238" : "#5A9350", Craft.Paint, 0.8f + 0.2f * Rn()).Leaf(w + o * 0.10f + Vector3.up * ((Rn() - 0.5f) * 0.05f), (o * 0.8f + side * 0.8f + Vector3.up * (Rn() * 2f - 1f)).normalized, i % 2 == 0 ? Vector3.up : o, 0.15f + 0.06f * Rn(), 0.034f, 0.15f, 2); }
            for (var i = 0; i < 7; i++) { var a = i * 0.9f + 0.4f; c.With(i % 3 == 2 ? "#E8B24A" : "#D3352C", Craft.Shine).Push(w + new Vector3(Mathf.Cos(a) * 0.185f, 0.03f * Mathf.Sin(i * 2.3f), Mathf.Sin(a) * 0.185f)).Ball(Vector3.one * 0.028f, 8, 5).Pop(); }
            // fiyonk (+Z yüzünde): iki ilmek, iki uç, düğüm
            var b = w + new Vector3(0f, -0.05f, 0.20f);
            for (var q = -1; q <= 1; q += 2)
            {
                var g = (float)q; c.With("#D8433A", Craft.Cloth).Sheet(10, 3, (u, v) => { var a = u * Mathf.PI * 2f; return b + new Vector3(g * (0.085f - 0.085f * Mathf.Cos(a)), 0.050f * Mathf.Sin(a) + 0.024f * (1f - Mathf.Cos(a)), (v - 0.5f) * 0.070f + 0.012f); }, new Vector2(0.25f, 0.05f), q > 0);
                c.With("#C8382F", Craft.Cloth).Sheet(5, 2, (u, v) => b + new Vector3(g * (0.012f + u * 0.075f) + (v - 0.5f) * 0.062f, -u * 0.24f + (u > 0.9f ? 0.02f * Mathf.Abs(v - 0.5f) : 0f), 0.022f + 0.014f * Mathf.Sin(u * 3f)), new Vector2(0.17f, 0.045f));
            }
            c.With("#B72F28", Craft.Cloth).Push(b + Vector3.forward * 0.015f).Ball(new Vector3(0.030f, 0.036f, 0.032f), 9, 6).Pop();
            // tepe: tornalı başlık ve kablonun geçtiği pirinç halka
            c.With("#A9794B", Craft.Wood).Push(Mid(h)).Lathe(new[] { new Vector2(0.001f, 0.17f), new Vector2(0.040f, 0.155f), new Vector2(0.060f, 0.115f), new Vector2(0.044f, 0.070f), new Vector2(0.034f, 0.050f), new Vector2(0.072f, 0.030f), new Vector2(0.074f, 0.000f), new Vector2(0.052f, -0.015f) }, 12).Pop();
            c.With("#D9A544", Craft.Shine).Push(Mid(h - 0.05f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.060f, 0.012f, 14, 5).Pop();
            for (var i = 0; i < 5; i++) { var a = i * 1.26f; c.With(i % 2 == 0 ? "#CDBE9E" : "#A9A296", Craft.Stone).Push(new Vector3(Mathf.Cos(a) * 0.17f, 0.02f, Mathf.Sin(a) * 0.17f), Quaternion.Euler(0f, i * 47f, 0f), new Vector3(0.13f, 0.09f, 0.11f)).Ball(Vector3.one, 8, 6).Pop(); }
        }, Craft.TwoSided);

        /// <summary>Yılbaşı ışık dizisi: kablo ve duylar <paramref name="wire"/>'a, cam ampuller yanma sırasına göre <paramref name="bulbs"/>'a örülür (bütün meydan dört ağ).</summary>
        public static void LightString(Craft wire, Craft[] bulbs, Vector3 a, Vector3 b, float sag, int n, ref int k)
        {
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4f * t * (1f - t)); var line = new List<Vector3>(); for (var i = 0; i <= 14; i++) line.Add(At(i / 14f)); wire.With("#2C3B33", Craft.Weave).Tube(line, _ => 0.012f, 4);
            for (var j = 1; j <= n; j++, k++)
            {
                var p = At(j / (n + 1f)); var q = Quaternion.Euler(9f * Mathf.Sin(k * 2.3f), k * 40f, 9f * Mathf.Cos(k * 1.7f)); var hex = Bulb[k % Bulb.Length];
                wire.With("#26302B", Craft.Paint).Push(p, q).Lathe(new[] { new Vector2(0.001f, 0.020f), new Vector2(0.020f, 0.014f), new Vector2(0.024f, -0.004f), new Vector2(0.022f, -0.030f) }, 8); wire.With("#D9A544", Craft.Shine).Lathe(new[] { new Vector2(0.026f, -0.028f), new Vector2(0.027f, -0.036f), new Vector2(0.023f, -0.046f) }, 8).Pop();
                // armut biçimli renkli cam: içi dibine doğru aydınlanır
                bulbs[k % bulbs.Length].With(hex, Craft.Shine, 1f, 0.55f).Push(p, q).Lathe(new[] { new Vector2(0.022f, -0.044f), new Vector2(0.034f, -0.062f), new Vector2(0.056f, -0.092f), new Vector2(0.066f, -0.126f), new Vector2(0.060f, -0.160f), new Vector2(0.040f, -0.186f), new Vector2(0.001f, -0.198f) }, 10, false, null, v => 0.82f + 0.25f * v).Pop();
            }
        }
        private static readonly string[] Bulb = { "#F0483E", "#FFC247", "#45B86B", "#4F9BE8" };

        internal static void Preview_winter(Transform t)
        {
            var wire = new Craft(); var bulbs = new[] { new Craft(), new Craft(), new Craft() }; var k = 0; var tops = new Vector3[3];
            for (var i = 0; i < 3; i++) { var at = new Vector3(i * 1.6f - 1.6f, 0f, 0f); WinterPost(t, 2.7f).localPosition = at; tops[i] = at + Vector3.up * 2.65f; }
            for (var i = 0; i < 2; i++) LightString(wire, bulbs, tops[i], tops[i + 1], 0.35f, 7, ref k);
            void Show(Craft c, string n) { var go = new GameObject(n); go.transform.SetParent(t, false); go.AddComponent<MeshFilter>().sharedMesh = c.Mesh(n); go.AddComponent<MeshRenderer>().sharedMaterial = Craft.Solid; }
            Show(wire, "tel"); for (var i = 0; i < 3; i++) Show(bulbs[i], "ampul" + i);
        }

        /// <summary>Çizgili gölgelikli tezgâh: 0 meyve · 1 fırıldak · 2 deniz kabuğu.</summary>
        public static Transform Stall(Transform parent, int kind) => Craft.Put(parent, "stall" + kind, c =>
        {
            var hex = Lane[kind % 4]; foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -0.55f, 0.55f }) c.With("#C9A55A", Craft.Wood).Tube(new Vector3(x * 1.05f, 0f, z), new Vector3(x * 1.02f, z > 0f ? 2.05f : 2.45f, z), 0.055f, 0.05f, 9);
            // tezgâh: hasır yüz, tahta tabla
            c.With("#D2A05A", Craft.Weave).Push(new Vector3(0f, 0.45f, 0.50f)).Box(new Vector3(2.0f, 0.82f, 0.05f), 0.015f).Pop(); foreach (var x in new[] { -1f, 1f }) c.Push(new Vector3(x * 1.0f, 0.45f, 0f)).Box(new Vector3(0.05f, 0.82f, 1.0f), 0.015f).Pop();
            for (var i = 0; i < 4; i++) c.With(i % 2 == 0 ? "#B78550" : "#A67443", Craft.Wood).Push(new Vector3(0f, 0.90f, 0.45f - i * 0.29f)).Box(new Vector3(2.24f, 0.07f, 0.27f), 0.02f).Pop();
            c.With(hex, Craft.Cloth); for (var i = 0; i < 9; i++) c.With(i % 2 == 0 ? hex : "#FFF1D2", Craft.Cloth).Leaf(new Vector3(-0.96f + i * 0.24f, 0.86f, 0.60f), Vector3.down, Vector3.forward, 0.30f, 0.22f, 0.05f, 3);
            // gölgelik: çizgili, önde saçak
            c.Kind = Craft.Cloth; c.Shade = 1f; c.Light = 0f; Color S(float u) => UI.Theme.Hex((int)(u * 9.999f) % 2 == 0 ? hex : "#FFF6E2"); c.Sheet(30, 8, (u, w) => new Vector3((u - 0.5f) * 2.5f, 2.55f - 0.62f * w - 0.10f * Mathf.Sin(w * Mathf.PI), -0.72f + w * 1.62f), new Vector2(2.5f, 1.7f), false, (u, w) => 1.03f - 0.12f * w, (u, w) => S(u));
            c.Sheet(40, 3, (u, w) => new Vector3((u - 0.5f) * 2.5f, 1.93f - w * (0.13f + 0.09f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 10f))), 0.90f + 0.02f * w), new Vector2(2.5f, 0.2f), false, null, (u, w) => S(u));
            c.With("#C9A55A", Craft.Wood).Tube(new Vector3(-1.27f, 1.95f, 0.89f), new Vector3(1.27f, 1.95f, 0.89f), 0.035f, 0.035f, 8).Tube(new Vector3(-1.27f, 2.55f, -0.72f), new Vector3(1.27f, 2.55f, -0.72f), 0.035f, 0.035f, 8);
            if (kind == 0) for (var i = 0; i < 17; i++) { var row = i % 6; var lay = i / 12; var p = new Vector3(-0.72f + row * 0.29f + lay * 0.12f, 1.05f + lay * 0.16f, 0.22f - (i / 6 % 2) * 0.27f); c.With(new[] { "#F2654A", "#FFB52E", "#8CC63F", "#F27F9B", "#FFD84D", "#C94A7A" }[(i * 5) % 6], Craft.Shine).Push(p, Quaternion.Euler(0f, i * 40f, 8f), new Vector3(0.125f, 0.115f, 0.125f)).Ball(Vector3.one, 14, 10, d => 1f - 0.10f * Mathf.Max(0f, d.y - 0.8f) * 5f).Pop(); c.With("#4E8A34", Craft.Cloth).Leaf(p + Vector3.up * 0.10f, new Vector3(0.6f, 0.5f, 0.2f), Vector3.up, 0.11f, 0.05f, 0.3f, 3); }
            else if (kind == 1) for (var i = 0; i < 7; i++) { var x = -0.84f + i * 0.28f; var y = 1.45f + 0.10f * (i % 2); c.With("#D9A95E", Craft.Wood).Tube(new Vector3(x, 0.93f, 0.05f), new Vector3(x, y, 0.05f), 0.014f, 0.012f, 6); for (var k = 0; k < 6; k++) c.With(k % 2 == 0 ? Lane[i % 4] : "#FFF6E2", Craft.Cloth).Push(new Vector3(x, y, 0.09f), Quaternion.Euler(0f, 0f, k * 60f + i * 13f)).Leaf(Vector3.zero, new Vector3(0.35f, 1f, 0.28f), Vector3.forward, 0.16f, 0.10f, 0.3f, 3).Pop(); c.With("#E8B24A", Craft.Shine).Push(new Vector3(x, y, 0.12f)).Ball(Vector3.one * 0.022f, 8, 6).Pop(); }
            else for (var i = 0; i < 9; i++) { var p = new Vector3(-0.80f + (i % 5) * 0.40f + (i / 5) * 0.2f, 0.965f, 0.26f - (i / 5) * 0.42f); var h2 = new[] { "#FFD9C2", "#F7B6C9", "#FFE9B8", "#BFE6EC" }[i % 4]; c.Push(p, Quaternion.Euler(-18f, i * 25f, 0f)); c.Kind = Craft.Shine; c.Sheet(22, 5, (u, w) => { var a = Mathf.Lerp(-1.15f, 1.15f, u); var rib = 0.5f + 0.5f * Mathf.Cos(a * 14f); var r = 0.03f + w * (0.20f + 0.012f * rib); return new Vector3(Mathf.Sin(a) * r, 0.05f * Mathf.Sin(w * 2.6f) + 0.010f * rib * w, Mathf.Cos(a) * r); }, new Vector2(0.4f, 0.2f), false, (u, w) => 0.75f + 0.3f * w, (u, w) => Color.Lerp(Color.white, UI.Theme.Hex(h2), 0.3f + 0.7f * w)); c.Pop(); }
        }, Craft.Sail);

        /// <summary>Kâğıt güneşli tak: iki kalın bambu ayak, çift kiriş, ortada ışıyan güneş (kendi kendine döner) ve iki balık.</summary>
        public static Transform Arch(Transform parent)
        {
            var t = Craft.Put(parent, "fest_arch", c =>
            {
                foreach (var s in new[] { -1f, 1f }) for (var q = 0; q < 3; q++) { var o = new Vector3(Mathf.Cos(q * 2.09f) * 0.12f, 0f, Mathf.Sin(q * 2.09f) * 0.12f); c.With(q == 0 ? "#D3AF62" : "#C09A50", Craft.Wood).Tube(new Vector3(s * 2.6f, -0.3f, 0f) + o, new Vector3(s * 2.45f, 4.0f + q * 0.2f, 0f) + o, 0.10f, 0.085f, 11); }
                foreach (var s in new[] { -1f, 1f }) foreach (var y in new[] { 0.7f, 2.1f, 3.4f }) for (var q = 0; q < 4; q++) c.With("#F2654A", Craft.Weave).Push(new Vector3(s * Mathf.Lerp(2.6f, 2.45f, y / 4f), y + q * 0.065f, 0f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.235f, 0.034f, 20, 6).Pop();
                c.With("#C9A55A", Craft.Wood).Tube(new[] { new Vector3(-3.1f, 3.55f, 0f), new Vector3(-1f, 3.82f, 0f), new Vector3(1f, 3.82f, 0f), new Vector3(3.1f, 3.55f, 0f) }, _ => 0.10f, 11).Tube(new[] { new Vector3(-3.35f, 4.05f, 0f), new Vector3(-1f, 4.40f, 0f), new Vector3(1f, 4.40f, 0f), new Vector3(3.35f, 4.05f, 0f) }, _ => 0.11f, 11);
                foreach (var s in new[] { -1f, 1f })
                {
                    // kâğıt balık: pullu gövde, kuyruk
                    c.Push(new Vector3(s * 1.95f, 3.02f, 0.05f), Quaternion.Euler(0f, s > 0f ? 0f : 180f, 0f)); c.With("#D9B27A", Craft.Weave).Tube(Vector3.up * 0.30f, Vector3.up * 0.75f, 0.012f, 0.012f, 5); c.Kind = Craft.Cloth; c.Light = 0.25f; c.Sheet(18, 14, (u, w) => { var a = u * Mathf.PI * 2f; var r = 0.27f * Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(w * 0.92f + 0.03f) * Mathf.PI))); return new Vector3(0.48f - w * 0.96f, Mathf.Sin(a) * r, Mathf.Cos(a) * r * 0.62f); }, new Vector2(1.4f, 1f), true, null, (u, w) => w < 0.24f ? UI.Theme.Hex("#FFF1D2") : UI.Theme.Hex(Mathf.Repeat(w * 9f + (int)(u * 9f) % 2 * 0.5f, 1f) < 0.5f ? s > 0f ? "#2FB3B0" : "#F79AC0" : s > 0f ? "#7FD6CC" : "#FFC9DD")); foreach (var q in new[] { -1f, 0f, 1f }) c.With(s > 0f ? "#2FB3B0" : "#F79AC0", Craft.Cloth, 1f, 0.2f).Leaf(new Vector3(-0.42f, 0f, 0f), new Vector3(-1f, q * 0.75f, 0f), Vector3.forward, 0.42f, 0.17f, 0.1f, 4); foreach (var z in new[] { -1f, 1f }) c.With("#23324A", Craft.Shine).Push(new Vector3(0.36f, 0.06f, z * 0.105f)).Ball(Vector3.one * 0.038f, 10, 7).Pop(); c.Pop();
                }
            }, Craft.Sail);
            var sun = Craft.Put(t, "fest_sun", c =>
            {
                for (var i = 0; i < 16; i++) { var long_ = i % 2 == 0; c.With(long_ ? "#FF9E2C" : "#FFD04A", Craft.Cloth, 1f, 0.35f).Push(Vector3.zero, Quaternion.Euler(0f, 0f, i * 22.5f)).Leaf(Vector3.up * 0.56f, Vector3.up, Vector3.forward, long_ ? 0.58f : 0.38f, 0.23f, 0.12f, 5).Pop(); }
                c.With("#FFC23A", Craft.Cloth, 1f, 0.45f).Push(Vector3.zero, Quaternion.identity, new Vector3(0.62f, 0.62f, 0.20f)).Ball(Vector3.one, 34, 16).Pop(); c.With("#F2654A", Craft.Paint).Ring(0.56f, 0.035f, 40, 7);
            }, Craft.Sail); sun.localPosition = new Vector3(0f, 4.55f, 0.02f); Turn.Add(sun, Vector3.forward, 9f);
            Craft.Put(t, "fest_sunface", c =>
            {
                c.With("#7A3A1E", Craft.Paint); foreach (var s in new[] { -1f, 1f }) { var e = new List<Vector3>(); for (var i = 0; i <= 8; i++) { var a = Mathf.PI * i / 8f; e.Add(new Vector3(s * 0.21f + Mathf.Cos(a) * 0.085f, 0.09f + Mathf.Sin(a) * 0.06f, 0.215f)); } c.Tube(e, _ => 0.017f, 6); c.With("#FF9A6B", Craft.Paint).Push(new Vector3(s * 0.33f, -0.07f, 0.175f), Quaternion.identity, new Vector3(0.075f, 0.05f, 0.02f)).Ball(Vector3.one, 14, 8).Pop(); c.With("#7A3A1E", Craft.Paint); }
                var m = new List<Vector3>(); for (var i = 0; i <= 10; i++) { var a = Mathf.PI * (1.15f + 0.7f * i / 10f); m.Add(new Vector3(Mathf.Cos(a) * 0.20f, Mathf.Sin(a) * 0.17f + 0.02f, 0.225f)); } c.Tube(m, _ => 0.019f, 6);
            }).localPosition = new Vector3(0f, 4.55f, 0.02f);
            return t;
        }

        /// <summary>Yuvarlak sahne: halka halka tahtalar, halat kenar, basamak.</summary>
        public static Transform Stage(Transform parent, float r) => Craft.Put(parent, "fest_stage" + Mathf.RoundToInt(r * 10f), c =>
        {
            const int n = 26; for (var ring = 0; ring < 3; ring++) { var r0 = ring == 0 ? 0.0f : r * (0.30f + 0.35f * (ring - 1)); var r1 = r * (0.30f + 0.35f * ring); var m = ring == 0 ? 8 : ring == 1 ? 16 : n; for (var i = 0; i < m; i++) { var a0 = (i + 0.03f) / m * Mathf.PI * 2f; var a1 = (i + 0.97f) / m * Mathf.PI * 2f; var tone = new[] { "#B78550", "#A67443", "#C2935D", "#AE7C49" }[(i * 7 + ring * 3) % 4]; c.Kind = Craft.Wood; c.Light = 0f; c.Shade = 1f; c.Tint = UI.Theme.Hex(tone); c.Sheet(5, 2, (u, w) => { var a = Mathf.Lerp(a0, a1, u); var q = Mathf.Lerp(r0 + 0.012f, r1 - 0.012f, w); return new Vector3(Mathf.Cos(a) * q, 0.36f, Mathf.Sin(a) * q); }, new Vector2((r1 - r0) * 0.8f, r1 - r0), true); } }
            c.With("#5E4128", Craft.Wood, 0.6f).Lathe(new[] { new Vector2(r * 1.0f, 0.352f), new Vector2(0f, 0.352f) }, 40, false); c.With("#8C6239", Craft.Wood).Lathe(new[] { new Vector2(r * 0.97f, -0.2f), new Vector2(r * 0.99f, 0.36f) }, 44, false, null, k => Mathf.Lerp(0.5f, 1f, k));
            c.With("#D9B27A", Craft.Weave).Tube(Circle(r, 0.35f, 52), _ => 0.07f, 9, true).Tube(Circle(r, 0.12f, 52), _ => 0.045f, 8, true); for (var i = 0; i < 20; i++) { var a = i * Mathf.PI / 10f; c.With(new[] { "#F2654A", "#FFF1D2", "#FFC23A", "#2FB3B0" }[i % 4], Craft.Cloth).Leaf(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + 0.05f) + Vector3.up * 0.32f, Vector3.down, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), 0.30f, r * 0.24f, 0.05f, 3); }
            c.With("#A67443", Craft.Wood).Push(new Vector3(0f, 0.12f, r + 0.30f)).Box(new Vector3(1.5f, 0.14f, 0.42f), 0.03f).Pop();
        }, Craft.Sail);

        /// <summary>Adadaki festival meydanı: sahne, davullar, tak, iki tezgâh, direkler ve flamalar (+z kapı yönü).</summary>
        public static void Square(Transform root, float yaw)
        {
            var t = new GameObject("festival_square").transform; t.SetParent(root, false); t.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f); Stage(t, 2.3f).localPosition = new Vector3(0f, 0f, -0.6f);
            for (var i = 0; i < 4; i++) { var d = Drum(t, i); var a = (-54f + i * 36f) * Mathf.Deg2Rad; d.localPosition = new Vector3(Mathf.Sin(a) * 1.45f, 0.37f, -0.6f + Mathf.Cos(a) * 1.15f); d.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f); d.localScale = Vector3.one * 0.86f; }
            Arch(t).localPosition = new Vector3(0f, 0f, 3.5f); var s0 = Stall(t, 0); s0.localPosition = new Vector3(-3.9f, 0f, 0.3f); s0.localRotation = Quaternion.Euler(0f, 62f, 0f); var s1 = Stall(t, 1); s1.localPosition = new Vector3(3.9f, 0f, 0.3f); s1.localRotation = Quaternion.Euler(0f, -62f, 0f);
            var p = new[] { new Vector3(-2.9f, 0f, -2.7f), new Vector3(0f, 0f, -3.7f), new Vector3(2.9f, 0f, -2.7f) }; foreach (var q in p) Pole(t, 3.6f).localPosition = q; Vector3 Top(Vector3 q) => q + Vector3.up * 3.5f;
            Garland(t, Top(p[0]), Top(p[1]), 0.35f, 9, 2); Garland(t, Top(p[1]), Top(p[2]), 0.35f, 9, 2); Garland(t, new Vector3(-2.45f, 3.9f, 3.5f), Top(p[0]), 0.7f, 15, 3); Garland(t, new Vector3(2.45f, 3.9f, 3.5f), Top(p[2]), 0.7f, 15, 3);
        }
        internal static void Preview_square(Transform t) => Square(t, 0f);
        internal static void Preview_drums(Transform t) { for (var i = 0; i < 4; i++) { Drum(t, i).localPosition = new Vector3(i * 1.4f - 2.1f, 0f, 0f); Lantern(t, i).localPosition = new Vector3(i * 1.4f - 2.1f, 1.6f, 0f); } }
    }
}
