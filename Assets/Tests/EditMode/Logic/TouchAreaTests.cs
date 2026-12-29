using System.Collections.Generic;
using NUnit.Framework;
using Pofi.Logic.App;
using Box = Pofi.Logic.App.TouchArea.Box;

namespace Pofi.Logic.Tests
{
    public class TouchAreaTests
    {
        private static readonly List<Box> None = new List<Box>();

        [Test]
        public void Kucuk_dugme_parmak_boyuna_genisler_buyuk_dugme_degismez()
        {
            Assert.AreEqual((36f, 41f, 36f, 41f), TouchArea.Pad(new Box(0, 0, 60, 50), None, 132f));
            Assert.AreEqual((0f, 0f, 0f, 0f), TouchArea.Pad(new Box(0, 0, 200, 140), None, 132f));
            Assert.AreEqual((0f, 36f, 0f, 36f), TouchArea.Pad(new Box(0, 0, 200, 60), None, 132f), "yalnız kısa kenar");
        }

        [Test]
        public void Pay_komsuyla_ortada_bulusur()
        {
            Box me = new Box(0, 0, 160, 60), up = new Box(0, 80, 160, 160);
            var a = TouchArea.Pad(me, new[] { up }, 132f); Assert.AreEqual(10f, a.T); Assert.AreEqual(36f, a.B);
            var b = TouchArea.Pad(up, new[] { me }, 132f); Assert.AreEqual(10f, b.B); Assert.AreEqual(26f, b.T);
        }

        [Test]
        public void Icinde_durdugu_satir_payi_kesmez()
        {
            Assert.AreEqual((36f, 36f, 36f, 36f), TouchArea.Pad(new Box(100, 100, 160, 160), new[] { new Box(0, 90, 400, 170), new Box(-50, -50, 900, 900) }, 132f));
        }

        [Test]
        public void Rastgele_dizilen_dugmelerin_alanlari_hic_ustuste_binmez()
        {
            var rnd = new System.Random(5);
            for (var tur = 0; tur < 400; tur++)
            {
                var all = new List<Box>();
                for (var i = 0; i < 12; i++)
                {
                    float x = rnd.Next(0, 900), y = rnd.Next(0, 500), w = rnd.Next(20, 220), h = rnd.Next(20, 160); var n = new Box(x, y, x + w, y + h);
                    if (all.TrueForAll(o => o.X1 < n.X0 || o.X0 > n.X1 || o.Y1 < n.Y0 || o.Y0 > n.Y1)) all.Add(n);
                }
                var big = new List<Box>();
                for (var i = 0; i < all.Count; i++) { var o = new List<Box>(all); o.RemoveAt(i); var p = TouchArea.Pad(all[i], o, 132f); var a = all[i]; big.Add(new Box(a.X0 - p.L, a.Y0 - p.B, a.X1 + p.R, a.Y1 + p.T)); }
                for (var i = 0; i < big.Count; i++)
                    for (var j = 0; j < all.Count; j++)
                        if (i != j) Assert.IsFalse(big[i].X0 < all[j].X1 - 0.01f && big[i].X1 > all[j].X0 + 0.01f && big[i].Y0 < all[j].Y1 - 0.01f && big[i].Y1 > all[j].Y0 + 0.01f, "pay komşu düğmenin üstüne çıkmaz");
            }
        }
    }
}
