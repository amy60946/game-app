using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    public enum RockKind { Boulder, Slab, Spire, Pebble }

    /// <summary>
    /// Kodla örülen kaya, sarılan kök, kütük, köprü ve mantar (23 Aralık 2026; kullanıcı: "kök sarmallı büyük kaya", "kütük detayındaki damarlar",
    /// "köprü halattan ve odundan"). Ölçüler metre. Köşe rengi: r kapanma, g ton, b yosun payı, a tür (0 kaya · 0,25 kabuk · 0,5 tahta · 0,75 halat · 1 düz).
    /// </summary>
    public static class NatureShape
    {
        public const float Rock = 0f, Bark = 0.25f, Plank = 0.5f, Rope = 0.75f, Plain = 1f;
        private const float Tau = (float)(Math.PI * 2);
        private static float R(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        private static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Kodla örülen kaya adları (yerleşimdeki r_*).</summary>
        public static bool Of(string asset, float size, int seed, out RockKind k)
        {
            k = asset == "r_pebble" ? RockKind.Pebble : asset == "r_boulder_b" ? (seed % 3 == 0 ? RockKind.Spire : RockKind.Slab) : size > 2.6f && seed % 4 == 0 ? RockKind.Spire : seed % 4 == 1 ? RockKind.Slab : RockKind.Boulder;
            return asset == "r_boulder" || asset == "r_boulder_b" || asset == "r_pebble";
        }

        // ------------------------------------------------------------ kaya

        /// <summary>Kaya gövdesi: düzlemlerle kesilmiş, kenarı yuvarlanmış, tabaka tabaka çıkıntılı kütle. Yönün yarıçapı kökler için de okunur.</summary>
        public sealed class Body
        {
            private readonly P3[] _n; private readonly float[] _d; private readonly float _sx, _sy, _sz, _ledge, _ph, _tilt; public readonly float Sink;
            internal Body(Random r, RockKind kind)
            {
                var k = kind == RockKind.Pebble ? 7 : kind == RockKind.Slab ? 9 : 12; _n = new P3[k]; _d = new float[k];
                for (var i = 0; i < k; i++)
                {
                    var a = Tau * (i * 0.618f + R(r, -0.12f, 0.12f)); var y = Lerp(-0.55f, 0.95f, (i + 0.5f) / k) + R(r, -0.12f, 0.12f); y = Math.Max(-0.98f, Math.Min(0.98f, y)); var q = (float)Math.Sqrt(1f - y * y);
                    _n[i] = new P3((float)Math.Cos(a) * q, y, (float)Math.Sin(a) * q); _d[i] = R(r, 0.66f, 0.98f);
                }
                _sx = kind == RockKind.Spire ? R(r, 0.46f, 0.6f) : R(r, 0.88f, 1.18f); _sz = kind == RockKind.Spire ? R(r, 0.42f, 0.58f) : R(r, 0.78f, 1.02f);
                _sy = kind == RockKind.Slab ? R(r, 0.40f, 0.54f) : kind == RockKind.Spire ? R(r, 1.35f, 1.7f) : kind == RockKind.Pebble ? R(r, 0.5f, 0.7f) : R(r, 0.76f, 1.0f);
                _ledge = kind == RockKind.Pebble ? 0f : kind == RockKind.Slab ? 0.10f : 0.065f; _ph = R(r, 0f, 6f); _tilt = R(r, -0.30f, 0.30f); Sink = 0.34f * _sy;
            }
            /// <summary>d yönünde (birim) yüzey noktası; taban yere gömülü (y = 0 zemin).</summary>
            internal P3 At(P3 d) { var rad = Rad(d); return new P3(d.X * rad * _sx, d.Y * rad * _sy + _sy * 0.62f, d.Z * rad * _sz); }
            /// <summary>d yönünde merkezden uzaklık (birim kaya, ölçeksiz).</summary>
            internal float Rad(P3 d)
            {
                // yumuşak en küçük: düzlem kesimleri keskin değil, aşınmış kenar
                float s = 0f; for (var i = 0; i < _n.Length; i++) { var c = P3.Dot(d, _n[i]); if (c > 0.05f) { var q = c / _d[i]; s += (float)Math.Pow(q, 9.0); } }
                var rad = s > 1e-6f ? (float)Math.Pow(s, -1.0 / 9.0) : 1f; rad = Math.Min(rad, 1.12f);
                var y = d.Y * rad; var lay = (y + d.X * rad * _tilt) * 4.2f + _ph; var fr = lay - (float)Math.Floor(lay);
                rad *= 1f + _ledge * (Smooth(fr / 0.7f) - (fr > 0.7f ? Smooth((fr - 0.7f) / 0.3f) : 0f) - 0.45f) * (1f - 0.7f * Math.Abs(d.Y)) + 0.022f * (float)Math.Sin(d.X * 11f + _ph) * (float)Math.Sin(d.Z * 9f + d.Y * 7f);
                return rad;
            }
            /// <summary>En yüksek nokta (ağaç kayanın tepesinde büyüyebilir).</summary>
            public float Top => At(new P3(0, 1, 0)).Y;
        }

        public static Body Shape(RockKind kind, int variant) => new Body(new Random(900 + 131 * (int)kind + 17 * variant), kind);

        /// <summary>Birim kaya: yatay yarıçap yaklaşık 1.</summary>
        public static TreeMesh Stone(RockKind kind, int variant, int detail)
        {
            var m = new TreeMesh(); Surface(m, Shape(kind, variant), detail, R(new Random(variant * 7 + 3), 0.2f, 0.8f), kind == RockKind.Pebble ? 0.35f : 0.8f); return m;
        }

        private static void Surface(TreeMesh m, Body b, int detail, float tone, float moss)
        {
            Ico(detail, out var dirs, out var tris); var o = m.Count; var p = new P3[dirs.Count]; var n = new P3[dirs.Count];
            for (var i = 0; i < p.Length; i++) p[i] = b.At(dirs[i]);
            for (var i = 0; i < tris.Count; i += 3)
            {
                var f = P3.Cross(p[tris[i + 1]] - p[tris[i]], p[tris[i + 2]] - p[tris[i]]);
                n[tris[i]] += f; n[tris[i + 1]] += f; n[tris[i + 2]] += f;
            }
            for (var i = 0; i < p.Length; i++) m.Add(p[i], n[i], 0f, 0f, Lerp(0.35f, 1f, Smooth(p[i].Y / 0.42f)), tone, moss, Rock);
            for (var i = 0; i < tris.Count; i += 3)
                if (p[tris[i]].Y > -0.12f || p[tris[i + 1]].Y > -0.12f || p[tris[i + 2]].Y > -0.12f) m.Tri(o + tris[i], o + tris[i + 1], o + tris[i + 2]);      // toprağın altı örülmez
        }

        /// <summary>Mağara ağzı (23 Aralık 2026): kaya kütlesi, kalın dudak ve içeri doğru daralıp kararan tünel tek ağda. Ağız +z'ye bakar, zemin y = 0.</summary>
        public const int CaveRing = 72, CaveLip = 5 * CaveSub; private const int CaveSub = 4;
        public static TreeMesh CaveMouth(int variant)
        {
            // iri bloklar: kemer boyunca ve derinlemesine çatlaklarla ayrılmış, kimi öne kimi arkaya kaçık
            float Block(float u, float v) { float Cell(float x, float y) { var q = (float)Math.Sin(x * 127.1f + y * 311.7f + variant) * 43758.55f; return q - (float)Math.Floor(q); } v += 0.5f * Cell((float)Math.Floor(u), 7f); float fu = u - (float)Math.Floor(u), fv = v - (float)Math.Floor(v); var edge = Math.Min(Math.Min(fu, 1f - fu), Math.Min(fv, 1f - fv)); return (Cell((float)Math.Floor(u), (float)Math.Floor(v)) - 0.5f) * Smooth(edge / 0.16f) - 0.38f * (1f - Smooth(edge / 0.10f)); }
            var m = new TreeMesh(); var b = Shape(RockKind.Boulder, variant); const int n = CaveRing;
            var prof = new[] { (3.75f, -3.6f, 1f, 0.75f), (3.70f, -2.4f, 1f, 0.8f), (3.45f, -1.0f, 1f, 0.75f), (3.12f, 0.15f, 1f, 0.65f), (2.72f, 0.78f, 1f, 0.45f), (2.30f, 0.92f, 0.92f, 0.28f), (2.00f, 0.62f, 0.74f, 0.20f), (1.84f, 0.0f, 0.52f, 0.22f), (1.74f, -0.9f, 0.34f, 0.24f), (1.62f, -2.0f, 0.20f, 0.24f), (1.42f, -3.0f, 0.12f, 0.2f), (1.10f, -3.7f, 0.08f, 0.1f) };
            const int sub = CaveSub; var rows = (prof.Length - 1) * sub + 1; var p = new P3[rows * (n + 1)]; var ao = new float[rows];
            for (var j = 0; j < rows; j++)
            {
                var q = Math.Min(prof.Length - 2, j / sub); var t = (j - q * sub) / (float)sub; var (r0, z0, a0, k0) = prof[q]; var (r1, z1, a1, k1) = prof[q + 1]; float r = Lerp(r0, r1, t), z = Lerp(z0, z1, t), k = Lerp(k0, k1, t); ao[j] = Lerp(a0, a1, t);
                for (var i = 0; i <= n; i++)
                {
                    var a = (-10f + 200f * i / n) * (float)Math.PI / 180f; var d = new P3((float)Math.Cos(a), (float)Math.Sin(a), 0.32f * z + 0.4f).Norm();
                    var crag = 1f + k * 0.8f * (b.Rad(d) - 0.86f) + k * 0.10f * (float)Math.Sin(a * 7f + z * 2.3f) * (float)Math.Sin(z * 3.1f + a * 2f) + k * (0.20f * Block(a * 2.3f + 0.12f * (float)Math.Sin(z * 2f), z * 0.72f + 0.2f * (float)Math.Sin(a * 3f)) + 0.055f * Block(a * 6.1f + z * 0.3f, z * 1.9f + a)); var tall = 1.10f + 0.10f * (float)Math.Sin(a * 2f + 0.6f) * k;
                    p[j * (n + 1) + i] = new P3((float)Math.Cos(a) * r * crag * 1.04f, (float)Math.Sin(a) * r * crag * tall, z + 0.16f * k * (float)Math.Sin(a * 5f + 1f) + 0.10f * k * (float)Math.Sin(a * 11f));
                }
            }
            var nr = new P3[p.Length]; var o = m.Count; var w = n + 1;
            for (var j = 0; j < rows - 1; j++) for (var i = 0; i < n; i++) { int x = j * w + i, y = x + 1, u = x + w, v = u + 1; foreach (var (f, g, h) in new[] { (x, y, u), (y, v, u) }) { var c = P3.Cross(p[g] - p[f], p[h] - p[f]); nr[f] += c; nr[g] += c; nr[h] += c; } }
            for (var j = 0; j < rows; j++) for (var i = 0; i < w; i++) { var x = j * w + i; m.Add(p[x], nr[x], 0f, 0f, ao[j] * Lerp(0.45f, 1f, Smooth(p[x].Y / 0.5f)), 0.42f, j < 4 * sub ? 0.8f : 0.1f, Rock); }
            for (var j = 0; j < rows - 1; j++) for (var i = 0; i < n; i++) { int x = o + j * w + i, u = x + w; m.Tri(x, x + 1, u); m.Tri(x + 1, u + 1, u); }      // dış yüz dışarı, tünelin yüzü içeri bakar (27 Aralık 2026: tersti, kaya kütlesi hiç çizilmiyordu)
            return m;
        }

        private static void Ico(int detail, out List<P3> v, out List<int> t)
        {
            var g = (1f + (float)Math.Sqrt(5)) / 2f; v = new List<P3>();
            foreach (var q in new[] { new P3(-1, g, 0), new P3(1, g, 0), new P3(-1, -g, 0), new P3(1, -g, 0), new P3(0, -1, g), new P3(0, 1, g), new P3(0, -1, -g), new P3(0, 1, -g), new P3(g, 0, -1), new P3(g, 0, 1), new P3(-g, 0, -1), new P3(-g, 0, 1) }) v.Add(q.Norm());
            t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (var k = 0; k < detail; k++)
            {
                var mid = new Dictionary<long, int>(); var nt = new List<int>(t.Count * 4); var vv = v;
                int Mid(int a, int b) { var key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (!mid.TryGetValue(key, out var i)) { vv.Add(((vv[a] + vv[b]) * 0.5f).Norm()); mid[key] = i = vv.Count - 1; } return i; }
                for (var i = 0; i < t.Count; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = Mid(a, b), y = Mid(b, c), z = Mid(c, a); nt.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); }
                t = nt;
            }
        }

        // ------------------------------------------------------------ boru (kök, dal, halat, kütük)

        /// <summary>Yol boyunca boru; uv.x çevre (m), uv.y boy (m). rad: noktanın yarıçapı; bump: kesitin düzensizliği.</summary>
        internal static void Tube(TreeMesh m, IList<P3> path, Func<int, float> rad, int sides, float kind, float tone, Func<int, float> ao, float moss, float rough = 0f, int seed = 1, bool cap = false)
        {
            var o = m.Count; P3 up = new P3(0, 1, 0), prev = default; float len = 0f; var r = new Random(seed); var ph = R(r, 0, 6);
            for (var i = 0; i < path.Count; i++)
            {
                var t = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).Norm();
                if (i == 0) { var a = Math.Abs(t.Y) > 0.9f ? new P3(1, 0, 0) : up; prev = P3.Cross(a, t).Norm(); } else { prev = (prev - t * P3.Dot(prev, t)).Norm(); len += (path[i] - path[i - 1]).Len; }
                var b = P3.Cross(t, prev);
                for (var s = 0; s <= sides; s++)
                {
                    var q = Tau * s / sides; var d = prev * (float)Math.Cos(q) + b * (float)Math.Sin(q);
                    var rr = rad(i) * (1f + rough * (0.6f * (float)Math.Sin(q * 3f + ph + i * 0.4f) + 0.4f * (float)Math.Sin(q * 5f - i * 0.7f + ph * 2f)));
                    m.Add(path[i] + d * rr, d, q / Tau * Math.Max(0.6f, rad(0) * Tau), len, ao(i), tone, moss, kind);
                }
            }
            for (var i = 0; i < path.Count - 1; i++) for (var s = 0; s < sides; s++) { int a = o + i * (sides + 1) + s, c = a + sides + 1; m.Tri(a, a + 1, c); m.Tri(a + 1, c + 1, c); }
            if (cap) { Disc(m, path[0], (path[0] - path[1]).Norm(), rad(0) * 0.99f, sides, seed); Disc(m, path[path.Count - 1], (path[path.Count - 1] - path[path.Count - 2]).Norm(), rad(path.Count - 1) * 0.99f, sides, seed + 1); }
        }

        /// <summary>İşlenmiş ahşap çubuk (tekne küpeştesi, direk, bumba): iki uç yarıçapı arasında incelir.</summary>
        public static void Pole(TreeMesh m, IList<P3> path, float r0, float r1, int sides, bool cap) => Tube(m, path, i => r0 + (r1 - r0) * i / Math.Max(1, path.Count - 1), sides, Plank, 0.6f, i => 0.95f, 0f, 0f, 3, cap);

        /// <summary>Kesik ucu: yıl halkaları (uv.x yarıçap).</summary>
        private static void Disc(TreeMesh m, P3 c, P3 n, float r, int sides, int seed)
        {
            var a = Math.Abs(n.Y) > 0.9f ? new P3(1, 0, 0) : new P3(0, 1, 0); var s = P3.Cross(a, n).Norm(); var u = P3.Cross(n, s); var o = m.Add(c + n * (r * 0.03f), n, 0f, seed * 0.37f, 0.95f, 0.95f, 0.15f, Plank);
            for (var i = 0; i <= sides; i++) { var q = Tau * i / sides; m.Add(c + (s * (float)Math.Cos(q) + u * (float)Math.Sin(q)) * r, n, r, seed * 0.37f + i * 0.02f, 0.7f, 0.95f, 0.25f, Plank); }
            for (var i = 0; i < sides; i++) m.Tri(o, o + 1 + i, o + 2 + i);
        }

        /// <summary>Kutu (tahta): uv.y uzun kenar boyunca, damarlar o yönde akar.</summary>
        internal static void Board(TreeMesh m, P3 c, P3 x, P3 y, P3 z, float hx, float hy, float hz, float tone, float ao, float moss)
        {
            foreach (var (n, a, b, hn, ha, hb) in new[] { (y, x, z, hy, hx, hz), (y * -1f, x * -1f, z, hy, hx, hz), (z, x, y * -1f, hz, hx, hy), (z * -1f, x, y, hz, hx, hy), (x, z * -1f, y * -1f, hx, hz, hy), (x * -1f, z, y * -1f, hx, hz, hy) })
            {
                var o = m.Count; var longA = ha >= hb;
                foreach (var (p, q) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    m.Add(c + n * hn + a * (ha * p) + b * (hb * q), n, longA ? q * hb : p * ha, longA ? p * ha : q * hb, ao, Math.Min(tone, 0.89f), moss, Plank);
                if (P3.Dot(P3.Cross(a, b), n) > 0f) { m.Tri(o, o + 1, o + 2); m.Tri(o, o + 2, o + 3); } else { m.Tri(o, o + 2, o + 1); m.Tri(o, o + 3, o + 2); }
            }
        }

        // ------------------------------------------------------------ köklerin sardığı kaya

        /// <summary>Kökler kayanın tepesinden iner, yüzeyi izler, kimi çatallanır, yere girip dışarı uzar. s: kayanın yarıçapı (m).</summary>
        public static TreeMesh Rooted(int variant, float s)
        {
            var m = new TreeMesh(); var kind = variant % 3 == 2 ? RockKind.Slab : RockKind.Boulder; var b = Shape(kind, 20 + variant); var r = new Random(4000 + variant * 77);
            var tmp = new TreeMesh(); Surface(tmp, b, 3, 0.35f, 1f); for (var i = 0; i < tmp.Count; i++) m.Add(new P3(tmp.V[i * 3], tmp.V[i * 3 + 1], tmp.V[i * 3 + 2]) * s, new P3(tmp.N[i * 3], tmp.N[i * 3 + 1], tmp.N[i * 3 + 2]), 0, 0, tmp.C[i * 4], tmp.C[i * 4 + 1], 1f, Rock); m.T.AddRange(tmp.T);
            var n = 7 + variant % 3; var a0 = R(r, 0, Tau);
            for (var k = 0; k < n; k++)
            {
                var a = a0 + Tau * (k + R(r, -0.28f, 0.28f)) / n; var w = R(r, 0.085f, 0.150f) * (float)Math.Sqrt(s); Root(m, b, r, a, 0.02f, w, s, R(r, 0.25f, 0.75f), k);
                if (r.NextDouble() < 0.7) Root(m, b, r, a + R(r, 0.22f, 0.5f) * (r.NextDouble() < 0.5 ? -1 : 1), R(r, 0.28f, 0.5f), w * 0.55f, s, 0.5f, k + 40, a);
            }
            return m;
        }

        private static void Root(TreeMesh m, Body b, Random r, float az, float from, float w, float s, float tone, int seed, float azFrom = float.NaN)
        {
            const int N = 24; var path = new List<P3>(); var ph = R(r, 0, 6); var amp = R(r, 0.10f, 0.24f); var outLen = R(r, 0.5f, 1.3f); P3 last = default; var wide = 0f;
            for (var i = 0; i <= N; i++)
            {
                var u = i / (float)N; var t = Lerp(from, 1.28f, u);
                if (t <= 1f)
                {
                    var a = az + amp * (float)Math.Sin(t * 7f + ph) * t; if (!float.IsNaN(azFrom)) a = Lerp(azFrom, a, Smooth(u * 3.2f));
                    var pol = t * 1.98f; var d = new P3((float)(Math.Cos(a) * Math.Sin(pol)), (float)Math.Cos(pol), (float)(Math.Sin(a) * Math.Sin(pol)));
                    var p = b.At(d) * s; var e = b.At((d + new P3(0, 0.02f, 0)).Norm()) * s; var hor = new P3(p.X, 0, p.Z).Norm(); var nn = (hor * (float)Math.Sin(pol) + new P3(0, (float)Math.Cos(pol) + 0.15f, 0)).Norm();
                    p += nn * (w * 0.42f); if (p.Y < 0.02f) p = new P3(p.X, 0.02f, p.Z);
                    // kayanın altı içeri kaçsa da kök dışarıda, aşağı doğru iner
                    var rh = (float)Math.Sqrt(p.X * p.X + p.Z * p.Z); if (rh < wide && p.Y < last.Y) p = new P3(hor.X * wide, p.Y, hor.Z * wide); wide = Math.Max(wide, rh);
                    path.Add(p); last = p;
                }
                else { var q = (t - 1f) / 0.28f; var hor = new P3((float)Math.Cos(az), 0, (float)Math.Sin(az)); var side = new P3(-hor.Z, 0, hor.X); path.Add(new P3(last.X, 0, last.Z) + hor * (outLen * q) + side * (0.22f * (float)Math.Sin(q * 3f + ph)) + new P3(0, Lerp(0.05f, -0.10f, q * q), 0)); }
            }
            for (var q = 0; q < 2; q++) { var c = path.ToArray(); for (var i = 1; i < path.Count - 1; i++) path[i] = c[i] * 0.5f + (c[i - 1] + c[i + 1]) * 0.25f; }      // köşesiz, akan kıvrım
            Tube(m, path, i => w * Lerp(1.15f, 0.34f, (float)Math.Pow(i / (float)N, 1.3)) * (1f + 0.13f * (float)Math.Sin(i * 1.3f + ph)), 7, Bark, tone, i => Lerp(0.95f, 0.72f, i / (float)N), 0.75f, 0.10f, seed);
        }

        // ------------------------------------------------------------ devrilmiş dev kütük

        public static TreeMesh Log(int variant, float length, float radius, int sides = 14)
        {
            var m = new TreeMesh(); var r = new Random(6000 + variant * 31); var n = Math.Max(6, (int)(length * 2.2f)); var path = new List<P3>(); var bend = R(r, -0.20f, 0.20f);
            for (var i = 0; i <= n; i++) { var u = i / (float)n; path.Add(new P3((u - 0.5f) * length, radius * 0.80f + 0.05f * (float)Math.Sin(u * 5f + variant), bend * (float)Math.Sin(u * Math.PI))); }
            Tube(m, path, i => radius * Lerp(1.08f, 0.82f, i / (float)n) * (1f + 0.05f * (float)Math.Sin(i * 1.3f + variant)), sides, Bark, R(r, 0.3f, 0.7f), i => 0.92f, 1f, 0.045f, variant + 9, true);
            for (var k = 0; k < 3 + variant % 2; k++)      // kırık dal dipleri
            {
                var u = R(r, 0.15f, 0.85f); var a = R(r, 0.3f, 2.8f); var d = new P3(R(r, -0.35f, 0.35f), (float)Math.Sin(a), (float)Math.Cos(a)).Norm(); var c = new P3((u - 0.5f) * length, radius * 0.8f, bend * (float)Math.Sin(u * Math.PI)); var l = R(r, 0.22f, 0.6f);
                Tube(m, new List<P3> { c + d * (radius * 0.7f), c + d * (radius * 0.95f + l * 0.5f), c + d * (radius * 0.95f + l) }, i => radius * (0.26f - 0.05f * i), 6, Bark, 0.5f, i => 0.9f, 0.6f, 0.06f, k + 3, true);
            }
            return m;
        }

        /// <summary>Kıyıya vurmuş ağaç: kabuğu soyulmuş, kıvrık, uca incelen gövde; kırık dal dipleri, iki ucu kapalı (boyu ~1,6 m).</summary>
        public static TreeMesh Driftwood(int variant)
        {
            var m = new TreeMesh(); var r = new Random(6900 + variant * 37); const int n = 9; var path = new List<P3>(); var ph = R(r, 0f, 6f); var bend = R(r, 0.07f, 0.12f);
            for (var i = 0; i <= n; i++) { var u = i / (float)n; path.Add(new P3((u - 0.5f) * 1.6f, 0.085f + 0.05f * u * u, bend * (float)Math.Sin(u * 4.2f + ph))); }
            Tube(m, path, i => Lerp(0.115f, 0.050f, i / (float)n) * (i == 0 ? 0.82f : 1f + 0.10f * (float)Math.Sin(i * 1.9f + ph)), 12, Plank, R(r, 0.3f, 0.7f), i => 0.92f, 0f, 0.10f, variant + 41, true);
            for (var k = 0; k < 3; k++)      // kırık dallar
            {
                var at = path[2 + k * 2]; var a = 0.5f + k * 1.0f + R(r, -0.2f, 0.2f); var d = new P3(R(r, 0.2f, 0.7f), (float)Math.Sin(a), (float)Math.Cos(a)).Norm(); var l = R(r, 0.12f, 0.24f);
                Tube(m, new List<P3> { at + d * 0.04f, at + d * (0.06f + l * 0.5f), at + d * (0.06f + l) + new P3(0.03f, 0.01f, 0f) }, i => 0.036f - 0.009f * i, 8, Plank, 0.45f, i => 0.9f, 0f, 0.08f, k + 47, true);
            }
            return m;
        }

        /// <summary>Oturulan kütük: dibi köklere açılan kesik gövde, üstünde yaş halkaları (kök ucundan uca ~1,2 m, boy 0,7 m).</summary>
        public static TreeMesh Stump(int variant)
        {
            var m = new TreeMesh(); var r = new Random(6500 + variant * 17); var lean = R(r, -0.03f, 0.03f); var flare = new[] { 1.38f, 1.16f, 1.03f, 0.98f, 0.96f, 0.95f }; var path = new List<P3>();
            for (var i = 0; i < flare.Length; i++) { var u = i / (float)(flare.Length - 1); path.Add(new P3(lean * u, -0.06f + 0.72f * (float)Math.Pow(u, 1.3), -lean * u)); }
            Tube(m, path, i => 0.38f * flare[i], 20, Bark, R(r, 0.3f, 0.7f), i => i == 0 ? 0.55f : 0.92f, 1f, 0.05f, variant + 21, true); var n = 4 + variant % 2; var ph = R(r, 0f, 6f);
            for (var k = 0; k < n; k++)
            {
                var a = ph + Tau * k / n + R(r, -0.3f, 0.3f); var d = new P3((float)Math.Cos(a), 0f, (float)Math.Sin(a)); var l = R(r, 0.16f, 0.26f);
                Tube(m, new List<P3> { d * 0.30f + new P3(0, 0.20f, 0), d * 0.46f + new P3(0, 0.07f, 0), d * (0.50f + l) + new P3(0, -0.06f, 0) }, i => 0.13f - 0.035f * i, 9, Bark, 0.5f, i => 0.8f, 0.6f, 0.05f, k + 5, false);
            }
            return m;
        }

        // ------------------------------------------------------------ mantarlar

        /// <summary>Boy boy mantar öbeği: ince sap, yuvarlak şapka, altında açık renk etek. Renk: kırmızı benekli ya da altın sarısı.</summary>
        public static TreeMesh Mushrooms(int variant)
        {
            var m = new TreeMesh(); var r = new Random(8000 + variant * 13); var n = 5 + variant % 3;
            for (var i = 0; i < n; i++)
            {
                var a = i * 2.4f; var d = 0.10f + 0.085f * i * R(r, 0.7f, 1.2f); var c = new P3((float)Math.Cos(a) * d, -0.01f, (float)Math.Sin(a) * d); var h = R(r, 0.12f, 0.30f) * (i == 0 ? 1.25f : 1f); var cap = h * R(r, 0.42f, 0.58f); var lean = new P3(R(r, -0.05f, 0.05f), 0, R(r, -0.05f, 0.05f));
                Tube(m, new List<P3> { c, c + lean * 0.4f + new P3(0, h * 0.5f, 0), c + lean + new P3(0, h, 0) }, k => cap * (0.27f - 0.05f * k), 6, Plain, 0.62f, k => 0.55f + 0.2f * k, 0f);
                for (var q = m.Count - 21; q < m.Count; q++) { m.Uv[q * 2] = 0.05f; m.Uv[q * 2 + 1] = 0f; }      // palet: sap
                Cap(m, c + lean + new P3(0, h * 0.94f, 0), cap, variant % 2 == 0 ? 0.35f : 0.65f, r);
            }
            return m;
        }

        /// <summary>Zıplatan mantar (25 Aralık 2026): tek iri, basık şapka (yarıçap ~0,85 m), kabarık benekler, altında lameller,
        /// sapında etek; dibinde iki küçük kardeşi. Üstüne basılan yer düzdür.</summary>
        public static TreeMesh BounceShroom()
        {
            var m = new TreeMesh(); var r = new Random(77); const int S = 40, K = 12; const float Rad = 0.85f, Up = 0.36f;
            Trunk(m, new P3(0, -0.04f, 0), 0.46f, 0.25f, 0.17f, r);
            float H(float t) => Up + 0.30f * (float)Math.Pow(Math.Max(0f, 1f - t * t), 0.62) - 0.05f * t * t * t * t;      // t: 0 tepe, 1 kenar
            var o = m.Count;
            for (var j = 0; j <= K; j++) for (var i = 0; i <= S; i++)
            {
                var t = (float)Math.Sin(j / (float)K * Math.PI / 2); var a = Tau * i / S; var wave = 1f + 0.025f * (float)Math.Sin(a * 3f + 1f) * t; var y = H(t);
                var g = t > 0.985f ? 6f : (H(Math.Max(0f, t - 0.02f)) - H(Math.Min(1f, t + 0.02f))) / (Rad * 0.04f); var n = new P3((float)Math.Cos(a) * g, 1f, (float)Math.Sin(a) * g).Norm();
                m.Add(new P3((float)Math.Cos(a) * Rad * t * wave, y, (float)Math.Sin(a) * Rad * t * wave), n, 0.35f, 0.9f, 1f, 0.35f + 0.65f * t * t, 0f, Plain);
            }
            for (var j = 0; j < K; j++) for (var i = 0; i < S; i++) { int a = o + j * (S + 1) + i, b = a + S + 1; m.Tri(a, a + 1, b); m.Tri(a + 1, b + 1, b); }
            const int L = 72; var u = m.Count;      // lameller: sapın dibinden kenara inen ince kıvrımlar
            for (var i = 0; i <= L; i++)
            {
                var a = Tau * i / L; var c = (float)Math.Cos(a); var q = (float)Math.Sin(a); var fold = i % 2 == 0 ? 0f : 0.045f; var side = i % 2 == 0 ? 0.6f : -0.6f; var n = new P3(-q * side, -0.8f, c * side).Norm();
                m.Add(new P3(c * 0.16f, Up + 0.10f + fold * 0.6f, q * 0.16f), n, 0.05f, 0f, 0.42f, 0.55f, 0f, Plain); m.Add(new P3(c * Rad * 0.985f, H(1f) + 0.012f + fold * 0.35f, q * Rad * 0.985f), n, 0.05f, 0f, i % 2 == 0 ? 0.85f : 0.5f, 0.75f, 0f, Plain);
            }
            for (var i = 0; i < L; i++) { int a = u + i * 2, b = a + 2; m.Tri(a, a + 1, b); m.Tri(b, a + 1, b + 1); }      // aşağı bakar: şapkanın altı alttan görünür
            for (var k = 0; k < 30; k++)      // benekler: tepede iri, kenarda ufak
            {
                var t = (float)Math.Sqrt((k + 0.6f) / 31f) * 0.93f; var a = k * 2.39996f; var y = H(t); var g = (H(Math.Max(0f, t - 0.03f)) - H(t + 0.03f)) / (Rad * 0.06f);
                Wart(m, new P3((float)Math.Cos(a) * Rad * t, y, (float)Math.Sin(a) * Rad * t), new P3((float)Math.Cos(a) * g, 1f, (float)Math.Sin(a) * g).Norm(), R(r, 0.055f, 0.100f) * (1.20f - 0.55f * t), r);
            }
            foreach (var (x, z, h, c) in new[] { (0.62f, 0.52f, 0.20f, 0.15f), (-0.50f, 0.72f, 0.15f, 0.11f) }) { Trunk(m, new P3(x, -0.03f, z), h, c * 0.30f, c * 0.22f, r); Cap(m, new P3(x, h * 0.92f, z), c, 0.35f, r); }
            return m;
        }

        private static void Trunk(TreeMesh m, P3 c, float h, float r0, float r1, Random r)
        {
            const int S = 18, K = 7; var o = m.Count; var ph = R(r, 0f, 6f);
            for (var j = 0; j <= K; j++) for (var i = 0; i <= S; i++)
            {
                var t = j / (float)K; var a = Tau * i / S; var ring = j == 5 ? 1.32f : 1f; var rad = (Lerp(r0, r1, t) + r0 * 0.35f * (1f - t) * (1f - t) * (1f - t)) * ring * (1f + 0.03f * (float)Math.Sin(a * 9f + ph));
                m.Add(c + new P3((float)Math.Cos(a) * rad, h * (j == 5 ? 0.66f : t), (float)Math.Sin(a) * rad), new P3((float)Math.Cos(a), j == 5 ? 0.5f : 0.1f, (float)Math.Sin(a)).Norm(), 0.05f, 0f, 0.45f + 0.5f * Math.Min(1f, t * 2f), 0.92f, 0f, Plain);
            }
            for (var j = 0; j < K; j++) for (var i = 0; i < S; i++) { int a = o + j * (S + 1) + i, b = a + S + 1; m.Tri(a, b, a + 1); m.Tri(a + 1, b, b + 1); }
        }

        private static void Wart(TreeMesh m, P3 c, P3 up, float rad, Random r)
        {
            const int S = 8; var side = new P3(up.Y, -up.X, 0f).Norm(); var fwd = new P3(side.Y * up.Z - side.Z * up.Y, side.Z * up.X - side.X * up.Z, side.X * up.Y - side.Y * up.X); var top = m.Add(c + up * (rad * 0.42f), up, 0.05f, 0f, 1f, 1f, 0f, Plain); var ph = R(r, 0f, 6f);
            for (var q = 0; q < 2; q++) for (var i = 0; i < S; i++)
            {
                var a = Tau * i / S + ph; var d = side * (float)Math.Cos(a) + fwd * (float)Math.Sin(a); var w = rad * (q == 0 ? 0.62f : 1f) * R(r, 0.86f, 1.10f);
                m.Add(c + d * w + up * (q == 0 ? rad * 0.30f : -0.012f), (up * (q == 0 ? 0.8f : 0.25f) + d).Norm(), 0.05f, 0f, q == 0 ? 1f : 0.62f, 0.96f, 0f, Plain);
            }
            for (var i = 0; i < S; i++) { var j = (i + 1) % S; m.Tri(top, top + 1 + j, top + 1 + i); m.Tri(top + 1 + i, top + 1 + j, top + 1 + S + i); m.Tri(top + 1 + j, top + 1 + S + j, top + 1 + S + i); }
        }

        private static void Cap(TreeMesh m, P3 c, float rad, float pal, Random r)
        {
            const int S = 10, K = 4; var o = m.Count;
            for (var j = 0; j <= K; j++) for (var i = 0; i <= S; i++)
            {
                var a = Tau * i / S; var t = j / (float)K * 1.65f; var d = new P3((float)(Math.Cos(a) * Math.Sin(t)), (float)Math.Cos(t), (float)(Math.Sin(a) * Math.Sin(t)));
                m.Add(c + new P3(d.X * rad, d.Y * rad * 0.72f, d.Z * rad), d, pal, j / (float)K, j == K ? 0.55f : 1f, 0.85f, 0f, Plain);
            }
            for (var j = 0; j < K; j++) for (var i = 0; i < S; i++) { int a = o + j * (S + 1) + i, b = a + S + 1; m.Tri(a, a + 1, b); m.Tri(a + 1, b + 1, b); }
            var u = m.Add(c + new P3(0, rad * 0.10f, 0), new P3(0, -1, 0), 0.05f, 0f, 0.7f, 0.9f, 0f, Plain);      // şapkanın altı
            for (var i = 0; i <= S; i++) { var a = Tau * i / S; m.Add(c + new P3((float)Math.Cos(a) * rad * 0.99f, -rad * 0.05f, (float)Math.Sin(a) * rad * 0.99f), new P3(0, -1, 0), 0.05f, 0f, 0.45f, 0.9f, 0f, Plain); }
            for (var i = 0; i < S; i++) m.Tri(u, u + 1 + i, u + 2 + i);
        }

        // ------------------------------------------------------------ köprüler (x boyunca, ortası 0; y = 0 ayak basılan yer)

        /// <summary>Kütük köprü: yan yana yatık kalın gövdeler, iki kalın kiriş, uçlarda kazık.</summary>
        public static TreeMesh LogBridge(float length, float width)
        {
            var m = new TreeMesh(); var r = new Random(77); var x = new P3(1, 0, 0); var n = (int)(length / 0.36f);
            foreach (var s in new[] { -1f, 1f })
                Tube(m, new List<P3> { new P3(-length * 0.56f, -0.36f, s * width * 0.34f), new P3(0, -0.28f, s * width * 0.34f), new P3(length * 0.56f, -0.36f, s * width * 0.34f) }, i => 0.19f, 9, Bark, 0.4f, i => 0.6f, 0.7f, 0.04f, 3, true);
            for (var i = 0; i < n; i++)
            {
                var px = (i - (n - 1) * 0.5f) * (length / n); var hw = width * 0.5f + R(r, 0.02f, 0.26f); var rr = R(r, 0.155f, 0.185f); var arc = 0.10f * (1f - 4f * px * px / (length * length)); var sk = R(r, -0.05f, 0.05f);
                Tube(m, new List<P3> { new P3(px - sk, arc - rr + 0.02f, -hw), new P3(px, arc - rr + 0.02f + R(r, -0.012f, 0.012f), 0), new P3(px + sk, arc - rr + 0.02f, hw - R(r, 0f, 0.15f)) }, k => rr, 9, Bark, R(r, 0.2f, 0.85f), k => 0.95f, 0.55f, 0.03f, i + 11, true);
            }
            foreach (var ex in new[] { -1f, 1f }) foreach (var s in new[] { -1f, 1f })
                { var c = new P3(ex * length * 0.53f, 0, s * (width * 0.5f + 0.12f)); Tube(m, new List<P3> { c - new P3(0, 0.6f, 0), c + new P3(0.02f, 0.25f, 0), c + new P3(-0.02f, R(r, 0.55f, 0.78f), 0.02f) }, i => 0.13f - 0.008f * i, 8, Bark, 0.55f, i => 0.9f, 0.9f, 0.05f, 5, true); }
            return m;
        }

        /// <summary>Halat köprünün o noktadaki sarkması (yürüyen de bu eğriyi izler).</summary>
        public static float Sag(float x, float length) { var q = 2f * x / length; return -length * RopeSag * Math.Max(0f, 1f - q * q); }
        public const float RopeSag = 0.045f;

        /// <summary>Halat köprü: sarkan döşeme, aralıklı ve eğri tahtalar, iki el halatı, dikey bağlar, uçta dört direk ve taş ayak.</summary>
        public static TreeMesh RopeBridge(float length, float width)
        {
            var m = new TreeMesh(); var r = new Random(91); var n = (int)(length / 0.42f); var hw = width * 0.5f; P3 X = new P3(1, 0, 0), Z = new P3(0, 0, 1);
            for (var i = 0; i < n; i++)
            {
                var px = (i - (n - 1) * 0.5f) * (length / n); var y = Sag(px, length); var sl = (Sag(px + 0.05f, length) - y) / 0.05f; var t = new P3(1, sl, 0).Norm(); var up = P3.Cross(Z, t); var yaw = R(r, -0.05f, 0.05f);
                var ax = (t + Z * yaw).Norm(); var az = P3.Cross(ax, up); Board(m, new P3(px, y - 0.035f, R(r, -0.05f, 0.05f)), ax, up, az, length / n * R(r, 0.36f, 0.45f), 0.035f, hw + R(r, -0.06f, 0.10f), R(r, 0f, 0.88f), 0.95f, 0.30f);
            }
            foreach (var s in new[] { -1f, 1f })
            {
                List<P3> Line(float h, float extra, float side) { var l = new List<P3>(); for (var i = 0; i <= 18; i++) { var px = Lerp(-0.5f, 0.5f, i / 18f) * (length + 0.5f); l.Add(new P3(px, h + Sag(px, length) * extra, side)); } return l; }
                var hand = Line(0.86f, 1.15f, s * (hw + 0.06f)); Tube(m, hand, i => 0.034f, 6, Rope, 0.7f, i => 1f, 0f); Tube(m, Line(-0.06f, 1f, s * (hw - 0.12f)), i => 0.036f, 6, Rope, 0.4f, i => 0.8f, 0f); Tube(m, Line(0.42f, 1.08f, s * (hw + 0.05f)), i => 0.020f, 5, Rope, 0.55f, i => 1f, 0f);
                for (var i = 1; i < 18; i++) { var p = hand[i]; Tube(m, new List<P3> { p, new P3(p.X + R(r, -0.05f, 0.05f), Sag(p.X, length) - 0.05f, s * (hw - 0.02f)) }, k => 0.016f, 4, Rope, 0.5f, k => 0.95f, 0f); }
                foreach (var ex in new[] { -1f, 1f })
                {
                    var c = new P3(ex * (length * 0.5f + 0.22f), 0, s * (hw + 0.08f)); Tube(m, new List<P3> { c + new P3(ex * 0.10f, -0.7f, 0), c, c + new P3(ex * -0.03f, 0.6f, 0), c + new P3(ex * -0.05f, 1.16f, 0) }, i => 0.115f - 0.008f * i, 8, Bark, 0.6f, i => i == 0 ? 0.6f : 0.95f, 0.7f, 0.05f, 6, true);
                    for (var q = 0; q < 3; q++) { var h = 0.80f + q * 0.055f; var ring = new List<P3>(); for (var i = 0; i <= 10; i++) { var a = Tau * i / 10f; ring.Add(c + new P3(ex * -0.04f + 0.118f * (float)Math.Cos(a), h + i * 0.005f, 0.118f * (float)Math.Sin(a))); } Tube(m, ring, i => 0.026f, 5, Rope, 0.5f, i => 0.9f, 0f); }
                }
            }
            return m;
        }
    }
}
