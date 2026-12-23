using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Data;
using Pofi.Logic.Shop;

namespace Pofi.Tests.Logic
{
    public class OccasionTests
    {
        [Test]
        public void Every_occasion_uses_real_wearable_items_and_has_texts()
        {
            var data = TestData.Load(); var tr = TestData.ReadText("tr.json");
            foreach (var o in Occasions.All)
            {
                foreach (var id in o.Items) Assert.IsTrue(data.Item(id) != null && data.Item(id).IsWearable, o.Id + " " + id);
                foreach (var k in new[] { "", ".ask", ".yes" }) StringAssert.Contains("\"occ." + o.Id + k + "\"", tr);
            }
        }

        [Test]
        public void Only_asks_what_the_child_can_do_with_owned_items()
        {
            var data = TestData.Load(); ItemDef I(string id) => data.Item(id);
            Assert.IsNull(Occasions.Pick(new List<ItemDef>(), 5, 0)); Assert.IsNull(Occasions.Pick(new[] { I("glasses_round") }, 5, 0));
            var mine = new[] { I("raincoat"), I("hat_bucket"), I("glasses_round") }; var seen = Enumerable.Range(0, 6).Select(t => Occasions.Pick(mine, 100, t).Id).Distinct().ToList();
            CollectionAssert.AreEquivalent(new[] { "sun", "rain" }, seen);
            var rain = Occasions.All.First(o => o.Id == "rain"); Assert.AreEqual(2, Occasions.Goal(rain, mine)); Assert.AreEqual(1, Occasions.Goal(rain, new[] { I("hat_bucket"), I("hat_leaf") }));      // ikisi de kafaya: bir parça yeter
            Assert.AreEqual(1, Occasions.Worn(rain, new[] { "raincoat", "glasses_round" }));
        }
    }
}
