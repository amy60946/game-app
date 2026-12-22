using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Pet;

namespace Pofi.Tests.Logic
{
    /// <summary>"Oyna" oyunları: top, baloncuk, saklambaç (22 Aralık 2026).</summary>
    public class PlayGamesTests
    {
        [Test]
        public void Her_parmak_hareketi_gecerli_atistir()
        {
            Assert.AreEqual(ThrowKind.Arc, BallThrow.From(0f, 0f, 0.05f).Kind, "yalnız dokunuş");
            Assert.AreEqual(ThrowKind.Roll, BallThrow.From(0.05f, 0.08f, 0.4f).Kind);
            Assert.AreEqual(ThrowKind.High, BallThrow.From(0.02f, 0.4f, 0.12f).Kind);
            Assert.AreEqual(ThrowKind.Far, BallThrow.From(0.2f, 0.5f, 0.4f).Kind);
            Assert.AreEqual(ThrowKind.Arc, BallThrow.From(0f, -0.5f, 0.2f).Kind, "aşağı çekmek de atar");
            foreach (var dx in new[] { -3f, -0.2f, 0f, 0.2f, 3f, float.NaN })
            foreach (var dy in new[] { -2f, 0.1f, 0.3f, 2f })
            foreach (var s in new[] { 0f, 0.1f, 2f })
            {
                var t = BallThrow.From(dx, dy, s);
                Assert.That(t.Side, Is.InRange(-1f, 1f)); Assert.That(t.Depth, Is.InRange(-1f, 1f)); Assert.Greater(t.Seconds, 0.5f);
            }
        }

        [Test]
        public void Bes_pasta_biter_yeni_atis_turu_bildirilir()
        {
            var p = new BallPass();
            Assert.IsTrue(p.Pass(ThrowKind.Arc)); Assert.IsFalse(p.Pass(ThrowKind.Arc)); Assert.IsTrue(p.Pass(ThrowKind.High));
            p.Pass(ThrowKind.Arc); Assert.IsFalse(p.Done); p.Pass(ThrowKind.Arc); Assert.IsTrue(p.Done);
            p.Pass(ThrowKind.Far); Assert.AreEqual(BallPass.Goal, p.Passes);
        }

        [Test]
        public void Baloncuk_basili_tutunca_buyur_on_patlayinca_biter()
        {
            Assert.AreEqual(BubbleBlow.MinSize, BubbleBlow.Size(0f), 1e-4f); Assert.AreEqual(1f, BubbleBlow.Size(9f), 1e-4f);
            var b = new BubbleBlow(); for (var i = 0; i < 10; i++) { Assert.IsFalse(b.Done); b.Pop(); } Assert.IsTrue(b.Done);
        }

        [Test]
        public void Saklambac_ayni_yere_saklanmaz_ve_iki_yanlista_belli_eder()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var h = new HideRound(seed); var last = -1;
                while (!h.Done)
                {
                    Assert.That(h.Spot, Is.InRange(0, h.Spots - 1)); Assert.AreNotEqual(last, h.Spot); last = h.Spot;
                    var wrong = Enumerable.Range(0, h.Spots).Where(i => i != h.Spot).ToArray();
                    h.Look(wrong[0]); h.Look(wrong[0]); Assert.IsFalse(h.Hint, "aynı çalı iki kez sayılmaz");
                    h.Look(wrong[1]); Assert.IsTrue(h.Hint);
                    Assert.IsTrue(h.Look(h.Spot));
                }
                Assert.IsFalse(h.Look(0));
            }
        }

        [Test]
        public void Onerilen_oyun_her_gun_degisir_ucu_de_hep_var()
        {
            Assert.AreEqual(3, Enumerable.Range(0, 3).Select(d => PlayToys.Order(d)[0]).Distinct().Count());
            foreach (var d in new[] { -4, 0, 5, 20000 }) Assert.AreEqual(3, PlayToys.Order(d).Distinct().Count());
        }
    }
}
