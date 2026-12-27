using System;
using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Açık hava yer oyunlarının ortak tabanı (23 Aralık 2026: Bulut Basamakları, Halkalı Süzülüş, Rüzgâr Postası, Balina Şarkısı). Arazi, deniz, orman, kaya, çiçek,
    /// ışık halkası ve kanat izi adanın kendi gölgelendiricileriyle kurulur. Yıldız ve puan yok: oyun, o ânın fotoğrafıyla biter (<see cref="Memories"/>).
    /// </summary>
    public abstract class OutdoorGame : GameScreen3D
    {
        protected Transform Set;
        protected System.Random Rnd = new System.Random(5);
        private Texture2D _photo;
        private bool _hazeOn;
        private Material _trail;

        protected float R(float a, float b) => a + (float)Rnd.NextDouble() * (b - a);
        /// <summary>Her gün aynı, günden güne başka: yer, renk ve konuklar buradan çeşitlenir. Aynı gün ikinci oyun da başkadır.</summary>
        protected int DaySeed => (int)(DateTime.Now.Date - new DateTime(2026, 1, 1)).TotalDays * 31 + Played * 7 + Id.Length;
        protected static readonly string[] Rainbow = { "#FF6B6B", "#FFA94D", "#FFE066", "#69DB7C", "#4DABF7", "#B197FC" };
        protected static Color Hue(int i) => Theme.Hex(Rainbow[((i % 6) + 6) % 6]);

        /// <summary>Uzaklaştıkça havaya karışma (derinlik); ekran kapanınca kendiliğinden kapanır.</summary>
        protected void Haze(string hex, float power, float from, float half)
        {
            _hazeOn = true; var c = Theme.Hex(hex).linear; Shader.SetGlobalVector("_PofiHaze", new Vector4(c.r, c.g, c.b, power)); Shader.SetGlobalVector("_PofiHazeRange", new Vector4(from, 1f / half, 0f, 0f));
        }

        /// <summary>
        /// Adanın gerçek göğü, güneşi ve denizi (26 Aralık 2026): <paramref name="yaw"/> güneşin yönü (gök resmi onunla döner), <paramref name="gold"/> 0 gündüz … 1 altın saat.
        /// Gölge gökteki güneşe uysun diye gündüz eğim 42°'dir. Eski görünümde false döner, oyunun kendi ışığı kalır.
        /// </summary>
        protected bool RealSky(float yaw, float gold = 0f, float pitch = 42f, float power = 1.25f, float shade = 1f)
        {
            if (!Nature.On) Nature.Begin(App.Stage); if (!Nature.On) return false;
            Nature.Face(yaw, gold, shade); Lamp("Sun", pitch, yaw, Color.Lerp(Nature.SunColor, new Color(1f, 0.74f, 0.47f), gold), power); return true;
        }

        protected override void OnDisable()
        {
            if (_hazeOn) { _hazeOn = false; Shader.SetGlobalVector("_PofiHaze", Vector4.zero); }
            base.OnDisable();
        }

        // ------------------------------------------------------------ yer

        /// <summary>Yeni tur: eski dünya ve kaynakları gider, boş dünya kurulur.</summary>
        protected void NewSet(string name)
        {
            if (Set != null) { Set.gameObject.SetActive(false); Destroy(Set.gameObject); } FreeRun();
            Set = new GameObject(name).transform; Set.SetParent(Root3, false);
        }

        protected static readonly Color Grass = new Color(0.40f, 0.60f, 0.20f), GrassDark = new Color(0.27f, 0.45f, 0.16f), Sand = new Color(0.93f, 0.82f, 0.60f), Earth = new Color(0.60f, 0.46f, 0.31f), Snow = new Color(0.95f, 0.97f, 1f);

        /// <summary>Yükseklik işlevinden arazi: dik yüz katmanlı kaya, düzlük boyanan renk (alfa = kum).</summary>
        protected Transform Land(string name, Func<float, float, float> h, Func<float, float, float, Color> paint, float x0, float x1, float z0, float z1, float step, int tex = 256, float floor = -2.4f)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1; var v = new Vector3[nx * nz]; var uv = new Vector2[v.Length]; var tri = new List<int>((nx - 1) * (nz - 1) * 6);
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) { float u = i / (float)(nx - 1), w = j / (float)(nz - 1), x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, w); v[j * nx + i] = new Vector3(x, h(x, z), z); uv[j * nx + i] = new Vector2(u, w); }
            for (var j = 0; j < nz - 1; j++) for (var i = 0; i < nx - 1; i++) { int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1; if (v[a].y < floor && v[b].y < floor && v[c].y < floor && v[d].y < floor) continue; tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(b); tri.Add(c); tri.Add(d); }
            var m = Own(new Mesh { name = name }); if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32; m.vertices = v; m.uv = uv; m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var px = new Color32[tex * tex]; for (var j = 0; j < tex; j++) for (var i = 0; i < tex; i++) { float x = Mathf.Lerp(x0, x1, (i + 0.5f) / tex), z = Mathf.Lerp(z0, z1, (j + 0.5f) / tex); var c = paint(x, z, h(x, z)); if (Nature.On && c.g > c.r) c.a = 0f; px[j * tex + i] = c; }      // gerçek görünümde saydamlık kumun payıdır: yeşil yer çimendir
            var t = Own(new Texture2D(tex, tex, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }); t.SetPixels32(px); t.Apply(true, true);
            var mat = ShaderMat("Pofi/Ground", Grass); mat.SetTexture("_BaseMap", t); mat.SetFloat("_RockStrata", 1f); var s = Shape(name, Set != null ? Set : Root3, m, mat, Vector3.zero); s.GetComponent<MeshRenderer>().receiveShadows = true; return s;
        }

        /// <summary>
        /// Gerçek deniz: kıyıya yürüyen dalga, dantel köpük, ıslak kum. <paramref name="ground"/> zeminin yüksekliği (denizin altı da), <paramref name="level"/> suyun yüksekliği;
        /// kıyı haritası (<paramref name="x0"/>, <paramref name="z0"/>) köşesinden <paramref name="width"/> metre karedir, dışında son değer sürer. Eski görünümde null: <see cref="Sea"/> kurulur.
        /// </summary>
        protected Transform RealSea(Func<float, float, float> ground, float level, float x0, float z0, float width)
        {
            if (!Nature.On) return null; Nature.Shore(ground, x0, z0, width, level, Root3.position); _tmp.Clear(); var go = Nature.Sea(Set != null ? Set : Root3, 0f, _tmp); foreach (var o in _tmp) Own(o); _tmp.Clear(); return go != null ? go.transform : null;
        }

        /// <summary>Yüzenin yeri ve duruşu: gerçek denizde dalganın kendisi, eski görünümde <paramref name="old"/> yüksekliği. <paramref name="sway"/>: eğime uyma payı.</summary>
        protected Vector3 Float(Vector3 at, float old, float sway, out Quaternion tilt)
        {
            tilt = Quaternion.identity; if (!Nature.On) { at.y += old; return at; }
            at.y += Nature.Swell(Root3.position + at, out var g); tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-g.x * sway, 1f, -g.y * sway)); return at;
        }

        private readonly List<UnityEngine.Object> _tmp = new List<UnityEngine.Object>();

        /// <summary>Dalgalı deniz; kıyı köpüğü ve sığ turkuaz <paramref name="shore"/>'dan (kıyıya uzaklık, m; karada ≤ 0).</summary>
        protected Transform Sea(float x0, float x1, float z0, float z1, float step, Func<float, float, float> shore, float amp = 0.12f)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / step) + 1, nz = Mathf.CeilToInt((z1 - z0) / step) + 1; var v = new Vector3[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6]; var q = 0;
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) v[j * nx + i] = new Vector3(Mathf.Lerp(x0, x1, i / (float)(nx - 1)) + (i == 0 ? -420f : i == nx - 1 ? 420f : 0f), 0f, Mathf.Lerp(z0, z1, j / (float)(nz - 1)) + (j == nz - 1 ? 420f : 0f));      // kenar ufka uzanır: köşesi görünmez
            for (var j = 0; j < nz - 1; j++) for (var i = 0; i < nx - 1; i++) { int a = j * nx + i, c = a + nx; tri[q++] = a; tri[q++] = c; tri[q++] = a + 1; tri[q++] = a + 1; tri[q++] = c; tri[q++] = c + 1; }
            var m = Own(new Mesh { name = "sea", vertices = v }); if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32; m.triangles = tri; m.RecalculateNormals(); m.bounds = new Bounds(new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1 + 420f) * 0.5f), new Vector3(x1 - x0 + 840f, 3f, z1 - z0 + 420f));
            const int n = 192; var px = new Color32[n * n]; for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) { var d = shore != null ? shore(Mathf.Lerp(x0, x1, (i + 0.5f) / n), Mathf.Lerp(z0, z1, (j + 0.5f) / n)) : 99f; px[j * n + i] = new Color32((byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - d / 13f), 1.3f)), (byte)(255f * Mathf.Pow(Mathf.Clamp01(1f - d / 2.2f), 2f)), 0, 255); }
            var t = Own(new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }); t.SetPixels32(px); t.Apply(false, true);
            var mat = ShaderMat("Pofi/Water", Theme.Hex("#2E9FC4")); mat.SetTexture("_ShoreMap", t); var o = Root3.position; mat.SetVector("_ShoreRect", new Vector4(o.x + x0, o.z + z0, x1 - x0, z1 - z0)); mat.SetFloat("_WaveAmp", amp); return Shape("Sea", Set != null ? Set : Root3, m, mat, Vector3.zero);
        }

        // ------------------------------------------------------------ bitki, kaya, ışık

        protected Transform Tree(string asset, Vector3 at, float size, float yaw) { var t = TreeMeshes.Create(asset, Set, size, yaw); if (t != null) t.localPosition = at; return t; }

        protected void Forest(string asset, List<(Vector3 Pos, float Size, float Yaw)> at, bool low = true, bool shadow = false) { var m = TreeMeshes.Cluster(Set, asset, at, low, shadow); if (m != null) Own(m); }

        protected Transform Rock(RockKind kind, int variant, Vector3 at, float r, float yaw) { var t = NatureMeshes.Stone(Set, kind, variant, r, yaw); if (t == null) { t = new GameObject("rock").transform; t.SetParent(Set, false); } t.localPosition = at; return t; }

        /// <summary>Kayanın üstündeki ağaçlar: yalnız düze yakın yüzlere, kökü kayanın içinde (rastgele konan ağaç kayanın yanında havada kalıyordu).</summary>
        protected void TreesOn(RockKind kind, int variant, Vector3 at, float r, float yaw, string asset, int count, float min, float max, float above = 1.2f)
        {
            var d = NatureShape.Stone(kind, variant, 3); var q = Quaternion.Euler(0f, yaw, 0f); var ok = new List<Vector3>();
            for (var i = 0; i < d.Count; i++) if (d.N[i * 3 + 1] > 0.70f) { var p = at + q * new Vector3(d.V[i * 3], d.V[i * 3 + 1], d.V[i * 3 + 2]) * r; if (p.y > above) ok.Add(p); }
            var l = new List<(Vector3, float, float)>(); for (var i = 0; i < count * 4 && l.Count < count && ok.Count > 0; i++)
            {
                var p = ok[Rnd.Next(ok.Count)]; var near = false; foreach (var o in l) near |= (o.Item1 - p).sqrMagnitude < min * min * 0.10f; if (near) continue;
                var size = R(min, max); l.Add((p + Vector3.down * size * 0.05f, size, R(0f, 360f)));
            }
            if (l.Count > 0) Forest(asset, l);
        }

        /// <summary>Çiçek, eğrelti, uzun ot… tek ağda (adanın bitki kalıpları).</summary>
        protected Transform Plants(IEnumerable<Plant> list, Func<float, float, float> h, bool low = false)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>(); var slots = new Color[4]; var k = 0;
            foreach (var p in list)
            {
                var m = PlantMeshes.Get(p.Kind, k++ % PlantMeshes.Variants, low); PlantMeshes.Palette(p.Kind, p.Tone, slots); var q = Quaternion.Euler(0f, p.Yaw, 0f); var at = new Vector3(p.X, h(p.X, p.Z) - 0.02f, p.Z); var b = v.Count;
                for (var i = 0; i < m.V.Count; i++) { v.Add(at + q * m.V[i] * p.Scale); n.Add(q * m.N[i]); u.Add(m.U[i]); var s = slots[(int)m.S[i].x]; c.Add(new Color(s.r, s.g, s.b, m.S[i].y)); }
                foreach (var i in m.T) t.Add(b + i);
            }
            if (v.Count == 0) return null; var mesh = Own(new Mesh { name = "plants" }); if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            var mat = ShaderMat("Pofi/Flora", Grass); mat.SetVector("_Far", new Vector4(70f, 80f, 0f, 0f)); var r = Shape("Plants", Set, mesh, mat, Vector3.zero); r.GetComponent<MeshRenderer>().receiveShadows = true; return r;
        }

        private Mesh _unit;
        /// <summary>1 m yarıçaplı dik kare (halka ve lekeler için).</summary>
        protected Mesh Unit { get { if (_unit == null) { _unit = Own(new Mesh { name = "unit", vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } }); _unit.bounds = new Bounds(Vector3.zero, Vector3.one * 3.4f); } return _unit; } }

        protected sealed class LightRing { public Transform T; public Material M; public float Gone; public void Tint(float gone, float fade) { M.SetFloat("_Gone", gone); M.SetFloat("_Fade", fade); } }

        protected LightRing Ring(Vector3 at, float radius, Color c, float seed)
        {
            var m = ShaderMat("Pofi/Ring", c); m.SetColor("_Color", c); m.SetFloat("_Seed", seed); var t = Shape("Ring", Set, Unit, m, at); t.localScale = Vector3.one * (radius / 0.82f); return new LightRing { T = t, M = m };
        }

        /// <summary>Gökten süzülen ışık demetleri (Pofi/Shaft): dip noktası, boy, yarı en.</summary>
        protected Material Beams(IEnumerable<(Vector3 At, float Len, float Half)> list, Color c, float power, float kind = 0f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var k = new List<Vector3>(); var tri = new List<int>();
            foreach (var b in list) { var s = v.Count; var seed = R(0f, 1f); for (var i = 0; i < 4; i++) { v.Add(b.At); uv.Add(new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? 0f : 1f)); k.Add(new Vector3(b.Len, b.Half, seed)); } tri.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 }); }
            var m = Own(new Mesh { name = "beams" }); m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, k); m.SetTriangles(tri, 0); var bb = m.bounds; bb.Expand(40f); m.bounds = bb; var mat = ShaderMat("Pofi/Shaft", c); mat.SetColor("_Color", c); mat.SetFloat("_Power", power); mat.SetFloat("_Kind", kind); mat.SetFloat("_Dst", kind > 1.5f ? 10f : 1f); Shape("Beams", Set, m, mat, Vector3.zero); return mat;
        }

        /// <summary>Uçan şeyin ardında kalan yumuşak iz.</summary>
        protected TrailRenderer Trail(Transform parent, Vector3 at, float width, float time, Color c)
        {
            var go = new GameObject("Trail"); go.transform.SetParent(parent, false); go.transform.localPosition = at; var t = go.AddComponent<TrailRenderer>(); t.time = time; t.minVertexDistance = 0.12f; t.numCapVertices = 3; t.shadowCastingMode = ShadowCastingMode.Off; t.receiveShadows = false;
            t.widthCurve = new AnimationCurve(new Keyframe(0f, width), new Keyframe(1f, 0f)); if (_trail == null) _trail = ShaderMat("Pofi/Trail", Color.white); t.sharedMaterial = _trail; Paint(t, c); return t;
        }

        protected static void Paint(TrailRenderer t, Color c) { t.startColor = new Color(c.r, c.g, c.b, 0.85f); t.endColor = new Color(c.r, c.g, c.b, 0f); }

        // ------------------------------------------------------------ hatıra

        /// <summary>O ânın fotoğrafı (yalnız oyun dünyası; düğmeler yok). Sonuçta çerçeveyle açılır, Defter › Anılar'da kalır.</summary>
        protected void Photo()
        {
            if (_photo != null) { Destroy(_photo); _photo = null; }
            _photo = Memories.Take(Cam); if (_photo != null) { Memories.Keep(Id, _photo); Audio.Sfx.Play(Audio.SfxKind.Pop); }
        }

        protected override RectTransform Memory(RectTransform box) => _photo == null ? base.Memory(box) : Memories.Frame(box, _photo, new Vector2(0.5f, 0.825f), 310f, -3f);

        protected override void OnDestroy() { if (_photo != null) Destroy(_photo); base.OnDestroy(); }
    }
}
