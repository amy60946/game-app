using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.State;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    public class VoyageTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);
        private static StoryBook Book => TestData.Load().Story;

        [Test]
        public void Tekne_iki_saat_sonra_yeni_hatirayla_doner_ve_tekrar_etmez()
        {
            var st = new VoyageState(); var now = Now; var got = new HashSet<string>();
            for (var i = 0; i < Book.Curios.Count; i++)
            {
                var place = Book.Places.First(p => Voyage.FoundIn(Book, st, p.Id) < Book.Curios.Count(c => c.Place == p.Id)).Id;
                Assert.IsTrue(Voyage.Send(Book, st, place, 15, now, 5 + i));
                Assert.IsFalse(Voyage.Send(Book, st, place, 15, now, 1), "yoldayken yeniden gönderilmez");
                Assert.IsNull(Voyage.Collect(Book, st, now.AddMinutes(119)));
                Assert.AreEqual(1, Voyage.MinutesLeft(st, now.AddMinutes(119)));
                now += Voyage.Length;
                var c = Voyage.Collect(Book, st, now);
                Assert.IsTrue(c.HasValue && c.Value.IsNew && got.Add(c.Value.Curio.Id), "dolap dolana kadar hep yeni");
                Assert.AreEqual(place, c.Value.Curio.Place);
            }
            Assert.IsTrue(Voyage.Send(Book, st, "reef", 15, now, 3), "dolap dolunca da gidilir");
            Assert.IsFalse(Voyage.Collect(Book, st, now.AddDays(9)).Value.IsNew, "geç gelmek bir şey kaybettirmez");
        }

        [Test]
        public void Saat_geri_alinirsa_tekne_yolda_kalmaz()
        {
            var st = new VoyageState();
            Voyage.Send(Book, st, "reef", 5, Now, 1);
            var early = Now.AddDays(-2);
            Assert.IsFalse(Voyage.Back(st, early), "saati geri almak hatırayı anında getirmez");
            Assert.AreEqual(120, Voyage.MinutesLeft(st, early));
            Assert.IsTrue(Voyage.Back(st, early.AddHours(2)), "sonsuza dek yolda da kalmaz");
        }

        [Test]
        public void Tamamlanan_yere_atistirmalik_bosa_gitmez()
        {
            var st = new VoyageState(); st.Found.AddRange(Book.Curios.Where(c => c.Place == "reef").Select(c => c.Id));
            Assert.IsTrue(Voyage.Finished(Book, st, "reef", 1));
            Assert.IsFalse(Voyage.Send(Book, st, "reef", 1, Now, 1));
            Assert.IsTrue(Voyage.Send(Book, st, "forest", 1, Now, 1));
        }

        [Test]
        public void Eski_kayit_bos_dolapla_acilir_yenisi_saklanir()
        {
            var s = GameState.NewFor("c", Now);
            Voyage.Send(TestData.Load().Story, s.Story.Voyage, "forest", 5, Now, 1);
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now));
            Assert.AreEqual("forest", back.Story.Voyage.Place);
            var o = Newtonsoft.Json.Linq.JObject.Parse(SaveCodec.Serialize(s, Now));
            foreach (var t in o.SelectTokens("$..Voyage").Concat(o.SelectTokens("$..voyage")).ToList()) t.Parent.Remove();
            var old = SaveCodec.Deserialize(o.ToString());
            Assert.IsNotNull(old.Story.Voyage); Assert.IsFalse(Voyage.Away(old.Story.Voyage)); Assert.IsEmpty(old.Story.Voyage.Found);
        }

        [Test]
        public void Dolap_tanimlari_tutarli()
        {
            Assert.AreEqual(20, Book.Curios.Select(c => c.Id).Distinct().Count());
            foreach (var p in Book.Places) Assert.AreEqual(4, Book.Curios.Count(c => c.Place == p.Id), p.Id);
            foreach (var c in Book.Curios) { Assert.IsTrue(Book.Places.Any(p => p.Id == c.Place), c.Id); Assert.LessOrEqual(c.Fact.Split(' ').Length, 16, c.Id); }
            foreach (var r in Book.Requests) if (!Residents.IsMaterial(r.Need)) Assert.IsNotNull(TestData.Load().Item(r.Need), r.Id);
        }

        [Test]
        public void Tekne_yeri_kumsalda_ve_onu_deniz()
        {
            var t = TestData.Terrain(); var home = t.Regions.First(r => r.Id == "region_home");
            var s = VoyageSpot.Find(t, home.X, home.Z);
            Assert.IsTrue(s.HasValue);
            var v = s.Value;
            Assert.IsTrue(t.Walkable(v.X, v.Z)); Assert.Less(t.Height(v.X + v.Dx * v.Out, v.Z + v.Dz * v.Out), -0.3f);
            TestContext.WriteLine($"{v} ev {home.X},{home.Z}");
        }

        [Test]
        public void Atistirmalik_en_cok_olandan()
        {
            Assert.AreEqual("food_coconut", Voyage.Snack(new Dictionary<string, int> { { "food_apple", 1 }, { "food_coconut", 3 } }));
            Assert.IsNull(Voyage.Snack(new Dictionary<string, int> { { "food_apple", 0 } }));
        }
    }
}
