using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gölün arkasındaki 9 m'lik yardan dökülen şelale (22 Aralık 2026). Şerit ağ araziden hesaplanır: dudaktan serbest düşer, kayaya
    /// değerse kayayı izler, göle iner. Dipte halkalar ve sis öbekleri; yalnız Okti yakınken çalışır.
    /// </summary>
    public sealed class Waterfall : MonoBehaviour
    {
        private const float Angle = 97f, Width = 3.4f, Near = 45f;
        private Vector3 _foot, _side, _in;
        private float _ring, _mist;
        private Mesh _mesh;
        private Material _mat;

        public static Waterfall Create(MapWorld world, BakedLayout.LakeDef lake)
        {
            var sh = Shader.Find("Pofi/Fall");
            var t = world.Terrain;
            var rad = Angle * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)); var side = new Vector2(-dir.y, dir.x);
            var shore = t.LakeShore(rad);
            if (sh == null || shore <= 0f) return null;
            float H(float d, float s) => t.Height(lake.X + dir.x * d + side.x * s, lake.Z + dir.y * d + side.y * s);
            // dudak: kıyıdan dışarı doğru yarın düzleştiği ilk yer
            var lip = shore + 2f;
            while (lip < shore + 8f && H(lip + 0.5f, 0f) - H(lip, 0f) > 0.25f) lip += 0.25f;
            var top = H(lip, 0f);
            if (top - lake.Level < 4f) return null;
            const int cols = 10; const float step = 0.2f;
            var start = lip + 3f; var end = shore - 1.6f;
            var rows = Mathf.CeilToInt((start - end) / step) + 1;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tri = new List<int>();
            var len = new float[cols + 1]; var prev = new Vector3[cols + 1];
            for (var r = 0; r < rows; r++)
            {
                var d = Mathf.Max(end, start - r * step);
                for (var c = 0; c <= cols; c++)
                {
                    var u = c / (float)cols;
                    var w = Width * (d > lip ? Mathf.Lerp(0.8f, 1f, 1f - (d - lip) / 3f) : Mathf.Lerp(1f, 1.25f, (lip - d) / (lip - end)));
                    var s = (u - 0.5f) * w;
                    var ground = H(d, s) + 0.14f;
                    var x = lip - d;
                    var free = x <= 0f ? -99f : top + 0.14f - 1.15f * x * x;                    // serbest düşüş eğrisi
                    var y = Mathf.Max(Mathf.Max(ground, free), lake.Level + 0.03f);
                    y += (1f - Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2f)) * 0.12f;                   // ortası hafif bombeli
                    var p = new Vector3(lake.X + dir.x * d + side.x * s, y, lake.Z + dir.y * d + side.y * s);
                    if (r > 0) len[c] += Vector3.Distance(p, prev[c]);
                    prev[c] = p; v.Add(p); uv.Add(new Vector2(u, len[c]));
                    col.Add(new Color(1f - Mathf.Clamp01((y - lake.Level) / 1.6f), Mathf.Clamp01((d - lip - 1.6f) / 1.4f), 0f, 1f));
                }
            }
            for (var r = 0; r < rows - 1; r++)
            for (var c = 0; c < cols; c++)
            {
                var a = r * (cols + 1) + c;
                tri.Add(a); tri.Add(a + 1); tri.Add(a + cols + 1); tri.Add(a + 1); tri.Add(a + cols + 2); tri.Add(a + cols + 1);
            }
            var go = new GameObject("Waterfall");
            go.transform.SetParent(world.transform, false);
            var f = go.AddComponent<Waterfall>();
            f._mesh = new Mesh { name = "waterfall" };
            f._mesh.SetVertices(v); f._mesh.SetUVs(0, uv); f._mesh.SetColors(col); f._mesh.SetTriangles(tri, 0); f._mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = f._mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = f._mat = new Material(sh);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            f._side = new Vector3(side.x, 0f, side.y); f._in = new Vector3(-dir.x, 0f, -dir.y);
            var fd = shore - 0.9f;
            f._foot = new Vector3(lake.X + dir.x * fd, lake.Level, lake.Z + dir.y * fd);
            // dudağın ve dibin iki yanında kayalar: su yarığın içinden geliyor gibi
            foreach (var (d, s, size) in new[] { (lip + 0.3f, -2.3f, 1.9f), (lip + 0.4f, 2.4f, 1.7f), (shore - 0.2f, -2.7f, 1.6f), (shore - 0.1f, 2.8f, 1.9f), (shore - 1.5f, 1.9f, 0.9f), (shore - 1.7f, -1.7f, 0.7f) })
            {
                var rock = RealAssets.EnvFootprint(size > 1.65f ? "r_boulder" : "r_boulder_b", go.transform, size, s * 140f + size * 77f);
                if (rock != null) rock.localPosition += new Vector3(lake.X + dir.x * d + side.x * s, Mathf.Max(H(d, s), lake.Level - 0.35f) - size * 0.15f, lake.Z + dir.y * d + side.y * s);
            }
            return f;
        }

        /// <summary>Derenin yardan sahile dökülüşü: dudaktan serbest düşüş eğrisi, yar yüzüne değdiği yerde kayanın üstünden akar.</summary>
        public static Waterfall Cascade(MapWorld world, Transform parent, Vector3 lip, Vector2 dir, float width, float pool)
        {
            var sh = Shader.Find("Pofi/Fall"); if (sh == null) return null; dir.Normalize(); var side = new Vector2(-dir.y, dir.x); var t = world.Terrain;
            const int cols = 8; const float step = 0.12f; var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color>(); var tri = new List<int>(); var len = new float[cols + 1]; var prev = new Vector3[cols + 1]; var rows = 0;
            for (var d = -0.9f; d < 5f; d += step)
            {
                var low = 0f;
                for (var c = 0; c <= cols; c++)
                {
                    var u = c / (float)cols; var s = (u - 0.5f) * width * Mathf.Lerp(0.92f, 1.22f, Mathf.Clamp01(d / 2.4f)); float x = lip.x + dir.x * d + side.x * s, z = lip.z + dir.y * d + side.y * s;
                    var y = Mathf.Max(d <= 0f ? lip.y + 0.02f : lip.y + 0.02f - 1.25f * d * d, Mathf.Max(t.Baked.Field.Height(x, z) + 0.10f, pool + 0.03f)) + (1f - Mathf.Pow(Mathf.Abs(u * 2f - 1f), 2f)) * 0.07f;
                    var p = new Vector3(x, y, z); if (rows > 0) len[c] += Vector3.Distance(p, prev[c]); prev[c] = p; v.Add(p); uv.Add(new Vector2(u, len[c])); low = Mathf.Max(low, y);
                    col.Add(new Color(1f - Mathf.Clamp01((y - pool) / 1.1f), Mathf.Clamp01(-d / 0.8f), 0f, 1f));
                }
                rows++; if (low < pool + 0.16f) break;
            }
            for (var r = 0; r < rows - 1; r++) for (var c = 0; c < cols; c++) { var a = r * (cols + 1) + c; tri.Add(a); tri.Add(a + cols + 1); tri.Add(a + 1); tri.Add(a + 1); tri.Add(a + cols + 1); tri.Add(a + cols + 2); }
            var go = new GameObject("Cascade"); go.transform.SetParent(parent, false); var f = go.AddComponent<Waterfall>(); f._mesh = new Mesh { name = "cascade" };
            f._mesh.SetVertices(v); f._mesh.SetUVs(0, uv); f._mesh.SetColors(col); f._mesh.SetTriangles(tri, 0); f._mesh.RecalculateBounds(); go.AddComponent<MeshFilter>().sharedMesh = f._mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = f._mat = new Material(sh); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            f._side = new Vector3(side.x, 0f, side.y) * 0.5f; f._in = new Vector3(dir.x, 0f, dir.y); f._foot = v[v.Count - 1 - cols / 2]; f._foot.y = pool; return f;
        }

        private void Update()
        {
            var cam = Camera.main;
            if (cam == null || UI.Theme.ReduceMotion) return;
            var foot = transform.TransformPoint(_foot);
            if ((cam.transform.position - foot).sqrMagnitude > Near * Near) return;
            if ((_ring -= Time.deltaTime) <= 0f)
            {
                _ring = 0.55f;
                Ripple.Quiet(foot + _in * 0.4f + _side * Random.Range(-1.3f, 1.3f), Random.Range(0.6f, 1f), 0.4f);
            }
            if ((_mist -= Time.deltaTime) <= 0f)
            {
                _mist = 0.3f;
                Puff.Mist(foot + _side * Random.Range(-1.5f, 1.5f));
            }
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_mat != null) Destroy(_mat); }
    }
}
