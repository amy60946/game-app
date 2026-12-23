using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Dere (23 Aralık 2026, kullanıcı: "küçük akarsu, dere taşlar arasında akıyor"): gölden çıkar, küçük bir çağlayanla vadiciğe iner, batı
    /// patikasının altından geçer, yardan sahile dökülür, kumda kıvrılıp denize varır. Yatak, ada yüklenirken araziye kazılır; su dizden
    /// alçaktır ve kıyısı her yerde yürünür eğimde kalır: dere hiçbir yeri kapatmaz, içinden de geçilir.
    /// </summary>
    public sealed class Stream
    {
        public readonly struct Sample { public readonly float X, Z, Y, W, D, S; public Sample(float x, float z, float y, float w, float d, float s) { X = x; Z = z; Y = y; W = w; D = d; S = s; } }

        /// <summary>Su yolunun örnekleri (~0,4 m aralık): konum, su yüzü, yarı genişlik, derinlik, baştan uzaklık. Yardaki boşluk iki parçayı ayırır.</summary>
        public readonly List<Sample> Upper, Lower;
        private readonly float _x0, _x1, _z0, _z1;
        public const float Bank = 1.35f;

        // x, z, su yüzü, yarı genişlik, derinlik
        private static readonly float[][] Up =
        {
            new[] { -27.8f, -4.6f, 6.74f, 1.5f, 0.30f }, new[] { -27.4f, -7.2f, 6.70f, 1.2f, 0.28f }, new[] { -26.7f, -9.0f, 6.52f, 0.95f, 0.24f }, new[] { -26.0f, -10.4f, 6.05f, 0.9f, 0.22f },
            new[] { -25.8f, -12.0f, 5.66f, 1.15f, 0.34f }, new[] { -26.6f, -14.6f, 5.60f, 1.05f, 0.30f }, new[] { -28.2f, -17.0f, 5.56f, 0.95f, 0.26f }, new[] { -29.3f, -19.6f, 5.50f, 0.95f, 0.26f },
            new[] { -30.2f, -23.4f, 5.46f, 1.1f, 0.28f }, new[] { -29.4f, -27.4f, 5.42f, 0.9f, 0.24f }, new[] { -26.8f, -30.4f, 5.38f, 1.05f, 0.28f }, new[] { -24.2f, -33.2f, 5.34f, 0.95f, 0.26f },
            new[] { -22.0f, -36.0f, 5.28f, 0.95f, 0.24f }, new[] { -20.8f, -38.0f, 5.20f, 0.95f, 0.20f }, new[] { -20.5f, -39.2f, 5.10f, 1.0f, 0.14f },
        };
        private static readonly float[][] Down =
        {
            new[] { -20.4f, -41.9f, 0.98f, 1.5f, 0.34f }, new[] { -20.2f, -44.0f, 0.94f, 1.6f, 0.30f }, new[] { -19.0f, -46.6f, 0.84f, 0.95f, 0.18f }, new[] { -16.6f, -49.2f, 0.72f, 0.85f, 0.16f },
            new[] { -15.6f, -52.0f, 0.54f, 1.0f, 0.15f }, new[] { -16.8f, -55.0f, 0.28f, 1.2f, 0.14f }, new[] { -17.4f, -58.0f, 0.10f, 1.7f, 0.16f },
            // ağız: kıyı çizgisini geçer, yelpaze gibi açılıp denizin içinde söner
            new[] { -17.1f, -60.6f, 0.02f, 2.5f, 0.20f }, new[] { -16.7f, -63.2f, -0.02f, 3.6f, 0.24f }, new[] { -16.4f, -66.0f, -0.02f, 4.8f, 0.26f },
        };

        /// <summary>Kum payı: yarın dibindeki gölcükten sonra yatak çakıldan kuma döner (0 çakıl, 1 kum).</summary>
        public static float Sandy(float y) => Smooth(0.95f, 0.72f, y);
        /// <summary>Denize karışma: ağızda 1'den 0'a iner; şerit denizin üstünde kesik kenar bırakmaz.</summary>
        public static float Mouth(float z) => Smooth(-65.6f, -60.8f, z);
        private static float Smooth(float a, float b, float v) { var t = Math.Max(0f, Math.Min(1f, (v - a) / (b - a))); return t * t * (3f - 2f * t); }

        /// <summary>Şelalenin döküldüğü dudak ve düştüğü yer.</summary>
        public Sample Lip => Upper[Upper.Count - 1];
        public Sample Pool => Lower[0];

        public Stream()
        {
            Upper = Line(Up, 0f); Lower = Line(Down, Upper[Upper.Count - 1].S + 4f);
            _x0 = _z0 = float.MaxValue; _x1 = _z1 = float.MinValue;
            foreach (var l in new[] { Upper, Lower }) foreach (var s in l) { _x0 = Math.Min(_x0, s.X - 5f); _x1 = Math.Max(_x1, s.X + 5f); _z0 = Math.Min(_z0, s.Z - 5f); _z1 = Math.Max(_z1, s.Z + 5f); }
        }

        private static List<Sample> Line(float[][] p, float s0)
        {
            var o = new List<Sample>(); var len = s0;
            for (var i = 0; i + 1 < p.Length; i++)
            {
                float[] a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
                var n = Math.Max(3, (int)(Math.Sqrt((c[0] - b[0]) * (c[0] - b[0]) + (c[1] - b[1]) * (c[1] - b[1])) / 0.4));
                for (var k = i == 0 ? 0 : 1; k <= n; k++)
                {
                    var t = k / (float)n; float C(int j) => 0.5f * (2f * b[j] + (c[j] - a[j]) * t + (2f * a[j] - 5f * b[j] + 4f * c[j] - d[j]) * t * t + (3f * b[j] - a[j] - 3f * c[j] + d[j]) * t * t * t);
                    float x = C(0), z = C(1), y = b[2] + (c[2] - b[2]) * t;
                    if (o.Count > 0) { var q = o[o.Count - 1]; len += (float)Math.Sqrt((x - q.X) * (x - q.X) + (z - q.Z) * (z - q.Z)); }
                    var wob = 1f + 0.13f * (float)Math.Sin(len * 0.9f) + 0.08f * (float)Math.Sin(len * 2.3f + 1f);
                    o.Add(new Sample(x, z, y, (b[3] + (c[3] - b[3]) * t) * wob, b[4] + (c[4] - b[4]) * t, len));
                }
            }
            return o;
        }

        /// <summary>Su çizgisinden uzaklık (m; suyun içinde eksi); uzaktaysa 1000. <paramref name="at"/>: en yakın örnek.</summary>
        public float Edge(float x, float z, out Sample at)
        {
            at = default; if (x < _x0 || x > _x1 || z < _z0 || z > _z1) return 1000f;
            var best = 1000f; Near(Upper, x, z, ref best, ref at); Near(Lower, x, z, ref best, ref at); return best;
        }

        /// <summary>Her karede sorulur: bellek ayırmaz; karekök yalnız daha yakın olabilecek örnekte alınır.</summary>
        private static void Near(IReadOnlyList<Sample> l, float x, float z, ref float best, ref Sample at)
        {
            for (var i = 0; i < l.Count; i++)
            {
                var s = l[i]; float dx = x - s.X, dz = z - s.Z, q = dx * dx + dz * dz, r = best + s.W; if (r <= 0f || q >= r * r) continue;
                best = (float)Math.Sqrt(q) - s.W; at = s;
            }
        }

        public float Edge(float x, float z) => Edge(x, z, out _);
        public bool In(float x, float z) => Edge(x, z) < 0f;

        /// <summary>Yatağı araziye kazar (yalnız alçaltır). Yatağın kıyısı <see cref="Bank"/> metrede yumuşakça çimene kavuşur.</summary>
        public float Bed(float x, float z, float ground)
        {
            var e = Edge(x, z, out var s); if (e > Bank) return ground;
            var bed = s.Y - s.D * (e < 0f ? Math.Min(1f, 0.35f + 0.65f * -e / Math.Max(0.3f, s.W)) : 0.35f);
            if (e <= 0f) return Math.Min(ground, bed);
            var t = e / Bank; t = t * t * (3f - 2f * t); return Math.Min(ground, bed + (ground - bed) * t);
        }

        public BakedField Carve(BakedField f) => f.Reshape((x, z, h) => Bed(x, z, h));
    }
}
