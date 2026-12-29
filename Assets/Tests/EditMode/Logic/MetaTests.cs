using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Garden;
using Pofi.Logic.Meta;
using Pofi.Logic.Profile;
using Pofi.Logic.Progression;
using Pofi.Logic.Shop;

namespace Pofi.Tests.Logic
{
    public class MetaTests
    {
        private static readonly DateTime Local = new DateTime(2026, 10, 13, 16, 0, 0);
        private static readonly DateTime Utc = new DateTime(2026, 10, 13, 13, 0, 0, DateTimeKind.Utc);

        [Test]
        public void Badges_are_earned_once_when_counter_reaches_target()
        {
            var d = TestData.Load();
            var c = new Counters();
            var owned = new HashSet<string>();
            c.Add("tasks_approved", 1, Local);
            var first = Badges.Evaluate(d.Badges, c, owned);
            Assert.AreEqual("badge_first_task", first.Single().Id);
            Assert.IsEmpty(Badges.Evaluate(d.Badges, c, owned));
        }

        [Test]
        public void Kupa_sayisi_defterdeki_rozetlerle_ayni()
        {
            var d = TestData.Load(); Assert.AreEqual(1, Badges.Count(d.Badges, new HashSet<string> { "badge_cards_10", "badge_first_task" }), "kalkan rozet sayılmaz"); Assert.AreEqual(d.Badges.Count, Badges.Count(d.Badges, d.Badges.Select(b => b.Id).ToList()));
        }

        [Test]
        public void Guncellemeyle_kalkan_gorev_gunun_yerini_bos_birakmaz()
        {
            // eski sürümün o güne yazdığı görev yeni sürümde yok (27 Aralık 2026: masa oyunları kalktı): yerine yenisi gelir, sandık yine açılabilir
            var d = TestData.Load(); var day = Pofi.Logic.Economy.XpSystem.DayNumber(Local);
            var st = new DailyQuestState { Day = day, Ids = new List<string> { "dq_cards_1", "dq_help_1", "dq_feed_2" }, Claimed = new List<string> { "dq_cards_1", "dq_feed_2" } };
            DailyQuests.EnsureForToday(st, d, id => true, "child_a", Local);
            Assert.AreEqual(d.DailyQuestsPerDay, st.Ids.Count); CollectionAssert.AllItemsAreUnique(st.Ids); Assert.IsTrue(st.Ids.All(id => d.DailyQuests.Any(q => q.Id == id)));
            CollectionAssert.AreEqual(new[] { "dq_feed_2" }, st.Claimed, "alınmış görev alınmış kalır"); var ids = st.Ids.ToList();
            DailyQuests.EnsureForToday(st, d, id => true, "child_a", Local.AddHours(1)); CollectionAssert.AreEqual(ids, st.Ids, "aynı gün bir daha değişmez");
            foreach (var id in st.Ids) if (!st.Claimed.Contains(id)) st.Claimed.Add(id); Assert.IsTrue(DailyChest.Ready(st));
            var only = new DailyQuestState { Day = day, Ids = new List<string> { "dq_cards_1", "dq_feed_2" } }; DailyQuests.EnsureForToday(only, d, id => false, "child_a", Local);
            CollectionAssert.AreEqual(new[] { "dq_feed_2" }, only.Ids, "havuz boşsa kalan görev durur");
        }

        [Test]
        public void Daily_quests_are_stable_for_the_day_and_only_unlocked()
        {
            var d = TestData.Load();
            var levels = new LevelTable(d.Levels);
            var st = new DailyQuestState();
            DailyQuests.EnsureForToday(st, d, id => levels.IsUnlocked(id, 1), "child_a", Local);
            var ids = st.Ids.ToList();
            Assert.AreEqual(3, ids.Count);
            Assert.IsTrue(ids.All(id => levels.IsUnlocked(d.DailyQuests.First(q => q.Id == id).Unlock, 1)));
            DailyQuests.EnsureForToday(st, d, id => levels.IsUnlocked(id, 1), "child_a", Local.AddHours(3));
            CollectionAssert.AreEqual(ids, st.Ids, "aynı gün değişmez");

            var c = new Counters();
            var q0 = d.DailyQuests.First(q => q.Id == ids[0]);
            c.Add(q0.Counter, q0.Target, Local);
            Assert.AreEqual(q0.Id, DailyQuests.Claim(st, d, c).Single(q => q.Id == q0.Id).Id);
            Assert.IsFalse(DailyQuests.Claim(st, d, c).Any(q => q.Id == q0.Id), "ödül bir kez alınır");
        }

