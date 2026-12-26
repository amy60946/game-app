using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>"Oyna" oyunlarının nesneleri: çiçekli hasır çember, saklanma yerleri, hasır sepet, küçük pati izi. Hepsi kodla örülür.</summary>
    internal static class HoopProp
    {
        /// <summary>Yarıçapı 1 olan, halat sarılı söğüt çember; kenarında üç çiçek öbeği.</summary>
        public static GameObject Make(float thick = 0.085f)
        {
            var root = new GameObject("hoop");
            Craft.Put(root.transform, "hoop" + thick, c =>
            {
                c.With("#C98F4E", Craft.Wood).Ring(1f, thick, 48, 10);
                // sarım: on iki bağ, araları çıplak dal
                for (var i = 0; i < 12; i++) { var a = i * 30f; c.With(i % 2 == 0 ? "#F2DDB0" : "#E9B65A", Craft.Weave).Ring(1f, thick * 1.28f, 5, 10, a - 6f, a + 6f); }
                foreach (var at in new[] { 90f, 208f, 332f })
                {
                    var p = new Vector3(Mathf.Cos(at * Mathf.Deg2Rad), Mathf.Sin(at * Mathf.Deg2Rad), 0f); var s = thick * 2.6f;
                    c.Push(p + Vector3.back * thick, Quaternion.Euler(0f, 0f, at - 90f), Vector3.one * s);
                    for (var i = 0; i < 5; i++) c.With(i % 2 == 0 ? "#5FA53A" : "#3F8A3C", Craft.Paint).Leaf(Vector3.zero, Quaternion.Euler(0f, 0f, i * 72f + 20f) * Vector3.up + Vector3.back * 0.15f, Vector3.back, 1.5f, 0.62f, 0.25f, 4);
                    Flower(c, new Vector3(0f, 0.1f, -0.35f), 0.62f, at < 100f ? "#FF7F6B" : at < 250f ? "#FFD25A" : "#F79AC0");
                    c.Pop();
                }
            }, Craft.Sail);
            return root;
        }

        /// <summary>Beş taçyapraklı ada çiçeği; yüzü −Z'ye bakar.</summary>
        public static void Flower(Craft c, Vector3 at, float r, string hex)
        {
            c.Push(at, Quaternion.identity, Vector3.one * r);
            for (var i = 0; i < 5; i++) c.With(hex, Craft.Paint).Leaf(Vector3.zero, Quaternion.Euler(0f, 0f, i * 72f) * Vector3.up + Vector3.back * 0.45f, Vector3.back, 1.25f, 1.05f, 0.35f, 4);
            c.With("#FFE9A8", Craft.Paint).Ball(new Vector3(0.24f, 0.24f, 0.2f), 10, 6); c.Pop();
        }
    }

    internal static class HideoutProp
    {
        private static Material _flora;
        private static readonly Dictionary<string, Mesh> Clumps = new Dictionary<string, Mesh>();

        /// <summary>
        /// Saklanma yeri: 0 çiçekli çalı, 1 yosunlu kaya, 2 eğrelti öbeği, 3 içi oyuk kütük, 4 uzun ot ve gelincik. Hiçbiri tek yönde
        /// gerilmez (eski sürümde gerilen kaya "pence" gibi görünüyordu): boy ve en ayrı ayrı doldurulur.
        /// </summary>
        public static Transform Make(Transform parent, int kind, float height, float width)
        {
            switch (((kind % 5) + 5) % 5)
            {
                case 1:
                    var root = new GameObject("hide_rock").transform; root.SetParent(parent, false); var r = Mathf.Min(height * 0.78f, width * 0.62f);
                    var a = NatureMeshes.Stone(root, RockKind.Boulder, 1, r, 0.6f); if (a != null) a.localPosition = new Vector3(0f, r * 0.28f, 0f);
                    var b = NatureMeshes.Stone(root, RockKind.Boulder, 3, r * 0.62f, 2.1f); if (b != null) b.localPosition = new Vector3(r * 0.75f, r * 0.1f, -r * 0.25f);
                    var f = Clump(root, "rockfern", new[] { PlantKind.Fern, PlantKind.Daisy }, 0.3f, 5, height * 0.42f, width * 0.95f, 0.5f); f.localPosition = new Vector3(0f, 0f, -r * 0.55f); return root;
                case 2: return Clump(parent, "fern", new[] { PlantKind.Fern, PlantKind.Broadleaf, PlantKind.Fern }, 0.5f, 9, height, width, 0.55f);
                case 3: return Stump(parent, height, width);
                case 4: return Clump(parent, "grass", new[] { PlantKind.TallGrass, PlantKind.TallGrass, PlantKind.Poppy, PlantKind.Lupin }, 0.35f, 14, height, width, 0.5f);
                default: return Clump(parent, "shrub", new[] { PlantKind.Shrub, PlantKind.Shrub, PlantKind.Broadleaf }, 0.2f, 8, height, width, 0.5f);
            }
        }

        /// <summary>Bitki öbeği: istenen boya göre ölçeklenmiş kalıplar, istenen ene yayılır. Ortadakiler uzun, kenardakiler kısa.</summary>
        public static Transform Clump(Transform parent, string key, PlantKind[] kinds, float tone, int n, float height, float width, float deep)
        {
            var go = new GameObject("hide_" + key).transform; go.SetParent(parent, false);
            var ratio = Mathf.Round(Mathf.Clamp(width / Mathf.Max(0.05f, height), 0.4f, 3f) * 5f) / 5f; var id = key + n + "_" + ratio;
            if (!Clumps.TryGetValue(id, out var mesh) || mesh == null)
            {
                var rnd = new System.Random(id.Length * 31 + n); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
                var v = new List<Vector3>(); var no = new List<Vector3>(); var u = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>(); var slots = new Color[4];
                for (var i = 0; i < n; i++)
                {
                    var kind = kinds[i % kinds.Length]; var m = PlantMeshes.Get(kind, i % PlantMeshes.Variants, false); PlantMeshes.Palette(kind, Mathf.Repeat(tone + R(0f, 0.3f), 1f), slots);
                    var top = 0.05f; var wide = 0.05f; foreach (var p in m.V) { top = Mathf.Max(top, p.y); wide = Mathf.Max(wide, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z))); }
                    var ring = i / (float)Mathf.Max(1, n - 1); var ang = i * 2.4f; var off = Mathf.Sqrt(ring); var half = ratio * 0.5f;
                    var tall = Mathf.Lerp(1f, 0.62f, ring) * R(0.9f, 1.05f); var s = tall / top; var side = Mathf.Min(s, half * 1.15f / wide);      // en fazlaysa yana daralır, boy kalır
                    var at = new Vector3(Mathf.Cos(ang) * off * Mathf.Max(0f, half - wide * side * 0.45f), -0.02f, Mathf.Sin(ang) * off * half * deep); var q = Quaternion.Euler(0f, R(0f, 360f), 0f); var b = v.Count;
                    for (var k = 0; k < m.V.Count; k++) { var p = m.V[k]; v.Add(at + q * new Vector3(p.x * side, p.y * s, p.z * side)); no.Add(q * m.N[k]); u.Add(m.U[k]); var sl = slots[(int)m.S[k].x]; c.Add(new Color(sl.r, sl.g, sl.b, m.S[k].y)); }
                    foreach (var k in m.T) t.Add(b + k);
                }
                mesh = new Mesh { name = id }; mesh.SetVertices(v); mesh.SetNormals(no); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true); Clumps[id] = mesh;
            }
            if (_flora == null) { var sh = Shader.Find("Pofi/Flora"); if (sh != null) { NoiseMap.Ensure(); _flora = new Material(sh); _flora.SetVector("_Far", new Vector4(60f, 70f, 0f, 0f)); } }
            var body = new GameObject("leaves").transform; body.SetParent(go, false); body.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; var r = body.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = _flora; r.receiveShadows = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            body.localScale = Vector3.one * height; return go;
        }

        /// <summary>Kalın, içi oyuk eski ağaç: yarık kabuk, tepede yaş halkaları, dibinde kökler ve mantarlar.</summary>
        private static Transform Stump(Transform parent, float height, float width)
        {
            var t = new GameObject("hide_stump").transform; t.SetParent(parent, false);
            var ratio = Mathf.Round(Mathf.Clamp(width / Mathf.Max(0.05f, height), 0.5f, 1.3f) * 10f) / 10f;
            var b = Craft.Put(t, "stump" + ratio, c =>
            {
                var r = ratio * 0.40f; float W(float a, float y) => 1f + 0.05f * Mathf.Sin(a * 5f + y * 2f) + 0.035f * Mathf.Sin(a * 11f + 1f) + 0.30f * Mathf.Exp(-y * 9f) * Mathf.Max(0f, Mathf.Sin(a * 3f + 0.6f));
                var prof = new List<Vector2>(); for (var i = 0; i <= 12; i++) { var y = i / 12f * 0.92f; prof.Add(new Vector2(r * (1f + 0.22f * Mathf.Exp(-y * 7f)), y)); }
                c.With("#7E5A3A", Craft.Wood).Lathe(prof, 30, false, W, k => Mathf.Lerp(0.5f, 1.05f, Mathf.Sqrt(k)));
                // kabuk kenarı ve kesik yüz: halkalar iç içe, dışı açık renk
                c.With("#5D4029", Craft.Wood).Lathe(new[] { new Vector2(r, 0.92f), new Vector2(r * 0.97f, 0.945f), new Vector2(r * 0.90f, 0.94f) }, 30, false, W);
                for (var i = 0; i < 9; i++) { float a0 = 0.90f - i * 0.1f, a1 = Mathf.Max(0f, a0 - 0.1f); c.With(i % 2 == 0 ? "#E2B981" : "#BF8D55", Craft.Wood, i == 0 ? 0.8f : 1f).Lathe(new[] { new Vector2(r * a0, 0.94f - i * 0.004f), new Vector2(r * (a1 + 0.025f), 0.938f - i * 0.004f), new Vector2(r * a1, 0.936f - i * 0.004f) }, 30, false, W); }
                // raf mantarları: yelpaze yelpaze, üst üste; kenarı krem, üstü halka halka, altı açık
                foreach (var (a, y, s) in new[] { (196f, 0.36f, 0.150f), (207f, 0.45f, 0.125f), (192f, 0.525f, 0.095f), (214f, 0.555f, 0.075f), (318f, 0.30f, 0.110f), (328f, 0.375f, 0.085f), (72f, 0.48f, 0.12f) })
                {
                    var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; c.Push(d * r * 0.95f + Vector3.up * y, Quaternion.LookRotation(d) * Quaternion.Euler(8f, 0f, 5f * Mathf.Sin(a)));
                    foreach (var top in new[] { true, false }) c.With("#FFFFFF", Craft.Cloth).Sheet(26, 12, (u, w) =>
                    {
                        var k = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, u); var q = s * w * (1f + 0.07f * Mathf.Sin(k * 5f + a) + 0.035f * Mathf.Sin(k * 11f + a)); var dal = 0.055f * Mathf.Sin(k * 6f + a) * w * w;
                        return new Vector3(Mathf.Cos(k) * q, s * (dal + (top ? 0.20f : -0.16f) * (1f - w * w * w)), Mathf.Sin(k) * q * 0.95f);
                    }, new Vector2(0.8f, 0.3f), top, (u, w) => top ? Mathf.Lerp(0.72f, 1f, w) : 0.70f, (u, w) => !top ? UI.Theme.Hex("#F3DFB8") : w > 0.92f ? UI.Theme.Hex("#FBEBC8") : Color.Lerp(UI.Theme.Hex("#8A5327"), UI.Theme.Hex("#D9974A"), Mathf.Clamp01(w * 0.75f + 0.28f * Mathf.Sin(w * 19f))));
                    c.Pop();
                }
                c.With("#4E8A35", Craft.Paint);
                for (var i = 0; i < 9; i++) { var a = 40f * i; var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward; c.Leaf(d * r * 1.1f, d + Vector3.up * 1.6f, d * -1f + Vector3.up * 0.2f, 0.26f, 0.09f, 0.4f, 4); }
            }, Craft.Sail);
            b.localScale = Vector3.one * height; return t;
        }

        /// <summary>Ters çevrilmiş hasır sepet: tepesinde kulp, kenarında kalın örgü. Yüksekliği <paramref name="height"/>.</summary>
        public static Transform Basket(Transform parent, float height, float width, int i)
        {
            var band = new[] { "#E4574B", "#3FA7C9", "#F2B93B" }[i % 3]; var ratio = Mathf.Round(Mathf.Clamp(width / height, 0.6f, 1.4f) * 10f) / 10f;
            var t = new GameObject("basket").transform; t.SetParent(parent, false);
            var b = Craft.Put(t, "basket" + (i % 3) + "_" + ratio, c =>
            {
                var r = ratio * 0.5f; var prof = new List<Vector2>();
                for (var k = 0; k <= 10; k++) { var y = k / 10f; prof.Add(new Vector2(r * Mathf.Lerp(1f, 0.70f, y * y) * (y > 0.86f ? 1f - (y - 0.86f) * 1.4f : 1f), y * 0.84f)); }
                c.With("#D9A866", Craft.Weave).Lathe(prof, 32, false, null, k => Mathf.Lerp(0.62f, 1.06f, k));
                c.With("#C48E4C", Craft.Weave).Lathe(new[] { new Vector2(prof[10].x, 0.84f), new Vector2(r * 0.3f, 0.875f), new Vector2(0f, 0.88f) }, 32);
                c.Push(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)); c.With("#B77C3C", Craft.Weave, 0.8f).Ring(r * 1.0f, 0.045f, 36, 8); c.Pop();
                c.Push(Vector3.up * 0.34f, Quaternion.Euler(90f, 0f, 0f)); c.With(band, Craft.Cloth).Ring(r * 0.985f, 0.05f, 36, 8); c.Pop();
                c.Push(Vector3.up * 0.84f, Quaternion.identity); c.With("#B77C3C", Craft.Weave).Ring(r * 0.34f, 0.035f, 14, 8, 0f, 180f); c.Pop();
                c.With(band, Craft.Cloth); c.Push(new Vector3(0f, 0.36f, -r * 1.0f)); c.Leaf(Vector3.zero, new Vector3(1f, 0.5f, -0.3f), Vector3.back, 0.26f, 0.16f, 0.2f); c.Leaf(Vector3.zero, new Vector3(-1f, 0.5f, -0.3f), Vector3.back, 0.26f, 0.16f, 0.2f); c.Ball(Vector3.one * 0.045f, 10, 6); c.Pop();
            }, Craft.Sail);
            b.localScale = Vector3.one * height; return t;
        }

        /// <summary>Yerde yuvarlak iz: Okti'nin üç lobu ya da yengecin iki noktası.</summary>
        public static Transform Print(Transform parent, float size, bool crab)
        {
            var t = Craft.Put(parent, crab ? "print_crab" : "print_okti", c =>
            {
                c.With("#5B4630", Craft.Paint, 0.85f);
                if (crab) { c.Push(new Vector3(-0.22f, 0f, 0f), Quaternion.identity, new Vector3(0.10f, 0.03f, 0.22f)).Ball(Vector3.one, 10, 5).Pop(); c.Push(new Vector3(0.22f, 0f, 0.1f), Quaternion.identity, new Vector3(0.10f, 0.03f, 0.22f)).Ball(Vector3.one, 10, 5).Pop(); return; }
                c.Push(new Vector3(0f, 0f, -0.12f), Quaternion.identity, new Vector3(0.36f, 0.03f, 0.30f)).Ball(Vector3.one, 16, 6).Pop();
                for (var i = -1; i <= 1; i++) c.Push(new Vector3(i * 0.27f, 0f, 0.30f - Mathf.Abs(i) * 0.10f), Quaternion.identity, new Vector3(0.14f, 0.03f, 0.15f)).Ball(Vector3.one, 12, 5).Pop();
            }, null, false);
            t.localScale = new Vector3(size, 1f, size); return t;
        }
    }
}
