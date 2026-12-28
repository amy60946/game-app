using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Pişmiş ada ızgarası (v6, 22 Ekim 2026; art/code3d/v6/bake_game.py → Resources/Data/island_v6.bytes).
    /// Onaylı taslağın yükseklik haritası 0,5 m adımla; yüzey katmanları 0..1 (kum, patika, kar, kaya, göl).
    /// Biçim: "PV6" + sürüm bayt, nx, nz (int32), x0, z0, step (float32), yükseklik int16 cm (nx·nz), katmanlar × uint8 (nx·nz). Küçük sonlu.
    /// Sürüm 1: 5 katman; sürüm 2 (22 Ekim 2026): + mavi çan çiçeği ve turuncu çiçek yoğunluğu (oyunda 3B çiçek öbekleri).
    /// </summary>
    public sealed class BakedField
    {
        public readonly int Nx, Nz;
        public readonly float X0, Z0, Step;
        private readonly float[] _h;
        private readonly byte[][] _layers;
        public const float SeaFloor = -7f;

        public enum Layer { Sand = 0, Path = 1, Snow = 2, Rock = 3, Lake = 4, Bluebell = 5, Orange = 6 }

        public float X1 => X0 + (Nx - 1) * Step;
        public float Z1 => Z0 + (Nz - 1) * Step;

        public BakedField(int nx, int nz, float x0, float z0, float step, float[] heights, byte[][] layers)
        {
            Nx = nx; Nz = nz; X0 = x0; Z0 = z0; Step = step; _h = heights; _layers = layers;
        }

        public static BakedField Parse(byte[] data)
        {
            if (data == null || data.Length < 24 || data[0] != (byte)'P' || data[1] != (byte)'V' || data[2] != (byte)'6')
                throw new FormatException("island_v6.bytes biçimi tanınmadı");
            var nx = BitConverter.ToInt32(data, 4); var nz = BitConverter.ToInt32(data, 8);
            var x0 = BitConverter.ToSingle(data, 12); var z0 = BitConverter.ToSingle(data, 16); var step = BitConverter.ToSingle(data, 20);
            var n = nx * nz;
            var count = data[3] >= 2 ? 7 : 5;
            if (nx < 2 || nz < 2 || data.Length < 24 + n * 2 + n * count) throw new FormatException("island_v6.bytes eksik");
            var h = new float[n];
            for (var i = 0; i < n; i++) h[i] = BitConverter.ToInt16(data, 24 + i * 2) / 100f;
            var layers = new byte[count][];
            var off = 24 + n * 2;
            for (var k = 0; k < count; k++) { layers[k] = new byte[n]; Buffer.BlockCopy(data, off + k * n, layers[k], 0, n); }
            return new BakedField(nx, nz, x0, z0, step, h, layers);
        }

        private bool Cell(float x, float z, out int i, out int j, out float tx, out float tz)
        {
            var fi = (x - X0) / Step; var fj = (z - Z0) / Step;
            i = (int)Math.Floor(fi); j = (int)Math.Floor(fj);
            tx = fi - i; tz = fj - j;
            if (i < 0 || j < 0 || i >= Nx - 1 || j >= Nz - 1) return false;
            return true;
        }

        /// <summary>
        /// Zemin karesi hangi köşegenden bölünür: iki karşı köşesi birbirine yakın yükseklikte olandan (true: 00–11). Hep aynı köşegenle
        /// bölününce çapraz giden yar dibi testere dişi gibi sivri üçgenlere ayrılıyordu (28 Aralık 2026).
        /// </summary>
        public static bool Slash(float h00, float h10, float h01, float h11) => Math.Abs(h00 - h11) < Math.Abs(h10 - h01);

        public float Height(float x, float z)
        {
            if (!Cell(x, z, out var i, out var j, out var tx, out var tz)) return SeaFloor;
            var a = j * Nx + i;
            return (_h[a] * (1 - tx) + _h[a + 1] * tx) * (1 - tz) + (_h[a + Nx] * (1 - tx) + _h[a + Nx + 1] * tx) * tz;
        }

        /// <summary>Yüksekliği değiştirilmiş kopya (dere yatağı gibi); yüzey katmanları aynı kalır.</summary>
        public BakedField Reshape(Func<float, float, float, float> f)
        {
            var h = (float[])_h.Clone();
            for (var j = 0; j < Nz; j++) for (var i = 0; i < Nx; i++) h[j * Nx + i] = f(X0 + i * Step, Z0 + j * Step, h[j * Nx + i]);
            return new BakedField(Nx, Nz, X0, Z0, Step, h, _layers);
        }

        /// <summary>
        /// Yar dibinde tek köşenin yarattığı sivri kum piramitleri (28 Aralık 2026): iki ızgara adımından dar uçlar çevresinin boyuna iner.
        /// Yarın kendisi, düzlükler ve yumuşak tepeler değişmez.
        /// </summary>
        public BakedField Blunt(float keep = 0.2f)
        {
            var open = Around(Around(_h, true), false); var h = (float[])_h.Clone();
            for (var i = 0; i < h.Length; i++) h[i] = open[i] + Math.Min(h[i] - open[i], keep);
            return new BakedField(Nx, Nz, X0, Z0, Step, h, _layers);
        }

        private float[] Around(float[] h, bool low)
        {
            var o = new float[h.Length];
            for (var j = 0; j < Nz; j++)
            for (var i = 0; i < Nx; i++)
            {
                var v = h[j * Nx + i];
                for (var b = Math.Max(0, j - 1); b <= Math.Min(Nz - 1, j + 1); b++) for (var a = Math.Max(0, i - 1); a <= Math.Min(Nx - 1, i + 1); a++) { var w = h[b * Nx + a]; if (low ? w < v : w > v) v = w; }
                o[j * Nx + i] = v;
            }
            return o;
        }

        public float Get(Layer layer, float x, float z)
        {
            if ((int)layer >= _layers.Length || !Cell(x, z, out var i, out var j, out var tx, out var tz)) return 0f;
            var l = _layers[(int)layer]; var a = j * Nx + i;
            return ((l[a] * (1 - tx) + l[a + 1] * tx) * (1 - tz) + (l[a + Nx] * (1 - tx) + l[a + Nx + 1] * tx) * tz) / 255f;
        }
    }

    /// <summary>Pişmiş süs (island_v6.json "props"): tür, konum, taban yüksekliği, dönüş (°), ölçek ya da taban genişliği (fp).</summary>
    public sealed class BakedProp
    {
        [JsonProperty("a")] public string Asset;
        [JsonProperty("x")] public float X;
        [JsonProperty("z")] public float Z;
        [JsonProperty("y")] public float Y;
        [JsonProperty("r")] public float Yaw;
        [JsonProperty("s")] public float S = 1f;
        [JsonProperty("fp")] public int Fp;          // 1: S = taban genişliği (eski modeller), 0: S = ölçek (v6 modelleri gerçek ölçüde)
    }

    /// <summary>island_v6.json: meydan, patikalar (çoklu çizgi), göl, açık ada, karlı patika, süsler.</summary>
    public sealed class BakedLayout
    {
        public sealed class LakeDef
        {
            [JsonProperty("x")] public float X;
            [JsonProperty("z")] public float Z;
            [JsonProperty("r")] public float R;
            [JsonProperty("level")] public float Level;
        }

        [JsonProperty("plaza")] public float[] Plaza = { 0f, 0f };
        [JsonProperty("paths")] public List<List<float[]>> Paths = new List<List<float[]>>();
        /// <summary>Pişirmeden sonra eklenen patikalar (GB20-7: taşınan bahçe/festival kapıları): zemin dokusuna ayrıca boyanır
        /// (art/scripts/paint_paths.py), yürüme ağına ve yüzey karışımına (çimen yok) çalışırken katılır.</summary>
        [JsonProperty("extra_paths")] public List<List<float[]>> ExtraPaths = new List<List<float[]>>();
        [JsonProperty("lake")] public LakeDef Lake;
        [JsonProperty("props")] public List<BakedProp> Props = new List<BakedProp>();
        [JsonProperty("spots")] public Dictionary<string, float[]> Spots = new Dictionary<string, float[]>();
        [JsonProperty("snow_path")] public List<float[]> SnowPath = new List<float[]>();

        /// <summary>
        /// Karlı patika halat noktaları (taslak island_v6.trail_poles ile aynı): her ~3,5 m'de iki yanda direk (eksenden 2,25 m),
        /// kayak alanı içindekiler hariç (bake_game.py). Yan başına sıralı (x, z) listesi; ardışık noktalar arası 6 m'den uzunsa halat yok.
        /// </summary>
        public List<List<float[]>> RopeSides()
        {
            var sides = new List<List<float[]>> { new List<float[]>(), new List<float[]>() };
            for (var s = 0; s + 1 < SnowPath.Count; s++)
            {
                float ax = SnowPath[s][0], az = SnowPath[s][1], bx = SnowPath[s + 1][0], bz = SnowPath[s + 1][1];
                var len = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                if (len < 1e-3f) continue;
                float dx = (bx - ax) / len, dz = (bz - az) / len, sx = -dz, sz = dx;
                var n = Math.Max(1, (int)(len / 3.5f));
                for (var i = 0; i < n; i++)
                for (var k = 0; k < 2; k++)
                {
                    var sg = k == 0 ? -1f : 1f;
                    var t = len * (i + 0.5f) / n;
                    var px = ax + dx * t + sx * sg * 2.25f; var pz = az + dz * t + sz * sg * 2.25f;
                    if (Math.Sqrt((px + 38f) * (px + 38f) + (pz - 40f) * (pz - 40f)) < 6.5) { sides[k].Add(null); continue; }   // kayak alanı: halat kopar
                    sides[k].Add(new[] { px, pz });
                }
            }
            return sides;
        }

        public static BakedLayout Parse(string json) => JsonConvert.DeserializeObject<BakedLayout>(json) ?? new BakedLayout();
    }

    /// <summary>Pişmiş ada: ızgara + yerleşim.</summary>
    public sealed class BakedIsland
    {
        public BakedField Field;
        public BakedLayout Layout;
        /// <summary>Gölden denize inen dere (yatağı ızgaraya yüklerken kazılır); gölü olmayan adada yok.</summary>
        public Stream Stream;

        public static BakedIsland Load(byte[] field, string layoutJson)
        {
            var b = new BakedIsland { Field = BakedField.Parse(field), Layout = BakedLayout.Parse(layoutJson) };
            var raw = b.Field; b.Field = raw.Blunt();
            foreach (var p in b.Layout.Props) p.Y -= raw.Height(p.X, p.Z) - b.Field.Height(p.X, p.Z);      // ucu alınan yerdeki çalı da onunla iner
            if (b.Layout.Lake != null && b.Layout.Lake.R > 0f) { b.Stream = new Stream(); b.Field = TemplePath.Smooth(b.Stream.Carve(b.Field)); }
            return b;
        }
    }

    /// <summary>v6 modellerinin gerçek boyu (Data/env_v6_sizes.json; art/code3d/v6/measure_sizes.py). Sayı olmayan alanlar atlanır.</summary>
    public static class EnvSizes
    {
        public static Dictionary<string, float> Parse(string json)
        {
            var d = new Dictionary<string, float>();
            if (string.IsNullOrWhiteSpace(json)) return d;
            try
            {
                var o = Newtonsoft.Json.Linq.JObject.Parse(json);
                foreach (var kv in o)
                    if (kv.Value.Type == Newtonsoft.Json.Linq.JTokenType.Float || kv.Value.Type == Newtonsoft.Json.Linq.JTokenType.Integer)
                        d[kv.Key] = (float)kv.Value;
            }
            catch (JsonException) { }
            return d;
        }
    }
}
