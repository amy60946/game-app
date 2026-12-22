using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Rüzgârdan sonra havada beliren ışık halkaları (22 Aralık 2026, Logic SkyTrail). Yalnız Okti süzülürken ya da rüzgârın dibindeyken
    /// görünür (ada sade kalır). İçinden geçince halka açılıp dağılır, küçük bir esinti Okti'yi hızlandırır; 25 sn sonra yerine gelir.
    /// Puan, süre, sıra yok.
    /// </summary>
    public sealed class SkyRings : MonoBehaviour
    {
        private sealed class Ring { public SkyRing At; public Transform T; public Material M; public float K, Gone = -99f; }
        private readonly List<Ring> _rings = new List<Ring>();
        private MapWorld _world;
        private Mesh _mesh;
        private Texture2D _tex;
        private int _run;
        private float _runT;

        public static SkyRings Create(MapWorld world)
        {
            var go = new GameObject("sky_rings");
            go.transform.SetParent(world.transform, false);
            var s = go.AddComponent<SkyRings>(); s._world = world; s.Build();
            return s;
        }

        private void Build()
        {
            _tex = Tex(); _mesh = Quad();
            foreach (var r in SkyTrail.Place(_world.Terrain))
            {
                var go = new GameObject("ring");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(r.X, r.Y, r.Z);
                go.transform.localRotation = Quaternion.Euler(0f, r.Yaw, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var m = InkHeart.SpriteMat(_tex); m.renderQueue = 3012; mr.sharedMaterial = m;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                go.SetActive(false);
                _rings.Add(new Ring { At = r, T = go.transform, M = m });
            }
        }

        private void OnDestroy()
        {
            foreach (var r in _rings) if (r.M != null) Destroy(r.M);
            if (_mesh != null) Destroy(_mesh);
            if (_tex != null) Destroy(_tex);
        }

        private void Update()
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null) return;
            var p = w.Position; var y = w.Hop.Y + w.Height * 0.4f; var now = Time.time; var dt = Time.deltaTime;
            if (_runT > 0f && (_runT -= dt) <= 0f) _run = 0;
            foreach (var r in _rings)
            {
                float dx = p.x - r.At.X, dz = p.y - r.At.Z; var d2 = dx * dx + dz * dz;
                // süzülürken önündeki halkalar; yerdeyken yalnız yolun başı (rüzgâra yaklaşan çocuk nereye gideceğini görür)
                var show = now - r.Gone > 25f && (w.Gliding ? d2 < 42f * 42f : d2 < (12f + r.At.Step * 3f) * (12f + r.At.Step * 3f) && w.Hop.Y > r.At.Y - 11f);
                if (now - r.Gone < 0.55f)
                {
                    // geçildi: halka genişler ve erir
                    var u = (now - r.Gone) / 0.55f;
                    r.T.localScale = Vector3.one * (1f + u * 0.7f);
                    Paint(r, (1f - u) * (1f - u));
                    continue;
                }
                r.K = Mathf.MoveTowards(r.K, show ? 1f : 0f, dt / 0.6f);
                if (r.K <= 0f) { if (r.T.gameObject.activeSelf) r.T.gameObject.SetActive(false); continue; }
                if (!r.T.gameObject.activeSelf) r.T.gameObject.SetActive(true);
                var still = UI.Theme.ReduceMotion;
                var e = 1f - (1f - r.K) * (1f - r.K);
                r.T.localScale = Vector3.one * (e * (still ? 1f : 1f + 0.03f * Mathf.Sin(now * 2.2f + r.At.Step)));
                if (!still) r.T.localRotation = Quaternion.Euler(0f, r.At.Yaw, now * 14f + r.At.Step * 40f);
                Paint(r, r.K);
                if (!w.Gliding || r.K < 0.4f || !SkyTrail.Through(r.At, p.x, y, p.y)) continue;
                r.Gone = now; r.K = 0f;
                w.Waft();
                _run++; _runT = 6f;
                Audio.Sfx.Play(_run >= 3 ? Audio.SfxKind.Sparkle : Audio.SfxKind.Chime); Audio.Haptics.Light();
                Puff.Pop(r.T.position, 0.8f, new Color(1f, 0.93f, 0.62f));
                if (_run == SkyTrail.PerTrail) { _run = 0; w.Cheer(); }       // hepsinden geçti: yalnız Okti'nin sevinci
            }
        }

        private static void Paint(Ring r, float a) => r.M.SetColor("_Color", new Color(1f, 1f, 1f, a));

        private static Mesh Quad()
        {
            const float h = 1.75f; var m = new Mesh { name = "sky_ring" };
            m.vertices = new[] { new Vector3(-h, -h), new Vector3(-h, h), new Vector3(h, h), new Vector3(h, -h) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };       // iki yüzlü
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);
            return m;
        }

        /// <summary>Sedef-altın halka: içi açık, kenarı ılık, üstünde küçük yıldız parıltıları (kodla).</summary>
        private static Texture2D Tex()
        {
            const int n = 192; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "sky_ring" };
            var px = new Color[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f; var r = Mathf.Sqrt(u * u + v * v); var a = Mathf.Atan2(v, u);
                var core = Mathf.Exp(-Mathf.Pow((r - 0.80f) / 0.032f, 2f)); var halo = Mathf.Exp(-Mathf.Pow((r - 0.80f) / 0.095f, 2f)) * 0.42f;
                var star = 0f;
                for (var i = 0; i < 7; i++)
                {
                    var sa = i * 2f * Mathf.PI / 7f; var sr = i % 2 == 0 ? 0.80f : 0.87f; var s = i % 2 == 0 ? 0.085f : 0.055f;
                    float du = Mathf.Abs(u - Mathf.Cos(sa) * sr) / s, dv = Mathf.Abs(v - Mathf.Sin(sa) * sr) / s;
                    star = Mathf.Max(star, Mathf.Clamp01(1.25f - Mathf.Sqrt(du) - Mathf.Sqrt(dv)) * 1.6f);      // dört köşeli yıldız
                }
                var c = Color.Lerp(new Color(1f, 0.80f, 0.34f), new Color(1f, 0.97f, 0.84f), Mathf.Clamp01(core * (0.6f + 0.4f * Mathf.Sin(a * 3f)) + star));
                c.a = r < 0.99f ? Mathf.Clamp01(core * 0.95f + halo + star) : 0f;
                px[y * n + x] = c;
            }
            t.SetPixels(px); t.Apply(true, true);
            return t;
        }
    }
}
