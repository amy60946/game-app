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

        public static void Fit(SkinnedMeshRenderer body, List<SkinnedMeshRenderer> wear)
        {
            if (body == null || body.sharedMesh == null || !body.sharedMesh.isReadable || wear.Count == 0) return; var plain = body.sharedMesh; var key = plain.GetInstanceID().ToString(); foreach (var w in wear) key += "/" + (w.sharedMesh != null ? w.sharedMesh.GetInstanceID() : 0);
            if (!Cache.TryGetValue(key, out var mesh) || mesh == null) { mesh = Tuck(plain, wear); if (Cache.Count >= Keep) Evict(); Cache[key] = mesh; }
            if (mesh == null) return; var t = body.GetComponent<BodyTuck>(); if (t == null) t = body.gameObject.AddComponent<BodyTuck>(); if (!plain.name.EndsWith(Inner)) t._plain = plain; body.sharedMesh = mesh;
        }

        private const string Inner = "_ici";

        /// <summary>
        /// Kapalı şapkanın içinde kalan baş içeri çekilir (24 Aralık 2026): şeritten, siperden, kubbeden taşmaz. Dinlenme duruşunda çağrılır; kulak ve boynuz
        /// (ek_ kemikleri) yerinde kalır. h: karakterin boyu, from: kemikten yükseklik (boya oran), amount: çekme oranı. Aynı kural art/code3d/esya_delik.py cek().
        /// </summary>
        public static void Head(SkinnedMeshRenderer body, Transform bone, float h, float from, float amount)
        {
            if (body == null || bone == null || body.sharedMesh == null || !body.sharedMesh.isReadable || h <= 0f) return;
            var plain = body.sharedMesh; var key = plain.GetInstanceID() + "/bas/" + from.ToString("0.0000") + "/" + amount.ToString("0.00");
            if (!Cache.TryGetValue(key, out var mesh) || mesh == null)
            {
                var bones = body.bones; var i = System.Array.IndexOf(bones, bone); var bind = plain.bindposes; var bw = plain.boneWeights; var v = plain.vertices;
                if (i < 0 || i >= bind.Length || bw.Length != v.Length) return;
                var extra = new bool[bones.Length]; for (var k = 0; k < bones.Length; k++) extra[k] = bones[k] != null && bones[k].name.Contains("ek_");
                var to = bone.localToWorldMatrix * bind[i]; var back = to.inverse; var c = bone.position; var y0 = c.y + from * h; var soft = 0.03f * h;
                for (var k = 0; k < v.Length; k++)
                {
                    var p = to.MultiplyPoint3x4(v[k]); if (p.y <= y0) continue; var w = bw[k];
                    var free = (extra[w.boneIndex0] ? w.weight0 : 0f) + (extra[w.boneIndex1] ? w.weight1 : 0f) + (extra[w.boneIndex2] ? w.weight2 : 0f) + (extra[w.boneIndex3] ? w.weight3 : 0f);
                    var t = Mathf.Clamp01((p.y - y0) / soft) * Mathf.Clamp01(1f - free) * amount; if (t <= 0f) continue;
                    p.x = c.x + (p.x - c.x) * (1f - t); p.z = c.z + (p.z - c.z) * (1f - t); p.y = y0 + (p.y - y0) * (1f - t * 2f / 3f); v[k] = back.MultiplyPoint3x4(p);
                }
                mesh = Object.Instantiate(plain); mesh.name = plain.name + Inner; mesh.vertices = v; if (Cache.Count >= Keep) Evict(); Cache[key] = mesh;
            }
            var tag = body.GetComponent<BodyTuck>(); if (tag == null) tag = body.gameObject.AddComponent<BodyTuck>(); if (!plain.name.EndsWith(Inner)) tag._plain = plain; body.sharedMesh = mesh;
        }

        /// <summary>Kimsenin giymediği ağlar bellekten silinir; üstünde olanlar kalır.</summary>
        private static void Evict()
        {
            var worn = new HashSet<Mesh>(); foreach (var t in Object.FindObjectsByType<BodyTuck>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { var r = t.GetComponent<SkinnedMeshRenderer>(); if (r != null) worn.Add(r.sharedMesh); }
            foreach (var k in new List<string>(Cache.Keys)) { var m = Cache[k]; if (m != null && worn.Contains(m)) continue; Cache.Remove(k); if (m != null) Object.Destroy(m); }
        }

        private static Mesh Tuck(Mesh plain, List<SkinnedMeshRenderer> wear)
        {
            var v = plain.vertices; var n = plain.normals; if (n.Length != v.Length) return null; var size = plain.bounds.size; var h = Mathf.Max(size.x, Mathf.Max(size.y, size.z)); var cell = h * 0.032f; var grid = new Dictionary<long, List<Vector3>>();
            foreach (var w in wear) { if (w.sharedMesh == null || !w.sharedMesh.isReadable) continue; foreach (var p in w.sharedMesh.vertices) { var k = Key(p, cell, 0, 0, 0); if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Vector3>(8); l.Add(p); } }
            if (grid.Count == 0) return null;
            // örtülü mü: yüzünün yönünde, çok yakında kumaş var
            var cov = new bool[v.Length]; var any = false; float reach = h * 0.048f, side = h * 0.020f; side *= side;
            for (var i = 0; i < v.Length; i++)
            {
                var q = v[i] + n[i] * (h * 0.018f); for (var x = -1; x <= 1 && !cov[i]; x++) for (var y = -1; y <= 1 && !cov[i]; y++) for (var z = -1; z <= 1 && !cov[i]; z++) { if (!grid.TryGetValue(Key(q, cell, x, y, z), out var l)) continue; foreach (var g in l) { var w = g - v[i]; var a = Vector3.Dot(w, n[i]); if (a > 0f && a < reach && (w - n[i] * a).sqrMagnitude < side) { cov[i] = true; any = true; break; } } }
            }
            if (!any) return null;
            // aynı yerdeki köşeler (doku dikişi) birlikte hareket eder; kenardan iki sıra içeri
            var same = new Dictionary<long, int>(); var id = new int[v.Length]; for (var i = 0; i < v.Length; i++) { var k = Key(v[i], h * 0.0004f, 0, 0, 0); if (!same.TryGetValue(k, out id[i])) same[k] = id[i] = i; }
            var tri = plain.triangles; var a0 = Merge(cov, id); var a1 = Shrink(a0, tri, id); var a2 = Shrink(a1, tri, id); var sum = new Vector3[v.Length]; for (var i = 0; i < v.Length; i++) sum[id[i]] += n[i];
            for (var i = 0; i < v.Length; i++) { var k = id[i]; var d = a2[k] ? 0.022f : a1[k] ? 0.008f : 0f; if (d > 0f) v[i] -= sum[k].normalized * (h * d); }
            var m = Object.Instantiate(plain); m.name = plain.name + Inner; m.vertices = v; return m;
        }

        private static bool[] Merge(bool[] c, int[] id) { var o = new bool[c.Length]; for (var i = 0; i < c.Length; i++) o[i] = true; for (var i = 0; i < c.Length; i++) if (!c[i]) o[id[i]] = false; return o; }
        private static bool[] Shrink(bool[] c, int[] tri, int[] id) { var o = (bool[])c.Clone(); for (var i = 0; i < tri.Length; i += 3) { int p = id[tri[i]], q = id[tri[i + 1]], r = id[tri[i + 2]]; if (c[p] && c[q] && c[r]) continue; o[p] = o[q] = o[r] = false; } return o; }
        private static long Key(Vector3 p, float s, int x, int y, int z) => ((long)((Mathf.FloorToInt(p.x / s) + x) & 0x1FFFFF) << 42) | ((long)((Mathf.FloorToInt(p.y / s) + y) & 0x1FFFFF) << 21) | (long)((Mathf.FloorToInt(p.z / s) + z) & 0x1FFFFF);
    }
}
