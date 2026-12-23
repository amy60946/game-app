using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Profile;
using Pofi.Logic.Island;
using Pofi.Logic.Places;

namespace Pofi.Tests
{
    public class DrumParadeTests
    {
        private static readonly AgeBand[] Bands = { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C };

        [Test]
        public void Parade_always_finishes_even_if_the_child_misses_everything()
        {
            foreach (var b in Bands)
            {
                var g = new DrumParade(b, 5); var ev = new List<DrumEvent>(); var tapped = false;
                for (var i = 0; i < 20000 && g.Part != DrumPart.Done; i++) { g.Step(0.02f, ev); if (g.Part == DrumPart.Own && !tapped && i > 9000) { g.Tap(0, ev); tapped = true; } }
                Assert.AreEqual(DrumPart.Done, g.Part, b.ToString()); Assert.IsFalse(ev.Contains(DrumEvent.Hit)); Assert.Less(g.Bpm, g.BaseBpm + 0.01f);
            }
        }

        [Test]
        public void Tempo_slows_for_a_child_who_keeps_missing_and_recovers()
        {
            var g = new DrumParade(AgeBand.A, 3); var ev = new List<DrumEvent>(); var low = g.Bpm; while (g.Part == DrumPart.First) { g.Step(0.02f, ev); low = System.Math.Min(low, g.Bpm); }
            Assert.Less(low, g.BaseBpm * 0.95f); Assert.GreaterOrEqual(low, g.BaseBpm * 0.70f);
        }

        [Test]
        public void On_time_tap_lights_the_lantern_and_a_wrong_drum_does_not()
        {
            var g = new DrumParade(AgeBand.B, 9); var ev = new List<DrumEvent>(); var n = g.Next(); while (g.Beat < n.Beat) g.Step(0.01f, ev);
            Assert.IsFalse(g.Tap((n.Lane + 1) % g.Lanes, ev)); Assert.AreEqual(DrumNoteState.Coming, n.State); Assert.IsTrue(g.Tap(n.Lane, ev)); Assert.AreEqual(DrumNoteState.Hit, n.State); Assert.AreEqual(1, g.Lit); Assert.IsFalse(g.Tap(n.Lane, ev));
        }

        [Test]
        public void Own_rhythm_is_played_back_twice_by_the_band()
        {
            var g = new DrumParade(AgeBand.A, 2); var ev = new List<DrumEvent>(); while (g.Part != DrumPart.Own) g.Step(0.02f, ev); ev.Clear();
            for (var i = 0; i < 500; i++) g.Step(0.05f, ev); Assert.AreEqual(DrumPart.Own, g.Part, "çocuk vurmadan sahne beklemeli");
            g.Tap(1, ev); for (var i = 0; i < 60; i++) g.Step(0.02f, ev); g.Tap(0, ev); var mine = g.Mine.Count; Assert.AreEqual(2, mine); foreach (var m in g.Mine) Assert.AreEqual(m.Beat * 2f, System.Math.Round(m.Beat * 2f), 0.001);
            ev.Clear(); while (g.Part != DrumPart.Done) g.Step(0.02f, ev); Assert.AreEqual(mine * 2, ev.Count(e => e == DrumEvent.Own)); Assert.AreEqual(1, ev.Count(e => e == DrumEvent.Echo));
        }

        [Test]
        public void Notes_fit_the_age_group_and_the_bot_hits_them_all()
        {
            foreach (var b in Bands)
            {
                var g = new DrumParade(b, 7); Assert.That(g.Lanes, Is.InRange(2, 4)); var ev = new List<DrumEvent>(); var total = 0; var part = DrumPart.Done;
                for (var i = 0; i < 20000 && g.Part != DrumPart.Done; i++)
                {
                    if (g.Part != part) { part = g.Part; if (part == DrumPart.First || part == DrumPart.Second) { total += g.Notes.Count; Assert.IsTrue(g.Notes.All(n => n.Lane >= 0 && n.Lane < g.Lanes)); if (b == AgeBand.K) Assert.IsTrue(g.Notes.All(n => n.Beat % 1f < 0.01f)); for (var q = 1; q < g.Notes.Count; q++) Assert.Greater(g.Notes[q].Beat, g.Notes[q - 1].Beat); } }
                    g.Bot(ev); g.Step(0.01f, ev);
                }
                Assert.AreEqual(total, g.Lit, b.ToString()); Assert.AreEqual(DrumPart.Done, g.Part);
            }
        }

        [Test]
        public void Two_drums_hit_together_are_played_back_as_two_drums()
        {
            var g = new DrumParade(AgeBand.B, 5); var ev = new List<DrumEvent>(); while (g.Part != DrumPart.Own) g.Step(0.02f, ev); ev.Clear();
            g.Tap(0, ev); g.Tap(2, ev); while (g.Part != DrumPart.Done) g.Step(0.02f, ev);
            var own = 0; foreach (var e in ev) if (e == DrumEvent.Own) own++; Assert.AreEqual(own, g.Echoes.Count); var lanes = new List<int>(); foreach (var n in g.Echoes) lanes.Add(n.Lane);
            CollectionAssert.AreEqual(new[] { 0, 2, 0, 2 }, lanes);
        }
    }
}
