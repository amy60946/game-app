using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Kumsal Ustası (ev kumsalı, 23 Aralık 2026): kürekle kanal kazılır, deniz suyu içine yürür; kovadan kuleler çıkar, süslenir. Yengeçler kaleye taşınır, su kaleyi sarınca
    /// kâğıt tekne yüzer. "Bitti" denince gün batar ve kalenin anı resmi çekilir. Her gün başka bir fikir önerilir; ne yapılacağına çocuk karar verir. Kurallar: Pofi.Logic.Places.SandPlay.
    /// </summary>
    public sealed class SandScreen : OutdoorGame
    {
        protected override string Id => "sand";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Tap, null, (Ui.Icon("tool_shovel"), Color.white), (Ui.Icon("tool_bucket"), Color.white), (Ui.Icon("shell_scallop"), Color.white));
        protected override Vector3 Origin => new Vector3(-1500f, 0f, -1700f);

        private SandPlay _play; private readonly List<SandEvent> _ev = new List<SandEvent>(); private Mesh _sand, _water; private Vector3[] _sv, _wv; private Texture2D _tint; private Color32[] _tp; private Material _sandM, _clothM;
        private Transform _okti, _pet, _boat; private readonly List<Transform> _crabs = new List<Transform>(); private readonly List<float> _crabK = new List<float>(); private readonly List<Button> _tools = new List<Button>(); private readonly List<Transform> _shown = new List<Transform>(); private Button _undo; private readonly List<Transform> _flags = new List<Transform>(); private Button _done; private HandHint _hand;
        private SandTool _tool; private Vector2? _last; private float _end, _sun, _boatK, _digT, _side = -1f, _walk, _bot; private bool _photo, _ending; private Vector3 _oktiTo; private int _botN; private static readonly Mesh[] Molds = new Mesh[SandPlay.Molds];

        protected override void BuildWorld() { Mood(0f); Haze("#CDE8F4", 0.55f, 30f, 70f); }

        private void Mood(float k)
        {
            Color C(string a, string b) => Color.Lerp(Theme.Hex(a), Theme.Hex(b), k); App.Stage.SetSkyTones(C("#4FAEF0", "#6E8FDC"), C("#97D4F8", "#F8B796"), C("#E6F5FB", "#FFDCA8"), C("#D5EDF7", "#F9C8A4"), 0.9f, 1f);
            RenderSettings.ambientSkyColor = C("#B9D8EC", "#C9B8D8"); RenderSettings.ambientEquatorColor = C("#C2BBA8", "#D7AD9C"); RenderSettings.ambientGroundColor = C("#A08E70", "#8E7A86");
            Lamp("Sun", Mathf.Lerp(50f, 24f, k), Mathf.Lerp(-38f, -150f, k), C("#FFF4DE", "#FFC78C"), Mathf.Lerp(1.25f, 1.2f, k)); Lamp("Rim", 26f, 160f, C("#C6ECFF", "#FFD0C0"), 0.35f); RealSky(-38f, k * 0.85f, Mathf.Lerp(42f, 24f, k), Mathf.Lerp(1.25f, 1.1f, k));
        }

        private static float Around(float x, float z)
        {
            var b = SandPlay.Base(Mathf.Clamp(x, -5f, 5f), Mathf.Clamp(z, 0f, SandPlay.Depth)); if (z < 0f) b += Mathf.Min(1.1f, -z * 0.10f) + 0.25f * Mathf.PerlinNoise(x * 0.3f, z * 0.3f) * Mathf.Clamp01(-z * 0.4f); if (z > SandPlay.Depth) b -= (z - SandPlay.Depth) * 0.16f; return b;
        }

        protected override void Restart()
        {
            NewSet("Sand"); Rnd = new System.Random(DaySeed); _play = new SandPlay(); _boatAt = Vector3.zero; _boatNext = 0f; _camK = 0f; _crabs.Clear(); _shown.Clear(); _crabK.Clear(); _flags.Clear(); _end = 0f; _photo = _ending = false; _last = null; _boatK = 0f; _tool = SandTool.Shovel; _sun = 0f; _botN = 0; Mood(0f);
            float H(float x, float z) => Mathf.Abs(x) < SandPlay.HalfX - 0.5f && z > 0.5f && z < SandPlay.Depth - 0.4f ? -0.8f : Around(x, z) - (Mathf.Abs(x) < SandPlay.HalfX + 0.05f && z > -0.05f && z < SandPlay.Depth + 0.05f ? 0.035f : 0f);
            Color Paint(float x, float z, float y) { var n = Mathf.PerlinNoise(x * 0.5f + 3f, z * 0.5f); var c = Color.Lerp(Sand, Sand * 0.93f, n); c = Color.Lerp(c, new Color(0.72f, 0.60f, 0.42f), Mathf.InverseLerp(0.10f, 0.0f, y) * 0.75f); c = Color.Lerp(c, Color.Lerp(GrassDark, Grass, n), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.2f, y + n * 0.25f))); c.a = c.g > c.r ? 0f : 1f; return c; }
            Land("Beach", H, Paint, -30f, 30f, -17f, Nature.On ? 26f : 12f, 0.5f, 256, -3.6f);
            if (RealSea(Around, SandPlay.Tide, -45f, -17f, 90f) == null) Sea(-110f, 110f, SandPlay.Depth - 0.6f, 130f, 1.6f, (x, z) => (SandPlay.Tide - Around(x, z)) * 7f, 0.045f).localPosition = Vector3.up * SandPlay.Tide;
            BuildSand();
            for (var i = 0; i < 11; i++) { float x = (i % 2 == 0 ? -1f : 1f) * R(6.6f, 15f), z = R(-6f, 1.8f); if (i > 7) { x = R(-11f, 11f); z = R(-13f, -9f); } Model("palm", Set, new Vector3(x, Around(x, z) - 0.1f, z), R(0.95f, 1.35f), R(0f, 360f), true, Grass, 5f); }
            for (var i = 0; i < 9; i++) { var s = i % 2 == 0 ? -1f : 1f; float x = s * R(5.4f, 9.5f), z = R(1f, 6.4f); Rock(i % 3 == 0 ? RockKind.Slab : RockKind.Boulder, i % 5, new Vector3(x, Around(x, z) - 0.22f, z), R(0.4f, 1.1f), R(0f, 360f)); } Rock(RockKind.Spire, 2, new Vector3(-15f, -1.2f, 19f), 3.6f, 30f); Rock(RockKind.Boulder, 1, new Vector3(17f, -1.4f, 26f), 4.2f, 90f);
            var green = new List<Plant>(); for (var i = 0; i < 46; i++) { var s = i % 2 == 0 ? -1f : 1f; float x = s * R(6.2f, 17f), z = R(-9f, -1.5f); green.Add(new Plant { Kind = i % 4 == 0 ? PlantKind.Shrub : i % 4 == 1 ? PlantKind.Daisy : PlantKind.TallGrass, X = x, Z = z, Yaw = R(0f, 360f), Scale = R(0.6f, 1.1f), Tone = R(0f, 1f) }); } Plants(green, Around);
            Model("fn_boat_a", Set, new Vector3(9f, 0f, 24f), 1.3f, 60f, false, Theme.Hex("#F26B4E"), 1.4f).gameObject.AddComponent<SwimBob>(); for (var i = 0; i < 3; i++) Model("p_starfish", Set, new Vector3(R(-5.6f, -4.9f) * (i % 2 == 0 ? 1f : -1f), Around(5f, 2f + i) + 0.02f, 1.6f + i * 1.1f), 0.5f, i * 70f, false, Theme.Hex("#FF8A5C"), 0.3f);
            Clouds.Spawn(Set, new Vector3(0f, 22f, 30f), 105f, 11, -7f, 13f, 11f, 63, 10f, 170f); { var b = Shape("Umbrella", Set, Umbrella(), Mat(Color.white, 0.1f), new Vector3(-5.7f, Around(-5.7f, -0.6f), -0.6f)); b.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_BaseMap", Stripes()); b.localRotation = Quaternion.Euler(9f, 0f, 8f); b.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            _okti = Okti(Set, out _pet, "hat_straw"); _okti.localScale = Vector3.one * 0.82f; _oktiTo = new Vector3(-4.0f, 0f, 1.6f); _okti.localPosition = Ground(_oktiTo); if (_pet != null) RealAssets.Play(_pet, "idle", false);
            _boat = Shape("PaperBoat", Set, Paper(), Mat(Theme.Hex("#FFF8EA"), 0.1f), Vector3.down * 5f); Camera_(0f);
        }

        private Vector3 Ground(Vector3 p) { p.y = Mathf.Abs(p.x) < SandPlay.HalfX && p.z > 0f && p.z < SandPlay.Depth ? _play.Height(p.x, p.z) : Around(p.x, p.z); return p; }

        // ------------------------------------------------------------ kum ve su

        private void BuildSand()
        {
            const int W = SandPlay.W, D = SandPlay.D; var n = (W + 1) * (D + 1); _sv = new Vector3[n]; _wv = new Vector3[n]; var uv = new Vector2[n]; var tri = new int[W * D * 6]; var q = 0; for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++) uv[SandPlay.At(i, j)] = new Vector2(i / (float)W, j / (float)D);
            for (var j = 0; j < D; j++) for (var i = 0; i < W; i++) { int a = SandPlay.At(i, j), c = a + W + 1; tri[q++] = a; tri[q++] = c; tri[q++] = a + 1; tri[q++] = a + 1; tri[q++] = c; tri[q++] = c + 1; }
            _sand = Own(new Mesh { name = "sandbox" }); _sand.MarkDynamic(); _sand.vertices = _sv; _sand.uv = uv; _sand.triangles = tri; _water = Own(new Mesh { name = "canal" }); _water.MarkDynamic(); _water.vertices = _wv; _water.uv = uv; _water.triangles = tri; var bb = new Bounds(new Vector3(0f, 0f, SandPlay.Depth * 0.5f), new Vector3(10f, 3f, 7f)); _sand.bounds = bb; _water.bounds = bb;
            _tint = Own(new Texture2D(W + 1, D + 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }); _tp = new Color32[n]; _sandM = ShaderMat("Pofi/Ground", Sand); _sandM.SetTexture("_BaseMap", _tint); _sandM.SetFloat("_RockStrata", 0f); _sandM.SetFloat("_Kova", 1f); Shape("Sandbox", Set, _sand, _sandM, Vector3.zero).GetComponent<MeshRenderer>().receiveShadows = true;
            var w = ShaderMat("Pofi/Water", Theme.Hex("#37C6CF")); var t = Own(new Texture2D(1, 1)); t.SetPixel(0, 0, new Color(0.92f, 0f, 0f)); t.Apply(); w.SetTexture("_ShoreMap", t); w.SetFloat("_WaveAmp", 0.006f); w.SetFloat("_Clear", 0.5f); Shape("Canal", Set, _water, w, Vector3.zero); _play.Dirty = true; Refresh();
        }

        private void Refresh()
        {
            if (!_play.Dirty) return; _play.Dirty = false; const int W = SandPlay.W, D = SandPlay.D; var dry = (Color)Sand; var damp = new Color(0.70f, 0.57f, 0.39f); var inner = new Color(0.82f, 0.69f, 0.48f);
            for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++)
            {
                var k = SandPlay.At(i, j); float x = SandPlay.X(i), z = SandPlay.Z(j), h = _play.H[k], b = SandPlay.Base(x, z); _sv[k] = new Vector3(x, h, z); var f = _play.Fill[k]; var near = f; if (near < 1f) { if (i > 0) near = Mathf.Max(near, _play.Fill[k - 1]); if (i < W) near = Mathf.Max(near, _play.Fill[k + 1]); if (j > 0) near = Mathf.Max(near, _play.Fill[k - W - 1]); if (j < D) near = Mathf.Max(near, _play.Fill[k + W + 1]); }
                _wv[k] = new Vector3(x, near > 0.01f ? Mathf.Lerp(Mathf.Min(h, SandPlay.Tide) - 0.02f, SandPlay.Tide, near) : h - 0.12f, z); if (j == 0 || i == 0 || i == W) _wv[k].y = Mathf.Min(_wv[k].y, h - 0.05f);
                var n = Mathf.PerlinNoise(x * 2.1f, z * 2.1f); var c = Color.Lerp(dry, dry * 0.92f, n); c = Color.Lerp(c, inner, Mathf.Clamp01((b - h) * 7f)); c = Color.Lerp(c, damp, Mathf.Clamp01(Mathf.Max(near, Mathf.InverseLerp(0.10f, 0.0f, h)) * 0.9f)); c.a = 1f; _tp[k] = c;
            }
            _sand.vertices = _sv; _sand.RecalculateNormals(); _water.vertices = _wv; _water.RecalculateNormals(); _tint.SetPixels32(_tp); _tint.Apply(false);
        }

        // ------------------------------------------------------------ kalıplar ve süsler (kodla)

        private static Mesh Mold(int kind)
        {
            if (Molds[kind] != null) return Molds[kind]; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            void Lathe(Vector3 at, Vector2[] prof, int seg, System.Func<float, float> rad = null) { for (var i = 0; i < prof.Length - 1; i++) { var o = v.Count; for (var s = 0; s <= seg; s++) for (var e = 0; e < 2; e++) { var a = s * Mathf.PI * 2f / seg; var p = prof[i + e]; var r = p.x * (rad != null ? rad(a) : 1f); v.Add(at + new Vector3(Mathf.Cos(a) * r, p.y, Mathf.Sin(a) * r)); uv.Add(new Vector2(s / (float)seg * 2f, p.y * 2f)); } for (var s = 0; s < seg; s++) { var a = o + s * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); } } }
            void Box(Vector3 c, Vector3 h, float yaw) { var q = Quaternion.Euler(0f, yaw, 0f); foreach (var d in new[] { Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { var a = d == Vector3.up ? Vector3.right : Vector3.up; var b = Vector3.Cross(d, a); var o = v.Count; foreach (var s in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) { v.Add(c + q * Vector3.Scale(d + a * s.x + b * s.y, h)); uv.Add(s * 0.2f); } t.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2 }); } }
            void Crown(Vector3 at, float r, int n, float s) { for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2f / n; Box(at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), new Vector3(s * 0.55f, s * 0.75f, s), -a * Mathf.Rad2Deg); } }
            Vector2 P(float r, float y) => new Vector2(r, y);
            if (kind == 0) { Lathe(Vector3.zero, new[] { P(0.33f, -0.04f), P(0.31f, 0.10f), P(0.315f, 0.13f), P(0.26f, 0.44f), P(0.29f, 0.47f), P(0.29f, 0.54f), P(0.23f, 0.55f), P(0f, 0.55f) }, 24); Crown(Vector3.up * 0.58f, 0.255f, 7, 0.055f); }
            else if (kind == 1) { Box(new Vector3(0f, 0.17f, 0f), new Vector3(0.36f, 0.21f, 0.15f), 0f); foreach (var s in new[] { -1f, 1f }) { var at = new Vector3(s * 0.36f, 0f, 0f); Lathe(at, new[] { P(0.19f, -0.04f), P(0.17f, 0.12f), P(0.15f, 0.40f), P(0.17f, 0.43f), P(0.17f, 0.47f), P(0f, 0.47f) }, 18); Crown(at + Vector3.up * 0.49f, 0.145f, 5, 0.04f); } for (var i = -1; i <= 1; i++) Box(new Vector3(i * 0.13f, 0.41f, 0f), new Vector3(0.045f, 0.04f, 0.15f), 0f); }
            else if (kind == 2) Lathe(Vector3.zero, new[] { P(0.32f, -0.04f), P(0.30f, 0.14f), P(0.22f, 0.18f), P(0.20f, 0.42f), P(0.245f, 0.45f), P(0.245f, 0.50f), P(0.15f, 0.54f), P(0.14f, 0.66f), P(0.185f, 0.68f), P(0f, 1.0f) }, 24);
            else Lathe(Vector3.zero, new[] { P(0.36f, -0.04f), P(0.35f, 0.06f), P(0.29f, 0.26f), P(0.22f, 0.33f), P(0f, 0.36f) }, 40, a => 0.80f + 0.20f * Mathf.Cos(a * 5f));
            var m = new Mesh { name = "mold" + kind }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return Molds[kind] = m;
        }

        private Material SandCloth()
        {
            if (_clothM != null) return _clothM; const int n = 128; var t = Own(new Texture2D(n, n, TextureFormat.RGBA32, true)); for (var y = 0; y < n; y++) for (var x = 0; x < n; x++) { var g = Mathf.PerlinNoise(x * 0.55f, y * 0.55f) * 0.5f + Mathf.PerlinNoise(x * 0.09f + 5f, y * 0.12f) * 0.5f; var c = Color.Lerp(new Color(0.74f, 0.60f, 0.40f), new Color(0.95f, 0.83f, 0.60f), g); if (((x * 73 + y * 151) % 61) == 0) c = new Color(1f, 0.95f, 0.82f); c.a = 1f; t.SetPixel(x, y, c); } t.Apply(); _clothM = Mat(Color.white, 0.03f); _clothM.SetTexture("_BaseMap", t); return _clothM;
        }

        private Mesh _umb, _paper, _flag;
        private Mesh Umbrella()
        {
            if (_umb != null) return _umb; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int S = 40, N = 7; for (var j = 0; j <= N; j++) for (var i = 0; i <= S; i++) { var a = i * Mathf.PI * 2f / S; var k = j / (float)N; var r = 1.75f * Mathf.Sin(k * 1.25f) / Mathf.Sin(1.25f); v.Add(new Vector3(Mathf.Cos(a) * r, 2.55f - 0.62f * k * k - (j == N ? 0.05f * Mathf.Abs(Mathf.Sin(a * 4f)) : 0f), Mathf.Sin(a) * r)); uv.Add(new Vector2(i / (float)S, 0.1f + k * 0.8f)); }
            for (var j = 0; j < N; j++) for (var i = 0; i < S; i++) { int a = j * (S + 1) + i, c = a + S + 1; t.AddRange(new[] { a, a + 1, c, a + 1, c + 1, c }); } var o = v.Count; for (var i = 0; i <= 8; i++) { var a = i * Mathf.PI * 0.25f; v.Add(new Vector3(Mathf.Cos(a) * 0.05f, -0.3f, Mathf.Sin(a) * 0.05f)); v.Add(new Vector3(Mathf.Cos(a) * 0.05f, 2.7f, Mathf.Sin(a) * 0.05f)); uv.Add(new Vector2(0.03f, 0.98f)); uv.Add(new Vector2(0.03f, 0.98f)); } for (var i = 0; i < 8; i++) { var a = o + i * 2; t.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            _umb = Own(new Mesh { name = "umbrella" }); _umb.SetVertices(v); _umb.SetUVs(0, uv); _umb.SetTriangles(t, 0); return BothSides(_umb);
        }

        private Texture2D Stripes() { const int n = 128; var t = Own(new Texture2D(n, 16, TextureFormat.RGBA32, true)); for (var y = 0; y < 16; y++) for (var x = 0; x < n; x++) { var c = y > 14 ? Theme.Hex("#C99A62") : (x * 8 / n) % 2 == 0 ? Theme.Hex("#FF7F66") : Theme.Hex("#FFF6E2"); t.SetPixel(x, y, y < 3 ? c * 0.92f : c); } t.Apply(); return t; }

        private Mesh Paper()
        {
            if (_paper != null) return _paper; Vector3 a = new Vector3(-0.30f, 0.16f, 0f), b = new Vector3(0.30f, 0.16f, 0f), l = new Vector3(0f, 0.10f, 0.10f), r = new Vector3(0f, 0.10f, -0.10f), k0 = new Vector3(-0.16f, 0f, 0f), k1 = new Vector3(0.16f, 0f, 0f), p = new Vector3(0f, 0.30f, 0f), m0 = new Vector3(-0.13f, 0.08f, 0f), m1 = new Vector3(0.13f, 0.08f, 0f);
            var f = new[] { a, l, k0, l, k1, k0, l, b, k1, a, k0, r, r, k0, k1, r, k1, b, m0, p, l, l, p, m1, m0, r, p, r, m1, p }; var tri = new int[f.Length]; for (var i = 0; i < f.Length; i++) tri[i] = i; _paper = Own(new Mesh { name = "paperboat", vertices = f, uv = new Vector2[f.Length], triangles = tri }); return BothSides(_paper);
        }

        private Mesh Flag() { if (_flag == null) { _flag = Own(new Mesh { name = "flag", vertices = new[] { new Vector3(0f, 0.36f), new Vector3(0.30f, 0.27f), new Vector3(0f, 0.18f), new Vector3(-0.012f, 0f), new Vector3(-0.012f, 0.38f), new Vector3(0.012f, 0.38f), new Vector3(0.012f, 0f) }, uv = new Vector2[7], triangles = new[] { 0, 1, 2, 0, 2, 1, 3, 4, 5, 3, 5, 6, 3, 5, 4, 3, 6, 5 } }); _flag.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.back }; } return _flag; }

        private void Show(SandPart p)
        {
            var at = new Vector3(p.X, p.Y, p.Z); Transform t; var size = 1f;
            if (p.Tool == SandTool.Bucket) { t = Shape("Tower", Set, Mold(p.Kind), SandCloth(), at); var r = t.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; t.localRotation = Quaternion.Euler(0f, p.Kind == 1 ? R(-20f, 20f) : R(0f, 360f), 0f); Puff.Dust(Root3.position + at, 0.8f, true); }
            else if (p.Kind == 0) { t = Shape("Flag", Set, Flag(), FlagCloth(_flags.Count * 2 + 1), at); size = 1.25f; _flags.Add(t); }
            else { t = Model(p.Kind == 1 ? "p_starfish" : p.Kind == 2 ? "rf_coral_a" : p.Kind == 3 ? "p_flowers" : "p_coconut", Set, at - Vector3.up * 0.03f, p.Kind == 1 ? 0.42f : p.Kind == 2 ? 0.26f : p.Kind == 3 ? 0.40f : 0.32f, R(0f, 360f), true, Hue(p.Kind), 0.2f); Puff.Pop(Root3.position + at + Vector3.up * 0.2f, 0.2f, Color.white); }
            _shown.Add(t); StartCoroutine(Pop(t, size, p.Tool == SandTool.Bucket));
        }

        private System.Collections.IEnumerator Pop(Transform t, float size, bool sand) { for (var k = 0f; k < 1f; k += Time.deltaTime / 0.38f) { if (t == null) yield break; var e = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f); t.localScale = sand ? new Vector3(size * (1.12f - 0.12f * e), size * e, size * (1.12f - 0.12f * e)) : Vector3.one * size * e; yield return null; } if (t != null) t.localScale = Vector3.one * size; }

        // ------------------------------------------------------------ oyun

        protected override void BuildHud()
        {
            _tools.Clear(); var icons = new[] { "tool_shovel", "tool_bucket", "shell_starfish" }; for (var i = 0; i < 3; i++) { var k = (SandTool)i; var b = Candy.Round(Hud, Candy.White, icons[i], 132f, new Vector2(0f, 0.5f), new Vector2(112f, 150f - i * 150f), () => Pick(k)); _tools.Add(b); }
            _done = Candy.Round(Hud, Candy.Green, "ui_check", 128f, new Vector2(1f, 0f), new Vector2(-116f, 116f), Finish); _done.gameObject.SetActive(false); Pick(SandTool.Shovel, false);
            _undo = Candy.Round(Hud, Candy.White, "tool_undo", 100f, new Vector2(0f, 0.5f), new Vector2(112f, -290f), Undo); _undo.gameObject.SetActive(false);
            Say.Say(T("sand.idea." + (1 + DaySeed % 5)), 4f); _hand = Hand(() => (Anchor(new Vector3(1.6f, 0.1f, 4.6f)), Anchor(new Vector3(1.2f, 0.2f, 2.0f))));
        }

        private readonly Dictionary<Color, Material> _flagM = new Dictionary<Color, Material>();
        private Material FlagCloth(int i) { var c = Hue(i); if (!_flagM.TryGetValue(c, out var m) || m == null) _flagM[c] = m = Mat(c, 0.1f); return m; }

        private void Undo()
        {
            if (_ending || !Playing || _shown.Count == 0 || !_play.Undo()) return; var t = _shown[_shown.Count - 1]; _shown.RemoveAt(_shown.Count - 1);
            if (t != null) { _flags.Remove(t); Puff.Dust(t.position + Vector3.up * 0.1f, 0.6f, true); Destroy(t.gameObject); } while (_crabs.Count > _play.Guests) { var q = _crabs.Count - 1; if (_crabs[q] != null) { Puff.Dust(_crabs[q].position, 0.4f, true); Destroy(_crabs[q].gameObject); } _crabs.RemoveAt(q); _crabK.RemoveAt(q); } Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light();
            if (_done != null && !_play.CanFinish) _done.gameObject.SetActive(false);
        }

        private void Pick(SandTool t, bool say = true)
        {
            _tool = t; for (var i = 0; i < _tools.Count; i++) _tools[i].transform.localScale = Vector3.one * (i == (int)t ? 1.16f : 0.88f); for (var i = 0; i < _tools.Count; i++) { var g = _tools[i].GetComponent<CanvasGroup>(); if (g == null) g = _tools[i].gameObject.AddComponent<CanvasGroup>(); g.alpha = i == (int)t ? 1f : 0.78f; }
            if (!say) return; Audio.Sfx.Play(Audio.SfxKind.Tap); Say.Say(T("sand.tool." + (int)t), 2.2f); if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
        }

        protected override void Tick(float dt)
        {
            if (Playing && !_ending)
            {
                if (DebugAuto) Bot(dt);
                else if (Pointer(out var pos, out var began) && OnPlane(pos, 0.18f, out var at)) Touch(at, began); else _last = null;
                _ev.Clear(); _play.Step(dt, _ev); Handle();
            }
            else if (Playing) End(dt);
            Refresh(); Draw(dt); Camera_(1f - Mathf.Exp(-dt * 2.4f));
        }

        private void Touch(Vector3 at, bool began)
        {
            var p = new Vector2(at.x, at.z); _side = at.x < _okti.localPosition.x * 0.4f - 0.4f ? -1f : at.x > _okti.localPosition.x * 0.4f + 0.4f ? 1f : _side; _oktiTo = new Vector3(_side * 4.0f, 0f, Mathf.Clamp(at.z, 0.6f, 3.6f)); _ev.Clear();
            if (_tool == SandTool.Shovel) { var from = began || !_last.HasValue ? p : _last.Value; if (_play.Dig(from.x, from.y, p.x, p.y)) { if ((_digT -= Time.deltaTime) <= 0f) { _digT = 0.16f; Audio.Sfx.Step(false); Audio.Haptics.Light(); Puff.Dust(Root3.position + new Vector3(p.x, 0.25f, p.y), 0.35f, true); } if (_hand != null) { Destroy(_hand.gameObject); _hand = null; } } _last = p; }
            else if (began) { var n = _play.Parts.Count; if (_play.Put(_tool, p.x, p.y, _ev) && _play.Parts.Count > n) Show(_play.Parts[n]); Handle(); }
        }

        private void Handle()
        {
            foreach (var e in _ev) switch (e)
            {
                case SandEvent.Tower: Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Medium(); break;
                case SandEvent.Decor: Audio.Sfx.Play(Audio.SfxKind.Clink); break;
                case SandEvent.Taken: Audio.Sfx.Play(Audio.SfxKind.Tap); break;
                case SandEvent.Full: Say.Say(T("sand.full"), 2.4f); break;
                case SandEvent.Water: Audio.Sfx.Play(Audio.SfxKind.Sparkle); Say.Say(T("sand.water"), 2.6f); break;
                case SandEvent.Moat: Audio.Sfx.Play(Audio.SfxKind.Success); _boatK = 0.01f; Say.Say(T("sand.moat"), 2.8f); if (_pet != null) RealAssets.Play(_pet, "happy"); break;
                case SandEvent.Guest: Audio.Sfx.Play(Audio.SfxKind.Chime); var c = Model("p_crab", Set, new Vector3((_crabs.Count % 2 == 0 ? 1f : -1f) * 6.4f, 0.2f, 3.2f), _crabs.Count == 0 ? 0.95f : 0.72f, 180f, true, Theme.Hex("#FF6B4A"), 0.3f); _crabs.Add(c); _crabK.Add(0f); if (_crabs.Count == 1) Say.Say(T("sand.crab"), 2.6f); break;
            }
            if (_undo != null && !_ending && _undo.gameObject.activeSelf != _play.Parts.Count > 0) _undo.gameObject.SetActive(_play.Parts.Count > 0);
            if (_ev.Count > 0 && !_ending && _done != null && !_done.gameObject.activeSelf && _play.CanFinish) { _done.gameObject.SetActive(true); Bump.Play(_done.transform, 0.3f); }
        }

        private void Finish()
        {
            if (_ending || !Playing) return; _ending = true; _end = 0f; foreach (var b in _tools) if (b != null) b.gameObject.SetActive(false); if (_done != null) _done.gameObject.SetActive(false); if (_undo != null) _undo.gameObject.SetActive(false); if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); if (_pet != null) RealAssets.Play(_pet, "happy", false); Say.Say(T("sand.finale"), 3f); Earn(-1, 18); while (_crabs.Count < 2) { _ev.Clear(); _ev.Add(SandEvent.Guest); Handle(); }
        }

        private void End(float dt)
        {
            var was = _end; _end += dt; _sun = Mathf.MoveTowards(_sun, 1f, dt / 2.6f); Mood(Mathf.SmoothStep(0f, 1f, _sun)); if (was < 2.4f && _end >= 2.4f) Confetti.Burst(App.Overlay.transform, 44, 2.4f); if (!_photo && _end > 3.4f) { _photo = true; Photo(); }
            if (_end > 4.8f) Results(T("sand.done"), -1, new[] { ("decor_sandcastle", _play.Towers.ToString()) }, 18, T("sand.fact_title"), T("sand.fact." + (1 + Played % 4)), "shell_scallop");
        }

        private void Draw(float dt)
        {
            var t = Time.time; if (_ending) _oktiTo = new Vector3(_side * 3.6f, 0f, 1.2f); var p = _okti.localPosition; var d = _oktiTo - p; d.y = 0f; var go = d.magnitude; var move = go > 0.12f; if (move && Mathf.Abs(d.x) > 1f) d.z = p.z > 0.15f ? -3f : 0f;      // karşıya geçerken kalenin arkasından dolaşır
            if (move) { var stepv = d.normalized * Mathf.Min(go, dt * 3.4f); _okti.localPosition = Ground(p + stepv); _okti.localRotation = Quaternion.Slerp(_okti.localRotation, Quaternion.LookRotation(new Vector3(stepv.x, 0f, stepv.z)), 1f - Mathf.Exp(-dt * 10f)); if (_walk <= 0f && _pet != null) RealAssets.Play(_pet, "walk", false); _walk = 0.2f; }
            else { if (_walk > 0f && (_walk -= dt) <= 0f && _pet != null) RealAssets.Play(_pet, _ending ? "happy" : "idle", false); var look = _ending ? new Vector3(0f, 0f, -6f) - _okti.localPosition : new Vector3(0f, 0f, 2.4f) - _okti.localPosition; look.y = 0f; _okti.localRotation = Quaternion.Slerp(_okti.localRotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-dt * 5f)); }
            for (var i = 0; i < _crabs.Count; i++)      // yengeçler yan yan gelir, kulelere yerleşir
            {
                _crabK[i] = Mathf.MoveTowards(_crabK[i], 1f, dt * 0.32f); SandPart home = default; var own = SandPlay.CrabHome(i, _play.Towers); var n = 0; foreach (var q in _play.Parts) if (q.Tool == SandTool.Bucket && n++ == (own >= 0 ? own : i % Mathf.Max(1, _play.Towers))) home = q; var s = i % 2 == 0 ? 1f : -1f; var to = new Vector3(home.X, home.Y + SandPlay.Top(home.Kind) - (home.Kind == 2 ? 0.02f : 0.04f), home.Z); var from = Ground(new Vector3(s * 5.6f, 0f, 3.4f)); var foot = Ground(new Vector3(home.X + s * 0.55f, 0f, home.Z)); if (own < 0) to = foot; var k = _crabK[i]; var at = k < 0.8f ? Ground(Vector3.Lerp(from, foot, k / 0.8f)) : Vector3.Lerp(foot, to, (k - 0.8f) / 0.2f) + Vector3.up * 0.55f * Mathf.Sin((k - 0.8f) / 0.2f * Mathf.PI);
                if (k < 0.8f) at.y += 0.04f * Mathf.Abs(Mathf.Sin(t * 18f)); _crabs[i].localPosition = at; _crabs[i].localRotation = Quaternion.Euler(0f, 180f + 12f * Mathf.Sin(t * 2f + i), k >= 1f ? 6f * Mathf.Sin(t * 7f + i) * (_ending ? 1.6f : 0.6f) : 0f);
            }
            for (var i = 0; i < _flags.Count; i++) if (_flags[i] != null) _flags[i].localRotation = Quaternion.Euler(0f, 16f * Mathf.Sin(t * 3.2f + i), 3f * Mathf.Sin(t * 4.1f + i));
            if (_boatK > 0f) { _boatK += dt; if (_boatAt != Vector3.zero && !_play.Canal(_boatAt.x, _boatAt.z)) { _boatAt = Vector3.zero; _boatNext = 0f; _boatK = 0.01f; _boat.localPosition = Vector3.down * 5f; } var best = _boatAt;      // kanalı doldurulan tekne başka suya geçer, su yoksa görünmez
                if (_boatNext <= 0f) { _boatNext = 1.6f; for (var q = 0; q < 24; q++) { int i = Rnd.Next(4, SandPlay.W - 4), j = Rnd.Next(4, SandPlay.D - 6); if (_play.Canal(SandPlay.X(i), SandPlay.Z(j)) && (new Vector2(SandPlay.X(i), SandPlay.Z(j)) - new Vector2(_boatAt.x, _boatAt.z)).magnitude < (_boatAt == Vector3.zero ? 99f : 0.6f)) { best = new Vector3(SandPlay.X(i), 0f, SandPlay.Z(j)); break; } } _boatAt = best; } _boatNext -= dt; if (_boatAt != Vector3.zero) { var b = _boat.localPosition; var goal = new Vector3(_boatAt.x, SandPlay.Tide + 0.012f * Mathf.Sin(t * 2.4f), _boatAt.z); if (b.y < -2f) b = goal; var v = goal - b; b = Vector3.MoveTowards(b, goal, dt * 0.35f); b.y = goal.y; _boat.localPosition = b; if (v.magnitude > 0.05f) _boat.localRotation = Quaternion.Slerp(_boat.localRotation, Quaternion.Euler(0f, Mathf.Atan2(-v.z, v.x) * Mathf.Rad2Deg, 5f * Mathf.Sin(t * 2f)), 1f - Mathf.Exp(-dt * 2f)); } }
        }

        private Vector3 _boatAt; private float _boatNext, _camK;

        private void Camera_(float k)
        {
            var wide = Mathf.InverseLerp(1.9f, 1.33f, Aspect); var e = _ending ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_end / 2.8f)) : 0f; _camK = e; var eye = Vector3.Lerp(new Vector3(0f, 5.1f + wide * 1.8f, -4.4f - wide * 2.6f), new Vector3(1.6f, 1.75f, -3.6f - wide * 1.4f), e); var to = Vector3.Lerp(new Vector3(0f, -0.1f, 2.5f), new Vector3(-0.2f, 0.75f, 3f), e); Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = 46f;
        }

        private void Bot(float dt)
        {
            if ((_bot -= dt) > 0f) return; _bot = 0.35f; var n = _botN++; _ev.Clear(); if (n == 0) _play.Dig(1.7f, 5f, 1.7f, 0.9f); else if (n == 1) _play.Dig(1.7f, 0.9f, -1.7f, 0.9f); else if (n == 2) _play.Dig(-1.7f, 0.9f, -1.7f, 5f); else if (n < 12) { var a = (n - 3) * 0.7f; Drop(SandTool.Bucket, n == 3 ? 0f : Mathf.Cos(a) * 0.95f, n == 3 ? 2.3f : 2.3f + Mathf.Sin(a) * 0.85f); } else if (n < 22) { var q = _play.Parts[(n - 12) % _play.Towers]; Drop(SandTool.Decor, n % 2 == 0 ? q.X : R(-3f, 3f), n % 2 == 0 ? q.Z : R(0.5f, 3f)); } else if (n == 30) Finish();
        }

        private void Drop(SandTool tool, float x, float z) { var n = _play.Parts.Count; if (_play.Put(tool, x, z, _ev) && _play.Parts.Count > n) Show(_play.Parts[n]); Handle(); }

        public override string Debug(string arg)
        {
            if (arg == "finish") { Finish(); return "bitti"; } if (arg == "state") return "kule " + _play.Towers + " süs " + _play.Decors + " su " + _play.WetDug; return base.Debug(arg);
        }
    }
}
