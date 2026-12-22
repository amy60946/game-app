using System;
using NUnit.Framework;
using Pofi.Logic.Meta;

namespace Pofi.Tests.Logic
{
    public class DayPathTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 22, 12, 0, 0);

        [Test]
        public void Stops_fill_in_any_order_and_reset_next_day()
        {
            var c = new Counters();
            var before = DayPath.Done(c, Day);
            c.Add("pet_played", 1, Day);
            var now = DayPath.Done(c, Day);
            Assert.AreEqual(1, DayPath.Fresh(before, now));
            Assert.AreEqual(-1, DayPath.Fresh(now, DayPath.Done(c, Day)));
            foreach (var k in new[] { "pet_fed", "gathered", "resident_helped", "minigames_played" }) c.Add(k, 1, Day);
            Assert.That(DayPath.Done(c, Day), Is.All.True);
            Assert.That(DayPath.Done(c, Day.AddDays(1)), Is.All.False);
            Assert.That(DayPath.Done(null, Day), Is.All.False);
        }

        [Test]
        public void Sets_come_from_the_number_of_days_not_a_streak()
        {
            var data = TestData.Load();
            var s = new Pofi.Logic.State.GameState();
            var got = new System.Collections.Generic.List<string>();
            for (var i = 0; i < 10; i++)
            {
                var day = Day.AddDays(i * 3);      // araya boş günler girer, sayı sıfırlanmaz
                Assert.IsNull(DayPath.CloseDay(s, data, day));
                foreach (var k in new[] { "pet_fed", "pet_played", "gathered", "resident_helped", "minigames_played" }) s.Counters.Add(k, 1, day);
                var g = DayPath.CloseDay(s, data, day);
                if (g != null) { got.Add(g.Id); Assert.IsTrue(g.Premium, "satılmaz"); }
                Assert.IsNull(DayPath.CloseDay(s, data, day), "gün bir kez sayılır");
            }
            Assert.AreEqual(new[] { "set_team", "set_garden", "set_pajama", "set_diver" }, got);
            Assert.AreEqual(10, s.PathDays);
        }
    }
}