        [Test]
        public void Gunluk_gorev_XPsi_seviyeye_oranli_ve_sinira_sayilmaz()
        {
            var d = TestData.Load();
            var levels = new LevelTable(d.Levels);
            var q = d.DailyQuests.First(x => x.Id == "dq_feed_2");   // 15 XP
            int Need(int lv) => levels.TotalXpFor(lv + 1) - levels.TotalXpFor(lv);
            Assert.AreEqual(15, DailyQuests.XpFor(q, Need(1)), "alt seviyede verideki sayının altına inmez");
            var high = DailyQuests.XpFor(q, Need(14));
            Assert.AreEqual((int)Math.Round(Need(14) * 0.04), high, "Sv14: seviyenin %4'ü");
            Assert.Greater(high, 100);
            var xp = new Pofi.Logic.Economy.XpSystem();
            xp.Add(300, Pofi.Logic.Economy.XpSource.MiniGame, Local, 300);
            Assert.AreEqual(high, xp.Add(high, Pofi.Logic.Economy.XpSource.DailyQuest, Local, 300).Granted, "günlük görev sınıra takılmaz");
            Assert.IsTrue(d.DailyQuests.Any(x => x.Id == "dq_harvest_2" && x.Counter == "harvests" && x.Unlock == "region_garden"), "bahçe görevi (M3)");
        }

        [Test]
        public void Gunluk_sandik_uc_gorev_bitince_bir_kez_acilir_coin_vermez()
        {
            var d = TestData.Load();
            var inv = new Inventory();
            var st = new DailyQuestState { Day = 20000, Ids = new List<string> { "dq_feed_2", "dq_wash_1", "dq_play_3" } };
            Assert.IsFalse(DailyChest.Ready(st));
            st.Claimed.AddRange(new[] { "dq_feed_2", "dq_wash_1" });
            Assert.IsNull(DailyChest.Open(st, d, inv, 5, "c"), "üç görev bitmeden açılmaz");
            st.Claimed.Add("dq_play_3");
            Assert.IsTrue(DailyChest.Ready(st));
            var a = DailyChest.Roll(st, d, inv, 5, "c");
            Assert.AreEqual(a.ItemId, DailyChest.Roll(st, d, inv, 5, "c").ItemId, "aynı gün aynı sonuç");
            var p = DailyChest.Open(st, d, inv, 5, "c");
            Assert.IsNotNull(p);
            Assert.IsTrue(inv.Owns(p.ItemId), "ödül envantere girer");
            Assert.IsTrue(new[] { ChestPrize.Food, ChestPrize.Seed, ChestPrize.Surprise }.Contains(p.Kind));
            Assert.IsNull(DailyChest.Open(st, d, inv, 5, "c"), "günde bir kez");
            Assert.AreEqual(100, DailyChest.Odds.Sum(o => o.Percent), "görünür oranlar %100");
            // dağılım: çok günde üç tür de çıkar, sürpriz eşya seviyesi açık ve sahip olunmayan
            var kinds = new HashSet<string>();
            for (var day = 0; day < 400; day++)
            {
                var s2 = new DailyQuestState { Day = 20000 + day, Ids = new List<string> { "x" }, Claimed = new List<string> { "x" } };
                var r = DailyChest.Roll(s2, d, inv, 3, "c");
                kinds.Add(r.Kind);
                if (r.Kind == ChestPrize.Surprise) Assert.LessOrEqual(d.Item(r.ItemId).Level, 3);
            }
            Assert.AreEqual(3, kinds.Count);
        }

        [Test]
        public void Daily_chest_never_gives_an_item_the_server_does_not_know_yet()
        {
            var d = TestData.Load(); var was = Pofi.Logic.Shop.Shelf.Known;
            try
            {
                Pofi.Logic.Shop.Shelf.Known = new System.Collections.Generic.HashSet<string>();
                for (var day = 1; day < 400; day++) { var p = DailyChest.Roll(new DailyQuestState { Day = day }, d, new Pofi.Logic.Shop.Inventory(), 30, "c"); Assert.IsFalse(d.Item(p.ItemId).Fresh, p.ItemId); }
            }
            finally { Pofi.Logic.Shop.Shelf.Known = was; }
        }

        [Test]
        public void Garden_plant_water_grow_harvest()
        {
            var d = TestData.Load();
            var g = new GardenState();
            g.EnsurePlots(5);
            Assert.AreEqual(0, g.Plots.Count, "bahçe Sv6'da açılır");
            g.EnsurePlots(6);
            Assert.AreEqual(3, g.Plots.Count);
            var inv = new Inventory();
            var seed = d.Item("seed_carrot");
            Assert.AreEqual(GardenResult.NoSeed, g.Plant(0, seed, inv));
            inv.Add(seed);
            Assert.AreEqual(GardenResult.Ok, g.Plant(0, seed, inv));
            Assert.AreEqual(PlotState.NeedsWater, g.Plots[0].StateAt(Utc, seed));
            Assert.AreEqual(GardenResult.NotReady, g.Harvest(0, Utc.AddHours(5), d.Item, inv, out _), "sulanmadan büyümez");
            g.Water(0, Utc);
            Assert.AreEqual(GardenResult.NotReady, g.Harvest(0, Utc.AddMinutes(10), d.Item, inv, out _));
            Assert.AreEqual(GardenResult.Ok, g.Harvest(0, Utc.AddMinutes(31), d.Item, inv, out var produce));
            Assert.AreEqual("food_carrot", produce.Id);
            Assert.AreEqual(2, inv.CountOf("food_carrot"));
            Assert.AreEqual(6, GardenState.PlotCountFor(15));
        }

