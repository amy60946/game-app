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
        private static readonly string[] Hues = { "#FFC94D", "#FF9E6B", "#7FE3C8", "#7EC8FF", "#C9A6FF" };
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
            _mesh = Quad();
            foreach (var r in SkyTrail.Place(_world.Terrain))
            {
                var go = new GameObject("ring");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(r.X, r.Y, r.Z);
                go.transform.localRotation = Quaternion.Euler(0f, r.Yaw, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var m = new Material(Shader.Find("Pofi/Ring")); m.SetFloat("_Seed", r.Step * 0.37f + r.X * 0.1f); m.SetColor("_Color", UI.Theme.Hex(Hues[_rings.Count % Hues.Length])); mr.sharedMaterial = m;      // dönen iki ışık yayı (23 Aralık 2026)
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                go.SetActive(false);
                _rings.Add(new Ring { At = r, T = go.transform, M = m });
            }
        }

        private void OnDestroy()
        {
            foreach (var r in _rings) if (r.M != null) Destroy(r.M);
            if (_mesh != null) Destroy(_mesh);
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
                    r.M.SetFloat("_Gone", u); Paint(r, 1f);
                    continue;
                }
                r.K = Mathf.MoveTowards(r.K, show ? 1f : 0f, dt / 0.6f); r.M.SetFloat("_Gone", 0f);
                if (r.K <= 0f) { if (r.T.gameObject.activeSelf) r.T.gameObject.SetActive(false); continue; }
                if (!r.T.gameObject.activeSelf) r.T.gameObject.SetActive(true);
                var still = UI.Theme.ReduceMotion;
                var e = 1f - (1f - r.K) * (1f - r.K);
                r.T.localScale = Vector3.one * (e * (still ? 1f : 1f + 0.03f * Mathf.Sin(now * 2.2f + r.At.Step)));
                if (!still) r.T.localRotation = Quaternion.Euler(0f, r.At.Yaw, 0f);
                Paint(r, r.K);
                if (!w.Gliding || r.K < 0.4f || !SkyTrail.Through(r.At, p.x, y, p.y)) continue;
                r.Gone = now; r.K = 0f;
                w.Waft();
                _run++; _runT = 6f;
                Audio.Sfx.Note(_run, false);
                Puff.Pop(r.T.position, 0.8f, new Color(1f, 0.93f, 0.62f));
                if (_run == SkyTrail.PerTrail) { _run = 0; w.Cheer(); }       // hepsinden geçti: yalnız Okti'nin sevinci
            }
        }

        private static void Paint(Ring r, float a) => r.M.SetFloat("_Fade", a);

        private static Mesh Quad()
        {
            const float h = 1.95f; var m = new Mesh { name = "sky_ring" };
            m.vertices = new[] { new Vector3(-h, -h), new Vector3(-h, h), new Vector3(h, h), new Vector3(h, -h) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 };       // iki yüzlü
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5f);
            return m;
        }

    }
}
