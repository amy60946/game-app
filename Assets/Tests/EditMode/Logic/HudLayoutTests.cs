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
    }
}
