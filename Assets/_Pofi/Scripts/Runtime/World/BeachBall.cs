using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Plaj topu (kodla çizilir). 3 Kasım 2026'da Okti'nin kendi kendine üç kez sektirdiği kısa gösteriydi; 22 Aralık 2026'dan beri
    /// çocuğun attığı top: hareketi <see cref="UI.PlaySession"/> yönetir.
    /// </summary>
    public static class BeachBall
    {
        private static Texture2D _tex;
        private static Material _m;

        public static GameObject Prop(float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "beach_ball";
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            if (_m == null) { _m = PetModels.NewMaterial(Color.white, 0.55f); _m.SetTexture("_BaseMap", Tex()); }
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = _m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            go.transform.localScale = Vector3.one * radius * 2f;
            go.transform.rotation = Quaternion.Euler(20f, 0f, 25f);
            return go;
        }

        /// <summary>Altı dilimli plaj topu dokusu (kırmızı, sarı, mavi arasında beyaz; kutuplarda beyaz kapak).</summary>
        private static Texture2D Tex()
        {
            if (_tex != null) return _tex;
            const int w = 96, h = 48;
            _tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "beach_ball" };
            var gores = new[] { new Color(0.91f, 0.27f, 0.29f), Color.white, new Color(1f, 0.79f, 0.24f), Color.white, new Color(0.24f, 0.55f, 0.92f), Color.white };
            var px = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var v = (y + 0.5f) / h;
                    var c = v < 0.07f || v > 0.93f ? Color.white : gores[x * gores.Length / w];
                    px[y * w + x] = c;
                }
            _tex.SetPixels(px); _tex.Apply();
            return _tex;
        }
    }
}
