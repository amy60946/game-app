using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    public enum WildKind { RootedRock, GiantLog, CliffPine, Mushrooms }

    /// <summary>Ormanın iri parçası: yer, yön (derece), boy (m), biçim.</summary>
    public struct WildSpot { public WildKind Kind; public float X, Z, Yaw, Size; public int Variant; }

    /// <summary>
    /// Köklerin sardığı kayalar, devrilmiş dev kütükler, yar tepesindeki çamlar ve mantar öbekleri nereye konur (23 Aralık 2026). Yer, araziden
    /// hesaplanır ve hep aynıdır: patikadan görünür ama patikayı, kapıları, dereyi ve köprüleri kapatmaz; ağaçların içine girmez.
    /// </summary>
    public static class Wilds
    {
        public const int MaxRocks = 8, MaxLogs = 7, MaxPines = 54;

        /// <summary>Kütüğün yarıçapı / boyu.</summary>
        public const float LogGirth = 0.078f;

        /// <summary>Yürünen yerdeki iri parçalar (arazi bunları engel sayar). <paramref name="trees"/>: gövdeler.</summary>
        public static List<WildSpot> Ground(IslandTerrain t, IReadOnlyList<PropSpot> props)
        {
            var o = new List<WildSpot>(); if (t.Baked == null) return o;
            var trees = new List<(float x, float z)>(); foreach (var p in props) if (p.Asset != null && p.Asset != "t_bush" && p.Asset.StartsWith("t_", StringComparison.Ordinal)) trees.Add((p.X, p.Z));
            var cand = new List<(float score, float x, float z)>();
            for (var z = t.MinZ + 4f; z < t.MaxZ - 4f; z += 1.5f)
            for (var x = t.MinX + 4f; x < t.MaxX - 4f; x += 1.5f)
            {
                if (!t.Walkable(x, z)) continue; var path = t.PathDistance(x, z); if (path < 3.4f || path > 8.5f || D(x, z, t.PlazaX, t.PlazaZ) < 13f) continue;
                var near = 0; foreach (var (tx, tz) in trees) { float dx = tx - x, dz = tz - z; if (dx * dx + dz * dz < 81f) near++; }
                if (near < 2) continue; cand.Add((near * 0.8f - Math.Abs(path - 4.6f) * 0.5f + Hash(x, z) * 2.2f, x, z));
            }
            cand.Sort((a, b) => b.score.CompareTo(a.score));
            foreach (var (_, x, z) in cand)
            {
                if (Count(o, WildKind.RootedRock) >= MaxRocks) break;
                var s = 1.35f + 0.75f * Hash(z, x); if (!Free(t, props, o, x, z, s + 1.1f, 15f)) continue;
                o.Add(new WildSpot { Kind = WildKind.RootedRock, X = x, Z = z, Yaw = 360f * Hash(x + 3f, z), Size = s, Variant = Count(o, WildKind.RootedRock) % 6 });
            }
            foreach (var (_, x, z) in cand)
            {
                if (Count(o, WildKind.GiantLog) >= MaxLogs) break;
                var len = 5f + 3f * Hash(x, z + 9f); var ok = false; var yaw = 0f;
                for (var k = 0; k < 6 && !ok; k++)
                {
                    yaw = 180f * Hash(x + k * 7f, z); ok = true; var a = yaw * Math.PI / 180.0; float c = (float)Math.Cos(a), q = -(float)Math.Sin(a), h0 = t.Height(x, z);
                    for (var d = -len * 0.5f; d <= len * 0.5f && ok; d += 0.8f) ok = Free(t, props, o, x + c * d, z + q * d, 1.1f, 7f) && t.PathDistance(x + c * d, z + q * d) > 2f && Math.Abs(t.Height(x + c * d, z + q * d) - h0) < 0.35f;
                }
                if (ok) o.Add(new WildSpot { Kind = WildKind.GiantLog, X = x, Z = z, Yaw = yaw, Size = len, Variant = Count(o, WildKind.GiantLog) % 4 });
            }
            // mantarlar: kayanın dibinde, kütüğün yanında (engel değil)
            foreach (var w in o.ToArray())
                for (var k = 0; k < 2; k++)
                {
                    var a = Math.PI * 2 * Hash(w.X + k * 5f, w.Z - k); var r = w.Kind == WildKind.RootedRock ? w.Size + 0.55f : 1.0f;
                    float x = w.X + (float)Math.Cos(a) * r, z = w.Z + (float)Math.Sin(a) * r;
                    if (t.PathDistance(x, z) > 1.4f && !t.InStream(x, z)) o.Add(new WildSpot { Kind = WildKind.Mushrooms, X = x, Z = z, Yaw = 360f * Hash(z, x), Size = 0.8f + 0.5f * Hash(x, x), Variant = k });
                }
            return o;
        }

        /// <summary>Yar kenarlarında, yürünerek çıkılmayan düzlüklerdeki çamlar.</summary>
        public static List<WildSpot> Cliffs(IslandTerrain t, IReadOnlyList<PropSpot> props)
        {
            var o = new List<WildSpot>(); if (t.Baked == null) return o; var cand = new List<(float s, float x, float z)>();
            for (var z = t.MinZ + 6f; z < t.MaxZ - 6f; z += 2f)
            for (var x = t.MinX + 6f; x < t.MaxX - 6f; x += 2f)
            {
                var h = t.Height(x, z); if (h < 4.5f || t.Slope(x, z) > 0.55f || t.PathDistance(x, z) < 4f) continue;
                var low = h; for (var k = 0; k < 8; k++) low = Math.Min(low, t.Height(x + 3.8f * (float)Math.Cos(k * Math.PI / 4), z + 3.8f * (float)Math.Sin(k * Math.PI / 4)));
                if (h - low < 2.8f) continue; cand.Add((Hash(x, z) + Math.Min(12f, h - low) * 0.03f, x + (Hash(z, x) - 0.5f) * 1.2f, z + (Hash(x + 1f, z) - 0.5f) * 1.2f));
            }
            cand.Sort((a, b) => b.s.CompareTo(a.s));
            foreach (var (_, x, z) in cand)
            {
                if (o.Count >= MaxPines) break; if (t.Slope(x, z) > 0.7f || t.BuildingAt(x, z) != null || t.OnPlatform(x, z)) continue;
                var ok = true; foreach (var w in o) if (D(w.X, w.Z, x, z) < 2.7f) { ok = false; break; }
                foreach (var r in t.Regions) if (ok && D(r.X, r.Z, x, z) < r.Size * 0.7f + 3f) ok = false;
                foreach (var p in props) if (ok && D(p.X, p.Z, x, z) < 1.6f) ok = false;
                if (ok) o.Add(new WildSpot { Kind = WildKind.CliffPine, X = x, Z = z, Yaw = 360f * Hash(x, z), Size = 5.5f + 5f * Hash(z + 4f, x), Variant = t.MixAt(x, z).Snow > 0.4f ? 1 : 0 });
            }
            return o;
        }

        private static int Count(List<WildSpot> l, WildKind k) { var n = 0; foreach (var w in l) if (w.Kind == k) n++; return n; }

        private static bool Free(IslandTerrain t, IReadOnlyList<PropSpot> props, List<WildSpot> o, float x, float z, float r, float apart)
        {
            for (var k = 0; k < 10; k++) { var a = k * Math.PI / 5; float px = x + r * (float)Math.Cos(a), pz = z + r * (float)Math.Sin(a); if (!t.Walkable(px, pz) || t.InStream(px, pz) || t.PathDistance(px, pz) < 1.3f) return false; }
            if (t.Slope(x, z) > 0.32f || t.OnPlatform(x, z) || (t.Stream != null && t.Stream.Edge(x, z) < r + 0.6f)) return false; var m = t.MixAt(x, z); if (m.Sand > 0.3f || m.Snow > 0.3f) return false;
            foreach (var w in o) if (D(w.X, w.Z, x, z) < apart) return false;
            foreach (var g in t.Regions) if (D(g.X, g.Z, x, z) < g.Size * 0.62f + 5f) return false;
            if (t.Baked.Layout.Spots != null) foreach (var s in t.Baked.Layout.Spots.Values) if (s != null && s.Length > 1 && D(s[0], s[1], x, z) < 6f) return false;
            foreach (var p in props) if (D(p.X, p.Z, x, z) < r + (p.Asset == "t_bush" ? 0.1f : 0.5f)) return false;
            return true;
        }

        private static float D(float ax, float az, float bx, float bz) { float x = ax - bx, z = az - bz; return (float)Math.Sqrt(x * x + z * z); }
        private static float Hash(float a, float b) { var h = Math.Sin(a * 12.9898 + b * 78.233) * 43758.5453; return (float)(h - Math.Floor(h)); }
    }
}
