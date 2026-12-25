using System;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Core;

namespace Pofi.Tests.Logic
{
    public class MemoryPolicyTests
    {
        [Test]
        public void Ada_ev_ve_yazi_ekranlari_hafif_oyun_ve_dukkan_agir()
        {
            foreach (var p in new[] { AppPage.Home, AppPage.Map, AppPage.Tasks, AppPage.Mail, AppPage.Settings }) Assert.IsFalse(MemoryPolicy.Heavy(p), p.ToString());
            foreach (var p in new[] { AppPage.MiniGame, AppPage.Shop, AppPage.Wardrobe, AppPage.Garden, AppPage.Decorate }) Assert.IsTrue(MemoryPolicy.Heavy(p), p.ToString());
        }

        [Test]
        public void Hafif_ekrandan_cikinca_birakilmaz_uyari_gelince_birakilir()
        {
            Assert.IsFalse(MemoryPolicy.ShouldSweep(false, 9999f, 3900, false));
            Assert.IsTrue(MemoryPolicy.ShouldSweep(false, 9999f, 3900, true));
            Assert.IsTrue(MemoryPolicy.ShouldSweep(false, 9999f, 12000, true));
        }

        [Test]
        public void Kucuk_telefonda_daha_sik_art_arda_degil()
        {
            Assert.IsFalse(MemoryPolicy.ShouldSweep(true, 30f, 3900, false));
            Assert.IsTrue(MemoryPolicy.ShouldSweep(true, 61f, 3900, false));
            Assert.IsFalse(MemoryPolicy.ShouldSweep(true, 61f, 8000, false));
            Assert.IsTrue(MemoryPolicy.ShouldSweep(true, 181f, 8000, false));
            Assert.IsFalse(MemoryPolicy.ShouldSweep(true, 61f, 0, false), "bellek boyu bilinmiyorsa büyük telefon gibi");
        }

        [Test]
        public void Uyari_yagmurunda_en_cok_bes_saniyede_bir()
        {
            var last = -9999f; var n = 0;
            for (var t = 0f; t < 60f; t += 0.1f) if (MemoryPolicy.ShouldSweep(false, t - last, 3900, true)) { n++; last = t; }
            Assert.LessOrEqual(n, 13);
            Assert.GreaterOrEqual(n, 11);
        }
    }
}
