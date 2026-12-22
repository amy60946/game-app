using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Hoş geldin incisi ilk beslemede istenir; o an ağ yoksa bağlantı gelince (başarılı senkrondan sonra) kendiliğinden,
    /// bir kez yeniden istenir. Sunucu da çocuk başına bir kez verir (already_claimed).
    /// </summary>
    public static class WelcomeRetry
    {
        public static bool Due(GameState s) =>
            s != null && !s.SeenTips.Contains(Guide.WelcomeFlag) && s.Counters.Total("pet_fed") > 0;
    }
}
