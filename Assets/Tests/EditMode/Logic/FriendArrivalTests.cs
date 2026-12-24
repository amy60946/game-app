using System;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>Arkadaşlar onaylanan maceralarla gelir (24 Aralık 2026).</summary>
    public class FriendArrivalTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

        private static GameState New(string pet = "pet_15")
        {
            var s = GameState.NewFor("c", Now);
            if (pet != null) { PetChange.Choose(s, pet, TestData.Load()); FriendArrivals.Sync(s, TestData.Load()); }
            return s;
        }

        private static void Approve(GameState s, int n)
        {
            for (var i = 0; i < n; i++)
                Assert.IsNotNull(RealTaskRewards.Apply(s.Skills, new ChildTask { TaskId = Guid.NewGuid().ToString(), Date = "2026-12-24", Difficulty = "easy", Status = ChildTaskStatus.Approved }));
        }

        [Test]
        public void Ilk_secim_serbest_sonra_yalniz_gelenler()
        {
            var d = TestData.Load();
            var s = New(null);
            foreach (var p in d.ActivePets) Assert.IsTrue(FriendArrivals.IsOpen(s, p.Id));
            Assert.IsFalse(FriendArrivals.Sync(s, d));   // seçim yapılmadan kimse gelmez
            foreach (var first in d.ActivePets.Select(p => p.Id))
            {
                s = New(first);
                CollectionAssert.AreEqual(new[] { first }, d.ActivePets.Select(p => p.Id).Where(id => FriendArrivals.IsOpen(s, id)).ToArray());
                Assert.IsNull(FriendArrivals.ToGreet(s));
            }
        }

        [Test]
        public void Uc_on_yirmi_otuz_bes_onayli_macerada_sirayla_gelirler()
        {
            var d = TestData.Load();
            var s = New();
            CollectionAssert.AreEqual(new[] { 3, 10, 20, 35 }, new[] { "pet_13", "pet_14", "pet_16", "pet_17" }.Select(id => FriendArrivals.Left(s, d, id)).ToArray());
            var order = new[] { "pet_13", "pet_14", "pet_16", "pet_17" };
            for (var n = 1; n <= 40; n++)
            {
                Approve(s, 1);
                var due = FriendArrivals.At.Count(a => a <= n);
                Assert.AreEqual(FriendArrivals.At.Contains(n), FriendArrivals.Sync(s, d), "onay " + n);
                Assert.AreEqual(1 + due, s.Friends.Met.Count);
                Assert.AreEqual(due < 4 ? order[due] : null, FriendArrivals.Next(s, d));
                if (due < 4) Assert.AreEqual(FriendArrivals.At[due] - n, FriendArrivals.Left(s, d, order[due]));
                if (!FriendArrivals.At.Contains(n)) continue;
                Assert.AreEqual(order[due - 1], FriendArrivals.ToGreet(s));
                FriendArrivals.MarkGreeted(s, order[due - 1]);
                Assert.IsNull(FriendArrivals.ToGreet(s));
            }
        }

        [Test]
        public void Gelen_arkadas_gecisle_de_kayitla_da_kaybolmaz()
        {
            var d = TestData.Load();
            var s = New("pet_16");
            Approve(s, 3); FriendArrivals.Sync(s, d);
            Assert.AreEqual("pet_15", FriendArrivals.ToGreet(s));
            PetChange.Choose(s, "pet_15", d); FriendArrivals.Sync(s, d);
            Assert.IsTrue(FriendArrivals.IsOpen(s, "pet_16"));
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now));
            CollectionAssert.AreEqual(new[] { "pet_16", "pet_15" }, back.Friends.Met);
            Assert.AreEqual(3, FriendArrivals.Approved(back));
            Assert.AreEqual(7, FriendArrivals.Left(back, d, FriendArrivals.Next(back, d)));
        }

        [Test]
        public void Eski_kayitta_hak_edilenler_sessizce_gelir_bugunku_arkadas_kalir()
        {
            var d = TestData.Load();
            var s = GameState.NewFor("c", Now); s.PetId = "pet_17"; s.PetName = "Kömür";
            for (var i = 0; i < 12; i++) s.Skills.RewardedKeys.Add("k" + i);   // sayaçtan önceki sürüm
            Assert.IsTrue(FriendArrivals.Sync(s, d));
            CollectionAssert.AreEqual(new[] { "pet_17", "pet_15", "pet_13" }, s.Friends.Met);
            Assert.IsNull(FriendArrivals.ToGreet(s));
            Approve(s, 1);
            Assert.AreEqual(13, FriendArrivals.Approved(s));
            // ödül anahtarları 200'de budanır, sayaç sürer
            Approve(s, 250);
            Assert.AreEqual(263, FriendArrivals.Approved(s));
        }

        [Test]
        public void Ayni_macera_iki_kez_sayilmaz()
        {
            var s = New();
            var t = new ChildTask { TaskId = "a", Date = "2026-12-24", Difficulty = "easy", Status = ChildTaskStatus.Approved };
            Assert.IsNotNull(RealTaskRewards.Apply(s.Skills, t)); Assert.IsNull(RealTaskRewards.Apply(s.Skills, t));
            Assert.AreEqual(1, FriendArrivals.Approved(s));
        }

        [Test]
        public void Beceri_kaydinda_tanimadigi_alan_kaybolmaz()
        {
            var s = Newtonsoft.Json.JsonConvert.DeserializeObject<SkillState>("{\"Stars\":{\"focus\":2},\"RewardedKeys\":[],\"Approved\":7,\"Sonraki\":3}");
            Assert.AreEqual(7, s.ApprovedTotal());
            StringAssert.Contains("\"Sonraki\":3", Newtonsoft.Json.JsonConvert.SerializeObject(s));
        }

        [Test]
        public void Deneme_erisimi_hepsini_acar()
        {
            var d = TestData.Load();
            var s = New();
            FriendArrivals.OpenAll(s, d);
            Assert.IsTrue(d.ActivePets.All(p => FriendArrivals.IsOpen(s, p.Id)));
            Assert.IsNull(FriendArrivals.ToGreet(s)); Assert.IsNull(FriendArrivals.Next(s, d));
        }
    }
}
