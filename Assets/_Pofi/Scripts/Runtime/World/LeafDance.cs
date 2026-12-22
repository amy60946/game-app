using System;
using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Avluda yaprak dansı (tapınak, 23 Aralık 2026): avludaki beş yaprak öbeğinin içinden geçen Okti yaprakları peşine takar; hepsi toplanınca yapraklar gökte kocaman bir biçim olur
    /// (kelebek, balina, kuş, kalp), kanat çırpar, sonra usulca yere iner. Düğme, görev ve puan gerekmez; her seferinde başka biçim gelir.
    /// </summary>
    public sealed class LeafDance : MonoBehaviour
    {
        private const int Piles = 5, PerPile = 34, N = Piles * PerPile; public const int Shapes = 4; private const float Reach = 1.5f;
        private static readonly Vector2[] Spots = { new Vector2(-9f, -7f), new Vector2(-4.6f, -5.4f), new Vector2(0.2f, -8.1f), new Vector2(5f, -5.6f), new Vector2(9.4f, -7.1f) };
        private MapWorld _world; private Action<int> _shown; private Func<bool> _busy; private Transform _okti; private Material _mat; private Mesh _mesh; private readonly Vector3[] _v = new Vector3[N * 6], _n = new Vector3[N * 6]; private readonly Color[] _c = new Color[N * 6];
        private readonly Vector3[] _p = new Vector3[N], _vel = new Vector3[N], _rest = new Vector3[N]; private readonly float[] _h = new float[N], _spin = new float[N]; private readonly Vector2[] _pile = new Vector2[Piles]; private readonly bool[] _up = new bool[Piles];
        private float _idle, _show = -1f, _settle, _t; private int _shape; private Vector3 _at, _fwd = Vector3.forward, _right = Vector3.right; public int Collected { get; private set; }
        public Vector2 Centre { get; private set; } public Action First;

        public static LeafDance Create(MapWorld world, Transform okti, int firstShape, Func<bool> busy, Action<int> shown)
        {
            var t = world.Terrain.Temple; if (!t.HasValue) return null; var go = new GameObject("leaf_dance"); go.transform.SetParent(world.transform, false); var d = go.AddComponent<LeafDance>(); d._world = world; d._okti = okti; d._shape = firstShape; d._busy = busy; d._shown = shown; d.Centre = new Vector2(t.Value.X, t.Value.Z - 6.6f); d.Build(t.Value.X, t.Value.Z); return d;
        }

        public void Bind(Transform okti) => _okti = okti;
        public void DebugAll(int shape) { if (shape >= 0) _shape = shape; _show = -1f; _settle = 0f; Collected = Piles; _idle = 0f; for (var k = 0; k < Piles; k++) _up[k] = true; }

        private void Build(float cx, float cz)
        {
            var r = new System.Random(41); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); string[] tones = { "#E8792F", "#F2A63B", "#D9512C", "#F4C64F", "#B8432B", "#8FA63A" }; var uv = new Vector2[N * 6]; var tri = new int[N * 12];
            for (var k = 0; k < Piles; k++) { var w = _world.Terrain.NearestWalkable(cx + Spots[k].x, cz + Spots[k].y, 3f); _pile[k] = new Vector2(w.x, w.z); }
            for (var i = 0; i < N; i++)
            {
                var a = F(0f, 6.283f); var d = 0.95f * Mathf.Pow(F(0f, 1f), 0.7f); var q = _pile[i / PerPile]; float x = q.x + Mathf.Cos(a) * d, z = q.y + Mathf.Sin(a) * d; _h[i] = F(0f, 1f); _rest[i] = new Vector3(x, _world.Terrain.Height(x, z) + 0.03f + 0.17f * (1f - d) * F(0.2f, 1f), z); _p[i] = _rest[i]; _spin[i] = F(0f, 360f);
                var c = Theme.Hex(tones[r.Next(tones.Length)]).linear * F(0.85f, 1.12f); c.a = 1f; for (var e = 0; e < 6; e++) { _c[i * 6 + e] = e == 0 || e == 3 ? c * 0.86f : c; uv[i * 6 + e] = Vector2.zero; } int o = i * 6, m = i * 12; tri[m] = o; tri[m + 1] = o + 1; tri[m + 2] = o + 2; tri[m + 3] = o; tri[m + 4] = o + 2; tri[m + 5] = o + 3; tri[m + 6] = o; tri[m + 7] = o + 3; tri[m + 8] = o + 4; tri[m + 9] = o; tri[m + 10] = o + 4; tri[m + 11] = o + 5;
            }
            _mesh = new Mesh { name = "leaf_dance" }; _mesh.MarkDynamic(); Pose(); _mesh.vertices = _v; _mesh.normals = _n; _mesh.colors = _c; _mesh.uv = uv; _mesh.triangles = tri; _mesh.bounds = new Bounds(new Vector3(cx, 14f, cz - 6f), new Vector3(80f, 50f, 80f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; _mat = new Material(Shader.Find("Pofi/Flora")); _mat.SetVector("_Far", new Vector4(62f, 74f, 0f, 0f)); var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = _mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true;
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_mat != null) Destroy(_mat); }

        /// <summary>Yaprağın altı köşesi: ortadan katlı, ucu sivri; hareket yönüne ve kendi dönüşüne göre yatar.</summary>
        private void Pose()
        {
            for (var i = 0; i < N; i++)
            {
                var fly = _up[i / PerPile] || _show >= 0f || _settle > 0f; var s = _spin[i]; var q = fly ? Quaternion.Euler(s * 1.3f, s, 40f * Mathf.Sin(s * 0.05f + _h[i] * 9f)) : Quaternion.Euler(6f + 16f * _h[i], s, 12f * (_h[i] - 0.5f)); var z = (0.13f + 0.08f * _h[i]) * (_show >= 0f ? 1.6f : 1f); var x = z * 0.52f; var o = i * 6; var p = _p[i]; var up = q * Vector3.up;
                _v[o] = p - q * new Vector3(0f, 0f, z); _v[o + 1] = p + q * new Vector3(-x, 0.03f, -z * 0.25f); _v[o + 2] = p + q * new Vector3(-x * 0.7f, 0.03f, z * 0.45f); _v[o + 3] = p + q * new Vector3(0f, 0f, z * 1.1f); _v[o + 4] = p + q * new Vector3(x * 0.7f, 0.03f, z * 0.45f); _v[o + 5] = p + q * new Vector3(x, 0.03f, -z * 0.25f); if (up.y < 0f) up = -up; for (var e = 0; e < 6; e++) _n[o + e] = up;
            }
        }

        private void Update()
        {
            if (_okti == null) return; var ok = _okti.localPosition; float dx = ok.x - Centre.x, dz = ok.z - Centre.y; var near = dx * dx + dz * dz; if (near > 60f * 60f && Collected == 0 && _show < 0f && _settle <= 0f) return; var dt = Mathf.Min(0.05f, Time.deltaTime); _t += dt; var active = false;
            if (_show < 0f && _settle <= 0f)
            {
                for (var k = 0; k < Piles; k++)
                {
                    if (_up[k]) { active = true; continue; } float px = ok.x - _pile[k].x, pz = ok.z - _pile[k].y; if (px * px + pz * pz > Reach * Reach || _busy()) continue; _up[k] = true; Collected++; if (Collected == 1) First?.Invoke(); _idle = 0f; active = true;
                    for (var i = k * PerPile; i < (k + 1) * PerPile; i++) _vel[i] = new Vector3((_h[i] - 0.5f) * 4f, 2.5f + 3f * _h[i], (Mathf.Repeat(_h[i] * 7f, 1f) - 0.5f) * 4f); Audio.Sfx.Play(Audio.SfxKind.Rustle); Audio.Sfx.Note(Collected - 1, false); Puff.Dust(_world.transform.TransformPoint(_rest[k * PerPile]), 0.6f, false);
                }
                if (Collected > 0) { _idle += dt; if (Collected == Piles && _idle > 1.1f) Begin(); else if (Collected < Piles && near > 32f * 32f) Fall(); }      // süre yok: yalnız avludan uzaklaşınca bırakılır
            }
            if (!active && _show < 0f && _settle <= 0f) return; if (_show >= 0f) { _show += dt; if (_show > 8.6f) { _show = -1f; Fall(); } } if (_settle > 0f) _settle -= dt;
            for (var i = 0; i < N; i++)
            {
                var pile = i / PerPile; Vector3 to; float k;
                if (_show >= 0f) { to = Figure(i, _show); k = Mathf.Lerp(2.2f, 9f, Mathf.Clamp01(_show - _h[i] * 0.5f)); _spin[i] += dt * 40f; }
                else if (_settle > 0f) { var y = Mathf.Max(_rest[i].y, _p[i].y - dt * (1.1f + 1.3f * _h[i])); var sw = y > _rest[i].y + 0.02f ? 1f : 0f; _p[i] = new Vector3(Mathf.Lerp(_p[i].x, _rest[i].x, dt * 0.8f) + sw * Mathf.Sin(_t * 2.6f + _h[i] * 20f) * dt * 0.9f, y, Mathf.Lerp(_p[i].z, _rest[i].z, dt * 0.8f)); _spin[i] += sw * dt * 90f; continue; }
                else if (_up[pile]) { var a = _t * (2.3f + 0.7f * _h[i]) + i * 0.61f; var r = 0.95f + 0.85f * Mathf.Repeat(_h[i] * 5.3f, 1f); to = ok + new Vector3(Mathf.Cos(a) * r, 0.35f + 2.1f * Mathf.Repeat(_h[i] * 3.7f + _t * 0.16f, 1f), Mathf.Sin(a) * r); k = 3.4f; _spin[i] += dt * 220f; }
                else continue;
                _vel[i] = Vector3.Lerp(_vel[i], (to - _p[i]) * k, 1f - Mathf.Exp(-dt * 7f)); _p[i] += _vel[i] * dt;
            }
            if (_settle < 0.05f && _settle > 0f) { for (var i = 0; i < N; i++) _p[i] = _rest[i]; _settle = 0f; } Pose(); _mesh.vertices = _v; _mesh.normals = _n;
        }

        private void Begin()
        {
            _show = 0f; var cam = Camera.main; var f = cam != null ? cam.transform.forward : Vector3.forward; f.y = 0f; _fwd = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward; _right = Vector3.Cross(Vector3.up, _fwd); _at = _okti.localPosition + _fwd * 6.2f + Vector3.up * 3.7f; Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Medium(); _shown?.Invoke(_shape);
        }

        private void Fall() { _show = -1f; _settle = 9f; Collected = 0; _idle = 0f; for (var k = 0; k < Piles; k++) _up[k] = false; _shape = (_shape + 1) % Shapes; }

        /// <summary>Gökteki biçimin i. yaprağı: x sağ, y yukarı, z derinlik; önce toplanır, kanat çırpar, sonra yükselerek uzaklaşır.</summary>
        private Vector3 Figure(int i, float t)
        {
            var u = (i + 0.5f) / N; var g = Mathf.Repeat(u * 97.3f, 1f); float x, y, z = 0f; var flap = Mathf.Sin(t * 4.4f);
            switch (_shape % Shapes)
            {
                case 0: { var a = u * Mathf.PI * 2f; var r = Mathf.Exp(Mathf.Sin(a)) - 2f * Mathf.Cos(4f * a) + Mathf.Pow(Mathf.Sin((2f * a - Mathf.PI) / 24f), 5f); r *= 0.45f + 0.55f * Mathf.Sqrt(g); x = Mathf.Sin(a) * r * 0.95f; y = Mathf.Cos(a) * r * 0.95f; if (i % 9 == 0) { x = 0f; y = Mathf.Lerp(-1.2f, 1.3f, g); } z = Mathf.Abs(x) * flap * 0.75f; x *= 0.72f + 0.28f * Mathf.Abs(Mathf.Cos(t * 4.4f)); break; }      // kelebek
                case 1: { if (u < 0.78f) { var a = u / 0.78f * Mathf.PI * 14f; var r = Mathf.Sqrt(Mathf.Repeat(u * 61.7f, 1f)); x = Mathf.Cos(a) * r * 2.9f; y = Mathf.Sin(a) * r * 1.15f * (x > 0f ? 1f : Mathf.Lerp(1f, 0.25f, -x / 2.9f)); } else if (u < 0.9f) { var q = (u - 0.78f) / 0.12f; x = -2.9f - 1.1f * Mathf.Repeat(q * 6f, 1f); y = (q > 0.5f ? 1f : -1f) * (-2.9f - x) * 0.9f + 0.3f * flap; } else { var q = (u - 0.9f) / 0.1f; x = 1.0f + (Mathf.Repeat(q * 9f, 1f) - 0.5f) * 1.8f * Mathf.Repeat(q * 5f + t, 1f); y = 1.1f + 1.8f * Mathf.Repeat(q * 5f + t, 1f); } y += 0.25f * Mathf.Sin(t * 2f + x * 0.6f); z = 0.5f * Mathf.Sin(x + t); break; }      // balina
                case 2: { if (i % 6 == 0) { x = 0f; y = 0.2f * Mathf.Sin(g * 9f); z = Mathf.Lerp(-1.3f, 1.2f, g); } else { var s = i % 2 == 0 ? 1f : -1f; var w = Mathf.Pow(u, 0.8f); x = s * w * 3.6f; y = Mathf.Sin(w * Mathf.PI * 0.75f) * 1.0f * (0.35f + flap) + 0.4f * w; z = -w * 1.0f + (g - 0.5f) * (1.5f - w); } break; }      // kuş
                default: { var a = u * Mathf.PI * 2f; var r = 0.55f + 0.45f * Mathf.Sqrt(g); x = 16f * Mathf.Pow(Mathf.Sin(a), 3f) * 0.155f * r; y = (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) * 0.155f * r; var b = 1f + 0.10f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 3f)), 6f); x *= b; y *= b; z = 0.4f * Mathf.Sin(a * 3f + t); break; }      // kalp
            }
            var fly = Mathf.Max(0f, t - 5.4f); var side = _shape % Shapes == 1 ? Mathf.Lerp(-2.5f, 2.5f, t / 8f) : 0.8f * Mathf.Sin(t * 0.8f); return _at + _right * (x + side) + Vector3.up * (y + 0.35f * Mathf.Sin(t * 1.4f) + fly * fly * 0.35f) + _fwd * (z + fly * 1.6f);
        }
    }
}
