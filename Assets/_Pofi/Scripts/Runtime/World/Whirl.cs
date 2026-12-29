using Pofi.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pofi.World
{
    /// <summary>
    /// Yaprak sarmalı (23 Aralık 2026, kullanıcı: "tapınaktaki yaprakların karakteri sarması çok hoşuma gitti; başka yerlere de böyle
    /// küçük ayrıntılar ekle"): yerden kalkan yapraklar ya da çiçek yaprakları Okti'nin çevresinde döne döne yükselir, sonra dağılır.
    /// İş bitince, seviye atlayınca, çayırdan koşarken. Tek ağ, çarpışmasız; kendini siler.
    /// </summary>
    public sealed class Whirl : MonoBehaviour
    {
        public static readonly string[] Leaves = { "#E8792F", "#F2A63B", "#8FC24A", "#F4C64F", "#5FA84B", "#D9512C" };
        public static readonly string[] Petals = { "#F7A8C4", "#FFD3E2", "#F27FA5", "#FFF1F5", "#F9C46B" };
        public static readonly string[] Bluebells = { "#6D7FE8", "#8FA0F5", "#B9A7F2", "#5F6FD8", "#DCE3FF" };
        public static readonly string[] Spray = { "#DFF6FF", "#BFEBFA", "#FFFFFF", "#9ADDF2" };

        private Transform _around;
        private Mesh _mesh;
        private Material _mat;
        private Vector3[] _v, _n;
        private float[] _h;
        private float _t, _tall, _wide;
        private int _count;
        private float _life = 2.8f;
        private Vector3 _at;

        /// <param name="tall">Okti'nin boyu (m); sarmal bunun biraz üstüne çıkar.</param>
        public static Whirl Play(Transform around, float tall = 1.6f, string[] tones = null, int count = 54, float wide = 1f)
        {
            if (around == null) return null;
            if (tones == Spray && Splash.Play(around.position + Vector3.up * 0.05f, Mathf.Clamp(tall * 1.1f, 0.6f, 1.6f))) return null;
            if (Theme.ReduceMotion) count = count / 3;
            var go = new GameObject("whirl");
            var w = go.AddComponent<Whirl>();
            w._around = around; w._tall = tall; w._wide = wide; w._count = count; w._at = around.position;
            w.Build(tones ?? Leaves);
            return w;
        }

        private void Build(string[] tones)
        {
            var r = new System.Random();
            _v = new Vector3[_count * 6]; _n = new Vector3[_count * 6]; _h = new float[_count];
            var c = new Color[_count * 6]; var uv = new Vector2[_count * 6]; var tri = new int[_count * 12];
            for (var i = 0; i < _count; i++)
            {
                _h[i] = (float)r.NextDouble();
                var col = Theme.Hex(tones[r.Next(tones.Length)]).linear * (0.88f + 0.24f * (float)r.NextDouble()); col.a = 1f;
                int o = i * 6, m = i * 12;
                for (var e = 0; e < 6; e++) c[o + e] = e == 0 || e == 3 ? col * 0.86f : col;
                tri[m] = o; tri[m + 1] = o + 1; tri[m + 2] = o + 2; tri[m + 3] = o; tri[m + 4] = o + 2; tri[m + 5] = o + 3;
                tri[m + 6] = o; tri[m + 7] = o + 3; tri[m + 8] = o + 4; tri[m + 9] = o; tri[m + 10] = o + 4; tri[m + 11] = o + 5;
            }
            _mesh = new Mesh { name = "whirl" }; _mesh.MarkDynamic();
            Pose();
            _mesh.vertices = _v; _mesh.normals = _n; _mesh.colors = c; _mesh.uv = uv; _mesh.triangles = tri;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 24f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _mat = new Material(Shader.Find("Pofi/Flora")); _mat.SetVector("_Far", new Vector4(62f, 74f, 0f, 0f));
            var mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = _mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Pose()
        {
            for (var i = 0; i < _count; i++)
            {
                var h = _h[i]; var g = Mathf.Repeat(h * 7.31f, 1f); var q0 = Mathf.Repeat(h * 13.7f, 1f);
                var t = Mathf.Clamp01((_t - g * 0.45f) / (_life - 0.45f));                     // sırayla kalkarlar
                var rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 1.5f), 2.2f);
                var fly = Mathf.Clamp01((t - 0.62f) / 0.38f);                                    // sonda dışa ve yukarı dağılır
                var a = h * 40f + _t * (5.2f - 1.6f * g) + rise * 4f;
                var rad = (0.55f + 0.5f * q0) * _wide * (0.7f + 0.5f * Mathf.Sin(rise * Mathf.PI)) + fly * fly * 1.9f;
                var p = new Vector3(Mathf.Cos(a) * rad, 0.05f + rise * (_tall * 1.25f) * (0.35f + 0.75f * g) + fly * 0.9f, Mathf.Sin(a) * rad);
                var s = t <= 0f ? 0f : Mathf.Clamp01(t * 8f) * (1f - fly * fly);
                var z = (0.10f + 0.07f * q0) * s; var x = z * 0.55f;
                var spin = h * 360f + _t * 260f * (g > 0.5f ? 1f : -1f);
                var q = Quaternion.Euler(spin * 1.2f, spin, 40f * Mathf.Sin(_t * 5f + h * 9f));
                var o = i * 6; var up = q * Vector3.up;
                _v[o] = p - q * new Vector3(0f, 0f, z); _v[o + 1] = p + q * new Vector3(-x, 0.025f, -z * 0.25f); _v[o + 2] = p + q * new Vector3(-x * 0.7f, 0.025f, z * 0.45f);
                _v[o + 3] = p + q * new Vector3(0f, 0f, z * 1.1f); _v[o + 4] = p + q * new Vector3(x * 0.7f, 0.025f, z * 0.45f); _v[o + 5] = p + q * new Vector3(x, 0.025f, -z * 0.25f);
                if (up.y < 0f) up = -up;
                for (var e = 0; e < 6; e++) _n[o + e] = up;
            }
        }

        private void LateUpdate()
        {
            _t += Mathf.Min(0.05f, Time.deltaTime);
            if (_t > _life || _around == null) { Destroy(gameObject); return; }      // çevresinde döndüğü kapandıysa (ekran değişti) o da gider
            _at = Vector3.Lerp(_at, _around.position, 1f - Mathf.Exp(-9f * Time.deltaTime));
            transform.position = _at;
            Pose(); _mesh.vertices = _v; _mesh.normals = _n;
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); if (_mat != null) Destroy(_mat); }
    }
}
