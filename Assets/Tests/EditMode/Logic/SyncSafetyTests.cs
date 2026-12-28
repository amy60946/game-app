using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pofi.Logic.Economy;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>Eşitleme ve yedek güvenliği: oturum sınırı, okunamayan yedek, uzun ara, yedek hatası, ön yedek, okundu bilgisi.</summary>
    public class SyncSafetyTests
    {
        private sealed class Http : IHttp
        {
            public Func<string, JObject, HttpReply> Handler;
            /// <summary>Verilirse bu işlevin ilk çağrısı bırakılana dek bekler (gecikmeli ağ).</summary>
            public string HoldFn;
            /// <summary>Sunucu zamanlı yedek işlevleri (game_save_read/sync) bu sahte sunucuda yok sayılır; true ise Handler yanıtlar.</summary>
            public bool ServerClock;
            public readonly TaskCompletionSource<bool> Release = new TaskCompletionSource<bool>();
            public readonly TaskCompletionSource<bool> Held = new TaskCompletionSource<bool>();
            public readonly List<(string fn, string body, string auth)> Calls = new List<(string, string, string)>();

            public async Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                headers.TryGetValue("Authorization", out var auth);
                var fn = url.Substring(url.LastIndexOf('/') + 1);
                Calls.Add((fn, body, auth));
                if (!ServerClock && (fn == "game_save_read" || fn == "game_save_sync")) return R(404, "{\"code\":\"PGRST202\"}");
                if (fn == HoldFn) { HoldFn = null; Held.TrySetResult(true); await Release.Task; }
                return Handler(fn, string.IsNullOrEmpty(body) ? new JObject() : JObject.Parse(body));
            }
        }

        private static HttpReply R(int status, string body) => new HttpReply { Status = status, Body = body };

        private static Func<string, JObject, HttpReply> Basic(Func<string, JObject, HttpReply> extra = null) => (fn, a) =>
        {
            var r = extra?.Invoke(fn, a);
            if (r != null) return r;
            switch (fn)
            {
                case "child_tasks": return R(200, "[]");
                case "child_me": return R(200, "{\"balance\":5}");
                case "spend_coins": return R(200, "{\"ok\":true,\"error\":null,\"balance\":0}");
                default: return R(200, "null");
            }
        };

        private static readonly DateTime Local = new DateTime(2026, 12, 22, 12, 0, 0);
        private static readonly DateTime Utc = new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc);

        private static GameState WithPendingSpend()
        {
            var s = GameState.NewFor("child-a", Utc);
            s.Wallet.ServerCoins = 5;
            Assert.AreEqual(Pofi.Logic.Economy.SpendResult.Ok, s.Wallet.TrySpend("food_watermelon", 1, 5, "tx-0000001", Utc, out _));
            return s;
        }

        // ------------------------------------------------------------ 1) oturum sınırı

        [Test]
        public async Task Oturum_degisince_eski_senkron_yeni_oturumla_istek_gondermez()
        {
            var epoch = 1; var token = "A";
            var http = new Http { Handler = Basic(), HoldFn = "child_tasks" };
            var svc = new SupabaseGameService("https://p", "ANON", http, SessionToken.Bind(() => epoch == 1, () => token), new MemorySecureStore());
            var sync = new SyncCoordinator(svc, svc, svc, TestData.Load());
            var s = WithPendingSpend();
            s.Tasks.Outbox.Clear();
            using (var cts = new CancellationTokenSource())
            {
                var run = sync.SyncAsync(s, Local, Utc, cts.Token);
                await http.Held.Task;                    // A'nın senkronu ağda bekliyor
                epoch = 2; token = "B"; cts.Cancel();    // çıkış + B girişi
                var before = http.Calls.Count;
                http.Release.SetResult(true);
                try { await run; } catch (OperationCanceledException) { }
                Assert.AreEqual(before, http.Calls.Count, "oturum değiştikten sonra hiç istek gitmez");
            }
            Assert.AreEqual(0, http.Calls.Count(c => c.auth == "Bearer B"), "A'nın işi B'nin belirteciyle gitmez");
            Assert.IsFalse(http.Calls.Any(c => c.fn == "game_save_put" && http.Calls.IndexOf(c) > 0 && c.auth != "Bearer A"));
        }

        [Test]
        public void Oturum_belireci_baglantisi_eski_oturumda_kesilir()
        {
            var owner = true;
            var f = SessionToken.Bind(() => owner, () => "T");
            Assert.AreEqual("T", f());
            owner = false;
            Assert.Throws<OperationCanceledException>(() => f());
        }

        // ------------------------------------------------------------ ikinci incelemenin bulguları (27 Aralık 2026)

        private static SyncCoordinator Sync(Http http, out SupabaseGameService svc)
        {
            svc = new SupabaseGameService("https://p", "ANON", http, SessionToken.Bind(() => true, () => "A"), new MemorySecureStore());
            return new SyncCoordinator(svc, svc, svc, TestData.Load());
        }

        [Test]
        public async Task Yedek_surerken_alinan_esya_bir_sonraki_turda_gider()
        {
            var http = new Http { Handler = Basic(), HoldFn = "game_save_put" };
            var sync = Sync(http, out _); var s = WithPendingSpend(); s.Wallet.ServerCoins = 20;
            var run = sync.SyncAsync(s, Local, Utc);
            await http.Held.Task;                       // ön yedek yolda
            Assert.AreEqual(Pofi.Logic.Economy.SpendResult.Ok, s.Wallet.TrySpend("food_apple", 1, 3, "tx-0000002", Utc, out _));
            http.Release.SetResult(true);
            await run;
            Assert.AreEqual(1, http.Calls.Count(c => c.fn == "spend_coins"), "yedeğe girmeyen seviyeyle denetlenmesin");
            Assert.AreEqual("tx-0000002", s.Wallet.Pending.Single().TxId);
        }

        [Test]
        public async Task Reddedilen_ev_esyasi_odadan_da_kalkar()
        {
            var data = TestData.Load(); var item = data.Items.First(i => !i.IsConsumable && !i.IsWearable && i.Price > 0);
            var http = new Http { Handler = Basic((fn, a) => fn == "spend_coins" ? R(200, "{\"ok\":false,\"error\":\"insufficient\",\"balance\":5}") : null) };
            var sync = Sync(http, out _); var s = GameState.NewFor("child-a", Utc); s.Wallet.ServerCoins = item.Price;
            Assert.AreEqual(Pofi.Logic.Economy.SpendResult.Ok, s.Wallet.TrySpend(item.Id, 1, item.Price, "tx-0000003", Utc, out _));
            s.Inventory.Add(item); s.Home.Add(new Placement { ItemId = item.Id }); s.Home.Add(new Placement { ItemId = "baska" });
            var rep = await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual(1, rep.RejectedSpends.Count);
            Assert.IsFalse(s.Inventory.Owns(item.Id));
            Assert.AreEqual("baska", s.Home.Single().ItemId, "sahibi olunmayan eşya evde durmaz");
        }

        [Test]
        public async Task Baska_takvimli_telefonda_gorev_tarihleri_dogru_istenir()
        {
            var old = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                var thai = new System.Globalization.CultureInfo("th-TH"); thai.DateTimeFormat.Calendar = new System.Globalization.ThaiBuddhistCalendar();
                System.Globalization.CultureInfo.CurrentCulture = thai;
                var http = new Http { Handler = Basic() };
                await Sync(http, out _).SyncAsync(GameState.NewFor("child-a", Utc), Local, Utc);
                StringAssert.Contains("2026-12-29", http.Calls.First(c => c.fn == "child_tasks").body);
            }
            finally { System.Globalization.CultureInfo.CurrentCulture = old; }
        }

        [Test]
        public void Istek_surerken_degisen_neden_kuyrukta_kalir()
        {
            var b = new TaskBoard(); b.Merge(new List<ChildTask> { new ChildTask { TaskId = "t", Date = "2026-12-22", Title = "Oda", Status = ChildTaskStatus.DeclinedByChild } });
            var key = b.Tasks.Single().Key;
            Assert.IsTrue(b.SetDeclineReason(key, DeclineReasons.Hard));
            var sent = b.ReasonsToSend().Single();
            Assert.IsTrue(b.SetDeclineReason(key, DeclineReasons.NoTime));
            b.DropReason(sent);
            Assert.AreEqual(DeclineReasons.NoTime, b.ReasonsToSend().Single().Reason);
        }

        [Test]
        public void Yanlis_turde_alan_bozuk_kayit_sayilir_tek_bozuk_mektup_kutuyu_bosaltmaz()
        {
            foreach (var bad in new[] { "{\"Schema\":\"abc\"}", "{\"Schema\":{}}", "{\"Schema\":[1]}", "{\"Schema\":99999999999999}", "{\"Schema\":1,\"Wallet\":\"x\"}" })
                Assert.IsNull(SaveCodec.Deserialize(bad), bad);
            var mail = Pofi.Logic.Mail.MailBox.Parse("[{\"id\":\"a\",\"created_at\":\"dün\"},{\"id\":\"b\",\"duration_ms\":{}},{\"id\":\"c\",\"body\":\"Aferin\",\"created_at\":\"2026-12-22T09:00:00Z\"}]");
            Assert.AreEqual("c", mail.Single().Id);
        }

        [Test]
        public void Uzun_gecmiste_eski_tas_dusurme_yeniden_haber_olmaz()
        {
            var book = new Pofi.Logic.Rewards.RewardBook();
            var all = Enumerable.Range(0, 450).Select(i => new Pofi.Logic.Rewards.StoneDeduction { Id = "d" + i, Amount = 1 }).ToList();
            book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot { Deductions = all });
            Assert.IsEmpty(book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot { Deductions = all }));
            book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot { Deductions = all.Skip(440).ToList() });
            Assert.LessOrEqual(book.Seen.Count, 210, "geçmiş kısalır");
        }

        // ------------------------------------------------------------ 2) okunamayan yedek

        [Test]
        public async Task Okunamayan_yedek_ayrilir_ve_ustune_yazilmaz()
        {
            var newer = "{\"Schema\":" + (GameState.CurrentSchema + 1) + ",\"ChildId\":\"child-a\",\"PetId\":\"pet_13\",\"PetName\":\"Okti\"}";
            var remote = newer;
            var http = new Http
            {
                Handler = Basic((fn, a) =>
                {
                    if (fn == "game_save_get") return R(200, remote);
                    if (fn == "game_save_put") { remote = a["p_data"].ToString(); return R(200, "null"); }
                    return null;
                }),
            };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var s = WithPendingSpend();
            var check = await SaveRestore.CheckAsync(svc, "child-a", true, s.LastSavedUtcTicks);
            Assert.IsTrue(check.Reached);
            Assert.IsTrue(check.Unreadable);
            Assert.IsNull(check.Adopt);

            var sync = new SyncCoordinator(svc, svc, svc, TestData.Load()) { BackupLocked = check.Unreadable };
            var rep = await sync.SyncAsync(s, Local, Utc);
            Assert.IsTrue(rep.BackupLocked);
            Assert.AreEqual(newer, remote, "sunucudaki yedek aynı kalır");
            Assert.IsFalse(http.Calls.Any(c => c.fn == "game_save_put"));
            Assert.IsFalse(http.Calls.Any(c => c.fn == "spend_coins"), "yedek kilitliyken harcama bekler");
            Assert.AreEqual(1, s.Wallet.Pending.Count, "kuyruk korunur");

            var none = await SaveRestore.CheckAsync(new SupabaseGameService("https://p", "ANON", new Http { Handler = Basic() }, () => "A", new MemorySecureStore()), "child-a", true, 0);
            Assert.IsFalse(none.Unreadable, "yedek yok: okunamadı sayılmaz");
        }

        // ------------------------------------------------------------ 4) uzun aradan sonra onay

        [TestCase(3)]
        [TestCase(10)]
        public async Task Uzun_aradan_sonra_onaylanan_gorev_bir_kez_odullenir(int days)
        {
            var lastSync = Utc.AddDays(-days);
            var oldDate = Local.Date.AddDays(-days).ToString("yyyy-MM-dd");
            string from = null;
            var http = new Http
            {
                Handler = Basic((fn, a) =>
                {
                    if (fn != "child_tasks") return null;
                    from = (string)a["p_from"];
                    var include = string.CompareOrdinal(oldDate, from) >= 0;
                    return R(200, include ? "[{\"task_id\":\"t1\",\"date\":\"" + oldDate + "\",\"title\":\"T\",\"coins\":5,\"recurring\":false,\"status\":\"approved\",\"difficulty\":\"easy\"}]" : "[]");
                }),
            };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var sync = new SyncCoordinator(svc, svc, svc, TestData.Load());
            var s = GameState.NewFor("child-a", Utc);
            s.LastSyncUtcTicks = lastSync.Ticks;
            var xp0 = s.Xp.TotalXp;
            var rep = await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual(Local.Date.AddDays(-days - 1).ToString("yyyy-MM-dd"), from);
            Assert.AreEqual(1, rep.RealTaskRewards.Count, "eski günün onayı kaybolmaz");
            Assert.Greater(s.Xp.TotalXp, xp0);

            // Aynı aralık yeniden çekilse de (yedek gitmediyse) ikinci kez ödül yok
            s.LastSyncUtcTicks = lastSync.Ticks;
            s.Tasks.Tasks.Clear();
            var xp1 = s.Xp.TotalXp;
            var rep2 = await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual(0, rep2.RealTaskRewards.Count);
            Assert.AreEqual(0, rep2.TaskEvents.Count(e => e.Kind == TaskEventKind.Approved));
            Assert.AreEqual(xp1, s.Xp.TotalXp);
        }

        [Test]
        public void Cekme_araligi_en_cok_21_gun_geri()
        {
            Assert.AreEqual(Local.Date.AddDays(-1), SyncCoordinator.FetchFrom(0, Local, Utc), "ilk senkron: dün");
            Assert.AreEqual(Local.Date.AddDays(-1), SyncCoordinator.FetchFrom(Utc.AddHours(-1).Ticks, Local, Utc), "yakın senkron: dün");
            Assert.AreEqual(Local.Date.AddDays(-SyncCoordinator.MaxBackDays), SyncCoordinator.FetchFrom(Utc.AddDays(-60).Ticks, Local, Utc));
            Assert.AreEqual(Local.Date.AddDays(-1), SyncCoordinator.FetchFrom(Utc.AddDays(5).Ticks, Local, Utc), "ileri tarihli saat: dün");
        }

        // ------------------------------------------------------------ 5) yedek hatası

        [Test]
        public async Task Yedek_gitmezse_basari_zamani_ilerlemez()
        {
            var http = new Http { Handler = Basic((fn, a) => fn == "game_save_put" ? R(400, "{}") : null) };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var s = GameState.NewFor("child-a", Utc);
            s.LastSyncUtcTicks = 42;
            var rep = await new SyncCoordinator(svc, svc, svc, TestData.Load()).SyncAsync(s, Local, Utc);
            Assert.AreEqual(ServiceError.Rejected, rep.BackupError, "offline=" + rep.Offline + " calls=" + string.Join(",", http.Calls.Select(c => c.fn)));
            Assert.AreEqual(42, s.LastSyncUtcTicks);

            var ok = new Http { Handler = Basic() };
            var svc2 = new SupabaseGameService("https://p", "ANON", ok, () => "A", new MemorySecureStore());
            await new SyncCoordinator(svc2, svc2, svc2, TestData.Load()).SyncAsync(s, Local, Utc);
            Assert.AreEqual(Utc.Ticks, s.LastSyncUtcTicks);
            var put = ok.Calls.Last(c => c.fn == "game_save_put");
            Assert.AreEqual(Utc.Ticks, (long)JObject.Parse(put.body)["p_data"]["LastSyncUtcTicks"], "yedekte bu senkronun zamanı");
        }

        [Test]
        public async Task Siniri_asan_kayit_gonderilmez_ve_haber_verilir()
        {
            var http = new Http { Handler = Basic() };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var s = GameState.NewFor("child-a", Utc);
            s.PetName = new string('x', SyncCoordinator.MaxSaveBytes);
            var rep = await new SyncCoordinator(svc, svc, svc, TestData.Load()).SyncAsync(s, Local, Utc);
            Assert.IsTrue(rep.BackupTooLarge);
            Assert.IsFalse(http.Calls.Any(c => c.fn == "game_save_put"));
            Assert.AreEqual(0, s.LastSyncUtcTicks);
        }

        // ------------------------------------------------------------ 6) ön yedek

        [TestCase(408, true)]
        [TestCase(429, true)]
        [TestCase(401, true)]
        [TestCase(400, false)]
        public async Task On_yedek_gitmezse_harcama_gonderilmez_kuyruk_korunur(int status, bool offline)
        {
            var http = new Http { Handler = Basic((fn, a) => fn == "game_save_put" ? R(status, "{}") : null) };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var s = WithPendingSpend();
            var rep = await new SyncCoordinator(svc, svc, svc, TestData.Load()).SyncAsync(s, Local, Utc);
            Assert.AreEqual(offline, rep.Offline);
            Assert.IsFalse(http.Calls.Any(c => c.fn == "spend_coins"));
            Assert.AreEqual(1, s.Wallet.Pending.Count);
        }

        [Test]
        public async Task Yedek_hata_kodlari_eslenir()
        {
            async Task<ServiceError> Put(int st) =>
                await new SupabaseGameService("https://p", "ANON", new Http { Handler = (f, a) => R(st, "{}") }, () => "A", new MemorySecureStore()).SaveRemoteAsync("{}");
            Assert.AreEqual(ServiceError.Unauthorized, await Put(401));
            Assert.AreEqual(ServiceError.Network, await Put(408));
            Assert.AreEqual(ServiceError.Network, await Put(429));
            Assert.AreEqual(ServiceError.Network, await Put(503));
            Assert.AreEqual(ServiceError.Rejected, await Put(400));
            Assert.AreEqual(ServiceError.None, await Put(204));
        }

        // ------------------------------------------------------------ 14, 15) okundu bilgisi

        [Test]
        public async Task Okundu_hatada_null_ve_eski_sunucuda_eski_cagri()
        {
            var http = new Http
            {
                Handler = (fn, a) => a.ContainsKey("p_until")
                    ? R(404, "{\"code\":\"PGRST202\",\"message\":\"Could not find the function\"}")
                    : R(200, "3"),
            };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            Assert.AreEqual(3, await svc.MarkReadAsync(Utc));
            Assert.AreEqual(2, http.Calls.Count, "yeni alan tanınmazsa eski yola döner");
            StringAssert.Contains("p_until", http.Calls[0].body);

            var down = new SupabaseGameService("https://p", "ANON", new Http { Handler = (f, a) => R(503, "") }, () => "A", new MemorySecureStore());
            Assert.IsNull(await down.MarkReadAsync(), "hata: null (sayaç sıfırlanmaz)");
        }
    
        // ------------------------------------------------------------ 17) cihaz saati

        [Test]
        public void Ileri_tarihli_yedek_tek_basina_kazanamaz()
        {
            var remote = GameState.NewFor("child-a", Utc);
            remote.PetId = "pet_13"; remote.PetName = "Okti";
            remote.LastSavedUtcTicks = Utc.AddDays(30).Ticks;   // saati ileri alınmış cihaz
            remote.Xp.TotalXp = 10;
            Assert.IsTrue(SaveRestore.PreferRemote(remote, "child-a", true, Utc.Ticks), "eski davranış: saat denetimi yoksa");
            Assert.IsFalse(SaveRestore.PreferRemote(remote, "child-a", true, Utc.Ticks, Utc.Ticks, 500), "daha az ilerlemiş, ileri tarihli yedek kazanmaz");
            remote.Xp.TotalXp = 900;
            Assert.IsTrue(SaveRestore.PreferRemote(remote, "child-a", true, Utc.Ticks, Utc.Ticks, 500), "daha çok ilerlemişse alınır");
            remote.LastSavedUtcTicks = Utc.AddMinutes(-5).Ticks;
            Assert.IsFalse(SaveRestore.PreferRemote(remote, "child-a", true, Utc.Ticks, Utc.Ticks, 500), "normal saatte zaman karşılaştırılır");
        }

        // ------------------------------------------------------------ 7) açılan hediye: önce yedek, sonra kapatma

        [Test]
        public async Task Acilan_hediye_yedek_gitmeden_kapatilmaz_ve_bir_kez_teslim_edilir()
        {
            var data = TestData.Load();
            var gift = new Pofi.Logic.Mail.ParentGift { Id = "g1", ItemId = "hat_cap" };
            string remote = null; var saveOk = false;
            var http = new Http
            {
                Handler = Basic((fn, a) =>
                {
                    if (fn == "game_save_put") { if (!saveOk) return R(503, ""); remote = a["p_data"].ToString(); return R(204, ""); }
                    if (fn == "game_save_get") return R(200, remote ?? "null");
                    return null;
                }),
            };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var sync = new SyncCoordinator(svc, svc, svc, data);

            // Eski cihaz: hediye açılır, yedek gitmez (kesinti)
            var a = GameState.NewFor("child-a", Utc); a.PetId = "pet_13"; a.PetName = "Okti";
            Assert.IsTrue(Pofi.Logic.Mail.GiftBook.Open(a, data, gift));
            await sync.SyncAsync(a, Local, Utc);
            Assert.AreEqual(0, Pofi.Logic.Mail.GiftBook.NeedsClaim(a.Gifts, new[] { gift }).Count, "yedek yokken sunucuda kapatılmaz");

            // Yeni cihaz: yedekte hediye yok, hediye sunucuda hâlâ bekliyor → bir kez açılır
            var b = GameState.NewFor("child-a", Utc); b.PetId = "pet_13"; b.PetName = "Okti";
            Assert.IsTrue(Pofi.Logic.Mail.GiftBook.Open(b, data, gift));
            Assert.IsFalse(Pofi.Logic.Mail.GiftBook.Open(b, data, gift), "ikinci kez eklenmez");
            saveOk = true;
            await sync.SyncAsync(b, Local, Utc);
            Assert.AreEqual(1, Pofi.Logic.Mail.GiftBook.NeedsClaim(b.Gifts, new[] { gift }).Count, "yedek gidince kapatılabilir");
            var restored = SaveCodec.Deserialize(remote);
            Assert.IsTrue(restored.Inventory.Owns("hat_cap"), "eşya yedekte");
        }

        // ------------------------------------------------------------ 8, 9) reddedilen satın alma

        [Test]
        public async Task Reddedilen_satin_alma_haber_olur_hediye_esya_kalir()
        {
            var data = TestData.Load();
            var http = new Http { Handler = Basic((fn, a) => fn == "spend_coins" ? R(200, "{\"ok\":false,\"error\":\"level_locked\",\"balance\":20}") : null) };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            var s = GameState.NewFor("child-a", Utc); s.PetId = "pet_13"; s.PetName = "Okti";
            s.Wallet.ServerCoins = 20;
            Assert.AreEqual(Pofi.Logic.Economy.SpendResult.Ok, s.Wallet.TrySpend("hat_cap", 1, 20, "tx-0000009", Utc, out _));
            s.Inventory.Add(data.Item("hat_cap"));
            // aynı eşya ebeveynden hediye de geldi
            Assert.IsTrue(Pofi.Logic.Mail.GiftBook.Open(s, data, new Pofi.Logic.Mail.ParentGift { Id = "g9", ItemId = "hat_cap" }));
            var rep = await new SyncCoordinator(svc, svc, svc, data).SyncAsync(s, Local, Utc);
            Assert.AreEqual(1, rep.RejectedSpends.Count, "çocuğa haber verilecek");
            Assert.IsTrue(s.Inventory.Owns("hat_cap"), "hediye eşya kalır");

            // hediye yoksa geri alınır
            var t = GameState.NewFor("child-a", Utc); t.PetId = "pet_13"; t.PetName = "Okti";
            t.Wallet.ServerCoins = 20;
            t.Wallet.TrySpend("hat_cap", 1, 20, "tx-0000010", Utc, out _);
            t.Inventory.Add(data.Item("hat_cap"));
            await new SyncCoordinator(svc, svc, svc, data).SyncAsync(t, Local, Utc);
            Assert.IsFalse(t.Inventory.Owns("hat_cap"));
        }

        // ------------------------------------------------------------ 16) çevrimdışı ilk besleme

        [Test]
        public void Hos_geldin_incisi_beslendikten_sonra_bir_kez_yeniden_istenir()
        {
            var s = GameState.NewFor("child-a", Utc);
            Assert.IsFalse(Pofi.Logic.App.WelcomeRetry.Due(s), "beslenmeden istenmez");
            s.Counters.Totals["pet_fed"] = 1;
            Assert.IsTrue(Pofi.Logic.App.WelcomeRetry.Due(s), "çevrimdışı beslemeden sonra bağlantı gelince istenir");
            s.SeenTips.Add(Pofi.Logic.App.Guide.WelcomeFlag);
            Assert.IsFalse(Pofi.Logic.App.WelcomeRetry.Due(s), "alındıktan sonra bir daha istenmez");
        }

        [Test]
        public async Task Eksik_alanli_yedek_alinmaz_ve_kilitlenir()
        {
            async Task<RemoteRestoreResult> Check(string json) => await SaveRestore.CheckAsync(
                new SupabaseGameService("https://p", "ANON", new Http { Handler = Basic((fn, a) => fn == "game_save_get" ? R(200, json) : null) }, () => "A", new MemorySecureStore()),
                "child-a", true, 0);
            var broken = await Check("{\"Schema\":1,\"ChildId\":\"child-a\",\"PetId\":\"pet_13\",\"PetName\":\"Okti\",\"Settings\":null,\"LastSavedUtcTicks\":999999999999999}");
            Assert.IsNull(broken.Adopt, "eksik alanlı yedek alınmaz");
            Assert.IsTrue(broken.Unreadable, "üstüne yazılmaz");
            var empty = await Check("{}");
            Assert.IsFalse(empty.Unreadable, "boş yedek kilitlemez");
            Assert.IsTrue(GameState.NewFor("c", Utc).IsComplete());
        }

        // ------------------------------------------------------------ 17) sunucu zamanlı yedek
        private const string T1 = "2026-12-22T01:02:03.123456+00:00";
        private const string T2 = "2026-12-22T05:06:07.654321+00:00";
        private static string SaveJson(string child, int xp, long ticks) =>
            "{\"Schema\":1,\"ChildId\":\"" + child + "\",\"PetId\":\"pet_13\",\"PetName\":\"Okti\",\"Xp\":{\"TotalXp\":" + xp + "},\"LastSavedUtcTicks\":" + ticks + "}";

        [Test]
        public async Task Sunucu_zamani_yuvarlanmadan_saklanir_ve_geri_gonderilir()
        {
            var store = new MemorySecureStore();
            var http = new Http { ServerClock = true, Handler = (fn, a) =>
                fn == "game_save_read" ? R(200, "{\"data\":" + SaveJson("child-a", 5, 1) + ",\"updated_at\":\"" + T1 + "\"}")
                : fn == "game_save_sync" ? R(200, "{\"ok\":true,\"updated_at\":\"" + T2 + "\"}") : R(200, "null") };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", store);
            var json = await svc.LoadRemoteAsync();
            Assert.AreEqual("child-a", (string)JObject.Parse(json)["ChildId"]);
            Assert.AreEqual(T1, svc.RemoteUpdatedAt, "metin aynen");
            Assert.AreEqual(ServiceError.None, await svc.SaveRemoteAsync(SaveJson("child-a", 6, 2)));
            Assert.AreEqual(T2, svc.SeenFor("child-a"));
            Assert.AreEqual(ServiceError.None, await svc.SaveRemoteAsync(SaveJson("child-a", 7, 3)));
            var sent = http.Calls.Last(c => c.fn == "game_save_sync").body;
            StringAssert.Contains("\"p_seen\":\"" + T2 + "\"", sent, "gelen metin hiç değişmeden geri gider");
            Assert.IsNull(svc.SeenFor("child-b"), "başka çocuğa taşınmaz");
            Assert.IsFalse(http.Calls.Any(c => c.fn == "game_save_put" || c.fn == "game_save_get"));
        }

        [Test]
        public async Task Yaris_durumunda_daha_ilerideki_yedegin_ustune_yazilmaz()
        {
            HttpReply Conflict(int theirXp) => R(200, "{\"ok\":false,\"updated_at\":\"" + T2 + "\",\"data\":" + SaveJson("child-a", theirXp, 9) + "}");
            // öteki cihaz daha ileride: yazılmaz
            var h1 = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_sync" ? Conflict(50) : R(200, "null") };
            var s1 = new SupabaseGameService("https://p", "ANON", h1, () => "A", new MemorySecureStore());
            Assert.AreEqual(ServiceError.Rejected, await s1.SaveRemoteAsync(SaveJson("child-a", 10, 2)));
            Assert.AreEqual(1, h1.Calls.Count(c => c.fn == "game_save_sync"));
            // bu cihaz daha ileride: yeni zamanla bir kez yeniden
            var n = 0;
            var h2 = new Http { ServerClock = true, Handler = (fn, a) =>
                fn != "game_save_sync" ? R(200, "null") : n++ == 0 ? Conflict(3) : R(200, "{\"ok\":true,\"updated_at\":\"" + T1 + "\"}") };
            var store = new MemorySecureStore();
            var s2 = new SupabaseGameService("https://p", "ANON", h2, () => "A", store);
            Assert.AreEqual(ServiceError.None, await s2.SaveRemoteAsync(SaveJson("child-a", 10, 2)));
            StringAssert.Contains("\"p_seen\":\"" + T2 + "\"", h2.Calls.Last(c => c.fn == "game_save_sync").body);
            Assert.AreEqual(T1, s2.SeenFor("child-a"));
        }

        [Test]
        public async Task Sunucu_zamani_bilinince_cihaz_saati_karar_vermez()
        {
            var future = Utc.AddYears(1).Ticks;
            async Task<RemoteRestoreResult> Check(string seen, int remoteXp, int localXp)
            {
                var store = new MemorySecureStore();
                if (seen != null) store.Set(SupabaseGameService.SeenKeyPrefix + "child-a", seen);
                var http = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_read"
                    ? R(200, "{\"data\":" + SaveJson("child-a", remoteXp, future) + ",\"updated_at\":\"" + T2 + "\"}") : R(200, "null") };
                return await SaveRestore.CheckAsync(new SupabaseGameService("https://p", "ANON", http, () => "A", store),
                    "child-a", true, Utc.Ticks, default, Utc.Ticks, localXp);
            }
            Assert.IsNull((await Check(T2, 10, 10)).Adopt, "yedek bu cihazın son gördüğü: yerel kayıt güncel");
            Assert.IsNotNull((await Check(T2, 99, 10)).Adopt, "bu cihazın gönderdiği yedek yerelden ileride: cihazdaki kayıt yazılamamış, yedek alınır");
            Assert.IsNotNull((await Check(T1, 20, 10)).Adopt, "arada başka cihaz daha çok ilerlemiş: alınır");
            Assert.IsNull((await Check(T1, 5, 10)).Adopt, "arada yazan cihaz daha geride: yerel kalır");
            Assert.IsNotNull((await Check(null, 20, 10)).Adopt, "zaman hiç görülmemiş: daha ilerisi alınır");
            Assert.IsNull((await Check(null, 10, 10)).Adopt, "zaman hiç görülmemiş, eşit XP: eski kural; ileri tarihli yedek tek başına kazanmaz");
        }

        [Test]
        public async Task Alinan_yedegin_zamani_kaydedilir_petsiz_yedek_alinmaz()
        {
            var store = new MemorySecureStore();
            var http = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_read"
                ? R(200, "{\"data\":" + SaveJson("child-a", 50, 1) + ",\"updated_at\":\"" + T2 + "\"}") : R(200, "null") };
            var r = await SaveRestore.CheckAsync(new SupabaseGameService("https://p", "ANON", http, () => "A", store), "child-a", true, Utc.Ticks, default, Utc.Ticks, 10);
            Assert.IsNotNull(r.Adopt);
            Assert.IsNull(store.Get(SupabaseGameService.SeenKeyPrefix + "child-a"), "yerele yazılmadan zaman işlenmez");
            Assert.AreEqual(T2, r.AdoptedUpdatedAt, "yerele yazınca işlenecek zaman");

            var petless = "{\"Schema\":1,\"ChildId\":\"child-a\",\"Xp\":{\"TotalXp\":99},\"LastSavedUtcTicks\":1}";
            var h2 = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_read"
                ? R(200, "{\"data\":" + petless + ",\"updated_at\":\"" + T1 + "\"}") : R(200, "null") };
            var r2 = await SaveRestore.CheckAsync(new SupabaseGameService("https://p", "ANON", h2, () => "A", new MemorySecureStore()), "child-a", true, Utc.Ticks, default, Utc.Ticks, 10);
            Assert.IsNull(r2.Adopt, "peti olmayan yedek, peti olan yerelin yerine geçmez");
        }

        [Test]
        public async Task Basarili_yanittaki_kayit_metni_islev_yok_sanilmaz()
        {
            var body = "{\"ok\":false,\"updated_at\":\"" + T2 + "\",\"data\":" + SaveJson("child-a", 90, 9).Replace("Okti", "PGRST202") + "}";
            var http = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_sync" ? R(200, body) : R(200, "null") };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            Assert.AreEqual(ServiceError.Rejected, await svc.SaveRemoteAsync(SaveJson("child-a", 10, 2)));
            Assert.AreEqual(0, http.Calls.Count(c => c.fn == "game_save_put"), "daha ileri yedeğin üstüne eski yoldan yazılmaz");
        }

        [Test]
        public async Task Eski_sunucuda_eski_yol_kullanilir()
        {
            var http = new Http { ServerClock = true, Handler = (fn, a) =>
                fn == "game_save_read" || fn == "game_save_sync" ? R(404, "{\"code\":\"PGRST202\"}")
                : fn == "game_save_get" ? R(200, SaveJson("child-a", 1, 1)) : R(200, "null") };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore());
            Assert.IsNotNull(await svc.LoadRemoteAsync());
            Assert.IsNull(svc.RemoteUpdatedAt);
            Assert.AreEqual(ServiceError.None, await svc.SaveRemoteAsync(SaveJson("child-a", 2, 2)));
            Assert.AreEqual(1, http.Calls.Count(c => c.fn == "game_save_put"));
            Assert.AreEqual(0, http.Calls.Count(c => c.fn == "game_save_sync"), "eski sunucu öğrenilince yeni işlev denenmez");
        }

        // ---- 27 Aralık 2026 denetimi (Astra): iki cihazda aynı çocuk, geç gelen onay, okunamayan kayıt

        private static GameState Kid(int xp, params string[] owned)
        {
            var s = GameState.NewFor("child-a", Utc); s.PetId = "pet_15"; s.PetName = "Seki"; s.Xp.TotalXp = xp; s.Inventory.Owned.AddRange(owned); return s;
        }

        /// <summary>Eşit XP'li iki cihaz: gönderirken çakışan öteki kayıttaki alışveriş silinmez, birleştirilip gönderilir.</summary>
        [Test]
        public async Task Cakisan_yedekteki_alisveris_silinmez()
        {
            var other = Kid(50, "hat_x"); other.Collection.Add("c1"); var n = 0; string sent = null;
            var http = new Http { ServerClock = true, Handler = (fn, a) =>
            {
                if (fn != "game_save_sync") return Basic()(fn, a);
                if (n++ == 0) return R(200, "{\"ok\":false,\"updated_at\":\"" + T2 + "\",\"data\":" + SaveCodec.Serialize(other, Utc) + "}");
                return R(200, "{\"ok\":true,\"updated_at\":\"" + T1 + "\"}");
            } };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore()); var mine = Kid(50, "hat_y"); mine.Push.Token = "GIZLI";
            await new SyncCoordinator(svc, svc, svc, TestData.Load(), svc).SyncAsync(mine, Local, Utc);
            sent = http.Calls.Last(c => c.fn == "game_save_sync").body;
            Assert.IsTrue(mine.Inventory.Owns("hat_x") && mine.Inventory.Owns("hat_y") && mine.Collection.Contains("c1"));
            StringAssert.Contains("hat_x", sent); StringAssert.Contains("hat_y", sent); StringAssert.DoesNotContain("GIZLI", sent, "bildirim anahtarı yedeğe girmez"); Assert.AreEqual("GIZLI", mine.Push.Token);
        }

        /// <summary>Çakışan kayıt daha yeni sürümünse üstüne yazılmaz, yedek kilitlenir.</summary>
        [Test]
        public async Task Cakisan_yeni_surum_kaydinin_ustune_yazilmaz()
        {
            var http = new Http { ServerClock = true, Handler = (fn, a) => fn == "game_save_sync"
                ? R(200, "{\"ok\":false,\"updated_at\":\"" + T2 + "\",\"data\":{\"Schema\":99,\"ChildId\":\"child-a\",\"Xp\":{\"TotalXp\":50}}}") : Basic()(fn, a) };
            var svc = new SupabaseGameService("https://p", "ANON", http, () => "A", new MemorySecureStore()); var sync = new SyncCoordinator(svc, svc, svc, TestData.Load(), svc);
            await sync.SyncAsync(Kid(50), Local, Utc);
            Assert.AreEqual(1, http.Calls.Count(c => c.fn == "game_save_sync")); Assert.IsTrue(sync.BackupLocked);
        }

        /// <summary>Çevrimdışı "Yaptım" ve bekleyen alışveriş, öteki cihazın yedeği alınsa da kaybolmaz.</summary>
        [Test]
        public void Alinan_yedege_bu_cihazin_bekleyen_isleri_tasinir()
        {
            var mine = Kid(50, "hat_y"); mine.Tasks.Tasks.Add(new ChildTask { TaskId = "t", Date = "2026-10-19", Status = ChildTaskStatus.ChildDone, DoneLocalTicks = 5 });
            mine.Tasks.Outbox.Add(new OutboxChange { Key = "t|2026-10-19", To = ChildTaskStatus.ChildDone, ClientUtcTicks = 5 }); mine.Wallet.Pending.Add(new Pofi.Logic.Economy.PendingSpend { TxId = "tx", ItemId = "hat_y", Quantity = 1, Amount = 5 });
            var theirs = Kid(50); theirs.Tasks.Tasks.Add(new ChildTask { TaskId = "t", Date = "2026-10-19", Status = ChildTaskStatus.Assigned });
            mine.Tasks.Reasons = new List<ReasonChange> { new ReasonChange { Key = "t|2026-10-19", Reason = "hard" } }; theirs.Tasks.Outbox.Add(new OutboxChange { Key = "t|2026-10-19", To = ChildTaskStatus.DeclinedByChild, ClientUtcTicks = 1 });
            SaveMend.Carry(mine, theirs, true); SaveMend.Carry(mine, theirs, true); Assert.AreEqual(1, theirs.Tasks.Reasons.Count);
            Assert.AreEqual(1, theirs.Tasks.Outbox.Count); Assert.AreEqual(ChildTaskStatus.ChildDone, theirs.Tasks.Find("t|2026-10-19").Status); Assert.AreEqual(1, theirs.Wallet.Pending.Count); Assert.IsTrue(theirs.Inventory.Owns("hat_y"));
        }

        /// <summary>Pazartesi yapılıp günler sonra onaylanan maceranın günü sorulmaya devam eder.</summary>
        [Test]
        public void Onay_bekleyen_maceranin_gunu_sorulur()
        {
            var old = new ChildTask { TaskId = "t", Date = Local.Date.AddDays(-5).ToString("yyyy-MM-dd"), Status = ChildTaskStatus.ChildDone }; var last = Utc.AddHours(-1).Ticks;
            Assert.AreEqual(Local.Date.AddDays(-5), SyncCoordinator.FetchFrom(last, Local, Utc, new[] { old }));
            old.Status = ChildTaskStatus.Approved; Assert.AreEqual(Local.Date.AddDays(-1), SyncCoordinator.FetchFrom(last, Local, Utc, new[] { old }));
            old.Status = ChildTaskStatus.ChildDone; old.Date = Local.Date.AddDays(-90).ToString("yyyy-MM-dd"); Assert.AreEqual(Local.Date.AddDays(-1), SyncCoordinator.FetchFrom(last, Local, Utc, new[] { old }), "üç haftadan eskisi sorulmaz");
        }

        /// <summary>Okunamayan (yeni sürümün ya da bozuk) cihaz kaydının kopyası saklanır; okunabildiği gün geri gelir.</summary>
        [Test]
        public void Okunamayan_cihaz_kaydi_kopyalanir_ve_geri_gelir()
        {
            string spare = null; GameState Open(string main) => SaveMend.Open(main, spare, v => spare = v, () => spare = null);
            var good = SaveCodec.Serialize(Kid(80, "hat_y"), Utc); var newer = good.Replace("\"Schema\":1", "\"Schema\":99"); Assert.AreNotEqual(good, newer);
            Assert.IsNull(Open(newer)); Assert.AreEqual(newer, spare); spare = good;      // sürüm güncellendi, kopya artık okunuyor
            var s = Open(SaveCodec.Serialize(Kid(5, "hat_z"), Utc)); Assert.AreEqual(80, s.Xp.TotalXp); Assert.IsTrue(s.Inventory.Owns("hat_z") && s.Inventory.Owns("hat_y"));
            Assert.AreEqual(good, spare, "ana kayda yazıldığı görülmeden kopya silinmez");
            Assert.AreEqual(80, Open(SaveCodec.Serialize(s, Utc)).Xp.TotalXp); Assert.IsNull(spare, "ana kayıt kopya kadar ileride: kopya artık gereksiz");
            spare = newer; Assert.IsNull(Open("{bozuk")); Assert.AreEqual(newer, spare, "yeni sürümün kaydının üstüne bozuk kayıt yazılmaz"); spare = null;
            Assert.AreEqual(5, Open(SaveCodec.Serialize(Kid(5), Utc)).Xp.TotalXp); Assert.IsNull(Open(null));
        }

        /// <summary>Ötekinin ödemesi bitmemiş alışverişi ödemesiyle birlikte gelir: eşya bedava kalmaz (Astra incelemesi, 28 Aralık 2026).</summary>
        [Test]
        public void Oteki_cihazin_bekleyen_odemesi_esyayla_gelir()
        {
            var other = Kid(10, "hat_y"); other.Wallet.Pending.Add(new PendingSpend { TxId = "tx1", ItemId = "hat_y", Quantity = 1 });
            var mine = Kid(10); SaveMend.Carry(other, mine, false); SaveMend.Carry(other, mine, false);
            Assert.IsTrue(mine.Inventory.Owns("hat_y")); Assert.AreEqual(1, mine.Wallet.Pending.Count(p => p.TxId == "tx1"));
        }

        /// <summary>Onarım beklerken alınan görev ödülü ve açılan sandık yedekle birleşir, yeniden alınamaz.</summary>
        [Test]
        public void Onarilan_gunluk_gorevlerde_alinan_odul_kalir()
        {
            var s = Kid(1); s.MendParts = nameof(GameState.DailyQuests); s.DailyQuests.Day = 7; s.DailyQuests.Ids.Add("a"); s.DailyQuests.Claimed.Add("a"); s.DailyQuests.ChestOpened = true;
            var old = Kid(1); old.DailyQuests.Day = 7; old.DailyQuests.Ids.Add("a"); SaveMend.From(s, old);
            Assert.IsTrue(s.DailyQuests.ChestOpened && s.DailyQuests.Claimed.Contains("a"));
            s.MendParts = nameof(GameState.DailyQuests); s.DailyQuests.Day = 8; SaveMend.From(s, old); Assert.AreEqual(8, s.DailyQuests.Day, "yeni günün listesi eskisiyle değişmez");
        }

        /// <summary>Ağ yokken kapatılan bildirimin anahtarı sunucu silene kadar sırada kalır; izin sorusu yanıtsız kaldıysa izin verilmiş sayılmaz.</summary>
        [Test]
        public async Task Bildirim_anahtari_silinene_kadar_beklenir()
        {
            var status = 0; var calls = 0; var token = new string('a', 64);
            var svc = new SupabaseGameService("https://p", "ANON", new Http { ServerClock = true, Handler = (fn, a) => { calls++; return R(status, "true"); } }, () => "A", new MemorySecureStore());
            var st = new Pofi.Logic.App.ChildPushState { Allowed = true, Token = token };
            Pofi.Logic.App.ChildPush.Refuse(st); Pofi.Logic.App.ChildPush.Forget(st); Pofi.Logic.App.ChildPush.Forget(st); Pofi.Logic.App.ChildPush.Forget(null);
            Assert.IsNull(st.Token); Assert.AreEqual(1, st.Drop.Count);
            foreach (var s in new[] { 0, 500, 401, 429 }) { status = s; Assert.IsFalse(await Pofi.Logic.App.ChildPush.DropAsync(st, svc)); Assert.AreEqual(1, st.Drop.Count, "yanıt " + s); }
            status = 200; Assert.IsTrue(await Pofi.Logic.App.ChildPush.DropAsync(st, svc)); Assert.AreEqual(0, st.Drop.Count); Assert.AreEqual(5, calls);
            Assert.IsFalse(await Pofi.Logic.App.ChildPush.DropAsync(st, svc)); Assert.IsFalse(await Pofi.Logic.App.ChildPush.DropAsync(st, null)); Assert.AreEqual(5, calls);

            var ask = new Pofi.Logic.App.ChildPushState { Known = true }; Pofi.Logic.App.ChildPush.Unanswered(ask); Assert.IsFalse(ask.Allowed); Assert.IsFalse(ask.Known);
            Assert.IsTrue(Pofi.Logic.App.ChildPush.Check(ask, null)); Assert.IsTrue(ask.Allowed, "izin geç verilmiş"); Assert.IsFalse(ask.Unsure);
            var never = new Pofi.Logic.App.ChildPushState(); Assert.IsTrue(Pofi.Logic.App.ChildPush.Check(never, null)); Assert.IsFalse(never.Allowed, "cihazda izin açık olsa da çocuğa sorulmadıysa sorulur");
        }

        /// <summary>Ekranda çizilen mektuplar en eski okunmamıştan başlar; sayılan ödül isteği kayıtta kalır.</summary>
        [Test]
        public void Okunmamis_eski_mektup_da_cizilir()
        {
            var all = Enumerable.Range(0, 100).Select(i => new Pofi.Logic.Mail.MailMessage { Id = "m" + i }).ToList();
            foreach (var m in all) { m.Sender = "parent"; m.ReadAt = Utc; }
            Assert.AreEqual(60, Pofi.Logic.Mail.MailBox.Shown(all).Count); all[90].ReadAt = null; Assert.AreEqual(60, Pofi.Logic.Mail.MailBox.Shown(all).Count);
            all[12].ReadAt = null; Assert.AreEqual("m12", Pofi.Logic.Mail.MailBox.Shown(all)[0].Id); Assert.AreEqual(0, Pofi.Logic.Mail.MailBox.Shown(new List<Pofi.Logic.Mail.MailMessage>()).Count);
            var s = Kid(1); s.Rewards = new Pofi.Logic.Rewards.RewardBook(); Assert.IsTrue(s.Rewards.CountOnce("r1"));
            Assert.IsFalse(SaveCodec.Deserialize(SaveCodec.Serialize(s, Utc)).Rewards.CountOnce("r1"), "oyun kapanıp açılsa da aynı istek yeniden sayılmaz");
        }

        /// <summary>Yarım gelen yanıt "bakiye 0", "ödül yok", "mektup yok" sayılmaz.</summary>
        [Test]
        public async Task Yarim_yanit_bos_sayilmaz()
        {
            string me = "{\"age_band\":\"A\"}", list = "[{\"id\":";
            var svc = new SupabaseGameService("https://p", "ANON", new Http { ServerClock = true, Handler = (fn, a) => R(200, fn.Contains("child_me") && !fn.Contains("messages") ? me : list) }, () => "A", new MemorySecureStore());
            Assert.ThrowsAsync<OperationCanceledException>(() => svc.GetBalancesAsync()); Assert.ThrowsAsync<OperationCanceledException>(() => svc.GetAsync());
            Assert.IsNull(await svc.MessagesAsync()); list = "[]"; Assert.AreEqual(0, (await svc.MessagesAsync()).Count);
            me = "{\"balance\":12}"; Assert.AreEqual(12, (await svc.GetBalancesAsync()).Coins);
        }

        /// <summary>Otel ya da okul ağının giriş sayfası "gönderildi" sayılmaz.</summary>
        [Test]
        public async Task Giris_sayfasi_basari_sayilmaz()
        {
            var svc = new SupabaseGameService("https://p", "ANON", new Http { ServerClock = true, Handler = (fn, a) => R(200, "<html>Giriş yap</html>") }, () => "A", new MemorySecureStore());
            Assert.IsFalse((await svc.RequestAsync("r", 1)).Ok); Assert.IsFalse((await svc.SendAsync("text", "merhaba")).Ok);
            var s = Kid(1); s.Tasks.Outbox.Add(new OutboxChange { Key = "t|2026-10-19", To = ChildTaskStatus.ChildDone });
            Assert.IsTrue((await new SyncCoordinator(svc, svc, svc, TestData.Load(), svc).SyncAsync(s, Local, Utc)).Offline); Assert.AreEqual(1, s.Tasks.Outbox.Count);
        }

        /// <summary>Okul filtresinin engel sayfası (403, 404, 451) harcamayı ve "Yaptım"ı reddedilmiş saymaz: iş kuyrukta bekler (güvenlik turu, 28 Aralık 2026).</summary>
        [TestCase(302)] [TestCase(403)] [TestCase(404)] [TestCase(451)] [TestCase(511)]
        public async Task Engel_sayfasi_bekleyen_isi_dusurmez(int status)
        {
            var svc = new SupabaseGameService("https://p", "ANON", new Http { ServerClock = true, Handler = (fn, a) => R(status, "\n<!DOCTYPE html><html>Bu site engellendi</html>") }, () => "A", new MemorySecureStore());
            Assert.AreEqual(ServiceError.Network, (await svc.SpendAsync("tx", "food_apple", 1)).Error);
            Assert.AreEqual(ServiceError.Network, await svc.SetStatusAsync("t|2026-10-19", ChildTaskStatus.ChildDone));
            Assert.AreEqual(ServiceError.Network, await svc.SetDeclineReasonAsync("t|2026-10-19", DeclineReasons.All[0]));
            Assert.AreEqual(ServiceError.Network, await svc.UnregisterPushTokenAsync(new string('a', 64)));
            Assert.AreEqual("network", (await svc.RequestAsync("r", 1)).Error);
            var s = Kid(1); s.Tasks.Outbox.Add(new OutboxChange { Key = "t|2026-10-19", To = ChildTaskStatus.ChildDone });
            Assert.IsTrue((await new SyncCoordinator(svc, svc, svc, TestData.Load(), svc).SyncAsync(s, Local, Utc)).Offline); Assert.AreEqual(1, s.Tasks.Outbox.Count);
        }
    }
}
