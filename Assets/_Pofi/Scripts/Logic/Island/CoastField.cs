using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Kıyı haritası (25 Aralık 2026): denizin, ıslak kumun ve deniz dibinin ortak bilgisi. Her göz için zeminin yüksekliği (m) ve kıyı çizgisine uzaklık
    /// (m; denizde artı, karada eksi). Uzaklık köşesizdir: kıyıda tam, açıldıkça yumuşar, böylece dalgalar kıyı boyunca kırılmadan yürür.
    /// </summary>
    public sealed class CoastField
    {
        public readonly int Nx, Nz;
        public readonly float X0, Z0, W, D;      // ilk gözün kenarı ve alanın boyu (m)
        public readonly float[] Height, Shore;

        private CoastField(int nx, int nz, float x0, float z0, float w, float d) { Nx = nx; Nz = nz; X0 = x0; Z0 = z0; W = w; D = d; Height = new float[nx * nz]; Shore = new float[nx * nz]; }

        /// <param name="height">Zemin yüksekliği (m); deniz seviyesi 0.</param>
        public static CoastField Build(Func<float, float, float> height, float minX, float minZ, float maxX, float maxZ, int nx)
        {
            var nz = Math.Max(2, (int)Math.Round(nx * (maxZ - minZ) / (maxX - minX)));
            var f = new CoastField(nx, nz, minX, minZ, maxX - minX, maxZ - minZ); float cx = f.W / nx, cz = f.D / nz;
            var h = f.Height;
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) h[j * nx + i] = height(minX + (i + 0.5f) * cx, minZ + (j + 0.5f) * cz);
            // pişmiş arazi santim basamaklı: kıyının iki yanı yumuşatılır, yar ve kaya olduğu gibi kalır
            for (var pass = 0; pass < 2; pass++)
            {
                var s = Smooth(h, nx, nz);
                for (var k = 0; k < h.Length; k++) if (Math.Abs(s[k] - h[k]) < 0.06f) h[k] = s[k];
            }
            var cell = (cx + cz) * 0.5f; var sea = Distance(h, nx, nz, true); var land = Distance(h, nx, nz, false); var o = f.Shore;
            for (var k = 0; k < o.Length; k++) o[k] = (h[k] < 0f ? sea[k] : -land[k]) * cell;
            // açıkta köşe (iki kıyının ortası) kırık dalga çizerdi: uzaklaştıkça artan yumuşatma
            var soft = (float[])o.Clone();
            for (var pass = 0; pass < 24; pass++)
            {
                soft = Smooth(soft, nx, nz); var from = 0.6f + pass * 0.55f;
                for (var k = 0; k < o.Length; k++) if (o[k] > from) o[k] = soft[k]; else soft[k] = o[k];
            }
            return f;
        }

        private static float[] Smooth(float[] a, int nx, int nz)
        {
            var t = new float[a.Length]; var b = new float[a.Length];
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) { int k = j * nx + i, l = i > 0 ? k - 1 : k, r = i < nx - 1 ? k + 1 : k; t[k] = (a[l] + 2f * a[k] + a[r]) * 0.25f; }
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++) { int k = j * nx + i, l = j > 0 ? k - nx : k, r = j < nz - 1 ? k + nx : k; b[k] = (t[l] + 2f * t[k] + t[r]) * 0.25f; }
            return b;
        }

        /// <summary>Kıyı çizgisine göz sayısı olarak uzaklık (Felzenszwalb ve Huttenlocher). Kıyıya komşu gözlerde çizginin göz içindeki yeri eğimden bulunur.</summary>
        private static float[] Distance(float[] h, int nx, int nz, bool sea)
        {
            const float big = 1e7f; var d = new float[h.Length]; var part = new float[h.Length]; var line = Math.Max(nx, nz);
            for (var j = 0; j < nz; j++) for (var i = 0; i < nx; i++)
            {
                var k = j * nx + i; var wet = h[k] < 0f; d[k] = big; if (wet != sea) { d[k] = 0f; continue; }
                var best = 2f;
                void Near(int q) { if (h[q] < 0f == wet) return; var t = Math.Abs(h[k]) / Math.Max(1e-5f, Math.Abs(h[k]) + Math.Abs(h[q])); if (t < best) best = t; }
                if (i > 0) Near(k - 1); if (i < nx - 1) Near(k + 1); if (j > 0) Near(k - nx); if (j < nz - 1) Near(k + nx);
                part[k] = best <= 1f ? best : -1f;
            }
            var a = new float[line]; var b = new float[line]; var v = new int[line]; var z = new float[line + 1];
            for (var i = 0; i < nx; i++) { for (var j = 0; j < nz; j++) a[j] = d[j * nx + i]; Row(a, b, v, z, nz); for (var j = 0; j < nz; j++) d[j * nx + i] = b[j]; }
            for (var j = 0; j < nz; j++) { for (var i = 0; i < nx; i++) a[i] = d[j * nx + i]; Row(a, b, v, z, nx); for (var i = 0; i < nx; i++) d[j * nx + i] = b[i]; }
            for (var k = 0; k < d.Length; k++) { var wet = h[k] < 0f; if (wet != sea) { d[k] = 0f; continue; } d[k] = part[k] >= 0f ? part[k] : Math.Max(0.5f, (float)Math.Sqrt(d[k]) - 0.5f); }
            return d;
        }

        private static void Row(float[] f, float[] d, int[] v, float[] z, int n)
        {
            var k = 0; v[0] = 0; z[0] = float.NegativeInfinity; z[1] = float.PositiveInfinity;
            for (var q = 1; q < n; q++)
            {
                float s;
                while (true) { var p = v[k]; s = ((f[q] + (float)q * q) - (f[p] + (float)p * p)) / (2f * q - 2f * p); if (s <= z[k] && k > 0) k--; else break; }
                if (s <= z[k]) { v[k] = q; z[k + 1] = float.PositiveInfinity; continue; }
                k++; v[k] = q; z[k] = s; z[k + 1] = float.PositiveInfinity;
            }
            k = 0; for (var q = 0; q < n; q++) { while (z[k + 1] < q) k++; var e = q - v[k]; d[q] = (float)e * e + f[v[k]]; }
        }
    }
}
