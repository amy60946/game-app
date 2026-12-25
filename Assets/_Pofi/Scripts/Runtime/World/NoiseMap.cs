using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Zemin ve ağaç kabuğunun ortak gürültü dokusu (22 Aralık 2026): kenarları birleşen 256 px resim, _PofiNoise. Gölgelendiricide piksel başına
    /// onlarca hesap yerine tek okuma; uzakta mip kendiliğinden yumuşatır. r: 8, g: 28, b: 80, a: 16 göz / karo.
    /// </summary>
    public static class NoiseMap
    {
        private static Texture2D _tex;
        private static readonly int Id = Shader.PropertyToID("_PofiNoise");

        public static void Ensure()
        {
            if (_tex == null)
            {
                const int n = 256;
                var r = Layer(n, 8, 1); var g = Layer(n, 28, 2); var b = Layer(n, 80, 3); var a = Layer(n, 16, 4);
                var px = new Color32[n * n];
                for (var i = 0; i < px.Length; i++) px[i] = new Color32(r[i], g[i], b[i], a[i]);
                _tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "PofiNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 2 };
                _tex.SetPixels32(px); _tex.Apply(true, true);
            }
            Shader.SetGlobalTexture(Id, _tex);
            // kabuk, tahta, çimen ve bitki resimleri (art/gercekci/model: kabuk.py, cimen.py, bitki.py): bütün ada aynılarını kullanır
            if (_wood == null)
            {
                _wood = new Texture2D[Surfaces.Length];
                for (var i = 0; i < Surfaces.Length; i++) _wood[i] = Resources.Load<Texture2D>(Surfaces[i].File);
            }
            for (var i = 0; i < Surfaces.Length; i++) if (_wood[i] != null) Shader.SetGlobalTexture(Surfaces[i].Name, _wood[i]);
        }

        private static readonly (string Name, string File)[] Surfaces = { ("_PofiBark", "Nature/bark"), ("_PofiBarkN", "Nature/bark_n"), ("_PofiWood", "Nature/wood"), ("_PofiWoodN", "Nature/wood_n"), ("_PofiTel", "Nature/tel"), ("_PofiKumas", "Nature/kumas"), ("_PofiOrgu", "Nature/orgu"), ("_PofiHalat", "Nature/halat"), ("_PofiTas", "Nature/tas"), ("_PofiOt", "Nature/grass"), ("_PofiOtN", "Nature/grass_n"), ("_PofiBitki", "Env/leaf_flora"), ("_PofiBitkiN", "Nature/leaf_flora_n") };
        private static Texture2D[] _wood;

        private static byte[] Layer(int n, int cells, int seed)
        {
            var rnd = new System.Random(seed * 7919); var v = new float[cells * cells];
            for (var i = 0; i < v.Length; i++) v[i] = (float)rnd.NextDouble();
            var o = new byte[n * n];
            for (var y = 0; y < n; y++)
            {
                var fy = y * cells / (float)n; var cy = (int)fy; fy -= cy; fy = fy * fy * (3f - 2f * fy); int r0 = cy * cells, r1 = (cy + 1) % cells * cells;
                for (var x = 0; x < n; x++)
                {
                    var fx = x * cells / (float)n; var cx = (int)fx; fx -= cx; fx = fx * fx * (3f - 2f * fx); var c1 = (cx + 1) % cells;
                    o[y * n + x] = (byte)(255f * Mathf.Lerp(Mathf.Lerp(v[r0 + cx], v[r0 + c1], fx), Mathf.Lerp(v[r1 + cx], v[r1 + c1], fx), fy));
                }
            }
            return o;
        }
    }
}
