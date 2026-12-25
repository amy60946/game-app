using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    public enum TreeKind { Pine, Cypress, Round, Birch, Blossom, Bush }

    /// <summary>Kodla örülen ağacın ağı (Unity'siz). Birim: süs boyu (s) = 1; oyunda p.Size ile büyür. Köşe rengi: r kapanma (içeride koyu),
    /// g dal tonu, b esneklik (rüzgâr), a tür (1 gövde, 0,5 taç içi dolgu, 0 yaprak kartı).</summary>
    public sealed class TreeMesh
    {
        public readonly List<float> V = new List<float>(), N = new List<float>(), Uv = new List<float>(), C = new List<float>();
        public readonly List<int> T = new List<int>();
        public int Count => V.Count / 3;
        public int Triangles => T.Count / 3;
        internal int Add(P3 p, P3 n, float u, float v, float ao, float tone, float flex, float kind)
        {
            V.Add(p.X); V.Add(p.Y); V.Add(p.Z); n = n.Norm(); N.Add(n.X); N.Add(n.Y); N.Add(n.Z); Uv.Add(u); Uv.Add(v);
            C.Add(ao); C.Add(tone); C.Add(flex); C.Add(kind); return Count - 1;
        }
        internal void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
    }

    public readonly struct P3
    {
        public readonly float X, Y, Z;
        public P3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static P3 operator +(P3 a, P3 b) => new P3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static P3 operator -(P3 a, P3 b) => new P3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static P3 operator *(P3 a, float k) => new P3(a.X * k, a.Y * k, a.Z * k);
        public float Len => (float)Math.Sqrt(X * X + Y * Y + Z * Z);
        public P3 Norm() { var l = Len; return l < 1e-6f ? new P3(0, 1, 0) : this * (1f / l); }
        public static P3 Cross(P3 a, P3 b) => new P3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(P3 a, P3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    /// <summary>
    /// Dal dal ağaçlar (23 Aralık 2026, kullanıcı: "çam ağacında dalların tek tek görülmesi, dallar arası aralıklar, simetrik olmayıp gerçek gibi
    /// durmaları"). Çam: düzensiz aralıklı dal katları, her dal ayrı uzunluk/eğim/yön, bazıları eksik, altta kuru dallar ve çıplak gövde.
    /// Yapraklılar: gövdeden ayrılan kollar, her kolun ucunda yaprak kartlarından topak. Dal resmi art/code3d/foliage/yaprak_atlasi.py.
    /// </summary>
    public static class TreeShape
    {
        public const float Height = 1.18f;      // önceki modellerin boyu: yerleşim aynen kalır
        private const float Tau = (float)(Math.PI * 2);

        /// <summary>Gövde yarıçapı / süs boyu (kökler aynı ölçüyü kullanır).</summary>
        public static float Trunk(TreeKind k) => k == TreeKind.Pine ? 0.034f : k == TreeKind.Cypress ? 0.030f : k == TreeKind.Round ? 0.052f : k == TreeKind.Blossom ? 0.046f : k == TreeKind.Birch ? 0.028f : 0f;

        public static int Variants(TreeKind k) => k == TreeKind.Pine ? 6 : k == TreeKind.Round ? 4 : k == TreeKind.Bush ? 6 : 3;

        /// <summary>Kodla örülen ağaç ve çalı adları (yerleşimdeki t_*; palmiyeler model dosyasıdır).</summary>
        public static bool Of(string asset, out TreeKind k)
        {
            k = TreeKind.Pine; if (asset == null || !asset.StartsWith("t_", StringComparison.Ordinal)) return false;
            if (asset.StartsWith("t_pine", StringComparison.Ordinal)) return true;
            if (asset.StartsWith("t_round", StringComparison.Ordinal)) { k = TreeKind.Round; return true; }
            switch (asset)
            {
                case "t_cypress": k = TreeKind.Cypress; return true;
                case "t_birch": k = TreeKind.Birch; return true;
                case "t_blossom": k = TreeKind.Blossom; return true;
                case "t_bush": k = TreeKind.Bush; return true;
                default: return false;
            }
        }

        public static TreeMesh Build(TreeKind kind, int variant, bool low)
        {
            var m = new TreeMesh(); var r = new Random(1000 * (int)kind + 37 * variant + 5);
            if (kind == TreeKind.Pine || kind == TreeKind.Cypress) Conifer(m, r, kind, variant, low); else Leafy(m, r, kind, variant, low);
            return m;
        }

        private static float R(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        // ------------------------------------------------------------ iğne yapraklılar

        private static void Conifer(TreeMesh m, Random r, TreeKind kind, int variant, bool low)
        {
            var slim = kind == TreeKind.Cypress; float h = slim ? 1.26f : Height * R(r, 0.92f, 1.10f), rad = Trunk(kind);
            float lean = R(r, 0.01f, 0.045f), la = R(r, 0, Tau), sway = R(r, 0.004f, 0.014f), sp = R(r, 0, Tau);
            P3 Axis(float t) => new P3((float)Math.Cos(la) * lean * t * t + sway * (float)Math.Sin(t * 7f + sp), t * h, (float)Math.Sin(la) * lean * t * t + sway * (float)Math.Cos(t * 6f + sp));
            float Rad(float t) => rad * (1f - t * 0.94f) * (1f + 0.75f * (float)Math.Exp(-t * 45f));
            Tube(m, r, Axis, Rad, low ? 4 : 13, low ? 4 : 12, 0.985f);
            if (!low && !slim) Stubs(m, r, Axis, Rad, h, 0.055f, 0.15f, 2);

            float crown = slim ? 0.05f : R(r, 0.10f, 0.22f), max = slim ? 0.135f : R(r, 0.25f, 0.305f), az = R(r, 0, Tau);
            float gapA = R(r, 0, Tau), gapT = R(r, 0.3f, 0.75f);          // bir yanda ışık alan boşluk: siluet simetrik olmasın
            var step = low ? (slim ? 0.075f : 0.066f) : slim ? 0.036f : 0.050f;
            for (var t = crown; t < 0.955f; t += step * R(r, 0.72f, 1.3f) * (1f - 0.35f * t))
            {
                var u = (t - crown) / (1f - crown);                       // 0 tacın altı, 1 tepe
                var prof = slim ? (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1f, u * 0.92f + 0.12f)), 0.6) * (1f - 0.55f * u) + 0.12f : (float)Math.Pow(1f - u, 0.90f) * (u < 0.12f ? 0.72f + u * 2.3f : 1f) + 0.08f;
                var n = low ? (u > 0.7f ? 3 : 4) : slim ? 5 : u > 0.8f ? 3 : r.Next(4, 6); az += 2.4f + R(r, -0.25f, 0.25f);
                for (var i = 0; i < n; i++)
                {
                    if (!low && r.NextDouble() < (slim ? 0.05f : 0.13f)) continue;
                    var a = az + (i + R(r, -0.24f, 0.24f)) * Tau / n; var tt = t + R(r, -0.012f, 0.012f);
                    var L = max * prof * R(r, 0.60f, 1.20f) * (low ? 1.05f : 1f);
                    if (!slim && Math.Abs(tt - gapT) < 0.10f && Math.Cos(a - gapA) > 0.45f) L *= 0.45f;
                    var root = slim ? R(r, 0.85f, 1.15f) : Lerp(R(r, -0.34f, -0.04f), 0.70f, u * u); var tip = slim ? root + 0.2f : Lerp(R(r, -0.55f, -0.22f), 0.40f, u);
                    Bough(m, r, Axis(tt), a, L, root, tip, r.NextDouble() < 0.62 ? 0 : 1, Lerp(0.62f, 1f, u), u, low, slim ? 0.85f : 1.05f);
                }
            }
            // tepe sürgünü: iki çapraz kart
            for (var i = 0; i < 2; i++) Upright(m, Axis(0.90f), i * 1.57f + az, 0.155f, 0.13f, 2, 1f, R(r, 0.4f, 1f));
            if (low || slim) return;
            // tacın altında kuru dallar
            for (var i = 0; i < 6; i++)
            {
                var t = R(r, 0.05f, crown + 0.10f); Bough(m, r, Axis(t), R(r, 0, Tau), max * R(r, 0.32f, 0.62f), R(r, -0.15f, 0.25f), R(r, -0.5f, 0f), 3, 0.75f, 0f, false, 1f);
            }
        }

        /// <summary>Dal: boyuna üç, enine iki parçalı (çatı gibi kırık) kart + altına dik asılan yarım kart; uç aşağı sarkar.</summary>
        private static void Bough(TreeMesh m, Random r, P3 at, float az, float len, float e0, float e1, int cell, float light, float up, bool low, float wide)
        {
            var dir = new P3((float)Math.Cos(az), 0, (float)Math.Sin(az)); var side = new P3(-dir.Z, 0, dir.X); var rows = low ? 1 : 3;
            float roll = R(r, -0.38f, 0.38f), tone = (float)r.NextDouble(), w = len * wide * 0.5f, fold = R(r, 0.22f, 0.42f);
            var pos = at; var pts = new P3[rows + 1]; var ups = new P3[rows + 1]; pts[0] = pos;
            for (var i = 0; i <= rows; i++)
            {
                var e = Lerp(e0, e1, i / (float)rows); var d = dir * (float)Math.Cos(e) + new P3(0, (float)Math.Sin(e), 0);
                if (i < rows) { pos = pos + d * (len / rows); pts[i + 1] = pos; }
                ups[i] = P3.Cross(side, d).Norm(); if (ups[i].Y < 0) ups[i] = ups[i] * -1f;
            }
            float c = (float)Math.Cos(roll), s = (float)Math.Sin(roll); var b = m.Count;
            for (var i = 0; i <= rows; i++)
            {
                var t = i / (float)rows; var across = side * c + ups[i] * s; var nrm = ups[i] * c - side * s; var ao = Lerp(0.40f, 1f, (float)Math.Pow(t, 0.7)) * light; var flex = t * t * (0.35f + 0.65f * up);
                for (var q = -1; q <= 1; q++)
                {
                    if (low && q == 0) continue;
                    var p = pts[i] + across * (q * w) - nrm * (Math.Abs(q) * fold * w);
                    m.Add(p, dir * (0.35f + 0.55f * t) + new P3(0, 0.62f, 0) + side * (q * 0.45f), U(cell, 0.5f + q * 0.49f), Vv(cell, t), ao * (q == 0 ? 0.9f : 1f), tone, flex, 0f);
                }
            }
            var cols = low ? 2 : 3;
            for (var i = 0; i < rows; i++)
                for (var q = 0; q < cols - 1; q++) { var x = b + i * cols + q; m.Tri(x, x + cols, x + 1); m.Tri(x + 1, x + cols, x + cols + 1); }
            // yandan bakınca da dolgun: aynı dalın dik duran ince dilimi
            b = m.Count; var hang = w * (low ? 0.80f : 0.62f);
            for (var i = 0; i <= 1; i++)
            {
                var j = i * rows; var t = (float)i; var ao = Lerp(0.36f, 0.92f, t) * light;
                m.Add(pts[j] + ups[j] * (hang * 0.75f), dir * 0.5f + new P3(0, 0.8f, 0), U(cell, 0.18f), Vv(cell, t), ao, tone, t * t * (0.35f + 0.65f * up), 0f);
                m.Add(pts[j] - ups[j] * hang, dir * 0.8f + new P3(0, 0.05f, 0), U(cell, 0.82f), Vv(cell, t), ao * 0.72f, tone, t * t * (0.35f + 0.65f * up), 0f);
            }
            m.Tri(b, b + 2, b + 1); m.Tri(b + 1, b + 2, b + 3);
        }

        private static void Upright(TreeMesh m, P3 at, float az, float h, float w, int cell, float light, float tone)
        {
            var side = new P3((float)Math.Cos(az), 0, (float)Math.Sin(az)); var b = m.Count;
            for (var i = 0; i <= 1; i++)
                for (var q = -1; q <= 1; q += 2) m.Add(at + side * (q * w * 0.5f) + new P3(0, i * h, 0), side * q + new P3(0, 0.45f, 0), U(cell, 0.5f + q * 0.49f), Vv(cell, i), light, tone, i, 0f);
            m.Tri(b, b + 2, b + 1); m.Tri(b + 1, b + 2, b + 3);
        }

        private static float U(int cell, float u) => (cell % 2) * 0.5f + Lerp(0.004f, 0.496f, u);
        private static float Vv(int cell, float v) => (cell / 2) * 0.5f + Lerp(0.004f, 0.496f, v);

        private static void Tube(TreeMesh m, Random r, Func<float, P3> axis, Func<float, float> rad, int rings, int seg, float top)
        {
            var b = m.Count; var ph = R(r, 0, Tau);
            for (var i = 0; i <= rings; i++)
            {
                var t = (float)Math.Pow(i / (float)rings, 1.7) * top; var c = axis(t); var q = rad(t);
                for (var j = 0; j <= seg; j++)
                {
                    var a = j / (float)seg * Tau; var d = new P3((float)Math.Cos(a), 0, (float)Math.Sin(a)); 
                    // dipte kök payandaları, yukarıda hafif burulan yivler: gövde boru gibi durmaz
                    var k = 1f + 0.20f * (float)Math.Sin(a * 3f + ph + t * 5f) * (float)Math.Exp(-t * 15f) + (seg > 6 ? 0.045f * (float)Math.Sin(a * 4f - ph + t * 9f) + 0.03f * (float)Math.Sin(a * 2f + t * 31f) : 0f);
                    m.Add(c + d * (q * k), d + new P3(0, 0.12f, 0), j / (float)seg, t, Lerp(1f, 0.35f, Clamp01(t * 3.2f - 0.25f)), 0.5f, 0f, 1f);
                }
            }
            for (var i = 0; i < rings; i++)
                for (var j = 0; j < seg; j++) { var x = b + i * (seg + 1) + j; m.Tri(x, x + seg + 1, x + 1); m.Tri(x + 1, x + seg + 1, x + seg + 2); }
        }

        /// <summary>Kesik dal uçları: gövdeden çıkan kısa kol, ucunda yaş halkaları (uv = kesik yüzün −1..1 düzlemi, y + 10; Pofi/Leaf ayırır).</summary>
        private static void Stubs(TreeMesh m, Random r, Func<float, P3> axis, Func<float, float> rad, float tall, float t0, float t1, int n)
        {
            var az = R(r, 0, Tau); const int seg = 9;
            for (var i = 0; i < n; i++)
            {
                var t = Lerp(t0, t1, (i + R(r, 0.15f, 0.85f)) / n); az += 2.2f + R(r, -0.5f, 0.5f); var c = axis(t); var q = rad(t); var w = q * R(r, 0.42f, 0.56f);
                var d = new P3((float)Math.Cos(az), R(r, 0.25f, 0.6f), (float)Math.Sin(az)).Norm(); var s1 = P3.Cross(new P3(0, 1, 0), d).Norm(); var s2 = P3.Cross(d, s1); var len = q * R(r, 1.45f, 1.85f); var b = m.Count;
                for (var j = 0; j <= 2; j++)
                    for (var k = 0; k <= seg; k++)
                    {
                        var a = k / (float)seg * Tau; var o = s1 * (float)Math.Cos(a) + s2 * (float)Math.Sin(a); var f = j == 0 ? 1.75f : j == 1 ? 1.02f : 1f;      // dibinde yaka: dal gövdeden kabararak çıkar
                        m.Add(c + d * (j == 0 ? q * 0.55f : j == 1 ? q * 1.15f : len) + o * (w * f), o + d * 0.1f, k / (float)seg, t, 1f, 0.5f, 0f, 1f);
                    }
                for (var j = 0; j < 2; j++)
                    for (var k = 0; k < seg; k++) { var x = b + j * (seg + 1) + k; m.Tri(x, x + seg + 1, x + 1); m.Tri(x + 1, x + seg + 1, x + seg + 2); }
                var e = m.Add(c + d * (len + w * 0.06f), d, 0f, 10f, 1f, 0.5f, 0f, 1f);
                for (var k = 0; k <= seg; k++) { var a = k / (float)seg * Tau; m.Add(c + d * len + (s1 * (float)Math.Cos(a) + s2 * (float)Math.Sin(a)) * w, d, (float)Math.Cos(a), 10f + (float)Math.Sin(a), 1f, 0.5f, 0f, 1f); }
                for (var k = 0; k < seg; k++) m.Tri(e, e + 1 + k, e + 2 + k);
            }
        }

        // ------------------------------------------------------------ yapraklılar

        private static void Leafy(TreeMesh m, Random r, TreeKind kind, int variant, bool low)
        {
            var lobes = new List<(P3 C, float R, float Flat)>(); int cell, cards; float card;
            switch (kind)
            {
                case TreeKind.Round: cell = 0; card = 0.92f; cards = 34; Crown(m, r, lobes, low, 0.36f, 5, 0.27f, 0.23f, 0.86f, 0.80f); break;
                case TreeKind.Blossom: cell = 3; card = 0.95f; cards = 34; Crown(m, r, lobes, low, 0.40f, 5, 0.30f, 0.20f, 0.92f, 0.75f, kind); break;
                case TreeKind.Birch: cell = 1; card = 0.95f; cards = 28; Crown(m, r, lobes, low, 0.42f, 5, 0.15f, 0.155f, 0.82f, 1.15f, kind); break;
                default:
                    cell = variant % 3 == 2 ? 3 : 2; card = 1.0f; cards = 24;
                    var n = 3 + variant % 2; var turn = R(r, 0, Tau);
                    for (var i = 0; i < n; i++) { var a = turn + i * Tau / n + R(r, -0.4f, 0.4f); var d = R(r, 0.22f, 0.36f); var q = R(r, 0.30f, 0.42f); lobes.Add((new P3((float)Math.Cos(a) * d, q * R(r, 0.62f, 1.0f), (float)Math.Sin(a) * d), q, R(r, 0.85f, 1.05f))); }
                    lobes.Add((new P3(R(r, -0.08f, 0.08f), R(r, 0.52f, 0.66f), R(r, -0.08f, 0.08f)), R(r, 0.32f, 0.42f), 1f));
                    break;
            }
            float yMin = 9f, yMax = 0f; foreach (var l in lobes) { yMin = Math.Min(yMin, l.C.Y - l.R); yMax = Math.Max(yMax, l.C.Y + l.R); }
            var mid = new P3(0, 0, 0); foreach (var l in lobes) mid = mid + l.C * (1f / lobes.Count);
            foreach (var l in lobes)
            {
                Core(m, cell, l.C, l.R * (low ? 0.86f : 0.74f), l.Flat, low ? 5 : 11, low ? 3 : 7, r, yMin, yMax);
                var n = low ? cards / 3 : cards * 5 / 4; var s0 = l.R * card * (low ? 1.45f : 1f);
                for (var i = 0; i < n; i++)
                {
                    // topağın yüzeyinde eşit dağılmış nokta; içeri (öteki topağa) bakanlar atlanır
                    var y = 1f - (i + 0.5f) / n * (kind == TreeKind.Bush ? 1.60f : 1.94f);      // alttan bakınca da yaprak: çocuk ağaçların altında yürür
                     var rr = (float)Math.Sqrt(Math.Max(0f, 1f - y * y)); var a = i * 2.39996f + R(r, -0.3f, 0.3f);
                    var d = new P3(rr * (float)Math.Cos(a), y, rr * (float)Math.Sin(a)); var outw = (l.C - mid).Norm();
                    if (P3.Dot(d, outw) < -0.72f && lobes.Count > 1 && (l.C - mid).Len > 0.08f) continue;
                    // kart topağın yüzeyine yatık, dışa doğru kalkık büyür: yaprağın yüzü bakana döner, kenarı siluetten taşar
                    var any = Math.Abs(d.Y) > 0.9f ? new P3(1, 0, 0) : new P3(0, 1, 0); var s1 = P3.Cross(any, d).Norm(); var s2 = P3.Cross(d, s1); var th = R(r, 0, Tau);
                    var tan = s1 * (float)Math.Cos(th) + s2 * (float)Math.Sin(th); var grow = (tan * 0.85f + d * R(r, 0.15f, 0.75f) + new P3(0, 0.18f, 0)).Norm(); var sd = P3.Cross(grow, d).Norm(); var s = s0 * R(r, 0.80f, 1.20f);
                    var at = l.C + new P3(d.X * l.R, d.Y * l.R * l.Flat, d.Z * l.R) * 0.84f - grow * (s * 0.42f);
                    var hgt = Clamp01((at.Y - yMin) / (yMax - yMin)); var ao = Lerp(0.55f, 1f, hgt); var tone = (float)r.NextDouble(); var b = m.Count; var nn = (d * 1.0f + (l.C + d * l.R - mid).Norm() * 0.6f + new P3(0, 0.25f, 0)).Norm();
                    var bow = P3.Cross(sd, grow).Norm(); if (P3.Dot(bow, d) > 0) bow = bow * -1f;
                    for (var j = 0; j <= 1; j++)
                        for (var q = -1; q <= 1; q += 2)
                            m.Add(at + sd * (q * s * 0.5f) + grow * (j * s) + bow * (j * s * 0.16f), nn + sd * (q * 0.35f), U(cell, 0.5f + q * 0.49f), Vv(cell, j), ao * (j == 0 ? 0.62f : 1f), tone, 0.25f + 0.75f * hgt * (0.4f + 0.6f * j), 0f);
                    m.Tri(b, b + 2, b + 1); m.Tri(b + 1, b + 2, b + 3);
                }
            }
        }

        /// <summary>Gövde + ayrılan kollar; her kolun ucunda bir yaprak topağı.</summary>
        private static void Crown(TreeMesh m, Random r, List<(P3, float, float)> lobes, bool low, float fork, int arms, float reach, float size, float top, float flat, TreeKind kind = TreeKind.Round)
        {
            var rad = Trunk(kind); float bx = R(r, -0.05f, 0.05f), bz = R(r, -0.05f, 0.05f);
            P3 Axis(float t) => new P3(bx * t * t * 1.4f, t * (top + 0.1f), bz * t * t * 1.4f);
            float Rad(float t) => rad * (1f - t * 0.80f) * (1f + 0.8f * (float)Math.Exp(-t * 26f));
            Tube(m, r, Axis, Rad, low ? 3 : 12, low ? 4 : 13, 0.86f);
            if (!low) Stubs(m, r, Axis, Rad, top + 0.1f, 0.13f, 0.27f, kind == TreeKind.Round ? 2 : 1);
            var turn = R(r, 0, Tau);
            for (var i = 0; i < arms; i++)
            {
                var a = turn + i * Tau / arms + R(r, -0.35f, 0.35f); var y0 = fork + R(r, -0.03f, 0.12f); var y1 = Lerp(fork + 0.16f, top - 0.10f, (i * 2 % arms) / (float)arms) + R(r, -0.04f, 0.04f); var d = reach * R(r, 0.75f, 1.15f);
                var from = Axis(y0 / (top + 0.1f)); var to = new P3(from.X + (float)Math.Cos(a) * d, y1, from.Z + (float)Math.Sin(a) * d); var dip = R(r, 0.02f, 0.07f);
                P3 Arm(float t) => from + (to - from) * t + new P3(0, -dip * (float)Math.Sin(t * Math.PI), 0);
                if (!low) Tube(m, r, Arm, t => rad * 0.46f * (1f - t * 0.75f), 3, 5, 1f);
                lobes.Add((to, size * R(r, 0.85f, 1.15f), flat * R(r, 0.9f, 1.08f)));
            }
            lobes.Add((new P3(bx, top + 0.02f, bz), size * R(r, 0.95f, 1.15f), flat)); lobes.Add((new P3(bx * 0.6f, top - 0.20f, bz * 0.6f), size * 1.1f, flat));
        }

        /// <summary>Taç içi dolgu: arkası görünmesin diye koyu, pürüzlü küre.</summary>
        private static float Wave(float x) { x -= (float)Math.Floor(x); return x < 0.5f ? x * 2f : 2f - x * 2f; }

        private static void Core(TreeMesh m, int cell, P3 c, float rad, float flat, int seg, int rows, Random r, float y0, float y1)
        {
            var b = m.Count; var ph = R(r, 0, Tau);
            for (var i = 0; i <= rows; i++)
                for (var j = 0; j <= seg; j++)
                {
                    var th = i / (float)rows * Math.PI; var a = j / (float)seg * Tau; var d = new P3((float)(Math.Sin(th) * Math.Cos(a)), (float)Math.Cos(th), (float)(Math.Sin(th) * Math.Sin(a)));
                    var k = rad * (1f + 0.10f * (float)Math.Sin(a * 3f + ph + th * 2)); var p = c + new P3(d.X * k, d.Y * k * flat, d.Z * k); if (p.Y < 0.01f) p = new P3(p.X, 0.01f, p.Z);
                    m.Add(p, d, U(cell, 0.28f + 0.44f * Wave(j / (float)seg * 3f)), Vv(cell, 0.25f + 0.45f * Wave(i / (float)rows * 1.5f)), Lerp(0.42f, 0.70f, Clamp01((p.Y - y0) / (y1 - y0))), 0.4f, 0.3f, 0.5f);
                }
            for (var i = 0; i < rows; i++)
                for (var j = 0; j < seg; j++) { var x = b + i * (seg + 1) + j; m.Tri(x, x + 1, x + seg + 1); m.Tri(x + 1, x + seg + 2, x + seg + 1); }
        }
    }
}
