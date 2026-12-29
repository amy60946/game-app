using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Shop;

namespace Pofi.Tests
{
    public class PearlTrayTests
    {
        [TestCase(3, 3)] [TestCase(7, 3)] [TestCase(20, 2)] [TestCase(40, 4)] [TestCase(95, 5)]
        public void Hint_reaches_the_exact_price_in_a_few_pearls(int price, int most)
        {
            var t = new PearlTray(price, 500); var n = 0; while (!t.Enough) { Assert.IsTrue(t.Add(t.Hint)); n++; } Assert.AreEqual(price, t.Total); Assert.AreEqual(0, t.Change); Assert.LessOrEqual(n, most);
        }

        [Test] public void Paying_more_gives_change_and_stops_the_tray()
        {
            var t = new PearlTray(7, 50); Assert.IsTrue(t.Add(10)); Assert.IsTrue(t.Enough); Assert.AreEqual(3, t.Change); Assert.IsFalse(t.Add(1)); Assert.IsTrue(t.Remove(10)); Assert.AreEqual(7, t.Left);
        }

        [Test] public void Tray_never_takes_more_than_the_wallet()
        {
            var t = new PearlTray(7, 8); Assert.IsFalse(t.CanAdd(10)); Assert.IsTrue(t.Add(5)); Assert.IsFalse(t.CanAdd(5)); Assert.IsTrue(t.Add(1)); Assert.IsTrue(t.Add(1)); Assert.IsTrue(t.Enough);
        }

        [Test] public void Para_ustu_hep_kucuk_kalir_ve_her_toplam_odenebilir()
        {
            for (var price = 1; price <= 200; price++)
                foreach (var pick in new System.Func<PearlTray, int>[] { x => x.Coins.Where(x.CanAdd).Max(), x => x.Coins.Where(x.CanAdd).Min(), x => x.Hint })
                {
                    var t = new PearlTray(price, price + 40); var n = 0; while (!t.Enough) { Assert.IsTrue(t.Add(pick(t)), price + ""); Assert.Less(++n, 400); }
                    Assert.LessOrEqual(t.Change, PearlTray.MaxChange, price + "");
                }
        }
    }
}
