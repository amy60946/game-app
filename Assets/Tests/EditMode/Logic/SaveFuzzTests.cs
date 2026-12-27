using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Meta;
using Pofi.Logic.Pet;
using Pofi.Logic.Progression;
using Pofi.Logic.State;
using Pofi.Logic.Story;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Kayıt dayanıklılığı (27 Aralık 2026): dolu bir kaydın her alanı tek tek boş, yanlış türde, eksi ve dev değerle bozulur. Kayıt ya okunamaz sayılır
    /// (null: yedekten ya da sunucudan yüklenir) ya da açılır ve oyunun her gün çalışan kuralları hata vermeden yürür. Çocuk açılmayan bir oyunda kalmaz.
    /// </summary>
    public class SaveFuzzTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 27, 10, 0, 0, DateTimeKind.Utc);

        private static GameState Rich()
        {
            var d = TestData.Load(); var s = GameState.NewFor("c", Now.AddDays(-3)); s.PetId = "pet_15"; s.PetName = "Seki"; s.Xp.TotalXp = 4000; s.Friends.Met.Add("pet_15");
            foreach (var i in d.Items) s.Inventory.Add(i, 2); foreach (var i in d.Items.Where(x => x.IsWearable).Take(4)) s.Inventory.Equipped[i.Slot] = i.Id;
            s.Home.Add(new Placement { ItemId = d.Items.First(i => i.IsPlaceable).Id, X = 1, Y = 1 });
            s.Tasks.Tasks.Add(new ChildTask { TaskId = "a", Date = "2026-12-27", Title = "a", RewardCoins = 5, Difficulty = "easy", Skill = "strength" }); s.Tasks.Mark("a|2026-12-27", ChildTaskStatus.ChildDone, Now, Now);
            s.Collection.Add(d.Collection[0].Id); s.Badges.Add(d.Badges[0].Id); s.SeenTips.Add("x"); s.Counters.Totals["pet_fed"] = 3; s.Garden.EnsurePlots(9);
            s.Story.Requests.Add(new OpenRequest { Id = d.Story.Requests[0].Id, Day = 3 });
            return s;
        }

        private static void Play(GameState s)
        {
            var d = TestData.Load(); var levels = new LevelTable(d.Levels); var level = levels.Level(s.Xp);
            s.Stats ??= PetStats.New(Now); s.Stats.Tick(Now, new StatDecayConfig()); Guide.Current(s, level); FirstDay.Current(s, Now, Now); FirstDay.IsActive(s, Now, Now); DailyQuests.EnsureForToday(s.DailyQuests, d, id => true, s.ChildId, Now); DailyQuests.Ready(s.DailyQuests, d, s.Counters); DailyQuests.Claim(s.DailyQuests, d, s.Counters);
            foreach (var q in d.DailyQuests) DailyQuests.Progress(q, s.Counters); s.Garden.EnsurePlots(level); s.Garden.Rain(Now); s.Tasks.Merge(new List<ChildTask>());
            foreach (var i in d.Items) { s.Inventory.Owns(i.Id); s.Inventory.CountOf(i.Id); } s.Inventory.RefitFor(d.Pet("pet_16"), d.Item); Pofi.Logic.Home.HomeLayout.Clamp(s, true); Pofi.Logic.Home.HomeLayout.Unplaced(s, d);
            Pofi.Logic.Island.SunStoneBook.Counter(s.SunStones, s.Rewards.KnownSpendable); LevelGifts.Claim(s, d, new LevelUp { From = 1, To = 3 }); SaveCodec.Serialize(s, Now);
        }

        /// <summary>Oynanmış sağlam kayıt hiçbir zaman "boş bölümlü" sayılmaz (sayılsaydı sunucudaki yedek kilitlenirdi).</summary>
        [Test]
        public void Saglam_kayit_eksik_sayilmaz()
        {
            foreach (var s in new[] { GameState.NewFor("c", Now), Rich() })
            {
                Play(s); var back = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now)); Assert.IsTrue(back.IsComplete(), back.MendParts); Assert.IsFalse(back.Healed);
            }
        }

        /// <summary>Bölümü ya da bölümün içi boş çıkan kayıt sunucudaki sağlam yedekle tamamlanır; bu bilgi uygulama kapansa da unutulmaz ve sonradan kazanılan kaybolmaz (27 Aralık 2026 denetimi).</summary>
        [Test]
        public void Bos_cikan_bolum_yedekten_geri_gelir([Values("Inventory", "Inventory.Owned", "Collection", "Badges", "Counters.Totals", "Garden", "SeenTips", "Friends.Met")] string yol)
        {
            var backup = Rich(); var json = JObject.Parse(SaveCodec.Serialize(Rich(), Now)); var part = yol.Split('.')[0];
            if (yol.Contains(".")) json[part][yol.Split('.')[1]] = null; else json[part] = null;
            var s = SaveCodec.Deserialize(json.ToString()); Assert.AreEqual(part, s.MendParts); Assert.IsFalse(s.IsComplete());
            s = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now)); Assert.IsTrue(s.Healed, "uygulama kapanınca unutulmaz");
            s.Inventory.Owned.Add("yeni_esya"); s.SeenTips.Add("yeni");
            SaveMend.From(s, backup); Assert.IsTrue(s.IsComplete());
            Assert.IsTrue(s.Inventory.Owned.Contains("yeni_esya") && s.SeenTips.Contains("yeni"), "sonradan kazanılan durur");
            Assert.IsTrue(Rich().Inventory.Owned.All(s.Inventory.Owned.Contains) && s.SeenTips.Contains("x") && s.Collection.Count == 1 && s.Badges.Count == 1 && s.Counters.Total("pet_fed") == 3 && s.Friends.Met.Contains("pet_15"));
        }

        [Test]
        public void Dizideki_bos_oge_gostergeleri_kaydirmaz()
        {
            var j = JObject.Parse(SaveCodec.Serialize(Rich(), Now)); j["Stats"]["Values"] = JArray.Parse("[90,null,30,60]");
            CollectionAssert.AreEqual(new[] { 90f, 80f, 30f, 60f }, SaveCodec.Deserialize(j.ToString()).Stats.Values);
        }

        /// <summary>Anahtarı boş günlük satırı Defter'i durduruyordu; satır kaldırılır, günün öbür satırları kalır.</summary>
        [Test]
        public void Anahtari_bos_gunluk_satiri_acilista_kalkar()
        {
            var j = JObject.Parse(SaveCodec.Serialize(Rich(), Now)); j["Story"]["Diary"] = JArray.Parse("[{\"Day\":5,\"Lines\":[{\"Key\":null},{\"Key\":\"diary.gathered\",\"Args\":[null]}]}]");
            var d = SaveCodec.Deserialize(j.ToString()).Story.Diary; Assert.AreEqual(1, d[0].Lines.Count); Assert.AreEqual("", d[0].Lines[0].Args[0]);
        }

        /// <summary>Rozet listesi boş çıkınca hak edilmiş rozetler XP vermeden geri konur; balık sayacı koleksiyonla aynı olur.</summary>
        [Test]
        public void Bos_rozet_listesi_ikinci_kez_xp_vermez()
        {
            var d = TestData.Load(); var s = Rich(); foreach (var b in d.Badges) s.Counters.Totals[b.Counter] = 9999; s.Badges.Clear(); s.MendParts = "Badges";
            SaveMend.Settle(s, d); Assert.AreEqual(d.Badges.Count, s.Badges.Count); Assert.IsEmpty(Badges.Evaluate(d.Badges, s.Counters, s.Badges));
            var f = GameState.NewFor("c", Now); var fish = d.Collection.Where(e => e.Category == "fish").ToList(); foreach (var e in fish.Skip(1)) f.Collection.Add(e.Id);
            SaveMend.Settle(f, d); CollectionBook.Discover(f.Collection, fish[0], f.Counters); Assert.AreEqual(fish.Count, f.Counters.Total("fish_species"));
        }

        /// <summary>Çıkarılan oyunların (masa oyunları, eski 2B küçük oyunlar; 27 Aralık 2026, etiket arsiv/kapali-ozellikler-2026-12) kalıntısı olan eski kayıt aynen açılır ve o bölümler silinmez.</summary>
        [Test]
        public void Cikarilan_oyunlarin_eski_kaydi_acilir_ve_saklanir()
        {
            var old = JObject.Parse(SaveCodec.Serialize(Rich(), Now)); old["CardDifficulty"] = JObject.Parse("{\"card_domino\":{\"Level\":0.62,\"Wins\":3},\"card_tower\":null}");
            ((JArray)old["Badges"]).Add("badge_cards_10"); old["Counters"]["Totals"]["card_games_played"] = 12; old["Counters"]["Totals"]["pets_helped"] = 4; old["DailyQuests"]["Ids"] = new JArray("dq_cards_1", "dq_help_1", "dq_feed_2");
            var s = SaveCodec.Deserialize(old.ToString()); Assert.IsNotNull(s); Assert.IsTrue(s.IsComplete(), "eksik kayıt sayılmaz"); Play(s);
            var back = JObject.Parse(SaveCodec.Serialize(s, Now)); Assert.AreEqual(0.62, (double)back["CardDifficulty"]["card_domino"]["Level"], 1e-6, "ileride geri konursa ilerleme durur");
            CollectionAssert.Contains(s.Badges, "badge_cards_10"); Assert.AreEqual(12, s.Counters.Total("card_games_played"));
        }

        /// <summary>Kaydı alan bütün kural işlevleri (elle liste tutulmaz: yeni işlev kendiliğinden girer). Parametresi kayıttan, veriden ya da sıradan değerlerden bulunanlar.</summary>
        private static List<(MethodInfo M, Func<GameState, object[]> A)> Rules()
        {
            var d = TestData.Load(); var levels = new LevelTable(d.Levels); var parts = typeof(GameState).GetFields().Select(f => (f.FieldType, (Func<GameState, object>)(s => f.GetValue(s)))).Concat(typeof(GameState).GetProperties().Select(q => (q.PropertyType, (Func<GameState, object>)(s => q.GetValue(s)))))
                .Where(x => x.Item1.Namespace != null && x.Item1.Namespace.StartsWith("Pofi.Logic")).GroupBy(x => x.Item1).ToDictionary(g => g.Key, g => g.First().Item2);
            Func<GameState, object> Arg(Type t) => t == typeof(GameState) ? s => s : parts.TryGetValue(t, out var f) ? f : t == typeof(Pofi.Logic.Data.GameData) ? _ => d : t == typeof(LevelTable) ? _ => levels : t == typeof(StoryBook) ? _ => d.Story : t == typeof(int) ? _ => 9
                : t == typeof(DateTime) ? _ => Now : t == typeof(string) ? _ => "pet_fed" : t == typeof(bool) ? _ => true : t == typeof(float) ? _ => 1f : t == typeof(Func<string, bool>) ? _ => (Func<string, bool>)(x => true) : (Func<GameState, object>)null;
            var r = new List<(MethodInfo, Func<GameState, object[]>)>();
            foreach (var m in typeof(GameState).Assembly.GetTypes().Where(t => t.Namespace != null && t.Namespace.StartsWith("Pofi.Logic")).SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)))
            {
                var ps = m.GetParameters(); if (m.ContainsGenericParameters || m.IsSpecialName || ps.All(x => x.ParameterType != typeof(GameState) && !parts.ContainsKey(x.ParameterType))) continue;
                var a = ps.Select(x => Arg(x.ParameterType)).ToArray(); if (a.Any(x => x == null)) continue;
                try { m.Invoke(null, a.Select(f => f(SaveCodec.Deserialize(SaveCodec.Serialize(Rich(), Now)))).ToArray()); } catch (TargetInvocationException) { continue; }   // sağlam kayıtta da bu değerleri kabul etmeyen işlev
                r.Add((m, s => a.Select(f => f(s)).ToArray()));
            }
            return r;
        }

        [Test]
        public void Bozuk_alanli_kayit_oyunu_kilitlemez()
        {
            var good = SaveCodec.Serialize(Rich(), Now); Play(SaveCodec.Deserialize(good)); var rules = Rules(); Assert.Greater(rules.Count, 60, "kural işlevleri bulundu"); var root = JObject.Parse(good); var bad = new List<string>(); var n = 0;
            var paths = root.Descendants().Where(t => t is JValue || t is JObject || t is JArray).Select(t => t.Path).Where(p => p.Length > 0).Distinct().ToList();
            // uzun listelerde ilk iki öğe yeter
            paths = paths.Where(p => !System.Text.RegularExpressions.Regex.IsMatch(p, @"\[(?:[2-9]|\d\d+)\]")).ToList();
            foreach (var p in paths)
                foreach (var v in new JToken[] { JValue.CreateNull(), "metin", -7, 9e15, true, new JArray(), new JObject(), new JArray(JValue.CreateNull()) })
                {
                    var o = (JObject)root.DeepClone(); var t = o.SelectToken(p.Contains('\'') || p.Contains('"') ? p : p); if (t == null) continue; t.Replace(v.DeepClone()); n++;
                    GameState s;
                    try { s = SaveCodec.Deserialize(o.ToString()); } catch (Exception e) { bad.Add(p + " = " + v.ToString(Newtonsoft.Json.Formatting.None) + " okurken " + e.GetType().Name); continue; }
                    if (s == null) continue;
                    try { Play(s); } catch (Exception e) { bad.Add(p + " = " + v.ToString(Newtonsoft.Json.Formatting.None) + " oynarken " + e.GetType().Name + " " + e.StackTrace.Split('\n').FirstOrDefault(l => l.Contains("Pofi.Logic"))?.Trim().Split(" in ")[0]); continue; }
                    foreach (var (m, a) in rules) try { m.Invoke(null, a(s)); } catch (TargetInvocationException e) { bad.Add(p + " = " + v.ToString(Newtonsoft.Json.Formatting.None) + " " + m.DeclaringType.Name + "." + m.Name + " " + e.InnerException.GetType().Name); }
                }
            Assert.Greater(n, 1000); Assert.IsEmpty(bad, bad.Count + "/" + n + "\n" + string.Join("\n", bad.Take(60)));
        }
    }
}
