using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gezegen Kapısı (K4 A; 23 Aralık 2026, kullanıcı: "daha gösterişli, geçit kapısı gibi; oyun tasarım diliyle hizalansın ve başka bir
    /// yere taşı"). Adanın kuzeyindeki uçurumun başında, arkası deniz: üç basamaklı oyma taş kürsü, iri taş halka, içinde pirinç kuşak,
    /// çevresinde ağır ağır dönen iki yıldız çemberi (üstlerinde küçük gezegenler) ve havada süzülen kaya parçaları. Halkanın içi dönerek
    /// derinleşen ışık tüneli (Pofi/Portal), ucunda gidilecek gezegen. Okti yaklaşınca taşlardaki damgalar alttan yukarı sırayla yanar,
    /// çemberler hızlanır; "Gir"de yüzey dalgalanır, ardından UI/StarTunnel. Hepsi kodla (<see cref="Craft"/>), parçacık modülü yok.
    /// </summary>
    public sealed class StarGate : MonoBehaviour
    {
        public const float Radius = 2.05f, NearDist = 9f;
        private const float Top = 0.66f, Centre = Top + Radius + 0.42f;
        private const int Stones = 16;

        private MapWorld _world;
        private Material _portal, _runes;
        /// <summary>Tünelin ucundaki gezegen: Ay koşusunun ufkundaki Dünya resmi (yoksa gölgelendiricinin kendi çizimi).</summary>
        internal static void Earth(Material m) { var t = Resources.Load<Texture2D>("Nature/dunya"); if (t == null) return; m.SetTexture("_Dunya", t); m.SetFloat("_Resim", 1f); }
        private Transform _ringA, _ringB, _halo;
        private readonly List<(Transform T, Vector3 At, float Phase)> _rocks = new List<(Transform, Vector3, float)>();
        private float _lit, _ripple = -1f, _t, _spin;
        private bool _told, _open = true;

        /// <summary>Okti kapıya ilk kez yaklaştı (bu oturumda bir kez; MapScreen Mavi'ye tek cümle söyletir).</summary>
        public System.Func<bool> Approached;      // true: haber gösterildi (hikâye ya da başka haber sürerken yeniden denenir)

        /// <summary>Kapıyı bölgenin ortasına kurar; ön yüzü bölge açısına (0 = güney) bakar.</summary>
        /// <param name="open">Bölge açık mı (Sv3): kilitliyken kapı görünür ama uyur, Mavi konuşmaz (GB21-7).</param>
        public static StarGate Build(MapWorld world, Transform root, float yaw, bool open = true)
        {
            var go = new GameObject("star_gate"); go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);      // +z dışarı (Okti'ye doğru)
            var g = go.AddComponent<StarGate>(); g._world = world; g._open = open;
            g.Make();
            return g;
        }

        private const string Pale = "#CDBE9E", Dark = "#A8977A", Brass = "#E8B24A";

        private void Make()
        {
            // ---- kürsü: üç basamak, kenarında oluk, önünde merdiven, üstünde pusula döşemesi
            Craft.Put(transform, "gate_base", c =>
            {
                c.With(Dark, Craft.Stone).Lathe(new[] { new Vector2(3.42f, -0.4f), new Vector2(3.40f, 0.16f), new Vector2(3.34f, 0.22f), new Vector2(3.02f, 0.225f) }, 44, false, null, k => Mathf.Lerp(0.45f, 1.05f, k));
                c.With(Pale, Craft.Stone).Lathe(new[] { new Vector2(3.04f, 0.2f), new Vector2(3.02f, 0.39f), new Vector2(2.96f, 0.44f), new Vector2(2.66f, 0.445f) }, 44, false, null, k => Mathf.Lerp(0.6f, 1.05f, k));
                c.With("#D8CBAC", Craft.Stone).Lathe(new[] { new Vector2(2.68f, 0.42f), new Vector2(2.66f, 0.61f), new Vector2(2.60f, Top), new Vector2(2.2f, Top), new Vector2(2.14f, Top - 0.03f), new Vector2(2.06f, Top - 0.03f), new Vector2(2.0f, Top), new Vector2(0f, Top) }, 44, false, null, k => Mathf.Lerp(0.6f, 1.05f, k));
                // pusula: sekiz kollu yıldız, taş üstüne pirinç kakma
                for (var i = 0; i < 8; i++)
                {
                    var q = Quaternion.Euler(0f, i * 45f, 0f); var l = i % 2 == 0 ? 1.7f : 1.05f; Vector3 up = Vector3.up * (Top + 0.012f);
                    c.With(i % 2 == 0 ? Brass : "#4FA7B5", Craft.Shine);
                    var a = c.Add(up, Vector3.up, Vector2.zero); var b = c.Add(up + q * new Vector3(0.16f, 0f, 0.34f), Vector3.up, new Vector2(0.2f, 0.3f)); var e = c.Add(up + q * new Vector3(0f, 0f, l), Vector3.up, new Vector2(0f, l)); var d = c.Add(up + q * new Vector3(-0.16f, 0f, 0.34f), Vector3.up, new Vector2(-0.2f, 0.3f));
                    c.Tri(a, e, b); c.Tri(a, d, e);
                }
                // ön merdiven ve iki yanında tırabzan taşı
                for (var i = 0; i < 3; i++) c.With(i % 2 == 0 ? Pale : Dark, Craft.Stone).Push(new Vector3(0f, 0.10f + i * 0.2f, 3.62f - i * 0.36f)).Box(new Vector3(1.9f - i * 0.08f, 0.24f, 0.46f), 0.035f).Pop();
                foreach (var s in new[] { -1f, 1f })
                {
                    c.With(Pale, Craft.Stone).Push(new Vector3(s * 1.22f, 0.34f, 3.12f)).Box(new Vector3(0.42f, 0.92f, 0.52f), 0.05f).Pop();
                    c.With(Dark, Craft.Stone).Push(new Vector3(s * 1.22f, 0.86f, 3.12f)).Box(new Vector3(0.52f, 0.14f, 0.62f), 0.04f).Pop();
                    c.With("#8FE3E8", Craft.Shine, 1f, 0.35f).Push(new Vector3(s * 1.22f, 1.10f, 3.12f)).Ball(Vector3.one * 0.19f, 18, 12).Pop();
                    c.With(Brass, Craft.Shine).Push(new Vector3(s * 1.22f, 1.0f, 3.12f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.17f, 0.035f, 20, 7).Pop();
                }
            });

            // ---- taş halka: 16 kama taş, araları derzli; içte ve dışta pirinç kuşak
            Craft.Put(transform, "gate_ring", c =>
            {
                c.Push(new Vector3(0f, Centre, 0f));
                for (var i = 0; i < Stones; i++)
                {
                    float a0 = (i + 0.03f) / Stones * Mathf.PI * 2f, a1 = (i + 0.97f) / Stones * Mathf.PI * 2f; var tone = i % 2 == 0 ? Pale : "#BCAB8B"; float ri = Radius - 0.05f, ro = Radius + (i % 4 == 2 ? 0.66f : 0.56f), h = i % 4 == 2 ? 0.40f : 0.34f;
                    Wedge(c.With(tone, Craft.Stone), a0, a1, ri, ro, h);
                }
                c.With("#7E6C50", Craft.Stone, 0.7f).Ring(Radius + 0.24f, 0.24f, 64, 8);                    // derzlerin arkası dolu
                c.With(Brass, Craft.Shine).Ring(Radius - 0.06f, 0.075f, 72, 10);
                c.Push(Vector3.forward * 0.30f).With(Brass, Craft.Shine).Ring(Radius + 0.46f, 0.035f, 72, 7).Pop();
                c.Push(Vector3.back * 0.30f).With(Brass, Craft.Shine).Ring(Radius + 0.46f, 0.035f, 72, 7).Pop();
                // tepede kilit taşı: pirinç yıldız
                c.Push(new Vector3(0f, Radius + 0.52f, 0.30f)); for (var i = 0; i < 5; i++) { var q = Quaternion.Euler(0f, 0f, i * 72f); c.With(Brass, Craft.Shine).Push(q * Vector3.up * 0.10f, q).Leaf(Vector3.zero, Vector3.up, Vector3.forward, 0.32f, 0.22f, 0f, 3).Pop(); } c.With("#FF8B6A", Craft.Shine).Ball(Vector3.one * 0.10f, 14, 9).Pop();
                c.Pop();
                // halkayı kürsüye bağlayan iki omuz taşı
                foreach (var s in new[] { -1f, 1f }) { c.With(Dark, Craft.Stone).Push(new Vector3(s * 1.55f, Top + 0.30f, 0f), Quaternion.Euler(0f, 0f, s * 14f)).Box(new Vector3(0.9f, 0.95f, 0.98f), 0.08f).Pop(); c.With(Pale, Craft.Stone).Push(new Vector3(s * 1.75f, Top + 0.12f, 0f)).Box(new Vector3(1.05f, 0.26f, 1.2f), 0.05f).Pop(); }
                // sarmaşık: iki yandan tırmanır
                foreach (var s in new[] { -1f, 1f })
                {
                    var path = new List<Vector3>(); for (var i = 0; i <= 14; i++) { var a = (-90f + s * (38f + i * 7.5f)) * Mathf.Deg2Rad; path.Add(new Vector3(Mathf.Cos(a) * (Radius + 0.36f + 0.14f * Mathf.Sin(i * 1.3f)), Centre + Mathf.Sin(a) * (Radius + 0.36f + 0.14f * Mathf.Sin(i * 1.3f)), 0.36f + 0.05f * Mathf.Sin(i * 2.1f))); }
                    c.With("#6B5233", Craft.Wood).Tube(path, k => Mathf.Lerp(0.055f, 0.018f, k), 7);
                    for (var i = 1; i < path.Count; i++) for (var k = 0; k < 3; k++) { var d = Quaternion.Euler(0f, 0f, i * 47f + k * 118f) * Vector3.up + Vector3.forward * 0.5f; c.With((i + k) % 3 == 0 ? "#7DB84A" : "#4F9340", Craft.Paint).Leaf(path[i], d, Vector3.forward, 0.30f, 0.17f, 0.35f, 4); }
                    foreach (var i in new[] { 3, 8, 12 }) { c.Push(path[i] + Vector3.forward * 0.10f, Quaternion.Euler(0f, 180f, 0f)); HoopProp.Flower(c, Vector3.zero, 0.15f, i == 8 ? "#FFC24D" : "#F2F4FF"); c.Pop(); }
                }
            }, Craft.Sail);

            // ---- damgalar: her taşta bir ada işareti, alttan yukarı sırayla yanar
            _runes = Craft.Make(2f, 0f); _runes.SetFloat("_Glow", 0f);
            Craft.Put(transform, "gate_runes", c =>
            {
                c.Push(new Vector3(0f, Centre, 0f));
                for (var i = 0; i < Stones; i++)
                {
                    var a = (i + 0.5f) / Stones * 360f; var order = Mathf.Abs(Mathf.DeltaAngle(a, 270f)) / 180f; var p = Quaternion.Euler(0f, 0f, a) * Vector3.right * (Radius + 0.27f);
                    c.With("#5FD9E6", Craft.Shine, 1f, 2f + order * 0.84f); c.Push(p + Vector3.forward * (i % 4 == 2 ? 0.405f : 0.345f), Quaternion.Euler(0f, 0f, a - 90f));
                    switch (i % 4)
                    {
                        case 0: c.Ring(0.115f, 0.017f, 22, 6); c.Ball(Vector3.one * 0.038f, 10, 7); break;                                                             // güneş
                        case 1: for (var w = -1; w <= 1; w++) c.Tube(new[] { new Vector3(-0.13f, w * 0.075f, 0f), new Vector3(-0.045f, w * 0.075f + 0.035f, 0f), new Vector3(0.045f, w * 0.075f - 0.035f, 0f), new Vector3(0.13f, w * 0.075f, 0f) }, _ => 0.015f, 6); break;      // dalga
                        case 2: for (var k = 0; k < 5; k++) { var q = Quaternion.Euler(0f, 0f, k * 72f); c.Tube(Vector3.zero, q * Vector3.up * 0.15f, 0.022f, 0.008f, 6); } break;                                          // yıldız
                        default: { var sp = new List<Vector3>(); for (var k = 0; k <= 18; k++) { var b = k * 0.62f; var r = 0.012f + k * 0.0068f; sp.Add(new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, 0f)); } c.Tube(sp, _ => 0.015f, 6); break; }       // kabuk
                    }
                    c.Pop();
                }
                c.Pop();
            }, _runes, false);

            // ---- içi: ışık tüneli + arkasında yumuşak hale
            var sh = Shader.Find("Pofi/Portal");
            if (sh != null)
            {
                NoiseMap.Ensure(); _portal = new Material(sh); Earth(_portal);
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "gate_view"; Destroy(q.GetComponent<Collider>()); q.transform.SetParent(transform, false);
                q.transform.localPosition = new Vector3(0f, Centre, 0f); q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); q.transform.localScale = Vector3.one * (Radius * 2f - 0.10f);
                var qr = q.GetComponent<MeshRenderer>(); qr.sharedMaterial = _portal; qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; qr.receiveShadows = false;
                _portal.SetFloat("_Lit", _open ? 0.2f : 0f); _portal.SetFloat("_Fade", _open ? 1f : 0.72f);
            }
            _halo = GainFx.Glow(transform, new Color(0.42f, 0.86f, 1f), 0.5f, false); _halo.localPosition = new Vector3(0f, Centre, -0.35f); _halo.localScale = Vector3.zero;

            // ---- yıldız çemberleri: iki eğik pirinç halka, üstlerinde küçük gezegenler
            _ringA = Orbit("gate_orbit_a", Radius + 0.98f, new[] { ("#F2785C", 0.20f, 20f, false), ("#F6D37A", 0.13f, 150f, false), ("#7CC7E8", 0.25f, 255f, true) });
            _ringB = Orbit("gate_orbit_b", Radius + 1.30f, new[] { ("#8E7BD8", 0.23f, 75f, false), ("#8CCB6B", 0.16f, 205f, false), ("#FFE7B0", 0.11f, 320f, false) });

            // ---- süzülen kayalar
            var spots = new[] { new Vector3(-3.6f, 3.4f, -0.6f), new Vector3(3.5f, 4.5f, -0.9f), new Vector3(3.9f, 2.3f, 0.3f), new Vector3(-3.1f, 5.4f, -0.4f), new Vector3(1.6f, 6.2f, -0.8f) };
            for (var i = 0; i < spots.Length; i++)
            {
                var s = NatureMeshes.Stone(transform, Logic.Island.RockKind.Boulder, i % 5, 0.42f - i * 0.045f, i * 1.3f); if (s == null) break;
                s.localPosition = spots[i]; _rocks.Add((s, spots[i], i * 1.7f));
                foreach (var r in s.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private Transform Orbit(string key, float r, (string Hex, float R, float At, bool Belt)[] planets)
        {
            var t = Craft.Put(transform, key, c =>
            {
                c.With(Brass, Craft.Shine).Ring(r, 0.028f, 88, 7);
                for (var i = 0; i < 24; i++) { var a = i * 15f; c.Push(Quaternion.Euler(0f, 0f, a) * Vector3.right * r, Quaternion.Euler(0f, 0f, a)).Box(new Vector3(i % 6 == 0 ? 0.16f : 0.08f, 0.03f, 0.05f), 0.008f).Pop(); }
                foreach (var (hex, pr, at, belt) in planets)
                {
                    c.Push(Quaternion.Euler(0f, 0f, at) * Vector3.right * r); c.With(hex, Craft.Shine).Ball(Vector3.one * pr, 20, 14);
                    if (belt) c.Push(Vector3.zero, Quaternion.Euler(68f, 18f, 0f), new Vector3(1f, 1f, 0.25f)).With("#F4E3C0", Craft.Shine).Ring(pr * 1.6f, pr * 0.16f, 30, 6).Pop();
                    c.Pop();
                }
            }, null, false);
            t.localPosition = new Vector3(0f, Centre, 0f); return t;
        }

        /// <summary>Halkanın bir taşı: iç ve dış yay arasında, önü arkası pahlı kama.</summary>
        private static void Wedge(Craft c, float a0, float a1, float ri, float ro, float h)
        {
            const int n = 4; const float b = 0.045f; Vector3 P(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            foreach (var s in new[] { 1f, -1f })
            {
                c.Sheet(n, 1, (u, w) => P(Mathf.Lerp(a0 + b * 0.35f, a1 - b * 0.35f, u), Mathf.Lerp(ri + b, ro - b, w), s * h), new Vector2((a1 - a0) * ro, ro - ri), s < 0f);
                c.Sheet(n, 1, (u, w) => P(Mathf.Lerp(a0, a1, u), Mathf.Lerp(ro - b, ro, w), s * Mathf.Lerp(h, h - b, w)), new Vector2((a1 - a0) * ro, b), s < 0f, (u, w) => 1.1f);
                c.Sheet(n, 1, (u, w) => P(Mathf.Lerp(a0, a1, u), Mathf.Lerp(ri, ri + b, w), s * Mathf.Lerp(h - b, h, w)), new Vector2((a1 - a0) * ri, b), s < 0f, (u, w) => 1.0f);
            }
            c.Sheet(n, 1, (u, w) => P(Mathf.Lerp(a0, a1, u), ro, Mathf.Lerp(h - b, -h + b, w)), new Vector2((a1 - a0) * ro, h * 2f));
            c.Sheet(n, 1, (u, w) => P(Mathf.Lerp(a0, a1, u), ri, Mathf.Lerp(-h + b, h - b, w)), new Vector2((a1 - a0) * ri, h * 2f), false, (u, w) => 0.7f);
            c.Sheet(1, 1, (u, w) => P(a0, Mathf.Lerp(ri, ro, u), Mathf.Lerp(h - b, -h + b, w)), new Vector2(ro - ri, h * 2f), true, (u, w) => 0.6f);
            c.Sheet(1, 1, (u, w) => P(a1, Mathf.Lerp(ri, ro, u), Mathf.Lerp(h - b, -h + b, w)), new Vector2(ro - ri, h * 2f), false, (u, w) => 0.6f);
        }

        /// <summary>"Gir": yüzey dalgalanır, bütün damgalar yanar, çevredeki yapraklar içeri döner (geçişin başı).</summary>
        public void Ripple() { _ripple = 0f; _lit = 1f; Whirl.Play(transform, Centre + Radius, Whirl.Petals, 60, Radius + 0.6f); }

        private void Update()
        {
            var dt = Time.deltaTime; _t += dt;
            var w = _world != null ? _world.Walker : null; var d = w != null ? Vector3.Distance(w.transform.position, transform.position) : 99f;
            if (d > 70f) return;                                       // uzaktayken yalnız duruş
            var near = _open && d < NearDist;
            if (near && !_told && Approached != null) _told = Approached();
            _lit = Mathf.MoveTowards(_lit, near ? 1f : 0f, dt / 1.6f);
            _spin += dt * (_open ? Mathf.Lerp(9f, 34f, _lit) : 2f) * (UI.Theme.ReduceMotion ? 0.3f : 1f);
            if (_ringA != null) _ringA.localRotation = Quaternion.Euler(16f * Mathf.Sin(_t * 0.23f), 24f + 10f * Mathf.Sin(_t * 0.17f), _spin);
            if (_ringB != null) _ringB.localRotation = Quaternion.Euler(-20f + 8f * Mathf.Sin(_t * 0.19f), -30f, -_spin * 0.7f);
            foreach (var (t, at, ph) in _rocks) { t.localPosition = at + Vector3.up * Mathf.Sin(_t * 0.7f + ph) * 0.16f; t.localRotation = Quaternion.Euler(Mathf.Sin(_t * 0.3f + ph) * 8f, _t * 6f + ph * 40f, 0f); }
            if (_runes != null) _runes.SetFloat("_Glow", _open ? _lit * 1.02f : 0f);
            if (_ripple >= 0f) { _ripple += dt; if (_ripple > 2f) _ripple = -1f; }
            if (_portal != null) { _portal.SetFloat("_Lit", _open ? Mathf.Lerp(0.25f, 1f, _lit) : 0f); _portal.SetFloat("_Ripple", _ripple >= 0f ? Mathf.Exp(-_ripple * 1.6f) : 0f); }
            if (_halo != null) _halo.localScale = Vector3.one * Radius * (_open ? 2.7f + 0.8f * _lit + 0.08f * Mathf.Sin(_t * 1.6f) : 0f);
        }

        private void OnDestroy() { if (_portal != null) Destroy(_portal); if (_runes != null) Destroy(_runes); }
    }
}
