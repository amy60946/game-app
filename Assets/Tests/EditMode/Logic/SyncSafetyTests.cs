using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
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
            public readonly TaskCompletionSource<bool> Release = new TaskCompletionSource<bool>();
            public readonly TaskCompletionSource<bool> Held = new TaskCompletionSource<bool>();
            public readonly List<(string fn, string body, string auth)> Calls = new List<(string, string, string)>();

            public async Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                headers.TryGetValue("Authorization", out var auth);
                var fn = url.Substring(url.LastIndexOf('/') + 1);
                Calls.Add((fn, body, auth));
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
    }
}
