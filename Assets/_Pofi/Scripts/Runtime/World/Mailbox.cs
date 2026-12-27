using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Evim'in önündeki posta kutusu (H2, 23 Ekim 2026): kodla (kredisiz) ahşap direk, kırmızı oval kutu, kapak ve bayrak.
    /// Okunmamış ebeveyn mesajı varsa bayrak kalkık ve kutu ara sıra hafifçe zıplar; dokunma için "mailbox" collider.
    /// 1 Aralık listesi, Moyo Oyun 5: okunmamışken kutunun üstünde krem zarf (kırmızı mühür) zıplayıp döner, uzaktan da görünür.
    /// </summary>
    public sealed class Mailbox : MonoBehaviour
    {
        private Transform _flag, _box, _env;
        private bool _unread;
        private float _t, _flagA;

        public static Mailbox Create(Transform parent, Vector3 local, float yaw)
        {
            var root = new GameObject("mailbox").transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var m = root.gameObject.AddComponent<Mailbox>();
            Craft.Put(root, "mail_post", Post);
            m._box = new GameObject("box").transform; m._box.SetParent(root, false); m._box.localPosition = new Vector3(0f, 1.18f, 0f); Craft.Put(m._box, "mail_box", Box);
            m._flag = new GameObject("flag").transform; m._flag.SetParent(m._box, false); m._flag.localPosition = new Vector3(0.27f, 0f, -0.12f); Craft.Put(m._flag, "mail_flag", Flag);
            m._env = new GameObject("envelope").transform; m._env.SetParent(root, false); m._env.localPosition = new Vector3(0f, 2.05f, 0f); Craft.Put(m._env, "mail_letter", Letter);      // okunmamışken görünür
            m._env.gameObject.SetActive(false);
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f); col.height = 1.8f; col.radius = 0.6f;
            return m;
        }

        // Kodla ahşap işçiliği (23 Aralık 2026): sahilden toplanmış gövde direk, padavra çatılı kutu, kumaş flama, mühürlü mektup
        private static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        private static void Post(Craft c)
        {
            c.With("#8A6440", Craft.Wood).Tube(new[] { P(0.02f, -0.12f, 0f), P(-0.015f, 0.30f, 0.01f), P(0.018f, 0.66f, -0.006f), P(0f, 1.00f, 0f) }, k => Mathf.Lerp(0.082f, 0.058f, k) + 0.006f * Mathf.Sin(k * 17f), 12);
            c.With("#7A5534", Craft.Wood).Tube(P(-0.01f, 0.50f, 0.03f), P(-0.17f, 0.70f, 0.07f), 0.030f, 0.017f, 8);                                              // kesilmiş dal
            c.With("#E6CC9A", Craft.Wood).Push(P(-0.172f, 0.702f, 0.071f), Quaternion.FromToRotation(Vector3.up, P(-0.16f, 0.20f, 0.04f).normalized)).Ball(P(0.016f, 0.004f, 0.016f), 9, 4).Pop();
            foreach (var x in new[] { -1f, 1f }) c.With("#7E5836", Craft.Wood).Tube(P(0.02f * x, 0.80f, 0f), P(0.17f * x, 0.985f, 0f), 0.026f, 0.022f, 8);        // çatal destek
            for (var i = 0; i < 5; i++) c.With(i % 2 == 0 ? "#D9BE8C" : "#CBAF7C", Craft.Weave).Push(P(0.004f, 0.735f + 0.024f * i, 0f), Quaternion.Euler(4f * Mathf.Sin(i * 2.1f), 0f, 3f)).Ring(0.074f, 0.0135f, 18, 6).Pop();
            c.With("#D2B684", Craft.Weave).Tube(new[] { P(0.05f, 0.75f, 0.055f), P(0.075f, 0.66f, 0.085f), P(0.062f, 0.57f, 0.080f) }, k => 0.011f, 6);
            // dipte taşlar, deniz kabuğu ve iki tutam ot
            for (var i = 0; i < 7; i++) { var a = i * 0.9f + 0.3f; var r = 0.135f + 0.03f * Mathf.Sin(i * 2.7f); c.With(i % 3 == 0 ? "#A8A296" : i % 3 == 1 ? "#8F8B84" : "#BDB4A2", Craft.Stone).Push(P(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r), Quaternion.Euler(0f, i * 57f, 8f)).Ball(P(0.066f, 0.046f, 0.052f) * (1f + 0.25f * Mathf.Sin(i * 1.9f)), 10, 7).Pop(); }
            for (var i = 0; i < 9; i++) c.With(i % 2 == 0 ? "#6E9A45" : "#83AE52", Craft.Paint).Leaf(P(-0.15f + 0.012f * i, 0.0f, 0.13f), P(-0.45f + 0.11f * i, 1f, 0.35f).normalized, P(0f, 0f, 1f), 0.15f + 0.03f * Mathf.Sin(i * 3.3f), 0.011f, 0.25f, 4);
            c.With("#F1C9B4", Craft.Shine).Push(P(0.165f, 0.045f, 0.13f), Quaternion.Euler(-38f, 34f, 0f)); for (var i = -3; i <= 3; i++) c.Leaf(P(0f, 0f, 0f), P(Mathf.Sin(i * 0.33f), Mathf.Cos(i * 0.33f), 0f), P(0f, 0f, 1f), 0.085f, 0.017f, 0.35f, 4); c.Pop();
        }

        private static void Box(Craft c)
        {
            // gövde: yan tahtalar, arka ve ön kapak
            for (var i = 0; i < 3; i++) foreach (var x in new[] { -1f, 1f }) c.With(i == 1 ? "#C98A4C" : "#BC7C40", Craft.Wood, 1f - 0.04f * i).Push(P(0.205f * x, -0.125f + 0.103f * i, 0f)).Box(P(0.034f, 0.098f, 0.60f), 0.008f).Pop();
            c.With("#A96C36", Craft.Wood).Push(P(0f, -0.185f, 0f)).Box(P(0.47f, 0.034f, 0.66f), 0.010f).Pop();
            foreach (var z in new[] { -0.29f, 0.29f }) { c.With("#D39A58", Craft.Wood).Push(P(0f, -0.022f, z)).Box(P(0.39f, 0.31f, 0.030f), 0.008f).Pop(); c.Push(P(0f, 0.170f, z), Quaternion.Euler(0f, 0f, 45f)).Box(P(0.235f, 0.235f, 0.028f), 0.008f).Pop(); }
            // ön kapak: turkuaz boyalı, pirinç menteşe ve deniz kabuğu tokmak
            c.With("#2FA39B", Craft.Paint).Push(P(0f, -0.030f, 0.312f)).Box(P(0.30f, 0.235f, 0.024f), 0.012f).Pop(); c.With("#268A84", Craft.Paint).Push(P(0f, -0.030f, 0.3255f)).Box(P(0.235f, 0.170f, 0.006f), 0.003f).Pop();
            foreach (var x in new[] { -0.1f, 0.1f }) c.With("#E0AE4C", Craft.Shine).Push(P(x, -0.150f, 0.322f)).Box(P(0.052f, 0.030f, 0.016f), 0.004f).Pop();
            c.With("#F4D9C4", Craft.Shine).Push(P(0f, -0.075f, 0.334f), Quaternion.Euler(12f, 0f, 0f)); for (var i = -3; i <= 3; i++) c.Leaf(P(0f, 0f, 0f), P(Mathf.Sin(i * 0.36f), Mathf.Cos(i * 0.36f), 0.05f), P(0f, 0f, 1f), 0.078f, 0.016f, 0.4f, 4); c.Pop();
            // alınlıkta küçük zarf işareti
            c.With("#FFF3D8", Craft.Paint).Push(P(0f, 0.165f, 0.309f)).Box(P(0.125f, 0.080f, 0.010f), 0.004f).Pop(); foreach (var x in new[] { -1f, 1f }) c.With("#B98B56", Craft.Paint).Tube(P(0.058f * x, 0.200f, 0.316f), P(0f, 0.158f, 0.318f), 0.0045f, 0.0045f, 5); c.With("#D8503C", Craft.Shine).Push(P(0f, 0.158f, 0.318f)).Ball(P(0.014f, 0.014f, 0.006f), 10, 6).Pop();
            // çatı: üç sıra padavra, mahya ve yosun
            foreach (var x in new[] { -1f, 1f }) for (var r = 0; r < 3; r++) for (var i = 0; i < 6; i++)
            {
                var n = r * 6 + i; var q = Quaternion.Euler(0f, 0f, -43f * x) * Quaternion.Euler(3f * Mathf.Sin(n * 2.3f), 2.5f * Mathf.Sin(n * 4.1f), 0f); var at = P((0.285f - 0.105f * r) * x, 0.115f + 0.099f * r, -0.315f + 0.126f * i + (r == 1 ? 0.03f : 0f));
                c.With(n % 4 == 0 ? "#D9643F" : n % 4 == 1 ? "#C9532F" : n % 4 == 2 ? "#E07850" : "#BE4B2B", Craft.Wood).Push(at, q).Box(P(0.170f, 0.022f, 0.118f), 0.007f).Pop();
            }
            c.With("#A8431F", Craft.Wood).Tube(P(0f, 0.355f, -0.385f), P(0f, 0.355f, 0.385f), 0.031f, 0.031f, 10);
            for (var i = 0; i < 6; i++) c.With(i % 2 == 0 ? "#7FA644" : "#94B957", Craft.Cloth).Push(P(-0.10f - 0.028f * i, 0.292f - 0.027f * i, -0.24f + 0.05f * Mathf.Sin(i * 2f)), Quaternion.Euler(0f, 0f, 43f)).Ball(P(0.036f, 0.013f, 0.042f), 9, 5).Pop();
        }

        private static void Flag(Craft c)
        {
            c.With("#E0AE4C", Craft.Shine).Push(P(-0.012f, 0f, 0f), Quaternion.Euler(0f, 0f, 90f)).Ball(P(0.030f, 0.014f, 0.030f), 12, 6).Pop(); c.With("#A9713A", Craft.Wood).Tube(P(0f, 0f, 0f), P(0f, 0.50f, 0f), 0.014f, 0.011f, 8); c.With("#F2C763", Craft.Shine).Push(P(0f, 0.512f, 0f)).Ball(Vector3.one * 0.022f, 10, 7).Pop();
            for (var s = 0; s < 2; s++) c.With("#E4513D", Craft.Cloth).Sheet(10, 6, (u, v) => { var k = 1f - u * 0.92f; return P(0.022f * Mathf.Sin(u * 5.2f) * u, 0.395f + (v - 0.5f) * 0.18f * k, 0.010f + 0.27f * u); }, new Vector2(0.27f, 0.18f), s == 1, (u, v) => 0.92f + 0.10f * Mathf.Sin(u * 5.2f), (u, v) => Mathf.Abs(v - 0.5f) < 0.13f ? UI.Theme.Hex("#FFE3A6") : UI.Theme.Hex("#E4513D"));
        }

        private static void Letter(Craft c)
        {
            const float W = 0.62f, H = 0.42f;
            for (var s = -1; s <= 1; s += 2)
            {
                // kâğıt yüz: köşeleri hafif kıvrık, ortası dolgun; üçgen kapak, iki alt kıvrım çizgisi, balmumu mühür
                c.With("#F7E8C4", Craft.Cloth).Sheet(10, 7, (u, v) => P((u - 0.5f) * W, (v - 0.5f) * H, s * (0.016f + 0.012f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI))), new Vector2(W, H), s > 0, (u, v) => 1.02f - 0.22f * Mathf.Pow(Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f, 6f));
                c.With("#FFF5DA", Craft.Cloth).Sheet(10, 5, (u, v) => { var k = 1f - v; return P((u - 0.5f) * W * 0.98f * k, H * 0.49f - H * 0.56f * v, s * (0.034f + 0.010f * Mathf.Sin(v * Mathf.PI))); }, new Vector2(W, H * 0.5f), s < 0, (u, v) => 1.04f - 0.10f * v);
                foreach (var x in new[] { -1f, 1f }) { c.With("#C9A56B", Craft.Paint).Tube(P(W * 0.485f * x, -H * 0.47f, s * 0.021f), P(W * 0.07f * x, -H * 0.02f, s * 0.033f), 0.0042f, 0.0042f, 5); c.With("#D3B178", Craft.Paint).Tube(P(W * 0.485f * x, H * 0.485f, s * 0.026f), P(0f, -H * 0.075f, s * 0.041f), 0.0040f, 0.0040f, 5); }
                c.With("#C93A2C", Craft.Shine).Push(P(0f, -H * 0.06f, s * 0.046f)); for (var i = 0; i < 9; i++) c.Push(P(Mathf.Cos(i * 0.698f) * 0.046f, Mathf.Sin(i * 0.698f) * 0.046f, 0f)).Ball(P(0.019f, 0.019f, 0.010f), 8, 5).Pop();
                c.Ball(P(0.054f, 0.054f, 0.015f), 14, 7).With("#E35A45", Craft.Shine).Push(P(0f, 0f, s * 0.010f), Quaternion.Euler(90f, 0f, 0f)).Ring(0.030f, 0.0055f, 18, 5).Pop().Pop();
            }
            c.With("#E2C793", Craft.Paint).Push(Vector3.zero).Box(P(W, H, 0.030f), 0.006f).Pop();
        }

        public static void Preview_mail(Transform p) { var m = Create(p, Vector3.zero, 0f); m._env.gameObject.SetActive(true); }

        public bool Unread { set => _unread = value; }
        /// <summary>Zarf ekrandaki Posta simgesinin tam arkasında: iki zarf üst üste görünmesin.</summary>
        public bool Covered;

        private void Update()
        {
            _t += Time.deltaTime;
            _flagA = Mathf.MoveTowards(_flagA, _unread ? 0f : -90f, Time.deltaTime * 240f);   // kalkık 0°, inik −90°
            _flag.localRotation = Quaternion.Euler(0f, 0f, _flagA);
            var hop = _unread ? Mathf.Max(0f, Mathf.Sin(_t * 3f)) * Mathf.Max(0f, Mathf.Sin(_t * 0.8f)) * 0.08f : 0f;
            _box.localPosition = new Vector3(0f, 1.18f + hop, 0f);
            _box.localRotation = Quaternion.Euler(0f, 0f, _unread ? Mathf.Sin(_t * 9f) * hop * 30f : 0f);
            if (_env.gameObject.activeSelf != (_unread && !Covered)) _env.gameObject.SetActive(_unread && !Covered);
            if (!_unread) return;
            // zıplama: yere iner gibi kısa duraklı sekme + yavaş dönüş (her yönden görünsün) + hafif sallanma
            var bounce = Mathf.Abs(Mathf.Sin(_t * 3.2f));
            _env.localPosition = new Vector3(0f, 2.0f + bounce * 0.32f, 0f);
            _env.localRotation = Quaternion.Euler(0f, _t * 70f, Mathf.Sin(_t * 6.4f) * 8f);
            var squash = 1f + (1f - bounce) * 0.12f;   // aşağıdayken hafif yayvan
            _env.localScale = new Vector3(squash, 2f - squash, 1f);
        }
    }
}
