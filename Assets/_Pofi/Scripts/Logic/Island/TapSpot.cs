using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// "Bir yere dokun" ipucunun göstereceği yer (29 Aralık 2026). El eskiden hep 6 m önü gösteriyordu: göz hizası kamerada bu nokta
    /// arkadaşın başının üstüne düşüyor, çocuk oraya dokununca yürümek yerine arkadaşın menüsü açılıyordu. Artık çaprazda, boş zemin seçilir.
    /// </summary>
    public static class TapSpot
    {
        /// <summary>Denenecek yerler: bakış yönünden sapma (derece, + sağ) ve uzaklık (m); ilk uygun olan alınır.</summary>
        public static readonly (float Angle, float Distance)[] Tries =
        {
            (38f, 4.5f), (-38f, 4.5f), (28f, 6f), (-28f, 6f), (55f, 3.5f), (-55f, 3.5f), (22f, 8f), (-22f, 8f)
        };

        /// <summary>Gösterilen yer uygunsa değişmez (el zıplamasın); değilse sıradaki uygun yer, hiçbiri değilse −1 (el görünmez, yazı kalır).</summary>
        public static int Pick(int current, Func<int, bool> fits)
        {
            if (current >= 0 && current < Tries.Length && fits(current)) return current;
            for (var i = 0; i < Tries.Length; i++) if (i != current && fits(i)) return i;
            return -1;
        }

        /// <summary>Ekrandaki nokta (0–1) ipucuna uygun mu: joystick, çanta, düğmeler ve alttaki yazı şeridinden uzakta, arkadaşın dışında.</summary>
        public static bool Clear(float x, float y, float petLeft, float petRight, float petBottom, float petTop, float marginX, float marginY)
        {
            if (x < 0.24f || x > 0.76f || y < 0.30f || y > 0.70f) return false;
            return x < petLeft - marginX || x > petRight + marginX || y < petBottom - marginY || y > petTop + marginY;
        }
    }
}
