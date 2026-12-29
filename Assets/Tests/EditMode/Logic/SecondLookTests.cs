using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Pofi.Logic.Analytics;
using Pofi.Logic.App;
using Pofi.Logic.Beam;
using Pofi.Logic.Economy;
using Pofi.Logic.Home;
using Pofi.Logic.Island;
using Pofi.Logic.Mail;
using Pofi.Logic.Pet;
using Pofi.Logic.Places;
using Pofi.Logic.Profile;
using Pofi.Logic.Rewards;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>28 Aralık 2026 incelemesinde bulunan hataların bekçileri: her biri düzeltilmeden önce yanlış sonuç veriyordu.</summary>
    public class SecondLookTests
    {
        private static readonly DateTime Utc = new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);

        // ------------------------------------------------------------ bildirim

        private sealed class PushFake : IChildPushService
        {
            public ServiceError Next = ServiceError.None; public int Calls;
            public Task<bool?> ChildPushEnabledAsync(CancellationToken ct = default) => Task.FromResult((bool?)true);
            public Task<ServiceError> RegisterPushTokenAsync(string token, CancellationToken ct = default) => Task.FromResult(ServiceError.None);
            public Task<ServiceError> UnregisterPushTokenAsync(string token, CancellationToken ct = default) { Calls++; return Task.FromResult(Next); }
        }

        [Test]
        public async Task Sunucu_geri_cevirdiyse_bildirim_anahtari_silindi_sayilmaz()
        {
            var a = new string('a', 64); var st = new ChildPushState { Allowed = true, Token = a }; ChildPush.Forget(st); var f = new PushFake();
            foreach (var e in Enum.GetValues(typeof(ServiceError)).Cast<ServiceError>().Where(e => e != ServiceError.None))
            {
                f.Next = e; Assert.IsFalse(await ChildPush.DropAsync(st, f)); Assert.AreEqual(1, st.Drop.Count, e.ToString());
            }
            st.Drop.Insert(0, "biçimi bozuk"); f.Next = ServiceError.None; var before = f.Calls;
            Assert.IsTrue(await ChildPush.DropAsync(st, f)); Assert.AreEqual(0, st.Drop.Count); Assert.AreEqual(before + 1, f.Calls, "bozuk anahtar sunucuya sorulmaz");

            for (var i = 0; i < 20; i++) { st.Token = i.ToString("x").PadLeft(64, '0'); ChildPush.Forget(st); }
            Assert.LessOrEqual(st.Drop.Count, 8); var last = st.Drop.Last(); ChildPush.Registered(st, last); Assert.AreEqual(last, st.Token); CollectionAssert.DoesNotContain(st.Drop, last, "yeniden kaydedilen anahtar silinmez");
            var no = new ChildPushState { Refused = true, Denied = true }; ChildPush.Unanswered(no); Assert.IsFalse(no.Refused || no.Denied, "çocuk az önce olur dedi");
        }

        // ------------------------------------------------------------ haberler

        private static TaskEvent New(string id, string date) => new TaskEvent { Kind = TaskEventKind.NewTask, Task = new ChildTask { TaskId = id, Date = date, Title = id } };

        [Test]
        public void Gunu_gelmemis_maceranin_haberi_verilmez()
        {
            var today = new DateTime(2026, 12, 28, 12, 0, 0);
            Assert.IsEmpty(NoticeDigest.Build(new[] { New("a", "2027-01-04") }, null, today));
            var n = NoticeDigest.Build(new[] { New("a", "2027-01-04"), New("b", "2026-12-28") }, null, today); Assert.AreEqual("notice.new_task_one", n.Single().Key);
            Assert.IsTrue(New("a", "2027-01-04").Task.IsLater(today)); Assert.IsFalse(New("a", "2026-12-28").Task.IsLater(today)); Assert.IsFalse(New("a", "2026-12-27").Task.IsLater(today));
        }

        [Test]
        public void Tas_dusumleri_toplam_olarak_tek_haber()
        {
            RewardEvent Cut(string id, int n) => new RewardEvent { Kind = RewardEventKind.Deducted, Deduction = new StoneDeduction { Id = id, Amount = n } };
            var many = NoticeDigest.Build(new TaskEvent[0], new[] { Cut("x", 2), Cut("y", 3) }).Where(q => q.Key == "notice.stones_deducted").ToList();
            Assert.AreEqual(1, many.Count); Assert.AreEqual(5, many[0].Args[0]);
        }

        // ------------------------------------------------------------ kullanım sayımı

        private sealed class Sink : ITelemetrySink
        {
            public readonly List<TelemetryEvent> Got = new List<TelemetryEvent>();
            public Task<TelemetrySend> SessionAsync(string platform, string version, CancellationToken ct = default) => Task.FromResult(TelemetrySend.Sent);
            public Task<TelemetrySend> SendAsync(IReadOnlyList<TelemetryEvent> events, string platform, string version, CancellationToken ct = default) { Got.AddRange(events); return Task.FromResult(TelemetrySend.Sent); }
        }

        [Test]
        public async Task Gece_yarisini_asan_sayim_iki_gune_ayrilir()
        {
            var now = new DateTime(2026, 12, 28, 23, 58, 0, DateTimeKind.Utc); var t = new Telemetry(() => now); var k = new Sink(); var p = new Dictionary<string, object> { ["n"] = 1 };
            t.Track("care.feed", p); t.Track("care.feed", p); now = now.AddMinutes(5); t.Track("care.feed", p); await t.FlushAsync(k, "ios", "1");
            var rows = k.Got.Where(e => e.Event == "care.feed").ToList(); Assert.AreEqual(2, rows.Select(e => e.At.Substring(0, 10)).Distinct().Count(), "her gün kendi satırında");
        }

        // ------------------------------------------------------------ cüzdan ve ödüller

        [Test]
        public void Hos_geldin_incisi_yalniz_kendi_kadar_artar()
        {
            var w = new Wallet { ServerCoins = 0 }; var c = w.Changes; Assert.AreEqual(20, w.Gift(25, 20)); Assert.AreEqual(20, w.ServerCoins, "kalan 5 sonraki eşitlemede kazanç sayılır"); Assert.Greater(w.Changes, c);
            Assert.AreEqual(5, w.Gift(25, 20)); Assert.AreEqual(0, w.Gift(25, 20), "aynı inci iki kez kutlanmaz"); Assert.AreEqual(25, w.ServerCoins);
        }

        [Test]
        public void Gonderilen_odul_istegi_hemen_bekleyen_olur()
        {
            var b = new RewardBook(); var r = new RealReward { Id = "r1", Title = "Park", Cost = 2 }; b.Sent("q1", r, 3); b.Sent("q1", r, 3); b.Sent(null, r, 1); b.Sent("q2", null, 1);
            var q = b.Requests.Single(); Assert.AreEqual(RewardStatus.Pending, q.Status); Assert.AreEqual(6, q.Cost); Assert.AreEqual(3, q.Quantity); Assert.AreEqual("Park", q.Title);
        }

        [Test]
        public void Tek_bozuk_hediye_otekileri_dusurmez_ve_tarihe_benzeyen_mesaj_degismez()
        {
            var g = GiftBook.Parse("[{\"id\":\"1\",\"item_id\":\"hat_a\",\"note\":{\"x\":1},\"from_name\":[1],\"created_at\":\"2026-12-28T10:00:00+03:00\"},{\"id\":{},\"item_id\":\"hat_b\"},5,{\"id\":\"3\",\"item_id\":\"hat_c\",\"note\":\"2026-12-31\",\"from_name\":\" Anne \"}]");
            CollectionAssert.AreEqual(new[] { "hat_a", "hat_c" }, g.Select(x => x.ItemId)); Assert.AreEqual("2026-12-31", g[1].Note); Assert.AreEqual("Anne", g[1].FromName); Assert.AreEqual(new DateTime(2026, 12, 28, 7, 0, 0), g[0].CreatedAt);
            var m = MailBox.Parse("[{\"id\":\"1\",\"sender\":\"parent\",\"kind\":\"text\",\"body\":\"2026-12-31T20:00:00\",\"created_at\":\"2026-12-28T10:00:00+03:00\"}]").Single();
            Assert.AreEqual("2026-12-31T20:00:00", m.Body); Assert.AreEqual(new DateTime(2026, 12, 28, 7, 0, 0), m.CreatedAt.ToUniversalTime());
        }

        // ------------------------------------------------------------ ev, ada, kamera

        [Test]
        public void Oda_genisleyince_arkadasin_yerindeki_esya_kenara_gecer()
        {
            var s = GameState.NewFor("child-a", Utc); for (var y = 0; y < 4; y++) for (var x = 0; x < 4; x++) if (!HomeLayout.IsPetCell(x, y, false)) s.Home.Add(new Placement { ItemId = "e" + x + y, X = x, Y = y });
            var n = s.Home.Count; Assert.IsFalse(HomeLayout.Clamp(s, false)); Assert.IsTrue(HomeLayout.Clamp(s, true)); Assert.AreEqual(n, s.Home.Count, "hiçbir eşya kaybolmaz");
            Assert.IsFalse(s.Home.Any(p => HomeLayout.IsPetCell((int)p.X, (int)p.Y, true))); Assert.AreEqual(n, s.Home.Select(p => (p.X, p.Y)).Distinct().Count(), "iki eşya aynı hücreye düşmez"); Assert.IsFalse(HomeLayout.Clamp(s, true));
        }

        private static IslandMap Map() => new IslandMap(TestData.ReadText("regions.json"), new Pofi.Logic.Progression.LevelTable(TestData.Load().Levels));

        [Test]
        public void Kum_kalesinin_yeri_ada_boyunca_ayni_kalir()
        {
            var map = Map(); var t = new IslandTerrain(map.Regions, map.Terrain, TestData.Island()); var p = map.Regions.First(r => r.Id == "region_surf_beach");
            var a = t.CastleSpot(p.X, p.Z, 1.2f); for (var i = 0; i < 5; i++) Assert.AreEqual(a, t.CastleSpot(p.X, p.Z, 1.2f)); Assert.IsFalse(t.Walkable(a.x, a.z)); Assert.IsFalse(t.Landable(a.x, a.z), "süzülen arkadaş kalenin içine inmez");
        }

        [Test]
        public void Bulunan_yolun_duz_parcalari_engelin_kosesini_kesmez()
        {
            var t = TestData.Terrain(); var r = new System.Random(7); List<(float x, float z)> spots = Map().Regions.Select(q => t.NearestWalkable(q.X, q.Z, 12f)).Where(q => !float.IsNaN(q.x)).ToList(); var legs = 0;
            for (var k = 0; k < 40; k++)
            {
                var a = spots[r.Next(spots.Count)]; var b = spots[r.Next(spots.Count)]; var path = t.FindPath(a.x, a.z, b.x, b.z); if (path == null || path.Count < 2) continue;
                for (var i = 1; i < path.Count - 1; i++)
                {
                    float ax = path[i - 1].Item1, az = path[i - 1].Item2, bx = path[i].Item1, bz = path[i].Item2; var d = Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)); legs++;
                    for (var u = 0.0; u <= d; u += 0.02) Assert.IsTrue(t.Walkable(ax + (bx - ax) * (float)(u / Math.Max(d, 1e-6)), az + (bz - az) * (float)(u / Math.Max(d, 1e-6))), k + "/" + i);
                }
            }
            Assert.Greater(legs, 40);
        }

        [Test]
        public void Saat_ileri_alinip_duzeltilince_toplama_yeri_gunlerce_bos_kalmaz()
        {
            var g = new GatherState(); g.HarvestedUtcTicks[3] = Utc.AddDays(3).Ticks; Assert.IsTrue(Gathering.Available(g, 3, Utc)); g.HarvestedUtcTicks[3] = Utc.AddSeconds(-1).Ticks; Assert.IsFalse(Gathering.Available(g, 3, Utc));
            var r = new PlayRhythm(); Assert.AreEqual(12f, r.Take(Utc)); Assert.IsTrue(r.Ready(Utc.AddHours(-2))); Assert.AreEqual(0, r.SecondsLeft(Utc.AddHours(-2)));
        }

        [Test]
        public void Hep_takilan_telefonda_kalite_iner_tek_takilmada_inmez()
        {
            var q = new ViewQuality(8000, -1); for (var i = 0; i < 1200; i++) Assert.IsFalse(q.Tick(i % 120 == 0 ? 0.6f : 1f / 60f)); Assert.AreEqual(ViewQuality.Full, q.Level);
            var slow = new ViewQuality(8000, -1); var fell = false; for (var i = 0; i < 200 && !fell; i++) fell = slow.Tick(0.4f); Assert.IsTrue(fell); Assert.Less(slow.Level, ViewQuality.Full);
            var mixed = new ViewQuality(8000, -1); fell = false; for (var i = 0; i < 3000 && !fell; i++) fell = mixed.Tick(i % 60 == 0 ? 0.4f : 1f / 30f); Assert.IsTrue(fell, "arada takılan yavaş telefon da ölçülür");
        }

        // ------------------------------------------------------------ yer oyunları

        [Test]
        public void Birbirini_iten_tekneler_kayanin_icine_girmez()
        {
            foreach (var band in new[] { AgeBand.A, AgeBand.B, AgeBand.C }) for (var seed = 0; seed < 30; seed++)
            {
                var w = new LightWatch(band, 3 + seed % 4, seed); if (w.Map.Rocks.Count == 0) continue;
                for (var i = 0; i < 60 * 40; i++) w.Step(1f / 60f, (float)Math.Sin(i * 0.02) * 10f, 14f);
                foreach (var b in w.Boats.Where(b => b.Active && !b.Home)) foreach (var r in w.Map.Rocks) Assert.Greater(SeaMap.Dist(b.X, b.Z, r.X, r.Z), r.R, band + " " + seed);
            }
        }

        [Test]
        public void Yelkenlide_ruzgar_haberi_her_ruzgarda_bir_kez()
        {
            foreach (var b in new[] { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C }) for (var s = 0; s < 20; s++)
            {
                var run = new SailRun(b, s); var ev = new List<SailEvent>(); var last = -99; var n = 0;
                while (!run.Done && n < 200 * 60) { ev.Clear(); var (x, z) = run.Bot(); run.Step(1f / 60f, x, z, ev); if (ev.Contains(SailEvent.Wind)) { Assert.Greater(n - last, 20, b + " " + s); last = n; } n++; }
                Assert.IsTrue(run.Done);
            }
        }

        [Test]
        public void Uzaktaki_kanal_kalenin_hendegi_sayilmaz()
        {
            var ev = new List<SandEvent>(); var p = new SandPlay(); for (var k = 0; k < 5; k++) { p.Dig(-3.6f, 5f, -3.6f, 1.6f); p.Dig(-2.8f, 5f, -2.8f, 1.6f); } Assert.IsTrue(p.Put(SandTool.Bucket, 3.2f, 1.2f, ev));
            for (var i = 0; i < 1200; i++) p.Step(0.05f, ev); Assert.GreaterOrEqual(p.WetDug, SandPlay.MoatCells); Assert.IsFalse(p.Moat, "öteki uçtaki kanal"); CollectionAssert.DoesNotContain(ev, SandEvent.Moat);
        }

        [Test]
        public void Her_yengec_ayri_kuleye_yerlesir()
        {
            for (var towers = 0; towers <= 12; towers++)
            {
                var homes = Enumerable.Range(0, 4).Select(i => SandPlay.CrabHome(i, towers)).ToList(); Assert.IsTrue(homes.All(h => h < towers));
                var guests = Math.Min(4, towers / SandPlay.GuestAt); var used = homes.Take(guests).ToList(); Assert.IsTrue(used.All(h => h >= 0)); Assert.AreEqual(guests, used.Distinct().Count(), towers + " kule");
            }
            Assert.AreEqual(-1, SandPlay.CrabHome(2, 1));
        }

        [Test]
        public void Dalista_butun_kabuklar_dagitilir()
        {
            foreach (var b in new[] { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C }) for (var dive = 1; dive < 12; dive++) { var r = new Pofi.Logic.Reef.ReefDive(b, dive, dive); Assert.AreEqual(r.Config.Shells, r.Shells.Count, b + " " + dive); }
        }

        [Test]
        public void Yana_donusun_beklemesi_kameraya_yuruyuse_sayilmaz()
        {
            var c = new FollowCam(); var cam = 0f; for (var t = 0f; t < FollowCam.SideDelay - 0.05f; t += 1f / 60f) cam = c.Step(cam, 90f, true, true, 5f, 1f / 60f);
            for (var t = 0f; t < FollowCam.BackDelay - 0.05f; t += 1f / 60f) cam = c.Step(cam, 180f, true, true, 5f, 1f / 60f); Assert.AreEqual(0f, cam, 0.01f, "geri dönüşün kendi beklemesi var");
        }

        [Test]
        public void Yas_grubu_degisince_cubuk_yazan_seviyeyle_ayni_yeri_gosterir()
        {
            var t = new Pofi.Logic.Progression.LevelTable(TestData.Load().Levels, AgeBand.K); var xp = t.TotalXpFor(6) + 1; Assert.AreEqual(6, t.LevelFor(xp)); var a = t.Bar(xp, xp, 6); Assert.AreEqual(1, a.have);
            t.UseBand(AgeBand.C); if (t.LevelFor(xp) >= 6) Assert.Ignore("eşikler eşit"); var b = t.Bar(xp, xp, 6); Assert.AreEqual(xp, b.have); Assert.AreEqual(t.TotalXpFor(7), b.need); Assert.Greater(b.part, 0f); Assert.Less(b.part, 1f);
            var top = t.Bar(t.TotalXpFor(t.MaxLevel) + 50, t.TotalXpFor(t.MaxLevel) + 50, t.MaxLevel); Assert.AreEqual(1f, top.part);
        }

        [Test]
        public void Ilk_gun_ileri_tarihli_macerayi_beklemez()
        {
            var now = new DateTime(2026, 12, 28, 12, 0, 0); var s = GameState.NewFor("child-a", Utc); var other = GameState.NewFor("child-a", Utc);
            other.Tasks.Tasks.Add(new ChildTask { TaskId = "a", Date = "2027-01-04", Title = "a", Status = ChildTaskStatus.Assigned }); Assert.AreEqual(FirstDay.Current(s, now, Utc), FirstDay.Current(other, now, Utc));
        }

        // ------------------------------------------------------------ kayıt

        [Test]
        public void Iki_cihaz_birlesince_kesif_ve_gunluk_odul_kaybolmaz()
        {
            var a = GameState.NewFor("child-a", Utc); var b = GameState.NewFor("child-a", Utc);
            a.Story.Voyage.Found.AddRange(new[] { "c1", "c2" }); a.Story.Voyage.Trips = 2; b.Story.Voyage.Found.Add("c3"); b.Story.Voyage.Trips = 1; a.DailyQuests.Day = b.DailyQuests.Day = 5; a.DailyQuests.Claimed.Add("q"); a.DailyQuests.ChestOpened = true;
            SaveMend.Carry(a, b, false); CollectionAssert.AreEquivalent(new[] { "c1", "c2", "c3" }, b.Story.Voyage.Found); Assert.AreEqual(3, b.Story.Voyage.Trips); Assert.IsTrue(b.DailyQuests.ChestOpened); CollectionAssert.Contains(b.DailyQuests.Claimed, "q");
            var c = GameState.NewFor("child-a", Utc); c.DailyQuests.Day = 6; SaveMend.Carry(a, c, false); Assert.IsFalse(c.DailyQuests.ChestOpened, "yeni günün sandığı kapalı kalır");
        }

        [Test]
        public void Bozuk_saat_bilgisi_onayi_durdurmaz()
        {
            foreach (var ticks in new[] { -5L, 0L, long.MaxValue }) Assert.IsFalse(RealTaskRewards.SelfStarted(new ChildTask { Date = "2026-12-28", Reminder = "09:00", DoneLocalTicks = ticks }));
        }

        /// <summary>Çocuğun kaydı o an okunamıyorsa (telefon kilitli) oturum "sahipsiz" sayılıp silinmez.</summary>
        [Test]
        public void Okunamayan_kayit_oturumu_sildirmez()
        {
            var store = new Locked(); store.Set(SupabaseAuthService.RefreshKey, "R"); store.Set(Locked.Child, "x"); store.Shut = true;
            new SupabaseAuthService("https://p.supabase.co", "K", null, store, () => Utc).DropOrphan(); store.Shut = false; Assert.AreEqual("R", store.Get(SupabaseAuthService.RefreshKey));
        }

        private sealed class Locked : ISecureStore
        {
            public static readonly string Child = SupabaseAuthService.ChildKey; public bool Shut; private readonly Dictionary<string, string> _d = new Dictionary<string, string>();
            public string Get(string key) => !Shut && _d.TryGetValue(key, out var v) ? v : null;
            public void Set(string key, string value) => _d[key] = value;
            public void Delete(string key) => _d.Remove(key);
            public bool Exists(string key) => _d.ContainsKey(key);
        }

        /// <summary>Yar dibinde kamera yaklaşınca yalnız arkadaşın başı görünüyordu (28 Aralık 2026, iPhone).</summary>
        [Test]
        public void Kamera_yaklasinca_ayaklar_ekranda_kalir()
        {
            const float fov = 55f; var half = Math.Tan(fov * 0.5 * Math.PI / 180);
            double Feet(float up, float back, float look, float far) { var a = Math.Atan2(up, back) - Math.Atan2(up - look, far); return Math.Tan(a) / half; }   // 1 = ekranın alt kenarı
            Assert.That(FollowCam.KeepFeet(2.57f, 5.1f, 1.2f, 6.4f, fov), Is.EqualTo(1.2f), "olağan yürüyüşte bakış değişmez");
            Assert.That(Feet(1.9f, 2.4f, 2.5f, 3.7f), Is.GreaterThan(1.0), "eski bakışta ayaklar ekranın altındaydı");
            foreach (var back in new[] { 1.2f, 1.6f, 2.4f, 3.2f, 5f })
                foreach (var up in new[] { 0.8f, 1.9f, 3f, 4.5f })
                    foreach (var look in new[] { 0.6f, 1.2f, 2.5f })
                    {
                        var y = FollowCam.KeepFeet(up, back, look, back + 1.3f, fov);
                        Assert.That(y, Is.LessThanOrEqualTo(look)); Assert.That(Feet(up, back, y, back + 1.3f), Is.LessThan(0.86), $"{back} {up} {look}");
                    }
            Assert.That(FollowCam.KeepFeet(1f, 0f, 1.2f, 0f, fov), Is.EqualTo(1.2f)); Assert.That(FollowCam.KeepFeet(float.NaN, float.NaN, 1.2f, 1f, fov), Is.EqualTo(1.2f));
        }

        /// <summary>İki cihaz: yeni karar eskisinin yerine geçer; aynı alışveriş iki kez, aynı kalıcı eşyanın ikinci ödemesi hiç taşınmaz.</summary>
        [Test]
        public void Iki_cihazin_bekleyen_isleri_birlesirken_ne_kaybolur_ne_ikilenir()
        {
            GameState New() => new GameState { ChildId = "c1" };
            var from = New(); var to = New(); const string Key = "t|2026-12-28";
            to.Tasks.Outbox.Add(new Pofi.Logic.Tasks.OutboxChange { Key = Key, To = Pofi.Logic.Tasks.ChildTaskStatus.DeclinedByChild, ClientUtcTicks = 5 });
            to.Tasks.Reasons.Add(new Pofi.Logic.Tasks.ReasonChange { Key = Key, Reason = "hard" });
            from.Tasks.Outbox.Add(new Pofi.Logic.Tasks.OutboxChange { Key = Key, To = Pofi.Logic.Tasks.ChildTaskStatus.ChildDone, ClientUtcTicks = 9 });
            to.Inventory.Owned.Add("hat_leaf");
            to.Wallet.Pending.Add(new PendingSpend { TxId = "a", ItemId = "food_apple", Amount = 2 });
            foreach (var (tx, id) in new[] { ("a", "food_apple"), ("b", "hat_leaf"), ("c", "hat_star") }) from.Wallet.Pending.Add(new PendingSpend { TxId = tx, ItemId = id, Amount = 2 });
            SaveMend.Carry(from, to, true); SaveMend.Carry(from, to, true);
            Assert.That(to.Tasks.Outbox.Select(o => (o.Key, o.To)), Is.EqualTo(new[] { (Key, Pofi.Logic.Tasks.ChildTaskStatus.ChildDone) }), "yeni karar tek başına kalır");
            Assert.That(to.Tasks.Reasons, Is.Empty, "eski kararın nedeni yeni kararla gitmez");
            Assert.That(to.Wallet.Pending.Select(q => q.TxId), Is.EqualTo(new[] { "a", "c" }), "şapka orada zaten vardı: ikinci ödeme gitmez");
        }
    }
}
