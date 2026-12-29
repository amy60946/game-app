using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Tapınağa çıkan patika 45 derecelik bir kaya bandını kesiyordu: arkadaş yamacın ortasında duruyor, patikanın ortasından gri kaya geçiyordu
    /// (28 Aralık 2026). Izgara yüklenirken patika boyunca yumuşak rampa çekilir; kaya boyası zemin dokusunda patikaya boyandı (art/scripts/paint_paths.py --tapinak).
    /// </summary>
    public static class TemplePath
    {
        public static readonly float[][] Line = { new[] { 32.2f, 19.2f }, new[] { 31f, 21f }, new[] { 30f, 22.5f }, new[] { 29.2f, 24.1f }, new[] { 28.6f, 25.6f }, new[] { 28.4f, 27.3f } };
        /// <summary>Rampanın tam oturduğu yarı genişlik ve kenarda araziye karıştığı pay (m).</summary>
        public const float Half = 1.4f, Blend = 2f;

        public static BakedField Smooth(BakedField f)
        {
            var at = new float[Line.Length]; for (var i = 1; i < at.Length; i++) at[i] = at[i - 1] + Len(Line[i - 1], Line[i]);
            float lo = f.Height(Line[0][0], Line[0][1]), hi = f.Height(Line[at.Length - 1][0], Line[at.Length - 1][1]), all = at[at.Length - 1];
            return f.Reshape((x, z, h) =>
            {
                if (x < 24f || x > 37f || z < 15f || z > 32f) return h;
                var best = float.MaxValue; var s = 0f;
                for (var i = 0; i < Line.Length - 1; i++)
                {
                    float ax = Line[i][0], az = Line[i][1], dx = Line[i + 1][0] - ax, dz = Line[i + 1][1] - az, l = dx * dx + dz * dz, t = Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (z - az) * dz) / l));
                    float ex = x - ax - dx * t, ez = z - az - dz * t, d = (float)Math.Sqrt(ex * ex + ez * ez); if (d < best) { best = d; s = at[i] + (float)Math.Sqrt(l) * t; }
                }
                var w = 1f - Math.Max(0f, Math.Min(1f, (best - Half) / Blend)); if (w <= 0f) return h;
                w = w * w * (3f - 2f * w); return h + (lo + (hi - lo) * s / all - h) * w;
            });
        }

        private static float Len(float[] a, float[] b) => (float)Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]));
    }
}
