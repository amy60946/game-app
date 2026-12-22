using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    public class SkyTrailTests
    {
        [Test]
        public void Every_wind_has_a_trail_and_rings_hang_clear_of_the_ground()
        {
            var t = TestData.Terrain(); var rings = SkyTrail.Place(t);
            var winds = t.WindSpots(3).Count;
            Assert.That(rings.Select(r => r.Trail).Distinct().Count(), Is.EqualTo(winds));
            foreach (var g in rings.GroupBy(r => r.Trail)) Assert.That(g.Count(), Is.GreaterThanOrEqualTo(3), "yol " + g.Key);
            foreach (var r in rings)
            {
                Assert.That(r.Y - t.Height(r.X, r.Z), Is.GreaterThanOrEqualTo(SkyTrail.Clear));
                Assert.That(t.GlideOver(r.X, r.Z, r.Y), Is.True);
            }
        }

        /// <summary>Oyundaki gibi: rüzgârla yüksel, ileri it, süzül. Yalnız ileri giden çocuk da halkaların çoğundan geçer.</summary>
        [Test]
        public void Gliding_straight_ahead_passes_most_of_the_rings()
        {
            var t = TestData.Terrain(); var rings = SkyTrail.Place(t); var trail = 0;
            foreach (var s in t.WindSpots(3))
            {
                var hop = new HopMotion(); float x = s.x, z = s.z; hop.Reset(t.Height(x, z));
                const float dt = 1f / 60f; var top = t.Height(x, z) + 9f;
                for (var i = 0; i < 200 && hop.Y < top - 0.9f; i++) { hop.Lift(dt, top); hop.Tick(dt, t.Height(x, z)); }
                var hit = new HashSet<int>();
                for (var i = 0; i < 60 * 8 && hop.Air; i++)
                {
                    x += s.dx * 6.2f * dt; z += s.dz * 6.2f * dt;
                    hop.Tick(dt, t.Height(x, z), t.Landable(x, z), t.GlideClear(x, z));
                    foreach (var r in rings) if (r.Trail == trail && SkyTrail.Through(r, x, hop.Y + 0.7f, z) && hit.Add(r.Step)) hop.Waft();
                }
                Assert.That(hit.Count, Is.GreaterThanOrEqualTo(System.Math.Min(4, rings.Count(r => r.Trail == trail) - 1)), "yol " + trail);
                trail++;
            }
        }

        [Test]
        public void A_place_is_discovered_once()
        {
            var places = new List<(string, float, float, float)> { ("lake", 10f, 0f, 5f), ("camp", 40f, 0f, 5f) };
            var seen = new HashSet<string>();
            Assert.That(Discovery.At(places, seen, 0f, 0f), Is.Null);
            Assert.That(Discovery.At(places, seen, 8f, 0f), Is.EqualTo("lake"));
            seen.Add(Discovery.Prefix + "lake");
            Assert.That(Discovery.At(places, seen, 8f, 0f), Is.Null);
        }

        [Test]
        public void A_waft_lifts_a_glider_but_not_a_walker()
        {
            var hop = new HopMotion(); hop.Reset(0f);
            hop.Waft(); Assert.That(hop.Air, Is.False);
            hop.Lift(0.02f, 8f); for (var i = 0; i < 90; i++) hop.Tick(0.016f, -5f);
            var y = hop.Y; hop.Waft(); for (var i = 0; i < 20; i++) hop.Tick(0.016f, -5f);
            Assert.That(hop.Y, Is.GreaterThan(y));
        }
    }
}
