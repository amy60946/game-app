using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    public enum PlantKind { Fern, TallGrass, Lupin, Daisy, Poppy, Broadleaf, Reed, Shrub, Clover, Bluebell, Marigold, Clod, SnowTuft, SnowStone, SnowSprig, SnowDrift }

    /// <summary>Tek bitki öbeği: yer (ada metresi), yön (derece), boy çarpanı, ton (0..1; renk çeşidi).</summary>
    public struct Plant
    {
        public PlantKind Kind;
        public float X, Z, Yaw, Scale, Tone;
    }

    /// <summary>
    /// Adanın bitki örtüsü (22 Aralık 2026, kullanıcı: "bitkiler, boyları, renkleri, çeşitliliği"): çimle ağaç arasındaki eksik kat.
    /// Yer türüne göre: ağaç altı → eğrelti ve iri yaprak, patika kenarı → uzun ot ve papatya (yolu çerçeveler, üstüne taşmaz),
    /// açık çayır → öbek öbek acı bakla, gelincik, papatya, göl kıyısı → saz. Yalnız yerleşim kuralı burada (testli); çizim World/Undergrowth.
    /// Hep aynı yerde aynı bitki: tohum ızgaradan gelir, kayıt gerekmez.
    /// </summary>
    public sealed class Flora
    {
        /// <summary>Parça kenarı (m): çizim bu kareler hâlinde kurulur ve bırakılır.</summary>
        public const float Chunk = 12f;
        /// <summary>Izgara gözü (m): göz başına en çok bir bitki.</summary>
        public const float Cell = 0.75f;
        public const int PerSide = (int)(Chunk / Cell);
        /// <summary>Yola değmeyen en az açıklık (m); uzun bitkiler biraz daha geride durur ki görüş açık kalsın.</summary>
        public const float PathClear = 0.85f, PathClearTall = 1.2f;

        private readonly IslandTerrain _t;
        private readonly Dictionary<long, List<(float x, float z)>> _trees = new Dictionary<long, List<(float, float)>>();
        private readonly List<(float x, float z, float r)> _keep = new List<(float, float, float)>();
        private const float TreeGrid = 8f;

        public Flora(IslandTerrain terrain)
        {
            _t = terrain;
            foreach (var p in terrain.Props())
            {
                if (p.Asset == "p_campfire") KeepClear(p.X, p.Z, 3f);
                else if (p.Asset == "p_sign" || p.Asset == "p_crab" || p.Asset == "p_starfish") KeepClear(p.X, p.Z, 1.2f);
                if (!IsTree(p.Asset)) continue;
                var key = Key((int)Math.Floor(p.X / TreeGrid), (int)Math.Floor(p.Z / TreeGrid));
                if (!_trees.TryGetValue(key, out var list)) _trees[key] = list = new List<(float, float)>();
                list.Add((p.X, p.Z));
            }
            foreach (var r in terrain.Regions)
            {
                var (dx, dz) = terrain.Door(r);
                KeepClear(dx, dz, 3f);
            }
            var hut = Gathering.HutSite(terrain);
            KeepClear(hut.x, hut.z, 4.5f);
            foreach (var r in terrain.Regions) Skirt(r);
        }

        private readonly List<Plant> _skirt = new List<Plant>();

        /// <summary>Yapı dibindeki bitkiler (yürünmez tabanın içinde, duvarla sınırı arasında).</summary>
        public IReadOnlyList<Plant> SkirtPlants => _skirt;

        // Yapının dibi çıplak durmasın (25 Aralık 2026): modele işlenmiş iri çiçeklerin yerine adanın kendi bitkileri, duvar boyunca. Kapı önü açık kalır.
        private void Skirt(RegionDef r)
        {
            if (r.Water) return;
            var tower = r.Id == "region_lighthouse"; if (!tower && (r.Foot == null || r.Foot.Length < 3 || r.Id == "region_game_hut")) return;
            float a = r.Yaw * (float)Math.PI / 180f, sin = (float)Math.Sin(a), cos = (float)Math.Cos(a); const float inset = 0.36f;
            void Put(float side, float fwd, int n)
            {
                var roll = Hash(n * 7 + 3, (int)(r.X * 3f) + n); if (roll > 0.80f) return;
                side += (Hash(n, 41) - 0.5f) * 0.34f; fwd += (Hash(41, n) - 0.5f) * 0.34f;
                float x = r.X + side * cos - fwd * sin, z = r.Z - side * sin - fwd * cos;
                if (_t.PathDistance(x, z) < 0.35f || _t.Height(x, z) < 0.35f) return;
                var k = Hash(n + 13, n * 3 + (int)r.Z);
                var kind = k < 0.24f ? PlantKind.Fern : k < 0.46f ? PlantKind.Broadleaf : k < 0.72f ? PlantKind.TallGrass : k < 0.82f ? PlantKind.Lupin : k < 0.92f ? PlantKind.Daisy : PlantKind.Clover;
                _skirt.Add(new Plant { Kind = kind, X = x, Z = z, Yaw = Hash(n, n + 5) * 360f, Scale = 0.62f + 0.34f * Hash(n + 29, 7), Tone = Hash(7, n + 31) });
            }
            var i = 0;
            if (tower)
            {
                var rad = r.Size * 0.5f * 0.86f;
                for (var g = 40f; g <= 320f; g += 15f) Put(rad * (float)Math.Sin(g * Math.PI / 180.0), rad * (float)Math.Cos(g * Math.PI / 180.0), i++);
                return;
            }
            float w = r.Foot[0] - inset, f = r.Foot[1] - inset, b = r.Foot[2] - inset;
            for (var y = -b; y <= f; y += 0.72f) { Put(-w, y, i++); Put(w, y, i++); }
            for (var q = -w + 0.6f; q < w - 0.3f; q += 0.72f) { Put(q, -b, i++); if (Math.Abs(q) > w * 0.58f) Put(q, f, i++); else i++; }
        }

        private static bool IsTree(string a) => a != null && a != "t_bush" && a.StartsWith("t_", StringComparison.Ordinal);

        private static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        /// <summary>Boş kalacak yer (toplanacak eşya, posta kutusu, pano…): çocuk aradığını otların arasında aramasın.</summary>
        public void KeepClear(float x, float z, float radius) => _keep.Add((x, z, radius));

        /// <summary>Ağaç gölgesi 0..1: yakındaki gövdelerin sayısı ve uzaklığından.</summary>
        public float Shade(float x, float z)
        {
            const float reach = 7f;
            var s = 0f;
            int ci = (int)Math.Floor(x / TreeGrid), cj = (int)Math.Floor(z / TreeGrid);
            for (var j = cj - 1; j <= cj + 1; j++)
            for (var i = ci - 1; i <= ci + 1; i++)
            {
                if (!_trees.TryGetValue(Key(i, j), out var list)) continue;
                foreach (var (tx, tz) in list)
                {
                    float dx = tx - x, dz = tz - z; var d2 = dx * dx + dz * dz;
                    if (d2 < reach * reach) s += 1f - (float)Math.Sqrt(d2) / reach;
                }
            }
            return Math.Min(1f, s / 1.3f);
        }

        /// <summary>Bir parçanın bitkileri; <paramref name="into"/> temizlenmez.</summary>
        public void Fill(int ci, int cj, List<Plant> into)
        {
            for (var j = 0; j < PerSide; j++)
            for (var i = 0; i < PerSide; i++)
                if (TryPlant(ci * PerSide + i, cj * PerSide + j, out var p)) into.Add(p);
            foreach (var s in _skirt)
                if ((int)Math.Floor(s.X / Chunk) == ci && (int)Math.Floor(s.Z / Chunk) == cj) into.Add(s);
        }

        /// <summary>Izgara gözündeki bitki (yoksa false).</summary>
        public bool TryPlant(int gx, int gz, out Plant plant)
        {
            plant = default;
            var roll = Hash(gx, gz);
            if (roll > 0.92f) return false;                              // en sık yerde bile boşluk kalır
            var x = (gx + 0.5f + (Hash(gx + 71, gz) - 0.5f) * 0.9f) * Cell;
            var z = (gz + 0.5f + (Hash(gz, gx + 19) - 0.5f) * 0.9f) * Cell;
            var h = _t.Height(x, z);
            if (h < 0.35f) return false;
            var path = _t.PathDistance(x, z);
            if (path < PathClear) return Clod(gx, gz, x, z, path, out plant);

            if (h > 10f && _t.MixAt(x, z).Snow > 0.3f) return Snowy(gx, gz, x, z, roll, path, out plant);
            var lake = LakeEdge(x, z);                                   // kıyıdan karaya uzaklık (m), göl yoksa sonsuz
            if (lake < 0.15f) return false;
            var shade = Shade(x, z);
            var edge = Smooth(3.0f, 1.3f, path);
            var meadow = Smooth(0.46f, 0.7f, Noise(x * 0.075f + 3f, z * 0.075f + 11f));
            var clump = 0.3f + 1.0f * Smooth(0.3f, 0.7f, Noise(x * 0.36f + 57f, z * 0.36f));    // öbek öbek: her yere serpilmiş durmasın
            var d = 0.10f + shade * 0.62f + edge * 0.40f + meadow * 0.55f;
            var shore = lake < 2.4f ? Smooth(2.4f, 1.0f, lake) : 0f;
            d = Math.Max(d * clump, shore * 0.75f * (0.5f + 0.5f * clump));
            d *= Village(x, z);
            // çan çiçeği ve turuncu çiçek tarlaları (zemin maskesiyle aynı yerler): uzakta da boya değil gerçek çiçek görünür
            float bell = _t.Bluebell(x, z), orange = _t.OrangeFlower(x, z);
            var field = path > PathClearTall && shore <= 0f && Math.Max(bell, orange) > 0.12f && roll < Math.Min(0.88f, Math.Max(bell, orange) * 1.5f);
            var carpet = !field && roll > d;                                       // ağaç altında boş kalan yer yonca halısıyla dolar: koyu, sık orman zemini
            if (carpet && (shade < 0.30f || roll > 0.25f + shade * 0.75f)) return false;

            foreach (var (kx, kz, kr) in _keep)
            {
                float dx = x - kx, dz = z - kz;
                if (dx * dx + dz * dz < kr * kr) return false;
            }
            var mix = _t.MixAt(x, z);
            if (mix.Sand > 0.35f || mix.Path > 0.12f || mix.Rock > 0.4f || mix.Snow > 0.3f || mix.Water > 0.05f) return false;
            if (_t.BuildingAt(x, z) != null || _t.OnPlatform(x, z) || _t.InLake(x, z)) return false;

            var pick = Hash(gx - 31, gz + 47);
            var kind = Pick(x, z, pick, shade, edge, shore);
            if (carpet) kind = PlantKind.Clover;
            else if (field) kind = bell >= orange ? PlantKind.Bluebell : PlantKind.Marigold;
            if (kind == PlantKind.Shrub && (path < 1.9f || Hash(gx - 31, gz + 47) < 0.90f && TooClose(gx, gz))) kind = PlantKind.TallGrass;
            if ((kind == PlantKind.Lupin || kind == PlantKind.Reed || kind == PlantKind.Fern) && path < PathClearTall) kind = PlantKind.Daisy;
            var size = Hash(gx + 5, gz - 13);
            plant = new Plant
            {
                Kind = kind, X = x, Z = z, Yaw = Hash(gx - 7, gz - 7) * 360f,
                Scale = (0.72f + 0.62f * size * size + 0.12f * shade) * (path < 1.6f ? 0.85f : 1f),   // çoğu orta boy, arada iri
                Tone = Hash(gx + 97, gz + 3),
            };
            return true;
        }

        /// <summary>Çalılar iç içe girmesin: 4×4 gözde yalnız biri çalı olabilir.</summary>
        private static bool TooClose(int gx, int gz) => (gx & 3) != (int)(Hash(gx >> 2, gz >> 2) * 3.99f) || (gz & 3) != (int)(Hash(gz >> 2, (gx >> 2) + 9) * 3.99f);

        /// <summary>Toprak patikanın üstündeki kesekler ve çakıllar: seyrek, alçak, çoğu kenara yakın (basılınca engel değil).</summary>
        private bool Clod(int gx, int gz, float x, float z, float path, out Plant plant)
        {
            plant = default; if (Hash(gx + 23, gz - 61) > 0.10f + 0.34f * Smooth(0.1f, 0.8f, path)) return false;
            foreach (var (kx, kz, kr) in _keep) { float dx = x - kx, dz = z - kz; if (dx * dx + dz * dz < kr * kr) return false; }
            var mix = _t.MixAt(x, z); if (mix.Path < 0.35f || mix.Water > 0.02f || mix.Snow > 0.3f || _t.OnPlatform(x, z) || _t.BuildingAt(x, z) != null) return false;
            plant = new Plant { Kind = PlantKind.Clod, X = x, Z = z, Yaw = Hash(gx - 7, gz - 7) * 360f, Scale = 0.6f + 0.7f * Hash(gx + 5, gz - 13), Tone = Hash(gx + 97, gz + 3) };
            return true;
        }

        /// <summary>Karlı tepe (23 Aralık 2026, kullanıcı: "kar bazında detaylara sahip olsun"): karın içinden çıkan kuru ot, kar başlıklı taş, kırmızı
        /// meyveli dal, rüzgârın yığdığı kar dalgası. Öbek öbek ve seyrek: bembeyaz açıklık kalır, yürünen yer boş.</summary>
        private bool Snowy(int gx, int gz, float x, float z, float roll, float path, out Plant plant)
        {
            plant = default;
            var clump = Smooth(0.34f, 0.72f, Noise(x * 0.31f + 21f, z * 0.31f + 5f));
            if (roll > (0.16f + 0.62f * clump) * (0.4f + 0.6f * Village(x, z))) return false;
            foreach (var (kx, kz, kr) in _keep) { float dx = x - kx, dz = z - kz; if (dx * dx + dz * dz < kr * kr) return false; }
            var mix = _t.MixAt(x, z); if (mix.Path > 0.12f || mix.Rock > 0.55f || mix.Water > 0.02f || _t.OnPlatform(x, z) || _t.BuildingAt(x, z) != null) return false;
            var pick = Hash(gx - 31, gz + 47); var kind = pick < 0.40f ? PlantKind.SnowTuft : pick < 0.62f ? PlantKind.SnowDrift : PlantKind.SnowStone;
            if (path > 1.6f && pick > 0.82f && ((gx + gz) & 1) == 0) kind = PlantKind.SnowSprig;      // iri dal: yan yana iki tane olmaz
            var size = Hash(gx + 5, gz - 13);
            plant = new Plant { Kind = kind, X = x, Z = z, Yaw = kind == PlantKind.SnowDrift ? 28f + 26f * Hash(gx - 7, gz - 7) : Hash(gx - 7, gz - 7) * 360f, Scale = 0.70f + 0.75f * size * size, Tone = Hash(gx + 97, gz + 3) };
            return true;
        }

        private static PlantKind Pick(float x, float z, float pick, float shade, float edge, float shore)
        {
            if (shore > 0.3f) return pick < 0.6f ? PlantKind.Reed : PlantKind.TallGrass;
            if (shade > 0.42f)
                return pick < 0.48f ? PlantKind.Fern : pick < 0.68f ? PlantKind.Broadleaf : pick < 0.77f ? PlantKind.TallGrass : pick < 0.85f ? PlantKind.Shrub : pick < 0.94f ? PlantKind.Bluebell : PlantKind.Lupin;
            // çiçekler tek tek değil, tür tür öbeklenir
            var s = Noise(x * 0.13f + 40f, z * 0.13f + 9f);
            var flower = s < 0.38f ? PlantKind.Daisy : s < 0.5f ? PlantKind.Poppy : s < 0.66f ? PlantKind.Lupin : s < 0.72f ? PlantKind.Marigold : PlantKind.Daisy;
            if (edge > 0.4f) return pick < 0.52f ? PlantKind.TallGrass : pick < 0.84f ? flower : pick < 0.92f ? PlantKind.Shrub : PlantKind.Fern;
            return pick < 0.34f ? PlantKind.TallGrass : pick < 0.86f ? flower : pick < 0.95f ? PlantKind.Shrub : PlantKind.Broadleaf;
        }

        /// <summary>Yapıların çevresi bakımlı bahçe gibi seyrek kalır (kapı, tabela, eylem yeri okunur).</summary>
        private float Village(float x, float z)
        {
            var k = 1f;
            foreach (var r in _t.Regions)
            {
                if (r.Water) continue;
                float dx = x - r.X, dz = z - r.Z; var d = (float)Math.Sqrt(dx * dx + dz * dz) - r.Size * 0.5f;
                if (d < 7f) k = Math.Min(k, 0.3f + 0.7f * Smooth(1.5f, 7f, d));
            }
            return k;
        }

        private float LakeEdge(float x, float z)
        {
            var st = _t.Stream; var brook = st == null ? 1000f : st.Edge(x, z) - 0.10f;      // dere boyu da su kıyısıdır: saz, eğrelti
            return Math.Min(brook, LakeOnly(x, z));
        }

        private float LakeOnly(float x, float z)
        {
            var lake = _t.Baked?.Layout?.Lake;
            if (lake == null) return 1000f;
            float dx = x - lake.X, dz = z - lake.Z; var d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d > lake.R + 8f) return 1000f;
            return d - _t.LakeShore((float)Math.Atan2(dz, dx));
        }

        private static float Smooth(float a, float b, float v)
        {
            var t = (v - a) / (b - a); t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }

        internal static float Hash(int x, int z)
        {
            unchecked
            {
                var h = (uint)(x * 73856093 ^ z * 19349663);
                h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        internal static float Noise(float x, float z)
        {
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            float a = Hash(ix + 500, iz) * (1f - fx) + Hash(ix + 501, iz) * fx;
            float b = Hash(ix + 500, iz + 1) * (1f - fx) + Hash(ix + 501, iz + 1) * fx;
            return a * (1f - fz) + b * fz;
        }
    }
}
