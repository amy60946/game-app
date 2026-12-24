using NUnit.Framework;
using Pofi.Logic.Garden;

namespace Pofi.Tests
{
    public class GardenFrameTests
    {
        // küçük iPhone, büyük iPhone, iPad 4:3, iPad 11, Android tablet
        private static readonly float[] Screens = { 667f / 375f, 956f / 440f, 4f / 3f, 1180f / 820f, 1.6f };

        [Test]
        public void Bas_ve_sapka_her_ekranda_gorunur([Values(1.4f, 1.75f, 2.05f, 2.6f)] float top)
        {
            foreach (var a in Screens)
            {
                var v = GardenFrame.For(a, top);
                Assert.GreaterOrEqual(GardenFrame.ScreenY(v, top, GardenFrame.PetZ), 0.034f, "baş, oran " + a);
                Assert.AreEqual(0.93f, GardenFrame.ScreenY(v, 0f, GardenFrame.FrontZ), 0.005f, "ön kenar, oran " + a);
                Assert.Less(GardenFrame.ScreenY(v, 0f, -1.1f), 0.78f, "ön yatak tohum tepsisinin üstünde, oran " + a);
                Assert.Less(GardenFrame.ScreenX(v, a, 2.97f, 0.3f, -0.55f), 1f, "sağ yatak, oran " + a);
                var tall = System.Math.Min(top, 2.05f); var x = GardenFrame.PetAt(v, a, tall);
                Assert.Less(GardenFrame.ScreenX(v, a, x + tall * 0.34f, tall * 0.75f, GardenFrame.PetZ), GardenFrame.MusicLeft(a), "müzik düğmesine girmez, oran " + a);
                Assert.Greater(x, 0.35f, "korkuluğa girmez, oran " + a);
            }
        }

        [Test]
        public void Kisa_arkadasta_kamera_geri_cekilmez() => Assert.AreEqual(7.5f, GardenFrame.For(2.17f, 1.4f).Distance, 0.001f);
    }
}
