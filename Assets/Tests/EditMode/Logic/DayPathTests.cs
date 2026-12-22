using System;
using NUnit.Framework;
using Pofi.Logic.Meta;

namespace Pofi.Tests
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
    }
}
