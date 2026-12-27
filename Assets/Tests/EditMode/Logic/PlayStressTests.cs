using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Economy;
using Pofi.Logic.Island;
using Pofi.Logic.Meta;
using Pofi.Logic.Pet;
using Pofi.Logic.Progression;
using Pofi.Logic.Shop;
using Pofi.Logic.State;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Zorlama (Oyun 63 hata listesi, 26 Aralık 2026): 120 oyuncu, 25'er gün, rastgele sırada besle, yıka, al, oyna, topla, tekne, ateş; gün
    /// ortasında kapat-aç, gece yarısı, saat geri alma. Her adımda aynı kurallar tutmalı: para eksiye düşmez, oynanmamış görev bitmiş sayılmaz,
    /// ödül iki kez alınmaz, kayıt aynen geri gelir.
    /// </summary>
    public class PlayStressTests
    {
        private static readonly DateTime Start = new DateTime(2026, 12, 20, 6, 0, 0, DateTimeKind.Utc);

        private static int Have(GameState s, Pofi.Logic.Data.ItemDef i) => i.IsConsumable ? s.Inventory.CountOf(i.Id) : s.Inventory.Owns(i.Id) ? 1 : 0;

        [Test]
        public void Rastgele_oynayan_oyuncuda_kurallar_hic_bozulmaz()
        {
            var data = TestData.Load(); var levels = new LevelTable(data.Levels);
            var book = data.Story;
            var counters = data.DailyQuests.Select(q => q.Counter).Concat(new[] { "pet_fed", "pet_washed", "home_tidied", "gathered" }).Distinct().ToArray();
            var nodes = Gathering.Place(TestData.Terrain());
            int claimed = 0, bought = 0, voyages = 0, stoked = 0, reopened = 0;
            for (var player = 0; player < 120; player++)
            {
                var rng = new Random(9000 + player);
                var now = Start.AddMinutes(rng.Next(1440));
                var s = GameState.NewFor("zor_" + player, now); s.PetId = new[] { "pet_13", "pet_14", "pet_15", "pet_16", "pet_17" }[player % 5];
                Progress.Grant(s, levels, Pofi.Logic.Profile.AgeBand.B, rng.Next(0, 4000), XpSource.MiniGame, now.AddHours(3));
                var earned = 0; var spent = 0; var tx = 0;
                var today = new Dictionary<string, int>(); var day = -1; var done = new HashSet<string>();
                for (var step = 0; step < 260; step++)
                {
                    now = now.AddMinutes(rng.Next(100) < 8 ? rng.Next(300, 1500) : rng.Next(1, 25));
                    if (rng.Next(200) == 0) now = now.AddHours(-rng.Next(1, 30));   // telefonun saati geri alındı
                    var local = now.AddHours(3);
                    var d = XpSystem.DayNumber(local); if (d != day) { day = d; today.Clear(); done.Clear(); }
                    s.Stats.Tick(now, StatDecayConfig.Default);
                    Activity.EnsureQuests(s, data, levels, local);
                    var pet = data.Pet(s.PetId); var level = levels.Level(s.Xp);
                    void Count(string c) { today.TryGetValue(c, out var n); today[c] = n + 1; Activity.Record(s, data, levels, c, 1, local); }
                    switch (rng.Next(9))
                    {
                        case 0: { var food = s.Inventory.Counts.Keys.Select(data.Item).FirstOrDefault(i => i != null && i.Category == Pofi.Logic.Data.ItemCategory.Food); if (food != null && PetCare.Feed(s.Stats, s.Inventory, food, local) == CareResult.Ok) Count("pet_fed"); break; }
                        case 1: { var soap = s.Inventory.Counts.Keys.Select(data.Item).FirstOrDefault(i => i != null && i.Category == Pofi.Logic.Data.ItemCategory.Cleaning); if (soap != null && PetCare.Wash(s.Stats, s.Inventory, soap, local) == CareResult.Ok) Count("pet_washed"); break; }
                        case 2:
                        {
                            var item = data.Items[rng.Next(data.Items.Count)]; var qty = rng.Next(-1, 12); if (!item.IsConsumable && qty > 0) Assert.AreEqual(item.Price, ShopRules.View(item, level, s.Wallet, s.Inventory, pet, qty).Total, "kalıcı eşyanın fiyatı bir tanedir"); var before = s.Wallet.Available; var had = Have(s, item);
                            var r = ShopRules.Buy(item, qty, level, s.Wallet, s.Inventory, pet, "tx" + player + "_" + tx++, now, out var sp);
                            if (r == BuyCheck.Ok) { bought++; spent += sp.Amount; if (!item.IsConsumable) qty = 1; Assert.AreEqual(before - item.Price * qty, s.Wallet.Available, "ödenen, gösterilen toplamdır"); Assert.AreEqual(item.IsConsumable ? had + qty : 1, Have(s, item)); Assert.Greater(qty, 0); }
                            else { Assert.AreEqual(before, s.Wallet.Available, "alınmayan ödenmez"); Assert.AreEqual(had, Have(s, item)); }
                            break;
                        }
                        case 3: { var add = rng.Next(0, 40); earned += add; s.Wallet.ApplyServerSnapshot(s.Wallet.ServerCoins + add, null); break; }
                        case 4: Count(counters[rng.Next(counters.Length)]); break;
                        case 5: { var n = nodes[rng.Next(nodes.Count)]; if (Gathering.Available(s.Gather, n.Index, now) && Gathering.Harvest(s.Gather, n, now) > 0) Count("gathered"); break; }
                        case 6: { if (CampfireRules.Stoke(s.Campfire, s.Gather, d, now)) stoked++; Assert.LessOrEqual(CampfireRules.TodayCount(s.Campfire, d), CampfireRules.MaxPerDay); break; }
                        case 7:
                        {
                            var place = book.Places[rng.Next(book.Places.Count)];
                            if (Voyage.Away(s.Story.Voyage)) { var c = Voyage.Collect(book, s.Story.Voyage, now); if (c != null) { voyages++; Assert.IsFalse(Voyage.Away(s.Story.Voyage), "bulunan alınınca tekne boşta"); Assert.IsNull(Voyage.Collect(book, s.Story.Voyage, now), "aynı yolculuk iki kez toplanmaz"); } }
                            else Voyage.Send(book, s.Story.Voyage, place.Id, level, now, rng.Next());
                            break;
                        }
                        default:   // kapat-aç
                        {
                            var a = SaveCodec.Serialize(s, now); s = SaveCodec.Deserialize(a); reopened++;
                            Assert.AreEqual(a, SaveCodec.Serialize(s, now), "kayıt aynen geri gelir");
                            break;
                        }
                    }
                    foreach (var q in DailyQuests.Ready(s.DailyQuests, data, s.Counters).ToList())
                    {
                        today.TryGetValue(q.Counter, out var real);
                        Assert.GreaterOrEqual(real, q.Target, $"oyuncu {player} adım {step}: '{q.Id}' bugün yapılmadan bitmiş sayıldı");
                        if (rng.Next(3) != 0) continue;
                        Assert.IsTrue(done.Add(q.Id), "ödül aynı gün iki kez alınmaz");
                        Assert.AreEqual(1, Activity.ClaimQuest(s, data, levels, q.Id).QuestsDone.Count); claimed++;
                        Assert.AreEqual(0, Activity.ClaimQuest(s, data, levels, q.Id).QuestsDone.Count);
                    }
                    Assert.AreEqual(Math.Max(0, earned - spent), s.Wallet.Available); Assert.GreaterOrEqual(earned, spent, "para eksiye düşmez");
                    Assert.IsTrue(s.Inventory.Counts.Values.All(n => n >= 0)); foreach (StatKind k in Enum.GetValues(typeof(StatKind))) Assert.That(s.Stats[k], Is.InRange(0f, 100f));
                }
            }
            Assert.Greater(claimed, 100); Assert.Greater(bought, 100); Assert.Greater(voyages, 50); Assert.Greater(stoked, 20); Assert.Greater(reopened, 1000);
        }

        /// <summary>Yazılırken kesilen ya da bozulan kayıt oyunu düşürmez: ya açılır ya "okunamadı" (null) döner.</summary>
        [Test]
        public void Bozuk_kayit_oyunu_dusurmez()
        {
            var data = TestData.Load(); var s = GameState.NewFor("zor", Start); s.PetId = "pet_15"; s.PetName = "Seki"; s.Wallet.ServerCoins = 50; s.Inventory.Add(data.Item("food_apple"), 4);
            Activity.Record(s, data, new LevelTable(data.Levels), "pet_fed", 1, Start.AddHours(3));
            var good = SaveCodec.Serialize(s, Start); var rng = new Random(63); int opened = 0, refused = 0;
            for (var i = 0; i < 4000; i++)
            {
                var c = good.ToCharArray(); var text = i % 2 == 0 ? good.Substring(0, rng.Next(good.Length)) : null;
                if (text == null) { for (var k = rng.Next(1, 4); k > 0; k--) c[rng.Next(c.Length)] = "0159-.,:{}[]\"xnt "[rng.Next(17)]; text = new string(c); }
                GameState back = null; Assert.DoesNotThrow(() => back = SaveCodec.Deserialize(text), text);
                if (back == null) refused++; else opened++;
            }
            Assert.Greater(refused, 1000); Assert.Greater(opened, 100);
        }

        [Test]
        public void Arkadasi_secilmis_oyuncunun_kaydinda_eski_deger_kalmaz()
        {
            var s = GameState.NewFor("zor", Start); s = SaveCodec.Deserialize(SaveCodec.Serialize(s, Start)); s.PetId = "pet_15"; s.PetName = "Seki";
            var text = SaveCodec.Serialize(s, Start); Assert.IsFalse(text.Contains("HasPet"), "hesaplanan alan kayda yazılmaz"); Assert.IsTrue(SaveCodec.Deserialize(text).HasPet);
            var old = SaveCodec.Deserialize(text.Replace("\"PetId\"", "\"HasPet\":false,\"PetId\"")); Assert.IsTrue(old.HasPet); Assert.IsFalse(SaveCodec.Serialize(old, Start).Contains("HasPet"), "eski kayıttaki kopya temizlenir");
        }
    }
}
