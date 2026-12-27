using System;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.MiniGames;
using Pofi.Logic.Profile;

namespace Pofi.Tests.Logic
{
    public class ExpeditionTests
    {
        [Test]
        public void Festival_gunde_bir_final_bir_kez()
        {
            var s = new Pofi.Logic.Island.EventState();
            Assert.IsTrue(Pofi.Logic.Island.IslandEvents.ClaimFestival(s, 100));
            Assert.IsFalse(Pofi.Logic.Island.IslandEvents.ClaimFestival(s, 100));
            Assert.IsTrue(Pofi.Logic.Island.IslandEvents.ClaimFestival(s, 101));
            Assert.IsTrue(Pofi.Logic.Island.IslandEvents.ClaimFinal(s));
            Assert.IsFalse(Pofi.Logic.Island.IslandEvents.ClaimFinal(s));
        }
    }
}
