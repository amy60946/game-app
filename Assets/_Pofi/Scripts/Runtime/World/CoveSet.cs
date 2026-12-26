using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Okti'nin koyu (23 Aralık 2026): kod girilen ekran ve Okti ile tanışma burada geçer. Gerçek deniz (Pofi/Water), kumsal, palmiyeler, karaya çekilmiş
    /// sandal, ufukta Pofi Adası ve feneri, geçen yelkenli, martılar. Eskiden düz bir resimdi; şimdi dalga vurur, palmiye sallanır.
    /// Okti kökte (0, 0, 0) durur, kamera −z'den bakar.
    /// </summary>
    public sealed class CoveSet : MonoBehaviour
    {
        private static Vector3 P(float x, float y, float z = 0f) => new Vector3(x, y, z);
        private static Vector2 Q(float r, float y) => new Vector2(r, y);
        private static Quaternion R(float x, float y, float z) => Quaternion.Euler(x, y, z);
        private static float H(int i) { var x = Mathf.Sin(i * 37.1f + 4.7f) * 43758.5f; return x - Mathf.Floor(x); }
        private static float N(float x, float z) => 0.5f + 0.25f * Mathf.Sin(x * 1.9f + Mathf.Sin(z * 1.3f) * 1.6f) + 0.25f * Mathf.Sin(z * 2.3f - x * 0.8f);

        private readonly List<Object> _own = new List<Object>(); private readonly List<Transform> _sway = new List<Transform>(); private readonly List<(Transform Root, Transform L, Transform R, float K)> _gulls = new List<(Transform, Transform, Transform, float)>(); private Transform _sail;

        /// <summary>Kıyı çizgisi: solda uzakta (palmiyeli burun), ortada Okti'nin birkaç adım ardında.</summary>
        private static float Shore(float x) => 2.9f + 0.28f * Mathf.Sin(x * 0.9f + 0.6f) + 0.22f * Mathf.Sin(x * 0.37f) + 7.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.7f, -4.6f, x));
        private static float Land(float x, float z)
        {
            var d = z - Shore(x); var y = 0.035f * Mathf.Sin(x * 2.1f + z) * Mathf.Sin(z * 1.7f - x * 0.6f) * Mathf.Clamp01(-d); y -= Mathf.Max(0f, d + 1.7f) * 0.13f; var hill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.4f, -6.2f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, -2.5f, d)); return y + 1.15f * hill * (0.8f + 0.2f * Mathf.Sin(z * 0.9f)) - 0.02f;
        }

        public static Transform Build(Transform parent)
        {
            var root = new GameObject("CoveSet").transform; root.SetParent(parent, false); root.gameObject.AddComponent<CoveSet>().Make(root); return root;
        }

        private void Make(Transform root)
        {
            if (Nature.On) Real(root); else { Craft.Put(root, "cove_ground", Ground, null, false); Sea(root); var isle = Craft.Put(root, "cove_isle", Isle, null, false); isle.localPosition = P(8f, -0.4f, 92f); }
            void Palm(float x, float z, float yaw, float size) { if (Nature.On) return; var p = GroveCraft.Palm(0, root, out var cr); p.localPosition = P(x, Land(x, z) - 0.05f, z); p.localRotation = R(0f, yaw, 0f); p.localScale = Vector3.one * size; _sway.Add(cr); }
            Palm(-3.5f, 8.0f, 20f, 0.92f); Palm(-5.1f, 9.4f, 150f, 1.10f); Palm(-6.9f, 7.6f, 260f, 0.98f); Palm(-8.6f, 9.0f, 60f, 1.15f);
            if (Nature.On) _deck = SeaY;
            var boat = Craft.Put(root, "cove_boat", Boat); boat.localPosition = P(-1.75f, Floor(-1.75f, 2.35f, -0.02f), 2.35f); boat.localRotation = R(-3f, 58f, Nature.On ? -17f : 9f); boat.localScale = Vector3.one * 0.95f;
            _sail = Craft.Put(root, "cove_sail", Yacht, Craft.Sail, false); _sail.localPosition = P(-9f, _deck, 46f);
            Stone(root, RockKind.Boulder, 1, P(-2.5f, Floor(-2.5f, 5.3f, -0.10f), 5.3f), 0.55f, 40f); Stone(root, RockKind.Boulder, 3, P(-3.3f, Floor(-3.3f, 6.2f, 0f), 6.2f), 0.85f, 160f); Stone(root, RockKind.Slab, 2, P(4.6f, _deck * 0.7f - 0.45f, 5.6f), 0.9f, 20f); Stone(root, RockKind.Boulder, 0, P(5.9f, _deck * 0.7f - 0.6f, 6.4f), 0.75f, 200f); Stone(root, RockKind.Spire, 1, P(17f, _deck * 0.7f - 1.2f, 25f), 2.6f, 70f);
            var shell = SeaFinds.Build(2, root); if (shell != null) { shell.localScale = Vector3.one * 0.30f; shell.localPosition = P(1.25f, Floor(1.25f, 0.35f, -0.01f), 0.35f); shell.localRotation = R(0f, 150f, 0f); } var bottle = SeaFinds.Build(3, root); if (bottle != null) { bottle.localScale = Vector3.one * 0.40f; bottle.localPosition = P(2.2f, Floor(2.2f, 1.1f, 0.02f), 1.1f); bottle.localRotation = R(0f, 30f, 6f); }
            Craft.Put(root, Nature.On ? "cove_bits_r" : "cove_bits", Bits);      // gökte boyalı bulutlar var; 3B küçük kümeler uzaktan boncuk dizisi gibi duruyordu
            for (var i = 0; i < 3; i++) { var g = new GameObject("gull").transform; g.SetParent(root, false); Craft.Put(g, "cove_gull", c => { c.With("#FFFFFF", Craft.Paint).Ball(P(0.075f, 0.065f, 0.20f), 12, 8); c.With("#F2A33C", Craft.Shine).Push(P(0f, 0f, 0.22f), R(90f, 0f, 0f)).Lathe(new[] { Q(0.022f, 0f), Q(0.001f, 0.075f) }, 8).Pop(); c.With("#FFFFFF", Craft.Cloth).Leaf(P(0f, 0f, -0.16f), Vector3.back, Vector3.up, 0.16f, 0.06f, 0.1f, 3); }, Craft.Sail, false); Transform W(float s) { var w = Craft.Put(g, s < 0f ? "cove_wl" : "cove_wr", c => { c.With("#F7FAFC", Craft.Cloth).Leaf(P(0f, 0.02f, 0.02f), P(s, 0.05f, -0.12f).normalized, Vector3.up, 0.52f, 0.085f, 0.25f, 6); c.With("#6D7C8A", Craft.Cloth).Leaf(P(s * 0.36f, 0.022f, -0.03f), P(s, -0.10f, -0.22f).normalized, Vector3.up, 0.20f, 0.045f, 0.2f, 3); }, Craft.Sail, false); return w; } _gulls.Add((g, W(-1f), W(1f), i)); }
            Update();
        }
        // ------------------------------------------------------------ gerçek kıyı (26 Aralık 2026): adanın kumu, denizi, palmiyesi ve otları; ufukta adanın kendisi

        private const float SeaY = -0.42f;
        private float _deck;      // deniz yüzeyi (eski görünümde 0)
        private static float Floor(float x, float z, float old) => Nature.On ? Beach(x, z) : old;
        /// <summary>Zemin: Okti'nin durduğu kum düz, ardında suya iner; solda çimenli burun. Deniz yüzeyi <see cref="SeaY"/>.</summary>
        private static float Beach(float x, float z)
        {
            var d = z - Shore(x); var y = 0.030f * Mathf.Sin(x * 0.9f + z * 0.7f) * Mathf.Sin(z * 0.8f - x * 0.5f) * Mathf.Clamp01(-d - 0.6f); y -= Mathf.Max(0f, d + 2.1f) * 0.155f + Mathf.Max(0f, d - 9f) * 0.10f;
            var hill = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2.4f, -7.0f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, -3.2f, d)); var side = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 17f, x)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, -4f, d));
            return Mathf.Max(y + 1.35f * hill * (0.85f + 0.15f * Mathf.Sin(z * 0.9f)) + 0.9f * side - 0.02f, -7f);
        }
        private static float Green(float x, float z) { var d = z - Shore(x); return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.4f, -5.0f, x + 0.9f * N(x, z))) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.3f, -2.6f, d)); }

        private void Real(Transform root)
        {
            var area = new Rect(-30f, -9f, 62f, 40f); Nature.Shore(Beach, -64f, -14f, 128f, SeaY, root.position);
            SetGround.Lay(root, area, 0.42f, Beach, (x, z) => { var k = Green(x, z); var g = Color.Lerp(UI.Theme.Hex("#6E9A48"), UI.Theme.Hex("#88AE58"), N(x * 0.7f, z * 0.7f)); var c = Color.Lerp(UI.Theme.Hex("#DDCAA5"), g, k); c.a = 1f - Mathf.Clamp01(k * 1.6f); return c; }, null, _own);
            Nature.Sea(root, -0.02f, _own); Nature.Isle(root, P(11f, SeaY, 104f), 52f, _own);
            SetGround.Blades(root, new Rect(-13f, 1.5f, 10.5f, 13f), 0.26f, Beach, (x, z) => Mathf.Clamp01(Green(x, z) * 1.5f - 0.35f), 6.8f, _own);
            var plants = new List<Plant>(); for (var i = 0; i < 70; i++) { var x = -3.9f - 8.5f * H(i); var z = 2.5f + 10f * H(i + 200); if (Green(x, z) < 0.45f) continue; var k = H(i + 400); plants.Add(new Plant { Kind = k < 0.30f ? PlantKind.TallGrass : k < 0.48f ? PlantKind.Fern : k < 0.62f ? PlantKind.Daisy : k < 0.74f ? PlantKind.Broadleaf : k < 0.86f ? PlantKind.Marigold : PlantKind.Shrub, X = x, Z = z, Yaw = 360f * H(i + 600), Scale = 0.75f + 0.5f * H(i + 800), Tone = H(i + 900) }); }
            SetGround.Plants(root, plants, Beach, _own);
            void Palm(string id, float x, float z, float yaw, float size) { var p = id == "palm" ? RealAssets.EnvFootprint(id, root, size, yaw) : RealAssets.EnvScaled(id, root, size, yaw); if (p != null) p.localPosition = P(x, Beach(x, z) - 0.06f, z); }
            Palm("palm", -3.7f, 7.6f, 20f, 3.9f); Palm("t_palm_tall0", -5.6f, 9.6f, 150f, 0.52f); Palm("palm", -7.2f, 7.4f, 260f, 4.3f); Palm("t_palm_tall1", -9.2f, 10.5f, 60f, 0.46f); Palm("palm", 15.5f, 5.0f, 200f, 4.2f);
            void Bush(float x, float z, float s, float yaw) { var b = RealAssets.EnvScaled("t_bush", root, s, yaw); if (b != null) b.localPosition = P(x, Beach(x, z) - 0.05f, z); }
            Bush(-6.6f, 5.6f, 0.9f, 30f); Bush(-9.4f, 7.2f, 1.2f, 140f); Bush(14.2f, 3.6f, 1.0f, 80f);
        }

        private static void Stone(Transform root, RockKind k, int v, Vector3 at, float r, float yaw) { var t = NatureMeshes.Stone(root, k, v, r, yaw); if (t != null) t.localPosition = at; }

        private void Update()
        {
            var t = Time.time; for (var i = 0; i < _sway.Count; i++) if (_sway[i] != null) _sway[i].localRotation = R(2.4f * Mathf.Sin(t * 0.9f + i * 1.7f), 2f * Mathf.Sin(t * 0.6f + i), 2.8f * Mathf.Sin(t * 1.1f + i * 0.8f));
            if (_sail != null) { _sail.localPosition = P(-16f + Mathf.Repeat(t * 0.35f + 7f, 60f), _deck + 0.06f * Mathf.Sin(t * 1.1f), 46f); _sail.localRotation = R(2f * Mathf.Sin(t * 0.9f), 90f, 3f * Mathf.Sin(t * 0.7f)); }
            foreach (var g in _gulls) { var a = t * (0.22f + 0.03f * g.K) + g.K * 2.2f; var r = 5.5f + 1.6f * g.K; g.Root.localPosition = P(2.5f + Mathf.Cos(a) * r, 4.1f + 0.7f * g.K + 0.25f * Mathf.Sin(t * 0.6f + g.K), 15f + Mathf.Sin(a) * r * 0.6f); g.Root.localRotation = Quaternion.LookRotation(P(-Mathf.Sin(a), 0.05f, Mathf.Cos(a) * 0.6f)) * R(0f, 0f, -14f); var f = Mathf.Repeat(t * 0.23f + g.K * 0.37f, 1f) < 0.55f ? 26f * Mathf.Sin(t * 7.5f + g.K) : 7f; g.L.localRotation = R(0f, 0f, -f); g.R.localRotation = R(0f, 0f, f); }
        }
        private void OnDestroy() { foreach (var o in _own) if (o != null) Destroy(o); }

        // ------------------------------------------------------------ deniz

        private void Sea(Transform root)
        {
            const float x0 = -60f, x1 = 60f, z0 = 1.6f, z1 = 81.6f; const int nx = 81, nz = 55; var v = new Vector3[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6]; var q = 0;
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) v[j * nx + i] = P(Mathf.Lerp(x0, x1, i / (nx - 1f)) + (i == 0 ? -400f : i == nx - 1 ? 400f : 0f), 0f, Mathf.Lerp(z0, z1, j / (nz - 1f)) + (j == nz - 1 ? 400f : 0f)); for (var j = 0; j < nz - 1; j++) for (var i = 0; i < nx - 1; i++) { int a = j * nx + i, c = a + nx; tri[q++] = a; tri[q++] = c; tri[q++] = a + 1; tri[q++] = a + 1; tri[q++] = c; tri[q++] = c + 1; }
            var m = new Mesh { name = "cove_sea", vertices = v, triangles = tri }; _own.Add(m); m.RecalculateNormals(); m.bounds = new Bounds(P(0f, 0f, 200f), P(1000f, 3f, 600f)); var sh = Shader.Find("Pofi/Water"); Material mat; if (sh == null) { mat = PetModels.NewMaterial(new Color(0.18f, 0.62f, 0.78f), 0.6f); _own.Add(mat); }
            else
            {
                NoiseMap.Ensure(); mat = new Material(sh); _own.Add(mat); const int n = 256; var px = new Color32[n * n]; const float s0 = -20f, s1 = 20f, t0 = 1f, t1 = 41f; for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) { var x = Mathf.Lerp(s0, s1, (i + 0.5f) / n); var z = Mathf.Lerp(t0, t1, (j + 0.5f) / n); var d = z - Shore(x) + 0.25f; px[j * n + i] = new Color32((byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - d / 17f), 1.25f)), (byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(0f, d) / 1.5f), 1.6f)), 0, 255); }
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp }; _own.Add(t); t.SetPixels32(px); t.Apply(false, true); var o = root.position; mat.SetTexture("_ShoreMap", t); mat.SetVector("_ShoreRect", new Vector4(o.x + s0, o.z + t0, s1 - s0, t1 - t0)); mat.SetFloat("_WaveAmp", 0.055f);
            }
            var go = new GameObject("Sea"); go.transform.SetParent(root, false); go.transform.localPosition = P(0f, -0.13f, 0f); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------ kumsal ve üstündekiler

        private static void Ground(Craft c)
        {
            c.With("#FFFFFF", Craft.Cloth).Sheet(120, 89, (u, w) => { var x = Mathf.Lerp(-15f, 15f, u); var z = Mathf.Lerp(-7.5f, 13f, w); return P(x, Land(x, z), z); }, new Vector2(30f, 21f), false, null, (u, w) =>
            {
                var x = Mathf.Lerp(-15f, 15f, u); var z = Mathf.Lerp(-7.5f, 13f, w); var d = z - Shore(x); var n = N(x, z); var col = Color.Lerp(UI.Theme.Hex("#F0D9A6"), UI.Theme.Hex("#E3C68D"), n); col = Color.Lerp(col, UI.Theme.Hex("#C09A66"), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-1.25f, -0.25f, d + 0.2f * n)) * 0.8f); var green = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-3.0f, -4.8f, x + n)) * Mathf.InverseLerp(-0.9f, -2.2f, d); return Color.Lerp(col, Color.Lerp(UI.Theme.Hex("#7FAE4E"), UI.Theme.Hex("#5E9244"), N(x * 2f, z * 2f)), green);
            });
        }

        private static void Bits(Craft c)
        {
            for (var i = 0; i < 44; i++) { var x = -4.2f + 8.6f * H(i); var z = Mathf.Lerp(-1.3f, Shore(x) - 0.45f, H(i + 60)); if (x * x + z * z < 0.7f) continue; var r = 0.022f + 0.045f * H(i + 120); c.With(i % 5 == 0 ? "#E8A08C" : i % 5 == 1 ? "#F7EFE2" : i % 5 == 2 ? "#BFA98A" : i % 5 == 3 ? "#D9C6AA" : "#A8B3B5", i % 5 == 1 ? Craft.Shine : Craft.Stone).Push(P(x, Floor(x, z, Land(x, z)) + r * 0.25f, z), R(0f, i * 47f, 8f)).Ball(P(r, r * 0.55f, r * 0.8f), 9, 6).Pop(); }
            foreach (var (x, z, s, a) in new[] { (-1.25f, -0.35f, 0.20f, 10f), (1.9f, 0.15f, 0.15f, 60f) }) { c.Push(P(x, Floor(x, z, Land(x, z)) + 0.03f, z), R(0f, a, 0f), Vector3.one * s); for (var k = 0; k < 5; k++) { var b = k * 72f * Mathf.Deg2Rad; var o = P(Mathf.Cos(b), 0f, Mathf.Sin(b)); c.With("#F2845C", Craft.Weave).Tube(new[] { P(0f, 0.05f), o * 0.5f + P(0f, 0.06f), o * 0.98f + P(0f, 0.02f) }, q => 0.24f * (1f - 0.68f * q), 10); for (var j = 1; j < 5; j++) c.With("#FFD9B8", Craft.Paint).Push(o * (0.17f * j) + P(0f, 0.26f - 0.035f * j)).Ball(P(0.045f, 0.03f, 0.045f), 7, 5).Pop(); } c.Pop(); }
            for (var i = 0; i < (Nature.On ? 0 : 26); i++) { var x = -3.5f - 6f * H(i); var z = 4.2f + 5f * H(i + 40); for (var k = 0; k < 7; k++) { var b = (k * 51f + i * 20f) * Mathf.Deg2Rad; c.With(k % 2 == 0 ? "#6FA64A" : "#95C262", Craft.Cloth).Leaf(P(x, Land(x, z), z), P(Mathf.Cos(b) * 0.5f, 1f, Mathf.Sin(b) * 0.5f).normalized, P(-Mathf.Cos(b), 0.3f, -Mathf.Sin(b)), 0.34f + 0.2f * H(i + k), 0.028f, 0.6f, 4); } }
        }

        /// <summary>Karaya çekilmiş küçük sandal: bindirme kaplama, küpeşte, oturak, kürek, içinde ağ şamandırası.</summary>
        private static void Boat(Craft c)
        {
            float B(float u) => 0.50f * Mathf.Pow(Mathf.Max(0.0004f, 1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 2.6f)), 0.62f); float Top(float u) => 0.44f + 0.20f * Mathf.Pow(Mathf.Abs(2f * u - 1f), 2.2f); float Keel(float u) => 0.10f * Mathf.Pow(Mathf.Abs(2f * u - 1f), 3f);
            Vector3 Hull(float u, float w, float inset) { var a = (w * 2f - 1f) * Mathf.PI * 0.5f; var b = Mathf.Max(0.002f, B(u) - inset); var y = Mathf.Lerp(Keel(u) + inset, Top(u), 1f - Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 0.75f)); return P(Mathf.Sin(a) * b * (0.86f + 0.14f * Mathf.Abs(Mathf.Sin(a))), y, (u - 0.5f) * 2.5f * (1f - inset * 0.6f)); }
            var planks = new[] { "#3FA7B8", "#3FA7B8", "#F4EAD2", "#F4EAD2", "#E07A52" }; for (var s = 0; s < 2; s++) for (var k = 0; k < 5; k++) { var w0 = s == 0 ? 0.5f - (k + 1) * 0.1f : 0.5f + k * 0.1f; var kk = k; var ss = s; c.With(planks[4 - k], Craft.Wood).Sheet(30, 4, (u, w) => { var q = Hull(u, w0 + 0.1f * w, 0f); var lap = (ss == 0 ? w : 1f - w); return q + P(Mathf.Sign(q.x) * 0.014f * lap, 0f); }, new Vector2(5f, 0.6f), false, (u, w) => 0.90f + 0.10f * (ss == 0 ? 1f - w : w)); }
            c.With("#B98A56", Craft.Wood).Sheet(28, 14, (u, w) => Hull(u, w, 0.045f), new Vector2(5f, 3f), true, (u, w) => 0.72f + 0.28f * Mathf.Abs(2f * w - 1f)); foreach (var s in new[] { 0f, 1f }) { var rim = new Vector3[25]; for (var i = 0; i < 25; i++) rim[i] = Hull(i / 24f, s, 0.018f) + P(0f, 0.01f); c.With("#8E5F36", Craft.Wood).Tube(rim, k => 0.032f, 8); }
            foreach (var s in new[] { -1f, 1f }) c.With("#8E5F36", Craft.Wood).Tube(new[] { P(0f, 0.07f, s * 1.20f), P(0f, 0.20f, s * 1.262f), P(0f, 0.42f, s * 1.272f), P(0f, 0.70f, s * 1.262f) }, k => 0.036f, 8);      // baş ve kıç bodoslaması
            foreach (var z in new[] { -0.45f, 0.42f }) c.With("#C99A60", Craft.Wood).Push(P(0f, 0.36f, z)).Box(P(0.86f, 0.045f, 0.24f), 0.015f).Pop(); c.With("#D8AE74", Craft.Wood).Tube(P(-0.62f, 0.50f, -0.5f), P(0.30f, 0.46f, 0.95f), 0.024f, 0.022f, 8); c.Push(P(-0.74f, 0.505f, -0.69f), R(0f, 32.5f, 0f)).With("#E07A52", Craft.Wood).Box(P(0.16f, 0.028f, 0.42f), 0.012f).Pop();
            for (var i = 0; i < 3; i++) c.With(i == 1 ? "#F4EAD2" : "#E8694C", Craft.Shine).Push(P(-0.16f + 0.17f * i, 0.24f, 0.05f + 0.06f * i)).Ball(P(0.095f, 0.095f, 0.095f), 14, 9).Pop(); c.With("#D9BE8C", Craft.Weave).Push(P(0.12f, 0.44f, 0.42f), R(90f, 0f, 0f)).Ring(0.10f, 0.022f, 20, 6).Ring(0.07f, 0.022f, 18, 6).Pop();
        }

        private static void Yacht(Craft c)
        {
            // gövde: baş kalkık ve sivri, kıç dar; altı kırmızı, üstü beyaz, küpeşte ahşap
            float Rail(float q) => 0.92f + 0.20f * q * q + 0.24f * Mathf.Pow(Mathf.Max(0f, q), 3f);
            Vector3 Hull(float u, float w) { var q = 2f * u - 1f; var a = (w * 2f - 1f) * Mathf.PI * 0.5f; float cs = Mathf.Max(0f, Mathf.Cos(a)), beam = q > 0f ? Mathf.Pow(Mathf.Max(0.0004f, 1f - Mathf.Pow(q, 2.1f)), 0.85f) : 1f - 0.34f * q * q; return P(Mathf.Sin(a) * 0.95f * beam, Rail(q) - (Rail(q) - 0.02f - 0.30f * q * q) * cs, q * 2.7f * (1f - (q > 0f ? 0.24f : 0.10f) * cs)); }
            foreach (var (hex, w0, w1) in new[] { ("#F7F0DF", 0f, 0.24f), ("#D8583C", 0.24f, 0.76f), ("#F7F0DF", 0.76f, 1f) }) c.With(hex, Craft.Wood).Sheet(34, 8, (u, w) => Hull(u, Mathf.Lerp(w0, w1, w)), new Vector2(7f, 1f), false);
            c.With("#F7F0DF", Craft.Wood).Sheet(2, 12, (u, w) => { var h = Hull(0f, w); return Vector3.Lerp(P(0f, h.y, h.z), h, u); }, new Vector2(1f, 1f), true);
            for (var s = 0; s < 2; s++) { var rail = new Vector3[25]; for (var n = 0; n < 25; n++) rail[n] = Hull(n / 24f, s) + P(0f, 0.02f); c.With("#8E5F36", Craft.Wood).Tube(rail, h => 0.045f, 8); }
            c.With("#C99A60", Craft.Wood).Sheet(20, 4, (u, w) => { var h = Hull(u, 0f); return P(Mathf.Lerp(h.x, -h.x, w) * 0.97f, h.y - 0.06f, h.z); }, new Vector2(5f, 2f), true); c.With("#FBF6EA", Craft.Paint).Push(P(0f, 1.12f, -0.75f)).Box(P(0.95f, 0.36f, 1.35f), 0.09f).Pop(); c.With("#3E7FA6", Craft.Shine).Push(P(0f, 1.15f, -0.75f)).Box(P(0.97f, 0.13f, 0.95f), 0.03f).Pop(); c.With("#8E5F36", Craft.Wood).Tube(P(0f, 0.9f, 0.3f), P(0f, 7.2f, 0.3f), 0.09f, 0.05f, 8);
            c.With("#FFF8E8", Craft.Cloth).Sheet(10, 12, (u, w) => { var y = Mathf.Lerp(1.5f, 6.9f, w); var len = 2.9f * (1f - w * 0.92f); return P(0.42f * Mathf.Sin(u * Mathf.PI) * (1f - w * 0.6f), y, 0.2f - len * u); }, new Vector2(3f, 5f)); c.With("#F2B45C", Craft.Cloth).Sheet(8, 10, (u, w) => { var y = Mathf.Lerp(1.4f, 6.2f, w); var len = 2.2f * (1f - w); return P(0.35f * Mathf.Sin(u * Mathf.PI) * (1f - w * 0.6f), y, 0.42f + len * u); }, new Vector2(2f, 4f), true); c.With("#E8694C", Craft.Cloth).Leaf(P(0f, 7.15f, 0.3f), Vector3.back, Vector3.right, 0.9f, 0.22f, 0.2f, 4);
        }

        /// <summary>Ufuktaki Pofi Adası: katlı yeşil tepeler, kumsal, palmiyeler ve kırmızı beyaz fener; havaya karışmış tonlarda.</summary>
        private static void Isle(Craft c)
        {
            Color Air(string hex, float k) => Color.Lerp(UI.Theme.Hex(hex), UI.Theme.Hex("#BFE0F0"), k); void Hill(float x, float z, float rx, float h, string lo, string hi, float k, int s) => c.With("#FFFFFF", Craft.Cloth).Sheet(44, 12, (u, w) => { var a = u * Mathf.PI * 2f; var r = 1f - w; var bump = 1f + 0.10f * Mathf.Sin(a * 3f + s) + 0.06f * Mathf.Sin(a * 7f + s * 2f); return P(x + Mathf.Cos(a) * rx * r * bump, h * Mathf.Pow(Mathf.Sin(w * Mathf.PI * 0.5f), 0.85f) * (1f + 0.08f * Mathf.Sin(a * 5f + s) * r), z + Mathf.Sin(a) * rx * 0.5f * r * bump); }, new Vector2(12f, 4f), false, null, (u, w) => w < 0.09f ? Air("#F2DDAA", k * 0.7f) : Color.Lerp(Air(lo, k), Air(hi, k), Mathf.Clamp01(w * 1.1f + 0.15f * Mathf.Sin(u * 60f + w * 20f))));
            Hill(-6f, 6f, 20f, 9.5f, "#4E8A4A", "#86B65C", 0.42f, 1); Hill(9f, 5f, 17f, 13f, "#4A8450", "#8FA98C", 0.46f, 4); Hill(1f, 0f, 24f, 4.4f, "#5F9C4C", "#9CC868", 0.30f, 7); Hill(-17f, 1f, 9f, 3.4f, "#5F9C4C", "#9CC868", 0.32f, 9);
            for (var i = 0; i < 90; i++) { var one = i % 2 == 0; var a = Mathf.PI * (1.05f + 0.9f * H(i)); var w = 0.18f + 0.7f * H(i + 200); var rx = one ? 20f : 17f; var h = one ? 9.5f : 13f; var s = 0.45f + 0.65f * H(i + 300); c.With(Air(i % 3 == 0 ? "#3F7A42" : i % 3 == 1 ? "#5D9A4C" : "#7DB058", 0.34f), Craft.Cloth).Push(P((one ? -6f : 9f) + Mathf.Cos(a) * rx * (1f - w), h * Mathf.Pow(Mathf.Sin(w * Mathf.PI * 0.5f), 0.85f) + s * 0.3f, (one ? 6f : 5f) + Mathf.Sin(a) * rx * 0.5f * (1f - w))).Ball(P(s * 1.25f, s, s), 8, 6).Pop(); }
            for (var i = 0; i < 16; i++) { var x = -20f + 40f * H(i); var y = 1.4f + 1.4f * H(i + 20) * (1f - Mathf.Abs(x) / 24f); c.With(Air("#8A6A46", 0.32f), Craft.Wood).Tube(new[] { P(x, y - 1.4f, -10f + 3f * H(i + 7)), P(x + 0.3f, y + 1.1f, -10f + 3f * H(i + 7)), P(x + 0.8f, y + 2.3f, -10f + 3f * H(i + 7)) }, k => 0.13f, 5); for (var k = 0; k < 7; k++) { var a = k * 51f * Mathf.Deg2Rad; c.With(Air(k % 2 == 0 ? "#4F8F45" : "#7DB454", 0.28f), Craft.Cloth).Leaf(P(x + 0.8f, y + 2.3f, -10f + 3f * H(i + 7)), P(Mathf.Cos(a), 0.35f, Mathf.Sin(a)).normalized, Vector3.up, 1.7f, 0.34f, 0.8f, 5); } }
            for (var k = 0; k < 5; k++) c.With(Air(k % 2 == 0 ? "#FFFFFF" : "#E4573F", 0.18f), Craft.Paint).Push(P(16.5f, 3.0f + 1.5f * k, -4f)).Lathe(new[] { Q(1.05f - 0.10f * k, 0f), Q(0.95f - 0.10f * k, 1.5f) }, 16).Pop(); c.With(Air("#FFE08A", 0.1f), Craft.Shine).Push(P(16.5f, 10.5f, -4f)).Lathe(new[] { Q(0.45f, 0f), Q(0.45f, 0.9f) }, 14).Pop(); c.With(Air("#C8452F", 0.15f), Craft.Paint).Push(P(16.5f, 11.4f, -4f)).Lathe(new[] { Q(0.75f, 0f), Q(0.001f, 0.9f) }, 14).Pop();
        }

        public static void Preview_cove(Transform t) => Build(t);
    }
}
