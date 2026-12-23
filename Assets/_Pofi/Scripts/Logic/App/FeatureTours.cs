using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Data;
using Pofi.Logic.Garden;
using Pofi.Logic.Island;
using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Sonradan açılan özelliklerin rehberli tanıtımı: adada el yeri gösterir, yerde oklar oraya yürünebilir yoldan gider; içeride el
    /// sıradaki düğmeyi gösterir. Adımlar kayıttaki bayraklarla ve oyunun kendi durumuyla ilerler; ipuçları kapalıysa (K6 A) gösterilmez.
    /// <list type="bullet">
    /// <item>4. seviye (kullanıcı 30 Kasım 2026, Moyo Oyun 8 ve 12): Gerçek ödüller (dükkân) → tanıtım kartı → el bir ödüle → el
    /// "İste"ye (taş yetmiyorsa "Hedefim olsun"a); ev süsleme (Evim) → el "Süsle"ye → el bir eşyaya → el boş bir kareye.
    /// Adlar Moyo Ebeveyn'deki anlatımla aynı (ortak: "Gerçek ödüller", "Güneş Taşı", 4. seviye).</item>
    /// <item>6. seviye köprü (1 Aralık 2026, "Yeni liste, Moyo Oyun 1"): Tosbi Dede "dört taş yeter" der; oklar kırık köprüye
    /// (iskelenin kapısı) gider, Tosbi köprünün yanında bekler. Okti oraya varınca biter.</item>
    /// <item>6. seviye bahçe (1 Aralık 2026, "Yeni liste, Moyo Oyun 2"): dükkân → tohum al → bahçe → ek → sula → topla
    /// (<see cref="GardenStep"/>, 6 adım). İlk hasatla biter; daha önce hasat etmiş oyuncuya gösterilmez.</item>
    /// <item>Sonradan açılan öteki yerler (aynı kalıp): açılıp henüz girilmemiş en yeni yere el + oklar (<see cref="NewPlace"/>).</item>
    /// </list>
    /// </summary>
    public static class FeatureTours
    {
        public const string Rewards = "rewards", Decor = "decor", Bridge = "bridge", Garden = "garden";
        public const string RewardsUnlock = "real_rewards", DecorUnlock = "home_decor";

        /// <summary>Gerçek ödüller tanıtım kartı görüldü (eski kayıtlarla aynı bayrak: ShopScreen.RewardsIntroFlag).</summary>
        public const string RewardsIntro = "rewards_intro";
        /// <summary>Dükkân içindeki el rehberi bitti (ilk istek gitti ya da hedef seçildi).</summary>
        public const string RewardsDone = "rewards_tour_done";
        /// <summary>Evim'de "Süsle"ye girildi.</summary>
        public const string DecorOpened = "decor_tour_open";
        /// <summary>İlk eşya yerleşti (süsleme rehberi bitti).</summary>
        public const string DecorDone = "decor_tour_done";

        /// <summary>Köprü: Tosbi'nin bölüm açılışı (story.json), onarım noktası (sun_spots.json) ve kapısına yürünen bölge.</summary>
        public const string BridgeStory = Story.StoryScenes.Tosbi, BridgeSpot = "spot_pier_bridge", BridgeRegion = "region_pier";
        /// <summary>Okti köprüye (Tosbi'nin yanına) vardı.</summary>
        public const string BridgeDone = "bridge_tour_done";

        /// <summary>Bahçe bölgesi (levels.json 6. seviye) ve tohumların satıldığı dükkân.</summary>
        public const string GardenRegion = "region_garden", ShopRegion = "region_shop";
        /// <summary>İlk hasat (bahçe rehberi bitti). Eski kayıtlarda hasat sayacı da sayılır.</summary>
        public const string GardenDone = "garden_tour_done", HarvestCounter = "harvests";
        public const int GardenSteps = 6;

        /// <summary>Turların dünyadan istediği bilgiler (Unity'siz test edilir).</summary>
        public sealed class World
        {
            /// <summary>Seviyeyle açılan özellik / bölge (levels.json).</summary>
            public Func<string, bool> Unlocked = id => false;
            /// <summary>Güneş Taşı onarım noktası onarıldı mı (sun_spots.json).</summary>
            public Func<string, bool> Repaired = id => false;
            /// <summary>Eşya tanımı (tohum ve büyüme süresi için).</summary>
            public Func<string, ItemDef> Item = id => null;
            public DateTime Now;
        }

        /// <summary>Adada gösterilecek 4. seviye tanıtımı (hangi yere gidilecek): <see cref="Rewards"/>, <see cref="Decor"/> ya da null.</summary>
        public static string MapTour(GameState s, Func<string, bool> unlocked)
        {
            if (s == null || unlocked == null) return null;
            if (unlocked(RewardsUnlock) && !s.SeenTips.Contains(RewardsIntro)) return Rewards;
            if (DecorPending(s, unlocked) && !s.SeenTips.Contains(DecorOpened)) return Decor;
            return null;
        }

        /// <summary>
        /// Adada sıradaki tanıtım: önce 4. seviye (Gerçek ödüller, süsleme), sonra köprü, sonra bahçe (bekleme adımında yok).
        /// null ise sıradaki yeni yer (<see cref="NewPlace"/>) gösterilebilir.
        /// </summary>
        public static string MapTour(GameState s, World w)
        {
            if (s == null || w == null) return null;
            var first = MapTour(s, w.Unlocked);
            if (first != null) return first;
            if (BridgePending(s, w)) return Bridge;
            var g = GardenNow(s, w);
            return g == GardenStep.BuySeed || g == GardenStep.Plant || g == GardenStep.Water || g == GardenStep.Harvest ? Garden : null;
        }

        /// <summary>Tanıtımın gideceği bölge (kapısına oklar): dükkân, Evim, iskele (köprü) ya da bahçe adımına göre dükkân / bahçe.</summary>
        public static string TourRegion(string tour, GameState s, World w)
        {
            switch (tour)
            {
                case Rewards: return ShopRegion;
                case Decor: return "region_home";
                case Bridge: return BridgeRegion;
                case Garden:
                    var g = GardenNow(s, w);
                    return g == GardenStep.BuySeed ? ShopRegion : g == GardenStep.None || g == GardenStep.Wait ? null : GardenRegion;
                default: return null;
            }
        }

        /// <summary>Süsleme rehberi bekliyor mu (açıldı, henüz eşya yerleşmedi). Evini zaten süslemiş eski oyuncuya gösterilmez.</summary>
        public static bool DecorPending(GameState s, Func<string, bool> unlocked) =>
            s != null && unlocked != null && unlocked(DecorUnlock) && !s.SeenTips.Contains(DecorDone) && s.Home.Count == 0;

        /// <summary>Dükkândaki ödül rehberi bekliyor mu (tanıtım kartı görüldü, ilk istek / hedef henüz yok).</summary>
        public static bool RewardsPending(GameState s, Func<string, bool> unlocked) =>
            s != null && unlocked != null && unlocked(RewardsUnlock) && !s.SeenTips.Contains(RewardsDone);

        /// <summary>Köprü rehberi bekliyor mu: Tosbi bölümü açıldı, köprü onarılmadı, Okti henüz oraya varmadı.</summary>
        public static bool BridgePending(GameState s, World w) =>
            s != null && w != null && s.Story.Seen.Contains(BridgeStory) && !w.Repaired(BridgeSpot) && !s.SeenTips.Contains(BridgeDone);

        // ------------------------------------------------------------------ bahçe (Moyo Oyun 2)

        public enum GardenStep { None, BuySeed, Plant, Water, Wait, Harvest }

        /// <summary>
        /// Bahçe rehberinin sıradaki adımı (oyunun durumundan): hasada hazır ürün → topla; sulanmamış fide → sula; büyüyen fide → bekle;
        /// tohum varsa → ek; yoksa → dükkândan tohum al. Bahçe açılmadıysa, rehber bittiyse ya da daha önce hasat edildiyse yok.
        /// </summary>
        public static GardenStep GardenNow(GameState s, World w)
        {
            if (s == null || w == null || !w.Unlocked(GardenRegion)) return GardenStep.None;
            if (s.SeenTips.Contains(GardenDone) || s.Counters.Total(HarvestCounter) > 0) return GardenStep.None;
            var states = s.Garden.Plots.Select(p =>
            {
                var seed = string.IsNullOrEmpty(p.SeedId) ? null : w.Item(p.SeedId);
                return seed == null ? PlotState.Empty : p.StateAt(w.Now, seed);
            }).ToList();
            if (states.Contains(PlotState.Ready)) return GardenStep.Harvest;
            if (states.Contains(PlotState.NeedsWater)) return GardenStep.Water;
            if (states.Contains(PlotState.Growing)) return GardenStep.Wait;
            return SeedCount(s, w) > 0 ? GardenStep.Plant : GardenStep.BuySeed;
        }

        /// <summary>Çantadaki tohum sayısı.</summary>
        public static int SeedCount(GameState s, World w) =>
            s == null || w == null ? 0 : s.Inventory.Counts.Where(kv => kv.Value > 0 && w.Item(kv.Key)?.Category == ItemCategory.Seed).Sum(kv => kv.Value);

        /// <summary>
        /// Adım etiketi ("n/6"): 1 dükkâna git, 2 tohum al (dükkânda), 3 bahçeye git, 4 ek (bahçede), 5 sula, 6 topla.
        /// <paramref name="inside"/>: dükkânın / bahçenin içinde mi.
        /// </summary>
        public static string GardenLabel(GardenStep g, bool inside)
        {
            int n;
            switch (g)
            {
                case GardenStep.BuySeed: n = inside ? 2 : 1; break;
                case GardenStep.Plant: n = inside ? 4 : 3; break;
                case GardenStep.Water: n = 5; break;
                case GardenStep.Harvest: n = 6; break;
                default: return null;
            }
            return n + "/" + GardenSteps;
        }

        // ------------------------------------------------------------------ sonradan açılan öteki yerler (aynı kalıp)

        /// <summary>
        /// Açılıp henüz girilmemiş en yeni yer (oklar oraya): seviyeyle yeni açılan (bu ya da bir önceki seviye) ya da Güneş Taşı ile
        /// onarılan. Eski oyuncunun yıllanmış "yeni" yerleri sırayla dolaştırılmaz; bahçe kendi rehberiyle, ilk seviyenin yerleri ilk gün
        /// akışıyla gösterilir.
        /// </summary>
        public static string NewPlace(IEnumerable<RegionView> views, int level)
        {
            if (views == null) return null;
            return views.Where(v => v.IsNew && v.Region.Id != GardenRegion && (v.Spot != null || v.UnlockLevel >= level - 1))
                .OrderByDescending(v => v.Spot != null ? level : v.UnlockLevel).Select(v => v.Region.Id).FirstOrDefault();
        }

        public static void Mark(GameState s, string flag) { if (s != null) s.SeenTips.Add(flag); }
    }
}
