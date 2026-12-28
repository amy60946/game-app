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
        /// <param name="lo">En alçak ayağın açısı; ayak aranmıyorsa <paramref name="hi"/> verilir.</param>
        /// <param name="tan">Yarım dikey görüşün tanjantı.</param>
        /// <param name="tilt">Kamera bu kadar yukarı döner (radyan).</param>
        /// <param name="wide">Yeni yarım görüşün tanjantı.</param>
        /// <returns>Kadraj değişti mi.</returns>
        public static bool Fit(float hi, float lo, float tan, out float tilt, out float wide)
        {
            tilt = 0f; wide = tan; if (!(tan > 0f) || !(hi > Edge(Top, tan))) return false;
            var need = hi - Math.Max(Math.Min(lo, hi), -Edge(Bottom, tan));      // ayak zaten altyazının altındaysa onun için görüş açılmaz
            if (need > Edge(Top, tan) + Edge(Bottom, tan))
            {
                float a = tan, b = tan * MaxWiden;
                if (Edge(Top, b) + Edge(Bottom, b) <= need) a = b;
                else for (var i = 0; i < 20; i++) { var m = (a + b) * 0.5f; if (Edge(Top, m) + Edge(Bottom, m) < need) a = m; else b = m; }
                wide = a;
            }
            tilt = Math.Max(0f, hi - Edge(Top, wide)); return true;
        }

        private static float Edge(float part, float tan) => (float)Math.Atan(part * tan);
    }
}
