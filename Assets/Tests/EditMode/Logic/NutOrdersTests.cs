using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Places;
using Pofi.Logic.Profile;

namespace Pofi.Tests
{
    public class NutOrdersTests
    {
        private static (NutOrders G, List<NutEvent> Ev, float Sec) Play(AgeBand band, int seed, float speed)
        {
            var g = new NutOrders(band, seed); var ev = new List<NutEvent>(); var x = 0f; var t = 0f;
            while (!g.Done && t < 400f) { var to = g.Bot(x); var d = to - x; var m = speed * 0.02f; x += d > m ? m : d < -m ? -m : d; g.Step(0.02f, x, ev); t += 0.02f; }
            return (g, ev, t);
        }

        [TestCase(AgeBand.K)] [TestCase(AgeBand.A)] [TestCase(AgeBand.B)] [TestCase(AgeBand.C)]
        public void Every_age_can_finish_the_three_orders(AgeBand band)
        {
            for (var seed = 0; seed < 25; seed++)
            {
                var (g, ev, sec) = Play(band, seed, 5f); Assert.IsTrue(g.Done, band + " " + seed); Assert.Less(sec, 130f); Assert.AreEqual(3, ev.Count(e => e.Kind == NutEventKind.OrderDone)); Assert.AreEqual(1, ev.Count(e => e.Kind == NutEventKind.Shower)); Assert.GreaterOrEqual(g.Coconuts, 2);
            }
        }

        [Test] public void Standing_still_never_loses_and_wrong_fruit_only_bounces()
        {
            var g = new NutOrders(AgeBand.B, 4); var ev = new List<NutEvent>(); for (var i = 0; i < 3000; i++) g.Step(0.02f, g.PalmX(1), ev);
            Assert.IsFalse(g.Done); Assert.AreEqual(0, g.Order); Assert.IsTrue(ev.Any(e => e.Kind == NutEventKind.Bounced)); Assert.IsTrue(ev.Any(e => e.Kind == NutEventKind.Missed)); Assert.IsTrue(g.Left.Values.All(v => v >= 0));
        }

        [Test] public void A_tree_always_rustles_before_it_drops()
        {
            var (_, ev, _) = Play(AgeBand.C, 9, 5f); foreach (var d in ev.Where(e => e.Kind == NutEventKind.Drop)) Assert.IsTrue(ev.TakeWhile(e => !(e.Kind == NutEventKind.Drop && e.Item == d.Item)).Any(e => e.Kind == NutEventKind.Shake && e.Item == d.Item));
        }
    }
}
