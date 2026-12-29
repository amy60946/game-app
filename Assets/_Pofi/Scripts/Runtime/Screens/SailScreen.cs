using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Rüzgâr Postası (sahil, 23 Aralık 2026): Okti yelkenliyle üç adacığa mektup götürür. Rüzgâr yolları yelkeni şişirir, yunuslar eşlik eder, balina yanından geçer; her adalı
    /// mektubun karşılığında tekneye bir süs takar ve tekne limana süslenmiş döner. Kurallar: Pofi.Logic.Places.SailRun.
    /// </summary>
    public sealed class SailScreen : OutdoorGame
    {
        protected override string Id => "sail";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Sweep, Ui.Icon("ui_boat"), (Ui.Icon("ui_mail"), Color.white), (Ui.Icon("ui_mail"), Color.white), (Ui.Icon("ui_mail"), Color.white));
        protected override Vector3 Origin => new Vector3(-2400f, 0f, -900f);
        private static readonly string[] Who = { "kiskac", "tosbi", "pitir", "hisir", "mavi" };

        private SailRun _run; private readonly List<SailEvent> _ev = new List<SailEvent>(); private Transform _boat, _hull, _okti, _pet, _sailT, _whale, _guide; private Mesh _sail; private Vector3[] _sailV; private Text _count; private HandHint _hand; private TrailRenderer _wakeL, _wakeR;
        private readonly List<Transform> _hosts = new List<Transform>(), _dolphins = new List<Transform>(), _letters = new List<Transform>(); private readonly List<(TrailRenderer T, SailWind W, float Side, float Off)> _streaks = new List<(TrailRenderer, SailWind, float, float)>(); private readonly List<LightRing> _marks = new List<LightRing>();
        private float _perchY = 1.15f;      // Mavi'nin tüneği
        private float _vis, _belly, _end, _dolphinK, _whaleT = -1f, _letterT = 9f, _splash, _camYaw; private int _letterTo = -1, _shown = -1; private bool _photo, _moved; private Vector3 _cam, _letterFrom; private Mesh _hullMesh;

        protected override void BuildWorld()
        {
            App.Stage.SetSkyTones(Theme.Hex("#4AA9EF"), Theme.Hex("#90D0F7"), Theme.Hex("#E3F4FB"), Theme.Hex("#CFEAF6"), 0.9f, 1f); Ambient("#B4D4EA", "#A3BAC0", "#6F8F98");
            Lamp("Sun", 48f, 36f, new Color(1f, 0.95f, 0.85f), 1.3f); Lamp("Rim", 22f, 200f, new Color(0.7f, 0.92f, 1f), 0.4f); Haze("#C6E6F5", 0.62f, 40f, 90f); RealSky(75f);
        }

        private float Isle(SailStop s, float x, float z)
        {
            float dx = x - s.X, dz = z - s.Z, d = Mathf.Sqrt(dx * dx + dz * dz), a = Mathf.Atan2(dz, dx), r = s.R * (1f + 0.10f * Mathf.Sin(a * 3f + s.X) + 0.06f * Mathf.Sin(a * 5f + s.Z)); var k = 1f - d / r; return k > 0f ? 0.05f + 1.15f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.7f)) + 0.5f * k * Mathf.PerlinNoise(x * 0.5f, z * 0.5f) : k * 5.5f;
        }

        private float Home(float x, float z) { var edge = -1.5f + 1.2f * Mathf.Sin(x * 0.13f + 1f) - Mathf.Max(0f, 9f - Mathf.Abs(x)) * 0.12f; var d = edge - z; return d > 0f ? Mathf.Min(1.5f, d * 0.14f) + 0.35f * Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * Mathf.Clamp01(d * 0.2f) + Mathf.Max(0f, d - 11f) * 0.22f : d * 0.42f; }

        protected override void Restart()
        {
            NewSet("Sail"); Rnd = new System.Random(DaySeed); _run = new SailRun(Band, DaySeed); _hosts.Clear(); _dolphins.Clear(); _letters.Clear(); _streaks.Clear(); _marks.Clear(); _end = 0f; _photo = false; _moved = false; _dolphinK = 0f; _whaleT = -1f; _letterT = 9f; _letterTo = -1; _shown = -1; _camYaw = 0f;
            float Bed(float x, float z) { var h = Home(x, z); foreach (var s in _run.Stops) h = Mathf.Max(h, Isle(s, x, z)); for (var i = 0; i < _run.Rocks.Count; i++) { var q = _run.Rocks[i]; h = Mathf.Max(h, Mathf.Min(0.3f, (q.R * (i % 3 == 0 ? 0.55f : 0.95f) - Mathf.Sqrt((x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z))) * 4.5f)); } return Mathf.Max(h, -14f); }      // kayanın altında zemin ağı yok: dip hemen derinleşir, yoksa suyun içinden gök görünür
            if (RealSea(Bed, 0f, -120f, -40f, 240f) == null) Sea(-120f, 120f, -14f, 150f, 1.9f, (x, z) => { var d = -Home(x, z) / 0.42f; foreach (var s in _run.Stops) d = Mathf.Min(d, -Isle(s, x, z) / 5.5f * s.R); foreach (var q in _run.Rocks) d = Mathf.Min(d, Mathf.Sqrt((x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z)) - q.R); return d; }, 0.13f);
            Color Paint(float x, float z, float y) { var n = Mathf.PerlinNoise(x * 0.4f, z * 0.4f); var c = Color.Lerp(Sand, Color.Lerp(GrassDark, Grass, n), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.80f, 1.02f, y + (n - 0.5f) * 0.35f))); c.a = c.g > c.r ? 0f : 1f; return c; }
            Land("Home", Home, Paint, -60f, 60f, -34f, Nature.On ? 26f : 4f, 0.9f, 256, Nature.On ? -12f : -3.6f); for (var i = 0; i < 12; i++) { float x = R(-34f, 34f), z = R(-21f, -12f); if (Mathf.Abs(x) < 6f) continue; Model("palm", Set, new Vector3(x, Home(x, z) - 0.1f, z), R(1.0f, 1.45f), R(0f, 360f), true, Grass, 5f); }
            var pier = NatureMeshes.Put(Set, "pier", Own(NatureMeshes.ToMesh(NatureShape.LogBridge(8.4f, 2.4f), "sailpier"))); pier.transform.localPosition = new Vector3(-3.4f, 0.55f, 0.2f); pier.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); Model("p_lantern", Set, new Vector3(-4.9f, 0.6f, 3.6f), 1.7f, 0f, true, Theme.Hex("#C98A4B"), 0.6f);

            for (var i = 0; i < _run.Stops.Count; i++) Islet(_run.Stops[i], i, Paint);
            for (var i = 0; i < _run.Rocks.Count; i++) { var q = _run.Rocks[i]; Rock(i % 3 == 0 ? RockKind.Spire : RockKind.Boulder, i % 5, new Vector3(q.X, -0.75f, q.Z), q.R * 1.1f, i * 61f); if (i % 3 == 1) Model("p_starfish", Set, new Vector3(q.X, 0.35f, q.Z - q.R * 0.9f), 0.8f, 0f, false, Theme.Hex("#FF8A5C"), 0.3f); }
            Clouds.Spawn(Set, new Vector3(0f, 26f, 30f), 125f, 13, -8f, 14f, 11f, 13);
            // ufukta Pofi Adası'nın kardeş adacıkları
            for (var i = 0; i < 4; i++) { var a = (-55f + 37f * i) * Mathf.Deg2Rad; var p = new Vector3(Mathf.Sin(a) * 118f, -3f, Mathf.Cos(a) * 118f); Rock(RockKind.Boulder, i, p, 9f + i * 2f, i * 80f); TreesOn(RockKind.Boulder, i, p, 9f + i * 2f, i * 80f, i % 2 == 0 ? "t_pine0" : "t_round0", 14, 3.6f, 6.5f); }
            foreach (var w in _run.Winds) for (var i = 0; i < 4; i++) { var t = Trail(Set, Vector3.zero, 0.16f, 0.75f, new Color(0.95f, 1f, 1f)); _streaks.Add((t, w, (i - 1.5f) * 1.15f, i * 0.27f)); }

            BuildBoat(); _whale = Model("sf_whale", Set, new Vector3(0f, -20f, 0f), 3.4f, 0f, true, Theme.Hex("#4F7FC4"), 2f); for (var i = 0; i < 2; i++) _dolphins.Add(Model("sf_dolphin", Set, new Vector3(0f, -20f, 0f), 1.5f, 0f, false, Theme.Hex("#5B8FC9"), 1f));
            _guide = GainFx.Glow(Set, Theme.Hex("#FFE27A"), 1.0f, false); _guide.localScale = Vector3.one * 0.8f; _cam = new Vector3(_run.X, 0f, _run.Z); Draw(0f); PlaceCamera(1f);
        }

        private void Islet(SailStop s, int i, System.Func<float, float, float, Color> paint)
        {
            float H(float x, float z) => Isle(s, x, z); var r = s.R * (Nature.On ? 1.62f : 1.25f); Land("Islet", H, paint, s.X - r, s.X + r, s.Z - r, s.Z + r, 0.42f, 128, -3.6f);
            Vector3 On(float a, float d) { float x = s.X + Mathf.Sin(a) * d, z = s.Z + Mathf.Cos(a) * d; return new Vector3(x, H(x, z), z); }
            var to = Mathf.Atan2(-s.X, 5f - s.Z);      // limana bakan yan
            var host = new GameObject("Host").transform; host.SetParent(Set, false); var hp = On(to, s.R * 0.58f); host.localPosition = hp; host.localRotation = Quaternion.Euler(0f, to * Mathf.Rad2Deg, 0f); var m = Model("res_" + Who[s.Who], host, Vector3.zero, s.Who == 1 ? 1.5f : s.Who == 4 ? 0.95f : 1.05f, 0f, true, Color.white, 0.8f); if (s.Who == 4) Model("ad_perch", host, Vector3.zero, 1f, 0f); if (s.Who == 4) { _perchY = m.GetComponentInChildren<ResidentRig>() != null ? 1.03f : 1.15f; m.localPosition = Vector3.up * _perchY; } _hosts.Add(host);
            // posta direği + adaya özel düzen
            Model("p_lantern", Set, On(to + 0.75f, s.R * 0.66f) - Vector3.up * 0.05f, 1.5f, 0f, true, Theme.Hex("#C98A4B"), 0.6f); var ring = Ring(new Vector3(s.X, 0.12f, s.Z), s.R + SailRun.Reach * 0.55f, Hue(i * 2 + 1), i * 0.4f); ring.T.localRotation = Quaternion.Euler(90f, 0f, 0f); _marks.Add(ring);
            switch (s.Who)
            {
                case 0: Model("palm", Set, On(to + 2.7f, s.R * 0.35f), 1.0f, 30f); Model("p_crates", Set, On(to - 1.0f, s.R * 0.5f), 1.1f, 40f); Rock(RockKind.Boulder, 1, On(to + 2f, s.R * 0.6f) - Vector3.up * 0.3f, 0.9f, 20f); break;
                case 1: Tree("t_blossom", On(to + 3f, s.R * 0.25f), 4.8f, 60f); Rock(RockKind.Slab, 2, On(to - 1.6f, s.R * 0.55f) - Vector3.up * 0.2f, 0.9f, 80f); break;
                case 2: Tree("t_round1", On(to + 2.9f, s.R * 0.3f), 4.9f, 10f); Model("p_flowers", Set, On(to - 1.1f, s.R * 0.45f), 1f, 0f); break;
                case 3: Tree("t_birch", On(to + 2.6f, s.R * 0.35f), 5.4f, 0f); Tree("t_birch", On(to + 3.6f, s.R * 0.42f), 4.6f, 90f); Model("kr_shroom", Set, On(to - 1.2f, s.R * 0.45f), 1.4f, 0f); break;
                default: Tree("t_pine1", On(to + 2.8f, s.R * 0.35f), 5.6f, 0f); Rock(RockKind.Spire, 3, On(to + 1.9f, s.R * 0.5f) - Vector3.up * 0.4f, 1.0f, 0f); break;
            }
            var g = new List<Plant>(); for (var q = 0; q < 34; q++) { var a = R(0f, 6.28f); var d = s.R * Mathf.Sqrt(R(0f, 0.36f)); var p = On(a, d); if ((p - hp).magnitude < 0.9f) continue; g.Add(new Plant { Kind = (PlantKind)new[] { 1, 3, 4, 2, 7, 1 }[q % 6], X = p.x, Z = p.z, Yaw = R(0f, 360f), Scale = R(0.7f, 1.1f), Tone = R(0f, 1f) }); } Plants(g, H);
        }

        // ------------------------------------------------------------ tekne

        private const float DeckY = 0.24f;      // döşeme: dalganın en yüksek yerinin üstünde

        private void BuildBoat()
        {
            _boat = new GameObject("Boat").transform; _boat.SetParent(Set, false); _hull = new GameObject("Hull").transform; _hull.SetParent(_boat, false);
            const int N = 18, M = 9; var v = new List<Vector3>(); var uv = new List<Vector2>(); var outer = new List<int>(); var inner = new List<int>();
            Vector3 P(float u, float w, float shrink)      // u: kıçtan (-1) buruna (1), w: küpeşteden (0) omurgaya (1) ve öteki yana (2)
            {
                var beam = 0.92f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(0f, (u + 0.15f) / 1.15f), 2.4f)), 0.75f) * (u < -0.6f ? Mathf.Lerp(1f, 0.74f, (-u - 0.6f) / 0.4f) : 1f); var a = (w - 1f) * Mathf.PI * 0.5f; var sheer = 0.62f + 0.34f * Mathf.Pow(Mathf.Max(0f, u), 2.2f) + 0.10f * Mathf.Pow(Mathf.Max(0f, -u), 2f); var deep = 0.42f * (1f - 0.55f * Mathf.Pow(Mathf.Max(0f, u), 3f));
                var s = Mathf.Sin(a); var c = Mathf.Max(0f, Mathf.Cos(a)); return new Vector3(Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.72f) * (beam - shrink), Mathf.Lerp(sheer, -deep + shrink * 1.2f, Mathf.Pow(c, 0.85f)), u * 2.25f - (shrink > 0f && u > 0.9f ? 0.06f : 0f));
            }
            foreach (var sh in new[] { 0f, 0.07f }) for (var i = 0; i <= N; i++) for (var j = 0; j <= M; j++) { v.Add(P(-1f + 2f * i / N, 2f * j / M, sh)); uv.Add(new Vector2(i / (float)N * 3f, j / (float)M)); }
            var off = (N + 1) * (M + 1); for (var i = 0; i < N; i++) for (var j = 0; j < M; j++) { int a = i * (M + 1) + j, b = a + 1, c = a + M + 1, d = c + 1; outer.AddRange(new[] { a, b, c, b, d, c }); inner.AddRange(new[] { off + a, off + c, off + b, off + b, off + c, off + d }); }
            _hullMesh = Own(new Mesh { name = "hull" }); _hullMesh.SetVertices(v); _hullMesh.SetUVs(0, uv); _hullMesh.subMeshCount = 2; _hullMesh.SetTriangles(outer, 0); _hullMesh.SetTriangles(inner, 1); _hullMesh.RecalculateNormals(); _hullMesh.RecalculateBounds(); if (_hullMesh.normals[4].y > 0f) { outer.Reverse(); inner.Reverse(); _hullMesh.SetTriangles(outer, 0); _hullMesh.SetTriangles(inner, 1); _hullMesh.RecalculateNormals(); }
            // kıç aynası (kamera hep arkadan bakar) ve su hattının üstünde döşeme tahtaları
            var tv = new List<Vector3>(); var tu = new List<Vector2>(); var tt = new List<int>(); for (var j = 0; j <= M; j++) { tv.Add(P(-1f, 2f * j / M, 0f)); tu.Add(new Vector2(tv[j].x * 0.5f + 0.5f, 0.98f - (tv[0].y - tv[j].y) * 0.383f)); } for (var j = 1; j < M; j++) tt.AddRange(new[] { 0, j, j + 1, 0, j + 1, j }); var back = Own(new Mesh { name = "transom" }); back.SetVertices(tv); back.SetUVs(0, tu); back.SetTriangles(tt, 0); back.normals = Enumerable.Repeat(Vector3.back, tv.Count).ToArray(); back.RecalculateBounds();
            var fv = new List<Vector3>(); var fu = new List<Vector2>(); var ft = new List<int>(); for (var i = 0; i <= N; i++) { var u = -1f + 1.94f * i / N; var g = P(u, 0f, 0.07f); var b = P(u, 1f, 0.07f); var c = Mathf.Pow(Mathf.Clamp01((g.y - DeckY) / Mathf.Max(0.01f, g.y - b.y)), 1f / 0.85f); var half = Mathf.Abs(g.x) * Mathf.Pow(Mathf.Sqrt(Mathf.Max(0f, 1f - c * c)), 0.72f); foreach (var sd in new[] { -1f, 1f }) { fv.Add(new Vector3(sd * half, DeckY, g.z)); fu.Add(new Vector2(g.z * 0.6f, sd * half * 0.55f + 0.5f)); } if (i < N) { var q = i * 2; ft.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); } } var floor = Own(new Mesh { name = "deck" }); floor.SetVertices(fv); floor.SetUVs(0, fu); floor.SetTriangles(ft, 0); floor.normals = Enumerable.Repeat(Vector3.up, fv.Count).ToArray(); floor.RecalculateBounds();
            var paint = Mat(Color.white, 0.35f); paint.SetTexture("_BaseMap", Planks(Theme.Hex("#1F9AA8"), Theme.Hex("#F6EAD2"))); var wood = Mat(Color.white, 0.2f); wood.SetTexture("_BaseMap", Planks(Theme.Hex("#B9824E"), Theme.Hex("#B9824E"))); var hr = Shape("Shell", _hull, _hullMesh, paint, Vector3.zero).GetComponent<MeshRenderer>(); hr.sharedMaterials = new[] { paint, wood }; hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; hr.receiveShadows = true; Shape("Transom", _hull, back, paint, Vector3.zero); Shape("Deck", _hull, floor, wood, Vector3.zero).GetComponent<MeshRenderer>().receiveShadows = true;
            // küpeşte, oturak, direk, bumba, serenler: adanın ahşabıyla aynı gölgelendirici
            var d0 = new TreeMesh(); var rail = new List<P3>(); for (var i = 0; i <= N; i++) { var p = P(-1f + 2f * i / N, 0f, 0.02f); rail.Add(new P3(p.x, p.y + 0.02f, p.z)); } for (var i = N; i >= 0; i--) { var p = P(-1f + 2f * i / N, 2f, 0.02f); rail.Add(new P3(p.x, p.y + 0.02f, p.z)); }
            NatureShape.Pole(d0, rail, 0.055f, 0.055f, 7, true); NatureShape.Pole(d0, new List<P3> { new P3(0f, -0.2f, 0.55f), new P3(0.02f, 2.2f, 0.55f), new P3(0f, 4.35f, 0.50f) }, 0.085f, 0.05f, 9, false); NatureShape.Pole(d0, new List<P3> { new P3(0f, 1.42f, 0.50f), new P3(0f, 1.36f, -1.75f) }, 0.055f, 0.045f, 8, false);
            foreach (var z in new[] { -1.75f, 0.05f, 1.15f }) { var p = P(z / 2.25f, 0f, 0.06f); NatureShape.Pole(d0, new List<P3> { new P3(p.x, 0.46f, z), new P3(-p.x, 0.46f, z) }, 0.10f, 0.10f, 6, true); } NatureShape.Pole(d0, new List<P3> { new P3(0f, 4.2f, 0.5f), new P3(0f, 0.98f, 2.22f) }, 0.016f, 0.016f, 5, true);
            NatureMeshes.Put(_hull, "Wood", Own(NatureMeshes.ToMesh(d0, "boatwood")));
            _sailT = new GameObject("Sail").transform; _sailT.SetParent(_hull, false); _sailT.localPosition = new Vector3(0f, 0f, 0.50f); _sail = Own(new Mesh { name = "sail" }); _sail.MarkDynamic(); const int S = 12; _sailV = new Vector3[(S + 1) * (S + 1) * 2]; var su = new Vector2[_sailV.Length]; const int B = (S + 1) * (S + 1); var st = new List<int>(); for (var j = 0; j <= S; j++) for (var i = 0; i <= S; i++) su[j * (S + 1) + i] = su[B + j * (S + 1) + i] = new Vector2(i / (float)S, j / (float)S); for (var j = 0; j < S; j++) for (var i = 0; i < S; i++) { int a = j * (S + 1) + i, c = a + S + 1; st.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1, B + a, B + a + 1, B + c, B + a + 1, B + c + 1, B + c }); }
            Belly(0f); _sail.vertices = _sailV; _sail.uv = su; _sail.SetTriangles(st, 0); _sail.bounds = new Bounds(new Vector3(0f, 2.8f, -1f), Vector3.one * 5f); var cloth = Mat(Color.white, 0.05f); cloth.SetTexture("_BaseMap", Cloth()); var sr = Shape("Cloth", _sailT, _sail, cloth, Vector3.zero).GetComponent<MeshRenderer>(); sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _okti = Okti(_hull, out _pet, "set_captain", "set_captain_hat"); _okti.localPosition = new Vector3(0f, DeckY + 0.02f, -0.95f); _okti.localScale = Vector3.one * 0.92f; if (_pet != null) RealAssets.Play(_pet, "idle", false);
            _wakeL = Trail(_boat, new Vector3(-0.55f, 0.10f, -1.6f), 0.75f, 1.9f, Color.white); _wakeR = Trail(_boat, new Vector3(0.55f, 0.10f, -1.6f), 0.75f, 1.9f, Color.white);
            for (var i = 0; i < 3; i++) { var l = new GameObject("Letter").transform; l.SetParent(Set, false); var q = Shape("Paper", l, Unit, Letter(), Vector3.zero); q.localScale = new Vector3(0.34f, 0.24f, 1f); l.gameObject.SetActive(false); _letters.Add(l); }
        }

        private Texture2D _letterTex; private Material _letterMat;
        private Material Letter()
        {
            if (_letterMat != null) return _letterMat; const int w = 96, h = 64; var t = Own(new Texture2D(w, h, TextureFormat.RGBA32, false)); for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { float u = x / (float)w, v = y / (float)h; var c = new Color(1f, 0.98f, 0.92f); if (Mathf.Abs(v - (0.45f + Mathf.Abs(u - 0.5f) * 1.05f)) < 0.03f || u < 0.03f || u > 0.97f || v < 0.045f || v > 0.955f) c = new Color(0.78f, 0.68f, 0.55f); float hx = (u - 0.5f) * 7.5f, hy = (v - 0.46f) * 5.4f; if (hx * hx + Mathf.Pow(hy - Mathf.Sqrt(Mathf.Abs(hx)) * 0.62f, 2f) < 0.62f) c = new Color(0.93f, 0.33f, 0.36f); t.SetPixel(x, y, c); }
            t.Apply(); _letterTex = t; _letterMat = InkHeart.SpriteMat(_letterTex); Own(_letterMat); return _letterMat;
        }

        private Texture2D Planks(Color a, Color band)
        {
            // dokuz tahta: pahlı kenar, uzun lif, ek yerinde çivi, kenarlarda boyası aşınmış ahşap
            const int w = 256, h = 512, rows = 9; var px = new Color32[w * h]; var bare = Theme.Hex("#8F623A");
            for (var y = 0; y < h; y++)
            {
                var v = y / (float)h * rows; var row = Mathf.Floor(v); var f = v - row; var paint = row < 1f || row > 7f ? band : a; var tone = 0.93f + 0.12f * Mathf.PerlinNoise(row * 3.7f + 0.3f, 4.1f);
                var edge = Mathf.Min(f, 1f - f); var bevel = Mathf.Lerp(0.38f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(f / 0.07f))) * Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - f) / 0.10f))) * (1f + 0.07f * Mathf.Clamp01(1f - Mathf.Abs(f - 0.86f) / 0.06f));
                for (var x = 0; x < w; x++)
                {
                    var lif = Mathf.PerlinNoise(x * 0.022f + row * 7f, y * 0.11f); var ince = Mathf.PerlinNoise(x * 0.055f + row * 13f + 50f, y * 0.62f + 9f);
                    var worn = Mathf.Clamp01((Mathf.PerlinNoise(x * 0.045f + row * 5f, y * 0.10f + 30f) + 0.55f * ince + (edge < 0.16f ? 0.30f * (1f - edge / 0.16f) : 0f) - 1.02f) * 4f);
                    var c = Color.Lerp(paint, bare, worn * 0.75f) * (tone * (0.80f + 0.20f * lif + 0.12f * ince) * bevel);
                    var ek = Mathf.Repeat(x + row * 94f, w); if (ek < 2f) c *= 0.5f; else { var dx = Mathf.Min(Mathf.Abs(ek - 10f), Mathf.Abs(ek - (w - 8f))); var dy = Mathf.Min(Mathf.Abs(f - 0.28f), Mathf.Abs(f - 0.72f)) * h / rows; if (dx * dx + dy * dy < 6f) c *= 0.45f; }
                    c.a = 1f; px[y * w + x] = c;
                }
            }
            var t = Own(new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 }); t.SetPixels32(px); t.Apply(true, true); return t;
        }

        /// <summary>Yelken bezi: krem üstüne mercan şeritler, dikiş izleri ve ortada küçük güneş.</summary>
        private Texture2D Cloth()
        {
            const int n = 256; var t = Own(new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }); for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n; var s = Mathf.Repeat(v * 5f, 1f); var c = s < 0.34f ? Theme.Hex("#F26B4E") : Theme.Hex("#FBF1DC"); c *= 0.93f + 0.10f * Mathf.PerlinNoise(x * 0.09f, y * 0.3f); if (Mathf.Abs(Mathf.Repeat(v * 5f + 0.02f, 1f)) < 0.03f && x % 9 < 5) c *= 0.8f; float dx = (u - 0.62f) * 1.0f, dy = (v - 0.34f) * 1.25f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx); if (r < 0.105f + 0.028f * Mathf.Cos(a * 10f)) c = r < 0.085f ? Theme.Hex("#FFD257") : Theme.Hex("#F7A834"); c.a = 1f; t.SetPixel(x, y, c);
            } t.Apply(true, true); return t;
        }

        /// <summary>Yelkenin şişmesi: üçgen bez, direğe bağlı; karnı rüzgâr payıyla yana açılır, ucu dalgalanır.</summary>
        private void Belly(float side)
        {
            const int S = 12, B = (S + 1) * (S + 1); var t = Time.time; for (var j = 0; j <= S; j++) for (var i = 0; i <= S; i++) { float u = i / (float)S, v = j / (float)S; var y = Mathf.Lerp(1.50f, 4.18f, v); var len = Mathf.Lerp(2.18f, 0.05f, Mathf.Pow(v, 1.15f)); var bulge = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f)) * Mathf.Sin(Mathf.PI * (0.14f + 0.80f * v)); _sailV[j * (S + 1) + i] = _sailV[B + j * (S + 1) + i] = new Vector3(bulge * side * 0.95f + 0.05f * u * Mathf.Sin(t * 5f + v * 6f - u * 4f) * (1.2f - Mathf.Abs(side)), y + 0.03f * u, -u * len); }
        }

        protected override void BuildHud() { _count = Pill("res_mavi_post"); _shown = -1; Say.Say(T("sail.go"), 3.4f); _hand = Hand(() => (Anchor(_boat.localPosition + Vector3.up), Anchor(_boat.localPosition + new Vector3(4f, 0f, 9f)))); }

        protected override void Tick(float dt)
        {
            if (Playing && !_run.Done)
            {
                float? tx = null, tz = null; if (DebugAuto) { var b = _run.Bot(); tx = b.X; tz = b.Z; _moved = true; } else if (Pointer(out var pos, out _)) { if (OnPlane(pos, 0f, out var at)) { tx = at.x; tz = at.z; } else { var ray = Cam.ScreenPointToRay(pos); tx = _run.X + ray.direction.x * 40f; tz = _run.Z + ray.direction.z * 40f; } _moved = true; }
                if (_moved && _hand != null && _run.V > 2.5f) { Destroy(_hand.gameObject); _hand = null; }
                _ev.Clear(); _run.Step(dt, tx, tz, _ev); foreach (var e in _ev) On(e); if (_shown != _run.Delivered && _count != null) { _shown = _run.Delivered; _count.text = _shown + "/" + _run.Stops.Count; }
            }
            else if (Playing) End(dt);
            Draw(dt); PlaceCamera(1f - Mathf.Exp(-dt * 2.8f));
        }

        private void On(SailEvent e)
        {
            switch (e)
            {
                case SailEvent.Wind: Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light(); break;
                case SailEvent.Bump: Audio.Sfx.Play(Audio.SfxKind.Pop); Puff.Splash(Root3.position + _boat.localPosition + _boat.forward * 1.6f, 1f); break;
                case SailEvent.Delivered: if (_letterTo >= 0 && _letterT < 1f) { _letterT = 1f; Arrived(_letterTo); }      /* önceki mektup hâlâ havadaysa hemen iner, hediyesi kaybolmaz */ _letterTo = _run.LastStop; _letterT = 0f; _letterFrom = _boat.localPosition + Vector3.up * 1.6f; _letters[_letterTo].gameObject.SetActive(true); Audio.Sfx.Play(Audio.SfxKind.Whoosh); RealAssets.Play(_pet, "wave"); break;
                case SailEvent.Dolphins: _dolphinK = 0.01f; Say.Say(T("sail.dolphins"), 2.6f); Audio.Sfx.Play(Audio.SfxKind.Sparkle); break;
                case SailEvent.Whale: _whaleT = 0f; break;
                case SailEvent.Home: Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); Confetti.Burst(App.Overlay.transform, 50, 2.4f); RealAssets.Play(_pet, "happy", false); Say.Say(T("sail.home"), 3.4f); Earn(-1, 22); break;
            }
        }

        /// <summary>Mektup yerine varınca: adalı zıplar, teşekkür eder, tekneye kendi hediyesini takar.</summary>
        private void Arrived(int i)
        {
            var who = _run.Stops[i].Who; Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Light(); Say.Say(T("sail.thanks." + Who[who]), 3f); _letters[i].gameObject.SetActive(false); for (var q = 0; q < 6; q++) Puff.Pop(Root3.position + _hosts[i].localPosition + Vector3.up * 1.2f + Random.insideUnitSphere * 0.6f, 0.2f, Hue(q)); Transform g; var n = _run.Delivered - 1;
            if (n == 0) { for (var q = 0; q < 7; q++) { var k = q / 6f; var p = Vector3.Lerp(new Vector3(0f, 4.2f, 0.5f), new Vector3(0f, 1.0f, 2.2f), k) + Vector3.down * Mathf.Sin(k * Mathf.PI) * 0.22f; var f = Shape("Flag", _hull, Flag(), Mat(Hue(q), 0.1f), p); f.localRotation = Quaternion.Euler(0f, 90f, 0f); f.localScale = Vector3.zero; StartCoroutine(Pop(f, 0.26f, q * 0.07f)); } }
            else if (n == 1) { g = Model("p_flowers", _hull, new Vector3(0.30f, 0.28f, 0.95f), 0.5f, 0f, true, Theme.Hex("#FF8FB1"), 0.5f); StartCoroutine(Pop(g, 1f, 0f)); }
            else { g = Model("p_lantern", _hull, new Vector3(0f, 0.42f, 1.62f), 0.6f, 0f, true, Theme.Hex("#FFC857"), 0.5f); StartCoroutine(Pop(g, 1f, 0f)); var l = GainFx.Glow(g, Theme.Hex("#FFD27A"), 0.6f, false); l.localPosition = Vector3.up * 0.7f; l.localScale = Vector3.one * 1.3f; }
        }

        private Mesh _flag; private Mesh Flag() { if (_flag == null) { _flag = Own(new Mesh { name = "flag", vertices = new[] { new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f), new Vector3(0f, -1.1f) }, uv = new Vector2[3], triangles = new[] { 0, 1, 2, 0, 2, 1 } }); _flag.normals = new[] { Vector3.back, Vector3.back, Vector3.back }; } return _flag; }

        private System.Collections.IEnumerator Pop(Transform t, float size, float wait) { t.localScale = Vector3.zero; if (wait > 0f) yield return new WaitForSeconds(wait); for (var k = 0f; k < 1f; k += Time.deltaTime / 0.4f) { if (t == null) yield break; t.localScale = Vector3.one * size * (1f + 2.4f * Mathf.Pow(k - 1f, 3f) + 1.4f * Mathf.Pow(k - 1f, 2f)); yield return null; } if (t != null) t.localScale = Vector3.one * size; }

        private void End(float dt) { _end += dt; if (!_photo && _end > 3.2f) { _photo = true; Photo(); } if (_end > 4.6f) Results(T("sail.done"), -1, new[] { ("res_mavi_post", _run.Delivered.ToString()) }, 22, T("sail.fact_title"), T("sail.fact." + (1 + Played % 4)), "sea_whale"); }

        private void Wake(TrailRenderer w, Color foam) { w.startColor = foam; w.endColor = new Color(1f, 1f, 1f, 0f); w.emitting = _vis > 0.6f; }

        private void Draw(float dt)
        {
            var t = Time.time; var wave = Mathf.Sin(t * 0.9f + _run.Z * 0.3f) * 0.07f + Mathf.Sin(t * 1.3f + _run.X * 0.4f) * 0.05f; _boat.localPosition = Float(new Vector3(_run.X, 0.04f, _run.Z), wave, 0.7f, out var tilt); _boat.localRotation = tilt * Quaternion.Euler(0f, _run.Yaw, 0f); _vis = _run.Done ? Mathf.MoveTowards(_vis, 0f, dt * 3f) : _run.V; var fast = Mathf.Clamp01(_vis / (_run.Speed * 1.5f));
            _hull.localRotation = Quaternion.Slerp(_hull.localRotation, Quaternion.Euler(-fast * 5f + Mathf.Sin(t * 1.1f) * 1.8f, 0f, -_run.Turn * 13f + Mathf.Sin(t * 0.8f) * 2.2f + _run.Wind * 5f), 1f - Mathf.Exp(-dt * 4f));
            var want = (0.25f + 0.75f * _run.Wind) * (0.35f + 0.65f * fast) * (_run.Turn > 0.15f ? -1f : 1f); _belly = Mathf.Lerp(_belly, want, 1f - Mathf.Exp(-dt * 2.4f)); Belly(_belly); _sail.vertices = _sailV; _sail.RecalculateNormals(); _sailT.localRotation = Quaternion.Euler(0f, Mathf.Clamp(_belly * 7f, -1f, 1f) * (34f + 22f * Mathf.Abs(_belly)), 0f);
            var foam = new Color(1f, 1f, 1f, 0.2f + 0.6f * fast); Wake(_wakeL, foam); Wake(_wakeR, foam); if (_vis > 3f && (_splash -= dt) <= 0f) { _splash = Mathf.Lerp(0.5f, 0.16f, fast); Puff.Splash(Root3.position + _boat.localPosition + _boat.forward * 2.1f + _boat.right * R(-0.3f, 0.3f), 0.32f + 0.3f * _run.Wind); }
            foreach (var s in _streaks) { var k = Mathf.Repeat(t * 0.42f + s.Off, 1f); var a = s.W.Yaw * Mathf.Deg2Rad; var al = (k - 0.5f) * s.W.Length * 1.1f; var side = s.Side + Mathf.Sin(k * 8f + s.Off * 9f) * 0.35f; var p = new Vector3(s.W.X + Mathf.Sin(a) * al + Mathf.Cos(a) * side, 0.75f + 0.35f * Mathf.Sin(k * 5f + s.Side), s.W.Z + Mathf.Cos(a) * al - Mathf.Sin(a) * side); if ((s.T.transform.localPosition - p).sqrMagnitude > 16f) { s.T.transform.localPosition = p; s.T.Clear(); } else s.T.transform.localPosition = p; }
            for (var i = 0; i < _hosts.Count; i++) { var s = _run.Stops[i]; var near = Mathf.Clamp01(1.3f - Vector2.Distance(new Vector2(_run.X, _run.Z), new Vector2(s.X, s.Z)) / 26f); var hop = s.Done ? 1.6f : 1f; var h = _hosts[i].GetChild(0); var y0 = s.Who == 4 ? _perchY : 0f; h.localPosition = new Vector3(0f, y0 + Mathf.Abs(Mathf.Sin(t * 5f + i)) * 0.26f * near * hop, 0f); _marks[i].Gone = Mathf.MoveTowards(_marks[i].Gone, s.Done ? 1f : 0f, dt * 1.2f); _marks[i].Tint(_marks[i].Gone, 0.85f); }
            if (_letterTo >= 0 && _letterT < 1f) { _letterT = Mathf.Min(1f, _letterT + dt / 1.1f); var to = _hosts[_letterTo].localPosition + Vector3.up * 1.2f; var l = _letters[_letterTo]; l.localPosition = Vector3.Lerp(_letterFrom, to, _letterT) + Vector3.up * 2.6f * 4f * _letterT * (1f - _letterT); l.rotation = Cam.transform.rotation * Quaternion.Euler(0f, 0f, Mathf.Sin(_letterT * 12f) * 24f); if (_letterT >= 1f) Arrived(_letterTo); }
            if (_dolphinK > 0f) { _dolphinK = Mathf.MoveTowards(_dolphinK, 1f, dt * 0.5f); for (var i = 0; i < 2; i++) { var k = Mathf.Repeat(t * 0.5f + i * 0.5f, 1f); var hop = Mathf.Sin(k * Mathf.PI * 2f); var p = _boat.localPosition + _boat.localRotation * new Vector3((i == 0 ? -3.4f : 3.6f), 0f, 1.5f + (1f - _dolphinK) * -18f); p.y = hop * 1.3f * fast - 0.75f; _dolphins[i].localPosition = p; _dolphins[i].localRotation = Quaternion.Euler(-Mathf.Cos(k * Mathf.PI * 2f) * 38f * fast, _run.Yaw, 0f); } }
            if (_whaleT >= 0f)      // balina teknenin önünden geçer, sırtını gösterir, rengârenk fıskiye yapar
            {
                _whaleT += dt; var k = _whaleT / 9f; if (k < 1f) { if (_whaleT - dt < 2.2f && _whaleT >= 2.2f) { Say.Say(T("sail.whale"), 2.8f); Audio.Sfx.Note(0, true); } var f = _boat.localRotation; var p = _boat.localPosition + f * new Vector3(Mathf.Lerp(-15f, 15f, k), 0f, 11f); p.y = -3.4f + 3.2f * Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI); _whale.localPosition = Vector3.Lerp(_whale.localPosition.y < -15f ? p : _whale.localPosition, p, 1f - Mathf.Exp(-dt * 2f)); _whale.localRotation = Quaternion.Euler(Mathf.Cos(k * Mathf.PI) * -14f, _run.Yaw + 90f, 0f); if (k > 0.32f && k < 0.62f && Random.value < dt * 26f) Puff.Pop(Root3.position + _whale.localPosition + new Vector3(R(-0.5f, 0.5f), 2.6f + R(0f, 2.6f), R(-0.5f, 0.5f)), R(0.2f, 0.5f), Color.Lerp(Hue((int)(t * 9f)), Color.white, 0.45f)); } else { _whale.localPosition = Vector3.up * -20f; _whaleT = -1f; }
            }
            var goal = _run.Goal(); var dir = new Vector3(goal.X - _run.X, 0f, goal.Z - _run.Z); var dist = dir.magnitude; _guide.localPosition = _boat.localPosition + dir / Mathf.Max(0.1f, dist) * Mathf.Min(dist, 5.5f + 0.7f * Mathf.Sin(t * 3f)) + Vector3.up * 0.7f; _guide.localScale = Vector3.one * (_run.Done ? 0f : 0.7f + 0.15f * Mathf.Sin(t * 5f));
        }

        private void PlaceCamera(float k)
        {
            var wide = Mathf.InverseLerp(1.9f, 1.33f, Aspect); var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_end / 2.4f)); _cam = Vector3.Lerp(_cam, new Vector3(_run.X, 0f, _run.Z), k * 1.6f); _camYaw = Mathf.LerpAngle(_camYaw, _run.Yaw, k * 0.55f); var yaw = Mathf.LerpAngle(_camYaw, _run.Yaw + 152f, e); var rot = Quaternion.Euler(0f, yaw, 0f);
            var eye = _cam + rot * new Vector3(0f, 0f, -Mathf.Lerp(Mathf.Lerp(8.6f, 10.4f, wide), 7.4f, e)) + Vector3.up * Mathf.Lerp(4.4f, 2.3f, e); var to = _cam + rot * new Vector3(0f, 0f, Mathf.Lerp(4.5f, 0f, e)) + Vector3.up * Mathf.Lerp(1.5f, 1.9f, e); Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 50f + _run.Wind * 5f, k);
        }

        public override string Debug(string arg)
        {
            if (arg == "finish" || (arg != null && arg.StartsWith("at "))) { var want = arg == "finish" ? 9 : int.Parse(arg.Substring(3)); for (var i = 0; i < 9000 && !_run.Done && _run.Delivered < want; i++) { var b = _run.Bot(); _ev.Clear(); _run.Step(1f / 30f, b.X, b.Z, _ev); foreach (var e in _ev) { On(e); if (e == SailEvent.Delivered) { _letterT = 9f; Arrived(_run.LastStop); } } } _cam = new Vector3(_run.X, 0f, _run.Z); _camYaw = _run.Yaw; return "teslim " + _run.Delivered; }
            if (arg == "state") return "teslim " + _run.Delivered + " yer " + _run.X.ToString("0") + ";" + _run.Z.ToString("0"); return base.Debug(arg);
        }
    }
}
