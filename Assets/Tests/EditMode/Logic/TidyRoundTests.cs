using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Home;

namespace Pofi.Tests
{
    public class TidyRoundTests
    {
        [Test]
        public void Every_round_has_all_kinds_and_things_do_not_overlap()
        {
            for (var band = 0; band < 4; band++)
                for (var seed = 1; seed < 80; seed++)
                {
                    var r = new TidyRound(seed, band);
                    var (a, b, c) = TidyRound.Counts(band);
                    Assert.AreEqual(a + b + c, r.Things.Count);
                    foreach (TidyKind k in System.Enum.GetValues(typeof(TidyKind))) Assert.IsTrue(r.Things.Any(t => t.Kind == k));
                    foreach (var t in r.Things)
                    {
                        Assert.That(t.X, Is.InRange(-1.1f, 1.1f)); Assert.That(t.Z, Is.InRange(-0.15f, 1.15f));
                        Assert.IsFalse(r.Things.Any(o => o != t && System.Math.Abs(o.X - t.X) < 0.3f && System.Math.Abs(o.Z - t.Z) < 0.7f));
                    }
                    foreach (var g in r.Things.GroupBy(t => (t.Kind, t.Look))) Assert.AreEqual(1, g.Count());
                }
        }

        [Test]
        public void Wrong_place_never_counts_and_every_round_can_be_finished()
        {
            var r = new TidyRound(5, 3);
            var toy = r.Things.First(t => t.Kind == TidyKind.Toy);
            Assert.AreEqual(TidyDrop.None, r.Drop(toy, null));
            Assert.AreEqual(TidyDrop.WrongHome, r.Drop(toy, TidyKind.Cloth));
            var book = r.Things.First(t => t.Kind == TidyKind.Book);
            Assert.AreEqual(TidyDrop.WrongGap, r.Drop(book, TidyKind.Book, book.Size + 1));
            Assert.AreEqual(9, r.Left);
            foreach (var t in r.Things) Assert.AreEqual(TidyDrop.Placed, r.Drop(t, t.Kind, t.Size));
            Assert.IsTrue(r.Done);
            Assert.AreEqual(TidyDrop.None, r.Drop(toy, TidyKind.Toy));
        }

        [Test]
        public void Shelf_gaps_are_a_permutation()
        {
            for (var s = 0; s < 30; s++) CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, TidyRound.Gaps(s, 4));
        }
    }
}
