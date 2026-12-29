using System.Collections.Generic;
using Pofi.Logic.Cosmetics;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Giyilenin iplik inceliği (26 Aralık 2026): aynı kumaş her giyside ve her bedende aynı sıklıkta görünsün diye dokunun yüzeydeki ölçüsü
    /// eşya takılınca bir kez hesaplanır ve malzemeye yazılır (Pofi/Toon `_EsyaOlcek`). Dokunun türü <see cref="ItemSurface"/>.
    /// </summary>
    public static class ItemWeave
    {
        private static readonly int ScaleId = Shader.PropertyToID("_EsyaOlcek"), KindId = Shader.PropertyToID("_Esya"), BakedId = Shader.PropertyToID("_Tuy");
        private static readonly Dictionary<Mesh, float> Sizes = new Dictionary<Mesh, float>();

        public static void Kind(Material m, string texBase)
        {
            var id = ItemSurface.IdOf(texBase); if (id == null) return;
            var k = ItemSurface.Of(id); m.SetFloat(KindId, k == ItemSurface.Baked ? 0 : k);
            if (k == ItemSurface.Baked) m.SetFloat(BakedId, 1f);      // dokusu hazır: yalnız parlaklığı okunur (tüylü arkadaşın ışığı)
        }

        /// <summary>Takılan parçanın malzemesine ölçüyü yazar.</summary>
        public static void Fit(Renderer r)
        {
            var m = r != null ? r.sharedMaterial : null;
            if (m == null || !m.HasProperty(KindId) || m.GetFloat(KindId) < 0.5f) return;
            Mesh mesh; float k;
            if (r is SkinnedMeshRenderer s)
            {
                mesh = s.sharedMesh; if (mesh == null || s.bones == null || s.bones.Length == 0 || s.bones[0] == null) return;
                var bind = mesh.bindposes; if (bind == null || bind.Length == 0) return;
                k = Size(s.bones[0].localToWorldMatrix * bind[0]);
            }
            else
            {
                var f = r.GetComponent<MeshFilter>(); mesh = f != null ? f.sharedMesh : null; if (mesh == null) return;
                k = Size(r.transform.localToWorldMatrix);
            }
            var v = Measure(mesh) * k; if (v > 0.0001f) m.SetFloat(ScaleId, Mathf.Clamp(v, 0.02f, 20f));
        }

        private static float Size(Matrix4x4 m) => (m.GetColumn(0).magnitude + m.GetColumn(1).magnitude + m.GetColumn(2).magnitude) / 3f;

        private static float Measure(Mesh mesh)
        {
            if (Sizes.TryGetValue(mesh, out var s)) return s;
            s = 0f;
            if (mesh.isReadable)
            {
                var v = mesh.vertices; var uv = mesh.uv; var t = mesh.triangles;
                if (uv != null && uv.Length == v.Length)
                {
                    float a = 0f, b = 0f;
                    for (var i = 0; i + 2 < t.Length; i += 3)
                    {
                        a += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude; Vector2 p = uv[t[i + 1]] - uv[t[i]], q = uv[t[i + 2]] - uv[t[i]]; b += Mathf.Abs(p.x * q.y - p.y * q.x);
                    }
                    s = ItemSurface.MetresPerUv(a, b);
                }
            }
            Sizes[mesh] = s; return s;
        }
    }
}
