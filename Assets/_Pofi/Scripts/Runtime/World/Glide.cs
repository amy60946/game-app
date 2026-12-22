using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Süzülme duruşu (22 Aralık 2026): Okti'nin eteği denizanası gibi açılıp nabız atar, kollar iki yana kalkar, ellerin ardında ince
    /// rüzgâr izi kalır. Animasyondan sonra (LateUpdate) kemiklere uygulanır; ağırlık sönünce her şey klibe döner.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class GlidePose : MonoBehaviour
    {
        private Transform _head;
        private Vector3 _headRest;
        private int _upAxis;
        private readonly Transform[] _arm = new Transform[2], _fore = new Transform[2], _hand = new Transform[2];
        private readonly TrailRenderer[] _trail = new TrailRenderer[2];
        private float _k;
        private bool _was;
        private static Material _trailMat;
        /// <summary>Şemsiye açık mı (PetWalker her karede yazar).</summary>
        public bool Open;
        public float Weight => _k;

        public static GlidePose Add(Transform pet)
        {
            var g = pet.gameObject.AddComponent<GlidePose>();
            foreach (var t in pet.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name.Substring(t.name.LastIndexOf(':') + 1))
                {
                    case "Head": g._head = t; break;
                    case "LeftArm": g._arm[0] = t; break;
                    case "RightArm": g._arm[1] = t; break;
                    case "LeftForeArm": g._fore[0] = t; break;
                    case "RightForeArm": g._fore[1] = t; break;
                    case "LeftHand": g._hand[0] = t; break;
                    case "RightHand": g._hand[1] = t; break;
                }
            }
            if (g._head != null)
            {
                g._headRest = g._head.localScale;
                var up = g._head.InverseTransformDirection(pet.up);
                g._upAxis = Mathf.Abs(up.x) > Mathf.Abs(up.y) && Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2;
            }
            return g;
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            _k = Mathf.MoveTowards(_k, Open ? 1f : 0f, dt / (Open ? 0.22f : 0.16f));
            if (_k <= 0f)
            {
                if (_was) { _was = false; if (_head != null) _head.localScale = _headRest; Trails(false); }
                return;
            }
            if (!_was) { _was = true; Trails(true); }
            var k = _k * _k * (3f - 2f * _k);
            if (_head != null)
            {
                var pulse = UI.Theme.ReduceMotion ? 0f : Mathf.Sin(Time.time * 5.2f);
                float wide = 1f + k * (0.3f + 0.06f * pulse), tall = 1f - k * (0.1f + 0.04f * pulse);
                var s = new Vector3(wide, wide, wide); s[_upAxis] = tall;
                _head.localScale = Vector3.Scale(_headRest, s);
            }
            var sway = UI.Theme.ReduceMotion ? 0f : Mathf.Sin(Time.time * 2.6f) * 0.12f;
            for (var i = 0; i < 2; i++)
            {
                if (_arm[i] == null || _fore[i] == null) continue;
                // kolun dışa bakan yönü modelin kendi yanından: sol/sağ adı ters olsa da doğru yana açılır
                var side = Vector3.Dot(_arm[i].position - transform.position, transform.right) >= 0f ? 1f : -1f;
                var outward = (transform.right * side + transform.up * (0.28f + sway * side)).normalized;
                Aim(_arm[i], _fore[i], outward, k * 0.92f);
                if (_hand[i] != null) Aim(_fore[i], _hand[i], (outward + transform.up * 0.25f).normalized, k * 0.8f);
            }
        }

        private static void Aim(Transform bone, Transform child, Vector3 dir, float k)
        {
            var now = child.position - bone.position;
            if (now.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, dir), k) * bone.rotation;
        }

        private void Trails(bool on)
        {
            if (UI.Theme.ReduceMotion) on = false;
            for (var i = 0; i < 2; i++)
            {
                if (_hand[i] == null) continue;
                if (_trail[i] == null)
                {
                    if (!on) continue;
                    var go = new GameObject("wind_trail"); go.transform.SetParent(_hand[i], false);
                    var tr = go.AddComponent<TrailRenderer>();
                    if (_trailMat == null) { _trailMat = InkHeart.SpriteMat(Streak()); _trailMat.SetColor("_Color", new Color(1f, 1f, 1f, 0.55f)); _trailMat.renderQueue = 3012; }
                    tr.sharedMaterial = _trailMat; tr.time = 0.5f; tr.minVertexDistance = 0.12f;
                    tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.07f), new Keyframe(1f, 0f));
                    tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
                    tr.alignment = LineAlignment.View;
                    _trail[i] = tr;
                }
                if (on) _trail[i].Clear();
                _trail[i].emitting = on;
            }
        }

        private static Texture2D Streak()
        {
            var t = new Texture2D(32, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < 16; y++)
            for (var x = 0; x < 32; x++)
            {
                var v = 1f - Mathf.Abs(y - 7.5f) / 7.5f;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, v * v * (1f - x / 31f)));
            }
            t.Apply();
            return t;
        }
    }

    /// <summary>
    /// Yukarı esen rüzgâr: uçurum kenarında dönerek yükselen yapraklar ve soluk halkalar. İçine giren Okti şemsiye gibi açılıp yükselir,
    /// sonra istediği yere süzülür. Görev, sayaç ve ödül yok; adayı yukarıdan görmek için.
    /// </summary>
    public sealed class WindColumn : MonoBehaviour
    {
        private const float Radius = 1.7f, Rise = 9f;
        private const int Leaves = 16, Rings = 3;
        private MapWorld _world;
        private Vector2 _at;
        private float _top;
        private Mesh _mesh;
        private readonly Vector3[] _v = new Vector3[(Leaves + Rings) * 4];
        private readonly Transform[] _ring = new Transform[Rings];
        private MeshRenderer _leafR;
        private float _t;
        private bool _spent;
        private static Material _leafMat, _ringMat;

        public static void PlaceAll(MapWorld world)
        {
            if (world.GetComponentInChildren<WindColumn>(true) != null) return;
            foreach (var s in world.Terrain.WindSpots(3))
            {
                var go = new GameObject("wind_column");
                go.transform.SetParent(world.transform, false);
                go.transform.position = world.World(s.x, s.z);
                var w = go.AddComponent<WindColumn>();
                w._world = world; w._at = new Vector2(s.x, s.z); w._top = world.Terrain.Height(s.x, s.z) + Rise;
                w.Build();
            }
        }

        private void Build()
        {
            if (_leafMat == null) { _leafMat = InkHeart.SpriteMat(LeafTex()); _leafMat.renderQueue = 3011; }
            if (_ringMat == null) { _ringMat = InkHeart.SpriteMat(RingTex()); _ringMat.SetColor("_Color", new Color(1f, 1f, 1f, 0.42f)); _ringMat.renderQueue = 3010; }
            var uv = new Vector2[Leaves * 4]; var tri = new int[Leaves * 12];
            for (var i = 0; i < Leaves; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0);
                int a = i * 4, n = i * 12;      // iki yüzlü: dönen yaprağın arkası da görünür
                tri[n] = a; tri[n + 1] = a + 1; tri[n + 2] = a + 2; tri[n + 3] = a; tri[n + 4] = a + 2; tri[n + 5] = a + 3;
                tri[n + 6] = a; tri[n + 7] = a + 2; tri[n + 8] = a + 1; tri[n + 9] = a; tri[n + 10] = a + 3; tri[n + 11] = a + 2;
            }
            _mesh = new Mesh { name = "wind_leaves" }; _mesh.MarkDynamic();
            _mesh.vertices = new Vector3[Leaves * 4]; _mesh.uv = uv; _mesh.triangles = tri;
            _mesh.bounds = new Bounds(new Vector3(0f, Rise * 0.5f, 0f), new Vector3(6f, Rise + 4f, 6f));
            var leaf = new GameObject("leaves"); leaf.transform.SetParent(transform, false);
            leaf.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _leafR = leaf.AddComponent<MeshRenderer>(); _leafR.sharedMaterial = _leafMat;
            _leafR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _leafR.receiveShadows = false;
            for (var i = 0; i < Rings; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "ring";
                var c = q.GetComponent<Collider>(); if (c != null) Destroy(c);
                q.transform.SetParent(transform, false); q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = _ringMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                _ring[i] = q.transform;
            }
        }

        private void OnDestroy() { if (_mesh != null) Destroy(_mesh); }

        private void Update()
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null) return;
            var d = (w.Position - _at).magnitude;
            var near = d < 60f;
            if (_leafR.enabled != near) { _leafR.enabled = near; foreach (var r in _ring) r.gameObject.SetActive(near); }
            if (!near) return;
            var cam = Camera.main; var eye = cam != null ? transform.InverseTransformPoint(cam.transform.position) : Vector3.one * 100f;
            _t += Time.deltaTime * (UI.Theme.ReduceMotion ? 0.35f : 1f);
            // girince bir kez kaldırır; sütundan çıkıp yeniden girince yine
            if (d > Radius + 0.4f) _spent = w.Lifting;
            else if (!_spent && d < Radius && !w.Performing && !w.OnRoute && !UI.StoryPlayer.Playing && w.Hop.Y < _top - 2f) { _spent = true; w.Lifted(_top); }
            for (var i = 0; i < Leaves; i++)
            {
                var k = Mathf.Repeat(_t * 0.28f + i * 0.618f, 1f);
                var a = i * 2.4f + _t * 2.2f + k * 5f; var r = Mathf.Lerp(0.7f, 1.7f, k) * (0.75f + 0.25f * Mathf.Sin(i * 1.7f));
                var p = new Vector3(Mathf.Cos(a) * r, k * Rise, Mathf.Sin(a) * r);
                var s = 0.25f * Mathf.Sin(k * Mathf.PI) * (0.8f + 0.4f * Mathf.Repeat(i * 0.37f, 1f)) * Mathf.Clamp01(((p - eye).magnitude - 2f) / 3f);      // kameranın dibinde büyük görünmesin
                var q = Quaternion.Euler(_t * 130f + i * 40f, a * Mathf.Rad2Deg, i * 77f + _t * 90f);
                Vector3 x = q * Vector3.right * s, y = q * Vector3.up * s * 0.6f;
                _v[i * 4] = p - x - y; _v[i * 4 + 1] = p - x + y; _v[i * 4 + 2] = p + x + y; _v[i * 4 + 3] = p + x - y;
            }
            _mesh.SetVertices(_v, 0, Leaves * 4);
            for (var i = 0; i < Rings; i++)
            {
                var k = Mathf.Repeat(_t * 0.22f + i / (float)Rings, 1f);
                _ring[i].localPosition = new Vector3(0f, 0.15f + k * Rise * 0.9f, 0f);
                _ring[i].localScale = Vector3.one * (Mathf.Lerp(2.2f, 3.8f, k) * Mathf.Min(1f, Mathf.Sin(k * Mathf.PI) * 2.5f));
            }
        }

        private static Texture2D LeafTex()
        {
            const int n = 32; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                var edge = 0.75f * (1f - u * u) - Mathf.Abs(v);
                var c = Color.Lerp(new Color(0.36f, 0.66f, 0.25f), new Color(0.72f, 0.86f, 0.36f), Mathf.Clamp01(1f - Mathf.Abs(v) * 6f));
                c.a = Mathf.Clamp01(edge * 10f); t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        private static Texture2D RingTex()
        {
            const int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f; var r = Mathf.Sqrt(u * u + v * v);
                var band = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.05f, 2f));
                var a = Mathf.Atan2(v, u) / (2f * Mathf.PI) + 0.5f;      // kuyruklu yay: dönüyormuş gibi
                t.SetPixel(x, y, new Color(1f, 1f, 1f, r < 1f ? band * Mathf.Repeat(a * 2f, 1f) : 0f));
            }
            t.Apply(); return t;
        }
    }
}
