using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Kamp ateşi (23 Aralık 2026, kullanıcı: "daha detaylı, gerçekçi, gösterişli"): taş halka, kül yatağı, nabız gibi atan korlar, çadır gibi
    /// çatılmış yarma odunlar (uçları kömürleşmiş), üstünde üç ayaklı askıda çaydanlık. Alev, kıvılcım ve duman tek ağdadır (Pofi/Flame).
    /// "Odun at" ile alev taşar, coşku saatler içinde söner.
    /// </summary>
    public sealed class Campfire : MonoBehaviour
    {
        /// <summary>Adadaki kamp ateşi (yoksa null).</summary>
        public static Campfire Instance { get; private set; }

        private Light _light; private Material _fire, _embers; private Transform _kettle; private float _base, _boost, _heat, _now = 1f; private static Mesh _mesh;

        /// <summary>Süs modelinin yerine ateşi kurar; <paramref name="scale"/> taş halkanın çapı (m).</summary>
        public static Campfire Light(Transform at, float scale)
        {
            foreach (var r in at.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            var root = new GameObject("campfire").transform; root.SetParent(at, false); root.localScale = Vector3.one * Mathf.Max(0.6f, scale / 1.7f); var c = root.gameObject.AddComponent<Campfire>(); c.Make(); Instance = c; return c;
        }

        internal static void Preview_fire(Transform t) => new GameObject("fire").AddComponent<Campfire>().MakeAt(t);
        private void MakeAt(Transform t) { transform.SetParent(t, false); Make(); }

        private void Make()
        {
            Craft.Put(transform, "fire_stones", c =>
            {
                var rnd = new System.Random(11); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
                // kül yatağı ve is: ortası açık gri, kenarı koyu
                c.Kind = Craft.Stone; c.Sheet(26, 7, (u, w) => { var a = u * Mathf.PI * 2f; var r = w * 0.74f; return new Vector3(Mathf.Cos(a) * r, 0.055f + 0.035f * (1f - w) + 0.012f * Mathf.Sin(a * 7f + w * 9f), Mathf.Sin(a) * r); }, new Vector2(2f, 0.7f), true, (u, w) => Mathf.Lerp(0.95f, 0.55f, w * w), (u, w) => Color.Lerp(UI.Theme.Hex("#B9B2A8"), UI.Theme.Hex("#4A3F38"), Mathf.SmoothStep(0f, 1f, w)));
                for (var i = 0; i < 13; i++)
                {
                    var a = i / 13f * Mathf.PI * 2f + R(-0.05f, 0.05f); var s = new Vector3(R(0.17f, 0.23f), R(0.13f, 0.19f), R(0.14f, 0.19f)); var p = new Vector3(Mathf.Cos(a) * 0.86f, s.y * 0.55f, Mathf.Sin(a) * 0.86f); var ph = R(0f, 9f);
                    c.With(new[] { "#A79F92", "#8F8A83", "#B8AC98", "#7F7B78" }[i % 4], Craft.Stone, R(0.85f, 1f)).Push(p, Quaternion.Euler(R(-8f, 8f), -a * Mathf.Rad2Deg + 90f, R(-10f, 10f)), s).Ball(Vector3.one, 16, 10, d => 1f + 0.09f * Mathf.Sin(d.x * 4f + ph) * Mathf.Cos(d.y * 5f + ph) + 0.05f * Mathf.Sin(d.z * 7f + ph)).Pop();
                    // içe bakan yüzde is
                    c.With("#2E2926", Craft.Stone, 0.8f).Push(new Vector3(Mathf.Cos(a) * 0.72f, s.y * 0.50f, Mathf.Sin(a) * 0.72f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f), new Vector3(s.x * 0.72f, s.y * 0.75f, 0.06f)).Ball(Vector3.one, 12, 7).Pop();
                }
                for (var i = 0; i < 16; i++) { var a = R(0f, 6.28f); var r = R(1.02f, 1.35f); var q = R(0.02f, 0.05f); c.With(i % 2 == 0 ? "#9C9488" : "#5C4A3B", i % 2 == 0 ? Craft.Stone : Craft.Wood).Push(new Vector3(Mathf.Cos(a) * r, q * 0.5f, Mathf.Sin(a) * r), Quaternion.Euler(0f, R(0f, 360f), 0f), new Vector3(q * (i % 2 == 0 ? 1.3f : 3f), q, q)).Ball(Vector3.one, 8, 5).Pop(); }
            });
            Craft.Put(transform, "fire_logs", c =>
            {
                var rnd = new System.Random(5); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
                void Log(Vector3 foot, Vector3 head, float r)
                {
                    // kabuk → kömür: ağacın içe bakan ucu kararır, kesik yüzünde halkalar
                    var dir = (head - foot).normalized; var mid = Vector3.Lerp(foot, head, 0.55f); c.With("#7A5638", Craft.Wood).Tube(new[] { foot, Vector3.Lerp(foot, mid, 0.5f) + new Vector3(R(-0.01f, 0.01f), 0f, R(-0.01f, 0.01f)), mid }, k => r * Mathf.Lerp(1f, 0.93f, k), 11);
                    c.With("#2A211C", Craft.Wood, 0.7f, 1.62f).Tube(new[] { mid, Vector3.Lerp(mid, head, 0.6f), head }, k => r * Mathf.Lerp(0.94f, 0.55f, k), 11);
                    c.With("#E0B982", Craft.Wood).Cap(foot, -dir, r * 0.99f, 14); c.With("#B98A55", Craft.Wood).Push(foot - dir * 0.004f, Quaternion.LookRotation(dir)).Ring(r * 0.62f, 0.006f, 16, 4).Ring(r * 0.34f, 0.006f, 12, 4).Pop();
                }
                for (var i = 0; i < 6; i++) { var a = i / 6f * Mathf.PI * 2f + R(-0.12f, 0.12f); var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Log(o * R(0.56f, 0.62f) + Vector3.up * 0.09f, new Vector3(-o.z * 0.05f, R(0.62f, 0.74f), o.x * 0.05f) - o * 0.03f, R(0.066f, 0.088f)); }
                Log(new Vector3(-0.5f, 0.12f, 0.22f), new Vector3(0.36f, 0.14f, -0.10f), 0.085f); Log(new Vector3(0.45f, 0.12f, 0.30f), new Vector3(-0.30f, 0.16f, -0.18f), 0.078f);
                // çaydanlık askısı: üç sırık, düğüm, zincir
                for (var i = 0; i < 3; i++) { var a = (i * 120f + 30f) * Mathf.Deg2Rad; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); c.With("#9A744B", Craft.Wood).Tube(new[] { o * 1.16f + Vector3.down * 0.05f, o * 0.58f + Vector3.up * 1.02f, -o * 0.07f + Vector3.up * 2.12f }, k => Mathf.Lerp(0.042f, 0.030f, k), 8); }
                for (var i = 0; i < 4; i++) c.With("#D9B27A", Craft.Weave).Push(Vector3.up * (1.92f + i * 0.035f), Quaternion.Euler(90f, i * 40f, 0f)).Ring(0.075f, 0.02f, 14, 6).Pop();
            });
            _embers = Craft.Make(2f, 0f); _embers.SetFloat("_Glow", 1f);
            Craft.Put(transform, "fire_embers", c =>
            {
                var rnd = new System.Random(8); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
                for (var i = 0; i < 46; i++) { var a = R(0f, 6.28f); var r = 0.50f * Mathf.Sqrt(R(0f, 1f)); var s = R(0.035f, 0.075f); var hot = 1f - r / 0.6f; c.With(hot > 0.55f ? "#FFB03A" : hot > 0.25f ? "#FF6A1C" : "#B8350F", Craft.Stone, 1f, Mathf.Lerp(0.35f, 1.25f, hot)).Push(new Vector3(Mathf.Cos(a) * r, 0.085f + 0.05f * hot, Mathf.Sin(a) * r), Quaternion.Euler(R(0f, 90f), R(0f, 360f), 0f), new Vector3(s * 1.2f, s * 0.8f, s)).Ball(Vector3.one, 7, 5).Pop(); }
            }, _embers, false);
            _kettle = Craft.Put(transform, "fire_kettle", c =>
            {
                for (var i = 0; i < 7; i++) c.With("#8D8578", Craft.Shine).Push(Vector3.down * (0.03f + i * 0.055f), Quaternion.Euler(0f, i * 90f, 0f)).Ring(0.026f, 0.008f, 10, 5).Pop();
                c.Push(Vector3.down * 0.78f); c.With("#C96A3A", Craft.Shine).Lathe(new[] { new Vector2(0f, -0.17f), new Vector2(0.14f, -0.165f), new Vector2(0.215f, -0.08f), new Vector2(0.20f, 0.04f), new Vector2(0.12f, 0.115f), new Vector2(0.10f, 0.13f) }, 26, false, null, k => Mathf.Lerp(0.42f, 1.05f, k));
                c.With("#D98A50", Craft.Shine).Lathe(new[] { new Vector2(0.115f, 0.125f), new Vector2(0.07f, 0.165f), new Vector2(0.022f, 0.175f), new Vector2(0.028f, 0.205f), new Vector2(0f, 0.222f) }, 20); c.With("#C96A3A", Craft.Shine).Tube(new[] { new Vector3(0.17f, -0.03f, 0f), new Vector3(0.27f, 0.02f, 0f), new Vector3(0.30f, 0.11f, 0f), new Vector3(0.345f, 0.135f, 0f) }, k => Mathf.Lerp(0.045f, 0.022f, k), 10);
                c.With("#6B4A30", Craft.Wood).Tube(new[] { new Vector3(-0.13f, 0.09f, 0f), new Vector3(-0.17f, 0.24f, 0f), new Vector3(-0.08f, 0.37f, 0f), new Vector3(0.08f, 0.37f, 0f), new Vector3(0.17f, 0.24f, 0f), new Vector3(0.13f, 0.09f, 0f) }, _ => 0.014f, 7).Pop();
            }); _kettle.localPosition = Vector3.up * 1.96f;

            NoiseMap.Ensure(); var sh = Shader.Find("Pofi/Flame"); if (sh != null)
            {
                _fire = new Material(sh) { name = "campfire" }; var go = new GameObject("fire_flames"); go.transform.SetParent(transform, false); go.AddComponent<MeshFilter>().sharedMesh = Flames(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = _fire; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            var lgo = new GameObject("fire_light"); lgo.transform.SetParent(transform, false); lgo.transform.localPosition = Vector3.up * 0.75f; _light = lgo.AddComponent<Light>(); _light.type = LightType.Point; _light.color = new Color(1f, 0.56f, 0.24f); _light.range = 8.5f; _light.intensity = _base = 2.0f; _light.shadows = LightShadows.None;
        }

        // köşe rengi 0..1 aralığında kalsın: en / 2, boy / 4
        private static Mesh Flames()
        {
            if (_mesh != null) return _mesh; var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>(); var rnd = new System.Random(3); float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            void Q(Vector3 p, float w, float h, float kind, float seed) { var b = v.Count; for (var i = 0; i < 4; i++) { v.Add(p); uv.Add(new Vector2(i == 0 || i == 1 ? 0f : 1f, i == 0 || i == 3 ? 0f : 1f)); c.Add(new Color(seed, w * 0.5f, h * 0.25f, kind)); } t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            void Tall(Vector3 p, float w, float h, float seed) { const int n = 6; var b = v.Count; for (var i = 0; i <= n; i++) for (var s = 0; s < 2; s++) { v.Add(p); uv.Add(new Vector2(s, i / (float)n)); c.Add(new Color(seed, w * 0.5f, h * 0.25f, 0.67f)); } for (var i = 0; i < n; i++) { var q = b + i * 2; t.AddRange(new[] { q, q + 2, q + 3, q, q + 3, q + 1 }); } }
            Q(Vector3.up * 0.05f, 2f, 0f, 0f, 0.5f);
            for (var i = 0; i < 7; i++) Q(new Vector3(R(-0.1f, 0.1f), 1.25f, R(-0.1f, 0.1f)), 0.75f, 3.4f, 0.34f, i / 7f);
            foreach (var (x, z, w, h, s) in new[] { (-0.24f, 0.18f, 0.62f, 0.85f, 0.13f), (0.26f, 0.14f, 0.60f, 0.92f, 0.37f), (0.02f, 0.24f, 0.66f, 1.05f, 0.71f), (0f, 0f, 1.02f, 1.62f, 0.05f), (-0.16f, -0.16f, 0.72f, 1.20f, 0.52f), (0.18f, -0.18f, 0.66f, 1.05f, 0.88f) }) Tall(new Vector3(x, 0.08f, z), w, h, s);
            for (var i = 0; i < 26; i++) Q(new Vector3(R(-0.2f, 0.2f), R(0.2f, 0.7f), R(-0.2f, 0.2f)), R(0.03f, 0.07f), R(1.6f, 3.6f), 1f, R(0f, 1f));
            _mesh = new Mesh { name = "campfire_flames" }; _mesh.SetVertices(v); _mesh.SetUVs(0, uv); _mesh.SetColors(c); _mesh.SetTriangles(t, 0); _mesh.bounds = new Bounds(Vector3.up * 2f, new Vector3(5f, 7f, 5f)); return _mesh;
        }

        /// <summary>Odun at (GB18): alevler bir an büyür, ışık parlar; <paramref name="heat"/> 0..1 kalıcı coşku (saatler içinde söner).</summary>
        public void Stoke(float heat) { _boost = 1f; _heat = Mathf.Clamp01(heat); }

        /// <summary>Kayıttan gelen coşku (adaya girerken).</summary>
        public void SetHeat(float heat) => _heat = Mathf.Clamp01(heat);

        /// <summary>Odunlar Okti'nin elinden ateşe uçar, her düşüşte alev taşar, halka yayılır, kıvılcım saçılır.</summary>
        public void StokeFx(Vector3 from, float heat, Sprite wood, Camera cam) => StartCoroutine(StokeSeq(from, heat));

        private IEnumerator StokeSeq(Vector3 from, float heat)
        {
            var to = transform.position + Vector3.up * 0.45f;
            for (var i = 0; i < 2; i++)
            {
                var ii = i; var log = Craft.Put(transform, "stoke_log", c => { c.With("#7A5638", Craft.Wood).Tube(Vector3.left * 0.36f, Vector3.right * 0.36f, 0.085f, 0.08f, 12); c.With("#E8C48E", Craft.Wood).Cap(Vector3.left * 0.362f, Vector3.left, 0.084f, 14).Cap(Vector3.right * 0.362f, Vector3.right, 0.08f, 14); }); Audio.Sfx.Play(Audio.SfxKind.Tap);
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { var e = t * t * (3f - 2f * t); log.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.3f; log.rotation = Quaternion.Euler(t * 420f, 40f + ii * 90f, t * 160f); yield return null; }
                Destroy(log.gameObject); _boost = 1.25f; _heat = Mathf.Clamp01(Mathf.Max(_heat, heat * (i + 1) / 2f));
                Ripple.Spawn(transform.position + Vector3.up * 0.06f, 1.1f + i * 0.4f, 2, new Color(1f, 0.6f, 0.25f)); for (var k = 0; k < 9; k++) StartCoroutine(Ember(k + i * 9)); Audio.Sfx.Play(Audio.SfxKind.Whoosh); yield return new WaitForSeconds(0.18f);
            }
            _heat = Mathf.Clamp01(heat);
        }

        /// <summary>Kıvılcım: ateşin içinden dönerek yükselir, savrulur, söner (ParticleSystem yok).</summary>
        private IEnumerator Ember(int seed)
        {
            var rnd = new System.Random(seed * 7919 + (int)(Time.time * 10f)); var g = GainFx.Glow(transform, new Color(1f, 0.55f + 0.3f * (float)rnd.NextDouble(), 0.15f), 1.2f, false); var a = (float)rnd.NextDouble() * Mathf.PI * 2f; var v = new Vector3(Mathf.Cos(a) * 0.9f, 2.2f + 1.6f * (float)rnd.NextDouble(), Mathf.Sin(a) * 0.9f); var p = new Vector3(Mathf.Cos(a) * 0.15f, 0.4f, Mathf.Sin(a) * 0.15f); var life = 0.9f + 0.7f * (float)rnd.NextDouble(); var size = 0.12f + 0.1f * (float)rnd.NextDouble();
            for (var t = 0f; t < life; t += Time.deltaTime) { p += v * Time.deltaTime; v.y -= 0.8f * Time.deltaTime; v.x += Mathf.Sin(t * 9f + seed) * 1.4f * Time.deltaTime; g.localPosition = p; g.localScale = Vector3.one * size * (1f - t / life) * (0.8f + 0.4f * Mathf.Sin(t * 40f)); yield return null; }
            Destroy(g.gameObject);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; if (_fire != null) Destroy(_fire); if (_embers != null) Destroy(_embers); }

        private void Update()
        {
            if (_light == null) return; var t = Time.time; _boost = Mathf.MoveTowards(_boost, 0f, Time.deltaTime / 2.5f);
            var want = 0.95f + 0.45f * _heat + 0.8f * Mathf.Sin(Mathf.Clamp01(_boost) * Mathf.PI * 0.5f) + Mathf.Max(0f, _boost - 1f) * 1.8f; _now = Mathf.Lerp(_now, want, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (_fire != null) { _fire.SetFloat("_Heat", _now); _fire.SetVector("_Gust", new Vector4(0.16f + 0.12f * Mathf.Sin(t * 0.5f), 0f, 0.08f + 0.08f * Mathf.Sin(t * 0.37f + 1f), 0f)); }
            if (_embers != null) _embers.SetFloat("_Glow", (0.75f + 0.35f * _heat + 0.4f * _boost) * (0.85f + 0.15f * Mathf.Sin(t * 1.9f) + 0.06f * Mathf.Sin(t * 7f)));
            if (_kettle != null) _kettle.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2.2f, Mathf.Sin(t * 0.4f) * 14f, Mathf.Sin(t * 0.9f + 1f) * 2.6f);
            _light.intensity = _base * (1f + 0.5f * _heat + 1.2f * _boost) * (0.82f + 0.12f * Mathf.Sin(t * 13f) + 0.08f * Mathf.Sin(t * 29f + 1.3f) + 0.06f * Mathf.PerlinNoise(t * 5f, 0.3f));
        }
    }
}
