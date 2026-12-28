using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pofi.Logic.App;

namespace Pofi.Tests.Logic
{
    /// <summary>Öne dönüşle gelen iş ekran oturmadan çalışmaz (28 Aralık 2026: QR kodunun harfleri boş görünüyordu).</summary>
    public sealed class SettleTests
    {
        [Test]
        public void Acik_oyunda_is_hemen_calisir() { var s = new Settle(); var n = 0; s.Run(() => n++); Assert.AreEqual(1, n); Assert.DoesNotThrow(() => s.Run(null)); }

        [Test]
        public void One_donuste_ekran_oturana_kadar_bekler_sira_korunur()
        {
            var s = new Settle(); var r = new List<int>(); s.Pause(true); s.Run(() => r.Add(1)); s.Tick(5f); Assert.IsEmpty(r, "arkadayken çalışmaz");
            s.Pause(false); s.Run(() => r.Add(2)); s.Tick(60f); Assert.IsEmpty(r, "tek uzun kare yetmez");
            for (var i = 0; i < 40 && r.Count == 0; i++) s.Tick(0.016f); CollectionAssert.AreEqual(new[] { 1, 2 }, r); Assert.IsTrue(s.Ready);
        }

        [Test]
        public void Yavas_telefonda_da_birkac_kare_gecer()
        {
            var s = new Settle(); var n = 0; s.Restart(); s.Run(() => n++); for (var i = 0; i < Settle.Frames - 1; i++) s.Tick(1f); Assert.AreEqual(0, n); s.Tick(1f); Assert.AreEqual(1, n);
        }

        [Test]
        public void Beklerken_yeniden_arkaya_giderse_is_kaybolmaz()
        {
            var s = new Settle(); var n = 0; s.Pause(false); s.Run(() => n++); s.Tick(0.1f); s.Pause(true); for (var i = 0; i < 50; i++) s.Tick(0.1f); Assert.AreEqual(0, n);
            s.Pause(false); for (var i = 0; i < 50; i++) s.Tick(0.1f); Assert.AreEqual(1, n);
        }
    }
}
