using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Ağaç kökleri (22 Aralık 2026, referans: "ağaç yere saplanmış direk gibi durmasın"): gövdeden çıkıp toprağa giren kıvrımlı kökler.
    /// Arazi eğimini izler. Aynı hücrenin (24 m) bütün kökleri tek ağdır; hücreyle birlikte açılıp kapanır.
    /// </summary>
    internal static class TreeRoots
    {
        private static readonly Dictionary<Transform, List<PropSpot>> Cells = new Dictionary<Transform, List<PropSpot>>();

        /// <summary>Gövde yarıçapı / süs boyu; kökü olmayan türde 0.</summary>
        private static float Trunk(string asset) => TreeMeshes.Trunk(asset);

        public static bool Has(string asset) => asset != null && Trunk(asset) > 0f;

        public static void Collect(Transform cell, PropSpot p)
        {
            if (!Cells.TryGetValue(cell, out var list)) Cells[cell] = list = new List<PropSpot>();
            list.Add(p);
        }

        public static void Build(MapWorld world, List<Object> owned)
        {
            var bark = PetModels.NewMaterial(new Color(0.415f, 0.286f, 0.20f), 0.08f);       // ağaç dokularının gövde rengi (ölçüldü)
            if (Look.ToonShader != null) { bark.shader = Look.ToonShader; bark.SetColor("_BaseColor", new Color(0.415f, 0.286f, 0.20f)); bark.SetFloat("_Rim", 0.2f); bark.SetShaderPassEnabled("SRPDefaultUnlit", false); }
            if (bark.HasProperty("_Bark")) bark.SetFloat("_Bark", 2f);
            if (bark.HasProperty("_Env")) bark.SetFloat("_Env", 1f);
            owned.Add(bark);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var foot = new List<Vector2>(); var grain = new List<Vector2>();
            foreach (var kv in Cells)
            {
                if (kv.Key == null) continue;
                v.Clear(); n.Clear(); t.Clear(); foot.Clear(); grain.Clear();
                foreach (var p in kv.Value)
                {
                    Tree(world, kv.Key, p, v, n, t, grain);
                    // uv = ağacın ayak noktası: ağaç kamera önünde solunca kökü de solar (CameraClear, _PofiRootFade)
                    var w = kv.Key.TransformPoint(new Vector3(p.X, 0f, p.Z) - kv.Key.localPosition);
                    while (foot.Count < v.Count) foot.Add(new Vector2(w.x, w.z));
                }
                if (t.Count == 0) continue;
                var mesh = new Mesh { name = "Roots" };
                if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, foot); mesh.SetUVs(1, grain); mesh.SetTriangles(t, 0); mesh.UploadMeshData(true);
                owned.Add(mesh);
                var go = new GameObject("roots");
                go.transform.SetParent(kv.Key, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bark; mr.receiveShadows = true;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Cells.Clear();
        }

        private static void Tree(MapWorld world, Transform cell, PropSpot p, List<Vector3> v, List<Vector3> n, List<int> t, List<Vector2> grain)
        {
            var terrain = world.Terrain; var r = Mathf.Clamp(Trunk(p.Asset) * p.Size, 0.12f, 0.75f);
            var rnd = new System.Random((int)(p.X * 131f) ^ (int)(p.Z * 57f));
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var origin = cell.localPosition; var groundY = float.IsNaN(p.Y) ? terrain.Height(p.X, p.Z) : p.Y;
            var count = r > 0.35f ? 7 : 5; var turn = R(0f, 6.28f);
            const int seg = 6, ring = 5;
            for (var k = 0; k < count; k++)
            {
                var a = turn + (k + R(-0.28f, 0.28f)) * Mathf.PI * 2f / count;
                var len = r * R(2.4f, 4.6f); var bend = R(-0.9f, 0.9f); var rad0 = r * R(0.30f, 0.46f); var lift = r * R(0.7f, 1.35f);
                var pos = new Vector2(p.X, p.Z) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.55f;
                var i0 = v.Count; var run = k * 1.7f + p.X * 0.37f; var was = Vector3.zero;      // damar kökün boyunca akar (enine, boyuna metre): dik inen yerde çizgi çizgi görünüyordu
                for (var i = 0; i <= seg; i++)
                {
                    var s = i / (float)seg; var ang = a + bend * s * s + 0.22f * Mathf.Sin(s * 7f + k);
                    var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    var rad = Mathf.Lerp(rad0, r * 0.05f, Mathf.Pow(s, 0.7f));
                    var h = Mathf.Lerp(terrain.Height(pos.x, pos.y), groundY, (1f - s) * 0.5f);
                    // gövdede yukarıdan başlar, hızla yere iner, ucu toprağa gömülür; arada hafif kabarır
                    var y = h + lift * Mathf.Pow(1f - s, 3f) + rad * 0.25f * (1f - s) + 0.05f * r * Mathf.Sin(s * 9f + k) * (1f - s) - 0.06f * s;
                    var side = new Vector3(-d.y, 0f, d.x); var fwd = new Vector3(d.x, 0f, d.y);
                    var steep = Mathf.Clamp01(1f - s * 2.2f); var top = (Vector3.up + fwd * steep * 1.2f).normalized;
                    var c = new Vector3(pos.x, y, pos.y) - origin;
                    if (i > 0) run += Vector3.Distance(c, was); was = c;
                    for (var q = 0; q < ring; q++)
                    {
                        var th = Mathf.Lerp(-0.62f, 0.62f, q / (ring - 1f)) * Mathf.PI;      // alt yarı yok: toprağın içinde
                        var o = side * Mathf.Sin(th) + top * Mathf.Cos(th);
                        v.Add(c + new Vector3(o.x * rad, o.y * rad * 1.15f, o.z * rad)); n.Add(o); grain.Add(new Vector2(th * rad + k * 0.9f, run));
                    }
                    pos += d * len / seg;
                }
                for (var i = 0; i < seg; i++)
                for (var q = 0; q < ring - 1; q++)
                {
                    int x = i0 + i * ring + q, y1 = x + ring;
                    t.Add(x); t.Add(x + 1); t.Add(y1); t.Add(x + 1); t.Add(y1 + 1); t.Add(y1);
                }
            }
        }
    }
}
