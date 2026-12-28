using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Hikâye filminin efektleri (23 Aralık 2026): projede parçacık modülü yok, her saçılan şey küçük bir ağdır (en çok 26 parça).
    /// Hepsi sahnenin kökü altında durur; sahne kapanınca kökle birlikte gider.
    /// </summary>
    internal sealed class FilmFx : MonoBehaviour
    {
        public System.Func<float, float, float> Ground;
        private static Mesh _ball, _leaf, _drop, _cone, _petal, _paper, _tuft;
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        private static Material Mat(string hex, float smooth = 0.15f)
        {
            var key = hex + smooth; if (Mats.TryGetValue(key, out var m) && m != null) return m;
            m = PetModels.NewMaterial(UI.Theme.Hex(hex), smooth); m.name = "Film" + key; return Mats[key] = m;
        }

        private static Mesh Ball => _ball != null ? _ball : _ball = Sphere(12, 8, Vector3.one * 0.5f);
        /// <summary>Küçük bulut öbeği: iç içe birkaç yumak (tek tek top gibi durmasın).</summary>
        private static Mesh Tuft
        {
            get
            {
                if (_tuft != null) return _tuft;
                var at = new[] { new Vector4(0f, 0f, 0f, 0.8f), new Vector4(0.38f, -0.06f, 0.06f, 0.56f), new Vector4(-0.36f, -0.05f, -0.05f, 0.6f), new Vector4(0.12f, 0.26f, -0.04f, 0.5f), new Vector4(-0.08f, -0.02f, 0.32f, 0.5f), new Vector4(0.06f, -0.04f, -0.32f, 0.5f) };
                var c = new CombineInstance[at.Length]; for (var i = 0; i < at.Length; i++) { c[i].mesh = Ball; c[i].transform = Matrix4x4.TRS(at[i], Quaternion.identity, Vector3.one * at[i].w); }
                _tuft = new Mesh { name = "film_tuft" }; _tuft.CombineMeshes(c, true, true); return _tuft;
            }
        }
        private static Mesh Drop => _drop != null ? _drop : _drop = Sphere(8, 6, new Vector3(0.12f, 0.5f, 0.12f));
        private static Mesh Leaf => _leaf != null ? _leaf : _leaf = Blade("film_leaf", 0.21f, 0.5f, 0.16f, 0.30f, u => u < 0.12f ? 0.10f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow((u - 0.12f) / 0.88f, 0.72f))), 0.85f) + 0.02f);
        private static Mesh Petal => _petal != null ? _petal : _petal = Blade("film_petal", 0.27f, 0.38f, 0.22f, -0.35f, u => Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(u * 0.94f + 0.03f, 0f, 1f)), 0.55f) * (0.72f + 0.28f * u));
        private static Mesh Paper => _paper != null ? _paper : _paper = Blade("film_paper", 0.24f, 0.34f, 0.20f, 0.04f, u => 1f);

        /// <summary>İki yüzlü ince parça (yaprak, taç yaprağı, kâğıt; 28 Aralık 2026: düz yassı yuvarlak kameranın önünden geçerken köşeli pul gibi görünüyordu).
        /// Boy z ekseninde ±<paramref name="len"/>, en ±<paramref name="wide"/> × profil; <paramref name="curl"/> boyuna kıvrım, <paramref name="crease"/> orta damardan yukarı kırım.</summary>
        private static Mesh Blade(string name, float wide, float len, float curl, float crease, System.Func<float, float> profile)
        {
            const int L = 12, W = 6; var v = new List<Vector3>(); var t = new List<int>();
            for (var face = 0; face < 2; face++)
                for (var i = 0; i <= L; i++) for (var j = 0; j <= W; j++)
                {
                    var u = i / (float)L; var x = (j / (float)W * 2f - 1f) * wide * profile(u); var z = (u - 0.5f) * 2f;
                    v.Add(new Vector3(x, curl * (0.5f - z * z) * 0.6f + crease * Mathf.Abs(x) - (face == 1 ? 0.004f : 0f), z * len));
                    if (i == L || j == W) continue; var a = face * (L + 1) * (W + 1) + i * (W + 1) + j; int up = a + W + 1, r = a + 1, ur = up + 1;
                    if (face == 0) t.AddRange(new[] { a, up, r, r, up, ur }); else t.AddRange(new[] { a, r, up, r, ur, up });
                }
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        private static Mesh Sphere(int seg, int rows, Vector3 r)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (var j = 0; j <= rows; j++) for (var i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, b = (j / (float)rows - 0.5f) * Mathf.PI; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                v.Add(Vector3.Scale(d, r)); n.Add(new Vector3(d.x / Mathf.Max(0.05f, r.x), d.y / Mathf.Max(0.05f, r.y), d.z / Mathf.Max(0.05f, r.z)).normalized);
                if (i == seg || j == rows) continue; var q = j * (seg + 1) + i; t.AddRange(new[] { q, q + seg + 1, q + 1, q + 1, q + seg + 1, q + seg + 2 });
            }
            var m = new Mesh { name = "film_bit" }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        /// <summary>Uca doğru açılan ışık hunisi (+Z, boy 1); Pofi/Beam için uv.y uçta 1.</summary>
        private static Mesh Cone
        {
            get
            {
                if (_cone != null) return _cone;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int seg = 18, rows = 5;
                for (var i = 0; i <= rows; i++) for (var j = 0; j <= seg; j++)
                {
                    var k = i / (float)rows; var a = j / (float)seg * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(d * Mathf.Lerp(0.12f, 1f, k) + Vector3.forward * k); n.Add(d); uv.Add(new Vector2(j / (float)seg, k));
                    if (i == rows || j == seg) continue; var q = i * (seg + 1) + j; t.AddRange(new[] { q, q + 1, q + seg + 1, q + 1, q + seg + 2, q + seg + 1 });
                }
                _cone = new Mesh { name = "film_cone" }; _cone.SetVertices(v); _cone.SetNormals(n); _cone.SetUVs(0, uv); _cone.SetTriangles(t, 0); _cone.RecalculateBounds(); return _cone;
            }
        }

        private Transform Bit(Mesh m, Material mat, Vector3 at, float size)
        {
            var g = new GameObject("bit"); g.transform.SetParent(transform, false); g.transform.localPosition = at; g.transform.localScale = Vector3.one * size;
            g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// <summary>Hapşırık: pamuk topaklar yöne doğru saçılır, zıplar, küçülüp kaybolur.</summary>
        public void Puffs(Vector3 at, Vector3 dir, float power = 1f) => StartCoroutine(Sneeze(at, dir, power));
        /// <summary>Hapşırık: bulut öbekleri hızla açılır, havada yavaşlar, süzülerek erir.</summary>
        private IEnumerator Sneeze(Vector3 at, Vector3 dir, float power)
        {
            const int n = 18; var side = Vector3.Cross(Vector3.up, dir); var b = new Transform[n]; var to = new Vector3[n]; var s = new float[n];
            for (var i = 0; i < n; i++)
            {
                s[i] = Random.Range(0.18f, 0.5f); to[i] = (dir * Random.Range(0.5f, 2.9f) + side * Random.Range(-0.9f, 0.9f) + Vector3.up * Random.Range(-0.25f, 0.8f)) * power;
                b[i] = Bit(Tuft, Mat(i % 2 == 0 ? "#FFFFFF" : "#EEF4FF"), at, 0f); b[i].localRotation = Quaternion.Euler(0f, Random.value * 360f, 0f);
            }
            for (var t = 0f; t < 1f; t += Time.deltaTime / 1.9f)
            {
                for (var i = 0; i < n; i++)
                {
                    var k = Mathf.Clamp01(t * (1.1f + 0.4f * (i % 3))); var e = 1f - Mathf.Pow(1f - k, 4f); var p = at + to[i] * e + Vector3.up * t * t * 0.5f;
                    var low = (Ground != null ? Ground(p.x, p.z) : p.y) + s[i] * 0.4f; if (p.y < low) p.y = low;
                    b[i].localPosition = p; b[i].localScale = Vector3.one * s[i] * Mathf.Clamp01(t * 9f) * (0.6f + 0.7f * e) * Mathf.SmoothStep(0f, 1f, (1f - t) * 1.7f);
                }
                yield return null;
            }
            foreach (var x in b) if (x != null) Destroy(x.gameObject);
        }
        public void Dust(Vector3 at) => StartCoroutine(Throw(Ball, new[] { "#E9D3A6", "#DCC08C" }, 12, at, Vector3.zero, 0.06f, 0.18f, 3f, 0.8f, 0.5f, 0f, 1f));
        public void Splash(Vector3 at) => StartCoroutine(Throw(Ball, new[] { "#BFEFFF", "#FFFFFF" }, 18, at, Vector3.zero, 0.04f, 0.12f, 9f, 0.9f, 0.9f, 0f, 1f));
        public void Petals(Vector3 at) => StartCoroutine(Throw(Petal, new[] { "#FF9EC0", "#FFD1E0", "#FFE58A" }, 22, at, Vector3.zero, 0.16f, 0.28f, 1.6f, 3f, 0.6f, 200f, 1f));
        public void Paperbits(Vector3 at) => StartCoroutine(Throw(Paper, new[] { "#FFB52E", "#E5484D", "#37A6E6", "#6FB04A" }, 26, at, Vector3.zero, 0.14f, 0.24f, 2.4f, 2.8f, 1f, 300f, 1f));
        public void LeavesOut(Vector3 at, Vector3 dir) => StartCoroutine(Throw(Leaf, new[] { "#5E9440", "#86AE48", "#D49A34", "#C0662F" }, 30, at, dir, 0.17f, 0.32f, 1.8f, 2.6f, 1.5f, 320f, 0.8f));

        private IEnumerator Throw(Mesh mesh, string[] hex, int n, Vector3 at, Vector3 dir, float s0, float s1, float gravity, float life, float power, float spin, float fan)
        {
            var side = Vector3.Cross(Vector3.up, dir); var b = new Transform[n]; var v = new Vector3[n]; var s = new float[n]; var axis = new Vector3[n];
            for (var i = 0; i < n; i++)
            {
                s[i] = Random.Range(s0, s1); axis[i] = Random.onUnitSphere; b[i] = Bit(mesh, Mat(hex[i % hex.Length]), at + Random.insideUnitSphere * 0.15f, 0f);
                var a = Random.value * Mathf.PI * 2f; var push = dir == Vector3.zero ? new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.6f, 2.6f) : (dir + side * Random.Range(-fan, fan)) * Random.Range(2.2f, 5.6f);
                v[i] = (push + Vector3.up * Random.Range(1.2f, 4.2f)) * power; b[i].localRotation = Random.rotation;
            }
            for (var t = 0f; t < 1f; t += Time.deltaTime / life)
            {
                var dt = Mathf.Min(Time.deltaTime, 0.04f);
                for (var i = 0; i < n; i++)
                {
                    v[i].y -= gravity * dt; v[i] *= 1f - 0.9f * dt; var p = b[i].localPosition + v[i] * dt;
                    if (spin > 0f) p += new Vector3(Mathf.Sin(t * 9f + i), 0f, Mathf.Cos(t * 7f + i * 2f)) * dt * 0.5f;
                    var floor = (Ground != null ? Ground(p.x, p.z) : 0f) + s[i] * (spin > 0f ? 0.08f : 0.5f);
                    if (p.y < floor) { p.y = floor; v[i].y = spin > 0f ? 0f : Mathf.Abs(v[i].y) * 0.45f; v[i].x *= 0.9f; v[i].z *= 0.9f; }
                    else if (spin > 0f) b[i].Rotate(axis[i], spin * dt);
                    b[i].localPosition = p; b[i].localScale = Vector3.one * s[i] * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1f - t) * 3f);
                }
                yield return null;
            }
            foreach (var x in b) if (x != null) Destroy(x.gameObject);
        }

        /// <summary>Sis nefes alır: çevredeki yapraklar döne döne ona doğru çekilir.</summary>
        public void LeavesIn(System.Func<Vector3> to, float life) => StartCoroutine(Suck(to, life));
        private IEnumerator Suck(System.Func<Vector3> to, float life)
        {
            const int n = 24; string[] hex = { "#6FB04A", "#9CC74E", "#E8B33A", "#D9793A" }; var b = new Transform[n]; var a = new float[n]; var r = new float[n]; var y = new float[n]; var w = new float[n];
            for (var i = 0; i < n; i++) { a[i] = Random.value * 6.283f; r[i] = Random.Range(2.4f, 5.2f); y[i] = Random.Range(-0.4f, 1.6f); w[i] = Random.Range(0f, 0.35f); b[i] = Bit(Leaf, Mat(hex[i % 4]), to(), 0f); }
            for (var t = 0f; t < 1f; t += Time.deltaTime / life)
            {
                for (var i = 0; i < n; i++)
                {
                    var k = Mathf.Clamp01((t - w[i]) / (1f - w[i])); var e = k * k; var c = to(); var q = a[i] + e * 5f; var p = c + new Vector3(Mathf.Cos(q), 0f, Mathf.Sin(q)) * r[i] * (1f - e) + Vector3.up * y[i] * (1f - e);
                    if (Ground != null) p.y = Mathf.Max(p.y, Ground(p.x, p.z) + 0.05f);
                    b[i].localPosition = p; b[i].Rotate(new Vector3(0.6f, 1f, 0.3f), (120f + 500f * e) * Time.deltaTime); b[i].localScale = Vector3.one * 0.34f * Mathf.Clamp01(k * 8f) * Mathf.Clamp01((1f - k) * 5f);
                }
                yield return null;
            }
            foreach (var x in b) if (x != null) Destroy(x.gameObject);
        }

        /// <summary>Kişisel yağmur: oyuncunun üstünden düşen damlalar.</summary>
        public void Rain(System.Func<Vector3> over, float seconds) => StartCoroutine(Fall(over, seconds));
        private IEnumerator Fall(System.Func<Vector3> over, float seconds)
        {
            const int n = 26; var b = new Transform[n]; var o = new Vector3[n]; for (var i = 0; i < n; i++) { o[i] = new Vector3(Random.Range(-0.7f, 0.7f), Random.value, Random.Range(-0.7f, 0.7f)); b[i] = Bit(Drop, Mat("#8FD8FF", 0.9f), over(), 0.16f); }
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var c = over(); for (var i = 0; i < n; i++)
                {
                    var p = c + new Vector3(o[i].x, 0f, o[i].z); var g = Ground != null ? Ground(p.x, p.z) : 0f; var k = Mathf.Repeat(o[i].y + t * 1.3f, 1f);
                    p.y = Mathf.Lerp(c.y, g, k * k); b[i].localPosition = p; b[i].localScale = Vector3.one * 0.2f * Mathf.Clamp01((seconds - t) * 3f) * Mathf.Clamp01(t * 3f);
                }
                yield return null;
            }
            foreach (var x in b) if (x != null) Destroy(x.gameObject);
        }

        /// <summary>Yıldız tozu: ışıklı benekler yükselir ve söner.</summary>
        public void Stars(System.Func<Vector3> at, float seconds, Color c) => StartCoroutine(Rise(at, seconds, c));
        private IEnumerator Rise(System.Func<Vector3> at, float seconds, Color c)
        {
            const int n = 14; var b = new Transform[n]; var o = new Vector3[n]; for (var i = 0; i < n; i++) { var a = i * 2.4f; var r = Random.Range(0.25f, 0.9f); o[i] = new Vector3(Mathf.Cos(a) * r, Random.value, Mathf.Sin(a) * r); b[i] = GainFx.Glow(transform, c, 0.9f, false); }
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var p = at(); for (var i = 0; i < n; i++) { var k = Mathf.Repeat(o[i].y + t * 0.45f, 1f); b[i].localPosition = p + new Vector3(o[i].x, k * 1.6f, o[i].z); b[i].localScale = Vector3.one * 0.26f * Mathf.Sin(k * Mathf.PI) * Mathf.Clamp01((seconds - t) * 2f); }
                yield return null;
            }
            foreach (var x in b) if (x != null) Destroy(x.gameObject);
        }

        /// <summary>Yumuşak ışık topu: büyür, durur, söner (seconds ≤ 0: sahne sonuna kadar kalır).</summary>
        public void Glow(System.Func<Vector3> at, float size, float seconds, Color c) => StartCoroutine(Shine(at, size, seconds, c));
        private IEnumerator Shine(System.Func<Vector3> at, float size, float seconds, Color c)
        {
            var g = GainFx.Glow(transform, c, 0.5f, false); GainFx.Pull(g, size * 0.6f);
            for (var t = 0f; seconds <= 0f || t < seconds; t += Time.deltaTime) { var p = at(); g.localPosition = p; if (Ground != null) { var up = p.y - Ground(p.x, p.z); GainFx.Fade(g, up > size ? 1000f : up); } g.localScale = Vector3.one * size * Mathf.Clamp01(t * 2.5f) * (seconds <= 0f ? 1f : Mathf.Clamp01((seconds - t) * 1.6f)) * (1f + 0.05f * Mathf.Sin(t * 5f)); yield return null; }
            Destroy(g.gameObject);
        }

        /// <summary>Kapaktan fışkıran ışık: yelpaze gibi açılan huzmeler.</summary>
        public void Beams(System.Func<Vector3> at, float seconds, Vector3 right, float size = 1f) => StartCoroutine(Fan(at, seconds, right, size));
        private IEnumerator Fan(System.Func<Vector3> at, float seconds, Vector3 right, float size)
        {
            var sh = Shader.Find("Pofi/Beam"); if (sh == null) yield break;
            string[] hex = { "#FFD76B", "#FF9EC0", "#8FE3FF", "#B8F28C", "#FFD76B" }; var b = new Transform[5]; var own = new Material[5];
            for (var i = 0; i < 5; i++) { own[i] = new Material(sh); _own.Add(own[i]); own[i].SetColor("_Color", UI.Theme.Hex(hex[i])); own[i].SetFloat("_Intensity", 0.55f); own[i].SetFloat("_Soft", 1.7f); own[i].SetFloat("_Fade", 0.95f); b[i] = Bit(Cone, own[i], at(), 0f); }
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.8f)) * Mathf.Clamp01((seconds - t) * 1.5f) * size;
                for (var i = 0; i < 5; i++) { var a = (i - 2) * (size > 1f ? 34f : 24f) + Mathf.Sin(t * 0.8f + i * 1.7f) * 7f; var d = Quaternion.AngleAxis(a, Vector3.Cross(right, Vector3.up)) * Vector3.up; b[i].localPosition = at(); b[i].localRotation = Quaternion.LookRotation(d, right); b[i].localScale = new Vector3(0.5f * k, 0.5f * k, (3.6f + 0.5f * Mathf.Sin(t * 2f + i)) * k); }
                yield return null;
            }
            for (var i = 0; i < 5; i++) { Destroy(b[i].gameObject); _own.Remove(own[i]); Destroy(own[i]); }
        }

        /// <summary>Altın yol: ışıklı benekler sırayla uzağa dizilir ve orada kalır.</summary>
        public void Path(Vector3 from, Vector3 to, float seconds) => StartCoroutine(Road(from, to, seconds));
        /// <summary>Denizde ışık yolu: suyun yansıttığı kırık pırıltılar (28 Aralık 2026: düz sarı şerit yola değil sıvaya benziyordu). Altta çok hafif bir ışıma, üstünde tek tek yanıp sönen ince yatık parlamalar; yakında geniş, ufka doğru daralır.</summary>
        private IEnumerator Road(Vector3 from, Vector3 to, float seconds)
        {
            const int soft = 16, n = 170; var b = new Transform[n]; var g = new Transform[soft]; var size = new Vector3[n]; var at = new float[n]; var rate = new float[n]; var phase = new float[n];
            var side = Vector3.Cross(Vector3.up, (to - from).normalized); var wide = Mathf.Max(1f, (to - from).magnitude / 26f);
            float Y(Vector3 p) => (Ground != null ? Ground(p.x, p.z) : p.y) + 0.10f;
            for (var i = 0; i < soft; i++) { var k = i / (soft - 1f); var p = Vector3.Lerp(from, to, k); p.y = Y(p); g[i] = GainFx.Glow(transform, new Color(1f, 0.74f, 0.34f), 0.20f, false); g[i].localPosition = p; g[i].localScale = Vector3.zero; }
            for (var i = 0; i < n; i++)
            {
                var k = Mathf.Pow((i + Random.value) / n, 1.25f); var spread = (Random.value + Random.value + Random.value - 1.5f) / 1.5f; at[i] = k;
                var p = Vector3.Lerp(from, to, k) + side * (spread * wide * (0.85f + 0.55f * k)); p.y = Y(p) + 0.02f;
                b[i] = GainFx.Glow(transform, Color.Lerp(new Color(1f, 0.80f, 0.42f), new Color(1f, 0.95f, 0.78f), i % 4 / 3f), 1.15f, false); b[i].localPosition = p; b[i].localScale = Vector3.zero;
                size[i] = new Vector3(Random.Range(0.35f, 1.05f) * (0.7f + 0.9f * k) * wide * (1f - 0.45f * Mathf.Abs(spread)), Random.Range(0.05f, 0.11f) * (0.8f + 0.9f * k) * wide, 1f); rate[i] = Random.Range(1.6f, 4.2f); phase[i] = Random.value * 6.283f;
            }
            for (var t = 0f; ; t += Time.deltaTime)
            {
                var open = t / Mathf.Max(0.1f, seconds) * 1.15f;
                for (var i = 0; i < soft; i++) { var k = i / (soft - 1f); g[i].localScale = new Vector3(2.3f + 1.2f * k, 0.85f, 1f) * (wide * Mathf.Clamp01((open - k) * 8f)); }
                for (var i = 0; i < n; i++) { var w = Mathf.Max(0f, Mathf.Sin(t * rate[i] + phase[i])); b[i].localScale = size[i] * (Mathf.Clamp01((open - at[i]) * 8f) * (0.15f + 0.85f * w * w)); }
                yield return null;
            }
        }

        private readonly List<Material> _own = new List<Material>();
        private void OnDestroy() { StopAllCoroutines(); foreach (var m in _own) if (m != null) Destroy(m); }
    }
}
