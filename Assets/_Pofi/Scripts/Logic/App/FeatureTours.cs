using System;
using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>
    /// 4. seviyede açılan iki özelliğin rehberli tanıtımı (kullanıcı 30 Kasım 2026):
    /// Moyo Oyun 8 "seviye 4 olunca gerçek hayatta ödül talep etme sürecini rehberli anlatımla izah et, yönlendirme okları ve eller
    /// görünür olsun" ve Moyo Oyun 12 "evi süsleyebileceğimi şans eseri gördüm; ilk süsleme yönlendirmelerle yapılmalı".
    /// Adada: el yeri gösterir, yerde oklar oraya yürünebilir yoldan gider (önce Gerçek ödüller, o bitince süsleme). İçeride:
    /// Gerçek ödüller → tanıtım kartı → el bir ödüle → el "İste"ye (taş yetmiyorsa "Hedefim olsun"a); Evim → el "Süsle"ye →
    /// el bir eşyaya → el boş bir kareye. Adımlar kayıttaki bayraklarla ilerler; ipuçları kapalıysa (K6 A) gösterilmez.
    /// Adlar Moyo Ebeveyn'deki anlatımla aynı (ortak: "Gerçek ödüller", "Güneş Taşı", 4. seviye).
    /// </summary>
    public static class FeatureTours
    {
        public const string Rewards = "rewards", Decor = "decor";
        public const string RewardsUnlock = "real_rewards", DecorUnlock = "home_decor";

        /// <summary>Gerçek ödüller tanıtım kartı görüldü (eski kayıtlarla aynı bayrak: ShopScreen.RewardsIntroFlag).</summary>
        public const string RewardsIntro = "rewards_intro";
        /// <summary>Dükkân içindeki el rehberi bitti (ilk istek gitti ya da hedef seçildi).</summary>
        public const string RewardsDone = "rewards_tour_done";
        /// <summary>Evim'de "Süsle"ye girildi.</summary>
        public const string DecorOpened = "decor_tour_open";
        /// <summary>İlk eşya yerleşti (süsleme rehberi bitti).</summary>
        public const string DecorDone = "decor_tour_done";

        /// <summary>Adada gösterilecek tanıtım (hangi yere gidilecek): <see cref="Rewards"/>, <see cref="Decor"/> ya da null.</summary>
        public static string MapTour(GameState s, Func<string, bool> unlocked)
        {
            if (s == null || unlocked == null) return null;
            if (unlocked(RewardsUnlock) && !s.SeenTips.Contains(RewardsIntro)) return Rewards;
            if (DecorPending(s, unlocked) && !s.SeenTips.Contains(DecorOpened)) return Decor;
            return null;
        }

        /// <summary>Süsleme rehberi bekliyor mu (açıldı, henüz eşya yerleşmedi). Evini zaten süslemiş eski oyuncuya gösterilmez.</summary>
        public static bool DecorPending(GameState s, Func<string, bool> unlocked) =>
            s != null && unlocked != null && unlocked(DecorUnlock) && !s.SeenTips.Contains(DecorDone) && s.Home.Count == 0;

        /// <summary>Dükkândaki ödül rehberi bekliyor mu (tanıtım kartı görüldü, ilk istek / hedef henüz yok).</summary>
        public static bool RewardsPending(GameState s, Func<string, bool> unlocked) =>
            s != null && unlocked != null && unlocked(RewardsUnlock) && !s.SeenTips.Contains(RewardsDone);

        public static void Mark(GameState s, string flag) { if (s != null) s.SeenTips.Add(flag); }
    }
}
