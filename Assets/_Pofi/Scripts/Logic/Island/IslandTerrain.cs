using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Pofi.Logic.Island
{
    /// <summary>Arazi ayarları (regions.json → "terrain"). Uzunluklar metre; pet ~1,75 m.</summary>
    public sealed class TerrainDef
    {
        [JsonProperty("rx")] public float Rx = 31f;          // ada elipsi yarı genişlik (x)
        [JsonProperty("rz")] public float Rz = 27f;          // yarı derinlik (z)
        [JsonProperty("cz")] public float Cz = 5f;           // elips merkezinin z'si
        [JsonProperty("plaza")] public float[] Plaza = { 0f, -1f };   // patikaların buluştuğu meydan
        [JsonProperty("seed")] public int Seed = 7;
        [JsonProperty("hills")] public List<HillDef> Hills = new List<HillDef>();
    }

    public sealed class HillDef
    {
        [JsonProperty("x")] public float X;
        [JsonProperty("z")] public float Z;
        [JsonProperty("h")] public float H = 4f;      // tepe yüksekliği
        [JsonProperty("r")] public float R = 6f;      // yayılım (gauss sigma)
        [JsonProperty("snow")] public bool Snow;
    }

    public enum Surface { Water, Sand, Grass, Path, Rock, Snow }

    /// <summary>Köprü tablası: x boyunca (Yaw kadar dönük) dikdörtgen; Arc artı ise kemer, eksi ise sarkma. Üstünde yürünür.</summary>
    public sealed class Deck
    {
        public float X, Z, Yaw, Length, Width, Y, Slope, Arc; public bool Rope;
        public float Top(float along) { var q = 2f * along / Length; return Y + Slope * along + Arc * Math.Max(0f, 1f - q * q); }
        public static bool At(Deck[] all, float x, float z, out float h)
        {
            foreach (var d in all)
            {
                float dx = x - d.X, dz = z - d.Z; if (dx * dx + dz * dz > d.Length * d.Length) continue;
                var a = d.Yaw * Math.PI / 180.0; float c = (float)Math.Cos(a), s = (float)Math.Sin(a); var al = dx * c - dz * s; var ac = dx * s + dz * c;
                if (Math.Abs(al) > d.Length * 0.5f || Math.Abs(ac) > d.Width * 0.5f) continue;
                h = d.Top(al); return true;
            }
            h = 0f; return false;
        }
    }

    /// <summary>Zemin yüzey ağırlıkları (çimen = geri kalan).</summary>
    public struct SurfaceMix { public float Water, Sand, Path, Rock, Snow; }

    /// <summary>Haritaya serpiştirilen süs (palmiye, kaya, çalı…).</summary>
    public sealed class PropSpot
    {
        public string Asset;
        public float X, Z, Yaw, Size;
        public float Y = float.NaN;    // pişmiş adada taban yüksekliği (NaN: zeminden)
        public bool Scaled;            // true: Size = model ölçeği (v6 modelleri gerçek ölçüde); false: Size = taban genişliği
    }

    /// <summary>
    /// Prosedürel ada: yükseklik, yüzey türü (kum/çimen/patika/kaya/kar), yürünebilirlik, bina kapıları,
    /// A* yol bulma ve süs yerleşimi. Belirlenimci (aynı veri → aynı ada); Unity bunu yalnızca çizer.
    /// Su seviyesi y = 0.
    /// </summary>
    public sealed class IslandTerrain
    {
        public const float Cell = 0.5f;          // yol bulma ızgarası (m)
        public const float PathHalfWidth = 0.75f;
        public readonly float MinX, MaxX, MinZ, MaxZ;
        public IReadOnlyList<RegionDef> Regions { get; }
        public TerrainDef Def { get; }
        /// <summary>Pişmiş v6 adası (null: eski prosedürel ada). Yükseklik, yüzey, patika ve süsler buradan gelir.</summary>
        public BakedIsland Baked { get; }
        private readonly BakedField _field;

        private readonly List<(float ax, float az, float bx, float bz)> _paths = new List<(float, float, float, float)>();
        private readonly int _nx, _nz;
        private readonly bool[] _walk;

        public IslandTerrain(IReadOnlyList<RegionDef> regions, TerrainDef def, BakedIsland baked = null)
        {
            Regions = regions;
            Def = def ?? new TerrainDef();
            Baked = baked;
            _field = baked?.Field;
            if (_field != null)
            {
                MinX = _field.X0; MaxX = _field.X1; MinZ = _field.Z0; MaxZ = _field.Z1;
            }
            else
            {
                MinX = -Def.Rx - 9f; MaxX = Def.Rx + 9f;
                MinZ = Def.Cz - Def.Rz - 9f; MaxZ = Def.Cz + Def.Rz + 9f;
            }
            _nx = (int)Math.Ceiling((MaxX - MinX) / Cell) + 1;
            _nz = (int)Math.Ceiling((MaxZ - MinZ) / Cell) + 1;
            // tapınak terası (GB18): yükseklik katmanı yürüme ızgarasından önce bilinsin (basamaklar rampa, teras kenarı dik → yürünmez)
            var temple = baked?.Layout?.Props?.FirstOrDefault(p => p != null && p.Asset == "b_temple");
            if (temple != null) _temple = (temple.X, temple.Z, temple.Y);
            BuildShore();
            _walk = new bool[_nx * _nz]; _solid = new bool[_nx * _nz];
            for (var j = 0; j < _nz; j++)
            for (var i = 0; i < _nx; i++)
                _walk[j * _nx + i] = ComputeWalkable(MinX + i * Cell, MinZ + j * Cell);

            if (_field != null)
            {
                // pişmiş ada: patikalar taslaktaki çoklu çizgiler (arazide rampa olarak zaten kazılı)
                foreach (var line in baked.Layout.Paths)
                    for (var k = 1; k < line.Count; k++)
                        if (line[k - 1].Length > 1 && line[k].Length > 1) _paths.Add((line[k - 1][0], line[k - 1][1], line[k][0], line[k][1]));
                foreach (var line in baked.Layout.ExtraPaths ?? new List<List<float[]>>())
                    for (var k = 1; k < line.Count; k++)
                        if (line[k - 1].Length > 1 && line[k].Length > 1)
                        {
                            _paths.Add((line[k - 1][0], line[k - 1][1], line[k][0], line[k][1]));
                            _extra.Add((line[k - 1][0], line[k - 1][1], line[k][0], line[k][1]));
                        }
            }
            // Patikalar: dallanan yol ağı (en kısa bağlantı ağacı). Meydandan başlar; her adımda ağa en yakın kapı,
            // ağdaki en yakın noktadan yol bulmayla bağlanır (var olan patikalar tercih edilir) → köy gibi dallanır.
            var nodes = new List<(float x, float z)> { (PlazaX, PlazaZ) };
            var left = _field != null ? new List<RegionDef>() : regions.ToList();
            while (left.Count > 0)
            {
                RegionDef bestR = null; (float x, float z) bestN = default; var bestD = float.MaxValue;
                foreach (var r in left)
                {
                    var d0 = Door(r);
                    foreach (var n in nodes)
                    {
                        var d = Dist(n.x, n.z, d0.x, d0.z);
                        if (d < bestD) { bestD = d; bestR = r; bestN = n; }
                    }
                }
                left.Remove(bestR);
                var (dx, dz) = Door(bestR);
                var route = FindPath(bestN.x, bestN.z, dx, dz);
                if (route.Count == 0) continue;
                var (px, pz) = bestN;
                foreach (var w in route)
                {
                    _paths.Add((px, pz, w.x, w.z));
                    // ara noktalar da ağa katılır: sonraki yollar buradan dallanabilir
                    var segLen = Dist(px, pz, w.x, w.z);
                    for (var k = 4f; k < segLen; k += 4f) nodes.Add((px + (w.x - px) * k / segLen, pz + (w.z - pz) * k / segLen));
                    nodes.Add(w);
                    (px, pz) = w;
                }
            }

            // Süsler yerleşir ve engel olur: ağaç, kaya, çalı, çit… içinden geçilmez
            // GB20-9a: suyun içinde çalı/ağaç yok; GB20-7: yapının tabanı ve kapı önü boş (taşınan bahçe/festival yerindeki süsler)
            _props = _field != null
                ? BakedProps(baked.Layout).Where(p => !InLake(p.X, p.Z) && StreamClear(p) && !Regions.Any(r => !r.Water && Dist(p.X, p.Z, r.X, r.Z) < r.Size * 0.62f + 1f)).ToList()
                : BuildProps();
            _props.RemoveAll(p => p.Asset.StartsWith("r_boulder") && Steep(p.X, p.Z, p.Size) > 1.3f);      // yar yüzüne yapışık kaya boşlukta duruyor görünüyordu (28 Aralık 2026)
            foreach (var p in _props)
            {
                if (p.Asset == "b_temple") { BlockTempleSolids(p.X, p.Z); continue; }   // teras yürünür; salon, köşk, duvar, taş, fener engel
                var rad = ObstacleRadius(p);
                if (rad <= 0f) continue;
                var ci = (int)Math.Round((p.X - MinX) / Cell); var cj = (int)Math.Round((p.Z - MinZ) / Cell);
                if (ci >= 0 && cj >= 0 && ci < _nx && cj < _nz) Block(cj * _nx + ci);   // ince süslerde de merkez hücre
                for (var j = (int)((p.Z - rad - MinZ) / Cell); j <= (int)((p.Z + rad - MinZ) / Cell) + 1; j++)
                for (var i = (int)((p.X - rad - MinX) / Cell); i <= (int)((p.X + rad - MinX) / Cell) + 1; i++)
                {
                    if (i < 0 || j < 0 || i >= _nx || j >= _nz) continue;
                    if (Dist(MinX + i * Cell, MinZ + j * Cell, p.X, p.Z) <= rad) Block(j * _nx + i);
                }
            }
            Wild = Wilds.Ground(this, _props);
            foreach (var w in Wild)
            {
                if (w.Kind == WildKind.RootedRock) BlockDisc(w.X, w.Z, w.Size * 0.95f);
                else if (w.Kind == WildKind.GiantLog)
                {
                    var a = w.Yaw * Math.PI / 180.0; for (var d = -w.Size * 0.5f; d <= w.Size * 0.5f; d += 0.4f) BlockDisc(w.X + (float)Math.Cos(a) * d, w.Z - (float)Math.Sin(a) * d, 0.55f);
                }
            }
            CliffPines = Wilds.Cliffs(this, _props); foreach (var w in CliffPines) BlockDisc(w.X, w.Z, 0.45f);      // gövdenin içinden geçilmez
            var shop = _field != null ? Regions.FirstOrDefault(r => r.Id == ShopYard.Region) : null;      // dükkânın önündeki pazar yerinin eşyası
            if (shop != null) foreach (var w in ShopYard.Things) { var (wx, wz) = ShopYard.At(shop, w.X, w.Z); BlockDisc(wx, wz, w.Radius); }
            BuildSwim();      // engellerden sonra: sığdaki kayanın içinden yüzülmez
            BuildMain();
            if (_field != null) ResolveDoors();
        }

        private readonly List<PropSpot> _props;
        private readonly List<(float ax, float az, float bx, float bz)> _extra = new List<(float, float, float, float)>();

        /// <summary>Sonradan eklenen patikanın ağırlığı (0..1; yarı genişlik 1,3 m, yumuşak kenar).</summary>
        private float ExtraPath(float x, float z)
        {
            if (_extra.Count == 0) return 0f;
            var best = float.MaxValue;
            foreach (var s in _extra) best = Math.Min(best, SegDist(x, z, s.ax, s.az, s.bx, s.bz));
            return SmoothStep(1.6f, 1.0f, best);
        }

        private static float SegDist(float x, float z, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
            var t = l2 > 1e-6f ? Math.Max(0f, Math.Min(1f, ((x - ax) * dx + (z - az) * dz) / l2)) : 0f;
            float px = ax + t * dx - x, pz = az + t * dz - z;
            return (float)Math.Sqrt(px * px + pz * pz);
        }

        /// <summary>Göl katmanı yalnız çanağın içinde (dışındaki alçak çukurlar kuru zemin; GB20-9).</summary>
        private float LakeLayer(float x, float z)
        {
            var v = _field.Get(BakedField.Layer.Lake, x, z);
            if (v <= 0f || _shore == null) return v;
            var lake = Baked.Layout.Lake;
            float dx = x - lake.X, dz = z - lake.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz) < LakeShore((float)Math.Atan2(dz, dx)) + 0.5f ? v : 0f;
        }
        private Dictionary<string, (float x, float z)> _doors;

        /// <summary>
        /// Pişmiş adada kapı: yapının önü (yaw) yürünebilirse orası; değilse yapı çevresinde patikaya en yakın yürünebilir nokta
        /// (kumsal bölgelerinde ön su ya da yamaç olabilir). Yürüme ızgarası kurulduktan sonra bir kez hesaplanır.
        /// </summary>
        private void ResolveDoors()
        {
            var doors = new Dictionary<string, (float x, float z)>();
            foreach (var r in Regions)
            {
                var front = Door(r);
                if (Walkable(front.x, front.z)) { doors[r.Id] = front; continue; }
                var best = front; var bestD = float.MaxValue;
                for (var ring = 0; ring < 4; ring++)
                {
                    var rad = r.Size * 0.62f + 0.8f + ring * 0.8f;
                    for (var k = 0; k < 24; k++)
                    {
                        var a = k * (float)Math.PI * 2f / 24f;
                        var x = r.X + (float)Math.Sin(a) * rad; var z = r.Z - (float)Math.Cos(a) * rad;
                        if (!Walkable(x, z)) continue;
                        var d = PathDistance(x, z) + ring * 0.5f;
                        if (d < bestD) { bestD = d; best = (x, z); }
                    }
                    if (bestD < float.MaxValue) break;
                }
                doors[r.Id] = best;
            }
            _doors = doors;
        }

        private void BlockRect(float cx, float cz, float hx, float hz)
        {
            for (var j = (int)((cz - hz - MinZ) / Cell); j <= (int)((cz + hz - MinZ) / Cell) + 1; j++)
            for (var i = (int)((cx - hx - MinX) / Cell); i <= (int)((cx + hx - MinX) / Cell) + 1; i++)
                if (i >= 0 && j >= 0 && i < _nx && j < _nz) Block(j * _nx + i);
        }

        // ------------------------------------------------------------------ tapınak terası (GB18, kullanıcı: "merdiven ve yeşillik engel gibi")
        // Taslak art/code3d/v6/kit3_v6.py temple(): yerel (x, y) = dünya (X + x, Z + y) (RealAssets.EnvScaled 180° kuralıyla aynı yön).
        // Teraslar: alt t1 (0, 1) 30 × 22 üst 1,0 m · üst t2 (0, 4,5) 21 × 13 üst 2,1 m. Basamaklar rampa: s1 önde (x 0, eni 5),
        // s3 sol önde (x −12,5, eni 3) yerden 1,0'a; s2 (x 0, eni 4) 1,0'dan 2,1'e. Basamak derinliği 4 × 0,45 = 1,8 m.
        private (float X, float Z, float Y)? _temple;
        private const float StepDepth = 1.8f;
        /// <summary>Tapınağın merkezi (yoksa null): avlu bunun güneyindeki alt terastır.</summary>
        public (float X, float Z, float Y)? Temple => _temple;

        /// <summary>Nokta tapınak terası ya da basamağı üstünde mi (yerleşim: toplama noktası, sürpriz buraya konmaz)?</summary>
        public bool OnPlatform(float x, float z) => (_temple.HasValue && TempleHeight(x, z, out _)) || (Stream != null && Deck.At(Decks, x, z, out _));

        /// <summary>Dere ve üstündeki köprüler (23 Aralık 2026): kütük köprü batı patikasında, halat köprü vadicikte.</summary>
        public Stream Stream => Baked?.Stream; private const float DeckSlope = 0.12f;
        public static readonly Deck[] Decks =
        {
            new Deck { X = -29.3f, Z = -19.3f, Yaw = 7f, Length = 5.4f, Width = 2.6f, Y = 6.42f, Slope = -0.055f, Arc = 0.12f },
            new Deck { X = -25.85f, Z = -12.4f, Yaw = -6f, Length = 6.4f, Width = 1.5f, Y = 6.48f, Slope = -0.075f, Arc = -6.4f * NatureShape.RopeSag, Rope = true },
        };

        /// <summary>Tapınak terasındaki küçük havuzun üstü mü? (çim ve ot dikilmez)</summary>
        public bool InTemplePond(float x, float z)
        {
            if (!_temple.HasValue) return false;
            float a = (x - _temple.Value.X - 8.2f) / 2.45f, b = (z - _temple.Value.Z + 7.5f) / 1.75f; return a * a + b * b < 1f;
        }

        private bool TempleHeight(float x, float z, out float h)
        {
            h = 0f;
            var t = _temple.Value; var lx = x - t.X; var ly = z - t.Z;
            if (Math.Abs(lx) > 16f || Math.Abs(ly) > 13f) return false;
            float? local = null;
            if (InRoundRect(lx, ly, 0f, 4.5f, 21f, 13f, 1.5f)) local = 2.1f;
            else if (Math.Abs(lx) <= 2f && ly >= -2f - StepDepth && ly <= -2f) local = 1.0f + (ly + 2f + StepDepth) / StepDepth * 1.1f;
            else if (InRoundRect(lx, ly, 0f, 1f, 30f, 22f, 2f)) local = 1.0f;
            else if (ly >= -10f - StepDepth && ly <= -10f && (Math.Abs(lx) <= 2.5f || Math.Abs(lx + 12.5f) <= 1.5f))
                local = -0.25f + (ly + 10f + StepDepth) / StepDepth * 1.25f;
            if (!local.HasValue) return false;
            h = t.Y + local.Value;
            return true;
        }

        private static bool InRoundRect(float x, float y, float cx, float cy, float w, float d, float r)
        {
            var dx = Math.Max(0f, Math.Abs(x - cx) - (w / 2f - r)); var dy = Math.Max(0f, Math.Abs(y - cy) - (d / 2f - r));
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>Teras üstündeki katı yapılar: salon, köşk (pagoda), yan salon, avlu duvarı, dikili taşlar, fenerler, çalılar, ön seki.</summary>
        private void BlockTempleSolids(float tx, float tz)
        {
            void Rect(float cx, float cy, float w, float d) => BlockRect(tx + cx, tz + cy, w / 2f + 0.3f, d / 2f + 0.3f);
            void Disc(float cx, float cy, float r)
            {
                for (var j = (int)((tz + cy - r - MinZ) / Cell); j <= (int)((tz + cy + r - MinZ) / Cell) + 1; j++)
                for (var i = (int)((tx + cx - r - MinX) / Cell); i <= (int)((tx + cx + r - MinX) / Cell) + 1; i++)
                    if (i >= 0 && j >= 0 && i < _nx && j < _nz && Dist(MinX + i * Cell, MinZ + j * Cell, tx + cx, tz + cy) <= r) Block(j * _nx + i);
            }
            Rect(0f, 6.5f, 11f, 6.5f);          // ana salon
            Rect(-10.5f, 6f, 6f, 6f);           // köşk
            Rect(11.5f, 4.5f, 6f, 5f);          // yan salon
            Rect(-14.5f, 2.75f, 0.6f, 17.5f);   // avlu duvarı: sol, arka, sağ
            Rect(0f, 11.5f, 29.6f, 0.6f);
            Rect(14.5f, 2.75f, 0.6f, 17.5f);
            Rect(-9f, -8.5f, 7f, 3.5f);         // ön küçük seki (alçak, süs)
            foreach (var (x, y, r) in new[] { (-6.5f, -3f, 1.0f), (-5.4f, -3.6f, 0.7f), (-7.4f, -4f, 0.6f), (6.5f, -4.5f, 0.9f), (3.5f, 9.6f, 1.0f),   // dikili taşlar
                         (-4.5f, 2.25f, 0.45f), (-1.5f, 2.25f, 0.45f), (1.5f, 2.25f, 0.45f), (4.5f, 2.25f, 0.45f),                                   // salon önü fenerleri
                         (9.5f, 1.3f, 0.45f), (13.5f, 1.3f, 0.45f), (-13.6f, 2.9f, 0.45f), (-7.4f, 2.9f, 0.45f),                                       // yan ve köşk fenerleri
                         (-3.5f, -8f, 0.9f), (4.5f, -8.5f, 0.8f),                                                                                     // çalılar
                         (7.2f, -7.5f, 1.75f), (9.2f, -7.5f, 1.75f), (12.7f, -7.2f, 1.35f), (12.9f, -4.6f, 0.6f), (-11.6f, -4.6f, 1.0f), (-12.8f, -4.6f, 0.9f),   // havuz, çan, çiçekli ağaç, bambu oluk (World/TempleGarden)
                         (-3.1f, -3.3f, 0.95f), (3.1f, -3.3f, 0.95f), (-3.4f, -9.3f, 0.4f), (3.4f, -9.3f, 0.4f) })                                       // taş kaplumbağalar, sancaklar
                Disc(x, y, r);
        }

        /// <summary>Dere yatağında ve köprü başında süs durmaz; kıyıda kalan süs kazılan zemine iner.</summary>
        private bool StreamClear(PropSpot p)
        {
            if (Stream == null) return true;
            var e = Stream.Edge(p.X, p.Z); if (e > 6f) return true;
            var tree = p.Asset.StartsWith("t_", StringComparison.Ordinal) && p.Asset != "t_bush"; if (e < (tree ? 1.2f : 0.5f)) return false;
            foreach (var d in Decks)
            {
                float dx = p.X - d.X, dz = p.Z - d.Z; var a = d.Yaw * Math.PI / 180.0; float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                if (Math.Abs(dx * c - dz * s) < d.Length * 0.5f + 2.2f && Math.Abs(dx * s + dz * c) < d.Width * 0.5f + 1.2f) return false;
            }
            if (e < Stream.Bank && !float.IsNaN(p.Y)) p.Y = Math.Min(p.Y, _field.Height(p.X, p.Z) - 0.02f);
            return true;
        }

        private static List<PropSpot> BakedProps(BakedLayout layout) =>
            layout.Props.Where(p => p != null && !string.IsNullOrEmpty(p.Asset))
                .Select(p => new PropSpot { Asset = p.Asset, X = p.X, Z = p.Z, Y = p.Y, Yaw = p.Yaw, Size = p.S, Scaled = p.Fp == 0 }).ToList();

        /// <summary>Süsün yerde kapladığı yarıçap (yerleşim aralığı için): ölçekli v6 modelinde engel yarıçapı, eskilerde taban genişliği.</summary>
        public static float Footprint(PropSpot p) => p.Scaled ? ObstacleRadius(p) + 0.6f : p.Size;

        /// <summary>Süsün yürüme engeli yarıçapı (m).</summary>
        public static float ObstacleRadius(PropSpot p)
        {
            switch (p.Asset)
            {
                // v6 (ölçekli modeller): gövde/taş yarıçapı
                case "t_round0": case "t_round1": case "t_round2": case "t_round3": case "t_birch": case "t_cypress":
                case "t_pine0": case "t_pine1": case "t_pine2": case "t_pine_snow":
                case "t_palm_tall0": case "t_palm_tall1": case "t_palm_tall2": return 0.5f;
                case "t_bush": return Math.Min(0.8f, p.Size * 0.4f);
                case "r_boulder": case "r_boulder_b": case "r_pebble": return Math.Min(1.6f, p.Size * 0.45f);
                case "p_campfire": return 1.3f;
                case "p_log_v6": case "p_stump_v6": return 0.45f;
                case "p_driftwood": return 0.6f;
                case "p_trail_pole": return 0.15f;
                case "p_snow_lump": case "p_starfish": case "p_crab": case "p_pool": case "b_temple": return 0f;
                case "palm": return 0.45f;
                case "p_tree": return 0.5f;
                case "p_lantern": case "p_sign": return 0.3f;
                case "p_flowers": return p.Size * 0.3f;
                default: return p.Size * 0.42f;   // kaya, çalı, çit, sandık
            }
        }

        /// <summary>Patika parçaları (çizim ve süs yerleşimi için).</summary>
        public IReadOnlyList<(float ax, float az, float bx, float bz)> Paths => _paths;

        private float[] PlazaArr => Baked?.Layout?.Plaza ?? Def.Plaza;
        public float PlazaX => PlazaArr != null && PlazaArr.Length > 0 ? PlazaArr[0] : 0f;
        public float PlazaZ => PlazaArr != null && PlazaArr.Length > 1 ? PlazaArr[1] : 0f;

        // ------------------------------------------------------------------ şekil

        /// <summary>Kıyı ölçüsü: &lt; 1 kara, &gt; 1 deniz (kıyı çizgisi gürültüyle dalgalı).</summary>
        public float Coast(float x, float z)
        {
            if (_field != null) return _field.Height(x, z) < 0f ? 1.1f : 0.5f;
            var nx = x / Def.Rx;
            var nz = (z - Def.Cz) / Def.Rz;
            var c = (float)Math.Sqrt(nx * nx + nz * nz);
            var ang = (float)Math.Atan2(nz, nx);
            var wobble = 0.05f * (float)Math.Sin(ang * 3f + Def.Seed) + 0.035f * (float)Math.Sin(ang * 7f + Def.Seed * 2.3f)
                         + 0.04f * (Noise(x * 0.08f, z * 0.08f) - 0.5f);
            return c + wobble;
        }

        /// <summary>Bina ve tepe etkisi olmadan doğal zemin.</summary>
        private float BaseHeight(float x, float z)
        {
            var c = Coast(x, z);
            var h = Lerp(-1.6f, 0.2f, SmoothStep(1.07f, 0.95f, c));          // deniz tabanı → kumsal
            h += SmoothStep(0.93f, 0.78f, c) * 0.7f;                           // çimen düzlüğü
            var inland = SmoothStep(0.86f, 0.6f, c);
            h += inland * (Noise(x * 0.11f + 3f, z * 0.11f) - 0.5f) * 1.3f;      // yumuşak engebe
            h += inland * (Noise(x * 0.33f, z * 0.33f + 9f) - 0.5f) * 0.25f;
            // kumsalda küçük kum tepecikleri (rüzgâr yönünde uzamış)
            var beach = SmoothStep(0.84f, 0.9f, c) * SmoothStep(1.0f, 0.95f, c);
            var dune = (float)Math.Sin(x * 0.9f + z * 0.35f) * 0.5f + 0.5f;
            var dune2 = (float)Math.Sin(z * 0.6f - x * 0.2f);
            h += beach * 0.16f * dune * dune2 * dune2;
            return h;
        }

        private float HillHeight(float x, float z, out float snowWeight)
        {
            float h = 0f;
            snowWeight = 0f;
            foreach (var hill in Def.Hills)
            {
                var dx = x - hill.X; var dz = z - hill.Z;
                var g = (float)Math.Exp(-(dx * dx + dz * dz) / (2f * hill.R * hill.R));
                var bumpy = 1f + (Noise(x * 0.3f + hill.X, z * 0.3f) - 0.5f) * 0.25f;
                h += hill.H * g * bumpy;
                if (hill.Snow) snowWeight = Math.Max(snowWeight, g);
            }
            return h;
        }

        /// <summary>Yerin yüksekliği (m). Bina tabanları düzleştirilmiş, patikalar hafif yumuşatılmış.</summary>
        public float Height(float x, float z)
        {
            if (_field != null)
            {
                var hf = _field.Height(x, z);   // bina yastıkları ızgarada pişmiş
                if (Stream != null && Deck.At(Decks, x, z, out var hd)) hf = Math.Max(hf, hd);      // köprünün üstü
                return _temple.HasValue && TempleHeight(x, z, out var ht) ? Math.Max(hf, ht) : hf;
            }
            var h = BaseHeight(x, z) + HillHeight(x, z, out _);
            foreach (var r in Regions)
            {
                if (r.Water) continue;
                var d = Dist(x, z, r.X, r.Z);
                var rad = r.Size * 0.62f;
                var w = SmoothStep(rad * 1.6f, rad, d);
                if (w <= 0f) continue;
                h = Lerp(h, PadHeight(r), w);
            }
            return h;
        }

        /// <summary>Bölge tabanının yüksekliği (doğal zeminin merkezdeki değeri, kıyıda en az 0,3).</summary>
        public float PadHeight(RegionDef r) => _field != null ? (r.Water ? 0f : Math.Max(0.3f, _field.Height(r.X, r.Z)))
            : Math.Max(0.3f, BaseHeight(r.X, r.Z) + HillHeight(r.X, r.Z, out _));

        /// <summary>Göl (pişmiş adada): yürünmez, su yüzeyi <see cref="BakedLayout.LakeDef.Level"/>.</summary>
        /// <summary>Çiçek yoğunluğu 0..1 (pişmiş ada sürüm 2): mavi çan çiçeği ve turuncu çiçek. Eski adada 0.</summary>
        public float Bluebell(float x, float z) => _field != null ? _field.Get(BakedField.Layer.Bluebell, x, z) : 0f;
        public float OrangeFlower(float x, float z) => _field != null ? _field.Get(BakedField.Layer.Orange, x, z) : 0f;

        /// <summary>Derenin suyunda mı (diz boyu: yürünür, yüzülmez)? Köprünün üstü sayılmaz.</summary>
        public bool InStream(float x, float z) => Stream != null && Stream.In(x, z) && !Deck.At(Decks, x, z, out _);
        private float StreamWet(float x, float z) => Stream == null ? 0f : SmoothStep(0.55f, 0.15f, Stream.Edge(x, z));

        public bool InLake(float x, float z)
        {
            if (_field == null || _field.Get(BakedField.Layer.Lake, x, z) <= 0.4f) return false;
            if (_shore == null) return true;
            // GB20-9: yalnız göl çanağının içi (kıyı çizgisi merkezden ilk kara); çanağın dışındaki alçak çukurlar göl değil
            var lake = Baked.Layout.Lake;
            float dx = x - lake.X, dz = z - lake.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz) < LakeShore((float)Math.Atan2(dz, dx));
        }

        // ------------------------------------------------------------------ göl kıyısı (GB20-9, kullanıcı 2 Kasım 2026: "göl su birikintisi
        // gibi, ayrı bir gölgesi var; içinde yeşillik görünüyor"): su yüzeyi eskiden 14,5 m'lik düz daireydi, çanağın (6–12 m) dışındaki
        // alçak yerlere taşıyordu. Kıyı: merkezden her yönde arazinin ilk kez su seviyesine çıktığı uzaklık (5° adım).
        private float[] _shore;
        public const int ShoreSteps = 72;

        private void BuildShore()
        {
            var lake = Baked?.Layout?.Lake;
            if (_field == null || lake == null || lake.R <= 0f) return;
            _shore = new float[ShoreSteps];
            var max = lake.R + 5f;
            for (var k = 0; k < ShoreSteps; k++)
            {
                var a = k * 2f * (float)Math.PI / ShoreSteps;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                _shore[k] = max;
                for (var d = 0.5f; d <= max; d += 0.25f)
                    if (Height(lake.X + c * d, lake.Z + s * d) >= lake.Level || (Stream != null && Stream.Edge(lake.X + c * d, lake.Z + s * d, out var o) < Stream.Bank && o.S > 0.8f)) { _shore[k] = d; break; }      // derenin ağzında göl biter
            }
        }

        /// <summary>Göl merkezinden <paramref name="angle"/> (radyan, +x'ten +z'ye) yönünde kıyı uzaklığı (m); göl yoksa 0.</summary>
        public float LakeShore(float angle)
        {
            if (_shore == null) return 0f;
            var t = angle / (2f * (float)Math.PI) * ShoreSteps;
            t %= ShoreSteps; if (t < 0f) t += ShoreSteps;
            var i = (int)t; var f = t - i;
            return _shore[i % ShoreSteps] * (1f - f) + _shore[(i + 1) % ShoreSteps] * f;
        }

        public float Slope(float x, float z)
        {
            if (Deck.At(Decks, x, z, out _)) return DeckSlope;      // köprü tahtası: kenardaki örnek dere yatağına düşer, tabla kapanırdı
            const float e = 0.35f;
            var dx = (Height(x + e, z) - Height(x - e, z)) / (2f * e);
            var dz = (Height(x, z + e) - Height(x, z - e)) / (2f * e);
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public Surface SurfaceAt(float x, float z)
        {
            var h = Height(x, z);
            if (_field != null)
            {
                if (h < 0f || InLake(x, z) || InStream(x, z)) return Surface.Water;
                if (_field.Get(BakedField.Layer.Snow, x, z) > 0.5f) return Surface.Snow;
                if (_field.Get(BakedField.Layer.Rock, x, z) > 0.5f) return Surface.Rock;
                if (Math.Max(_field.Get(BakedField.Layer.Path, x, z), ExtraPath(x, z)) > 0.5f) return Surface.Path;
                if (_field.Get(BakedField.Layer.Sand, x, z) > 0.5f) return Surface.Sand;
                return Surface.Grass;
            }
            if (h < 0f) return Surface.Water;
            HillHeight(x, z, out var snow);
            if (snow > 0.35f && h > 1.6f) return Surface.Snow;
            if (Slope(x, z) > 0.95f) return Surface.Rock;
            if (PathDistance(x, z) < PathHalfWidth) return Surface.Path;
            if (h < 0.45f || Coast(x, z) > 0.93f) return Surface.Sand;
            return Surface.Grass;
        }

        /// <summary>Yumuşak yüzey karışımı (0..1 ağırlıklar): zemin dokusunda basamaksız geçiş için. Kalan = çimen.</summary>
        public SurfaceMix MixAt(float x, float z)
        {
            var h = Height(x, z);
            if (_field != null)
                return new SurfaceMix
                {
                    Water = Math.Max(Math.Max(SmoothStep(0.05f, -0.2f, h), LakeLayer(x, z)), StreamWet(x, z)),
                    Sand = _field.Get(BakedField.Layer.Sand, x, z), Path = Math.Max(_field.Get(BakedField.Layer.Path, x, z), ExtraPath(x, z)),
                    Rock = _field.Get(BakedField.Layer.Rock, x, z), Snow = _field.Get(BakedField.Layer.Snow, x, z),
                };
            var c = Coast(x, z);
            HillHeight(x, z, out var snowW);
            var m = new SurfaceMix
            {
                Water = SmoothStep(0.05f, -0.2f, h),
                Sand = Math.Max(SmoothStep(0.6f, 0.3f, h), SmoothStep(0.89f, 0.95f, c)),
                Snow = SmoothStep(0.25f, 0.5f, snowW) * SmoothStep(1.2f, 2.0f, h),
                Rock = SmoothStep(0.75f, 1.15f, Slope(x, z)),
            };
            if (h > 0.1f)
            {
                var d = PathDistance(x, z) + (Noise(x * 0.9f + 5f, z * 0.9f) - 0.5f) * 0.35f;   // kenar hafif düzensiz
                m.Path = SmoothStep(PathHalfWidth + 0.3f, PathHalfWidth - 0.25f, d);
            }
            return m;
        }

        /// <summary>En yakın patikaya uzaklık (meydan → her bölge kapısı).</summary>
        public float PathDistance(float x, float z)
        {
            var best = 1000f;
            foreach (var p in _paths)
            {
                var d = SegmentDistance(x, z, p.ax, p.az, p.bx, p.bz);
                if (d < best) best = d;
            }
            return best;
        }

        // ------------------------------------------------------------------ bölgeler


        /// <summary>Kapı noktası: yapının önünde, tabanın hemen dışında.</summary>
        public (float x, float z) Door(RegionDef r)
        {
            if (_doors != null && _doors.TryGetValue(r.Id, out var cached)) return cached;
            var a = r.Yaw * (float)Math.PI / 180f;
            var depth = r.Size * 0.62f + 0.8f;
            // önü −z; yaw saat yönünde döndürür (Unity Y ekseni gibi)
            return (r.X - (float)Math.Sin(a) * depth, r.Z - (float)Math.Cos(a) * depth);
        }

        /// <summary>Nokta bir yapının tabanının içinde mi (yürünemez)?</summary>
        public RegionDef BuildingAt(float x, float z)
        {
            for (var n = 0; n < Regions.Count; n++)      // süzülürken her karede sorulur
            {
                var r = Regions[n]; if (r.Foot != null && r.Foot.Length >= 3)
                {
                    // yapının kendi eksenlerinde: önü kapıya doğru (−sin, −cos), sağı (cos, −sin)
                    var a = r.Yaw * (float)Math.PI / 180f;
                    float dx = x - r.X, dz = z - r.Z;
                    var fwd = -(dx * (float)Math.Sin(a) + dz * (float)Math.Cos(a));
                    var side = dx * (float)Math.Cos(a) - dz * (float)Math.Sin(a);
                    if (Math.Abs(side) < r.Foot[0] && fwd < r.Foot[1] && fwd > -r.Foot[2]) return r;
                    continue;
                }
                if (Dist(x, z, r.X, r.Z) < r.Size * 0.5f) return r;
            }
            return null;
        }

        // ------------------------------------------------------------------ yürüme

        private bool ComputeWalkable(float x, float z)
        {
            var h = Height(x, z);
            if (h < 0.15f) return false;                                      // kuru kumda kal: dalgalar ve kıyı köpüğü ~0,1 m (pet suyun üstünde görünmesin)
            if (InLake(x, z)) return false;
            if (BuildingAt(x, z) != null) return false;
            return Slope(x, z) < 1.1f;
        }

        public bool Walkable(float x, float z)
        {
            var i = (int)Math.Round((x - MinX) / Cell);
            var j = (int)Math.Round((z - MinZ) / Cell);
            if (i < 0 || j < 0 || i >= _nx || j >= _nz) return false;
            return _walk[j * _nx + i];
        }

        private bool[] _onFoot;

        /// <summary>
        /// Meydandan (ve ona bağlı bütün kapılardan) yürüyerek varılan yer mi (26 Aralık 2026). <see cref="Walkable"/> tek başına yetmez: kıyıdaki kayalıklar ve
        /// adacıklar da yürünebilir ama oraya kara yolu yoktur; çocuğun bulacağı şey (sürpriz, parıltı, malzeme) böyle yere konmaz.
        /// Kurallar <see cref="FindPath"/> ile aynı (8 yön, köşe kesilmez).
        /// </summary>
        public bool OnFoot(float x, float z)
        {
            var i = (int)Math.Round((x - MinX) / Cell); var j = (int)Math.Round((z - MinZ) / Cell);
            if (i < 0 || j < 0 || i >= _nx || j >= _nz || !_walk[j * _nx + i]) return false;
            if (_onFoot == null) FillOnFoot();
            return _onFoot[j * _nx + i];
        }

        private void FillOnFoot()
        {
            _onFoot = new bool[_nx * _nz];
            var s = NearestWalkable(PlazaX, PlazaZ);
            if (float.IsNaN(s.x)) { Array.Copy(_walk, _onFoot, _walk.Length); return; }
            var first = (int)Math.Round((s.z - MinZ) / Cell) * _nx + (int)Math.Round((s.x - MinX) / Cell);
            var queue = new Queue<int>(); _onFoot[first] = true; queue.Enqueue(first);
            while (queue.Count > 0)
            {
                var k = queue.Dequeue(); int ci = k % _nx, cj = k / _nx;
                for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= _nx || nj >= _nz) continue;
                    var n = nj * _nx + ni;
                    if (_onFoot[n] || !_walk[n]) continue;
                    if (di != 0 && dj != 0 && (!_walk[cj * _nx + ni] || !_walk[nj * _nx + ci])) continue;
                    _onFoot[n] = true; queue.Enqueue(n);
                }
            }
        }

        // ------------------------------------------------------------------ yüzme (22 Aralık 2026)

        /// <summary>Deniz yüzeyi (m; MapWorld su ağıyla aynı) ve kıyıdan en çok açılma (m).</summary>
        public const float SeaLevel = -0.02f, SwimReach = 24f;
        private bool[] _swim;
        private readonly bool[] _solid;      // süs ve yapı engelleri: ne yürünür ne yüzülür
        /// <summary>Ormanın iri kaya, kütük ve mantarları (engeller işlenmiş).</summary>
        public IReadOnlyList<WildSpot> Wild { get; } = new List<WildSpot>();
        public IReadOnlyList<WildSpot> CliffPines { get; } = new List<WildSpot>();
        private void BlockDisc(float x, float z, float r)
        {
            for (var j = (int)((z - r - MinZ) / Cell); j <= (int)((z + r - MinZ) / Cell) + 1; j++)
            for (var i = (int)((x - r - MinX) / Cell); i <= (int)((x + r - MinX) / Cell) + 1; i++)
                if (i >= 0 && j >= 0 && i < _nx && j < _nz && Dist(MinX + i * Cell, MinZ + j * Cell, x, z) <= r) Block(j * _nx + i);
        }
        private void Block(int k) { _walk[k] = false; _solid[k] = true; }

        /// <summary>
        /// Kum kalesinin yeri: bir kez seçilir. Ada oturum boyunca saklandığı için her dönüşte yeniden aranınca eski yer kendi engeliyle dolu
        /// çıkıyor, kale yana kayıyor ve kumsalda görünmez engeller birikiyordu (28 Aralık 2026).
        /// </summary>
        public (float x, float z) CastleSpot(float x, float z, float r)
        {
            if (_castle == null) { var w = NearestWalkable(x, z, 10f); _castle = w; if (!float.IsNaN(w.x)) BlockLate(w.x, w.z, r); }
            return _castle.Value;
        }
        private (float x, float z)? _castle;

        /// <summary>Ada kurulduktan sonra konan küçük engel (kum kalesi). Yalnız karada kullanılır: yüzme haritası yeniden kurulmaz.</summary>
        public void BlockLate(float x, float z, float r)
        {
            for (var j = (int)Math.Ceiling((z - r - MinZ) / Cell); j <= (z + r - MinZ) / Cell; j++)
                for (var i = (int)Math.Ceiling((x - r - MinX) / Cell); i <= (x + r - MinX) / Cell; i++)
                {
                    if (i < 0 || j < 0 || i >= _nx || j >= _nz) continue; float dx = MinX + i * Cell - x, dz = MinZ + j * Cell - z;
                    if (dx * dx + dz * dz > r * r || !_walk[j * _nx + i]) continue; Block(j * _nx + i); if (_main != null) _main[j * _nx + i] = false;      // süzülen arkadaş da içine inmez
                }
            _onFoot = null;      // yürüyerek varılan yerler yeniden bulunur
        }

        /// <summary>
        /// Yüzülebilen yerler: yürünebilir bir kıyıdan suyun içinden <see cref="SwimReach"/> metreye kadar (göl dahil). Kıyıya
        /// bağlı olmayan su (yar dibi) dahil değildir; böylece Okti her girdiği sudan yürüyerek çıkabilir.
        /// </summary>
        private int[] _ashore;      // yüzülebilir hücreden kıyıya doğru bir sonraki hücre

        /// <summary>Sudan en yakın kıyıya yalnız sudan geçen yol (kaya ve iskelenin içinden geçmez); son nokta karadadır. Suda değilse boş.</summary>
        public List<(float x, float z)> PathAshore(float x, float z)
        {
            var path = new List<(float, float)>();
            var i = (int)Math.Round((x - MinX) / Cell); var j = (int)Math.Round((z - MinZ) / Cell);
            if (i < 0 || j < 0 || i >= _nx || j >= _nz) return path;
            var k = j * _nx + i;
            for (var step = 0; step < 4000 && _swim[k] && !_walk[k]; step++)
            {
                var was = k; k = _ashore[k];
                // yalnız yön değişen yerde durak: aradaki düz parça zaten sudan geçer
                if (_walk[k] || _ashore[k] - k != k - was) path.Add((MinX + k % _nx * Cell, MinZ + k / _nx * Cell));
            }
            return path;
        }

        private void BuildSwim()
        {
            _swim = new bool[_nx * _nz]; _ashore = new int[_nx * _nz];
            var cost = new float[_nx * _nz];
            var queue = new Queue<int>();
            for (var k = 0; k < cost.Length; k++) { cost[k] = _walk[k] ? 0f : float.MaxValue; if (_walk[k]) queue.Enqueue(k); }
            var open = new byte[_nx * _nz];      // 0 bakılmadı · 1 geçilir (kara ya da su) · 2 kapalı
            bool Open(int a, int b)
            {
                var m = b * _nx + a;
                if (open[m] == 0)
                {
                    float x = MinX + a * Cell, z = MinZ + b * Cell;
                    open[m] = (byte)(_walk[m] || (!_solid[m] && IsWater(x, z) && BuildingAt(x, z) == null) ? 1 : 2);
                }
                return open[m] == 1;
            }
            while (queue.Count > 0)
            {
                var k = queue.Dequeue(); int i = k % _nx, j = k / _nx;
                for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = i + di, nj = j + dj;
                    if (ni < 4 || nj < 4 || ni >= _nx - 4 || nj >= _nz - 4) continue;
                    var n = nj * _nx + ni;
                    if (_walk[n] || _solid[n]) continue;
                    if (di != 0 && dj != 0 && !(Open(ni, j) && Open(i, nj))) continue;      // kaya ya da kıyı köşesinden çapraz geçilmez
                    var c = cost[k] + (di != 0 && dj != 0 ? 1.4142f : 1f) * Cell;
                    if (c >= cost[n] || c > SwimReach) continue;
                    if (!_swim[n] && !Open(ni, nj)) continue;
                    cost[n] = c; _swim[n] = true; _ashore[n] = k; queue.Enqueue(n);
                }
            }
        }

        // ------------------------------------------------------------------ süzülme (22 Aralık 2026)
        private byte[] _near;
        private bool[] _main;      // meydandan yürüyerek ya da yüzerek varılan hücreler: yalnız buralara inilir

        private void BuildMain()
        {
            _main = new bool[_nx * _nz]; _near = new byte[_nx * _nz];
            var s = NearestWalkable(PlazaX, PlazaZ, 12f);
            if (float.IsNaN(s.x)) return;
            var q = new Queue<int>();
            var k0 = (int)Math.Round((s.z - MinZ) / Cell) * _nx + (int)Math.Round((s.x - MinX) / Cell);
            _main[k0] = true; q.Enqueue(k0);
            while (q.Count > 0)
            {
                var k = q.Dequeue(); int i = k % _nx, j = k / _nx;
                if (i > 0) Go(k - 1); if (i < _nx - 1) Go(k + 1); if (j > 0) Go(k - _nx); if (j < _nz - 1) Go(k + _nx);
            }
            // süzülünecek alan: iniş yerine en çok 16 m uzak hücreler (açık denize doğru süzülüp kaybolunmaz)
            for (var k = 0; k < _main.Length; k++) if (_main[k]) { _near[k] = 1; q.Enqueue(k); }
            var most = (byte)Math.Min(250, 1 + (int)(16f / Cell));
            while (q.Count > 0)
            {
                var k = q.Dequeue(); int i = k % _nx, j = k / _nx;
                if (_near[k] >= most) continue;
                var d = (byte)(_near[k] + 1);
                if (i > 0) Near(k - 1, d); if (i < _nx - 1) Near(k + 1, d); if (j > 0) Near(k - _nx, d); if (j < _nz - 1) Near(k + _nx, d);
            }
            void Near(int n, byte d) { if (_near[n] == 0) { _near[n] = d; q.Enqueue(n); } }
            void Go(int n) { if (!_main[n] && (_walk[n] || _swim[n])) { _main[n] = true; q.Enqueue(n); } }
        }

        private int CellAt(float x, float z)
        {
            var i = (int)Math.Round((x - MinX) / Cell); var j = (int)Math.Round((z - MinZ) / Cell);
            return i < 0 || j < 0 || i >= _nx || j >= _nz ? -1 : j * _nx + i;
        }

        /// <summary>Süzülürken buraya inilir mi (adanın geri kalanına bağlı kara ya da su)?</summary>
        public bool Landable(float x, float z) { var k = CellAt(x, z); return k >= 0 && _main[k]; }

        /// <summary>Bu yükseklikte buranın üstünden süzülerek geçilir mi? Yarın üstünden evet; yapının ve tepenin içinden hayır.</summary>
        public bool GlideOver(float x, float z, float y)
        {
            var k = CellAt(x, z);
            if (k < 0 || _near[k] == 0) return false;
            if (_main[k]) return Height(x, z) < y + 0.4f;
            if (BuildingAt(x, z) != null || Height(x, z) > y - 0.3f) return false;
            return !_solid[k] || y - Height(x, z) > 4.5f;      // ağacın, kayanın üstünden ancak yüksekten
        }

        /// <summary>İnilmez yerin üstünden kayarken en az yükseklik: kayanın, süsün üstünden geçsin.</summary>
        public float GlideClear(float x, float z) { var k = CellAt(x, z); return k >= 0 && _solid[k] ? 2.4f : 0.6f; }

        private bool CrossesBuilding(float x0, float z0, float x1, float z1)
        {
            var n = Math.Max(1, (int)(Dist(x0, z0, x1, z1) / Cell));
            for (var i = 1; i <= n; i++) if (BuildingAt(x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n) != null) return true;
            return false;
        }

        /// <summary>En yakın inilecek yer; arada yapı varsa o yön seçilmez. Yoksa NaN.</summary>
        public (float x, float z) NearestLandable(float x, float z, float maxRadius = 25f, Func<float, float, bool> taken = null)
        {
            for (var r = 0f; r <= maxRadius; r += Cell)
            {
                var n = Math.Max(1, (int)(r * 12f));
                for (var a = 0; a < n; a++)
                {
                    var t = a * 2.0 * Math.PI / n;
                    float px = x + (float)Math.Cos(t) * r, pz = z + (float)Math.Sin(t) * r;
                    if (Landable(px, pz) && (taken == null || !taken(px, pz)) && !CrossesBuilding(x, z, px, pz)) return (px, pz);
                }
            }
            return (float.NaN, float.NaN);
        }

        /// <summary>
        /// Yukarı esen rüzgârın yerleri: yürünerek varılan, altı en çok açılan yüksek yerler. Her biri ve baktığı yön (süzülünecek yar);
        /// birbirinden ve yapılardan uzak.
        /// </summary>
        public List<(float x, float z, float dx, float dz, float drop)> WindSpots(int count)
        {
            var all = new List<(float x, float z, float dx, float dz, float drop)>();
            for (var x = MinX + 4f; x < MaxX - 4f; x += 1.5f)
            for (var z = MinZ + 4f; z < MaxZ - 4f; z += 1.5f)
            {
                if (!Walkable(x, z) || !Landable(x, z)) continue;
                var h = Height(x, z);
                if (h < 4f || Regions.Any(r => Dist(x, z, r.X, r.Z) < r.Size * 0.5f + 3f)) continue;
                var ok = true;
                for (var a = 0; a < 8 && ok; a++) ok = Walkable(x + (float)Math.Cos(a * Math.PI / 4) * 1.2f, z + (float)Math.Sin(a * Math.PI / 4) * 1.2f);
                if (!ok) continue;
                for (var a = 0; a < 12; a++)
                {
                    float dx = (float)Math.Cos(a * Math.PI / 6), dz = (float)Math.Sin(a * Math.PI / 6);
                    // yakında yar, ileride inilecek geniş yer
                    var drop = h - Height(x + dx * 9f, z + dz * 9f);
                    if (drop <= 3f) continue;      // en ucuz eleme önce
                    // önü kara: süzülürken altında açık deniz değil ada görünür, karaya inilir
                    var dry = 0;
                    for (var r = 12f; r <= 30f; r += 3f) if (Landable(x + dx * r, z + dz * r) && Height(x + dx * r, z + dz * r) > SeaLevel + 0.1f) dry++;
                    if (dry < 5) continue;
                    // yol açık: yükselip ileri süzülen Okti yapıya, ağaca, yamaca takılmaz
                    var open = true;
                    for (var r = 0.5f; r <= 30f && open; r += Cell * 0.8f) open = GlideOver(x + dx * r, z + dz * r, h + 7f - r * 0.3f);
                    if (!open) continue;
                    all.Add((x, z, dx, dz, drop));
                }
            }
            var picked = new List<(float x, float z, float dx, float dz, float drop)>();
            // ilki köye en yakın (herkes erken bulur), ötekiler en yüksek yarlar
            var near = all.Where(s => s.drop > 4f).OrderBy(s => Dist(s.x, s.z, PlazaX, PlazaZ)).Take(1);
            foreach (var s in near.Concat(all.OrderByDescending(s => s.drop)))
            {
                if (picked.Count >= count) break;
                if (picked.All(p => Dist(p.x, p.z, s.x, s.z) > 24f)) picked.Add(s);
            }
            return picked;
        }

        /// <summary>Deniz (kıyıdaki ıslak kum şeridi dahil) ya da göl.</summary>
        private bool IsWater(float x, float z) => InLake(x, z) || Height(x, z) < 0.15f;

        /// <summary>Okti buraya yüzerek girebilir mi?</summary>
        public bool Swimmable(float x, float z)
        {
            var i = (int)Math.Round((x - MinX) / Cell);
            var j = (int)Math.Round((z - MinZ) / Cell);
            return i >= 0 && j >= 0 && i < _nx && j < _nz && _swim[j * _nx + i];
        }

        /// <summary>Su yüzeyinin yüksekliği (göl ya da deniz).</summary>
        public float WaterLevel(float x, float z) => InLake(x, z) ? Baked.Layout.Lake.Level : SeaLevel;

        /// <summary>Suyun derinliği (m; karada 0).</summary>
        public float WaterDepth(float x, float z) => Swimmable(x, z) ? Math.Max(0f, WaterLevel(x, z) - Height(x, z)) : 0f;

        /// <summary>En yakın yürünebilir nokta (dokunulan yer suya/binaya denk gelirse).</summary>
        public (float x, float z) NearestWalkable(float x, float z, float maxRadius = 8f)
        {
            if (Walkable(x, z)) return (x, z);
            for (var rad = Cell; rad <= maxRadius; rad += Cell)
            {
                var steps = Math.Max(8, (int)(rad * 8f));
                var bestD = float.MaxValue; (float, float) best = (float.NaN, float.NaN);
                for (var k = 0; k < steps; k++)
                {
                    var a = k * 2f * (float)Math.PI / steps;
                    var px = x + (float)Math.Cos(a) * rad; var pz = z + (float)Math.Sin(a) * rad;
                    if (!Walkable(px, pz)) continue;
                    var d = Dist(px, pz, x, z);
                    if (d < bestD) { bestD = d; best = (px, pz); }
                }
                if (!float.IsNaN(best.Item1)) return best;
            }
            return (float.NaN, float.NaN);
        }

        /// <summary>
        /// A* yol (8 yön, 0,5 m ızgara), görüş hattıyla sadeleştirilmiş ara noktalar. Başlangıç dahil değil, hedef dahil.
        /// Yol yoksa boş liste.
        /// </summary>
        public List<(float x, float z)> FindPath(float fx, float fz, float tx, float tz)
        {
            var result = new List<(float x, float z)>();
            var t = NearestWalkable(tx, tz);
            if (float.IsNaN(t.x)) return result;
            var f = NearestWalkable(fx, fz, 3f);
            if (float.IsNaN(f.x)) f = (fx, fz);
            int I(float x) => Clamp((int)Math.Round((x - MinX) / Cell), 0, _nx - 1);
            int J(float z) => Clamp((int)Math.Round((z - MinZ) / Cell), 0, _nz - 1);
            int si = I(f.x), sj = J(f.z), gi = I(t.x), gj = J(t.z);
            var start = sj * _nx + si; var goal = gj * _nx + gi;
            if (start == goal) { result.Add(t); return result; }

            var g = new Dictionary<int, float> { [start] = 0f };
            var came = new Dictionary<int, int>();
            var open = new SortedSet<(float f, int id)>(Comparer<(float f, int id)>.Create((a, b) => a.f != b.f ? a.f.CompareTo(b.f) : a.id.CompareTo(b.id)));
            open.Add((Heur(si, sj, gi, gj), start));
            var closed = new HashSet<int>();
            var found = false;
            while (open.Count > 0 && closed.Count < (_field != null ? 160000 : 40000))   // büyük ada: uzun yollar
            {
                var cur = open.Min; open.Remove(cur);
                if (cur.id == goal) { found = true; break; }
                if (!closed.Add(cur.id)) continue;
                int ci = cur.id % _nx, cj = cur.id / _nx;
                for (var dj = -1; dj <= 1; dj++)
                for (var di = -1; di <= 1; di++)
                {
                    if (di == 0 && dj == 0) continue;
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= _nx || nj >= _nz) continue;
                    var nid = nj * _nx + ni;
                    if (!_walk[nid] || closed.Contains(nid)) continue;
                    if (di != 0 && dj != 0 && (!_walk[cj * _nx + ni] || !_walk[nj * _nx + ci])) continue;   // köşe kesme
                    var step = (di != 0 && dj != 0 ? 1.4142f : 1f) * Cell;
                    var mx = MinX + ni * Cell; var mz = MinZ + nj * Cell;
                    if (PathDistance(mx, mz) > PathHalfWidth) step *= 1.7f;     // patikayı tercih et (yeni yollar var olanlara katılır)
                    var ng = g[cur.id] + step;
                    if (g.TryGetValue(nid, out var old) && old <= ng) continue;
                    g[nid] = ng; came[nid] = cur.id;
                    open.Add((ng + Heur(ni, nj, gi, gj), nid));
                }
            }
            if (!found) return result;

            var cells = new List<int>();
            for (var c = goal; c != start; c = came[c]) cells.Add(c);
            cells.Reverse();
            var pts = cells.Select(c => (MinX + (c % _nx) * Cell, MinZ + (c / _nx) * Cell)).ToList();
            pts[pts.Count - 1] = t;
            // sadeleştir: görüş hattı açıksa ara noktaları atla
            var from = f;
            var k2 = 0;
            while (k2 < pts.Count)
            {
                var far = k2;
                for (var m = pts.Count - 1; m > k2; m--)
                    if (LineWalkable(from.x, from.z, pts[m].Item1, pts[m].Item2)) { far = m; break; }
                result.Add(pts[far]);
                from = pts[far];
                k2 = far + 1;
            }
            return result;
        }

        private float Heur(int ai, int aj, int bi, int bj)
        {
            var dx = Math.Abs(ai - bi); var dz = Math.Abs(aj - bj);
            return (Math.Max(dx, dz) + 0.4142f * Math.Min(dx, dz)) * Cell;
        }

        /// <summary>
        /// İki nokta arası düz yürünebilir mi: çizginin geçtiği her hücreye bakılır, hücre köşesinden geçerken iki yanına da. Yarım hücrelik adımlarla
        /// bakılınca çizgi engelin köşesini kesiyor, arkadaş orada takılıp yolu yeniden arıyordu (28 Aralık 2026).
        /// </summary>
        public bool LineWalkable(float ax, float az, float bx, float bz)
        {
            double u = (ax - MinX) / Cell + 0.5, v = (az - MinZ) / Cell + 0.5, du = (bx - ax) / Cell, dv = (bz - az) / Cell;
            int i = (int)Math.Floor(u), j = (int)Math.Floor(v), si = du > 0 ? 1 : -1, sj = dv > 0 ? 1 : -1;
            var tu = Math.Abs(du) < 1e-9 ? double.MaxValue : ((du > 0 ? i + 1 : i) - u) / du; var tv = Math.Abs(dv) < 1e-9 ? double.MaxValue : ((dv > 0 ? j + 1 : j) - v) / dv;
            var su = Math.Abs(du) < 1e-9 ? double.MaxValue : 1 / Math.Abs(du); var sv = Math.Abs(dv) < 1e-9 ? double.MaxValue : 1 / Math.Abs(dv);
            while (true)
            {
                if (tu > 1 && tv > 1) return Open(i, j) || (i == (int)Math.Floor(u) && j == (int)Math.Floor(v));      // başladığı hücreye bakılmaz: arkadaş zaten orada
                if (Math.Abs(tu - tv) < 1e-4) { if (!Open(i + si, j) || !Open(i, j + sj)) return false; i += si; j += sj; tu += su; tv += sv; }
                else if (tu < tv) { i += si; tu += su; }
                else { j += sj; tv += sv; }
                if (!Open(i, j)) return false;
            }
        }
        private bool Open(int i, int j) => i >= 0 && j >= 0 && i < _nx && j < _nz && _walk[j * _nx + i];

        // ------------------------------------------------------------------ süsler

        /// <summary>Belirlenimci süs yerleşimi: kumsalda palmiye/kaya, çimende çalı/çiçek, patika boyunca fener, iskelede sandık/kayık.</summary>
        public List<PropSpot> Props() => new List<PropSpot>(_props);

        /// <summary>
        /// Yamaçtaki kaya ne kadar gömülür (27 Aralık 2026: yalnız ortası zemine değen kaya yar yüzünde havada duruyordu). Düz yerde 0; dikte alt kenarı
        /// zemine yaklaşana kadar, en çok boyunun %55'i.
        /// </summary>
        public float Bury(float x, float z, float size)
        {
            var low = Height(x, z); var y = low; var r = size * 0.35f;
            for (var k = 0; k < 8; k++) low = Math.Min(low, Height(x + r * (float)Math.Cos(k * Math.PI / 4), z + r * (float)Math.Sin(k * Math.PI / 4)));
            return Math.Max(0f, Math.Min(y - low - size * 0.12f, size * 0.55f));
        }

        /// <summary>Nesnenin altındaki zeminin dikliği (yükseklik farkı / en).</summary>
        public float Steep(float x, float z, float size)
        {
            var r = Math.Max(0.4f, size * 0.5f); float lo = float.MaxValue, hi = float.MinValue;
            for (var k = 0; k < 8; k++) { var h = Height(x + r * (float)Math.Cos(k * Math.PI / 4), z + r * (float)Math.Sin(k * Math.PI / 4)); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
            return (hi - lo) / (2f * r);
        }

        private List<PropSpot> BuildProps()
        {
            var list = new List<PropSpot>();
            var rng = new Random(Def.Seed * 131 + 17);
            bool Free(float x, float z, float gap)
            {
                if (PathDistance(x, z) < PathHalfWidth + 0.6f) return false;
                foreach (var r in Regions) if (Dist(x, z, r.X, r.Z) < r.Size * 0.75f + gap) return false;
                foreach (var p in list) if (Dist(x, z, p.X, p.Z) < Math.Max(p.Size, gap) + 0.6f) return false;
                return true;
            }
            void Scatter(string asset, int count, float size, Func<float, float, bool> where, float gap = 0.8f)
            {
                var placed = 0;
                for (var tries = 0; placed < count && tries < count * 60; tries++)
                {
                    var x = MinX + (float)rng.NextDouble() * (MaxX - MinX);
                    var z = MinZ + (float)rng.NextDouble() * (MaxZ - MinZ);
                    if (!where(x, z) || !Free(x, z, gap)) continue;
                    var s = size * (0.8f + (float)rng.NextDouble() * 0.45f);
                    list.Add(new PropSpot { Asset = asset, X = x, Z = z, Yaw = (float)rng.NextDouble() * 360f, Size = s });
                    placed++;
                }
            }
            bool Beach(float x, float z) { var c = Coast(x, z); var h = Height(x, z); return c > 0.86f && c < 0.97f && h > 0.1f; }
            bool Inland(float x, float z) => SurfaceAt(x, z) == Surface.Grass && Coast(x, z) < 0.85f;

            // patika boyunca fenerler (meydana yakın yarıda)
            foreach (var p in _paths)
            {
                var len = Dist(p.ax, p.az, p.bx, p.bz);
                if (len < 6f) continue;
                var k = 0.45f;
                var px = p.ax + (p.bx - p.ax) * k; var pz = p.az + (p.bz - p.az) * k;
                var nx = -(p.bz - p.az) / len; var nz = (p.bx - p.ax) / len;
                var lx = px + nx * (PathHalfWidth + 0.7f); var lz = pz + nz * (PathHalfWidth + 0.7f);
                if (Height(lx, lz) > 0.2f && Regions.All(r => Dist(lx, lz, r.X, r.Z) > r.Size * 0.75f) && list.All(q => Dist(q.X, q.Z, lx, lz) > 4f))
                    list.Add(new PropSpot { Asset = "p_lantern", X = lx, Z = lz, Yaw = 0f, Size = 0.7f });
            }
            // yoğunluk (kullanıcı isteği 15 Ekim 2026: daha çok ağaç, palmiye ve süs; modeller iPhone bütçesine göre hafif)
            Scatter("palm", 26, 2.2f, Beach, 2.2f);
            Scatter("palm", 12, 2.0f, Inland, 2.6f);
            Scatter("p_tree", 14, 2.4f, Inland, 2.6f);
            Scatter("p_rock", 16, 1.4f, (x, z) => Beach(x, z) || SurfaceAt(x, z) == Surface.Rock);
            Scatter("p_bush", 24, 1.2f, Inland);
            Scatter("p_flowers", 26, 1.0f, Inland, 0.6f);
            Scatter("p_fence", 6, 1.6f, Inland, 2f);
            Scatter("p_boat", 2, 2.0f, (x, z) => { var c = Coast(x, z); return c > 0.9f && c < 0.97f && Height(x, z) > 0.05f; }, 4f);
            var pier = Regions.FirstOrDefault(r => r.Water);
            if (pier != null)
            {
                var (dx, dz) = Door(pier);
                list.Add(new PropSpot { Asset = "p_crates", X = dx + 2.2f, Z = dz + 0.4f, Yaw = 200f, Size = 1.3f });
                list.Add(new PropSpot { Asset = "p_sign", X = PlazaX + 2.2f, Z = PlazaZ + 1.6f, Yaw = 190f, Size = 0.9f });
            }
            return list;
        }

        // ------------------------------------------------------------------ yardımcılar

        private static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        private static float Lerp(float a, float b, float t) => a + (b - a) * (t < 0f ? 0f : t > 1f ? 1f : t);
        public static float SmoothStep(float edge0, float edge1, float x)
        {
            var t = (x - edge0) / (edge1 - edge0);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }
        public static float Dist(float ax, float az, float bx, float bz) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

        private static float SegmentDistance(float px, float pz, float ax, float az, float bx, float bz)
        {
            var vx = bx - ax; var vz = bz - az;
            var l2 = vx * vx + vz * vz;
            var t = l2 <= 1e-6f ? 0f : ((px - ax) * vx + (pz - az) * vz) / l2;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return Dist(px, pz, ax + vx * t, az + vz * t);
        }

        /// <summary>Değer gürültüsü (0..1), tohumla belirlenimci.</summary>
        private float Noise(float x, float z)
        {
            var x0 = (int)Math.Floor(x); var z0 = (int)Math.Floor(z);
            var fx = x - x0; var fz = z - z0;
            var u = fx * fx * (3f - 2f * fx); var v = fz * fz * (3f - 2f * fz);
            var a = Hash(x0, z0); var b = Hash(x0 + 1, z0); var c = Hash(x0, z0 + 1); var d = Hash(x0 + 1, z0 + 1);
            return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
        }

        private float Hash(int x, int z)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + z * 668265263 + Def.Seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }
}
