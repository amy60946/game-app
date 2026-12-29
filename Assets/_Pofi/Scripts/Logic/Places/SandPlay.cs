using System;
using System.Collections.Generic;

namespace Pofi.Logic.Places
{
    public enum SandTool { Shovel, Bucket, Decor }
    public enum SandEvent { Water, Moat, Tower, Decor, Guest, Full, Taken }

    public struct SandPart { public SandTool Tool; public int Kind; public float X, Z, Y; }

    /// <summary>
    /// Kumsal Ustası (23 Aralık 2026): kazılan kanala deniz suyu dolar, kovadan kuleler çıkar, süsler takılır; üç kulede yengeçler, su kaleye varınca küçük tekne gelir.
    /// Serbest yapım: doğru cevap, puan, süre ve bozulma yok; çocuk istediği zaman "Bitti" der. Izgara 0,125 m; deniz uzak kenarda (Z büyük).
    /// </summary>
    public sealed class SandPlay
    {
        public const int W = 72, D = 44; public const float Cell = 0.125f, MaxDeep = 0.26f, Tide = 0.02f; public const float HalfX = W * Cell * 0.5f, Depth = D * Cell;
        public const int MaxParts = 40, GuestAt = 3, MoatCells = 60, MoatNear = 6; private const float MoatReach = 1.1f;
        /// <summary>Köşe yükseklikleri ((W+1) × (D+1)) ve suyun doluluğu (0..1).</summary>
        public readonly float[] H = new float[(W + 1) * (D + 1)], Fill = new float[(W + 1) * (D + 1)];
        public readonly List<SandPart> Parts = new List<SandPart>();
        public int Towers { get; private set; }
        public int Decors { get; private set; }
        public int WetDug { get; private set; }
        public bool Moat { get; private set; }
        public int Guests { get; private set; }
        /// <summary>Kum ya da su değişti: görüntü yeniden kurulsun.</summary>
        public bool Dirty { get; set; } = true;
        private float _flow; private bool _wet;

        public SandPlay() { for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++) { var h = Base(X(i), Z(j)); H[At(i, j)] = h; if (h < Tide) Fill[At(i, j)] = 1f; } }