        [Test]
        public void Dalista_butun_baliklarla_tanisilir_ve_rozet_kazanilir()
        {
            var d = TestData.Load(); var owned = new HashSet<string>(); var c = new Counters(); Assert.IsNull(CollectionBook.NextFish(d.Collection, owned, 1), "seviyesi gelmeyen balık çıkmaz");
            var last = 0; for (var i = 0; i < 8; i++) { var f = CollectionBook.NextFish(d.Collection, owned, 15); Assert.IsNotNull(f); Assert.GreaterOrEqual(f.Level, last); last = f.Level; Assert.IsTrue(CollectionBook.Discover(owned, f, c)); }
            Assert.IsNull(CollectionBook.NextFish(d.Collection, owned, 15)); Assert.GreaterOrEqual(c.Total("fish_species"), d.Badges.First(b => b.Counter == "fish_species").Target);
        }

        /// <summary>Çocuğa gösterilen hiçbir rozet ve günlük görev kazanılamaz kalmaz: sayacını oyunun bir ekranı artırır (27 Aralık 2026: kapanan oyunların rozeti ve balıklar görünüp kazanılamıyordu).</summary>
        [Test]
        public void Her_rozetin_ve_gorevin_sayacini_bir_ekran_artirir()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(TestData.PathOfData())), "Scripts"); var code = string.Join("\n", System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories).Where(f => !f.EndsWith("DebugCommands.cs") && !f.EndsWith("QuestGo.cs") && !f.EndsWith("GameData.cs") && !f.EndsWith("IslandLife.cs") && !f.EndsWith("Guide.cs") && !f.EndsWith("DayPath.cs")).Select(System.IO.File.ReadAllText));
            var d = TestData.Load(); var special = new Dictionary<string, string> { ["level"] = "LevelTable", ["fish_species"] = "MeetFish()", ["best_streak"] = "\"best_streak\"" };
            foreach (var counter in d.Badges.Select(b => b.Counter).Concat(d.DailyQuests.Select(q => q.Counter)).Distinct())
            {
                if (special.TryGetValue(counter, out var need)) { StringAssert.Contains(need, code, counter); continue; }
                var id = counter.EndsWith("_played") ? counter.Substring(0, counter.Length - 7) : null;
                Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(code, "(RecordActivity|Record|Add|SetMax|Count)\\([^;]{0,60}\"" + counter + "\"") || id != null && code.Contains("Id => \"" + id + "\""), counter + ": sayacı hiçbir ekran artırmıyor");
            }
        }

        [Test]
        public void Collection_counts_species_once()
        {
            var d = TestData.Load();
            var owned = new HashSet<string>();
            var c = new Counters();
            var fish = d.Collection.First(e => e.Category == "fish");
            Assert.IsTrue(CollectionBook.Discover(owned, fish, c));
            Assert.IsFalse(CollectionBook.Discover(owned, fish, c));
            Assert.AreEqual(1, c.Total("fish_species"));
            Assert.AreEqual((1, 8), CollectionBook.Completion(d.Collection, owned, "fish"));
        }
    
        [Test]
        public void Every_daily_quest_has_a_go_target_or_is_on_hold()
        {
            var d = TestData.Load();
            var map = new Pofi.Logic.Island.IslandMap(TestData.ReadText("regions.json"), new LevelTable(d.Levels));
            Assert.AreEqual((QuestGo.Kind.Pet, "food"), QuestGo.For("pet_fed", map.Regions));
            Assert.AreEqual((QuestGo.Kind.Pet, "ball"), QuestGo.For("pet_played", map.Regions));
            Assert.AreEqual((QuestGo.Kind.Region, "region_home"), QuestGo.For("home_tidied", map.Regions));
            Assert.AreEqual(QuestGo.Kind.Region, QuestGo.For("coconuts_caught", map.Regions).Kind);
            Assert.AreEqual(QuestGo.Kind.Region, QuestGo.For("runner_finished", map.Regions).Kind);
            Assert.AreEqual(QuestGo.Kind.None, QuestGo.For("unknown_counter", map.Regions).Kind);
            // açık oyunların görevleri (bekleyen oyunlar hariç) bir yere götürür
            foreach (var q in d.DailyQuests)
                Assert.AreNotEqual(QuestGo.Kind.None, QuestGo.For(q.Counter, map.Regions).Kind, q.Id);
        }
    }
}
