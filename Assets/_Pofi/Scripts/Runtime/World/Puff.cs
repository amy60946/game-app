using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kısa ömürlü parçacık öbekleri (22 Aralık 2026): iniş tozu, su sıçraması, mürekkep, baloncuk patlaması. Projede Unity parçacık
    /// modülü yok: her öbek tek ağ, tek çizim; kareler kameraya döner, süre bitince silinir.
    /// </summary>
    public sealed class Puff : MonoBehaviour
    {
        private static Texture2D _soft, _drop;
        private Mesh _mesh;
        private Material _mat;
        private Vector3[] _pos, _vel, _v;
        private float[] _size;
        private float _t, _life, _gravity, _drag, _grow;
        private Color _tint;

        /// <summary>Yerden yana açılan toz (kumda sarımsı, çimde açık yeşilimsi).</summary>
        public static void Dust(Vector3 at, float power, bool sand) =>
            Make(at + Vector3.up * 0.08f, Mathf.RoundToInt(6 + 5 * power), 0.5f, sand ? new Color(0.96f, 0.86f, 0.64f, 0.7f) : new Color(0.86f, 0.9f, 0.7f, 0.5f),
                1.5f * power, 0.5f * power, 0.2f + 0.1f * power, 1.2f, 3.5f, 1.4f, false);

        /// <summary>Su sıçraması: yukarı fırlayıp düşen damlalar.</summary>
        public static void Splash(Vector3 at, float power)
        {
            if (World.Splash.Play(at, power)) return;
            Make(at + Vector3.up * 0.05f, Mathf.RoundToInt(6 + 9 * power), 0.65f, new Color(0.93f, 0.99f, 1f, 0.9f), 1.5f * power + 0.3f, 3.4f * Mathf.Sqrt(power), 0.09f + 0.05f * power, 9f, 0.4f, -0.4f, true);
        }

        /// <summary>Şelalenin dibinde yükselen ince sis.</summary>
        public static void Mist(Vector3 at) => Make(at, 3, 1.5f, new Color(0.96f, 0.99f, 1f, 0.3f), 0.5f, 0.9f, 0.8f, 0.1f, 1.1f, 1.3f, false);

        /// <summary>İkinci zıplamada Okti'nin altından çıkan mürekkep bulutu.</summary>
        public static void Ink(Vector3 at, float power) =>
            Make(at, 9, 0.6f, new Color(0.24f, 0.3f, 0.66f, 0.75f), 0.9f * power, -1.4f * power, 0.26f, -0.6f, 3f, 1.6f, false);

        /// <summary>Baloncuk patlaması: her yana küçük renkli damlalar.</summary>
        public static void Pop(Vector3 at, float size, Color tint)
        {
            tint.a = 0.95f;
            Make(at, 12, 0.45f, tint, 2.2f * size + 0.5f, 0.6f, 0.07f + 0.05f * size, 4f, 2.5f, -0.5f, true, true);
        }

        private static void Make(Vector3 at, int n, float life, Color tint, float side, float up, float size, float gravity, float drag, float grow, bool drop, bool sphere = false)
        {
            var go = new GameObject("puff");
            go.transform.position = at;
            var p = go.AddComponent<Puff>();
            p._life = life; p._tint = tint; p._gravity = gravity; p._drag = drag; p._grow = grow;
            p._pos = new Vector3[n]; p._vel = new Vector3[n]; p._size = new float[n]; p._v = new Vector3[n * 4];
            var uv = new Vector2[n * 4]; var tri = new int[n * 6];
            for (var i = 0; i < n; i++)
            {
                var a = (i + Random.value * 0.7f) / n * Mathf.PI * 2f;
                var d = sphere ? Random.onUnitSphere : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p._vel[i] = d * side * Random.Range(0.55f, 1.1f) + Vector3.up * up * Random.Range(0.5f, 1.1f);
                p._pos[i] = d * size * 0.6f;
                p._size[i] = size * Random.Range(0.6f, 1.25f);
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 1; tri[i * 6 + 2] = i * 4 + 2; tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 2; tri[i * 6 + 5] = i * 4 + 3;
            }
            p._mesh = new Mesh { name = "puff", vertices = p._v, uv = uv, triangles = tri, bounds = new Bounds(Vector3.zero, Vector3.one * 8f) };
            p._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = p._mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.sharedMaterial = p._mat = InkHeart.SpriteMat(drop ? Drop() : Soft());
            p._mat.renderQueue = 3010;   // suyun (saydam) üstünde
            p.Write();
        }

        private void Update()
        {
            var dt = Mathf.Min(0.05f, Time.deltaTime);
            _t += dt / _life;
            if (_t >= 1f) { Destroy(gameObject); return; }
            var k = Mathf.Exp(-_drag * dt);
            for (var i = 0; i < _pos.Length; i++)
            {
                _vel[i] = _vel[i] * k + Vector3.down * _gravity * dt;
                _pos[i] += _vel[i] * dt;
            }
            Write();
        }

        private void Write()
        {
            var cam = Camera.main;
            var right = cam != null ? cam.transform.right : Vector3.right;
            var up = cam != null ? cam.transform.up : Vector3.up;
            for (var i = 0; i < _pos.Length; i++)
            {
                var s = _size[i] * Mathf.Max(0.05f, 1f + _grow * _t) * 0.5f;
                var x = right * s; var y = up * s; var c = _pos[i];
                _v[i * 4] = c - x - y; _v[i * 4 + 1] = c - x + y; _v[i * 4 + 2] = c + x + y; _v[i * 4 + 3] = c + x - y;
            }
            _mesh.vertices = _v;
            var col = _tint; col.a *= (1f - _t) * (1f - _t * 0.4f);
            _mat.SetColor("_Color", col);
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_mat != null) Destroy(_mat); }

        internal static Texture2D Soft() => _soft != null ? _soft : _soft = Disc(d => Mathf.Pow(Mathf.Clamp01(1f - d), 1.3f));
        internal static Texture2D Drop() => _drop != null ? _drop : _drop = Disc(d => Mathf.Clamp01((1f - d) * 6f));

        private static Texture2D Disc(System.Func<float, float> alpha)
        {
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(alpha(d) * 255f));
            }
            t.SetPixels32(px); t.Apply();
            return t;
        }
    }
}
