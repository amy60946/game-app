using System;

namespace Pofi.Logic.Places
{
    /// <summary>
    /// Kenar işareti: 3B dünyada aranan şey ekranda değilse kenarda yönünü gösteren rozetin yeri (26 Aralık 2026, Oguz: "baloncuklar yükseliyor diyor ancak görünmüyor":
    /// hedef arkadayken baloncuklar da arkada kalıyordu). Girdi kameranın kendi eksenlerinde: sağ, yukarı, ileri.
    /// </summary>
    public readonly struct EdgeMark
    {
        /// <summary>Hedef ekranda: rozet gerekmez.</summary>
        public readonly bool InView;
        /// <summary>Ekran ortasından uzaklık (birim) ve okun açısı (derece, 0 = sağ, 90 = yukarı).</summary>
        public readonly float X, Y, Angle;
        private EdgeMark(bool view, float x, float y, float angle) { InView = view; X = x; Y = y; Angle = angle; }

        /// <param name="halfW">Ekranın yarı genişliği (birim)</param>
        /// <param name="halfH">Ekranın yarı yüksekliği (birim)</param>
        /// <param name="tanV">Düşey görüş açısının yarısının tanjantı</param>
        /// <param name="side">Yan kenar payı</param>
        /// <param name="top">Üst kenar payı (göstergeler)</param>
        /// <param name="bottom">Alt kenar payı</param>
        public static EdgeMark Of(float right, float up, float ahead, float halfW, float halfH, float tanV, float side, float top, float bottom)
        {
            if (ahead > 0.05f)
            {
                var k = halfH / (ahead * tanV); float px = right * k, py = up * k;
                if (Math.Abs(px) < halfW * 0.92f && Math.Abs(py) < halfH * 0.92f) return new EdgeMark(true, px, py, 0f);
            }
            // arkadaki hedefte asıl iş sağa ya da sola dönmek: ok yana yatar, tam arkadaysa sağı gösterir
            float dx = right, dy = ahead > 0f ? up : up * 0.25f; if (ahead <= 0f && Math.Abs(dx) < 0.35f * -ahead) dx = (dx < 0f ? -0.35f : 0.35f) * Math.Max(0.1f, -ahead); if (Math.Abs(dx) + Math.Abs(dy) < 1e-4f) dx = 1f;
            float mx = Math.Max(1f, halfW - side), my = Math.Max(1f, halfH - (dy > 0f ? top : bottom)); var s = Math.Min(mx / Math.Max(1e-4f, Math.Abs(dx)), my / Math.Max(1e-4f, Math.Abs(dy)));
            return new EdgeMark(false, dx * s, dy * s, (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI));
        }
    }
}
