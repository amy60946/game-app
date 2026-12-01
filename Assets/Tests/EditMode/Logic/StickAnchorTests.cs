using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Yüzen joystick (Moyo Oyun 6): taban parmağı izler; kamera arkaya yerleşince "yukarı = ileri".</summary>
    public class StickAnchorTests
    {
        private const float R = 100f;

        [Test]
        public void Parmak_yaricapin_icindeyken_taban_yerinde()
        {
            Assert.AreEqual((0f, 0f), StickAnchor.Follow(0f, 0f, 80f, 0f, R));
            Assert.AreEqual((0f, 0f), StickAnchor.Follow(0f, 0f, 0f, R * StickAnchor.Slack, R));
        }

        [Test]
        public void Parmak_uzaklasinca_taban_izler()
        {
            // parmak 400 birim sağa kaydı (ekranın ortasına doğru): taban hemen dibinde kalır
            var b = StickAnchor.Follow(0f, 0f, 400f, 0f, R);
            Assert.AreEqual(400f - R * StickAnchor.Slack, b.x, 0.01f);
            Assert.AreEqual(0f, b.y, 0.01f);
            // küçük bir ters hareket yönü hemen değiştirir: 150 birim geri çekince parmak tabanın öbür yanında
            Assert.Less(400f - 150f - b.x, 0f);
        }

        [Test]
        public void Kamera_yerlesince_tutulan_yon_yukari_olur_ve_yol_degismez()
        {
            // dokunuş başında kamera 0°; parmak sağda (90°): Okti doğuya yürür, kamera arkasına (90°) döndü
            float stickYaw = 0f, bx = 500f, by = 300f;
            const float fx = 600f, fy = 300f;
            var before = StickAnchor.WorldYaw(stickYaw, bx, by, fx, fy);
            Assert.AreEqual(90f, before, 0.01f);

            Assert.IsTrue(StickAnchor.Realign(90f, 90f, ref stickYaw, ref bx, ref by, fx, fy, R, 50f));
            Assert.AreEqual(90f, stickYaw, 0.01f, "kilit yönü artık kameranın yönü");
            Assert.AreEqual(fx, bx, 0.01f, "taban parmağın tam altında");
            Assert.AreEqual(fy - R, by, 0.01f);
            Assert.AreEqual(before, StickAnchor.WorldYaw(stickYaw, bx, by, fx, fy), 0.01f, "Okti'nin gittiği yön aynı");

            // artık parmağı sola çekmek ekranda sola döndürür (dünya yönü azalır)
            Assert.Less(StickAnchor.WorldYaw(stickYaw, bx, by, fx - 60f, fy), before);
        }

        [Test]
        public void Kamera_donerken_ya_da_gerek_yokken_hizalanmaz()
        {
            float y = 0f, bx = 500f, by = 300f;
            // kamera henüz dönüyor (arkaya 40° var)
            Assert.IsFalse(StickAnchor.Realign(50f, 90f, ref y, ref bx, ref by, 600f, 300f, R, 50f));
            // Okti başka yöne bakıyor (henüz dönmedi)
            Assert.IsFalse(StickAnchor.Realign(30f, 30f, ref y, ref bx, ref by, 600f, 300f, R, 50f));
            // parmak zaten yukarıda
            Assert.IsFalse(StickAnchor.Realign(0f, 0f, ref y, ref bx, ref by, 505f, 400f, R, 50f));
            // parmak neredeyse ortada
            Assert.IsFalse(StickAnchor.Realign(90f, 90f, ref y, ref bx, ref by, 520f, 300f, R, 50f));
            Assert.AreEqual(0f, y); Assert.AreEqual(500f, bx); Assert.AreEqual(300f, by);
        }

        [Test]
        public void Taban_ekranin_altina_kacacaksa_hizalanmaz()
        {
            // parmak alt kenarda aşağı çekili (Okti kameraya doğru yürüdü, kamera arkasına geçti)
            float y = 0f, bx = 400f, by = 150f;
            Assert.IsFalse(StickAnchor.Realign(180f, 180f, ref y, ref bx, ref by, 400f, 60f, R, 50f), "taban ekran dışına inerse geri dönülemez");
            Assert.AreEqual(150f, by);
        }
    }
}
