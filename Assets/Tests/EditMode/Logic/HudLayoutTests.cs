using NUnit.Framework;
using Pofi.Logic.App;

namespace Pofi.Tests.Logic
{
    /// <summary>Ada göstergesi yerleşimi ekran oranına göre (Moyo Oyun 2): sayaçlar her cihazda üst kenarda.</summary>
    public class HudLayoutTests
    {
        // MapScreen.Hud ölçüleri (G = 1,5): profil ayrıntısının sağı, Görev düğmesinin solu, iki hap, tek hap
        private const float G = 1.5f, RowW = 340f * G, PillW = 172f * G;
        private static float Left => (20f + 116f + 12f + 340f) * G + 16f;
        private static float Right(float w) => w - (22f + 100f + 22f + 84f) * G - 16f;

        private static HudLayout.CurrencyPlace At(float w) => HudLayout.Currency(w, Left, Right(w), RowW, PillW);

        [TestCase(2340f)]   // iPhone 19,5:9
        [TestCase(1920f)]   // 16:9
        public void Telefonda_sayaclar_yan_yana(float w)
        {
            var p = At(w);
            Assert.AreEqual(HudLayout.CurrencyMode.Row, p.Mode);
            Assert.GreaterOrEqual(w * 0.5f + p.X - RowW * 0.5f, Left - 0.01f, "profile binmez");
            Assert.LessOrEqual(w * 0.5f + p.X + RowW * 0.5f, Right(w) + 0.01f, "Görev düğmesine binmez");
        }

        [TestCase(1440f)]   // iPad 4:3
        [TestCase(1550f)]   // iPad 11 inç
        public void Ipadde_sayaclar_ust_kenarda_alt_alta(float w)
        {
            var p = At(w);
            Assert.AreEqual(HudLayout.CurrencyMode.Stack, p.Mode, "profil satırının altına (ekranın ortasına doğru) inmez");
            Assert.GreaterOrEqual(w * 0.5f + p.X - PillW * 0.5f, Left - 0.01f);
            Assert.LessOrEqual(w * 0.5f + p.X + PillW * 0.5f, Right(w) + 0.01f);
        }

        [Test]
        public void Tek_hap_bile_sigmiyorsa_profilin_altinda()
        {
            Assert.AreEqual(HudLayout.CurrencyMode.Below, At(1300f).Mode);
        }

        [Test]
        public void Genis_ekranda_tam_ortada_dar_aralikta_saga_kayar()
        {
            Assert.AreEqual(0f, At(2340f).X, 0.01f);
            Assert.Greater(At(1920f).X, 0f, "16:9'da profil ayrıntısına değmemek için sağa kayar");
        }

        [Test]
        public void Baloncuk_gostergenin_altina_girmez()
        {
            var hud = new[] { new HudRect(0, 800, 420, 1080), new HudRect(1500, 900, 1660, 1080), new HudRect(1700, 900, 1900, 1080), new HudRect(1500, 780, 1900, 890) };
            for (var x = 60f; x <= 1860f; x += 45f) for (var y = 60f; y <= 1020f; y += 45f)
            {
                float a = x, b = y; Assert.IsTrue(HudClear.Push(ref a, ref b, 60f, hud, 1920f, 1080f), x + "," + y);
                foreach (var r in hud) Assert.IsFalse(r.Hits(a, b, 60f), x + "," + y);
                Assert.IsTrue(a >= 60f && a <= 1860f && b >= 60f && b <= 1020f);
                var free = true; foreach (var r in hud) free &= !r.Hits(x, y, 60f); if (free) Assert.IsTrue(a == x && b == y, "boştaki baloncuk yerinden oynamaz");
            }
            float p = 100f, q = 100f; Assert.IsFalse(HudClear.Push(ref p, ref q, 60f, new[] { new HudRect(0, 0, 200, 200) }, 200f, 200f));
        }
    
        /// <summary>Haritadaki yer adı (enine uzun) göstergenin altında kalmaz; boştaki ad kıpırdamaz (27 Aralık 2026).</summary>
        [Test]
        public void Haritadaki_ad_gostergenin_yanina_kayar()
        {
            var hud = new[] { new HudRect(0, 960, 740, 1080), new HudRect(780, 990, 1240, 1080), new HudRect(1500, 900, 1900, 1080), new HudRect(1210, 760, 1340, 980) };
            for (var x = 0f; x <= 1920f; x += 40f)
                for (var y = 0f; y <= 1080f; y += 30f)
                {
                    float a = x, b = y; var ok = HudClear.Push(ref a, ref b, 190f, 32f, hud, 1920f, 1080f); Assert.IsTrue(ok, x + "," + y);
                    Assert.IsTrue(HudClear.Free(a, b, 190f, 32f, hud));
                    if (HudClear.Free(x, y, 190f, 32f, hud)) { Assert.AreEqual(x, a); Assert.AreEqual(y, b); }
                }
        }
    
        /// <summary>Harita kenarındaki yerin adı kesilmez; ekran dışındaki yerin adı kenara yapışmaz (27 Aralık 2026).</summary>
        [Test]
        public void Kenardaki_yerin_adi_kesilmez()
        {
            for (var x = -100f; x <= 2020f; x += 20f) { var k = HudClear.Keep(x, 190f, 1920f); Assert.IsTrue(k - 190f >= 0f && k + 190f <= 1920f, x.ToString()); }
            Assert.AreEqual(900f, HudClear.Keep(900f, 190f, 1920f)); Assert.AreEqual(-300f, HudClear.Keep(-300f, 190f, 1920f)); Assert.AreEqual(2200f, HudClear.Keep(2200f, 190f, 1920f));
        }

        /// <summary>İpucu eli gösterdiği düğmenin altındaki düğmeyi örtmez; boş yerde yönünü değiştirmez (27 Aralık 2026).</summary>
        [Test]
        public void Ipucu_eli_baska_dugmeyi_ortmez()
        {
            var goster = new HudRect(1000, 780, 1270, 860);
            float tx = 1135f, ty = 820f, dx = 0f, dy = -1f;
            Assert.AreEqual(0f, HandPose.Turn(tx, ty, dx, dy, 62f, 170f, 50f, new[] { goster }, 1920f, 1440f), "boş yerde istenen yön");
            var near = new HudRect(1010, 600, 1250, 720); var t = HandPose.Turn(tx, ty, dx, dy, 62f, 170f, 50f, new[] { goster, near }, 1920f, 1440f); Assert.AreNotEqual(0f, t);
            var a = t * System.Math.PI / 180.0; double cx = dx * System.Math.Cos(a) - dy * System.Math.Sin(a), cy = dx * System.Math.Sin(a) + dy * System.Math.Cos(a);
            for (var d = 62f; d <= 232f; d += 17f) Assert.IsFalse(near.Hits((float)(tx + cx * d), (float)(ty + cy * d), 20f), "el düğmeyi örtüyor: " + d);
            // köşedeki hedefte el ekranın içinde kalır
            t = HandPose.Turn(1880f, 1040f, 0.7f, 0.7f, 62f, 170f, 50f, new HudRect[0], 1920f, 1080f); a = t * System.Math.PI / 180.0;
            Assert.Less(1880 + (0.7 * System.Math.Cos(a) - 0.7 * System.Math.Sin(a)) * 232, 1920); Assert.Less(1040 + (0.7 * System.Math.Sin(a) + 0.7 * System.Math.Cos(a)) * 232, 1080);
        }
    }
}
