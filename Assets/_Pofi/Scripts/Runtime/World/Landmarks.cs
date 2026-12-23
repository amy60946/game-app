using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>Hafifçe dönen/sallanan parça: fırıldak, bayrak direği, değirmen kanadı.</summary>
    internal sealed class Turn : MonoBehaviour
    {
        public Vector3 Axis = Vector3.forward; public float Speed = 40f, Sway, SwayHz = 0.4f, Bob; private Quaternion _q; private Vector3 _p; private float _a, _ph;
        public static Turn Add(Transform t, Vector3 axis, float speed, float sway = 0f, float hz = 0.4f, float bob = 0f) { var w = t.gameObject.AddComponent<Turn>(); w.Axis = axis; w.Speed = speed; w.Sway = sway; w.SwayHz = hz; w.Bob = bob; return w; }
        private void Start() { _q = transform.localRotation; _p = transform.localPosition; _ph = (transform.position.x * 1.7f + transform.position.z) % 6.28f; }
        private void Update()
        {
            var k = UI.Theme.ReduceMotion ? 0.25f : 1f; _a = Mathf.Repeat(_a + Speed * k * Time.deltaTime, 360f);
            transform.localRotation = _q * Quaternion.AngleAxis(_a + Sway * k * Mathf.Sin(Time.time * SwayHz * 6.2832f + _ph), Axis); if (Bob > 0f) transform.localPosition = _p + Vector3.up * Mathf.Sin(Time.time * 0.9f + _ph) * Bob * k;
        }
    }

    /// <summary>
    /// Adadaki büyük yerler, kodla ve oyunun kendi diliyle (23 Aralık 2026, kullanıcı: "Dağ"daki üst üste beş taş anlamsız; Rüzgâr
    /// Tepesi'nde kar ayrıntısı eksik). Her yer içindeki oyunu dışarıdan gösterir: Bulut Basamakları'nda sarmal çıkan otlu kayalar bulut
    /// halkasına girer; Rüzgâr Tepesi'nde vatoz kanat rampada uçuşa hazır bekler.
    /// </summary>
    internal static class Landmarks
    {
        /// <summary>Bulut Basamakları (region_mountain): ortada sivri kaya, çevresinde sarmal basamaklar, tepede bulut ve bayrak; önünde iz kapısı.</summary>
        public static void CloudSteps(MapWorld world, Transform root, float yaw)
        {
            var t = new GameObject("cloud_steps").transform; t.SetParent(root, false); t.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);       // +z = kapı yönü
            // sivri kaya: üç kalıp iç içe, aşağı doğru genişler
            void Rock(RockKind k, int v, Vector3 at, float r, float y, float tall = 1f) { var s = NatureMeshes.Stone(t, k, v, r, y); if (s == null) return; s.localPosition = at; if (tall != 1f) s.localScale = new Vector3(1f, tall, 1f); }
            foreach (var (k, v, x, z, r, yw, tall) in new[] { (RockKind.Spire, 1, 0f, -1.5f, 1.35f, 1.1f, 2.0f), (RockKind.Spire, 3, 0.95f, -2.1f, 1.15f, 2.6f, 1.55f), (RockKind.Spire, 0, -0.95f, -1.9f, 1.10f, 0.2f, 1.30f), (RockKind.Spire, 4, 0.35f, -0.75f, 0.95f, 3.4f, 0.95f), (RockKind.Spire, 2, -0.75f, -0.95f, 0.85f, 4.1f, 0.72f), (RockKind.Boulder, 4, -2.7f, -0.7f, 0.80f, 2.2f, 0.8f), (RockKind.Boulder, 0, 2.75f, -1.5f, 0.92f, 0.9f, 0.8f), (RockKind.Boulder, 1, 1.35f, 0.15f, 0.55f, 1.9f, 0.8f), (RockKind.Slab, 2, 0.1f, -1.3f, 2.5f, 0.6f, 0.9f) }) Rock(k, v, new Vector3(x, 0.05f, z), r, yw, tall);
            // sarmal basamaklar: aşağıdan yukarı küçülen düz kayalar, üstünde ot ve çiçek; oyundakilerle aynı biçim
            const int n = 10; var plants = new[] { PlantKind.Daisy, PlantKind.Clover, PlantKind.Fern, PlantKind.Lupin };
            for (var i = 0; i < n; i++)
            {
                var k = i / (float)(n - 1); var a = (50f + i * 40f) * Mathf.Deg2Rad; var rad = Mathf.Lerp(2.45f, 1.45f, k); var at = new Vector3(Mathf.Cos(a) * rad, 0.45f + i * 0.66f, Mathf.Sin(a) * rad - 1.4f); var r = Mathf.Lerp(0.98f, 0.70f, k);
                Rock(RockKind.Slab, i % 5, at, r, i * 0.9f); var c = HideoutProp.Clump(t, "step" + i % 3, new[] { plants[i % 4], PlantKind.Clover }, 0.2f + 0.1f * (i % 4), 5, 0.26f, r * 1.1f, 0.9f); c.localPosition = at + new Vector3(0f, r * 0.20f, -0.05f);
            }
            // bulut halkası ve tepedeki bayrak
            var ring = new GameObject("clouds").transform; ring.SetParent(t, false); ring.localPosition = new Vector3(0f, 5.6f, -1.4f); Clouds.Spawn(ring, Vector3.zero, 2.3f, 7, -0.3f, 0.35f, 1.35f, 515, 0f, 360f); Turn.Add(ring, Vector3.up, 4f);
            Craft.Put(t, "summit_flag", c =>
            {
                c.With("#B98A52", Craft.Wood).Tube(Vector3.zero, Vector3.up * 2.5f, 0.055f, 0.04f, 9); c.With("#E8B24A", Craft.Shine).Push(Vector3.up * 2.55f).Ball(Vector3.one * 0.10f, 14, 9).Pop();
                c.Kind = Craft.Cloth; c.Sheet(12, 5, (u, w) => new Vector3(u * 1.45f, 2.38f - w * 0.85f * (1f - 0.35f * u), 0.12f * Mathf.Sin(u * 7f) * u), new Vector2(1.45f, 0.85f), false, null, (u, w) => UI.Theme.Hex(w < 0.34f ? "#F06A4E" : w < 0.67f ? "#FFF1D2" : "#2FA9B8"));
            }, Craft.Sail).localPosition = new Vector3(0f, 6.1f, -1.5f);
            // iz kapısı: iki eğri direk, halat, ortada bulut oymalı levha
            Craft.Put(t, "trail_gate", c =>
            {
                foreach (var s in new[] { -1f, 1f })
                {
                    c.With("#8C6239", Craft.Wood).Tube(new[] { new Vector3(s * 1.45f, -0.2f, 0f), new Vector3(s * 1.52f, 1.1f, 0.03f), new Vector3(s * 1.42f, 2.2f, -0.03f), new Vector3(s * 1.28f, 3.0f, 0f) }, k => Mathf.Lerp(0.17f, 0.11f, k), 11);
                    foreach (var y in new[] { 0.55f, 2.35f }) for (var q = 0; q < 4; q++) c.With("#D9B27A", Craft.Weave).Push(new Vector3(s * Mathf.Lerp(1.50f, 1.40f, y / 3f), y + q * 0.07f, 0f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.155f, 0.035f, 18, 6).Pop();
                    c.With("#CDBE9E", Craft.Stone); for (var q = 0; q < 5; q++) c.Push(new Vector3(s * 1.47f + Mathf.Cos(q * 1.26f) * 0.32f, 0.02f, Mathf.Sin(q * 1.26f) * 0.32f), Quaternion.Euler(0f, q * 50f, 0f), new Vector3(0.20f, 0.15f, 0.17f)).Ball(Vector3.one, 10, 7).Pop();
                }
                c.With("#7E5631", Craft.Wood).Tube(new[] { new Vector3(-1.75f, 2.92f, 0f), new Vector3(-0.6f, 3.10f, 0f), new Vector3(0.6f, 3.10f, 0f), new Vector3(1.75f, 2.92f, 0f) }, _ => 0.12f, 10);
                // levha
                c.With("#C99556", Craft.Wood).Push(new Vector3(0f, 2.42f, 0.02f)).Box(new Vector3(1.7f, 0.78f, 0.10f), 0.04f).Pop(); c.With("#8C6239", Craft.Wood).Push(new Vector3(0f, 2.42f, -0.01f)).Box(new Vector3(1.86f, 0.94f, 0.07f), 0.05f).Pop();
                c.With("#F7FBFF", Craft.Paint); foreach (var (x, y, r) in new[] { (-0.38f, -0.05f, 0.17f), (-0.12f, 0.07f, 0.23f), (0.18f, 0.03f, 0.20f), (0.42f, -0.07f, 0.14f), (0.02f, -0.10f, 0.20f) }) c.Push(new Vector3(x, 2.42f + y, 0.08f), Quaternion.identity, new Vector3(r, r * 0.92f, 0.045f)).Ball(Vector3.one, 18, 10).Pop();
                c.With("#F2B93B", Craft.Shine); for (var q = 0; q < 3; q++) c.Push(new Vector3(-0.62f + q * 0.62f, 2.14f + q * 0.025f, 0.085f), Quaternion.identity, new Vector3(0.12f, 0.03f, 0.03f)).Ball(Vector3.one, 12, 7).Pop();
                foreach (var s in new[] { -0.6f, 0.6f }) c.With("#D9B27A", Craft.Weave).Tube(new Vector3(s, 2.86f, 0f), new Vector3(s, 3.06f, 0f), 0.022f, 0.022f, 6);
                // flamalar
                for (var q = 0; q < 7; q++) { var x = Mathf.Lerp(-1.35f, 1.35f, q / 6f); var y = 2.9f - 0.0f - 0.10f * Mathf.Cos((q - 3) * 0.5f); c.With(new[] { "#F06A4E", "#FFC24D", "#2FA9B8", "#F79AC0" }[q % 4], Craft.Cloth).Leaf(new Vector3(x, y, 0.13f), Vector3.down, Vector3.forward, 0.26f, 0.20f, 0f, 3); }
            }, Craft.Sail).localPosition = new Vector3(0f, 0f, 3.6f);
            for (var i = 0; i < 5; i++) { var a = Craft.Put(t, "path_stone", c => c.With("#C9BC9D", Craft.Stone).Push(Vector3.zero, Quaternion.identity, new Vector3(0.44f, 0.07f, 0.34f)).Ball(Vector3.one, 16, 8, d => 1f + 0.08f * Mathf.Sin(d.x * 5f + d.z * 4f)).Pop(), null, false); a.localPosition = new Vector3(0.28f * Mathf.Sin(i * 2.1f), 0.03f, 4.4f - i * 0.72f); a.localRotation = Quaternion.Euler(0f, i * 40f, 0f); }
        }

        /// <summary>Rüzgâr Tepesi (region_ski_hill): kar altında kalkış rampası ve vatoz kanat, bez kanatlı yel değirmeni, fırıldaklar, kardan adam.</summary>
        public static void WindHill(MapWorld world, Transform root, float yaw)
        {
            var t = new GameObject("wind_hill").transform; t.SetParent(root, false); t.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
            Craft.Put(t, "ramp", c =>
            {
                // kalkış rampası: tahtalar tek tek, aralarında boşluk; kenarında halat
                for (var i = 0; i < 12; i++) { var k = i / 11f; c.With(i % 3 == 0 ? "#B78550" : i % 3 == 1 ? "#A67443" : "#C2935D", Craft.Wood).Push(new Vector3(0.02f * Mathf.Sin(i * 3f), 0.42f + k * k * 1.15f, 1.7f - i * 0.36f), Quaternion.Euler(Mathf.Atan(k * 0.62f) * Mathf.Rad2Deg, 0.8f * Mathf.Sin(i * 5f), 0f)).Box(new Vector3(2.7f, 0.10f, 0.32f), 0.022f).Pop(); }
                foreach (var s in new[] { -1f, 1f })
                {
                    var rail = new List<Vector3>(); for (var i = 0; i <= 11; i++) { var k = i / 11f; rail.Add(new Vector3(s * 1.05f, 0.33f + k * k * 1.15f, 1.7f - i * 0.36f)); } c.With("#80572F", Craft.Wood).Tube(rail, _ => 0.085f, 9);
                    for (var i = 0; i < 4; i++) { var k = (i * 3 + 1) / 11f; var p = new Vector3(s * 1.36f, 0.4f + k * k * 1.15f, 1.7f - (i * 3 + 1) * 0.36f); c.With("#8C6239", Craft.Wood).Tube(new Vector3(p.x, -0.4f, p.z), p + Vector3.up * 0.85f, 0.085f, 0.07f, 9); c.With("#F7FBFF", Craft.Paint).Push(p + Vector3.up * 0.88f, Quaternion.identity, new Vector3(0.13f, 0.08f, 0.13f)).Ball(Vector3.one, 12, 7).Pop(); }
                    var rope = new List<Vector3>(); for (var i = 0; i <= 18; i++) { var u = i / 6f; var k = (u * 3f + 1f) / 11f; rope.Add(new Vector3(s * 1.36f, 1.12f + k * k * 1.15f - 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.PI)), 1.7f - (u * 3f + 1f) * 0.36f)); } c.With("#D9B27A", Craft.Weave).Tube(rope, _ => 0.03f, 7);
                }
            }).localPosition = new Vector3(-0.9f, 0f, -0.4f);
            var g = GliderProp.Make(t); g.transform.localPosition = new Vector3(-0.9f, 2.05f, -1.4f); g.transform.localRotation = Quaternion.Euler(-10f, 180f, 0f); g.transform.localScale = Vector3.one * 0.92f;
            // yel değirmeni
            var mill = Craft.Put(t, "mill", c =>
            {
                var prof = new[] { new Vector2(1.18f, -0.4f), new Vector2(1.10f, 0.5f), new Vector2(0.92f, 1.8f), new Vector2(0.78f, 3.0f), new Vector2(0.80f, 3.12f) };
                c.With("#E9DDC2", Craft.Stone).Lathe(prof, 30, false, (a, y) => 1f + 0.02f * Mathf.Sin(a * 7f + y * 3f), k => Mathf.Lerp(0.55f, 1.05f, k));
                for (var i = 0; i < 12; i++) { var a = i * 30f; c.With(i % 2 == 0 ? "#D2574A" : "#C04A40", Craft.Wood).Push(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 3.42f, 0.50f), Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(46f, 0f, 0f)).Box(new Vector3(0.50f, 0.06f, 1.22f), 0.02f).Pop(); }
                c.With("#E8B24A", Craft.Shine).Push(new Vector3(0f, 4.02f, 0f)).Ball(Vector3.one * 0.13f, 14, 9).Pop();
                // kapı, pencere, kar
                c.With("#7E5631", Craft.Wood).Push(new Vector3(0f, 0.62f, 1.06f), Quaternion.Euler(-6f, 0f, 0f)).Box(new Vector3(0.62f, 1.18f, 0.10f), 0.03f).Pop(); c.With("#CDBE9E", Craft.Stone).Push(new Vector3(0f, 1.28f, 1.05f)).Ring(0.36f, 0.075f, 12, 7, 0f, 180f).Pop();
                c.With("#FFE3A0", Craft.Shine, 1f, 0.5f).Push(new Vector3(0f, 2.05f, 0.90f), Quaternion.Euler(-6f, 0f, 0f), new Vector3(0.19f, 0.23f, 0.03f)).Ball(Vector3.one, 14, 9).Pop(); c.With("#7E5631", Craft.Wood).Push(new Vector3(0f, 2.05f, 0.90f), Quaternion.Euler(-6f, 0f, 0f)).Ring(0.23f, 0.035f, 20, 7).Pop();
                c.With("#F7FBFF", Craft.Paint).Push(new Vector3(0.1f, -0.05f, 0.1f), Quaternion.identity, new Vector3(1.65f, 0.34f, 1.6f)).Ball(Vector3.one, 24, 10, d => 1f + 0.10f * Mathf.Sin(d.x * 4f + 1f) * Mathf.Cos(d.z * 5f)).Pop();
                c.With("#F7FBFF", Craft.Paint).Push(new Vector3(0f, 3.52f, -0.1f), Quaternion.identity, new Vector3(0.70f, 0.34f, 0.66f)).Ball(Vector3.one, 20, 10, d => 1f + 0.06f * Mathf.Sin(d.x * 9f)).Pop();
            }); mill.localPosition = new Vector3(3.15f, 0f, -1.7f); mill.localRotation = Quaternion.Euler(0f, -24f, 0f);
            var sails = Craft.Put(mill, "mill_sails", c =>
            {
                c.With("#80572F", Craft.Wood).Tube(Vector3.back * 0.5f, Vector3.forward * 0.18f, 0.09f, 0.09f, 9); c.With("#E8B24A", Craft.Shine).Push(Vector3.forward * 0.2f).Ball(Vector3.one * 0.12f, 14, 9).Pop();
                for (var i = 0; i < 4; i++)
                {
                    c.Push(Vector3.forward * 0.06f, Quaternion.Euler(0f, 0f, i * 90f)); c.With("#8C6239", Craft.Wood).Tube(Vector3.zero, Vector3.up * 2.05f, 0.05f, 0.03f, 8);
                    for (var k = 0; k < 4; k++) c.Tube(new Vector3(0f, 0.55f + k * 0.44f, 0f), new Vector3(0.58f - k * 0.05f, 0.55f + k * 0.44f, 0.02f), 0.018f, 0.014f, 5);
                    c.Kind = Craft.Cloth; var ii = i; c.Sheet(6, 10, (u, w) => new Vector3(0.05f + u * (0.56f - w * 0.14f), 0.48f + w * 1.48f, 0.05f + 0.09f * Mathf.Sin(u * Mathf.PI)), new Vector2(0.56f, 1.48f), false, null, (u, w) => UI.Theme.Hex(w > 0.86f || w < 0.08f ? "#F06A4E" : ii % 2 == 0 ? "#FFF6E2" : "#BFE6EC")); c.Pop();
                }
            }, Craft.Sail); sails.localPosition = new Vector3(0f, 2.95f, 1.12f); Turn.Add(sails, Vector3.forward, -34f);
            // fırıldaklar ve rüzgâr tulumu
            for (var i = 0; i < 4; i++)
            {
                var hex = new[] { "#F06A4E", "#2FA9B8", "#FFC24D", "#B98BE0" }; var ii = i; var at = new[] { new Vector3(-3.4f, 0f, 1.6f), new Vector3(-2.9f, 0f, 2.7f), new Vector3(1.4f, 0f, 2.9f), new Vector3(2.2f, 0f, 2.2f) }[i];
                var pole = Craft.Put(t, "pin_pole", c => { c.With("#D9A95E", Craft.Wood).Tube(Vector3.down * 0.3f, Vector3.up * 1.15f, 0.03f, 0.026f, 7); c.With("#F7FBFF", Craft.Paint).Push(new Vector3(0f, 0f, 0f), Quaternion.identity, new Vector3(0.24f, 0.10f, 0.22f)).Ball(Vector3.one, 14, 7).Pop(); }); pole.localPosition = at;
                var wheel = Craft.Put(pole, "pin" + i, c => { for (var k = 0; k < 6; k++) { c.With(k % 2 == 0 ? hex[ii] : "#FFF6E2", Craft.Cloth).Push(Vector3.zero, Quaternion.Euler(0f, 0f, k * 60f)).Leaf(Vector3.zero, new Vector3(0.35f, 1f, 0.28f), Vector3.forward, 0.40f, 0.26f, 0.3f, 4).Pop(); } c.With("#E8B24A", Craft.Shine).Push(Vector3.forward * 0.05f).Ball(Vector3.one * 0.05f, 10, 7).Pop(); }, Craft.Sail); wheel.localPosition = new Vector3(0f, 1.15f, 0.06f); Turn.Add(wheel, Vector3.forward, 90f + i * 35f);
            }
            var sock = Craft.Put(t, "sock_pole", c => { c.With("#8C6239", Craft.Wood).Tube(Vector3.down * 0.3f, Vector3.up * 3.6f, 0.07f, 0.05f, 9); c.With("#E8B24A", Craft.Shine).Push(Vector3.up * 3.66f).Ball(Vector3.one * 0.09f, 12, 8).Pop(); }); sock.localPosition = new Vector3(-3.7f, 0f, -1.2f);
            var tube = Craft.Put(sock, "sock", c => { for (var i = 0; i < 6; i++) { var y0 = i / 6f; var ii = i; c.Kind = Craft.Cloth; c.Tint = UI.Theme.Hex(i % 2 == 0 ? "#F06A4E" : "#FFF6E2"); c.Tube(new[] { P(y0), P(y0 + 0.083f), P(y0 + 0.167f) }, k => Mathf.Lerp(0.27f, 0.12f, y0 + k * 0.167f), 14, false, false); } Vector3 P(float u) => new Vector3(u * 1.75f, -u * u * 0.55f, 0.10f * Mathf.Sin(u * 6f)); }, Craft.Sail); tube.localPosition = new Vector3(0.06f, 3.35f, 0f); Turn.Add(tube, Vector3.up, 0f, 16f, 0.13f);
            Snowman(t, new Vector3(1.55f, 0f, 1.35f), 150f);
            // rüzgârın yığdığı kar öbekleri ve buz sarkıtlı kaya
            for (var i = 0; i < 7; i++) { var d = Craft.Put(t, "drift" + i % 3, c => { var s = i % 3; c.With("#F4F9FF", Craft.Paint).Push(Vector3.zero, Quaternion.identity, new Vector3(1.0f, 0.24f, 0.62f)).Ball(Vector3.one, 24, 10, q => 1f + 0.12f * Mathf.Sin(q.x * 3.4f + s) + 0.05f * Mathf.Sin(q.z * 7f + s * 2f)).Pop(); }, null, false); var a = i * 0.9f + 0.3f; d.localPosition = new Vector3(Mathf.Cos(a) * 4.3f, -0.03f, Mathf.Sin(a) * 3.4f); d.localRotation = Quaternion.Euler(0f, i * 61f, 0f); d.localScale = Vector3.one * (0.7f + 0.25f * (i % 3)); }
        }

        /// <summary>Kardan adam: üç kar topu, atkı, dal kollar, havuç burun, çaydanlık şapka.</summary>
        public static Transform Snowman(Transform parent, Vector3 at, float yaw)
        {
            var t = Craft.Put(parent, "snowman", c =>
            {
                c.With("#F7FBFF", Craft.Paint); c.Push(new Vector3(0f, 0.36f, 0f)).Ball(new Vector3(0.50f, 0.44f, 0.48f), 26, 16, d => 1f + 0.025f * Mathf.Sin(d.x * 8f) * Mathf.Cos(d.y * 7f)).Pop(); c.Push(new Vector3(0f, 0.92f, 0f)).Ball(new Vector3(0.36f, 0.33f, 0.35f), 24, 14).Pop(); c.Push(new Vector3(0f, 1.36f, 0f)).Ball(Vector3.one * 0.27f, 24, 16).Pop();
                c.Push(new Vector3(0f, 1.14f, 0f), Quaternion.Euler(84f, 0f, 0f)); c.With("#E4574B", Craft.Cloth).Ring(0.23f, 0.075f, 26, 9).Pop(); c.With("#E4574B", Craft.Cloth).Sheet(3, 8, (u, w) => new Vector3(0.10f + u * 0.16f, 1.12f - w * 0.55f, 0.27f + 0.10f * Mathf.Sin(w * 2.6f) + 0.01f), new Vector2(0.16f, 0.55f), false, null, (u, w) => UI.Theme.Hex(Mathf.Repeat(w * 5f, 1f) < 0.35f ? "#FFF1D2" : "#E4574B"));
                c.With("#F08A2E", Craft.Paint).Tube(new[] { new Vector3(0f, 1.35f, 0.24f), new Vector3(0.01f, 1.345f, 0.38f), new Vector3(0.015f, 1.33f, 0.52f) }, k => Mathf.Lerp(0.055f, 0.012f, k), 9);
                c.With("#2A2D38", Craft.Shine); foreach (var s in new[] { -1f, 1f }) c.Push(new Vector3(s * 0.10f, 1.43f, 0.235f)).Ball(Vector3.one * 0.035f, 10, 7).Pop(); for (var i = 0; i < 5; i++) c.Push(new Vector3((i - 2) * 0.05f, 1.25f - 0.012f * (2 - Mathf.Abs(i - 2)), 0.245f)).Ball(Vector3.one * 0.016f, 8, 5).Pop(); for (var i = 0; i < 3; i++) c.Push(new Vector3(0f, 0.80f + i * 0.13f, 0.345f)).Ball(Vector3.one * 0.032f, 9, 6).Pop();
                c.With("#7A5533", Craft.Wood); foreach (var s in new[] { -1f, 1f }) { c.Tube(new[] { new Vector3(s * 0.30f, 0.98f, 0f), new Vector3(s * 0.55f, 1.12f, 0.03f), new Vector3(s * 0.78f, 1.34f, 0.02f) }, k => Mathf.Lerp(0.032f, 0.014f, k), 7); c.Tube(new Vector3(s * 0.66f, 1.22f, 0.02f), new Vector3(s * 0.84f, 1.20f, 0.05f), 0.014f, 0.007f, 5); }
                c.With("#2FA9B8", Craft.Cloth).Lathe(new[] { new Vector2(0.40f, 1.55f), new Vector2(0.40f, 1.58f), new Vector2(0.24f, 1.59f), new Vector2(0.23f, 1.82f), new Vector2(0.20f, 1.86f), new Vector2(0f, 1.87f) }, 24); c.Push(new Vector3(0f, 1.62f, 0f), Quaternion.Euler(90f, 0f, 0f)); c.With("#FFC24D", Craft.Cloth).Ring(0.24f, 0.028f, 24, 6).Pop();
            }, Craft.Sail); t.localPosition = at; t.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f); return t;
        }
    }
}
