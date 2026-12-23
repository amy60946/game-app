using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Tek parça kümülüs bulutu (Unity'siz geometri): birbirine karışan loblar, düz ve yuvarlak kenarlı taban, tepede karnabahar kıvrımları.
    /// Eski bulut yan yana dizilmiş ayrı kürelerdi, uzaktan boncuk dizisi gibi görünüyordu. Boy birimi: yarım genişlik ≈ 1,6.
    /// </summary>
    public sealed class CloudShape
    {
        public const int Around = 64, Up = 34;
        public readonly float[] V, N, Ao; public readonly int[] T;
        private readonly float[] _l; private int _n;

        public CloudShape(int seed, bool low = false)
        {
            var rnd = new Random(seed * 7919 + 17); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            // gövde: ortada bir iki kule, yanlara alçalan sırt
            const int Big = 9, Small = 34; _l = new float[(Big + Small) * 4]; var peak = R(-0.35f, 0.35f); var peak2 = peak + (rnd.Next(2) == 0 ? -1f : 1f) * R(0.55f, 0.8f); var tall = low ? 0.35f : 1f;
            void Lobe(int i, float x, float y, float z, float r) { _l[i * 4] = x; _l[i * 4 + 1] = y; _l[i * 4 + 2] = z; _l[i * 4 + 3] = r; }
            Lobe(0, peak, 0.42f * tall, 0f, R(0.52f, 0.60f)); Lobe(1, peak + R(-0.16f, 0.16f), 0.86f * tall, R(-0.08f, 0.08f), R(0.34f, 0.40f)); Lobe(2, peak2, 0.34f * tall, R(-0.12f, 0.12f), R(0.40f, 0.48f));
            Lobe(3, -0.98f, 0.18f, R(-0.1f, 0.1f), R(0.30f, 0.36f)); Lobe(4, 0.98f, 0.18f, R(-0.1f, 0.1f), R(0.30f, 0.36f)); Lobe(5, -1.34f, 0.08f, R(-0.08f, 0.08f), R(0.18f, 0.24f)); Lobe(6, 1.32f, 0.08f, R(-0.08f, 0.08f), R(0.18f, 0.24f));
            Lobe(7, R(-0.5f, 0.5f), 0.22f * tall, 0.42f, R(0.30f, 0.38f)); Lobe(8, R(-0.5f, 0.5f), 0.22f * tall, -0.42f, R(0.30f, 0.38f));
            // karnabahar: büyük lobların üst yüzüne oturan küçükler (altın açıyla dağılır, tepeye doğru sıklaşır)
            for (var i = 0; i < Small; i++)
            {
                var b = i % Big; var o = i / Big; double an = i * 2.39996 + seed; var up = 0.10f + 0.80f * ((o + R(0f, 0.9f)) / 4f); var side = (float)Math.Sqrt(Math.Max(0f, 1f - up * up)); var br = _l[b * 4 + 3]; var push = br * 0.80f;
                Lobe(Big + i, _l[b * 4] + (float)Math.Cos(an) * side * push, _l[b * 4 + 1] + up * push, _l[b * 4 + 2] + (float)Math.Sin(an) * side * push, br * R(0.40f, 0.56f));
            }
            _n = Big + Small;
            var nv = (Around + 1) * (Up + 1); V = new float[nv * 3]; N = new float[nv * 3]; Ao = new float[nv]; T = new int[Around * Up * 6];
            // ışınlar ortadaki eksenden (tek noktadan değil) çıkar: yan loblarda basamak olmaz
            for (var j = 0; j <= Up; j++) for (var i = 0; i <= Around; i++)
            {
                double a = i % Around * Math.PI * 2 / Around, e = -Math.PI / 2 + Math.PI * j / Up; var top = (float)Math.Max(0.0, Math.Sin(e)); float bx = (float)(Math.Cos(e) * Math.Cos(a)) * 1.28f + peak * top, dx = (float)(Math.Cos(e) * Math.Cos(a)) * 0.62f, dy = (float)Math.Sin(e) * 1.45f, dz = (float)(Math.Cos(e) * Math.Sin(a)) * 1.25f;
                var len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz); var t = 1f; for (var s = 0; s < 40 && t > 0.02f; s++) { var d = Dist(bx + dx * t, 0.18f + dy * t, dz * t); if (d < 0.004f) break; t -= Math.Max(0.004f, d * 0.8f) / len; }
                float x = bx + dx * t, y = 0.18f + dy * t, z = dz * t; var k = j * (Around + 1) + i; V[k * 3] = x; V[k * 3 + 1] = y; V[k * 3 + 2] = z; const float h = 0.03f;
                float nx = Dist(x + h, y, z) - Dist(x - h, y, z), ny = Dist(x, y + h, z) - Dist(x, y - h, z), nz = Dist(x, y, z + h) - Dist(x, y, z - h), m = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz) + 1e-6f; nx /= m; ny /= m; nz /= m; N[k * 3] = nx; N[k * 3 + 1] = ny; N[k * 3 + 2] = nz;
                Ao[k] = Math.Max(0f, Math.Min(1f, 0.5f * Dist(x + nx * 0.10f, y + ny * 0.10f, z + nz * 0.10f) / 0.10f + 0.5f * Dist(x + nx * 0.26f, y + ny * 0.26f, z + nz * 0.26f) / 0.26f));      // lob aralarındaki kuytu
            }
            var q = 0; for (var j = 0; j < Up; j++) for (var i = 0; i < Around; i++) { int a = j * (Around + 1) + i, b = a + 1, c = a + Around + 1, d = c + 1; T[q++] = a; T[q++] = c; T[q++] = b; T[q++] = b; T[q++] = c; T[q++] = d; }
        }

        private float Dist(float x, float y, float z)
        {
            // öz: bütün lobları birbirine bağlayan yatay çekirdek
            float cx = x - Math.Max(-1.15f, Math.Min(1.15f, x)), cy = y - 0.15f; var d = (float)Math.Sqrt(cx * cx + cy * cy + z * z) - 0.19f; for (var i = 0; i < _n; i++) { float ax = x - _l[i * 4], ay = y - _l[i * 4 + 1], az = z - _l[i * 4 + 2]; var s = (float)Math.Sqrt(ax * ax + ay * ay + az * az) - _l[i * 4 + 3]; var h = Math.Max(0f, 0.07f - Math.Abs(d - s)) / 0.07f; d = Math.Min(d, s) - h * h * 0.0175f; }
            var f = -y; var g = Math.Max(0f, 0.14f - Math.Abs(d - f)) / 0.14f; return Math.Max(d, f) + g * g * 0.035f;      // düz taban, yumuşak kenar
        }
    }
}
