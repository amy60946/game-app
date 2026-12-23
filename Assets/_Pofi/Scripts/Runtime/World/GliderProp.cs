using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Vatoz kanat (23 Aralık 2026, kullanıcı: "karakter bir taşıta binsin, kollarını açıp uçuyor görünüyor"): çizgili kumaştan vatoz
    /// biçimli kanat, altında halatlarla asılı hasır sepet. Rüzgâr Tepesi'nde rampada bekler, süzülüş oyununda Okti içinde oturur.
    /// Okti'nin yeri <see cref="Seat"/>; kanat uçları <see cref="Flap"/> ile çırpar, kuyruk kendiliğinden dalgalanır.
    /// </summary>
    public sealed class GliderProp : MonoBehaviour
    {
        public Transform Seat { get; private set; }
        public Transform Basket { get; private set; }
        /// <summary>Kanat çırpma gücü 0..1 ve dönüş eğimi (−1 sol … 1 sağ).</summary>
        public float Flap, Bank;

        private Transform _wing, _left, _right; private readonly List<Transform> _tail = new List<Transform>(); private float _t;
        private static readonly string[] Stripes = { "#F06A4E", "#FFF1D2", "#2FA9B8", "#FFF1D2" };

        /// <summary>Kanat açıklığı ~5,2 m, sepet ağzı 0 yüksekliğinde; ileri +z.</summary>
        public static GliderProp Make(Transform parent, bool shadow = true)
        {
            var go = new GameObject("glider"); go.transform.SetParent(parent, false); var g = go.AddComponent<GliderProp>(); g.Craft_(shadow); return g;
        }

        // vatoz kanadının üstten biçimi: u = −1..1 (kanat ucu), w = 0..1 (arka → ön)
        private static Vector3 Wing(float u, float w)
        {
            var s = Mathf.Abs(u); var front = Mathf.Lerp(1.55f, -0.35f, Mathf.Pow(s, 1.35f)); var back = Mathf.Lerp(-1.15f, -0.62f, Mathf.Pow(s, 0.8f)) + 0.22f * Mathf.Sin(s * Mathf.PI * 2f);
            var z = Mathf.Lerp(back, front, w); var camber = Mathf.Sin(w * Mathf.PI) * 0.34f * (1f - s * 0.75f); var arch = -0.10f - 0.55f * s * s + 0.12f * s;
            return new Vector3(u * 2.6f, camber + arch, z);
        }

        private void Craft_(bool shadow)
        {
            _wing = new GameObject("wing").transform; _wing.SetParent(transform, false); _wing.localPosition = new Vector3(0f, 2.15f, 0.05f);
            Transform Half(string name, float sgn) => Craft.Put(_wing, name, c =>
            {
                c.Kind = Craft.Cloth;
                c.Sheet(28, 14, (u, w) => Wing(sgn * u, w), new Vector2(2.6f, 2.4f), sgn < 0f, (u, w) => Mathf.Lerp(0.82f, 1.05f, w), (u, w) =>
                {
                    // çizgiler öne doğru kıvrılır; ön kenar ve uçlar tek renk
                    if (w > 0.93f || u > 0.955f) return UI.Theme.Hex("#C94A38"); return UI.Theme.Hex(Stripes[Mathf.Clamp((int)((u * 6.4f + (1f - w) * 0.9f)), 0, 99) % 4]);
                });
                // kaburgalar (altta): bambu
                c.With("#D9A95E", Craft.Wood); for (var i = 0; i < 4; i++) { var u = 0.10f + i * 0.27f; var path = new List<Vector3>(); for (var k = 0; k <= 8; k++) path.Add(Wing(sgn * u, k / 8f) + Vector3.down * 0.035f); c.Tube(path, k => 0.026f, 6); }
                var edge = new List<Vector3>(); for (var k = 0; k <= 16; k++) edge.Add(Wing(sgn * k / 16f, 1f)); c.With("#B9813F", Craft.Wood).Tube(edge, k => Mathf.Lerp(0.045f, 0.02f, k), 7);
            }, Craft.Sail, shadow);
            _left = Half("wing_l", -1f); _right = Half("wing_r", 1f);
            // vatozun başı: iki lob ve güler gözler
            Craft.Put(_wing, "wing_head", c =>
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    c.With("#C94A38", Craft.Cloth).Push(new Vector3(s * 0.24f, -0.06f, 1.66f), Quaternion.Euler(10f, s * -10f, 0f), new Vector3(0.12f, 0.07f, 0.30f)).Ball(Vector3.one, 14, 9).Pop();
                    c.With("#FFFFFF", Craft.Shine).Push(new Vector3(s * 0.50f, 0.05f, 1.33f)).Ball(Vector3.one * 0.12f, 16, 11).Pop(); c.With("#23324A", Craft.Shine).Push(new Vector3(s * 0.51f, 0.06f, 1.405f)).Ball(Vector3.one * 0.07f, 14, 9).Pop();
                }
            }, null, shadow);
            // kuyruk: ince halat, ucunda kurdeleler
            var last = _wing; for (var i = 0; i < 6; i++)
            {
                var k = i; var t = Craft.Put(last, "tail" + (i == 5 ? "end" : ""), c =>
                {
                    c.With("#2FA9B8", Craft.Cloth).Tube(Vector3.zero, Vector3.back * 0.42f, 0.045f, 0.036f, 8);
                    if (k == 5) for (var q = -1; q <= 1; q += 2) c.With("#FFC24D", Craft.Cloth).Leaf(Vector3.back * 0.40f, new Vector3(q * 0.8f, 0f, -1f), Vector3.up, 0.5f, 0.2f, 0.2f);
                }, Craft.Sail, shadow); t.localPosition = i == 0 ? new Vector3(0f, -0.06f, -1.12f) : Vector3.back * 0.41f; _tail.Add(t); last = t;
            }
            Basket = Craft.Put(transform, "glider_basket", c =>
            {
                float W(float a, float y) => 1f + 0.16f * Mathf.Cos(a * 2f);
                var outer = new[] { new Vector2(0f, -0.62f), new Vector2(0.42f, -0.61f), new Vector2(0.52f, -0.52f), new Vector2(0.60f, -0.25f), new Vector2(0.66f, 0f) };
                c.With("#D2A05A", Craft.Weave).Lathe(outer, 34, false, W, k => Mathf.Lerp(0.6f, 1.06f, k)); c.With("#A97838", Craft.Weave).Lathe(new[] { new Vector2(0f, -0.54f), new Vector2(0.44f, -0.53f), new Vector2(0.60f, -0.01f) }, 34, true, W, k => Mathf.Lerp(0.42f, 0.9f, k));
                var rim = new List<Vector3>(); for (var i = 0; i < 40; i++) { var a = i * Mathf.PI / 20f; rim.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.64f * W(a, 0f)); } c.With("#E9BE78", Craft.Weave).Tube(rim, _ => 0.062f, 9, true);
                var band = new List<Vector3>(); for (var i = 0; i < 40; i++) { var a = i * Mathf.PI / 20f; band.Add(new Vector3(Mathf.Cos(a) * 0.605f * W(a, 0f), -0.27f, Mathf.Sin(a) * 0.605f * W(a, 0f))); } c.With("#F06A4E", Craft.Cloth).Tube(band, _ => 0.045f, 8, true);
                // yastık ve kum torbaları
                c.With("#2FA9B8", Craft.Cloth).Push(new Vector3(0f, -0.46f, 0f), Quaternion.identity, new Vector3(0.44f, 0.10f, 0.42f)).Ball(Vector3.one, 20, 10).Pop();
                foreach (var a in new[] { 0.7f, 2.4f, 3.9f, 5.5f }) { var p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.70f * W(a, 0f); c.With("#E6D3A8", Craft.Cloth).Push(p + Vector3.down * 0.30f, Quaternion.identity, new Vector3(0.10f, 0.14f, 0.10f)).Ball(Vector3.one, 12, 9).Pop(); c.With("#8A6A3E", Craft.Weave).Tube(p, p + Vector3.down * 0.18f, 0.014f, 0.014f, 5); }
                // önde pirinç fener
                c.With("#E8B24A", Craft.Shine).Push(new Vector3(0f, 0.02f, 0.80f)).Ring(0.075f, 0.016f, 18, 6).Ball(new Vector3(0.05f, 0.07f, 0.05f), 12, 8).Pop();
            }, Craft.Sail, shadow);
            // askı halatları: sepetin dört köşesinden kaburgalara
            Craft.Put(transform, "glider_ropes", c =>
            {
                c.With("#B08A55", Craft.Weave); foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                { var a = new Vector3(sx * 0.62f, 0.02f, sz * 0.36f); var b = _wingAt + Wing(sx * 0.30f, sz > 0f ? 0.78f : 0.24f) + Vector3.down * 0.05f; c.Tube(new[] { a, Vector3.Lerp(a, b, 0.5f) + new Vector3(sx * 0.05f, -0.03f, 0f), b }, _ => 0.021f, 6); c.Push(a).Ring(0.05f, 0.016f, 12, 5).Pop(); }
            }, null, shadow);
            Seat = new GameObject("seat").transform; Seat.SetParent(transform, false); Seat.localPosition = new Vector3(0f, -0.40f, 0.02f);
        }

        private float _beat;      // kanat evresi ayrı birikir: hız değişince kanat sıçramaz
        private static readonly Vector3 _wingAt = new Vector3(0f, 2.15f, 0.05f);

        private void Update()
        {
            _t += Time.deltaTime; var k = UI.Theme.ReduceMotion ? 0.25f : 1f; _beat += Time.deltaTime * Mathf.Lerp(1.7f, 7.5f, Flap); var beat = Mathf.Sin(_beat) * Mathf.Lerp(2.4f, 13f, Flap) * k;
            if (_left != null) { _left.localRotation = Quaternion.Euler(0f, 0f, -beat + Bank * 6f); _right.localRotation = Quaternion.Euler(0f, 0f, beat + Bank * 6f); }
            for (var i = 0; i < _tail.Count; i++) _tail[i].localRotation = Quaternion.Euler(Mathf.Sin(_t * 2.1f - i * 0.7f) * 5f * k + (i == 0 ? 8f : 0f), Mathf.Sin(_t * 1.6f - i * 0.8f) * 9f * k + Bank * 8f, 0f);
            if (Basket != null) Basket.localRotation = Quaternion.Euler(Mathf.Sin(_t * 1.3f) * 1.6f * k, 0f, Mathf.Sin(_t * 1.1f) * 2f * k - Bank * 4f);
        }
    }
}
