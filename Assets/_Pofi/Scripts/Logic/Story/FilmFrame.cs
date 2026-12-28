using System;

namespace Pofi.Logic.Story
{
    /// <summary>
    /// Film kadrajı baş koruması (28 Aralık 2026): kadraj kesme anındaki yerlere göre kurulur; oyuncu sonra yokuşa yürür, yükselir ya da
    /// kabarırsa geniş iPhone ekranında başı üst bandın altında kalıyordu. Kamera önce hafifçe yukarı bakar, ayaklar da alt banda girecekse
    /// görüş biraz açılır. Baş zaten içerideyse kadraja dokunulmaz.
    /// </summary>
    public static class FilmFrame
    {
        /// <summary>Üst ve alt film bandının iç kenarı (yarım yüksekliğe oran) ve görüşün en çok açılması.</summary>
        public const float Top = 0.82f, Bottom = 0.70f, MaxWiden = 1.4f;

        /// <param name="hi">En yüksek başın bakış ekseninden açısı (radyan, yukarı artı).</param>
        /// <param name="lo">En alçak ayağın (yakın planda çenenin) açısı; aranmıyorsa <paramref name="hi"/> verilir.</param>
        /// <param name="tan">Yarım dikey görüşün tanjantı.</param>
        /// <param name="tilt">Kamera bu kadar yukarı döner (radyan; eksi: aşağı).</param>
        /// <param name="wide">Yeni yarım görüşün tanjantı.</param>
        /// <param name="bottom">Altyazı bandının üst kenarı (yarım yüksekliğe oran); iki satırlık cümlede bant yükselir.</param>
        /// <param name="face">Yakın plan: <paramref name="lo"/> çenedir, altyazının altında kalamaz (iPad, 28 Aralık 2026: Pus'un ağzı bandın arkasındaydı).</param>
        /// <returns>Kadraj değişti mi.</returns>
        public static bool Fit(float hi, float lo, float tan, out float tilt, out float wide, float bottom = Bottom, bool face = false)
        {
            tilt = 0f; wide = tan; if (!(tan > 0f)) return false;
            var low = Math.Min(lo, hi); if (!(hi > Edge(Top, tan)) && !(face && low < -Edge(bottom, tan))) return false;
            if (!face) low = Math.Max(low, -Edge(bottom, tan));      // ayak zaten altyazının altındaysa onun için görüş açılmaz
            var need = hi - low;
            if (need > Edge(Top, tan) + Edge(bottom, tan))
            {
                float a = tan, b = tan * MaxWiden;
                if (Edge(Top, b) + Edge(bottom, b) <= need) a = b;
                else for (var i = 0; i < 20; i++) { var m = (a + b) * 0.5f; if (Edge(Top, m) + Edge(bottom, m) < need) a = m; else b = m; }
                wide = a;
            }
            // baş üst bandın altında kalacak kadar yukarı; yer varsa çene de altyazının üstünde kalacak kadar aşağı (ikisi sığmazsa önce baş)
            tilt = Math.Max(hi - Edge(Top, wide), Math.Min(0f, low + Edge(bottom, wide))); return true;
        }

        /// <summary>
        /// Başın tepesinin açısı. Kafa gövdenin ekseninden öne taşar (burun, ibik, takke): kameraya yakın oyuncuda tepe, eksenden
        /// hesaplanandan yukarıda görünür. Eksenin altındaki baş için pay eklenmez.
        /// </summary>
        public static float Head(float up, float depth, float height)
            => (float)Math.Atan2(up, up > 0f ? Math.Max(depth * 0.7f, depth - Math.Max(0f, height) * Front) : depth);

        /// <summary>Kafanın eksenden öne taşması (boya oran).</summary>
        public const float Front = 0.2f;

        private static float Edge(float part, float tan) => (float)Math.Atan(part * tan);
    }
}
