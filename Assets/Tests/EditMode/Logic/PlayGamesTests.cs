using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Pet;

namespace Pofi.Tests.Logic
{
    /// <summary>"Oyna" oyunları: top, baloncuk, saklambaç (22 Aralık 2026).</summary>
    public class PlayGamesTests
    {
        [Test]
        public void Top_nisan_alinan_cemberden_gecer_kacan_atista_cember_buyur()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var g = new HoopGame(seed); var time = 0f; var n = 0;
                while (!g.Done)
                {
                    Assert.Less(++n, 40, "oyun tıkandı"); time += 0.7f;
                    Assert.IsFalse(g.Throw(5f, 0f, time, 1f), "çok uzağa atılan top geçmez");
                    var r = g.Radius; Assert.IsFalse(g.Throw(-5f, 0f, time, 1f)); Assert.GreaterOrEqual(g.Radius, r); Assert.LessOrEqual(g.Radius, 0.40f * 1.6f + 1e-4f);
                    // çemberin yerini bilen parmak her zaman geçirir: hedef parmağın ulaşabildiği yerde
                    float s = g.Now.SideAt(time), h = g.Now.HeightAt(time);
                    HoopGame.Aim(s * 0.40f, (h - 0.12f) / 2.1f * 0.42f, out var side, out var height);
                    Assert.AreEqual(s, side, 0.01f); Assert.AreEqual(h, height, 0.01f);
                    Assert.IsTrue(g.Throw(side, height, time, 1f)); Assert.AreEqual(0, g.Misses);
                }
                Assert.IsTrue(g.Now.Held, "son çemberi Okti taşır"); Assert.IsFalse(g.Throw(0f, 1f, 0f, 1f));
            }
        }

        [Test]
        public void Top_nisani_her_harekette_gecerli()
        {
            foreach (var dx in new[] { -3f, -0.2f, 0f, 0.2f, 3f, float.NaN })
            foreach (var dy in new[] { -2f, 0.1f, 0.3f, 2f, float.NaN })
            {
                HoopGame.Aim(dx, dy, out var s, out var h);
                Assert.That(s, Is.InRange(-1.25f, 1.25f)); Assert.That(h, Is.InRange(0.1f, 2.6f));
            }
        }

        [Test]
        public void Baloncukta_yalniz_aranan_sayilir_aranan_her_zaman_gelir()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var g = new BubbleHunt(seed); var air = new System.Collections.Generic.List<int>(); var n = 0;
                while (!g.Done)
                {
                    Assert.Less(++n, 60, "oyun tıkandı");
                    air.Add(g.Next(air));
                    Assert.IsTrue(air.Any(g.Wants), "havada aranan bir baloncuk olmalı");
                    var wrong = air.FindIndex(k => !g.Wants(k)); var freed = g.Freed;
                    if (wrong >= 0) { Assert.AreEqual(-1, g.Tap(air[wrong])); Assert.AreEqual(freed, g.Freed); Assert.Greater(g.Slips, 0); }
                    var i = air.FindIndex(g.Wants); var kind = air[i]; air.RemoveAt(i);
                    Assert.GreaterOrEqual(g.Tap(kind), 0); Assert.AreEqual(0, g.Slips);
                }
                Assert.AreEqual(3 + 4 + 4, g.Freed); Assert.AreEqual(-1, g.Tap(0));
            }
        }

        [Test]
        public void Baloncukta_son_tur_sirayla_aranir()
        {
            var g = new BubbleHunt(7);
            while (!g.Ordered) g.Tap(g.Wish[Enumerable.Range(0, g.Wish.Count).First(i => !g.Got(i))]);
            Assert.AreEqual(g.Wish[0], g.Wish[2]); Assert.AreNotEqual(g.Wish[0], g.Wish[1]);
            Assert.AreEqual(-1, g.Tap(g.Wish[1]), "önce birinci"); Assert.AreEqual(0, g.Tap(g.Wish[0])); Assert.AreEqual(-1, g.Tap(g.Wish[0])); Assert.AreEqual(1, g.Tap(g.Wish[1]));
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
                    if (h.Kind == HideRound.Clue.Prints) { Assert.AreNotEqual(h.Spot, h.Decoy); Assert.That(h.Decoy, Is.InRange(0, h.Spots - 1)); } else Assert.AreEqual(-1, h.Decoy);
                    var wrong = Enumerable.Range(0, h.Spots).Where(i => i != h.Spot).ToArray();
                    h.Look(wrong[0]); h.Look(wrong[0]); Assert.IsFalse(h.Hint, "aynı yer iki kez sayılmaz");
                    h.Look(wrong[1]); Assert.IsTrue(h.Hint);
                    Assert.IsTrue(h.Look(h.Spot));
                }
                Assert.IsFalse(h.Look(0));
            }
        }

        [Test]
        public void Saklambac_uc_tur_uc_beceri_sepetler_gercekten_karisir()
        {
            for (var seed = 0; seed < 300; seed++)
            {
                var h = new HideRound(seed);
                Assert.AreEqual(HideRound.Clue.Rustle, h.Kind); Assert.AreEqual(0, h.Swaps.Count); h.Look(h.Spot);
                Assert.AreEqual(HideRound.Clue.Prints, h.Kind); h.Look(h.Spot);
                Assert.AreEqual(HideRound.Clue.Shuffle, h.Kind); Assert.AreEqual(3, h.Spots); Assert.AreEqual(5, h.Swaps.Count);
                Assert.GreaterOrEqual(h.Swaps.Count(s => s.A == h.Spot || s.B == h.Spot), 2, "Okti'nin sepeti en az iki kez oynar");
                for (var i = 0; i < h.Swaps.Count; i++)
                {
                    Assert.AreNotEqual(h.Swaps[i].A, h.Swaps[i].B);
                    if (i > 0) Assert.AreNotEqual(3 - h.Swaps[i].A - h.Swaps[i].B, 3 - h.Swaps[i - 1].A - h.Swaps[i - 1].B, "aynı çift üst üste gelmez");
                }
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
