using System;
using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Pus'un yağmuru (23 Aralık 2026, sis hikâyesinin sonu): fener yandıktan sonra Pus artık yolları kapatan sis değil, her gün adanın başka bir köşesini sulayan küçük bir yağmur
    /// bulutu. Altına giren Okti'nin çevresinde çiçekler açar, küçük bir gökkuşağı belirir. Görev ve ödül yok; her gün başka yerdedir.
    /// </summary>
    public sealed class PusRain : MonoBehaviour
    {
        private const int Drops = 46, Flowers = 28; private const float Reach = 2.1f;
        private static readonly Vector2[] Places = { new Vector2(44f, -20f), new Vector2(-38f, -9f), new Vector2(8f, -19f), new Vector2(38f, 14f), new Vector2(19f, -4f), new Vector2(-14f, -26f), new Vector2(28f, 8f) };
        private Transform _pus, _okti, _root; private MapWorld _world; private Action _bloomed; private Mesh _rain, _arc; private readonly List<Mesh> _own = new List<Mesh>(); private Material _rainM, _arcM, _flora; private readonly Vector3[] _v = new Vector3[Drops * 4]; private readonly Vector3[] _d = new Vector3[Drops];
        private readonly List<Transform> _fl = new List<Transform>(); private Vector3 _at; private float _t, _k, _wet; private bool _done;

        public static Vector2 Today(IslandTerrain terrain, int day) { var p = Places[((day % Places.Length) + Places.Length) % Places.Length]; var w = terrain.NearestWalkable(p.x, p.y, 8f); return new Vector2(w.x, w.z); }

        public static PusRain Create(MapWorld world, Transform pus, Transform okti, Vector2 at, Action bloomed)
        {
            var go = new GameObject("pus_rain"); go.transform.SetParent(world.transform, false); var r = go.AddComponent<PusRain>(); r._world = world; r._pus = pus; r._okti = okti; r._bloomed = bloomed; r._at = new Vector3(at.x, world.Terrain.Height(at.x, at.y), at.y); r.Build(); return r;
        }

        public void Bind(Transform okti) => _okti = okti;

        private void Build()
        {
            var r = new System.Random((int)(_at.x * 31f)); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); transform.localPosition = _at; var uv = new Vector2[Drops * 4]; var c = new Color[Drops * 4]; var tri = new int[Drops * 6];
            for (var i = 0; i < Drops; i++) { var a = F(0f, 6.283f); var d = 1.15f * Mathf.Sqrt(F(0f, 1f)); _d[i] = new Vector3(Mathf.Cos(a) * d, F(0f, 1f), Mathf.Sin(a) * d * 0.8f); var o = i * 4; uv[o] = Vector2.zero; uv[o + 1] = Vector2.right; uv[o + 2] = Vector2.one; uv[o + 3] = Vector2.up; for (var e = 0; e < 4; e++) c[o + e] = new Color(0.72f, 0.92f, 1f, e < 2 ? 0.15f : 0.85f); int m = i * 6; tri[m] = o; tri[m + 1] = o + 1; tri[m + 2] = o + 2; tri[m + 3] = o; tri[m + 4] = o + 2; tri[m + 5] = o + 3; }
            _rain = new Mesh { name = "rain" }; _rain.MarkDynamic(); _rain.vertices = _v; _rain.uv = uv; _rain.colors = c; _rain.triangles = tri; _rain.bounds = new Bounds(Vector3.up * 1.6f, new Vector3(4f, 5f, 4f)); _rainM = new Material(Shader.Find("Pofi/Trail")); Part("Rain", _rain, _rainM, transform); _own.Add(_rain);
            _flora = new Material(Shader.Find("Pofi/Flora")); _flora.SetVector("_Far", new Vector4(40f, 48f, 0f, 0f)); var slots = new Color[4]; var kinds = new[] { PlantKind.Daisy, PlantKind.Lupin, PlantKind.Poppy, PlantKind.Clover };
            for (var i = 0; i < Flowers; i++)
            {
                var a = i * 2.399f; var d = 0.75f + 0.44f * Mathf.Sqrt(i) * 0.9f; float x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; if (!_world.Terrain.Walkable(_at.x + x, _at.z + z)) continue; var kind = kinds[i % kinds.Length]; var pm = PlantMeshes.Get(kind, i % PlantMeshes.Variants, false); PlantMeshes.Palette(kind, F(0f, 1f), slots); var col = new List<Color>(); foreach (var s in pm.S) { var q = slots[(int)s.x]; col.Add(new Color(q.r, q.g, q.b, s.y)); }
                var m = new Mesh { name = "bloom" }; m.SetVertices(pm.V); m.SetNormals(pm.N); m.SetUVs(0, pm.U); m.SetColors(col); m.SetTriangles(pm.T, 0); m.RecalculateBounds(); _own.Add(m); var t = Part("Bloom", m, _flora, transform); t.localPosition = new Vector3(x, _world.Terrain.Height(_at.x + x, _at.z + z) - _at.y - 0.02f, z); t.localRotation = Quaternion.Euler(0f, F(0f, 360f), 0f); t.localScale = Vector3.zero; _fl.Add(t);
            }
            _arc = Arc(2.35f, 0.13f); _own.Add(_arc); _arcM = new Material(Shader.Find("Pofi/Trail")); _arcM.SetColor("_Color", new Color(1f, 1f, 1f, 0f)); _root = Part("Arc", _arc, _arcM, transform);
        }

        /// <summary>Altı renkli yarım gökkuşağı (Pofi/Trail ile çizilir; uçları söner).</summary>
        public static Mesh Arc(float radius, float band)
        {
            var av = new List<Vector3>(); var au = new List<Vector2>(); var ac = new List<Color>(); var at = new List<int>(); string[] hue = { "#FF6B6B", "#FFA94D", "#FFE066", "#69DB7C", "#4DABF7", "#B197FC" };
            for (var b = 0; b < 6; b++) for (var i = 0; i < 28; i++) { var a = Mathf.PI * i / 27f; var h = Theme.Hex(hue[b]); foreach (var e in new[] { 0f, 1f }) { var rr = radius - b * band + e * band * 1.3f; av.Add(new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * 1.12f, 0.9f)); au.Add(new Vector2(i / 14f, e)); ac.Add(new Color(h.r, h.g, h.b, 0.75f * Mathf.Sin(a))); } if (i > 0) { var q = (b * 28 + i) * 2; at.AddRange(new[] { q - 2, q - 1, q, q, q - 1, q + 1 }); } }
            var m = new Mesh { name = "arc" }; m.SetVertices(av); m.SetUVs(0, au); m.SetColors(ac); m.SetTriangles(at, 0); m.RecalculateBounds(); return m;
        }

        private static Transform Part(string name, Mesh m, Material mat, Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return go.transform; }

        private void OnDestroy() { foreach (var m in _own) if (m != null) Destroy(m); foreach (var m in new[] { _rainM, _arcM, _flora }) if (m != null) Destroy(m); }

        private void Update()
        {
            if (_okti == null) return; var dt = Time.deltaTime; var o = _okti.localPosition - _at; var d = new Vector2(o.x, o.z).magnitude; if (d > 55f) return; _t += dt; var cam = Camera.main; var right = cam != null ? cam.transform.right : Vector3.right; var under = d < Reach && Mathf.Abs(o.y) < 2f;
            var sway = Vector3.zero; if (_pus != null) { sway = _pus.localPosition - _at; sway.y = 0f; sway = Vector3.ClampMagnitude(sway, 1.2f); }
            for (var i = 0; i < Drops; i++) { var k = Mathf.Repeat(_d[i].y - _t * 1.15f, 1f); var p = sway + new Vector3(_d[i].x, k * 3.0f, _d[i].z); var w = right * 0.014f; var h = Vector3.up * 0.26f; var q = i * 4; _v[q] = p - w; _v[q + 1] = p + w; _v[q + 2] = p + w + h; _v[q + 3] = p - w + h; } _rain.vertices = _v;
            if (under) { _wet += dt; if (_wet > 0.7f && !_done) { _done = true; Audio.Sfx.Play(Audio.SfxKind.Sparkle); Audio.Haptics.Light(); _bloomed?.Invoke(); } } if (_done) _k = Mathf.MoveTowards(_k, 1f, dt * 0.55f);
            if (_k > 0f) { for (var i = 0; i < _fl.Count; i++) { var e = Mathf.Clamp01(_k * 2.4f - i / (float)_fl.Count * 1.4f); _fl[i].localScale = Vector3.one * 1.05f * (e <= 0f ? 0f : 1f + 2.4f * Mathf.Pow(e - 1f, 3f) + 1.4f * Mathf.Pow(e - 1f, 2f)); } _arcM.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(_k * 1.4f - 0.3f) * (0.75f + 0.15f * Mathf.Sin(_t)))); if (cam != null) { var f = cam.transform.forward; f.y = 0f; if (f.sqrMagnitude > 0.01f) _root.localRotation = Quaternion.Slerp(_root.localRotation, Quaternion.LookRotation(f), dt * 2f); } }
        }
    }
}
