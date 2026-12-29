using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kodla örülen pofuduk 3B bulutlar (Pofi/Cloud): biçim Logic.Island.CloudShape (tek parça kümülüs).
    /// Kümeler yavaşça süzülür; bir halka boyunca yerleştirilir (ada çevresi ya da ev sahnesinin arkası).
    /// </summary>
    public sealed class Clouds : MonoBehaviour
    {
        private const int Kinds = 6;
        private static readonly Mesh[] _shapes = new Mesh[Kinds * 2];
        private static Material _mat;
        private Vector3 _drift, _start;
        private bool _started, _fog;
        private float _phase, _sway = 1f;
        private Vector3 _scale = Vector3.one;

        /// <summary>Rüzgâr (birim/sn). Bulutlar bu yönde kayar, uzaklaşınca karşı taraftan yeniden girer.</summary>
        public static readonly Vector3 Wind = new Vector3(0.55f, 0f, 0.2f);

        /// <summary>Merkez çevresinde (yay açısı içinde) <paramref name="count"/> küme kurar.</summary>
        public static Transform Spawn(Transform parent, Vector3 center, float radius, int count, float yMin, float yMax, float size, int seed,
            float arcFrom = 0f, float arcTo = 360f, bool fog = false)
        {
            if (Nature.On && !fog) return Real(parent, center, radius, count, yMin, yMax, size, seed, arcFrom, arcTo);
            if (_mat == null)
            {
                var sh = Shader.Find("Pofi/Cloud");
                if (sh == null) return null;
                _mat = new Material(sh);
            }
            var root = new GameObject("Clouds").transform;
            root.SetParent(parent, false);
            var rnd = new System.Random(seed);
            for (var c = 0; c < count; c++)
            {
                var a = Mathf.Deg2Rad * Mathf.Lerp(arcFrom, arcTo, (c + (float)rnd.NextDouble() * 0.7f) / count);
                var r = radius * (0.85f + (float)rnd.NextDouble() * 0.3f);
                var cl = new GameObject("Cloud" + c).transform;
                cl.SetParent(root, false);
                cl.localPosition = center + new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(yMin, yMax, (float)rnd.NextDouble()), Mathf.Sin(a) * r);
                cl.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                var s = size * (0.7f + (float)rnd.NextDouble() * 0.6f);
                var tall = fog ? 0.55f : 0.72f + (float)rnd.NextDouble() * 0.5f;   // yayvan .. kule
                cl.localScale = new Vector3(s, s * tall, s);
                cl.gameObject.AddComponent<MeshFilter>().sharedMesh = Shape(rnd.Next(Kinds), fog);
                var mr = cl.gameObject.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var drift = cl.gameObject.AddComponent<Clouds>();
                // ortak rüzgâr (gökyüzündeki bulutlarla aynı yön); yüksektekiler biraz hızlı
                drift._drift = Wind * (0.8f + (float)rnd.NextDouble() * 0.4f) * Mathf.Lerp(0.85f, 1.2f, Mathf.InverseLerp(yMin, yMax, cl.localPosition.y));
                drift._scale = cl.localScale;
                drift._fog = fog;   // yer sisi: yerinde hafifçe salınır, uzaklaşmaz
                drift._phase = (float)rnd.NextDouble() * 6.28f;
            }
            return root;
        }

        /// <summary>
        /// Gerçek bulut (26 Aralık 2026): kameraya dönen, ışığı üç boyutlu yoğunluktan pişmiş kartlar (Pofi/Cumulus). Küme başına iki kart üst üste biner, bakış kaydıkça
        /// derinlik okunur. Uzak küme (60 m ve ötesi) kurulmaz: gökyüzü resminde bulut zaten var. Yakındakiler yerinde salınır.
        /// </summary>
        private static Transform Real(Transform parent, Vector3 center, float radius, int count, float yMin, float yMax, float size, int seed, float arcFrom, float arcTo)
        {
            var root = new GameObject("Clouds").transform; root.SetParent(parent, false); if (radius >= 60f) return root;
            if (_real == null) { var sh = Shader.Find("Pofi/Cumulus"); var tex = Resources.Load<Texture2D>("Nature/cumulus"); if (sh == null || tex == null) return root; _real = new Material(sh); _real.SetTexture("_BaseMap", tex); }
            var rnd = new System.Random(seed); float R() => (float)rnd.NextDouble();
            for (var c = 0; c < count; c++)
            {
                var a = Mathf.Deg2Rad * Mathf.Lerp(arcFrom, arcTo, (c + R() * 0.7f) / count); var r = radius * (0.85f + R() * 0.3f); var at = center + new Vector3(Mathf.Cos(a) * r, Mathf.Lerp(yMin, yMax, R()), Mathf.Sin(a) * r); var s = size * (0.8f + R() * 0.6f);
                for (var k = 0; k < 2; k++)
                {
                    var go = new GameObject("Cloud" + c); var t = go.transform; t.SetParent(root, false); var z = k == 0 ? s : s * (0.55f + R() * 0.25f); var side = R() < 0.5f ? -1f : 1f;
                    t.localPosition = at + (k == 0 ? Vector3.up * (s * 0.25f) : new Vector3(side * s * (0.55f + R() * 0.4f), -s * 0.10f, (R() - 0.5f) * s)); t.localScale = new Vector3(z, z * (0.9f + R() * 0.25f), z);
                    go.AddComponent<MeshFilter>().sharedMesh = Card(rnd.Next(8)); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _real; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                    var d = go.AddComponent<Clouds>(); d._scale = t.localScale; d._fog = true; d._sway = s * 0.12f; d._phase = R() * 6.28f;
                }
            }
            return root;
        }

        private static Material _real;
        private static readonly Mesh[] _cards = new Mesh[8];

        private static Mesh Card(int kind)
        {
            if (_cards[kind] != null) return _cards[kind]; const float h = 1.75f; float u = (kind % 4) * 0.25f, w = 0.5f - kind / 4 * 0.5f; const float p = 0.004f;
            var m = new Mesh { name = "cumulus" + kind, vertices = new Vector3[4], uv = new[] { new Vector2(u + p, w + p), new Vector2(u + 0.25f - p, w + p), new Vector2(u + 0.25f - p, w + 0.5f - p), new Vector2(u + p, w + 0.5f - p) }, uv2 = new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * (h * 2f)); m.UploadMeshData(true); return _cards[kind] = m;
        }

        /// <summary>Altı biçimden biri; bir kez örülür, bütün bulutlar paylaşır (bulut başına 1 çizim çağrısı).</summary>
        private static Mesh Shape(int kind, bool low)
        {
            var i = kind + (low ? Kinds : 0); if (_shapes[i] != null) return _shapes[i];
            var c = new Logic.Island.CloudShape(kind + 1, low); var n = c.Ao.Length; var v = new Vector3[n]; var nr = new Vector3[n]; var col = new Color32[n];
            for (var k = 0; k < n; k++)
            {
                v[k] = new Vector3(c.V[k * 3], c.V[k * 3 + 1], c.V[k * 3 + 2]); nr[k] = new Vector3(c.N[k * 3], c.N[k * 3 + 1], c.N[k * 3 + 2]);
                var a = (byte)Mathf.RoundToInt(c.Ao[k] * 255f); col[k] = new Color32(a, (byte)Mathf.RoundToInt(Mathf.Clamp01(v[k].y / 1.2f) * 255f), 0, 255);      // kuytu, yükseklik
            }
            var m = new Mesh { name = "Cloud" + i }; m.vertices = v; m.normals = nr; m.colors32 = col; m.triangles = c.T; m.RecalculateBounds(); m.UploadMeshData(true); return _shapes[i] = m;
        }

        private void Update()
        {
            if (!_started) { _start = transform.localPosition; _started = true; }
            if (_fog)
            {
                var t = Time.time * 0.25f + _phase;
                transform.localPosition = _start + new Vector3(Mathf.Sin(t) * 0.8f, Mathf.Sin(t * 1.7f) * 0.15f, Mathf.Cos(t * 0.8f) * 0.5f) * _sway;
                return;
            }
            transform.localPosition += _drift * Time.deltaTime;
            if ((transform.localPosition - _start).magnitude > 40f) transform.localPosition -= _drift.normalized * 80f;   // sonsuz süzülme
            // bulut yavaşça "nefes alır": loblar kaynıyormuş gibi hafif büyüyüp küçülür
            var b = Time.time * 0.12f + _phase;
            transform.localScale = Vector3.Scale(_scale, new Vector3(1f + Mathf.Sin(b) * 0.04f, 1f + Mathf.Sin(b * 1.3f + 1f) * 0.06f, 1f + Mathf.Cos(b * 0.9f) * 0.04f));
        }
    }
}
