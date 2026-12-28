using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    /// <summary>Yarıda hata veren sahne adayı kilitlemez (28 Aralık 2026).</summary>
    public class GuardedTests
    {
        private static IEnumerator Scene(List<string> log, bool broken)
        {
            log.Add("aç"); yield return null; yield return Inner(log, broken); log.Add("kapat");
        }

        private static IEnumerator Inner(List<string> log, bool broken)
        {
            log.Add("iç"); yield return "bekle"; if (broken) throw new InvalidOperationException("sahne"); log.Add("iç bitti");
        }

        private static List<object> Drain(IEnumerator e) { var l = new List<object>(); while (e.MoveNext()) l.Add(e.Current); return l; }

        [Test]
        public void Saglam_sahne_sonuna_kadar_oynar_ve_beklemeler_disari_cikar()
        {
            var log = new List<string>(); var failed = false;
            var waits = Drain(Guarded.Run(Scene(log, false), _ => failed = true));
            Assert.That(log, Is.EqualTo(new[] { "aç", "iç", "iç bitti", "kapat" })); Assert.That(waits, Is.EqualTo(new object[] { null, "bekle" })); Assert.That(failed, Is.False);
        }

        [Test]
        public void Ic_sahnedeki_hata_sahneyi_bitirir_ve_bir_kez_haber_verir()
        {
            var log = new List<string>(); var fails = new List<Exception>();
            Assert.DoesNotThrow(() => Drain(Guarded.Run(Scene(log, true), fails.Add)));
            Assert.That(fails.Count, Is.EqualTo(1)); Assert.That(fails[0].Message, Is.EqualTo("sahne")); Assert.That(log, Is.EqualTo(new[] { "aç", "iç" }));
            Assert.DoesNotThrow(() => Drain(Guarded.Run(null, fails.Add)));
        }

        [Test]
        public void Uzakta_duran_film_esyasi_adali_oyuncuda_da_sorulabilir()
        {
            Assert.That(new FilmPart { Id = "okti" }.Far, Is.False); Assert.That(new FilmPart { Id = "k", Kind = "rock" }.Far, Is.False);
            foreach (var k in new[] { "boat", "skiff", "skiff2", "skiff3", "tower", "mark" }) Assert.That(new FilmPart { Id = "x", Kind = k }.Far, Is.True, k);
            var book = FilmBook.Parse(TestData.ReadText("film.txt")); Assert.That(book.Scenes.Values.SelectMany(s => s.Cast).Count(c => c.Far), Is.GreaterThan(3));
        }
    }
}
