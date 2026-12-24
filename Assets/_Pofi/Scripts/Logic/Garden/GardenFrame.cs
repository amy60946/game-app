using System;

namespace Pofi.Logic.Garden
{
    /// <summary>
    /// Bahçenin kadrajı (24 Aralık 2026, kullanıcı: iPhone'da arkadaşın başı üst kenarda kesiliyordu): kamera, sulama kabı ve sepet altta,
    /// arkadaşın başı (şapkası dahil) üstte kalacak kadar geri çekilir. Yer ölçüleri metre, ekran oranları üstten 0..1.
    /// </summary>
    public static class GardenFrame
    {
        /// <summary>Arkadaşın yeri: arka sıradaki iki tabelanın arasındaki yolun ucunda (dar ekranda sola kayar, <see cref="PetAt"/>).</summary>
        public const float PetX = 1.1f, PetZ = 2.55f;
        public const float Fov = 34f, Elevation = 34f, Bottom = 0.93f, Top = 0.035f, FrontZ = -2.25f;
        private const float LookY = 0.30f, LookZ = -0.20f, Near = 7.5f, Far = 11f, HalfWidth = 3.35f;

        public readonly struct View
        {
            public readonly float Distance, Y, Z, Pitch;
            public View(float d, float y, float z, float pitch) { Distance = d; Y = y; Z = z; Pitch = pitch; }
        }

        /// <param name="aspect">Ekranın eni / boyu.</param>
        /// <param name="petTop">Arkadaşın ayaktan en üst noktaya boyu (m).</param>
        public static View For(float aspect, float petTop)
        {
            if (float.IsNaN(aspect) || float.IsNaN(petTop)) { aspect = 16f / 9f; petTop = 1.75f; }   // ölçüsüz ekranda döngü dönmez
            var d = Math.Max(Near, HalfWidth / (Tan(Fov * 0.5f) * Math.Max(0.5f, aspect)));   // üç sütun ene sığar
            for (; ; d += 0.05f)
            {
                var v = At(d);
                if (d >= Far || ScreenY(v, petTop, PetZ) >= Top) return v;
            }
        }

        /// <summary>Arkadaşın x yeri: başı müzik düğmesinin altına girmez (düğmenin solu sağ kenardan ekran boyunun 0,47'si kadar içeride).</summary>
        /// <param name="petHeight">Arkadaşın boyu (şapkasız); en geniş başın yarısı bunun 0,34'ü.</param>
        public static float PetAt(View v, float aspect, float petHeight)
        {
            var perMetre = ScreenX(v, aspect, 1f, petHeight * 0.75f, PetZ) - 0.5f;
            return Math.Max(0.3f, Math.Min(PetX, (MusicLeft(aspect) - 0.012f - 0.5f) / perMetre - petHeight * 0.34f));
        }

        public static float MusicLeft(float aspect) => 1f - 0.47f / Math.Max(0.5f, aspect);

        private static View At(float d)
        {
            var y = LookY + d * Sin(Elevation); var z = LookZ - d * Cos(Elevation);
            // ön kenar (kap ve sepetin önü) ekranın altından Bottom oranında: o noktanın eğimi, eksenden sapması çıkarılarak
            var down = (float)(Math.Atan2(y, FrontZ - z) * 180.0 / Math.PI);
            var off = (float)(Math.Atan((Bottom - 0.5f) * 2f * Tan(Fov * 0.5f)) * 180.0 / Math.PI);
            return new View(d, y, z, down - off);
        }

        /// <summary>Noktanın ekrandaki yüksekliği (üst kenar 0, alt kenar 1).</summary>
        public static float ScreenY(View v, float y, float z)
        {
            float dy = y - v.Y, dz = z - v.Z, s = Sin(v.Pitch), c = Cos(v.Pitch);
            return 0.5f - 0.5f * (dy * c + dz * s) / ((dz * c - dy * s) * Tan(Fov * 0.5f));
        }

        /// <summary>Noktanın ekrandaki yatay yeri (sol kenar 0, sağ kenar 1).</summary>
        public static float ScreenX(View v, float aspect, float x, float y, float z)
        {
            float dy = y - v.Y, dz = z - v.Z;
            return 0.5f + 0.5f * x / ((dz * Cos(v.Pitch) - dy * Sin(v.Pitch)) * Tan(Fov * 0.5f) * aspect);
        }

        private static float Sin(float deg) => (float)Math.Sin(deg * Math.PI / 180.0);
        private static float Cos(float deg) => (float)Math.Cos(deg * Math.PI / 180.0);
        private static float Tan(float deg) => (float)Math.Tan(deg * Math.PI / 180.0);
    }
}
