using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Crystal
{
    // Kristal Işığı (Mağara, 22 Aralık 2026): Okti'nin fenerinden çıkan ışın, çevrilebilir ayna kristallerinden seke seke kristal
    // çiçeklere ulaşır; bütün çiçekler açınca oda tamamdır. Koşudan (refleks) ve fenerden (yönlendirme) ayrı bir tür: düşünme oyunu.
    // Süre yok, kaybetmek yok, ipucu ücretsiz. Odalar tohumla üretilir ve her zaman çözülebilir (yol önce kurulur, sonra karıştırılır).

    public enum CellKind { Empty, Rock, Mirror, Prism, Flower, Lantern }

    /// <summary>Yönler: 0 = +Z (ileri), 1 = +X (sağ), 2 = −Z, 3 = −X.</summary>
    public struct Cell
    {
        public CellKind Kind;
        public bool Slash;      // ayna "/" mı (+Z'yi +X'e çevirir); değilse "\"
        public bool Fixed;      // çevrilemez ayna (doğru duruşta)
        public bool Solution;   // karıştırmadan önceki duruş
        public bool OnPath;     // çözüm yolunda mı
        public int Dir;         // fenerin baktığı yön
    }

    public struct Ray { public int X, Z, Dir, Order; public bool Ends; }

    public sealed class RoomConfig
    {
        public int W, H, Mirrors, Prisms, Decoys, Rocks, FixedMirrors;

        /// <summary>Oda numarası (1'den) büyüdükçe önce ayna, sonra kaya/yalancı ayna, sonra prizma eklenir.</summary>
        public static RoomConfig For(AgeBand band, int room)
        {
            var n = Math.Max(1, room); var k = Math.Min(6, (n - 1) / 3);   // üç odada bir basamak
            switch (band)
            {
                case AgeBand.K: return new RoomConfig { W = 5, H = 4, Mirrors = n < 3 ? 1 : Math.Min(3, 2 + k / 2), Decoys = k > 1 ? 1 : 0, Rocks = Math.Min(2, k) };
                case AgeBand.A: return new RoomConfig { W = 6, H = 4, Mirrors = n < 2 ? 1 : Math.Min(4, 2 + k), Decoys = Math.Min(3, k), Rocks = Math.Min(3, 1 + k), Prisms = k >= 3 ? 1 : 0 };
                case AgeBand.B: return new RoomConfig { W = 7, H = 5, Mirrors = n < 2 ? 2 : Math.Min(5, 3 + k), Decoys = Math.Min(4, 1 + k), Rocks = Math.Min(5, 2 + k), Prisms = k >= 1 ? 1 : 0, FixedMirrors = k >= 2 ? 1 : 0 };
                default: return new RoomConfig { W = 8, H = 5, Mirrors = n < 2 ? 3 : Math.Min(6, 4 + k), Decoys = Math.Min(5, 2 + k), Rocks = Math.Min(6, 2 + k), Prisms = k >= 3 ? 2 : k >= 1 ? 1 : 0, FixedMirrors = k >= 2 ? 1 : 0 };
            }
        }
    }

    public sealed class CrystalRoom
    {
        public static readonly int[] DX = { 0, 1, 0, -1 };
        public static readonly int[] DZ = { 1, 0, -1, 0 };

        public readonly int W, H;
        public readonly Cell[,] Cells;
        public int LanternX { get; private set; }
        public int LanternZ { get; private set; }
        public int Flowers { get; private set; }
        public int Moves { get; private set; }
        /// <summary>Işının geçtiği parçalar (çizim) ve açılan çiçekler.</summary>
        public readonly List<Ray> Rays = new List<Ray>();
        public readonly HashSet<(int X, int Z)> Lit = new HashSet<(int, int)>();
        public bool Solved => Flowers > 0 && Lit.Count == Flowers;

        private CrystalRoom(int w, int h) { W = w; H = h; Cells = new Cell[w, h]; }

        public static CrystalRoom Create(AgeBand band, int room, int seed) => Create(RoomConfig.For(band, room), seed);

        public static CrystalRoom Create(RoomConfig cfg, int seed)
        {
            var rng = new Random(seed);
            for (var tries = 0; ; tries++)
            {
                // çok denemede kurulamayan zor ayar kendiliğinden bir ayna azalır (döngü her zaman biter)
                var mirrors = Math.Max(1, cfg.Mirrors - tries / 200);
                var prisms = Math.Max(0, cfg.Prisms - tries / 400);
                var r = Build(cfg, mirrors, prisms, rng);
                if (r != null) return r;
            }
        }

        private static CrystalRoom Build(RoomConfig cfg, int mirrors, int prisms, Random rng)
        {
            var r = new CrystalRoom(cfg.W, cfg.H);
            // fener bir kenarda, içeri bakar
            var side = rng.Next(4); int x, z, dir;
            if (side == 0) { x = rng.Next(cfg.W); z = 0; dir = 0; }
            else if (side == 1) { x = 0; z = rng.Next(cfg.H); dir = 1; }
            else if (side == 2) { x = rng.Next(cfg.W); z = cfg.H - 1; dir = 2; }
            else { x = cfg.W - 1; z = rng.Next(cfg.H); dir = 3; }
            r.LanternX = x; r.LanternZ = z;
            r.Cells[x, z] = new Cell { Kind = CellKind.Lantern, Dir = dir, OnPath = true };
            var way = new bool[cfg.W, cfg.H];                  // ışının geçtiği boş kareler: üstüne bir şey konmaz
            if (!r.Walk(x, z, dir, mirrors, prisms, way, rng)) return null;
            var fix = cfg.FixedMirrors;
            var free = new List<(int X, int Z)>(); var turn = new List<(int X, int Z)>();
            for (var i = 0; i < cfg.W; i++)
                for (var j = 0; j < cfg.H; j++)
                {
                    var c = r.Cells[i, j];
                    if (c.Kind == CellKind.Mirror) { if (fix > 0 && mirrors > 2) { fix--; r.Cells[i, j].Fixed = true; } else turn.Add((i, j)); }
                    else if (c.Kind == CellKind.Empty && !way[i, j]) free.Add((i, j));
                }
            if (turn.Count == 0) return null;
            // karıştır: en az bir (varsa iki) ayna ters
            var must = Math.Min(turn.Count, turn.Count >= 3 ? 2 : 1);
            Shuffle(turn, rng);
            for (var i = 0; i < turn.Count; i++)
                if (i < must || rng.Next(2) == 0) r.Cells[turn[i].X, turn[i].Z].Slash = !r.Cells[turn[i].X, turn[i].Z].Slash;
            Shuffle(free, rng);
            for (var i = 0; i < free.Count && i < cfg.Rocks + cfg.Decoys; i++)
                r.Cells[free[i].X, free[i].Z] = i < cfg.Rocks ? new Cell { Kind = CellKind.Rock } : new Cell { Kind = CellKind.Mirror, Slash = rng.Next(2) == 0 };
            r.Trace();
            return r.Solved ? null : r;                        // yalancı ayna başka bir yol açtıysa yeniden
        }

        /// <summary>Işını (x, z)'den dir yönünde yürütür: düz git, ayna koy, dön; sonunda çiçek. Prizma yolu ikiye ayırır.</summary>
        private bool Walk(int x, int z, int dir, int mirrors, int prisms, bool[,] way, Random rng)
        {
            var spots = new List<(int X, int Z)>();
            for (int i = x + DX[dir], j = z + DZ[dir]; i >= 0 && j >= 0 && i < W && j < H && Cells[i, j].Kind == CellKind.Empty; i += DX[dir], j += DZ[dir])
                if (!way[i, j]) spots.Add((i, j));             // ışınlar kesişebilir ama parça kesişme karesine konmaz
            if (spots.Count == 0) return false;
            var p = spots[rng.Next(spots.Count)];
            for (int i = x + DX[dir], j = z + DZ[dir]; i != p.X || j != p.Z; i += DX[dir], j += DZ[dir]) way[i, j] = true;
            if (mirrors == 0 && prisms == 0)
            {
                Cells[p.X, p.Z] = new Cell { Kind = CellKind.Flower, OnPath = true }; Flowers++;
                return true;
            }
            if (prisms > 0 && (mirrors == 0 || rng.Next(2) == 0))
            {
                Cells[p.X, p.Z] = new Cell { Kind = CellKind.Prism, OnPath = true };
                var a = mirrors / 2; var q = prisms - 1;
                return Walk(p.X, p.Z, (dir + 1) & 3, a, q, way, rng) && Walk(p.X, p.Z, (dir + 3) & 3, mirrors - a, 0, way, rng);
            }
            var slash = rng.Next(2) == 0;
            Cells[p.X, p.Z] = new Cell { Kind = CellKind.Mirror, Slash = slash, Solution = slash, OnPath = true };
            return Walk(p.X, p.Z, Bounce(dir, slash), mirrors - 1, prisms, way, rng);
        }

        /// <summary>"/": ileri↔sağ, geri↔sol. "\": ileri↔sol, geri↔sağ.</summary>
        public static int Bounce(int dir, bool slash) => slash ? dir ^ 1 : 3 - dir;

        public bool CanTurn(int x, int z) => x >= 0 && z >= 0 && x < W && z < H && Cells[x, z].Kind == CellKind.Mirror && !Cells[x, z].Fixed;

        public bool Turn(int x, int z)
        {
            if (Solved || !CanTurn(x, z)) return false;
            Cells[x, z].Slash = !Cells[x, z].Slash; Moves++;
            Trace();
            return true;
        }

        /// <summary>İpucu: ışının yolunda ilk yanlış duran ayna.</summary>
        public (int X, int Z)? Hint()
        {
            foreach (var r in Rays)
            {
                int x = r.X + DX[r.Dir], z = r.Z + DZ[r.Dir];
                if (CanTurn(x, z) && Cells[x, z].OnPath && Cells[x, z].Slash != Cells[x, z].Solution) return (x, z);
            }
            for (var i = 0; i < W; i++)
                for (var j = 0; j < H; j++)
                    if (CanTurn(i, j) && Cells[i, j].OnPath && Cells[i, j].Slash != Cells[i, j].Solution) return (i, j);
            return null;
        }

        public void Trace()
        {
            Rays.Clear(); Lit.Clear();
            var seen = new HashSet<(int, int, int)>();
            var open = new Queue<(int X, int Z, int Dir, int Order)>();
            open.Enqueue((LanternX, LanternZ, Cells[LanternX, LanternZ].Dir, 0));
            while (open.Count > 0)
            {
                var (x, z, dir, order) = open.Dequeue();
                if (!seen.Add((x, z, dir))) continue;          // aynalar arasında dönen ışın sonsuza gitmez
                int nx = x + DX[dir], nz = z + DZ[dir];
                var outside = nx < 0 || nz < 0 || nx >= W || nz >= H;
                var kind = outside ? CellKind.Rock : Cells[nx, nz].Kind;
                Rays.Add(new Ray { X = x, Z = z, Dir = dir, Order = order, Ends = kind == CellKind.Rock || kind == CellKind.Lantern });
                if (outside) continue;
                switch (kind)
                {
                    case CellKind.Empty: open.Enqueue((nx, nz, dir, order + 1)); break;
                    case CellKind.Mirror: open.Enqueue((nx, nz, Bounce(dir, Cells[nx, nz].Slash), order + 1)); break;
                    case CellKind.Prism: open.Enqueue((nx, nz, (dir + 1) & 3, order + 1)); open.Enqueue((nx, nz, (dir + 3) & 3, order + 1)); break;
                    case CellKind.Flower: Lit.Add((nx, nz)); break;
                }
            }
        }

        private static void Shuffle<T>(List<T> l, Random rng)
        {
            for (var i = l.Count - 1; i > 0; i--) { var j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        }
    }

    /// <summary>Bir gidiş: üç oda. XP yalnız biten odadan; ipucu yıldızı azaltmaz, yalnız "ipucusuz" küçük bir artı verir.</summary>
    public static class CrystalRun
    {
        public const int Rooms = 3;
        /// <summary>Bu kadar saniye dokunulmazsa Okti ipucunu kendiliğinden gösterir.</summary>
        public const float HintAfter = 22f;
        public static int Stars(int solved, int hints) => solved < Rooms ? 1 : hints <= 1 ? 3 : 2;
        public static int Xp(int solved, int hints) => Math.Min(40, 5 + solved * 9 + (solved >= Rooms && hints == 0 ? 6 : 0));
    }
}
