using System;

namespace Pofi.Logic.Island
{
    /// <summary>Adalıların adadaki yerleri (Unity'siz; pişmiş adada test edilir).</summary>
    public static class ResidentSpots
    {
        /// <summary>
        /// Bir bölgenin kapısının yanında, karada yürünebilir yer: kapıdan dışarı <paramref name="outward"/> m, yana <paramref name="side"/> m;
        /// yer yürünebilir değilse en yakın yürünebilir nokta (3 m içinde). Yüz kapıdan dışarı (gelen çocuğa) bakar.
        /// Tosbi Dede kırık köprünün (iskele kapısı) yanında bekler (Moyo Oyun 1, 1 Aralık 2026).
        /// </summary>
        public static (float x, float z, float yaw) BesideDoor(IslandTerrain t, RegionDef r, float outward = 1.6f, float side = 1.4f)
        {
            var (dx0, dz0) = t.Door(r);
            float ux = dx0 - r.X, uz = dz0 - r.Z;
            var len = (float)Math.Sqrt(ux * ux + uz * uz);
            if (len < 0.1f) { ux = 0f; uz = 1f; } else { ux /= len; uz /= len; }
            float x = dx0 + ux * outward + uz * side, z = dz0 + uz * outward - ux * side;
            var w = t.NearestWalkable(x, z);
            if (!float.IsNaN(w.x) && IslandTerrain.Dist(x, z, w.x, w.z) < 3f) { x = w.x; z = w.z; }
            var yaw = (float)(Math.Atan2(ux, uz) * 180.0 / Math.PI);
            return (x, z, yaw);
        }
    }
}
