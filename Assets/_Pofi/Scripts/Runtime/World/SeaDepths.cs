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
    }

    /// <summary>Balık sürüsü: ağır ağır döner; dalgıç yaklaşınca birden açılır, sonra yine toplanır.</summary>
    public sealed class FishSchool : MonoBehaviour
    {
        private const int N = 54, V = 8; private Mesh _m; private readonly Vector3[] _v = new Vector3[N * V], _n = new Vector3[N * V]; private readonly Vector3[] _p = new Vector3[N], _s = new Vector3[N], _o = new Vector3[N]; private float _t, _scare; public System.Func<Vector3> Diver; public System.Func<Vector3> Path; public bool Startled { get; private set; }

        public static FishSchool Create(Transform parent, Material mat, string back, string belly, int seed)
        {
            var go = new GameObject("fish_school"); go.transform.SetParent(parent, false); var f = go.AddComponent<FishSchool>(); f.Build(mat, Theme.Hex(back).linear, Theme.Hex(belly).linear, seed); return f;
        }

        private void Build(Material mat, Color back, Color belly, int seed)
        {
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var c = new Color[N * V]; var u = new Vector2[N * V]; var t = new int[N * 24]; int[] q = { 0, 1, 2, 0, 2, 3, 0, 4, 1, 0, 3, 4, 1, 4, 5, 3, 5, 4, 5, 6, 7, 5, 7, 6 };
            for (var i = 0; i < N; i++) { _o[i] = new Vector3(F(-1f, 1f), F(-1f, 1f), F(-1f, 1f)); _o[i] = Vector3.Scale(_o[i].normalized * Mathf.Pow(F(0f, 1f), 0.4f), new Vector3(2.6f, 0.9f, 1.7f)); for (var e = 0; e < V; e++) { var k = e == 1 || e == 6 ? back : e == 4 || e == 7 ? belly : Color.Lerp(back, belly, 0.45f); k.a = 1f; c[i * V + e] = k * (0.9f + 0.2f * ((i * 37) % 10) / 10f); } for (var e = 0; e < 24; e++) t[i * 24 + e] = i * V + q[e]; }
            _m = new Mesh { name = "school" }; _m.MarkDynamic(); _m.vertices = _v; _m.normals = _n; _m.colors = c; _m.uv = u; _m.triangles = t; _m.bounds = new Bounds(Vector3.zero, Vector3.one * 400f); gameObject.AddComponent<MeshFilter>().sharedMesh = _m; var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void OnDestroy() { if (_m != null) Destroy(_m); }

        private void Update()
        {
            if (Path == null) return; var dt = Mathf.Min(0.05f, Time.deltaTime); var first = _t == 0f; _t += dt; var c = Path(); var d = Diver != null ? Diver() : Vector3.one * 99f; var away = c - d; away.y *= 0.4f; var near = away.magnitude; if (near < 3.4f && _scare < 0.2f) { _scare = 1f; Startled = true; } _scare = Mathf.MoveTowards(_scare, 0f, dt * 0.30f); var open = 1f + 2.4f * Mathf.Sin(Mathf.Clamp01(_scare) * Mathf.PI * 0.5f);
            for (var i = 0; i < N; i++)
            {
                var a = _t * 0.75f + i * 0.02f; var o = _o[i]; var to = c + new Vector3(o.x * Mathf.Cos(a) - o.z * Mathf.Sin(a), o.y + 0.25f * Mathf.Sin(_t * 1.3f + i), o.x * Mathf.Sin(a) + o.z * Mathf.Cos(a)) * open; if (first) _p[i] = to; var gap = _p[i] - d; var g = gap.magnitude; if (g < 2f) to += gap / Mathf.Max(g, 0.1f) * (2f - g) * 2.5f;
                var want = Vector3.ClampMagnitude((to - _p[i]) * (1.6f + 3f * _scare), 6f); _s[i] = Vector3.Lerp(_s[i], want, 1f - Mathf.Exp(-dt * (3f + 5f * _scare))); _p[i] += _s[i] * dt; var f = _s[i].sqrMagnitude > 0.01f ? _s[i].normalized : Vector3.forward; f.y *= 0.5f; f.Normalize(); var r = Vector3.Cross(Vector3.up, f).normalized; if (r.sqrMagnitude < 0.5f) r = Vector3.right; var up = Vector3.Cross(f, r); var size = 0.15f + 0.05f * ((i * 53) % 10) / 10f; var wag = Mathf.Sin(_t * (9f + 8f * _scare) + i) * 0.35f; var z = i * V; var p = _p[i];
                _v[z] = p + f * size * 1.25f; _v[z + 1] = p + up * size * 0.62f; _v[z + 2] = p + r * size * 0.26f; _v[z + 3] = p - r * size * 0.26f; _v[z + 4] = p - up * size * 0.55f; var tail = p - f * size * 1.1f + r * wag * size * 0.5f; _v[z + 5] = tail; _v[z + 6] = tail - f * size * 0.62f + up * size * 0.5f + r * wag * size; _v[z + 7] = tail - f * size * 0.62f - up * size * 0.45f + r * wag * size;
                _n[z] = up; _n[z + 1] = up; _n[z + 2] = (r + up * 0.6f).normalized; _n[z + 3] = (up * 0.6f - r).normalized; _n[z + 4] = -up; _n[z + 5] = up; _n[z + 6] = up; _n[z + 7] = up;
            }
            _m.vertices = _v; _m.normals = _n;
        }
    }
}
