using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Uzak hücre (23 Aralık 2026): bir hücredeki ağaç ve kayaların uzak hâli tek ağda çizilir. Uzaktaki her ağaç ayrı çizilince evin önünden bakışta
    /// 300'den çok çizim yalnız onlara gidiyordu. Yaklaşınca hücre tek tek ağaçlara döner; görünüş aynıdır (aynı ağ, aynı ton, aynı rüzgâr).
    /// </summary>
    internal sealed class FarCell
    {
        private const float Half = PropCuller.CellSize * 0.7072f;
        /// <summary>Son görünüm eşiği bundan yakın olan ufaklar (çalı, küçük kaya) ayrı ağda: eskisi gibi uzakta kaybolurlar.</summary>
        private const float Tiny = 135f;
        private sealed class Part { public Vector3[] V, N; public Vector2[] Uv, Uv2; public Color32[] C; public int[] T; }
        private sealed class Batch { public Material Mat; public bool Leaf; public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(), Root = new List<Vector3>(), Kind = new List<Vector3>(); public readonly List<Vector2> Uv = new List<Vector2>(), Uv2 = new List<Vector2>(); public readonly List<Color32> C = new List<Color32>(); public readonly List<int> T = new List<int>(); }

        private static readonly Dictionary<Mesh, Part> Parts = new Dictionary<Mesh, Part>();
        private static readonly Dictionary<string, Material> Leaves = new Dictionary<string, Material>();

        private readonly Transform _cell; private readonly List<GameObject> _own = new List<GameObject>(), _off = new List<GameObject>(), _merged = new List<GameObject>(), _tiny = new List<GameObject>(); private readonly List<Quaternion> _rest = new List<Quaternion>(); private readonly List<Mesh> _meshes = new List<Mesh>();
        private float _size, _tinyEnd; private bool _scanned, _baked, _far;

        public FarCell(Transform cell) { _cell = cell; }

        /// <summary>Hücrenin tamamı uzak görünüm eşiğinin ötesinde mi? Dönen: henüz örülmediyse örülmesi gerekir.</summary>
        public bool Tick(Vector3 camLocal, float tan, float bias)
        {
            if (!_scanned) Scan(); if (_own.Count < 4) return false;
            var d = (camLocal - _cell.localPosition).magnitude - Half; var need = _size * bias / (2f * tan); var far = d > (_far ? need * 0.94f : need);      // sınırda gidip gelmesin
            if (far && !_baked) return true; if (far != _far) Swap(far); var near = _far && d < _tinyEnd * bias / (2f * tan); foreach (var g in _tiny) if (g.activeSelf != near) g.SetActive(near); return false;
        }

        private static bool Usable(LODGroup g, out MeshRenderer far, out LOD[] l)
        {
            far = null; l = g.GetLODs(); if (l.Length != 2 || l[1].renderers.Length != 1) return false; far = l[1].renderers[0] as MeshRenderer; if (far == null || far.sharedMaterial == null) return false;
            var f = far.GetComponent<MeshFilter>(); return f != null && f.sharedMesh != null && (f.sharedMesh.isReadable || Parts.ContainsKey(f.sharedMesh)) && far.sharedMaterial.shader.name is "Pofi/Leaf" or "Pofi/Nature";
        }

        private void Scan()
        {
            _scanned = true;
            foreach (var g in _cell.GetComponentsInChildren<LODGroup>(false))
            {
                if (!Usable(g, out _, out var l)) continue; var s = g.size * g.transform.lossyScale.y; var end = s / l[1].screenRelativeTransitionHeight; if (end < 62f) continue;      // ufak taş uzakta zaten çizilmez
                _own.Add(g.gameObject); _rest.Add(g.transform.localRotation); if (end < Tiny) _tinyEnd = Mathf.Max(_tinyEnd, end); _size = Mathf.Max(_size, s / l[0].screenRelativeTransitionHeight);
            }
        }

        public void Bake()
        {
            _baked = true; var by = new Dictionary<string, Batch>(); var inv = _cell.worldToLocalMatrix;
            for (var n = 0; n < _own.Count; n++)
            {
                var go = _own[n]; if (go == null || !go.activeSelf) continue; var lod = go.GetComponent<LODGroup>(); if (!Usable(lod, out var far, out var ls)) continue; var tiny = lod.size * go.transform.lossyScale.y / ls[1].screenRelativeTransitionHeight < Tiny; var src = far.sharedMaterial; var leaf = src.shader.name == "Pofi/Leaf"; var tex = leaf ? src.GetTexture("_BaseMap") : null;
                var mat = leaf ? "leaf_" + (tex != null ? tex.name : "") : "m" + src.GetInstanceID(); var key = tiny ? mat + "|" : mat; if (!by.TryGetValue(key, out var b)) by[key] = b = new Batch { Leaf = leaf, Mat = leaf ? LeafMat(mat, src) : src };
                var m = far.GetComponent<MeshFilter>().sharedMesh; if (!Parts.TryGetValue(m, out var p)) Parts[m] = p = new Part { V = m.vertices, N = m.normals, Uv = m.uv, Uv2 = m.uv2, C = m.colors32, T = m.triangles }; if (m.isReadable) m.UploadMeshData(true);      // işlemci kopyası artık burada
                // o anda sallanıyorsa dik hâliyle örülür
                var now = go.transform.localRotation; go.transform.localRotation = _rest[n]; var mx = inv * far.transform.localToWorldMatrix; go.transform.localRotation = now; var root = mx.MultiplyPoint3x4(Vector3.zero); var at = b.V.Count;
                var kind = leaf ? new Vector3(src.GetFloat("_Tone") + (src.GetFloat("_Foliage") > 0.5f ? 10f : 0f), src.GetFloat("_Birch"), src.GetFloat("_White")) : Vector3.zero;
                for (var i = 0; i < p.V.Length; i++)
                {
                    b.V.Add(mx.MultiplyPoint3x4(p.V[i])); b.N.Add(mx.MultiplyVector(p.N[i]).normalized); b.Uv.Add(p.Uv[i]); b.C.Add(p.C[i]);
                    if (leaf) { b.Root.Add(root); b.Kind.Add(kind); } else b.Uv2.Add(p.Uv2 != null && p.Uv2.Length > i ? p.Uv2[i] : Vector2.zero);
                }
                foreach (var i in p.T) b.T.Add(at + i);
            }
            foreach (var kv in by)
            {
                var b = kv.Value; var m = new Mesh { name = "far_" + kv.Key }; if (b.V.Count > 65000) m.indexFormat = IndexFormat.UInt32; m.SetVertices(b.V); m.SetNormals(b.N); m.SetUVs(0, b.Uv); m.SetColors(b.C);
                if (b.Leaf) { m.SetUVs(1, b.Root); m.SetUVs(2, b.Kind); } else m.SetUVs(1, b.Uv2);
                m.SetTriangles(b.T, 0); m.RecalculateBounds(); m.UploadMeshData(true); _meshes.Add(m);
                var go = new GameObject(m.name); go.transform.SetParent(_cell, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = b.Mat; r.shadowCastingMode = ShadowCastingMode.Off; go.SetActive(false); (kv.Key.EndsWith("|") ? _tiny : _merged).Add(go);
            }
        }

        private void Swap(bool far)
        {
            _far = far; foreach (var g in _merged) g.SetActive(far); if (!far) foreach (var g in _tiny) g.SetActive(false);
            if (far) { _off.Clear(); foreach (var g in _own) if (g != null && g.activeSelf) { g.SetActive(false); _off.Add(g); } }
            else { foreach (var g in _off) if (g != null) g.SetActive(true); _off.Clear(); }
        }

        /// <summary>Türe özgü ton, huş kabuğu, kar ve sonbahar dönüşü köşelerde taşınır: aynı yaprak resmini kullanan bütün türler tek malzeme.</summary>
        private static Material LeafMat(string key, Material src)
        {
            if (Leaves.TryGetValue(key, out var m) && m != null) return m; m = new Material(src) { name = key + "_far" }; m.SetFloat("_Tone", 0f); m.SetFloat("_Birch", 0f); m.SetFloat("_White", 0f); m.SetFloat("_Foliage", 0f); m.SetFloat("_Env", 1f); m.SetFloat("_Cell", 1f); return Leaves[key] = m;
        }

        public void Dispose() { foreach (var m in _meshes) if (m != null) Object.Destroy(m); _meshes.Clear(); }
    }
}
