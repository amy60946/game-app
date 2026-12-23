using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Places;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Tests
{
    public class DiveTripTests
    {
        private static IEnumerable<DiveTrip> All() { foreach (var lake in new[] { false, true }) foreach (AgeBand b in Enum.GetValues(typeof(AgeBand))) for (var s = 1; s < 25; s++) yield return new DiveTrip(lake, b, s * 7919); }

        [Test] public void Bot_finds_everything_and_opens_the_clam()
        {
            foreach (var d in All())
            {
                var ev = new List<DiveEvent>(); for (var i = 0; i < 60 * 150 && !d.Opened; i++) { var b = d.Bot(); d.Step(1f / 60f, b.Turn, b.Climb, true, ev); }
                Assert.That(d.Opened, Is.True, $"göl {d.Lake} bulunan {d.Got} ({d.X:0.0}, {d.Y:0.0}, {d.Z:0.0})"); Assert.That(ev.Count(e => e == DiveEvent.Found), Is.EqualTo(3)); Assert.That(ev.Count(e => e == DiveEvent.All), Is.EqualTo(1));
            }
        }

        [Test] public void Swimmer_never_leaves_the_water_or_sinks_into_the_ground()
        {
            var r = new Random(3); foreach (var d in All())
            {
                var ev = new List<DiveEvent>(); float t = 0f, c = 0f; for (var i = 0; i < 60 * 40; i++)
                {
                    if (i % 50 == 0) { t = (float)r.NextDouble() * 2f - 1f; c = (float)r.NextDouble() * 2f - 1f; if (r.Next(4) == 0) d.Stroke(); } d.Step(1f / 60f, t, c, i % 300 < 260, ev);
                    Assert.That(d.Y, Is.LessThanOrEqualTo(d.Depth)); Assert.That(d.Y, Is.GreaterThan(d.Bed(d.X, d.Z) - 0.35f), $"tohum göl {d.Lake} adım {i}"); Assert.That(Math.Sqrt(d.X * d.X + d.Z * d.Z), Is.LessThan(d.R * 1.15f));
                }
            }
        }

        [Test] public void Finds_are_different_apart_and_under_water()
        {
            foreach (var d in All())
            {
                Assert.That(d.Finds.Select(f => f.Kind).Distinct().Count(), Is.EqualTo(3)); foreach (var f in d.Finds) { Assert.That(f.Y, Is.LessThan(d.Depth - 1.6f)); foreach (var g in d.Finds) if (g != f) Assert.That(Math.Abs(f.X - g.X) + Math.Abs(f.Z - g.Z), Is.GreaterThan(5f)); }
            }
        }

        [Test] public void Letting_go_glides_and_levels_out()
        {
            var d = new DiveTrip(false, AgeBand.B, 11); var ev = new List<DiveEvent>(); for (var i = 0; i < 60; i++) d.Step(1f / 60f, 0f, -1f, true, ev); for (var i = 0; i < 240; i++) d.Step(1f / 60f, 0f, 0f, false, ev); Assert.That(Math.Abs(d.Pitch), Is.LessThan(2f)); Assert.That(d.Speed, Is.LessThan(0.9f));
            d.Stroke(); d.Step(1f / 60f, 0f, 0f, false, ev); for (var i = 0; i < 20; i++) d.Step(1f / 60f, 0f, 0f, false, ev); Assert.That(d.Speed, Is.GreaterThan(1.8f));      // bir dokunuş = bir kulaç
        }
    }
}
