using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Profile;
using Pofi.Logic.Reef;

namespace Pofi.Tests
{
    /// <summary>Mercan Koyu: her dalış bitirilebilir, bahçe yalnız bütün çöpü toplanınca canlanır, kaya geçirmez.</summary>
    public class ReefDiveTests
    {
        private static readonly AgeBand[] Bands = { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C };

        [Test]
        public void Every_dive_can_be_finished_in_a_few_minutes()
        {
            foreach (var band in Bands)
                for (var dive = 1; dive <= 9; dive++)
                    for (var seed = 0; seed < 25; seed++)
                    {
                        var d = new ReefDive(band, dive, seed * 31 + dive); var log = new List<ReefEvent>();
                        for (var i = 0; i < 30 * 150 && !d.Done; i++)
                        {
                            var p = d.Bot(); d.Step(1f / 30f, p.X, p.Z, log);
                            foreach (var r in d.Rocks) Assert.That(ReefDive.Dist(d.X, d.Z, r.X, r.Z), Is.GreaterThan(r.R));
                        }
                        Assert.That(d.Done, Is.True, $"{band} dalış {dive} tohum {seed}: {d.LitterCount}/{d.Litters.Count}");
                        Assert.That(log.Count(e => e == ReefEvent.GardenAlive), Is.EqualTo(d.Gardens.Count));
                        Assert.That(log.Count(e => e == ReefEvent.AllDone), Is.EqualTo(1));
                        Assert.That(d.SuggestedXp, Is.InRange(5, 40));
                    }
        }

        [Test]
        public void Everything_is_inside_the_bay_and_reachable()
        {
            for (var seed = 0; seed < 80; seed++)
            {
                var d = new ReefDive(AgeBand.C, 7, seed);
                foreach (var l in d.Litters) { Assert.That(l.X, Is.InRange(-ReefDive.HalfW, ReefDive.HalfW)); Assert.That(l.Z, Is.InRange(0f, d.Config.Length)); }
                foreach (var s in d.Shells) Assert.That(d.Rocks.All(r => ReefDive.Dist(s.X, s.Z, r.X, r.Z) > r.R + ReefDive.BodyR - ReefDive.Reach), Is.True);
                foreach (var j in d.Jets) Assert.That(d.Rocks.All(r => ReefDive.Dist(j.X, j.Z, r.X, r.Z) > r.R + ReefDive.BodyR - Bubbles.R + 0.3f), Is.True, "seed " + seed);   // hızlandırıcı kayanın içinde kalmaz
                Assert.That(d.Gardens.Zip(d.Gardens.Skip(1), (a, b) => b.Z - a.Z).All(g => g > 5f), Is.True);
            }
        }

        [Test]
        public void Garden_comes_alive_only_when_clean_and_drifts_to_stop()
        {
            var d = new ReefDive(AgeBand.A, 1, 3, new[] { 4, 2, 6 });
            Assert.That(d.Gardens.Select(g => g.Friend), Is.EqualTo(new[] { 4, 2, 6 }));
            while (d.LitterCount == 0) { var p = d.Bot(); d.Step(0.03f, p.X, p.Z); }
            Assert.That(d.Alive, Is.EqualTo(0));
            for (var i = 0; i < 200; i++) d.Step(0.03f, null, null);
            Assert.That(System.Math.Abs(d.VX) + System.Math.Abs(d.VZ), Is.LessThan(0.05f));
            Assert.That(d.Stars, Is.EqualTo(1));
        }
    }
}
