using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>4. seviye tanıtımları (Moyo Oyun 8 ve 12): önce Gerçek ödüller, sonra ev süsleme; her biri bir kez.</summary>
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
    }
}
