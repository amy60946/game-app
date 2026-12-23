using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Derenin görünen yüzü: iki su şeridi (gölden yara, yardan denize), aradaki şelale, yatağa serpilmiş taşlar, iki köprü. Su şeridi yatağı,
    /// suyu ve köpüğü tek çizimde gösterir (Pofi/Brook). Okti suya girince çevresinde halkalar açılır.
    /// </summary>
    public sealed class StreamView : MonoBehaviour
    {
        private static readonly int PetId = Shader.PropertyToID("_BrookPet");
        private MapWorld _w; private readonly List<Object> _own = new List<Object>(); private float _ring;

        public static StreamView Create(MapWorld w)
        {
            var st = w.Terrain.Stream; var sh = Shader.Find("Pofi/Brook"); if (st == null || sh == null || NatureMeshes.Mat == null) return null;
            var go = new GameObject("Stream"); go.transform.SetParent(w.transform, false); var v = go.AddComponent<StreamView>(); v._w = w;
            var mat = new Material(sh) { renderQueue = 2942 }; v._own.Add(mat);      // denizden (2940) hemen sonra: ağızda hep onun üstüne karışır
            var rng = new System.Random(12); var rocks = new List<(Vector3 p, float r, float y)>();
            foreach (var l in new[] { st.Upper, st.Lower }) v.Stones(l, rng, rocks);
            v.Ribbon(st.Upper, mat, rocks); v.Ribbon(st.Lower, mat, rocks);
            // taşlar tek ağ: su çizgisinin altı ıslak
            var all = new List<CombineInstance>(); var k = 0; var shapes = new Dictionary<int, Mesh>(); var level = new List<Vector2>();
            foreach (var (p, r, y) in rocks)
            {
                var kind = r > 0.26f ? RockKind.Boulder : RockKind.Pebble; var vr = k++ % 5; var key = vr + (kind == RockKind.Boulder ? 8 : 0);
                if (!shapes.TryGetValue(key, out var m)) shapes[key] = m = NatureMeshes.ToMesh(NatureShape.Stone(kind, vr, kind == RockKind.Boulder ? 2 : 1), "s", true);
                for (var q = 0; q < m.vertexCount; q++) level.Add(new Vector2(y + 0.05f, 0f));
                all.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(p - Vector3.up * (r * 0.32f), Quaternion.Euler(0f, k * 77f, 0f), Vector3.one * r) });
            }
            var mesh = new Mesh { name = "streamstones" }; mesh.indexFormat = IndexFormat.UInt32; mesh.CombineMeshes(all.ToArray(), true, true); mesh.SetUVs(1, level); mesh.UploadMeshData(true); v._own.Add(mesh); foreach (var m in shapes.Values) Destroy(m);
            var wet = new Material(NatureMeshes.Mat); wet.SetFloat("_Scale", 3.4f); wet.SetFloat("_Moss", 0.75f); wet.SetFloat("_WetUv", 1f); v._own.Add(wet); NatureMeshes.Put(v.transform, "stones", mesh, wet).shadowCastingMode = ShadowCastingMode.Off;
            Waterfall.Cascade(w, v.transform, new Vector3(st.Lip.X, st.Lip.Y, st.Lip.Z), new Vector2(0.05f, -1f), st.Lip.W * 2f, st.Pool.Y);
            foreach (var d in IslandTerrain.Decks)
            {
                var r = NatureMeshes.Put(v.transform, d.Rope ? "ropebridge" : "logbridge", NatureMeshes.Get(d.Rope ? "ropebridge" : "logbridge", () => d.Rope ? NatureShape.RopeBridge(d.Length, d.Width) : NatureShape.LogBridge(d.Length, d.Width)));
                r.transform.localPosition = new Vector3(d.X, d.Y + (d.Rope ? 0.02f : 0f), d.Z); r.transform.localRotation = Quaternion.Euler(0f, d.Yaw, Mathf.Atan(d.Slope) * Mathf.Rad2Deg);
            }
            Canyon(w, v.transform);
            return v;
        }

        /// <summary>Kanyonun iki yakası arasında, patikanın 4–5 m üstünde asılı halat köprü (süs: altından geçilir).</summary>
        private static void Canyon(MapWorld w, Transform parent)
        {
            Vector3 a = new Vector3(-13.6f, 0f, 15.4f), b = new Vector3(0.1f, 0f, 14.6f); a.y = w.Terrain.Height(a.x, a.z) + 0.12f; b.y = w.Terrain.Height(b.x, b.z) + 0.12f; if (Mathf.Abs(a.y - b.y) > 5f) return;
            var d = b - a; var len = new Vector2(d.x, d.z).magnitude; var r = NatureMeshes.Put(parent, "canyonbridge", NatureMeshes.Get("canyonbridge", () => NatureShape.RopeBridge(len, 1.4f)));
            r.transform.localPosition = (a + b) * 0.5f; r.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, 0f) * Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, len) * Mathf.Rad2Deg);
        }

        private void Stones(List<Stream.Sample> l, System.Random rng, List<(Vector3 p, float r, float y)> into)
        {
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (var i = 3; i < l.Count - 4; i++)
            {
                var steep = Mathf.Clamp01((l[i - 2].Y - l[i + 2].Y) / 0.45f); if (R(0f, 1f) > 0.40f + steep * 0.5f || l[i].Y < 0.86f) continue;      // kumsalda taş yok: yatak kum
                float dx = l[i + 1].X - l[i - 1].X, dz = l[i + 1].Z - l[i - 1].Z, q = 1f / Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dz * dz)); var side = R(-1.35f, 1.35f); var mid = Mathf.Abs(side) < 0.75f;
                var r = mid ? R(0.10f, 0.24f) + steep * 0.12f : R(0.14f, 0.36f); float x = l[i].X - dz * q * side * l[i].W, z = l[i].Z + dx * q * side * l[i].W;
                if (_w.Terrain.OnPlatform(x, z)) continue; into.Add((new Vector3(x, Mathf.Max(_w.Terrain.Baked.Field.Height(x, z), l[i].Y - r * 0.55f), z), r, l[i].Y));
            }
        }

        private void Ribbon(List<Stream.Sample> l, Material mat, List<(Vector3 p, float r, float y)> rocks)
        {
            const int C = 12; var f = _w.Terrain.Baked.Field; int n = l.Count; var v = new Vector3[n * (C + 1)]; var uv = new List<Vector4>(v.Length); var col = new Color[v.Length]; var tri = new int[(n - 1) * C * 6]; var t = 0;
            for (var i = 0; i < n; i++)
            {
                var a = l[Mathf.Max(0, i - 1)]; var b = l[Mathf.Min(n - 1, i + 1)]; float dx = b.X - a.X, dz = b.Z - a.Z; var q = 1f / Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dz * dz)); dx *= q; dz *= q;
                var drop = (a.Y - b.Y) * q; var fall = Mathf.Clamp01((drop - 0.10f) / 0.25f); var speed = Mathf.Clamp01(0.24f + drop * 2.2f + 0.22f * (1.1f - l[i].W));
                for (var c = 0; c <= C; c++)
                {
                    var u = c / (float)C * 2f - 1f; var hw = l[i].W + 0.62f; var s = u * hw; float x = l[i].X - dz * s, z = l[i].Z + dx * s; var g = f.Height(x, z); var y = Mathf.Max(l[i].Y, g + 0.015f); var k = i * (C + 1) + c;
                    // kıyının dışı arazinin üstüne yatar
                    var depth = l[i].Y - g; if (Mathf.Abs(s) > l[i].W) depth = Mathf.Min(depth, (l[i].W - Mathf.Abs(s)) * 0.5f); v[k] = new Vector3(x, y, z); uv.Add(new Vector4(s, l[i].S, l[i].Y < 2f ? Stream.Sandy(l[i].Y) : 0f, l[i].Y < 2f ? Stream.Mouth(l[i].Z) : 1f));
                    var st = 1f; foreach (var (p, r, _) in rocks) { float ex = p.x - x, ez = p.z - z; var e = ex * ex + ez * ez; if (e < 3f) st = Mathf.Min(st, Mathf.Max(0f, Mathf.Sqrt(e) - r)); }
                    var end = i < 3 && l[i].Y > 5f ? i / 3f : 1f;      // göle karışan uç
                    col[k] = new Color(Mathf.Clamp01(Mathf.Clamp(depth, -0.5f, 1f) * 0.5f + 0.5f), speed * (1f - 0.45f * u * u), fall * (1f - 0.3f * u * u), st) * new Color(1f, end, end, 1f);
                }
            }
            for (var i = 0; i < n - 1; i++) for (var c = 0; c < C; c++) { int a = i * (C + 1) + c, d = a + C + 1; tri[t++] = a; tri[t++] = a + 1; tri[t++] = d; tri[t++] = a + 1; tri[t++] = d + 1; tri[t++] = d; }
            var m = new Mesh { name = "stream", vertices = v, colors = col }; m.SetUVs(0, uv); m.triangles = tri; m.RecalculateBounds(); _own.Add(m);
            // üst yüzü yukarı baksın
            var nrm = Vector3.Cross(v[1] - v[0], v[C + 1] - v[0]); if (nrm.y < 0f) { for (var k = 0; k < tri.Length; k += 3) (tri[k + 1], tri[k + 2]) = (tri[k + 2], tri[k + 1]); m.triangles = tri; }
            var r0 = NatureMeshes.Put(transform, "water", m, mat); r0.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Update()
        {
            var pet = _w != null && _w.Walker != null ? _w.Walker.transform.position : Vector3.zero; var p = _w != null && _w.Walker != null ? _w.Local(pet) : Vector2.one * 999f;
            var on = _w != null && _w.Walker != null && _w.Terrain.InStream(p.x, p.y); _ring = Mathf.MoveTowards(_ring, on ? 1f : 0f, Time.deltaTime * 2.5f);
            Shader.SetGlobalVector(PetId, new Vector4(pet.x, pet.y, pet.z, _ring));
        }

        private void OnDestroy() { foreach (var o in _own) if (o != null) Destroy(o); Shader.SetGlobalVector(PetId, Vector4.zero); }
    }
}
