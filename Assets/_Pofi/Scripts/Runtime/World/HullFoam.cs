using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Yüzen teknenin su çizgisi (28 Aralık 2026): gövdenin suya girdiği yerde köpük, altında koyu yansıma, arkasında kısa iz. Tekne suyun
    /// üstünde duruyor gibi görünmesin. Ağ ve malzeme bütün teknelerde ortaktır; tekne sallanırken köpük su yüzünde düz kalır.
    /// </summary>
    public sealed class HullFoam : MonoBehaviour
    {
        /// <summary>Alacakaranlıkta köpük de kararır (0 gündüz, 1 en koyu).</summary>
        public static void Dusk(float k) { _tint = Color.Lerp(Color.white, new Color(0.60f, 0.54f, 0.68f), k); if (_mat != null) _mat.color = _tint; }
        private static Color _tint = Color.white;
        private static Mesh _mesh; private static Material _mat; private static Texture2D _tex;
        private float _seed; private Transform _ring; private Vector3 _size;

        /// <summary>Suyun yüzünde duran, dalgayla inip çıkan yer: tekne bunun çocuğu olur, köpük de yanında gelir.</summary>
        /// <param name="half">Gövdenin su çizgisindeki yarı boyu ve yarı eni (metre).</param>
        public static Transform Float(Transform parent, Vector2 half)
        {
            var f = new GameObject("Float").AddComponent<HullFoam>(); f.transform.SetParent(parent, false); f._seed = Random.value * 6f; f._size = new Vector3(half.y, 1f, half.x);
            var go = new GameObject("HullFoam"); f._ring = go.transform; f._ring.SetParent(f.transform, false); f._ring.localPosition = Vector3.up * 0.025f; f._ring.localScale = f._size;
            go.AddComponent<MeshFilter>().sharedMesh = Ring();
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Mat(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            return f.transform;
        }

        private void Update()
        {
            transform.localPosition = Vector3.up * (Nature.Swell(transform.position, out _) * CoastSwell);
            var k = 1f + 0.035f * Mathf.Sin(Time.time * 1.7f + _seed); _ring.localScale = new Vector3(_size.x * k, 1f, _size.z * (1f + (k - 1f) * 0.4f));
        }
        private const float CoastSwell = 0.27f;      // kıyıya 10–25 m: su sığ, dalga açıktakinin dörtte biri (PofiSea Water)

        /// <summary>Tekne biçimli halka: iki ucu sivri, birim boy (yarı boy 1, yarı en 1); arka tarafı (−Z) iz gibi uzar.</summary>
        private static Mesh Ring()
        {
            if (_mesh != null) return _mesh;
            const int n = 48; var v = new Vector3[(n + 1) * 3]; var uv = new Vector2[v.Length]; var tris = new int[n * 12];
            for (var i = 0; i <= n; i++)
            {
                var a = i / (float)n * Mathf.PI * 2f; var s = Mathf.Sin(a); var side = Mathf.Cos(a) >= 0f ? 1f : -1f;
                var x = side * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(s), 2.2f)), 0.7f); var out2 = new Vector2(Mathf.Cos(a), s * 0.45f).normalized;
                var back = s < 0f ? 0.55f * s * s : 0f; var u = i / (float)n * 6f;
                v[i * 3] = new Vector3(x * 0.55f, 0f, s * 0.8f); v[i * 3 + 1] = new Vector3(x * 0.94f, 0f, s * 0.97f); v[i * 3 + 2] = new Vector3(x + out2.x * 0.95f, 0f, s * 1.0f + out2.y * 0.34f - back);
                uv[i * 3] = new Vector2(u, 0f); uv[i * 3 + 1] = new Vector2(u, 0.02f); uv[i * 3 + 2] = new Vector2(u, 1f);
                if (i == n) break; int p = i * 3, q = p + 3, k = i * 12;
                tris[k] = p; tris[k + 1] = p + 1; tris[k + 2] = q; tris[k + 3] = q; tris[k + 4] = p + 1; tris[k + 5] = q + 1;
                tris[k + 6] = p + 1; tris[k + 7] = p + 2; tris[k + 8] = q + 1; tris[k + 9] = q + 1; tris[k + 10] = p + 2; tris[k + 11] = q + 2;
            }
            _mesh = new Mesh { name = "HullFoam", vertices = v, uv = uv, triangles = tris }; _mesh.RecalculateBounds(); return _mesh;
        }

        private static Material Mat()
        {
            if (_mat != null) return _mat;
            _mat = InkHeart.SpriteMat(Tex()); _mat.name = "HullFoam"; _mat.renderQueue = 2990; _mat.color = _tint; return _mat;      // denizden (Transparent−60) sonra, sis ve ışıktan önce
        }

        /// <summary>Enine: gövdeden dışa. İçte koyu yansıma, gövde dibinde sık köpük, dışarıda seyrelen dantel.</summary>
        private static Texture2D Tex()
        {
            if (_tex != null) return _tex; const int w = 128, h = 48; var px = new Color32[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                var v = y / (h - 1f); float N(float f, float o) { var a = x / (float)w * Mathf.PI * 2f; return Mathf.PerlinNoise(o + Mathf.Cos(a) * f, o * 1.7f + Mathf.Sin(a) * f + v * 5f); }
                var near = Mathf.Clamp01(1f - v / (0.10f + 0.20f * N(3.1f, 11f))); var lace = Mathf.Clamp01((N(5.3f, 37f) - 0.52f) * 6f) * Mathf.Clamp01(1f - v * 1.25f) * 0.55f;
                var foam = Mathf.Clamp01(Mathf.Max(Mathf.SmoothStep(0f, 1f, near) * 0.95f, lace)); var shade = 0.42f * Mathf.Pow(1f - v, 2.2f);
                var al = foam + shade * (1f - foam); var c = al < 1e-3f ? new Color(0.9f, 0.92f, 0.94f) : (new Color(0.90f, 0.92f, 0.94f) * foam + new Color(0.05f, 0.24f, 0.29f) * (shade * (1f - foam))) / al; c.a = al * Mathf.Clamp01((1f - v) * 6f);
                px[y * w + x] = c;
            }
            _tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "HullFoam", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 }; _tex.SetPixels32(px); _tex.Apply(true); return _tex;
        }
    }
}
