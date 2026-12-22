using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Crystal;
using Pofi.Logic.Profile;

namespace Pofi.Tests
{
    /// <summary>Kristal Işığı: her oda çözülebilir, çözülmüş başlamaz, ipucu her zaman çözüme götürür.</summary>
    public class CrystalPathTests
    {
        private static readonly AgeBand[] Bands = { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C };

        [Test]
        public void Hints_alone_solve_every_room()
        {
            foreach (var band in Bands)
                for (var room = 1; room <= 24; room++)
                    for (var seed = 0; seed < 25; seed++)
                    {
                        var r = CrystalRoom.Create(band, room, seed * 977 + room);
                        Assert.That(r.Solved, Is.False, $"{band} oda {room} tohum {seed} çözülmüş başladı");
                        for (var i = 0; i < 20 && !r.Solved; i++)
                        {
                            var h = r.Hint();
                            Assert.That(h.HasValue, Is.True, $"{band} oda {room} tohum {seed}: ipucu bitti");
                            Assert.That(r.Turn(h.Value.X, h.Value.Z), Is.True);
                        }
                        Assert.That(r.Solved, Is.True, $"{band} oda {room} tohum {seed}");
                    }
        }

        [Test]
        public void Bounce_is_its_own_inverse_and_always_turns()
        {
            for (var d = 0; d < 4; d++)
                foreach (var s in new[] { true, false })
                {
                    var o = CrystalRoom.Bounce(d, s);
                    Assert.That(o % 2, Is.Not.EqualTo(d % 2));
                    // ışın geldiği yoldan geri dönebilir (fizik: yol tersinirdir)
                    Assert.That(CrystalRoom.Bounce((o + 2) & 3, s), Is.EqualTo((d + 2) & 3));
                }
        }

        [Test]
        public void Same_seed_same_room_and_prism_rooms_have_more_flowers()
        {
            var a = CrystalRoom.Create(AgeBand.C, 12, 5); var b = CrystalRoom.Create(AgeBand.C, 12, 5);
            Assert.That(a.Cells.Cast<Cell>().Select(c => (c.Kind, c.Slash)), Is.EqualTo(b.Cells.Cast<Cell>().Select(c => (c.Kind, c.Slash))));
            Assert.That(Enumerable.Range(0, 30).Count(s => CrystalRoom.Create(AgeBand.C, 12, s).Flowers > 1), Is.GreaterThan(20));
            Assert.That(Enumerable.Range(0, 30).All(s => CrystalRoom.Create(AgeBand.K, 30, s).Flowers == 1), Is.True);
        }

        [Test]
        public void Fixed_things_do_not_turn_and_solved_room_stays_solved()
        {
            for (var s = 0; s < 20; s++)
            {
                var r = CrystalRoom.Create(AgeBand.C, 14, s);
                for (var x = 0; x < r.W; x++)
                    for (var z = 0; z < r.H; z++)
                        if (r.Cells[x, z].Kind != CellKind.Mirror || r.Cells[x, z].Fixed) Assert.That(r.Turn(x, z), Is.False);
                while (!r.Solved) { var h = r.Hint().Value; r.Turn(h.X, h.Z); }
                Assert.That(r.CanTurn(-1, 0), Is.False);
                var any = Enumerable.Range(0, r.W * r.H).Select(i => (X: i % r.W, Z: i / r.W)).First(p => r.CanTurn(p.X, p.Z));
                Assert.That(r.Turn(any.X, any.Z), Is.False);
            }
        }

        [Test]
        public void Xp_is_bounded_and_hints_are_never_punished_below_two_stars()
        {
            Assert.That(CrystalRun.Xp(3, 0), Is.LessThanOrEqualTo(40));
            Assert.That(CrystalRun.Stars(3, 9), Is.EqualTo(2));
            Assert.That(CrystalRun.Stars(1, 0), Is.EqualTo(1));
        }
    }
}
