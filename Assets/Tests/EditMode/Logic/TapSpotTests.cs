using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests
{
    public class TapSpotTests
    {
        [Test]
        public void El_uygun_oldugu_surece_yerinde_kalir_degilse_siradakine_gecer()
        {
            Assert.AreEqual(0, TapSpot.Pick(-1, i => true));
            Assert.AreEqual(3, TapSpot.Pick(3, i => true));
            Assert.AreEqual(1, TapSpot.Pick(0, i => i > 0));
            Assert.AreEqual(-1, TapSpot.Pick(2, i => false));
            Assert.AreEqual(0, TapSpot.Pick(99, i => true));
        }

        [Test]
        public void El_arkadasin_ustunu_ve_kenardaki_dugmeleri_gostermez()
        {
            // iPad karesi (29 Aralık 2026): arkadaş ortada; eski nokta (0,50; 0,49) başının üstündeydi
            Assert.IsFalse(TapSpot.Clear(0.50f, 0.49f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f));
            Assert.IsFalse(TapSpot.Clear(0.50f, 0.55f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f), "halka da başa değmesin");
            Assert.IsTrue(TapSpot.Clear(0.66f, 0.45f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f));
            Assert.IsTrue(TapSpot.Clear(0.35f, 0.45f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f));
            Assert.IsFalse(TapSpot.Clear(0.12f, 0.45f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f), "joystick ve çanta");
            Assert.IsFalse(TapSpot.Clear(0.66f, 0.15f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f), "alttaki yazı şeridi");
            Assert.IsFalse(TapSpot.Clear(0.66f, 0.85f, 0.45f, 0.56f, 0.16f, 0.50f, 0.05f, 0.07f), "gök ve göstergeler");
        }
    }
}
