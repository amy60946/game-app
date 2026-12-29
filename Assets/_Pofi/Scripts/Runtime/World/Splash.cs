using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gerçek su sıçraması (25 Aralık 2026, görsel yenileme): yükselip düşen damlalar, kısa bir su perdesi ve ince su tozu. Ağ bir kez kurulur,
    /// hareket gölgelendiricide (Pofi/Spray). Yalnız yeni görünümde (<see cref="Nature.On"/>); eski görünümde Puff ve Whirl çizer.
    /// </summary>
    public sealed class Splash : MonoBehaviour
    {
        private const int Drops = 84, Mist = 12, Sheet = 18;
        private static readonly int Id = Shader.PropertyToID("_Splash");
        private static Mesh _shape;
        private static Material _mat;
        private MeshRenderer _r;
        private MaterialPropertyBlock _b;
        private float _t, _power;

        /// <summary>Su yüzünde <paramref name="at"/> noktasında sıçrama. Güç 1 = adım boyu, 2 = yüksekten dalış. Çizilemezse false.</summary>
        public static bool Play(Vector3 at, float power)
        {
            if (!Nature.On) return false;
            if (_mat == null) { var s = Shader.Find("Pofi/Spray"); if (s == null) return false; _mat = new Material(s) { name = "su sıçraması" }; }
            var go = new GameObject("sıçrama"); go.transform.position = at; go.transform.rotation = Quaternion.identity;
            var p = go.AddComponent<Splash>(); p._power = Mathf.Clamp(power, 0.2f, 2.4f); p._b = new MaterialPropertyBlock();
            go.AddComponent<MeshFilter>().sharedMesh = Shape();
            p._r = go.AddComponent<MeshRenderer>(); p._r.sharedMaterial = _mat; p._r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p._r.receiveShadows = false;
            p.Send(); Nature.Ring(at, p._power);
            return true;
        }

        private void Update()
        {
            _t += Time.deltaTime; if (_t > 1.5f) { Destroy(gameObject); return; }
            Send();
        }

        private void Send() { _b.SetVector(Id, new Vector4(_t, _power, 0f, 0f)); _r.SetPropertyBlock(_b); }

        private static Mesh Shape()
        {
            if (_shape != null) return _shape;
            var rnd = new System.Random(11); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            const int n = Drops + Mist + Sheet; var v = new Vector3[n * 4]; var vel = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var k = new System.Collections.Generic.List<Vector4>(n * 4); var tri = new int[n * 6];
            for (var i = 0; i < n; i++)
            {
                var kind = i < Sheet ? 2 : i < Sheet + Mist ? 1 : 0; float a = kind == 2 ? (i + R(-0.3f, 0.3f)) / Sheet * Mathf.PI * 2f : R(0f, Mathf.PI * 2f), side, up, size, wait;
                if (kind == 2) { side = R(0.55f, 0.95f); up = R(1.1f, 1.8f); size = R(0.13f, 0.20f); wait = R(0f, 0.04f); }
                else if (kind == 1) { side = R(0.3f, 0.9f); up = R(0.7f, 1.6f); size = R(0.14f, 0.26f); wait = R(0.03f, 0.14f); }
                else { side = R(0.25f, 1.5f); up = R(1.5f, 3.9f) * (1.15f - side * 0.28f); size = Mathf.Lerp(0.006f, 0.026f, Mathf.Pow(R(0f, 1f), 2.6f)); wait = R(0f, 0.10f); }
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var at = d * R(0.16f, 0.30f); var w = new Vector4(size, wait, kind, R(0f, 1f));
                for (var c = 0; c < 4; c++) { v[i * 4 + c] = at; vel[i * 4 + c] = d * side + Vector3.up * up; uv[i * 4 + c] = new Vector2(c == 0 || c == 1 ? -1f : 1f, c == 0 || c == 3 ? -1f : 1f); k.Add(w); }
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 1; tri[i * 6 + 2] = i * 4 + 2; tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 2; tri[i * 6 + 5] = i * 4 + 3;
            }
            _shape = new Mesh { name = "sıçrama", vertices = v, normals = vel, uv = uv, triangles = tri }; _shape.SetUVs(1, k); _shape.bounds = new Bounds(Vector3.up, Vector3.one * 6f); _shape.UploadMeshData(true);
            return _shape;
        }
    }
}
