using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Giysinin altında kalan deri biraz içeri çekilir (23 Aralık 2026): koşarken, zıplarken vücut kumaşı delip görünmez. Giysi zaten vücuttan
    /// kesildiği için hangi köşenin örtülü olduğu dinlenme duruşunda bir kez ölçülür; kenardaki (yaka, paça, kol ağzı) köşeler yerinde kalır.
    /// Aynı ölçü Blender önizlemesinde: art/meshy/scripts/base_wear.py WEAR_TUCK.
    /// </summary>
    public sealed class BodyTuck : MonoBehaviour
    {
        private Mesh _plain; private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>(); private const int Keep = 12;

        /// <summary>Çekilmiş vücudu özgün ağına döndürür (yeni eşya takılmadan önce: kurallar özgün ağa göre).</summary>
        public static void Restore(Transform pet) { foreach (var t in pet.GetComponentsInChildren<BodyTuck>(true)) { var r = t.GetComponent<SkinnedMeshRenderer>(); if (r != null && t._plain != null) r.sharedMesh = t._plain; } }

        public static void Fit(SkinnedMeshRenderer body, List<SkinnedMeshRenderer> wear, List<Vector3> hard = null, string hardKey = "")
        {
            if (body == null || body.sharedMesh == null || !body.sharedMesh.isReadable || (wear.Count == 0 && (hard == null || hard.Count == 0))) return; var plain = body.sharedMesh; var key = plain.GetInstanceID() + hardKey; foreach (var w in wear) key += "/" + (w.sharedMesh != null ? w.sharedMesh.GetInstanceID() : 0);
            if (!Cache.TryGetValue(key, out var mesh) || mesh == null) { mesh = Tuck(plain, wear, hard); if (Cache.Count >= Keep) Evict(); Cache[key] = mesh; }
            if (mesh == null) return; var t = body.GetComponent<BodyTuck>(); if (t == null) t = body.gameObject.AddComponent<BodyTuck>(); t._plain = plain; body.sharedMesh = mesh;
        }

        /// <summary>Kimsenin giymediği ağlar bellekten silinir; üstünde olanlar kalır.</summary>
        private static void Evict()
        {
            var worn = new HashSet<Mesh>(); foreach (var t in Object.FindObjectsByType<BodyTuck>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var r = t.GetComponent<SkinnedMeshRenderer>(); if (r != null) worn.Add(r.sharedMesh); }
            foreach (var k in new List<string>(Cache.Keys)) { var m = Cache[k]; if (m != null && worn.Contains(m)) continue; Cache.Remove(k); if (m != null) Object.Destroy(m); }
        }

        private static Mesh Tuck(Mesh plain, List<SkinnedMeshRenderer> wear, List<Vector3> hard)
        {
            var v = plain.vertices; var n = plain.normals; if (n.Length != v.Length) return null; var size = plain.bounds.size; var h = Mathf.Max(size.x, Mathf.Max(size.y, size.z)); var cell = h * 0.032f; var grid = new Dictionary<long, List<Vector3>>();
            foreach (var w in wear) { if (w.sharedMesh == null || !w.sharedMesh.isReadable) continue; foreach (var p in w.sharedMesh.vertices) { var k = Key(p, cell, 0, 0, 0); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Vector3>(8); l.Add(p); } }
            // örtülü mü: yüzünün yönünde, çok yakında kumaş var
            var cov = new bool[v.Length]; var any = false; float reach = h * 0.048f, side = h * 0.020f; side *= side;
            for (var i = 0; i < v.Length; i++)
            {
                var q = v[i] + n[i] * (h * 0.018f); for (var x = -1; x <= 1 && !cov[i]; x++) for (var y = -1; y <= 1 && !cov[i]; y++) for (var z = -1; z <= 1 && !cov[i]; z++) { if (!grid.TryGetValue(Key(q, cell, x, y, z), out var l)) continue; foreach (var g in l) { var w = g - v[i]; var a = Vector3.Dot(w, n[i]); if (a > 0f && a < reach && (w - n[i] * a).sqrMagnitude < side) { cov[i] = true; any = true; break; } } }
            }
            // şapka, çanta gibi sert eşyanın altındaki tüy (yalnız tüylü arkadaş): deri çekilmez, tüy çizilmez
            var bald = cov; if (hard != null && hard.Count > 0)
            {
                bald = (bool[])cov.Clone(); var g2 = new Dictionary<long, List<Vector3>>(); foreach (var p in hard) { var k = Key(p, cell, 0, 0, 0); if (!g2.TryGetValue(k, out var l)) g2[k] = l = new List<Vector3>(8); l.Add(p); }
                for (var i = 0; i < v.Length; i++) { if (bald[i]) continue; var q = v[i] + n[i] * (h * 0.012f); for (var x = -1; x <= 1 && !bald[i]; x++) for (var y = -1; y <= 1 && !bald[i]; y++) for (var z = -1; z <= 1 && !bald[i]; z++) { if (!g2.TryGetValue(Key(q, cell, x, y, z), out var l)) continue; foreach (var g in l) { var w = g - v[i]; var a = Vector3.Dot(w, n[i]); if (a > -h * 0.004f && a < h * 0.024f && (w - n[i] * a).sqrMagnitude < side * 0.7f) { bald[i] = true; any = true; break; } } } }
            }
            if (!any) return null;
            // aynı yerdeki köşeler (doku dikişi) birlikte hareket eder; kenardan iki sıra içeri
            var same = new Dictionary<long, int>(); var id = new int[v.Length]; for (var i = 0; i < v.Length; i++) { var k = Key(v[i], h * 0.0004f, 0, 0, 0); if (!same.TryGetValue(k, out id[i])) same[k] = id[i] = i; }
            var tri = plain.triangles; var a0 = Merge(cov, id); var a1 = Shrink(a0, tri, id); var a2 = Shrink(a1, tri, id); var sum = new Vector3[v.Length]; for (var i = 0; i < v.Length; i++) sum[id[i]] += n[i];
            for (var i = 0; i < v.Length; i++) { var k = id[i]; var d = a2[k] ? 0.022f : a1[k] ? 0.008f : 0f; if (d > 0f) v[i] -= sum[k].normalized * (h * d); }
            var m = Object.Instantiate(plain); m.name = plain.name + "_ici"; m.vertices = v;
            if (plain.subMeshCount > 1) { var fur = plain.GetTriangles(1); var o = new List<int>(fur.Length); for (var i = 0; i < fur.Length; i += 3) if (!(bald[fur[i]] && bald[fur[i + 1]] && bald[fur[i + 2]])) { o.Add(fur[i]); o.Add(fur[i + 1]); o.Add(fur[i + 2]); } m.SetTriangles(o, 1); }
            return m;
        }

        /// <summary>Takılı sert eşyaların yüzeyinden sık noktalar, vücudun ağ uzayında (dinlenme duruşunda çağrılır).</summary>
        public static void Sample(SkinnedMeshRenderer body, MeshFilter f, List<Vector3> into)
        {
            var mesh = f.sharedMesh; var bp = body.sharedMesh.bindposes; if (mesh == null || !mesh.isReadable || bp.Length == 0 || body.bones[0] == null) return;
            var size = body.sharedMesh.bounds.size; var step = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * 0.014f; var to = (body.bones[0].localToWorldMatrix * bp[0]).inverse * f.transform.localToWorldMatrix; var v = mesh.vertices; var t = mesh.triangles;
            for (var i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
            for (var i = 0; i < t.Length && into.Count < 60000; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]] - a, c = v[t[i + 2]] - a; var k = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(b.magnitude, Mathf.Max(c.magnitude, (b - c).magnitude)) / step), 1, 40);
                for (var x = 0; x <= k; x++) for (var y = 0; y <= k - x; y++) into.Add(a + b * (x / (float)k) + c * (y / (float)k));
            }
        }

        private static bool[] Merge(bool[] c, int[] id) { var o = new bool[c.Length]; for (var i = 0; i < c.Length; i++) o[i] = true; for (var i = 0; i < c.Length; i++) if (!c[i]) o[id[i]] = false; return o; }
        private static bool[] Shrink(bool[] c, int[] tri, int[] id) { var o = (bool[])c.Clone(); for (var i = 0; i < tri.Length; i += 3) { int p = id[tri[i]], q = id[tri[i + 1]], r = id[tri[i + 2]]; if (c[p] && c[q] && c[r]) continue; o[p] = o[q] = o[r] = false; } return o; }
        private static long Key(Vector3 p, float s, int x, int y, int z) => ((long)((Mathf.FloorToInt(p.x / s) + x) & 0x1FFFFF) << 42) | ((long)((Mathf.FloorToInt(p.y / s) + y) & 0x1FFFFF) << 21) | (long)((Mathf.FloorToInt(p.z / s) + z) & 0x1FFFFF);
    }
}
