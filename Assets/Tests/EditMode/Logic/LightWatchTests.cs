using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Beam;
using Pofi.Logic.Profile;

namespace Pofi.Tests
{
    /// <summary>Fener Nöbeti: her gece kazanılabilir, kaybetmek yok, aynı tohum aynı gece.</summary>
    public class LightWatchTests
    {
        private static readonly AgeBand[] Bands = { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C };

        private static LightWatch Play(AgeBand band, int night, int seed, List<WatchEvent> log = null)
        {
            var w = new LightWatch(band, night, seed);
            const float dt = 1f / 30f;
            for (var i = 0; i < 30 * 200 && !w.Over; i++) { var p = w.Bot(dt); w.Step(dt, p.X, p.Z, log); }
            return w;
        }

        [Test]
        public void Every_night_can_be_won_in_every_age_band()
        {
            foreach (var band in Bands)
                for (var night = 1; night <= 12; night++)
                    for (var seed = 0; seed < 12; seed++)
                    {
                        var w = Play(band, night, seed * 101 + night);
                        Assert.That(w.AllHome, Is.True, $"{band} gece {night} tohum {seed}: {w.HomeCount}/{w.Config.Boats}, {w.Time:0} sn");
                        Assert.That(w.Result().Stars, Is.GreaterThanOrEqualTo(2));
                    }
        }

        [Test]
        public void Doing_nothing_still_ends_with_a_star_and_xp()
        {
            var w = new LightWatch(AgeBand.A, 3, 5);
            for (var i = 0; i < 4000 && !w.Over; i++) w.Step(0.05f, -19f, 28f);
            Assert.That(w.Over, Is.True);
            Assert.That(w.Result().Stars, Is.EqualTo(1));
            Assert.That(w.Result().SuggestedXp, Is.InRange(5, 40));
        }

        [Test]
        public void Rocks_leave_a_passage_and_same_seed_gives_same_sea()
        {
            for (var seed = 0; seed < 60; seed++)
            {
                var cfg = WatchConfig.For(AgeBand.C, 9);
                var a = new SeaMap(cfg, seed); var b = new SeaMap(cfg, seed);
                Assert.That(a.Rocks.Select(r => (r.X, r.Z)), Is.EqualTo(b.Rocks.Select(r => (r.X, r.Z))));
                Assert.That(a.OnRock(a.FriendX, a.FriendZ, 1f), Is.False);
                foreach (var p in a.Rocks)
                    foreach (var q in a.Rocks.Where(x => x.X != p.X || x.Z != p.Z))
                        Assert.That(SeaMap.Dist(p.X, p.Z, q.X, q.Z) - p.R - q.R, Is.GreaterThan(LightWatch.BoatR * 2f));
            }
        }

        [Test]
        public void Boat_follows_the_light_and_waits_in_the_dark()
        {
            var w = new LightWatch(AgeBand.A, 1, 2);
            for (var i = 0; i < 40; i++) w.Step(0.05f, 0f, 4f);
            var b = w.Boats[0]; var z0 = b.Z;
            for (var i = 0; i < 40; i++) w.Step(0.05f, b.X > 0 ? -19f : 19f, 5f);
            Assert.That(Math.Abs(b.Z - z0), Is.LessThan(0.3f));
            for (var i = 0; i < 40; i++) w.Step(0.05f, b.X, b.Z - 3f);
            Assert.That(b.Z, Is.LessThan(z0 - 2f));
        }

        [Test]
        public void Bump_is_gentle_and_never_removes_the_boat()
        {
            for (var seed = 0; seed < 40; seed++)
            {
                var w = new LightWatch(AgeBand.B, 6, seed); var log = new List<WatchEvent>();
                var rock = w.Map.Rocks[0];
                for (var i = 0; i < 1200 && !w.Over; i++)
                {
                    var b = w.Boats.FirstOrDefault(x => x.Active);
                    if (b == null) { w.Step(0.05f, 0f, 14f, log); continue; }
                    var d = Math.Max(0.1f, SeaMap.Dist(b.X, b.Z, rock.X, rock.Z));
                    w.Step(0.05f, b.X + (rock.X - b.X) / d * 2f, b.Z + (rock.Z - b.Z) / d * 2f, log);
                }
                if (!log.Contains(WatchEvent.Bump)) continue;
                Assert.That(w.Boats.Count(x => x.Active || x.Home), Is.EqualTo(w.Boats.Count));
                return;
            }
            Assert.Fail("hiç sekme olmadı");
        }

        [Test]
        public void Nights_get_richer_but_stay_bounded()
        {
            foreach (var band in Bands)
            {
                var first = WatchConfig.For(band, 1); var late = WatchConfig.For(band, 40);
                Assert.That(late.Boats, Is.GreaterThan(first.Boats));
                Assert.That(late.Boats, Is.LessThanOrEqualTo(10));
                Assert.That(late.NightSeconds, Is.LessThanOrEqualTo(120f));
            }
            Assert.That(WatchConfig.For(AgeBand.K, 40).Fogs, Is.EqualTo(0));
        }
    }
}
