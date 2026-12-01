using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Island;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>Sonradan açılan özelliklerin tanıtımları: 4. seviye (Moyo Oyun 8 ve 12: önce Gerçek ödüller, sonra ev süsleme),
    /// 6. seviye köprü ve bahçe (1 Aralık listesi, Moyo Oyun 1 ve 2), sonradan açılan yerler.</summary>
    public class FeatureToursTests
    {
        private static bool Open(string id) => true;
        private static bool Closed(string id) => false;

        [Test]
        public void Seviye_gelmeden_tanitim_yok()
        {
            var s = new GameState();
            Assert.IsNull(FeatureTours.MapTour(s, Closed));
            Assert.IsFalse(FeatureTours.DecorPending(s, Closed));
            Assert.IsFalse(FeatureTours.RewardsPending(s, Closed));
        }

        [Test]
        public void Once_gercek_oduller_sonra_susleme()
        {
            var s = new GameState();
            Assert.AreEqual(FeatureTours.Rewards, FeatureTours.MapTour(s, Open));
            FeatureTours.Mark(s, FeatureTours.RewardsIntro);   // dükkâna vardı, tanıtım kartını gördü
            Assert.IsTrue(FeatureTours.RewardsPending(s, Open), "dükkân içindeki el rehberi sürer");
            Assert.AreEqual(FeatureTours.Decor, FeatureTours.MapTour(s, Open));
            FeatureTours.Mark(s, FeatureTours.DecorOpened);    // Süsle'ye girdi
            Assert.IsNull(FeatureTours.MapTour(s, Open), "adadaki el ve oklar artık Evim'i göstermez");
            Assert.IsTrue(FeatureTours.DecorPending(s, Open), "ilk eşya yerleşene kadar süsleme eli sürer");
            FeatureTours.Mark(s, FeatureTours.DecorDone);
            Assert.IsFalse(FeatureTours.DecorPending(s, Open));
        }

        [Test]
        public void Evini_suslemis_oyuncuya_susleme_rehberi_gosterilmez()
        {
            var s = new GameState();
            FeatureTours.Mark(s, FeatureTours.RewardsIntro);
            s.Home.Add(new Placement());
            Assert.IsFalse(FeatureTours.DecorPending(s, Open));
            Assert.IsNull(FeatureTours.MapTour(s, Open));
        }

        [Test]
        public void Odul_rehberi_ilk_istekle_biter()
        {
            var s = new GameState();
            FeatureTours.Mark(s, FeatureTours.RewardsIntro);
            FeatureTours.Mark(s, FeatureTours.RewardsDone);
            Assert.IsFalse(FeatureTours.RewardsPending(s, Open));
        }
            // ------------------------------------------------------------------ 1 Aralık listesi: köprü (Moyo Oyun 1) ve bahçe (Moyo Oyun 2)

        private static readonly DateTime Now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>6. seviye dünyası: 4. seviye turları bitmiş, bahçe açık, köprü onarılmamış (gerçek eşya verisi).</summary>
        private static (GameState s, FeatureTours.World w) Level6(bool bridgeRepaired = false)
        {
            var data = TestData.Load();
            var s = new GameState();
            foreach (var f in new[] { FeatureTours.RewardsIntro, FeatureTours.RewardsDone, FeatureTours.DecorOpened, FeatureTours.DecorDone }) FeatureTours.Mark(s, f);
            var levels = new Pofi.Logic.Progression.LevelTable(data.Levels);
            var w = new FeatureTours.World
            {
                Unlocked = id => levels.IsUnlocked(id, 6),
                Repaired = id => bridgeRepaired && id == FeatureTours.BridgeSpot,
                Item = data.Item,
                Now = Now,
            };
            return (s, w);
        }

        [Test]
        public void Kopru_turu_Tosbi_bolumunden_sonra_kopruye_gider_varinca_biter()
        {
            var (s, w) = Level6();
            s.Counters.Totals[FeatureTours.HarvestCounter] = 1;   // bahçe turu bu testte araya girmesin
            Assert.IsNull(FeatureTours.MapTour(s, w), "Tosbi'nin bölümü oynamadan köprüye ok yok");
            s.Story.Seen.Add(FeatureTours.BridgeStory);
            Assert.AreEqual(FeatureTours.Bridge, FeatureTours.MapTour(s, w));
            Assert.AreEqual(FeatureTours.BridgeRegion, FeatureTours.TourRegion(FeatureTours.Bridge, s, w), "oklar iskelenin kapısına (kırık köprü)");
            FeatureTours.Mark(s, FeatureTours.BridgeDone);   // Okti köprüye vardı
            Assert.IsNull(FeatureTours.MapTour(s, w));
        }

        [Test]
        public void Kopru_onarilmissa_kopru_turu_yok()
        {
            var (s, w) = Level6(bridgeRepaired: true);
            s.Counters.Totals[FeatureTours.HarvestCounter] = 1;
            s.Story.Seen.Add(FeatureTours.BridgeStory);
            Assert.IsFalse(FeatureTours.BridgePending(s, w));
            Assert.IsNull(FeatureTours.MapTour(s, w));
        }

        [Test]
        public void Once_4_seviye_turlari_sonra_kopru_sonra_bahce()
        {
            var (s, w) = Level6();
            s.SeenTips.Clear();
            s.Story.Seen.Add(FeatureTours.BridgeStory);
            Assert.AreEqual(FeatureTours.Rewards, FeatureTours.MapTour(s, w));
            FeatureTours.Mark(s, FeatureTours.RewardsIntro);
            FeatureTours.Mark(s, FeatureTours.DecorOpened);
            Assert.AreEqual(FeatureTours.Bridge, FeatureTours.MapTour(s, w));
            FeatureTours.Mark(s, FeatureTours.BridgeDone);
            Assert.AreEqual(FeatureTours.Garden, FeatureTours.MapTour(s, w));
        }

        [Test]
        public void Bahce_turu_altı_adim_sirayla()
        {
            var (s, w) = Level6();
            var data = TestData.Load();
            var seed = data.Items.Where(i => i.Category == Pofi.Logic.Data.ItemCategory.Seed).OrderBy(i => i.Price).First();
            s.Garden.EnsurePlots(6);

            // 1-2: tohum yok → dükkân (adada 1/6, dükkânda 2/6)
            Assert.AreEqual(FeatureTours.GardenStep.BuySeed, FeatureTours.GardenNow(s, w));
            Assert.AreEqual(FeatureTours.Garden, FeatureTours.MapTour(s, w));
            Assert.AreEqual(FeatureTours.ShopRegion, FeatureTours.TourRegion(FeatureTours.Garden, s, w));
            Assert.AreEqual("1/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.BuySeed, false));
            Assert.AreEqual("2/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.BuySeed, true));

            // 3-4: tohum alındı → bahçe, ek
            s.Inventory.Add(seed, 1);
            Assert.AreEqual(FeatureTours.GardenStep.Plant, FeatureTours.GardenNow(s, w));
            Assert.AreEqual(FeatureTours.GardenRegion, FeatureTours.TourRegion(FeatureTours.Garden, s, w));
            Assert.AreEqual("3/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.Plant, false));
            Assert.AreEqual("4/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.Plant, true));

            // 5: ekildi → sula
            Assert.AreEqual(Pofi.Logic.Garden.GardenResult.Ok, s.Garden.Plant(0, seed, s.Inventory));
            Assert.AreEqual(FeatureTours.GardenStep.Water, FeatureTours.GardenNow(s, w));
            Assert.AreEqual("5/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.Water, true));

            // sulandı → büyürken adada ok yok (bekle)
            s.Garden.Water(0, Now);
            Assert.AreEqual(FeatureTours.GardenStep.Wait, FeatureTours.GardenNow(s, w));
            Assert.IsNull(FeatureTours.MapTour(s, w));
            Assert.IsNull(FeatureTours.TourRegion(FeatureTours.Garden, s, w));

            // 6: büyüdü → topla (oklar yeniden bahçeye)
            w.Now = Now.AddMinutes(seed.GrowMinutes + 1);
            Assert.AreEqual(FeatureTours.GardenStep.Harvest, FeatureTours.GardenNow(s, w));
            Assert.AreEqual(FeatureTours.Garden, FeatureTours.MapTour(s, w));
            Assert.AreEqual("6/6", FeatureTours.GardenLabel(FeatureTours.GardenStep.Harvest, true));

            // ilk hasat → bitti
            s.Counters.Totals[FeatureTours.HarvestCounter] = 1;
            Assert.AreEqual(FeatureTours.GardenStep.None, FeatureTours.GardenNow(s, w));
            Assert.IsNull(FeatureTours.MapTour(s, w));
        }

        [Test]
        public void Bahce_acilmadan_ya_da_hasat_etmis_oyuncuya_bahce_turu_yok()
        {
            var (s, w) = Level6();
            w.Unlocked = id => false;
            Assert.AreEqual(FeatureTours.GardenStep.None, FeatureTours.GardenNow(s, w));
            (s, w) = Level6();
            FeatureTours.Mark(s, FeatureTours.GardenDone);
            Assert.AreEqual(FeatureTours.GardenStep.None, FeatureTours.GardenNow(s, w));
        }

        [Test]
        public void Tosbi_kopru_basinda_yurunebilir_yerde_ve_oklar_oraya_varir()
        {
            var t = TestData.Terrain();
            var pier = t.Regions.First(r => r.Id == FeatureTours.BridgeRegion);
            var door = t.Door(pier);
            var (x, z, _) = ResidentSpots.BesideDoor(t, pier);
            Assert.IsTrue(t.Walkable(x, z), "Tosbi karada, yürünebilir yerde");
            Assert.Less(IslandTerrain.Dist(x, z, door.x, door.z), 3f, "Tosbi köprünün (kapının) yanında");
            Assert.Greater(t.FindPath(t.PlazaX, t.PlazaZ, door.x, door.z).Count, 0, "meydandan köprüye yürünebilir yol var");
            // kapıda durunca "Taşı koy" eylemi açılır (MapScreen.SpotAction: bölge kenarına 2,6 m)
            Assert.LessOrEqual(IslandTerrain.Dist(door.x, door.z, pier.X, pier.Z) - pier.Size * 0.55f, 2.6f);
        }

        [Test]
        public void Yeni_yer_en_yenisi_ve_yalniz_yakin_seviyeden()
        {
            RegionView V(string id, int at, bool isNew, bool spot = false) => new RegionView
            {
                Region = new RegionDef { Id = id }, Unlocked = true, UnlockLevel = at, IsNew = isNew,
                Spot = spot ? new SunSpotDef { Id = "spot_" + id } : null,
            };
            var views = new List<RegionView> { V("region_swim_cove", 2, true), V("region_ski_hill", 5, true), V("region_garden", 6, true), V("region_surf_beach", 3, false) };
            Assert.AreEqual("region_ski_hill", FeatureTours.NewPlace(views, 6), "bahçe kendi rehberiyle; eski seviyenin yeri sıraya girmez");
            Assert.IsNull(FeatureTours.NewPlace(views, 8), "yıllanmış yeni yerler dolaştırılmaz");
            views.Add(V("region_pier", 7, true, spot: true));
            Assert.AreEqual("region_pier", FeatureTours.NewPlace(views, 8), "Güneş Taşı ile onarılan yer");
            views.ForEach(v => v.IsNew = false);
            Assert.IsNull(FeatureTours.NewPlace(views, 8));
        }
    }
}
