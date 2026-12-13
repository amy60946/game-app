using Pofi.Logic.Services;
using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>Oyunun ana ekranları (M1–M2 dikey dilim).</summary>
    public enum AppScreen { Login, PetSelect, PetName, Home }

    /// <summary>Pet hazır olduktan sonra alt menüden açılan sayfalar.</summary>
    public enum AppPage { Home, Map, Tasks, Shop, Wardrobe, MiniGame, Cards, Garden, Album, Settings, Decorate, Festival, Lighthouse }

    /// <summary>
    /// Hangi ekranın gösterileceğine karar verir. Unity katmanı yalnızca sonucu çizer;
    /// kural burada ve birim testlidir.
    /// </summary>
    public static class AppFlow
    {
        public static AppScreen Decide(ChildSession session, GameState state)
        {
            if (session == null) return AppScreen.Login;
            if (state == null || string.IsNullOrEmpty(state.PetId)) return AppScreen.PetSelect;
            if (string.IsNullOrEmpty(state.PetName)) return AppScreen.PetName;
            return AppScreen.Home;
        }

        /// <summary>Kayıt başka bir çocuğa aitse (cihazda kod değişti) yeni kayıt açılır.</summary>
        public static bool BelongsTo(GameState state, ChildSession session) =>
            state != null && session != null && state.ChildId == session.ChildId;

        /// <summary>
        /// Geri (ekrandaki geri düğmesi ve Android geri tuşu): evin alt sayfaları (defter, ayarlar, süsle) Evim'e, diğerleri
        /// adaya döner. Adanın kendisinde geri yok (null): Android'de uygulama arka plana alınır.
        /// </summary>
        public static AppPage? BackTarget(AppPage page)
        {
            if (page == AppPage.Map) return null;
            return page == AppPage.Settings || page == AppPage.Album || page == AppPage.Decorate ? AppPage.Home : AppPage.Map;
        }
    }
}
