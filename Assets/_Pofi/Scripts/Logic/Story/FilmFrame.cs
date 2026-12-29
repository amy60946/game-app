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

        /// <summary>Kamera yerin üstünde kalır ve yer oyuncuyu örtmez (29 Aralık 2026: "koyun" sahnesinde kamera kum tepesinin dibindeydi, tepe kesilip altı görünüyordu).</summary>
        /// <param name="floor">Yerin yüksekliği (x, z).</param>
        /// <param name="bodies">Kadrajdaki oyuncuların gövdesinde görünmesi gereken nokta.</param>
        /// <returns>Kameranın yeni yüksekliği; yer engel değilse <paramref name="y"/> aynen döner, en çok <see cref="MaxRise"/> yükselir.</returns>
        public static float Clear(Func<float, float, float> floor, float x, float y, float z, System.Collections.Generic.IReadOnlyList<(float X, float Y, float Z)> bodies)
        {
            var top = Math.Max(y, floor(x, z) + 0.25f);
            for (var i = 0; i < 8; i++) { var q = i * Math.PI / 4.0; top = Math.Max(top, floor(x + (float)Math.Cos(q) * 0.55f, z + (float)Math.Sin(q) * 0.55f) + 0.2f); }      // hemen yanındaki yamaç kadrajın kenarını keser
            foreach (var b in bodies)
            {
                var dx = b.X - x; var dz = b.Z - z; var d = (float)Math.Sqrt(dx * dx + dz * dz);
                for (var s = 0.3f; s < d - 0.45f; s += 0.3f) { var t = s / d; if (t > 0.8f) break; top = Math.Max(top, (floor(x + dx * t, z + dz * t) + 0.1f - b.Y * t) / (1f - t)); }
            }
            return Math.Min(top, Math.Max(y, floor(x, z) + 0.25f) + MaxRise);
        }

        /// <summary>Kameranın engel yüzünden en çok yükselmesi (m).</summary>
        public const float MaxRise = 2.2f;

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
