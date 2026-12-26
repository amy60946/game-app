using System.Collections.Generic;
using Pofi.Logic.App;

namespace Pofi.Logic.Analytics
{
    /// <summary>
    /// Kullanım olaylarındaki sabit adlar (ortak sozlesme/akislar.md §9 ve §9.2). Gezinmeye yeni ekran ya da oyun eklenince
    /// adı buraya da yazılır: eksik kalırsa TelemetryTests kırılır, ekran sessizce sayım dışında kalmaz.
    /// </summary>
    public static class UsageNames
    {
        /// <summary>app.open'daki <c>cv</c>: panel yeni satırların oranını yalnız bu sayımı gönderen hesaplara böler.</summary>
        public const int ContractVersion = 2;

        public static readonly HashSet<string> Screens = new HashSet<string>
        {
            "login", "petselect", "home", "map", "tasks", "shop", "wardrobe", "minigame", "cards", "garden", "album",
            "settings", "decorate", "festival", "lighthouse", "mail", "friend",
        };

        public static readonly HashSet<string> Games = new HashSet<string>
        {
            "runner", "cards", "coconut", "cave", "swim", "dive", "hike", "ski", "surf", "fishing", "sand", "lighthouse", "festival",
        };

        public static string Screen(AppScreen screen, AppPage page) =>
            (screen == AppScreen.Home ? page.ToString() : screen.ToString()).ToLowerInvariant();

        /// <summary>Oyunun sabit kimliği; kendi sayfası olan oyunlarda (fener, festival, kart) sayfanın adı. Kıyıdan ve gölden dalış aynı oyundur.</summary>
        public static string Game(AppPage page, string miniGameId)
        {
            if (page != AppPage.MiniGame) return page.ToString().ToLowerInvariant();
            return miniGameId == "dive_lake" ? "dive" : miniGameId;
        }
    }
}