        public static int At(int i, int j) => j * (W + 1) + i;
        public static float X(int i) => i * Cell - HalfX;
        public static float Z(int j) => j * Cell;
        /// <summary>Kazılmamış kum: denize doğru yumuşak eğim, hafif tümsek.</summary>
        public static float Base(float x, float z) => 0.34f - 0.052f * z - 0.10f * Smooth((z - 3.9f) / 1.4f) + 0.018f * (float)(Math.Sin(x * 1.7f + 0.6f) * Math.Sin(z * 1.3f)) + 0.008f * (float)Math.Sin(x * 5.1f + z * 3.7f);
        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }

        public static bool Inside(float x, float z) => Math.Abs(x) < HalfX - 0.35f && z > 0.35f && z < Depth - 0.1f;

        public float Height(float x, float z)
        {
            var u = Math.Max(0f, Math.Min(W - 0.001f, (x + HalfX) / Cell)); var v = Math.Max(0f, Math.Min(D - 0.001f, z / Cell)); int i = (int)u, j = (int)v; u -= i; v -= j;
            return (H[At(i, j)] * (1 - u) + H[At(i + 1, j)] * u) * (1 - v) + (H[At(i, j + 1)] * (1 - u) + H[At(i + 1, j + 1)] * u) * v;
        }

        /// <summary>Kürek: iki nokta arasını kazar, kenara kum yığar.</summary>
        public bool Dig(float x0, float z0, float x1, float z1)
        {
            var len = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); var n = Math.Max(1, (int)Math.Ceiling(len / 0.10f)); var any = false;
            for (var s = 0; s <= n; s++) any |= Scoop(x0 + (x1 - x0) * s / n, z0 + (z1 - z0) * s / n); if (any) Dirty = true; return any;
        }

        private bool Scoop(float x, float z)
        {
            if (!Inside(x, z)) return false; const float r = 0.25f, rim = 0.44f; var any = false; int i0 = (int)((x - rim + HalfX) / Cell), i1 = (int)((x + rim + HalfX) / Cell) + 1, j0 = (int)((z - rim) / Cell), j1 = (int)((z + rim) / Cell) + 1;
            for (var j = Math.Max(1, j0); j <= Math.Min(D - 1, j1); j++) for (var i = Math.Max(1, i0); i <= Math.Min(W - 1, i1); i++)
            {
                float dx = X(i) - x, dz = Z(j) - z, d = (float)Math.Sqrt(dx * dx + dz * dz); if (d > rim || Under(X(i), Z(j), 0.05f)) continue; var k = At(i, j); var b = Base(X(i), Z(j)); var bed = Math.Min(b, Tide) - MaxDeep * 0.55f;
                if (d < r) { var want = b + (bed - b) * Smooth(1.35f * (1f - d / r)); if (want < H[k] - 0.002f) { H[k] = Math.Max(want, H[k] - 0.16f); any = true; } }
                else if (H[k] >= b - 0.01f) { var up = Math.Min(b + 0.055f, H[k] + 0.010f); if (up > H[k] + 0.0005f) { H[k] = up; Dirty = true; } }      // yalnız kenara yığıldıysa da görüntü yenilenir
            }
            return any;
        }

        private bool Under(float x, float z, float pad) { foreach (var p in Parts) if (p.Tool == SandTool.Bucket && (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < (Radius(p.Kind) + pad) * (Radius(p.Kind) + pad)) return true; return false; }

        /// <summary>Kalıbın taban yarıçapı: 0 kule, 1 geniş kale, 2 sivri kule, 3 yıldız.</summary>
        public static float Radius(int kind) => kind == 1 ? 0.46f : kind == 3 ? 0.36f : 0.32f;
        public const int Molds = 4, DecorKinds = 5;

        /// <summary>Kova: kule ters çevrilir. Süs: bayrak, denizyıldızı, kabuk… Kulenin üstüne denk gelen süs tepesine oturur.</summary>
        public bool Put(SandTool tool, float x, float z, List<SandEvent> ev)
        {
            if (tool == SandTool.Shovel || !Inside(x, z)) return false; if (Parts.Count >= (tool != SandTool.Bucket && Towers == 0 ? MaxParts - 1 : MaxParts)) { ev.Add(SandEvent.Full); return false; }      // son yer ilk kulenin
            var y = Height(x, z);
            if (tool == SandTool.Bucket)
            {
                var kind = Towers % Molds; if (Under(x, z, Radius(kind) * 0.80f) || Base(x, z) < Tide - 0.05f) { ev.Add(SandEvent.Taken); return false; }
                if (y < Tide - 0.05f) { Refill(x, z, Radius(kind) + 0.12f); y = Height(x, z); }      // kova önce çukuru doldurur: her yeri kazan çocuk da kule dikebilir
                Parts.Add(new SandPart { Tool = tool, Kind = kind, X = x, Z = z, Y = y }); Towers++; ev.Add(SandEvent.Tower); if (Guests < 4 && Towers / GuestAt > Guests) { Guests++; ev.Add(SandEvent.Guest); } Dirty = true; Surrounded(ev); return true;
            }
            foreach (var p in Parts) if (p.Tool == SandTool.Bucket && (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < Radius(p.Kind) * Radius(p.Kind)) { x = p.X; z = p.Z; y = p.Y + Top(p.Kind); break; }
            Parts.Add(new SandPart { Tool = tool, Kind = Decors % DecorKinds, X = x, Z = z, Y = y }); Decors++; ev.Add(SandEvent.Decor); return true;
        }

        public static float Top(int kind) => kind == 0 ? 0.62f : kind == 1 ? 0.50f : kind == 2 ? 0.98f : 0.34f;

        /// <summary>Su, denizden başlayıp alçak yerlere komşudan komşuya yürür (kanal gözle görülür hızda dolar).</summary>
        public void Step(float dt, List<SandEvent> ev)
        {
            _flow += dt; if (_flow < 0.045f) return; _flow = 0f; var moved = false;
            for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++)
            {
                var k = At(i, j); if (Fill[k] >= 1f || H[k] >= Tide) continue;
                if ((i > 0 && Fill[k - 1] > 0.6f) || (i < W && Fill[k + 1] > 0.6f) || (j > 0 && Fill[k - W - 1] > 0.6f) || (j < D && Fill[k + W + 1] > 0.6f)) { Fill[k] = Math.Min(1f, Fill[k] + 0.35f); moved = true; }
            }
            if (!moved) return; Dirty = true; var wet = 0; for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++) { var k = At(i, j); if (Fill[k] > 0.5f && Base(X(i), Z(j)) > Tide + 0.01f) wet++; } WetDug = wet;
            if (!_wet && wet > 6) { _wet = true; ev.Add(SandEvent.Water); } Surrounded(ev);
        }

        /// <summary>Kale suyla çevrildi mi: önce kanal sonra kule de olur, önce kule sonra kanal da.</summary>
        /// <summary>Burada kazılmış, suyla dolmuş kanal var mı (kâğıt tekne yalnız burada yüzer).</summary>
        public bool Canal(float x, float z) { int i = Math.Max(0, Math.Min(W, (int)Math.Round((x + HalfX) / Cell))), j = Math.Max(0, Math.Min(D, (int)Math.Round(z / Cell))); return Fill[At(i, j)] > 0.9f && Base(X(i), Z(j)) > Tide + 0.02f; }

        /// <summary>Çukuru kumla doldurur; dolan yerden su çekilir. Duran kulelerin altına dokunmaz.</summary>
        private void Refill(float x, float z, float r)
        {
            var wet = 0; for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++)
            {
                var k = At(i, j); float dx = X(i) - x, dz = Z(j) - z, b = Base(X(i), Z(j)), d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < r + 0.15f && !Under(X(i), Z(j), 0.05f)) { var want = H[k] + (b - H[k]) * Smooth((r + 0.15f - d) / 0.15f); if (want > H[k]) H[k] = want; if (H[k] >= Tide) Fill[k] = 0f; }
                if (Fill[k] > 0.5f && b > Tide + 0.01f) wet++;
            }
            WetDug = wet;
        }

        private void Surrounded(List<SandEvent> ev) { if (!Moat && WetDug >= MoatCells && Towers > 0 && ByTower()) { Moat = true; ev.Add(SandEvent.Moat); } }

        /// <summary>Su bir kulenin yanına ulaştı mı: kumsalın öteki ucundaki kanal hendek sayılmaz.</summary>
        private bool ByTower()
        {
            foreach (var p in Parts)
            {
                if (p.Tool != SandTool.Bucket) continue; var near = 0; var reach = Radius(p.Kind) + MoatReach;
                for (var j = 0; j <= D; j++) for (var i = 0; i <= W; i++)
                {
                    if (Fill[At(i, j)] <= 0.5f || Math.Abs(X(i) - p.X) > reach || Math.Abs(Z(j) - p.Z) > reach || Base(X(i), Z(j)) <= Tide + 0.01f) continue;
                    if (++near >= MoatNear) return true;
                }
            }
            return false;
        }

        /// <summary>Son koyulanı geri alır (kazılan kum kalır). Kulesi kalmayan misafir yengeç de gider.</summary>
        /// <summary>Yengeç kaçıncı kuleye yerleşir (her birine ayrı kule); -1: ona kule kalmadı, kulenin yanında durur.</summary>
        public static int CrabHome(int crab, int towers) => crab * GuestAt < towers ? crab * GuestAt : crab < towers ? crab : -1;

        public bool Undo()
        {
            if (Parts.Count == 0) return false; var p = Parts[Parts.Count - 1]; Parts.RemoveAt(Parts.Count - 1);
            if (p.Tool == SandTool.Bucket) { Towers--; Guests = Math.Min(Guests, Towers / GuestAt); } else Decors--; Dirty = true; return true;
        }

        public bool CanFinish => Towers >= 1 && Parts.Count >= 3;
    }
}
