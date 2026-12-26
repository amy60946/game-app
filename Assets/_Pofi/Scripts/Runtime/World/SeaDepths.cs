using System.Collections.Generic;
using Pofi.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Su altının derinliği (23 Aralık 2026): akıntıyla salınan uzun yosun ormanı ve Okti yaklaşınca dağılıp yeniden toplanan balık sürüsü. İkisi de tek ağ, köşe renkli
    /// (Pofi/Flora): yosunun salınımı gölgelendiricide, sürünün hareketi burada hesaplanır.
    /// </summary>
    public static class SeaDepths
    {
        /// <summary>Uzun yosun şeritleri: dipten yüzeye kıvrılarak çıkar, kenarı dalgalı, ucu açık yeşil. thin &lt; 1: ince, düz kenarlı çayır otu.</summary>
        public static Mesh Kelp(IList<Vector4> at, int seed, float thin = 1f, int seg = 9)
        {
            if (thin >= 1f && Nature.On) return Giant(at, seed);
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>(); Color lo = Theme.Hex("#123F3C").linear, mid = Theme.Hex("#2E8B5E").linear, hi = Theme.Hex("#A9D86A").linear;
            foreach (var p in at)
            {
                var yaw = F(0f, 6.283f); var bend = F(-0.9f, 0.9f); var wide = F(0.13f, 0.24f) * thin; var sway = 0.32f * Mathf.Sqrt(thin); var tone = F(0.75f, 1.15f); var s = v.Count;
                for (var i = 0; i <= seg; i++)
                {
                    var k = i / (float)seg; var a = yaw + k * bend * 2.2f; var w = wide * (thin < 1f ? 1f : 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(i * 1.7f + yaw))) * (1f - 0.85f * k * k * k); var m = new Vector3(p.x + Mathf.Sin(k * 2.6f + yaw) * sway * k, p.y + p.w * k, p.z + Mathf.Cos(k * 2.1f + yaw) * sway * k); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w; var col = (k < 0.5f ? Color.Lerp(lo, mid, k * 2f) : Color.Lerp(mid, hi, k * 2f - 1f)) * tone; col.a = 1f;
                    foreach (var e in new[] { -1f, 1f }) { v.Add(m + d * e); n.Add(new Vector3(-d.z * 1.5f, 1f, d.x * 1.5f).normalized); c.Add(e < 0f ? col * 0.86f : col); u.Add(new Vector2(0f, k * 0.9f)); } if (i > 0) { var q = s + i * 2; t.AddRange(new[] { q - 2, q, q - 1, q - 1, q, q + 1 }); }
                }
            }
            var mesh = new Mesh { name = "kelp_forest", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); var b = mesh.bounds; b.Expand(3f); mesh.bounds = b; return mesh;
        }

        // yaprağın boyunca yeri, yarı eni (gaz kesesi dipte şişer) ve kıvrımı
        private static readonly float[] LeafT = { 0f, 0.06f, 0.13f, 0.40f, 0.72f, 1f }, LeafW = { 0.10f, 0.30f, 0.16f, 1f, 0.78f, 0.04f };

        /// <summary>
        /// Dev yosun (25 Aralık 2026): yüzeye uzanan ince sap, iki yanında dalgalı kenarlı uzun yapraklar, her yaprağın dibinde gaz kesesi. Zeytinden altın sarısına, üstten gelen ışık içinden geçer.
        /// </summary>
        private static Mesh Giant(IList<Vector4> at, int seed)
        {
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
            Color lo = Theme.Hex("#4A4A1E").linear, mid = Theme.Hex("#9A8B2C").linear, hi = Theme.Hex("#D6B44A").linear, stem = Theme.Hex("#7C6A2A").linear; var gap = ViewCare.Level >= Logic.App.ViewQuality.Full ? 0.46f : 0.80f; const int S = 9;
            foreach (var p in at)
            {
                float yaw = F(0f, 6.283f), tone = F(0.78f, 1.16f), lean = F(0.25f, 0.65f); Vector3 Line(float k) => new Vector3(p.x + Mathf.Sin(k * 3.1f + yaw) * lean * k, p.y + p.w * k, p.z + Mathf.Cos(k * 2.4f + yaw * 1.7f) * lean * k); var s0 = v.Count;
                for (var i = 0; i <= S; i++)
                {
                    var k = i / (float)S; var m = Line(k); var w = Mathf.Lerp(0.030f, 0.012f, k); for (var e = 0; e < 3; e++) { var a = yaw + e * 2.094f; var d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a)); v.Add(m + d * w); n.Add(d.normalized); var q = stem * tone * (0.55f + 0.6f * k); q.a = 0.55f + 0.45f * k; c.Add(q); u.Add(new Vector2(0f, k * 0.9f)); }
                    if (i > 0) for (var e = 0; e < 3; e++) { int a = s0 + (i - 1) * 3 + e, b = s0 + (i - 1) * 3 + (e + 1) % 3; t.AddRange(new[] { a, a + 3, b, b, a + 3, b + 3 }); }
                }
                var count = Mathf.Clamp(Mathf.RoundToInt(p.w * 0.94f / gap), 3, 24); for (var i = 0; i < count; i++)
                {
                    var k = 0.06f + 0.94f * (i + F(-0.25f, 0.25f)) / count; k = Mathf.Clamp(k, 0.03f, 0.995f); var m = Line(k); var a = yaw + (i % 2) * Mathf.PI + i * 0.42f + F(-0.4f, 0.4f); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var side = new Vector3(-o.z, 0f, o.x); var len = F(0.62f, 0.95f) * Mathf.Lerp(0.75f, 1.1f, Mathf.Sin(k * 2.6f)); var wide = F(0.060f, 0.088f); var rise = F(0.25f, 0.75f) + 0.4f * k; var ph = F(0f, 6.283f); var s = v.Count; var tint = (k < 0.5f ? Color.Lerp(lo, mid, k * 2f) : Color.Lerp(mid, hi, k * 2f - 1f)) * (tone * F(0.88f, 1.12f));
                    for (var e = 0; e < LeafT.Length; e++)
                    {
                        var x = LeafT[e]; var at1 = m + o * (len * x * (1f - 0.18f * x)) + Vector3.up * (len * (rise * x - 0.75f * x * x)); var roll = Mathf.Sin(x * 7f + ph) * 0.55f; var d = (side * Mathf.Cos(roll) + Vector3.up * Mathf.Sin(roll)) * (LeafW[e] * wide); var nor = Vector3.Cross(o + Vector3.up * (rise - 1.5f * x), d).normalized; if (nor.y < 0f) nor = -nor;
                        var q = e == 1 ? Color.Lerp(tint, hi, 0.65f) : tint * (0.86f + 0.28f * x); q.a = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(k * 0.6f + x * 0.6f)); foreach (var g in new[] { -1f, 1f }) { v.Add(at1 + d * g + nor * (g * 0.012f * Mathf.Sin(x * 11f + ph))); n.Add((nor + side * (g * 0.45f)).normalized); c.Add(g < 0f ? q * 0.90f : q); u.Add(new Vector2(0f, Mathf.Min(1f, k * 0.9f + 0.10f * x))); } if (e > 0) { var z = s + e * 2; t.AddRange(new[] { z - 2, z, z - 1, z - 1, z, z + 1 }); }
                    }
                }
            }
            var mesh = new Mesh { name = "giant_kelp", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); var box = mesh.bounds; box.Expand(3f); mesh.bounds = box; return mesh;
        }
    }

    /// <summary>Balık sürüsü: ağır ağır döner; dalgıç yaklaşınca birden açılır, sonra yine toplanır.</summary>
    public sealed class FishSchool : MonoBehaviour
    {
        private const int N = 54, V = 17; private Mesh _m; private readonly Vector3[] _v = new Vector3[N * V], _n = new Vector3[N * V]; private readonly Vector3[] _p = new Vector3[N], _s = new Vector3[N], _o = new Vector3[N]; private float _t, _scare; public System.Func<Vector3> Diver; public System.Func<Vector3> Path; public bool Startled { get; private set; }

        public static FishSchool Create(Transform parent, Material mat, string back, string belly, int seed)
        {
            var go = new GameObject("fish_school"); go.transform.SetParent(parent, false); var f = go.AddComponent<FishSchool>(); f.Build(mat, Theme.Hex(back).linear, Theme.Hex(belly).linear, seed); return f;
        }

        private void Build(Material mat, Color back, Color belly, int seed)
        {
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var c = new Color[N * V]; var u = new Vector2[N * V]; int[] q = Net(); var t = new int[N * q.Length]; var silver = Color.Lerp(belly, Color.white, 0.25f);
            for (var i = 0; i < N; i++)
            {
                _o[i] = new Vector3(F(-1f, 1f), F(-1f, 1f), F(-1f, 1f)); _o[i] = Vector3.Scale(_o[i].normalized * Mathf.Pow(F(0f, 1f), 0.4f), new Vector3(2.6f, 0.9f, 1.7f)); var tone = 0.9f + 0.2f * ((i * 37) % 10) / 10f;
                for (var e = 0; e < V; e++) { var part = e == 0 || e > 12 ? -1 : (e - 1) % 4; var k = e == 0 ? Color.Lerp(back, belly, 0.35f) : part == 0 ? back * 0.62f : part == 2 ? belly : part > 0 ? Color.Lerp(back, silver, 0.45f) : e == 16 ? belly * 0.9f : back * 0.85f; k *= tone; k.a = 1f; c[i * V + e] = k; }
                for (var e = 0; e < q.Length; e++) t[i * q.Length + e] = i * V + q[e];
            }
            _m = new Mesh { name = "school" }; _m.MarkDynamic(); _m.vertices = _v; _m.normals = _n; _m.colors = c; _m.uv = u; _m.triangles = t; _m.bounds = new Bounds(Vector3.zero, Vector3.one * 400f); gameObject.AddComponent<MeshFilter>().sharedMesh = _m; var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static int[] Net()
        {
            var l = new List<int>(); for (var e = 0; e < 4; e++) { int a = 1 + e, b = 1 + (e + 1) % 4; l.AddRange(new[] { 0, a, b }); for (var h = 0; h < 2; h++) { int c = a + h * 4, d = b + h * 4; l.AddRange(new[] { c, c + 4, d, d, c + 4, d + 4 }); } }
            l.AddRange(new[] { 9, 13, 10, 10, 13, 11, 9, 13, 12, 9, 14, 10, 11, 14, 10, 1, 15, 5, 3, 16, 7 }); return l.ToArray();
        }

        private void OnDestroy() { if (_m != null) Destroy(_m); }

        private void Update()
        {
            if (Path == null) return; var dt = Mathf.Min(0.05f, Time.deltaTime); var first = _t == 0f; _t += dt; var c = Path(); var d = Diver != null ? Diver() : Vector3.one * 99f; var away = c - d; away.y *= 0.4f; var near = away.magnitude; if (near < 3.4f && _scare < 0.2f) { _scare = 1f; Startled = true; } _scare = Mathf.MoveTowards(_scare, 0f, dt * 0.30f); var open = 1f + 2.4f * Mathf.Sin(Mathf.Clamp01(_scare) * Mathf.PI * 0.5f);
            for (var i = 0; i < N; i++)
            {
                var a = _t * 0.75f + i * 0.02f; var o = _o[i]; var to = c + new Vector3(o.x * Mathf.Cos(a) - o.z * Mathf.Sin(a), o.y + 0.25f * Mathf.Sin(_t * 1.3f + i), o.x * Mathf.Sin(a) + o.z * Mathf.Cos(a)) * open; if (first) _p[i] = to; var gap = _p[i] - d; var g = gap.magnitude; if (g < 2f) to += gap / Mathf.Max(g, 0.1f) * (2f - g) * 2.5f;
                var want = Vector3.ClampMagnitude((to - _p[i]) * (1.6f + 3f * _scare), 6f); _s[i] = Vector3.Lerp(_s[i], want, 1f - Mathf.Exp(-dt * (3f + 5f * _scare))); _p[i] += _s[i] * dt; var f = _s[i].sqrMagnitude > 0.01f ? _s[i].normalized : Vector3.forward; f.y *= 0.5f; f.Normalize(); var r = Vector3.Cross(Vector3.up, f).normalized; if (r.sqrMagnitude < 0.5f) r = Vector3.right; var up = Vector3.Cross(f, r); var size = 0.15f + 0.05f * ((i * 53) % 10) / 10f; var wag = Mathf.Sin(_t * (9f + 8f * _scare) + i) * 0.35f; var z = i * V; var p = _p[i];
                Vector3 bend(float x, float y, float side) => p + f * (size * x) + up * (size * y) + r * (size * (side + wag * (x < 0.3f ? (0.3f - x) * (0.3f - x) * 0.55f : 0f)));
                _v[z] = bend(1.18f, -0.03f, 0f); _n[z] = f;
                for (var h = 0; h < 3; h++)
                {
                    float x = h == 0 ? 0.62f : h == 1 ? -0.10f : -0.92f, tall = h == 0 ? 0.33f : h == 1 ? 0.42f : 0.10f, w = h == 0 ? 0.17f : h == 1 ? 0.19f : 0.045f; var o4 = z + 1 + h * 4;
                    _v[o4] = bend(x, tall, 0f); _v[o4 + 1] = bend(x, 0.02f, w); _v[o4 + 2] = bend(x, -tall * 0.95f, 0f); _v[o4 + 3] = bend(x, 0.02f, -w); _n[o4] = up; _n[o4 + 1] = (r + up * 0.35f).normalized; _n[o4 + 2] = -up; _n[o4 + 3] = (up * 0.35f - r).normalized;
                }
                _v[z + 13] = bend(-1.52f, 0.42f, 0f); _v[z + 14] = bend(-1.48f, -0.40f, 0f); _v[z + 15] = bend(-0.16f, 0.66f, 0f); _v[z + 16] = bend(-0.34f, -0.56f, 0f); for (var h = 13; h < 17; h++) _n[z + h] = (up + r * 0.4f).normalized;
            }
            _m.vertices = _v; _m.normals = _n;
        }
    }
}
