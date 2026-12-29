using System;
using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Pofi.World
{
    /// <summary>
    /// Ada dışındaki sahnelerin gerçek zemini (26 Aralık 2026, görsel yenileme): giriş koyu ve bahçe, adanın kumunu, çimenini, çimen tellerini, bitkilerini ve
    /// kıyı suyunu aynı gölgelendiricilerle çizer. Yalnız yeni görünümde (<see cref="Nature.On"/>); eski görünüm kendi boyalı zeminini kurar.
    /// Kurulan her ağ, doku ve malzeme <c>own</c> listesine girer: sahne kalkarken sahibi yok eder.
    /// </summary>
    internal static class SetGround
    {
        /// <summary>
        /// Zemin: <paramref name="height"/> yüksekliği, <paramref name="paint"/> ekrandaki rengi (saydamlık kanalı kumun payı: 1 kum, 0 çimen ve toprak),
        /// <paramref name="worn"/> x: patikaya uzaklık (m; çakıl ve ezik toprak ayrıntısı), y: ağaç gölgesi (0..1). null: ayrıntı yok.
        /// </summary>
        public static bool Lay(Transform root, Rect area, float cell, Func<float, float, float> height, Func<float, float, Color> paint, Func<float, float, Vector2> worn, List<Object> own)
        {
            var sh = Nature.On ? Shader.Find("Pofi/Ground") : null; if (sh == null) return false;
            NoiseMap.Ensure();
            int nx = Mathf.CeilToInt(area.width / cell) + 1, nz = Mathf.CeilToInt(area.height / cell) + 1; var v = new Vector3[nx * nz]; var uv = new Vector2[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6]; var q = 0;
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) { float a = i / (nx - 1f), b = j / (nz - 1f), x = area.x + a * area.width, z = area.y + b * area.height; v[j * nx + i] = new Vector3(x, height(x, z), z); uv[j * nx + i] = new Vector2(a, b); }
            for (var j = 0; j < nz - 1; j++) for (var i = 0; i < nx - 1; i++) { int a = j * nx + i, c = a + nx; tri[q++] = a; tri[q++] = c; tri[q++] = a + 1; tri[q++] = a + 1; tri[q++] = c; tri[q++] = c + 1; }
            var m = new Mesh { name = "set_ground" }; if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32; m.vertices = v; m.uv = uv; m.triangles = tri; m.RecalculateNormals(); m.RecalculateBounds(); own.Add(m);
            var mat = new Material(sh); own.Add(mat); var tex = Bake(area, 256, paint, true, own); mat.SetTexture("_BaseMap", tex);
            if (worn != null) { mat.SetTexture("_DetailMap", Bake(area, 256, (x, z) => { var w = worn(x, z); return new Color(Mathf.Clamp01(1f - w.x / 3f), Mathf.Clamp01(w.y), 0f, 1f); }, false, own)); mat.SetFloat("_Detail", 1f); }
            var o = root.position; Shader.SetGlobalTexture("_PofiZemin", tex); Shader.SetGlobalVector("_PofiZeminRect", new Vector4(area.x + o.x, area.y + o.z, 1f / area.width, 1f / area.height));
            var go = new GameObject("ground"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; return true;
        }

        private static Texture2D Bake(Rect area, int n, Func<float, float, Color> f, bool color, List<Object> own)
        {
            var px = new Color32[n * n]; for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) px[j * n + i] = f(area.x + (i + 0.5f) / n * area.width, area.y + (j + 0.5f) / n * area.height);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, !color) { name = "set_paint", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels32(px); t.Apply(true, true); own.Add(t); return t;
        }

        /// <summary>Çimen telleri: <paramref name="grow"/> 0 olan yere konmaz, 1'e doğru sıklaşır ve uzar. <paramref name="near"/> z'sinden yakındakiler kıvrımlı, ötekiler yalın.</summary>
        public static void Blades(Transform root, Rect area, float cell, Func<float, float, float> height, Func<float, float, float> grow, float near, List<Object> own)
        {
            var sh = Nature.On ? Shader.Find("Pofi/Grass") : null; if (sh == null) return;
            if (_near.Item1 == null) { _near = Shape(GrassField.Clump(18, 3, 0.0042f, 11)); _thin = Shape(GrassField.Clump(11, 1, 0.0068f, 12)); }
            var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            int nx = Mathf.FloorToInt(area.width / cell), nz = Mathf.FloorToInt(area.height / cell);
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++)
            {
                float h1 = Rnd(i, j), h2 = Rnd(i + 57, j - 13), h3 = Rnd(i - 91, j + 37), x = area.x + (i + 0.5f + (h1 - 0.5f) * 0.95f) * cell, z = area.y + (j + 0.5f + (h2 - 0.5f) * 0.95f) * cell, g = grow(x, z); if (g <= 0.02f || h3 > g * 1.6f) continue;
                var (sv, su, st) = z < near ? _near : _thin; var s = 0.85f + h1 * 0.4f; var m = Matrix4x4.TRS(new Vector3(x, height(x, z) - 0.01f, z), Quaternion.Euler(0f, h2 * 360f, 0f), new Vector3(s, s * (0.55f + 0.65f * h3 * g + 0.25f * g), s)); var tint = 0.86f + h3 * 0.22f; var col = new Color(tint, tint, tint * 0.95f, 1f); var b = v.Count;
                for (var k = 0; k < sv.Length; k++) { v.Add(m.MultiplyPoint3x4(sv[k])); u.Add(su[k]); c.Add(col); }
                for (var k = 0; k < st.Length; k++) t.Add(b + st[k]);
            }
            if (v.Count == 0) return;
            var mesh = new Mesh { name = "set_grass", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.UploadMeshData(true); own.Add(mesh); Put(root, "grass", mesh, new Material(sh), own);
        }

        private static (Vector3[], Vector2[], int[]) _near, _thin;
        private static (Vector3[], Vector2[], int[]) Shape(Mesh m) { var r = (m.vertices, m.uv, m.triangles); Object.Destroy(m); return r; }

        /// <summary>Bitkiler (eğrelti, papatya, çalı…): adanın bitki ağları, tek çizimde.</summary>
        public static void Plants(Transform root, IEnumerable<Plant> plants, Func<float, float, float> height, List<Object> own)
        {
            var sh = Nature.On ? Shader.Find("Pofi/Flora") : null; if (sh == null) return;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector4>(); var c = new List<Color>(); var t = new List<int>(); var slots = new Color[8]; var i = 0;
            foreach (var p in plants) PlantMeshes.Append(p.Kind, i++, false, new Vector3(p.X, height(p.X, p.Z) - 0.01f, p.Z), p.Yaw, p.Scale, p.Tone, slots, v, n, u, c, t);
            if (v.Count == 0) return;
            var mesh = new Mesh { name = "set_flora", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true); own.Add(mesh); Put(root, "flora", mesh, new Material(sh), own).shadowCastingMode = ShadowCastingMode.On;
        }

        private static MeshRenderer Put(Transform root, string name, Mesh mesh, Material mat, List<Object> own)
        {
            own.Add(mat); var go = new GameObject(name); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; return r;
        }

        private static float Rnd(int x, int z) { var h = Mathf.Sin(x * 127.1f + z * 311.7f) * 43758.547f; return h - Mathf.Floor(h); }
    }
}
