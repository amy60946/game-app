using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Kodla örülen kaya, sarılan kök, kütük ve köprüler (<see cref="NatureShape"/>, Pofi/Nature). Aynı biçim bir kez örülür, hepsi tek
    /// malzemeyi paylaşır. Eski pişmiş r_* kayalarının yerine geçer; yerler ve boylar aynı.
    /// </summary>
    internal static class NatureMeshes
    {
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Material _mat;

        public static Material Mat
        {
            get
            {
                if (_mat != null) return _mat; var sh = Shader.Find("Pofi/Nature"); if (sh == null) return null;
                return _mat = new Material(sh) { name = "nature" };
            }
        }

        private static Material _bleached;

        /// <summary>Güneşte ve tuzlu suda ağarmış ağaç (sürüklenmiş odun).</summary>
        private static Material Bleached
        {
            get { if (_bleached == null && Mat != null) { _bleached = new Material(Mat) { name = "nature_bleached" }; _bleached.SetFloat("_Bleach", 0.85f); } return _bleached; }
        }

        public static Mesh ToMesh(TreeMesh d, string name, bool keep = false)
        {
            var n = d.Count; var p = new Vector3[n]; var nr = new Vector3[n]; var uv = new Vector2[n]; var c = new Color[n];
            for (var i = 0; i < n; i++)
            {
                p[i] = new Vector3(d.V[i * 3], d.V[i * 3 + 1], d.V[i * 3 + 2]); nr[i] = new Vector3(d.N[i * 3], d.N[i * 3 + 1], d.N[i * 3 + 2]);
                uv[i] = new Vector2(d.Uv[i * 2], d.Uv[i * 2 + 1]); c[i] = new Color(d.C[i * 4], d.C[i * 4 + 1], d.C[i * 4 + 2], d.C[i * 4 + 3]);
            }
            var m = new Mesh { name = name, vertices = p, normals = nr, uv = uv, colors = c }; if (n > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetTriangles(d.T, 0); m.RecalculateBounds(); if (!keep) m.UploadMeshData(true); return m;
        }

        public static Mesh Get(string key, System.Func<TreeMesh> make)
        {
            if (Meshes.TryGetValue(key, out var m) && m != null) return m;
            return Meshes[key] = ToMesh(make(), key, key.EndsWith("far"));      // uzak hâli okunur kalır (FarCell)
        }

        public static MeshRenderer Put(Transform parent, string name, Mesh mesh, Material mat = null)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat != null ? mat : Mat; return r;
        }

        /// <summary>Tek kaya; yakın ve uzak hâli. <paramref name="radius"/>: yatay yarıçap (m).</summary>
        public static Transform Stone(Transform parent, RockKind k, int variant, float radius, float yaw)
        {
            if (Mat == null) return null; var small = k == RockKind.Pebble;
            var root = new GameObject("rock_" + k).transform; root.SetParent(parent, false);
            var full = Put(root, "full", Get($"rock{k}{variant}", () => NatureShape.Stone(k, variant, small ? 2 : 3))); var far = Put(root, "far", Get($"rock{k}{variant}far", () => NatureShape.Stone(k, variant, small ? 1 : 2)));
            foreach (var r in new[] { full, far }) { r.transform.localScale = Vector3.one * radius; r.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); }
            far.shadowCastingMode = ShadowCastingMode.Off; if (small) full.shadowCastingMode = ShadowCastingMode.Off;
            var g = root.gameObject.AddComponent<LODGroup>(); g.SetLODs(new[] { new LOD(small ? 0.05f : 0.12f, new Renderer[] { full }), new LOD(small ? 0.012f : 0.010f, new Renderer[] { far }) }); g.RecalculateBounds();
            return root;
        }

        /// <summary>Manzaranın önünde sivri kaya durmasın: aynı kaya, alçak kalıba düşen yönle.</summary>
        public static float LowYaw(string asset, float size, float yaw)
        {
            for (var i = 0; i < 12; i++, yaw += 1.37f) if (!NatureShape.Of(asset, size, Mathf.Abs((int)(yaw * 97f) ^ (int)(size * 1013f)), out var k) || k != RockKind.Spire) break; return yaw;
        }

        /// <summary>Yerleşimdeki r_* süsü (yoksa null).</summary>
        public static Transform Prop(string asset, Transform parent, float size, float yaw)
        {
            var seed = Mathf.Abs((int)(yaw * 97f) ^ (int)(size * 1013f));
            if (asset == "p_log_v6") return Timber(parent, seed % 4, 3f, 0.34f, yaw, size);      // ateş başındaki oturma kütükleri
            if (asset == "p_driftwood") return Bleached == null ? null : Scaled(Put(parent, asset, Get("drift" + seed % 3, () => NatureShape.Driftwood(seed % 3)), Bleached).transform, yaw, size);
            if (asset == "p_stump_v6") return Mat == null ? null : Scaled(Put(parent, "stump", Get("stump" + seed % 4, () => NatureShape.Stump(seed % 4))).transform, yaw, size);
            return NatureShape.Of(asset, size, seed, out var k) ? Stone(parent, k, seed / 5 % 5, size * (k == RockKind.Spire ? 0.80f : 0.64f), yaw) : null;
        }

        /// <summary>Toplanan kütük: adadaki dev kütüklerle aynı kabuk ve halkalar. Kökün ölçeği <paramref name="scale"/>.</summary>
        public static Transform Timber(Transform parent, int variant, float length, float girth, float yaw, float scale = 1f)
        {
            if (Mat == null) return null; var root = new GameObject("timber").transform; root.SetParent(parent, false); root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Put(root, "log", Get("timber" + variant + "_" + (int)(length * 10f), () => NatureShape.Log(variant, length, girth))); root.localScale = Vector3.one * scale; return root;
        }

        private static Transform Scaled(Transform t, float yaw, float scale) { t.localRotation = Quaternion.Euler(0f, yaw, 0f); t.localScale = Vector3.one * scale; return t; }

        public static Transform BounceShroom(Transform parent)
        {
            if (Mat == null) return null; return Put(parent, "shroom", Get("bounceshroom", NatureShape.BounceShroom)).transform;
        }

        public static Transform Wild(Transform parent, WildSpot w)
        {
            if (Mat == null) return null; MeshRenderer r;
            if (w.Kind == WildKind.RootedRock) { r = Put(parent, "rooted", Get("rooted" + w.Variant, () => NatureShape.Rooted(w.Variant, 1.7f))); r.transform.localScale = Vector3.one * (w.Size / 1.7f); }
            else if (w.Kind == WildKind.GiantLog) { r = Put(parent, "log", Get("log" + w.Variant, () => NatureShape.Log(w.Variant, 6.5f, 6.5f * Wilds.LogGirth))); r.transform.localScale = Vector3.one * (w.Size / 6.5f); }
            else if (w.Kind == WildKind.Mushrooms) { r = Put(parent, "mushrooms", Get("mush" + w.Variant, () => NatureShape.Mushrooms(w.Variant))); r.transform.localScale = Vector3.one * w.Size; r.shadowCastingMode = ShadowCastingMode.Off; }
            else return null;
            r.transform.localRotation = Quaternion.Euler(0f, w.Yaw, 0f); return r.transform;
        }
    }
}
