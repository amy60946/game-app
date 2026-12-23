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
        private float _phase;
        private Vector3 _scale = Vector3.one;

        /// <summary>Rüzgâr (birim/sn). Bulutlar bu yönde kayar, uzaklaşınca karşı taraftan yeniden girer.</summary>
        public static readonly Vector3 Wind = new Vector3(0.55f, 0f, 0.2f);

        /// <summary>Merkez çevresinde (yay açısı içinde) <paramref name="count"/> küme kurar.</summary>
        public static Transform Spawn(Transform parent, Vector3 center, float radius, int count, float yMin, float yMax, float size, int seed,
            float arcFrom = 0f, float arcTo = 360f, bool fog = false)
        {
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
                transform.localPosition = _start + new Vector3(Mathf.Sin(t) * 0.8f, Mathf.Sin(t * 1.7f) * 0.15f, Mathf.Cos(t * 0.8f) * 0.5f);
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
