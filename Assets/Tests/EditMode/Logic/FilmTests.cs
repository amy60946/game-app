using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    public class FilmTests
    {
        private static FilmBook Film => FilmBook.Parse(TestData.ReadText("film.txt"));

        [Test]
        public void Film_dili_hatasiz()
        {
            var errors = Film.Validate(TestData.Load().Story);
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Butun_ana_sahneler_film_gibi()
        {
            var mains = TestData.Load().Story.Scenes.Where(s => !s.Side && s.Trigger != StoryDirector.Intro).Select(s => s.Id).ToList();
            Assert.AreEqual(25, mains.Count);
            CollectionAssert.AreEquivalent(mains, Film.Scenes.Keys);
        }

        [Test]
        public void Sahneler_kisa()
        {
            foreach (var s in Film.Scenes.Values) Assert.Less(s.Lines.Sum(FilmBook.Seconds), 22f, s.Id);
        }

        [Test]
        public void Yanlis_yazim_yakalanir()
        {
            var b = FilmBook.Parse("# ch3_sheep\nyer: here back:sea\noyuncu: pus 2.9 0; tava@tava 1 1\n1: cam uzak; pus zipla; ayi hop");
            var e = b.Validate(TestData.Load().Story);
            foreach (var x in new[] { "tava", "cam uzak", "pus zipla", "ayi hop", "hareket satırı", "konuşan kiskac" }) Assert.IsTrue(e.Any(t => t.Contains(x)), x);
        }

        [Test]
        public void Satir_ve_oyuncu_okunur()
        {
            var s = FilmBook.Parse("# a\nyer: cove back:sea\noyuncu: okti 0.5 0; pus 2.9 0; tas@stone 1 -0.5 1.2 gizli\n1: cam wide\n   pus hop 0.4; wait 1.5\n2: said").For("a");
            Assert.AreEqual("cove", s.Place); Assert.AreEqual("sea", s.Back); Assert.AreEqual(0.5f, s.OktiAlong);
            Assert.AreEqual(2, s.Cast.Count); Assert.IsTrue(s.Cast[1].Hidden); Assert.AreEqual("stone", s.Cast[1].Kind); Assert.AreEqual(1.2f, s.Cast[1].Up);
            Assert.AreEqual(2, s.Lines.Count); Assert.AreEqual(3, s.Lines[0].Count); Assert.AreEqual(0.4f, s.Lines[0][1].F(0)); Assert.AreEqual(1.5f, FilmBook.Seconds(s.Lines[0]));
        }
    }
}
