using NUnit.Framework;
using Pofi.Logic.App;

namespace Pofi.Tests
{
    public class ViewQualityTests
    {
        private static bool Run(ViewQuality q, float fps, float seconds) { var changed = false; for (var t = 0f; t < seconds; t += 1f / fps) changed |= q.Tick(1f / fps); return changed; }

        [TestCase(7600, ViewQuality.Full)] [TestCase(5500, ViewQuality.Full)] [TestCase(3700, ViewQuality.Middle)] [TestCase(2900, ViewQuality.Light)] [TestCase(0, ViewQuality.Full)]
        public void Bellek_ilk_kademeyi_verir(int mb, int level) => Assert.AreEqual(level, new ViewQuality(mb, -1).Level);

        [TestCase(7600, 0)] [TestCase(3700, 0)] [TestCase(2900, 1)] [TestCase(0, 0)]
        public void Dokular_yalniz_az_bellekli_telefonda_kuculur(int mb, int drop) => Assert.AreEqual(drop, ViewQuality.TextureDrop(mb));

        [Test] public void Akici_telefonda_kalite_hic_dusmez() { var q = new ViewQuality(8000, -1); Assert.IsFalse(Run(q, 60f, 120f)); Assert.AreEqual(ViewQuality.Full, q.Level); }

        [Test] public void Takilan_telefonda_kademe_kademe_iner_en_altta_durur()
        {
            var q = new ViewQuality(8000, -1); Assert.IsTrue(Run(q, 30f, 16f)); Assert.AreEqual(ViewQuality.Middle, q.Level);
            Run(q, 30f, 60f); Assert.AreEqual(ViewQuality.Light, q.Level); Assert.IsFalse(Run(q, 20f, 60f)); Assert.AreEqual(ViewQuality.Light, q.Level);
        }

        [Test] public void Kisa_takilma_ve_isinma_kaliteyi_dusurmez()
        {
            var q = new ViewQuality(8000, -1); Assert.IsFalse(Run(q, 20f, 5.5f)); Run(q, 60f, 30f); Assert.IsFalse(Run(q, 30f, 4.1f)); Run(q, 60f, 30f);
            for (var i = 0; i < 20; i++) Assert.IsFalse(q.Tick(0.6f)); Assert.AreEqual(ViewQuality.Full, q.Level);
        }

        [Test] public void Daha_once_inilen_kademe_hatirlanir_ama_kaliteyi_yukseltmez()
        {
            Assert.AreEqual(ViewQuality.Middle, new ViewQuality(8000, ViewQuality.Middle).Level); Assert.AreEqual(ViewQuality.Light, new ViewQuality(2900, ViewQuality.Full).Level);
        }

        [Test] public void Alt_kademeler_daha_hafiftir()
        {
            for (var l = ViewQuality.Light; l < ViewQuality.Full; l++) { Assert.Less(ViewQuality.Scale(l), ViewQuality.Scale(l + 1)); Assert.LessOrEqual(ViewQuality.Samples(l), ViewQuality.Samples(l + 1)); Assert.Less(ViewQuality.Shadow(l), ViewQuality.Shadow(l + 1)); }
        }
    }
}
