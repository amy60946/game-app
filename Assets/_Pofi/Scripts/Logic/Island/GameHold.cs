using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Beklemedeki oyunlar (kullanıcı, 24 Ekim 2026: "mini oyunlarda hindistan cevizi toplamayı tutalım, diğerleri şimdilik
    /// beklemede kalsın"). Bekleyen oyunun yeri adada durur ama açılmaz ("Yakında"), "sıradaki yer" şeridinde, rehberde ve
    /// günlük görevlerde çıkmaz. Bir oyunu yeniden açmak için adını <see cref="ActiveMiniGames"/>'e eklemek yeter.
    /// </summary>
    public static class GameHold
    {
        /// <summary>Açık mini oyunlar (23 Aralık 2026: dağ, tepe, sahil ve iskele de açıldı): Ceviz Yakala + Oyun Kulübesi'nde Gezegen Koşusu (25 Ekim 2026, kart oyunlarının yerine).</summary>
        public static readonly HashSet<string> ActiveMiniGames = new HashSet<string> { "coconut", "runner", "cave", "swim", "hike", "ski", "surf", "fishing" };

        /// <summary>Bölgesi olmayan, adanın kendisinden açılan küçük oyunlar: kıyıdan ve gölden dalış, kumsaldaki kova.</summary>
        private static readonly HashSet<string> Roaming = new HashSet<string> { "dive", "dive_lake", "sand" };

        /// <summary>Ekranı olan, açılabilen küçük oyun mu?</summary>
        public static bool Playable(string id) => id != null && (ActiveMiniGames.Contains(id) || Roaming.Contains(id));

        public static bool MiniGameOnHold(string id) => !string.IsNullOrEmpty(id) && !ActiveMiniGames.Contains(id);

        public static bool RegionOnHold(RegionDef r)
        {
            if (r == null) return false;
            var kind = IslandMap.KindOf(r.Target, out var arg);
            return kind == RegionTargetKind.MiniGame && MiniGameOnHold(arg);
        }

        /// <summary>Özellik anahtarı (levels.json / daily_quests.json "unlock": minigame_swim …) beklemede mi?</summary>
        public static bool FeatureOnHold(string feature)
        {
            return !string.IsNullOrEmpty(feature) && feature.StartsWith("minigame_") && MiniGameOnHold(feature.Substring("minigame_".Length));
        }

        /// <summary>Seviye kutlamasında beklemedeki oyunlar ve yerleri "açıldı" diye listelenmez.</summary>
        public static void FilterLevelUp(Progression.LevelUp up, IslandMap map)
        {
            if (up == null) return;
            up.Unlocked.RemoveAll(id => FeatureOnHold(id) || (map != null && RegionOnHold(map.Find(id))));
        }
    }
}
