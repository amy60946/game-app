using Pofi.Logic.App;

namespace Pofi.Logic.Core
{
    /// <summary>
    /// Kullanılmayan görsel ve modellerin ne zaman bellekten bırakılacağı (25 Aralık 2026, Android "Out of memory"). Oyun tek sahnede
    /// çalışır; Unity yüklenen dosyaları yalnız sahne değişince kendiliğinden bırakır, o yüzden gezilen her ekranın görselleri birikiyordu.
    /// Bırakma kısa bir duraklama yapar: yalnız kendi modelleri olan bir ekrandan çıkarken, art arda değil.
    /// </summary>
    public static class MemoryPolicy
    {
        /// <summary>4 GB ve altı telefon (işletim sistemi bir kısmını ayırdığı için sınır biraz üstte).</summary>
        public const int SmallRamMb = 4600;
        public const float SmallGap = 60f, NormalGap = 180f, LowGap = 5f;

        /// <summary>Kendi modelleri ya da büyük görselleri olan sayfa: çıkınca bırakmaya değer.</summary>
        public static bool Heavy(AppPage page)
        {
            switch (page)
            {
                case AppPage.Home: case AppPage.Map: case AppPage.Tasks: case AppPage.Mail: case AppPage.Settings: return false;
                default: return true;
            }
        }

        /// <param name="sinceLast">Son bırakmadan bu yana geçen süre (sn); hiç olmadıysa çok büyük bir sayı.</param>
        /// <param name="lowWarning">Telefon "bellek azaldı" dedi: aralık beklenmez (uyarı yağmuru için kısa bir ara kalır).</param>
        public static bool ShouldSweep(bool leftHeavy, float sinceLast, int ramMb, bool lowWarning)
        {
            if (lowWarning) return sinceLast >= LowGap;
            if (!leftHeavy) return false;
            return sinceLast >= (ramMb > 0 && ramMb <= SmallRamMb ? SmallGap : NormalGap);
        }
    }
}
