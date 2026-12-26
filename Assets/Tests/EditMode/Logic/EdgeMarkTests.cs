using System;
using NUnit.Framework;
using Pofi.Logic.Places;

namespace Pofi.Tests.Logic
{
    public class EdgeMarkTests
    {
        private static EdgeMark At(float r, float u, float a) => EdgeMark.Of(r, u, a, 960f, 440f, 0.55f, 130f, 250f, 120f);

        [Test] public void Onundeki_hedefte_rozet_yok() { Assert.IsTrue(At(0f, 0f, 8f).InView); Assert.IsTrue(At(3f, -1f, 8f).InView); }

        [Test]
        public void Yandaki_ve_arkadaki_hedef_dogru_kenarda()
        {
            Assert.Greater(At(20f, 0f, 3f).X, 800f); Assert.Less(At(-20f, 0f, 3f).X, -800f);
            var behindLeft = At(-4f, -2f, -9f); Assert.IsFalse(behindLeft.InView); Assert.Less(behindLeft.X, -800f);
            Assert.Greater(At(0f, 0f, -9f).X, 800f, "tam arkada: sağa dön"); Assert.Less(At(0f, -9f, 2f).Y, -300f); Assert.AreEqual(-90f, At(0f, -9f, 2f).Angle, 0.5f);
        }

        [Test]
        public void Her_yonde_ekranin_icinde_kalir()
        {
            var r = new Random(5); for (var i = 0; i < 4000; i++)
            {
                float F() => (float)r.NextDouble() * 60f - 30f; var m = At(F(), F(), F()); if (m.InView) continue;
                Assert.LessOrEqual(Math.Abs(m.X), 830.1f); Assert.LessOrEqual(m.Y, 190.1f); Assert.GreaterOrEqual(m.Y, -320.1f); Assert.IsFalse(float.IsNaN(m.Angle));
            }
        }
    }
}
