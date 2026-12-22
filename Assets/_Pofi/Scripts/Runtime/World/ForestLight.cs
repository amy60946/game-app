using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Orman havası (22 Aralık 2026, referans: "oyunun içindeymiş gibi"): ağaçların arasından süzülen ışık demetleri ve havada gezen polen.
    /// İki çizim, hesap ekran kartında (Pofi/Shaft); her karede çalışan kod yok.
    /// </summary>
    public static class ForestLight
    {
        public static Material Shafts, Motes, Mist;

        private static readonly List<Renderer> Layers = new List<Renderer>();
        /// <summary>Kuşbakışı haritada orman içi ışık, polen ve sis çizilmez.</summary>
        public static void Show(bool on) { foreach (var r in Layers) if (r != null) r.enabled = on; }

        public static void Create(MapWorld world, Flora flora)
        {
            Layers.Clear(); var sh = Shader.Find("Pofi/Shaft");
            if (sh == null || flora == null) return;
            var t = world.Terrain;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var k = new List<Vector3>(); var tri = new List<int>();
            void Quad(Vector3 at, float len, float half, float seed, float y0)
            {
                var b = v.Count;
                for (var i = 0; i < 4; i++) { v.Add(at); uv.Add(new Vector2(i % 2 == 0 ? -1f : 1f, i < 2 ? y0 : 1f)); k.Add(new Vector3(len, half, seed)); }
                tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b + 3);
            }
            var rnd = new System.Random(77); const float cell = 4.5f; var n = 0;
            for (var z = t.MinZ; z < t.MaxZ && n < 160; z += cell)
            for (var x = t.MinX; x < t.MaxX && n < 160; x += cell)
            {
                float px = x + (float)rnd.NextDouble() * cell, pz = z + (float)rnd.NextDouble() * cell; var roll = rnd.NextDouble();
                var len = 6.5f + (float)rnd.NextDouble() * 3f; var half = 0.35f + (float)rnd.NextDouble() * 0.75f; var seed = (float)rnd.NextDouble();
                var shade = flora.Shade(px, pz);
                if (shade < 0.45f || roll > 0.55 || t.PathDistance(px, pz) > 11f || t.BuildingAt(px, pz) != null) continue;
                Quad(new Vector3(px, t.Height(px, pz) - 0.2f, pz), len, half, seed, 0f); n++;
            }
            if (n > 0) Shafts = Layer(world, sh, "LightShafts", v, uv, k, tri, 0f, new Color(1f, 0.93f, 0.70f), 0.13f, false);
            // ağaç diplerinde ince sis: 12 m'lik gözde en çok iki şerit, yakına gelince söner
            v.Clear(); uv.Clear(); k.Clear(); tri.Clear(); n = 0;
            for (var z = t.MinZ; z < t.MaxZ && n < 90; z += 8.5f)
            for (var x = t.MinX; x < t.MaxX && n < 90; x += 8.5f)
            {
                float px = x + (float)rnd.NextDouble() * 8.5f, pz = z + (float)rnd.NextDouble() * 8.5f, wide = 3.2f + (float)rnd.NextDouble() * 3f, tall = 0.9f + (float)rnd.NextDouble() * 0.9f, seed = (float)rnd.NextDouble();
                var wet = t.InStream(px, pz) || t.InLake(px, pz); if ((flora.Shade(px, pz) < 0.40f && !wet) || t.BuildingAt(px, pz) != null || t.Height(px, pz) < 0.6f) continue;
                Quad(new Vector3(px, t.Height(px, pz) - 0.15f, pz), wide, tall, seed, 0f); n++;
            }
            if (n > 0) Mist = Layer(world, sh, "ForestMist", v, uv, k, tri, 2f, new Color(0.88f, 0.95f, 0.93f), 0.30f, false);
            v.Clear(); uv.Clear(); k.Clear(); tri.Clear();
            for (var i = 0; i < 70; i++)
                Quad(new Vector3((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble()), (float)rnd.NextDouble(), 0f, (float)rnd.NextDouble(), -1f);
            Motes = Layer(world, sh, "Motes", v, uv, k, tri, 1f, new Color(1f, 0.96f, 0.80f), 0.55f, true);
            Motes.SetFloat("_FloorY", world.transform.position.y + IslandTerrain.SeaLevel + 0.1f);
        }

        private static Material Layer(MapWorld world, Shader sh, string name, List<Vector3> v, List<Vector2> uv, List<Vector3> k, List<int> tri, float kind, Color c, float power, bool around)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, k); mesh.SetTriangles(tri, 0);
            // köşeler gölgelendiricide yer değiştirir: sınır payı (demette boy kadar, polende her yer) olmazsa kenarda kaybolur
            var b = mesh.bounds; if (around) b = new Bounds(Vector3.zero, Vector3.one * 4000f); else b.Expand(24f);
            mesh.bounds = b;
            var m = new Material(sh); m.SetColor("_Color", c); m.SetFloat("_Power", power); m.SetFloat("_Kind", kind); m.SetFloat("_Dst", kind > 1.5f ? 10f : 1f);
            var go = new GameObject(name);
            go.transform.SetParent(world.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.AddComponent<Owned>().Set(mesh, m); Layers.Add(mr);
            return m;
        }

        /// <summary>Kodla üretilen ağ ve malzemeyi nesneyle birlikte bırakır.</summary>
        private sealed class Owned : MonoBehaviour
        {
            private Object[] _o;
            public void Set(params Object[] o) => _o = o;
            private void OnDestroy() { if (_o != null) foreach (var x in _o) if (x != null) Destroy(x); }
        }
    }

    /// <summary>
    /// Gölün aynası (22 Aralık 2026): Okti göle ilk yaklaştığında çevre bir kez küp resme çekilir (256 px, karelere bölünmüş), su onu yansıtır.
    /// Sürekli ikinci çizim yok; çekilemezse su eskisi gibi yalnız gökyüzü rengini yansıtır.
    /// </summary>
    public sealed class LakeMirror : MonoBehaviour
    {
        private const float Near = 42f;
        private MapWorld _world;
        private Material _water;
        private ReflectionProbe _probe;
        private int _id = -1;
        private float _wait, _k, _radius;
        private bool _was, _set;

        private void OnDestroy() { if (_set) QualitySettings.realtimeReflectionProbes = _was; }

        public static void Create(MapWorld world, Material water, Vector3 at, float radius)
        {
            var go = new GameObject("LakeMirror");
            go.transform.SetParent(world.transform, true);
            go.transform.position = at;
            var m = go.AddComponent<LakeMirror>();
            m._world = world; m._water = water; m._radius = radius;
        }

        private void Update()
        {
            if (_probe == null)
            {
                if (_world.Walker == null) return;
                var at = transform.position; var p = _world.Walker.transform.position;
                if ((new Vector2(at.x, at.z) - new Vector2(p.x, p.z)).sqrMagnitude > Near * Near) return;
                _wait += Time.deltaTime;
                if (_wait < 0.6f) return;                              // çevredeki bitkiler ve süsler kurulsun
                _was = QualitySettings.realtimeReflectionProbes; _set = true;
                QualitySettings.realtimeReflectionProbes = true;
                _probe = gameObject.AddComponent<ReflectionProbe>();
                _probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                _probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
                _probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
                _probe.resolution = 256; _probe.hdr = false; _probe.shadowDistance = 0f;
                _probe.nearClipPlane = 0.5f; _probe.farClipPlane = 140f;
                _probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
                _probe.size = Vector3.one * 2f;                       // yalnız gölün resmi: başka nesnelerin ışığını değiştirmesin
                _id = _probe.RenderProbe();
                return;
            }
            if (_id < 0 || !_probe.IsFinishedRendering(_id)) return;
            var tex = _probe.realtimeTexture != null ? _probe.realtimeTexture : _probe.texture;
            if (tex == null || _water == null) { enabled = false; return; }
            if (_k <= 0f)
            {
                _water.SetTexture("_EnvCube", tex);
                var at = transform.position; _water.SetVector("_EnvAt", new Vector4(at.x, at.y, at.z, _radius));
            }
            _k = Mathf.MoveTowards(_k, 1f, Time.deltaTime);
            _water.SetFloat("_Reflect", 0.8f * _k);
            if (_k >= 1f) enabled = false;
        }
    }
}
