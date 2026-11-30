using System;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Ada göstergesinin (HUD) ekran oranına göre yerleşim kuralları (Moyo Oyun 2, kullanıcı 30 Kasım 2026: "iPad'de inci ve
    /// Güneş Taşı göstergeleri üst kenarda olması gerekirken ekranın ortasına yakın duruyor"). Tuval yüksekliği hep 1080 birim,
    /// genişlik ekrana göre (iPhone ≈ 2340, 16:9 = 1920, iPad 11" ≈ 1550, iPad 4:3 = 1440): yerleşim tek cihaza değil, eldeki
    /// genişliğe göre seçilir.
    /// </summary>
    public static class HudLayout
    {
        public enum CurrencyMode
        {
            /// <summary>İki hap yan yana, üst kenarda (telefon).</summary>
            Row,
            /// <summary>İki hap alt alta, yine üst kenarda: profil ile Görev düğmesi arasına tek hap sığıyor (iPad).</summary>
            Stack,
            /// <summary>Tek hap bile sığmıyor: profil satırının altında ortada (çok dar pencere; eski davranış).</summary>
            Below,
        }

        public readonly struct CurrencyPlace
        {
            public readonly CurrencyMode Mode;
            /// <summary>Şeridin (ya da hap sütununun) merkezi, tuvalin yatay ortasından.</summary>
            public readonly float X;
            public CurrencyPlace(CurrencyMode mode, float x) { Mode = mode; X = x; }
        }

        /// <summary>
        /// Taş / inci sayaçlarının yeri. <paramref name="left"/>: sol üst profil ayrıntısının sağ kenarı, <paramref name="right"/>:
        /// sağ üstteki Görev düğmesinin sol kenarı (ikisi de tuvalin sol kenarından), <paramref name="rowW"/>: iki hap yan yana,
        /// <paramref name="pillW"/>: tek hap (soldan taşan simgesiyle).
        /// </summary>
        public static CurrencyPlace Currency(float width, float left, float right, float rowW, float pillW)
        {
            var gap = right - left;
            if (gap >= rowW)
            {
                var c = Math.Min(Math.Max(width * 0.5f, left + rowW * 0.5f), right - rowW * 0.5f);   // ortada; profile değecekse sağa kayar
                return new CurrencyPlace(CurrencyMode.Row, c - width * 0.5f);
            }
            if (gap >= pillW) return new CurrencyPlace(CurrencyMode.Stack, (left + right) * 0.5f - width * 0.5f);
            return new CurrencyPlace(CurrencyMode.Below, 0f);
        }
    }
}
