using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// El işi nesneler (23 Aralık 2026, kullanıcı: "eski tasarım diliyle kalan bütün detayları yeni tasarım diline taşı"): hasır çember, sepet,
    /// tekne, kemer, bayrak… Kodla örülür, hepsi Pofi/Craft malzemesini paylaşır (tek çizim). Uv metre cinsindendir: desen her boyda aynı
    /// incelikte kalır. Yüzey türü: <see cref="Paint"/> … <see cref="Shine"/>.
    /// </summary>
    internal sealed class Craft
    {
        public const float Paint = 0f, Wood = 0.2f, Weave = 0.4f, Cloth = 0.6f, Stone = 0.8f, Shine = 1f, Lime = 0.1f, Soil = 0.3f;

        private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>();
        private readonly List<Vector2> _u = new List<Vector2>(), _x = new List<Vector2>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<int> _t = new List<int>();
        private readonly Stack<Matrix4x4> _stack = new Stack<Matrix4x4>();
        private Matrix4x4 _m = Matrix4x4.identity;

        /// <summary>Sonraki parçaların rengi (ekranda görünen renk), türü, dip gölgesi ve kendi ışığı.</summary>
        public Color Tint = Color.white; public float Kind = Wood, Shade = 1f, Light;

        /// <summary>Desen sıklığı çarpanı (1 = metre başına varsayılan): küçük örgü sepette büyütülür.</summary>
        public float Fine = 1f;
        public Craft With(string hex, float kind, float shade = 1f, float light = 0f) { Tint = UI.Theme.Hex(hex); Kind = kind; Shade = shade; Light = light; return this; }
        public Craft With(Color c, float kind, float shade = 1f, float light = 0f) { Tint = c; Kind = kind; Shade = shade; Light = light; return this; }

        public Craft Push(Vector3 at, Quaternion q, Vector3 s) { _stack.Push(_m); _m *= Matrix4x4.TRS(at, q, s); return this; }
        public Craft Push(Vector3 at, Quaternion q) => Push(at, q, Vector3.one);
        public Craft Push(Vector3 at) => Push(at, Quaternion.identity, Vector3.one);
        public Craft Pop() { _m = _stack.Pop(); return this; }

        public int Add(Vector3 p, Vector3 n, Vector2 uv, float shade = 1f)
        {
            // Unity 1e-5'ten kısa vektörün normalized'ını sıfır verir: küçük bilye ve yaprakların yüzü simsiyah çıkıyordu (23 Aralık 2026). Boyu elle bölünür.
            var w = _m.MultiplyVector(n); var len = Mathf.Sqrt(w.x * w.x + w.y * w.y + w.z * w.z); _v.Add(_m.MultiplyPoint3x4(p)); _n.Add(len > 1e-18f ? new Vector3(w.x / len, w.y / len, w.z / len) : Vector3.up); _u.Add(uv * Fine); _x.Add(new Vector2(Shade * shade, Light));
            var c = Tint.linear; _c.Add(new Color(c.r, c.g, c.b, Kind)); return _v.Count - 1;
        }

        public void Tri(int a, int b, int c) { _t.Add(a); _t.Add(b); _t.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Izgara yüzey: <paramref name="f"/>(u, v) → yer; normal sonlu farktan. <paramref name="size"/>: dokunun metre ölçüsü.</summary>
        public Craft Sheet(int nu, int nv, Func<float, float, Vector3> f, Vector2 size, bool flip = false, Func<float, float, float> shade = null, Func<float, float, Color> tint = null)
        {
            var s = _v.Count; const float e = 0.004f; var keep = Tint;
            for (var j = 0; j <= nv; j++)
                for (var i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, w = j / (float)nv; var p = f(u, w);
                    float u0 = Mathf.Max(0f, u - e), u1 = Mathf.Min(1f, u + e), w0 = Mathf.Max(0f, w - e), w1 = Mathf.Min(1f, w + e);
                    var n = Vector3.Cross(f(u, w1) - f(u, w0), f(u1, w) - f(u0, w)); if (n.sqrMagnitude < 1e-14f) { float uu = Mathf.Clamp(u, 0.01f, 0.99f), ww = Mathf.Clamp(w, 0.02f, 0.98f); n = Vector3.Cross(f(uu, ww + e) - f(uu, ww - e), f(uu + e, ww) - f(uu - e, ww)); if (n.sqrMagnitude < 1e-16f) n = flip ? Vector3.down : Vector3.up; }   // uç nokta: yön komşusundan (28 Aralık 2026: havuzun ortası ters bakıp mavi leke oluyordu)
                    if (flip) n = -n;
                    if (tint != null) Tint = tint(u, w);
                    Add(p, n, new Vector2(u * size.x, w * size.y), shade != null ? shade(u, w) : 1f);
                }
            Tint = keep;
            for (var j = 0; j < nv; j++)
                for (var i = 0; i < nu; i++)
                {
                    int a = s + j * (nu + 1) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                    if (flip) { Tri(a, b, c); Tri(b, d, c); } else { Tri(a, c, b); Tri(b, c, d); }
                }
            return this;
        }

        /// <summary>Yol boyunca boru; <paramref name="closed"/>: halka.</summary>
        public Craft Tube(IList<Vector3> path, Func<float, float> radius, int sides, bool closed = false, bool caps = true)
        {
            var n = path.Count; if (n < 2) return this; var s = _v.Count; var len = 0f; var up = Vector3.up; int rows = closed ? n + 1 : n;
            for (var i = 0; i < rows; i++)
            {
                var k = i % n; Vector3 p = path[k], q = closed ? path[(k + 1) % n] - path[(k - 1 + n) % n] : path[Mathf.Min(n - 1, k + 1)] - path[Mathf.Max(0, k - 1)]; q = q.sqrMagnitude < 1e-12f ? Vector3.up : q.normalized;
                if (i == 0) up = Mathf.Abs(q.y) > 0.9f ? Vector3.right : Vector3.up; if (i > 0) len += (path[k] - path[(i - 1) % n]).magnitude;
                var side = Vector3.Cross(q, up); if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(q, Vector3.right + Vector3.forward * 0.3f); side.Normalize(); up = Vector3.Cross(side, q).normalized;
                var r = radius(i / (float)(rows - 1));
                for (var j = 0; j <= sides; j++) { var a = j * Mathf.PI * 2f / sides; var d = side * Mathf.Cos(a) + up * Mathf.Sin(a); Add(p + d * r, d, new Vector2(j / (float)sides * Mathf.PI * 2f * Mathf.Max(0.01f, r), len)); }
            }
            for (var i = 0; i < rows - 1; i++) for (var j = 0; j < sides; j++) { int a = s + i * (sides + 1) + j, b = a + 1, c = a + sides + 1, d = c + 1; Tri(a, b, c); Tri(b, d, c); }
            if (!closed && caps) { Cap(path[0], (path[0] - path[1]).normalized, radius(0f), sides); Cap(path[n - 1], (path[n - 1] - path[n - 2]).normalized, radius(1f), sides); }
            return this;
        }

        public Craft Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, bool caps = true) => Tube(new[] { a, Vector3.Lerp(a, b, 0.5f), b }, k => Mathf.Lerp(r0, r1, k), sides, false, caps);

        /// <summary>Düz kapak (yuvarlak yüz).</summary>
        public Craft Cap(Vector3 at, Vector3 n, float r, int sides)
        {
            if (r < 1e-4f) return this; var q = Quaternion.FromToRotation(Vector3.up, n); var c = Add(at, n, Vector2.zero); var s = _v.Count;
            for (var i = 0; i <= sides; i++) { var a = i * Mathf.PI * 2f / sides; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Add(at + q * d * r, n, new Vector2(d.x, d.z) * r, 0.92f); }
            for (var i = 0; i < sides; i++) Tri(c, s + i + 1, s + i); return this;
        }

        /// <summary>Halka: yarıçap <paramref name="r"/>, kalınlık <paramref name="w"/>, düzlemi XY.</summary>
        public Craft Ring(float r, float w, int seg, int sides, float from = 0f, float to = 360f)
        {
            var full = to - from >= 359.9f; var path = new List<Vector3>(); var n = full ? seg : seg + 1;
            for (var i = 0; i < n; i++) { var a = (from + (to - from) * i / seg) * Mathf.Deg2Rad; path.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); }
            return Tube(path, _ => w, sides, full);
        }

        /// <summary>Tornada dönmüş biçim: (yarıçap, yükseklik) noktaları aşağıdan yukarı. <paramref name="inside"/>: iç yüz.</summary>
        public Craft Lathe(IList<Vector2> prof, int seg, bool inside = false, Func<float, float, float> wobble = null, Func<float, float> shade = null)
        {
            var len = new float[prof.Count]; for (var i = 1; i < prof.Count; i++) len[i] = len[i - 1] + (prof[i] - prof[i - 1]).magnitude; var s = _v.Count; var mean = 0f; foreach (var p in prof) mean += p.x; mean = Mathf.Max(0.02f, mean / prof.Count);
            // yukarıdan aşağı yazılmış profil de dışa baksın: dönen biçimin işaretli hacmi eksiyse yön çevrilir
            var turn = 0f; for (var i = 1; i < prof.Count; i++) { var q = (prof[i].x + prof[i - 1].x) * 0.5f; turn += (prof[i].y - prof[i - 1].y) * q * q; } if (turn < 0f) inside = !inside;
            for (var i = 0; i < prof.Count; i++)
            {
                var t = (prof[Mathf.Min(prof.Count - 1, i + 1)] - prof[Mathf.Max(0, i - 1)]).normalized; var nr = new Vector2(t.y, -t.x);
                for (var j = 0; j <= seg; j++)
                {
                    var a = j * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var w = wobble != null ? wobble(a, prof[i].y) : 1f; var no = d * nr.x + Vector3.up * nr.y;
                    Add(d * prof[i].x * w + Vector3.up * prof[i].y, inside ? -no : no, new Vector2(a * mean, len[i]), shade != null ? shade(i / (float)(prof.Count - 1)) : 1f);
                }
            }
            for (var i = 0; i < prof.Count - 1; i++) for (var j = 0; j < seg; j++) { int a = s + i * (seg + 1) + j, b = a + 1, c = a + seg + 1, d = c + 1; if (inside) { Tri(a, b, c); Tri(b, d, c); } else { Tri(a, c, b); Tri(b, c, d); } }
            return this;
        }

        /// <summary>Kenarı pahlı kutu (merkezi yerinde). Damar uzun kenar boyunca akar.</summary>
        public Craft Box(Vector3 size, float bevel = 0.02f)
        {
            var h = size * 0.5f; bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f); var i = h - Vector3.one * bevel; var longest = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            for (var ax = 0; ax < 3; ax++)
                for (var sg = -1; sg <= 1; sg += 2)
                {
                    int u = (ax + 1) % 3, w = (ax + 2) % 3; var n = Vector3.zero; n[ax] = sg; var id = new int[4]; var k = 0;
                    for (var q = 0; q < 4; q++)
                    {
                        float a = q == 1 || q == 2 ? 1f : -1f, b = q >= 2 ? 1f : -1f; var p = Vector3.zero; p[ax] = sg * h[ax]; p[u] = a * i[u]; p[w] = b * i[w];
                        var uv = longest == u ? new Vector2(p[w] + sg * 0.7f + ax, p[u]) : new Vector2(p[u] + sg * 0.7f + ax, p[w]);
                        var soft = Vector3.zero; soft[u] = a; soft[w] = b; id[k++] = Add(p, n + soft * 0.18f, uv);
                    }
                    if (sg > 0) Quad(id[0], id[1], id[2], id[3]); else Quad(id[3], id[2], id[1], id[0]);
                }
            // pahlar: komşu yüzler arasında ince şerit
            for (var ax = 0; ax < 3; ax++)
            {
                int u = (ax + 1) % 3, w = (ax + 2) % 3;
                for (var su = -1; su <= 1; su += 2) for (var sw = -1; sw <= 1; sw += 2)
                {
                    var n = Vector3.zero; n[u] = su; n[w] = sw; Vector3 P(float e, bool onU) { var p = Vector3.zero; p[ax] = e * i[ax]; p[u] = su * (onU ? h[u] : i[u]); p[w] = sw * (onU ? i[w] : h[w]); return p; }
                    var a = Add(P(-1f, true), n, new Vector2(0f, -i[ax]), 1.08f); var b = Add(P(1f, true), n, new Vector2(0f, i[ax]), 1.08f); var c = Add(P(1f, false), n, new Vector2(bevel, i[ax]), 1.08f); var d = Add(P(-1f, false), n, new Vector2(bevel, -i[ax]), 1.08f);
                    if (su * sw > 0) Quad(a, b, c, d); else Quad(d, c, b, a);
                }
            }
            // köşe üçgenleri: pahların buluştuğu yerde delik kalmasın (26 Aralık 2026)
            for (var q = 0; q < 8; q++)
            {
                var s = new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f); var o = new int[3];
                for (var ax = 0; ax < 3; ax++) { var p = Vector3.zero; for (var k = 0; k < 3; k++) p[k] = s[k] * (k == ax ? h[k] : i[k]); o[ax] = Add(p, s, new Vector2(p.x, p.y), 1.08f); }
                Tri(o[0], o[1], o[2]);
            }
            return this;
        }

        /// <summary>Yumuşak top / elipsoit; <paramref name="bump"/> yüzeyi girintili yapar (yön → kat).</summary>
        public Craft Ball(Vector3 r, int seg, int rows, Func<Vector3, float> bump = null)
        {
            Vector3 P(float u, float w) { float a = u * Mathf.PI * 2f, b = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, w); var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)); return Vector3.Scale(d, r) * (bump != null ? bump(d) : 1f); }
            var s = _v.Count; const float e = 0.004f;
            for (var j = 0; j <= rows; j++) for (var i = 0; i <= seg; i++)
            {
                float u = i / (float)seg, w = Mathf.Clamp(j / (float)rows, 0.002f, 0.998f); var p = P(u, w); var n = Vector3.Cross(P(u, Mathf.Min(1f, w + e)) - P(u, w - e < 0f ? 0f : w - e), P(u + e, w) - P(u - e, w)); if (n.sqrMagnitude < 1e-14f) n = p; if (Vector3.Dot(n, p) < 0f) n = -n;
                Add(p, n, new Vector2(u * Mathf.PI * 2f * r.x, w * Mathf.PI * r.y));
            }
            for (var j = 0; j < rows; j++) for (var i = 0; i < seg; i++) { int a = s + j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1; Tri(a, c, b); Tri(b, c, d); }
            return this;
        }

        /// <summary>Sivri uçlu yaprak (yaprağı olan ağ kendiliğinden iki yüzlü malzeme alır): dipten uca kıvrık, ortası çökük.</summary>
        public Craft Leaf(Vector3 root, Vector3 dir, Vector3 up, float len, float width, float bend, int seg = 5)
        {
            Thin = true; dir.Normalize(); var side = Vector3.Cross(up, dir).normalized; up = Vector3.Cross(dir, side);
            Vector3 P(float u, float w) { var hw = width * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(w), 0.75f) * Mathf.PI) * 0.5f; var x = u * 2f - 1f; return root + dir * (len * w * (1f - 0.25f * Mathf.Abs(bend) * w)) + side * (x * hw) + up * (Mathf.Abs(x) * hw * 0.35f - bend * len * w * w * 0.6f); }
            return Sheet(2, seg, P, new Vector2(width, len), false, (u, w) => (u > 0.4f && u < 0.6f ? 0.72f : 1f) * Mathf.Lerp(0.7f, 1.05f, w));
        }

        public Mesh Mesh(string name, bool keep = false)
        {
            // üçgen yönü normale uysun: aynalı ölçek ve ters sarılan parçalar tek yüzlü malzemede kaybolmasın
            for (var i = 0; i < _t.Count; i += 3)
            {
                int a = _t[i], b = _t[i + 1], c = _t[i + 2]; if (Vector3.Dot(Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]), _n[a] + _n[b] + _n[c]) < 0f) { _t[i + 1] = c; _t[i + 2] = b; }
            }
            var m = new Mesh { name = name }; if (_v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _u); m.SetUVs(1, _x); m.SetColors(_c); m.SetTriangles(_t, 0); m.RecalculateBounds(); if (!keep) m.UploadMeshData(true); return m;
        }

        // ------------------------------------------------------------ ortak ağ ve malzeme

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static readonly HashSet<string> ThinOnes = new HashSet<string>();
        private static Material _solid, _cloth, _thin;

        /// <summary>Bu ağda arkası da görünen ince yüzey var (yaprak, kabuk kenarı): <see cref="Put"/> iki yüzlü malzeme seçer.</summary>
        public bool Thin;

        /// <summary>Tek yüzlü katı malzeme; <see cref="Sail"/> iki yüzlü ve rüzgârda dalgalanır.</summary>
        public static Material Solid => _solid != null ? _solid : _solid = Make(2f, 0f);
        public static Material TwoSided => _thin != null ? _thin : _thin = Make(0f, 0f);
        public static Material Sail => _cloth != null ? _cloth : _cloth = Make(0f, 1f);

        public static Material Make(float cull, float sway)
        {
            var sh = Shader.Find("Pofi/Craft"); if (sh == null) sh = Shader.Find("Pofi/Toon"); if (sh == null) return null;
            NoiseMap.Ensure(); var m = new Material(sh) { name = "craft" }; m.SetFloat("_Cull", cull); m.SetFloat("_Sway", sway); return m;
        }

        /// <summary>Biçim bir kez örülür (<paramref name="key"/>), sonraki kullanımlar aynı ağı paylaşır.</summary>
        public static Transform Put(Transform parent, string key, Action<Craft> make, Material mat = null, bool shadow = true)
        {
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null) { var c = new Craft(); make(c); Meshes[key] = mesh = c.Mesh(key); if (c.Thin) ThinOnes.Add(key); }
            var go = new GameObject(key); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat != null ? mat : ThinOnes.Contains(key) ? TwoSided : Solid; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true; return go.transform;
        }
    }
}
