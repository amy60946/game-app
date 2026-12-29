using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Dal dal ağaçlar ve çalılar (23 Aralık 2026): ağ <see cref="TreeShape"/>'ten, dal resmi Env/leaf_pine ve Env/leaf_broad'dan, ışık Pofi/Leaf'ten.
    /// Eski pişmiş t_* modellerinin yerine geçer; adlar, yerler ve boylar aynı (island_v6_layout.json değişmedi). Her tür tek malzeme, her
    /// biçim tek ağ: binlerce dal, ağaç başına tek çizim.
    /// </summary>
    internal static class TreeMeshes
    {
        private static readonly Dictionary<int, Mesh> Meshes = new Dictionary<int, Mesh>();
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        /// <summary>Örgünün süs boyuna oranı (önceki modellerin boyu korunur).</summary>
        private static float Fit(TreeKind k) => k == TreeKind.Round ? 1.18f : k == TreeKind.Blossom ? 1.20f : k == TreeKind.Birch ? 1.16f : 1f;

        /// <summary>Gövde yarıçapı / süs boyu; kökler (TreeRoots) buna göre kalınlaşır. Gövdesi olmayan türde 0.</summary>
        public static float Trunk(string asset) => TreeShape.Of(asset, out var k) ? TreeShape.Trunk(k) * Fit(k) : 0f;

        public static Transform Create(string asset, Transform parent, float size, float yaw)
        {
            if (!TreeShape.Of(asset, out var k)) return null;
            var mat = Mat(asset, k); if (mat == null) return null;
            var seed = Mathf.Abs((int)(yaw * 97f) ^ (int)(size * 1013f)); var v = seed % TreeShape.Variants(k);
            var root = new GameObject(asset).transform; root.SetParent(parent, false);
            var full = Part("full", root, Get(k, v, false), mat, size * Fit(k), yaw); var far = Part("far", root, Get(k, v, true), mat, size * Fit(k), yaw);
            far.shadowCastingMode = ShadowCastingMode.Off;
            var g = root.gameObject.AddComponent<LODGroup>(); var bush = k == TreeKind.Bush;
            g.SetLODs(new[] { new LOD(bush ? 0.085f : 0.22f, new Renderer[] { full }), new LOD(bush ? 0.016f : 0.004f, new Renderer[] { far }) });
            g.RecalculateBounds();
            return root;
        }

        /// <summary>Bir öbek ağaç tek ağda (yer oyunlarının ormanı): uzaktan bakılan yerde ağaç başına çizim olmaz. Ağı çağıran bırakır.</summary>
        public static Mesh Cluster(Transform parent, string asset, IList<(Vector3 Pos, float Size, float Yaw)> at, bool low, bool shadow)
        {
            if (at.Count == 0 || !TreeShape.Of(asset, out var k)) return null; var mat = Mat(asset, k); if (mat == null) return null;
            var p = new List<Vector3>(); var nr = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var tr = new List<int>(); var org = at[0].Pos;
            for (var q = 0; q < at.Count; q++)
            {
                var d = TreeShape.Build(k, q % TreeShape.Variants(k), low); var b = p.Count; var rot = Quaternion.Euler(0f, at[q].Yaw, 0f); var s = at[q].Size * Fit(k); var o = at[q].Pos - org;
                for (var i = 0; i < d.Count; i++)
                {
                    p.Add(o + rot * new Vector3(d.V[i * 3], d.V[i * 3 + 1], d.V[i * 3 + 2]) * s); nr.Add(rot * new Vector3(d.N[i * 3], d.N[i * 3 + 1], d.N[i * 3 + 2]));
                    uv.Add(new Vector2(d.Uv[i * 2], d.Uv[i * 2 + 1])); c.Add(new Color(d.C[i * 4], d.C[i * 4 + 1], d.C[i * 4 + 2], d.C[i * 4 + 3]));
                }
                foreach (var i in d.T) tr.Add(b + i);
            }
            var m = new Mesh { name = asset + "_cluster" }; if (p.Count > 65000) m.indexFormat = IndexFormat.UInt32; m.SetVertices(p); m.SetNormals(nr); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(asset + "_cluster"); go.transform.SetParent(parent, false); go.transform.localPosition = org; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return m;
        }

        private static MeshRenderer Part(string name, Transform root, Mesh mesh, Material mat, float s, float yaw)
        {
            var go = new GameObject(name); var t = go.transform; t.SetParent(root, false); t.localRotation = Quaternion.Euler(0f, yaw, 0f); t.localScale = Vector3.one * s;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return r;
        }

        private static Mesh Get(TreeKind k, int variant, bool low)
        {
            var key = (int)k * 100 + variant * 2 + (low ? 1 : 0);
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            var d = TreeShape.Build(k, variant, low); var n = d.Count;
            var p = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n]; var c = new Color[n];
            for (var i = 0; i < n; i++)
            {
                p[i] = new Vector3(d.V[i * 3], d.V[i * 3 + 1], d.V[i * 3 + 2]); nr[i] = new Vector3(d.N[i * 3], d.N[i * 3 + 1], d.N[i * 3 + 2]);
                uv[i] = new Vector2(d.Uv[i * 2], d.Uv[i * 2 + 1]); c[i] = new Color(d.C[i * 4], d.C[i * 4 + 1], d.C[i * 4 + 2], d.C[i * 4 + 3]);
            }
            m = new Mesh { name = k + "_" + variant + (low ? "_far" : ""), vertices = p, normals = nr, uv = uv, colors = c };
            m.SetTriangles(d.T, 0); m.RecalculateBounds(); m.UploadMeshData(!low);      // uzak hâli okunur kalır: hücre ağı ondan örülür (FarCell)
            Meshes[key] = m; return m;
        }

        private static Material Mat(string asset, TreeKind k)
        {
            var key = asset == "t_pine_snow" ? asset : k.ToString();
            if (Mats.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Pofi/Leaf"); var needle = k == TreeKind.Pine || k == TreeKind.Cypress; var tex = Resources.Load<Texture2D>(needle ? "Env/leaf_pine" : "Env/leaf_broad");
            if (sh == null || tex == null) return null;
            m = new Material(sh) { name = "leaf_" + key }; m.SetTexture("_BaseMap", tex);
            var slope = Resources.Load<Texture2D>(needle ? "Nature/leaf_pine_n" : "Nature/leaf_broad_n"); if (slope != null) m.SetTexture("_LeafN", slope);
            if (!needle) { var b = Resources.Load<Texture2D>("Nature/birch"); var bn = Resources.Load<Texture2D>("Nature/birch_n"); if (b != null) m.SetTexture("_Birk", b); if (bn != null) m.SetTexture("_BirkN", bn); }
            if (asset == "t_pine_snow") m.SetFloat("_White", 1f);
            if (k == TreeKind.Birch) m.SetFloat("_Birch", 1f);
            if (k == TreeKind.Blossom) m.SetFloat("_Tone", 0.10f);
            if (k == TreeKind.Bush) m.SetFloat("_Tone", 0.28f);
            Mats[key] = m; return m;
        }
    }
}
