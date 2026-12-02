using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// "Yapamam" nedeni (ortak rapor.md Karar 12; veritabani.md completions.decline_reason, child_set_decline_reason):
    /// önce durum ('declined'), sonra neden; geçilirse hiç çağrılmaz; yalnız çocuğun o günkü "Yapamam" kaydına.
    /// </summary>
    public class DeclineReasonTests
    {
        private static readonly DateTime Local = new DateTime(2026, 12, 2, 17, 0, 0);
        private static readonly DateTime Utc = new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc);
        private const string Day = "2026-12-02";

        private static (MockBackend server, SyncCoordinator sync, GameState s, string key) Setup()
        {
            var data = TestData.Load();
            var server = new MockBackend(data);
            var t = server.ParentAssign("t1", Day, "Odanı topla", 10);
            var sync = new SyncCoordinator(server, server, server, data);
            var s = GameState.NewFor("child_a", Utc);
            s.PetId = "pet_13"; s.PetName = "Okti";
            return (server, sync, s, t.Key);
        }

        [Test]
        public void Neden_degerleri_sunucudakiyle_ayni()
        {
            CollectionAssert.AreEqual(new[] { "hard", "no_time", "did_not_want", "other" }, DeclineReasons.All);
            Assert.IsFalse(DeclineReasons.Valid(null));
            Assert.IsFalse(DeclineReasons.Valid("lazy"));
        }

        [Test]
        public async Task Once_durum_sonra_neden_gider()
        {
            var (server, sync, s, key) = Setup();
            await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual(ChangeResult.Ok, s.Tasks.Mark(key, ChildTaskStatus.DeclinedByChild, Local, Utc));
            Assert.IsTrue(s.Tasks.SetDeclineReason(key, DeclineReasons.Hard));
            Assert.IsEmpty(s.Tasks.ReasonsToSend(), "durum henüz gitmedi: neden bekler");

            await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual("hard", server.DeclineReasonLog[key]);
            Assert.IsEmpty(s.Tasks.Reasons, "yazılan neden kuyruktan düşer");
            Assert.AreEqual(DeclineReasons.Hard, s.Tasks.Find(key).DeclineReason, "cihazdaki seçim birleştirmede korunur");
        }

        [Test]
        public async Task Neden_durumdan_sonra_secilirse_sonraki_esitlemede_gider_ve_degisirse_guncellenir()
        {
            var (server, sync, s, key) = Setup();
            await sync.SyncAsync(s, Local, Utc);
            s.Tasks.Mark(key, ChildTaskStatus.DeclinedByChild, Local, Utc);
            await sync.SyncAsync(s, Local, Utc);                       // "Yapamam" gitti, neden henüz seçilmedi
            Assert.IsFalse(server.DeclineReasonLog.ContainsKey(key), "geçilirse / seçilmezse hiç çağrılmaz (neden boş kalır)");

            Assert.IsTrue(s.Tasks.SetDeclineReason(key, DeclineReasons.NoTime));
            await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual("no_time", server.DeclineReasonLog[key]);

            Assert.IsTrue(s.Tasks.SetDeclineReason(key, DeclineReasons.Other));
            Assert.AreEqual(1, s.Tasks.Reasons.Count, "aynı görev için tek satır");
            await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual("other", server.DeclineReasonLog[key], "neden değişirse aynı kayıt güncellenir");
        }

        [Test]
        public async Task Cevrimdisi_secilen_neden_ag_gelince_gider()
        {
            var (server, sync, s, key) = Setup();
            await sync.SyncAsync(s, Local, Utc);
            server.Offline = true;
            s.Tasks.Mark(key, ChildTaskStatus.DeclinedByChild, Local, Utc);
            s.Tasks.SetDeclineReason(key, DeclineReasons.DidNotWant);
            Assert.IsTrue((await sync.SyncAsync(s, Local, Utc)).Offline);
            Assert.AreEqual(1, s.Tasks.Reasons.Count, "ağ yokken neden kuyrukta bekler");
            server.Offline = false;
            await sync.SyncAsync(s, Local, Utc);
            Assert.AreEqual("did_not_want", server.DeclineReasonLog[key]);
        }

        [Test]
        public async Task Geri_alinan_ya_da_Yaptim_denen_gorevin_nedeni_gonderilmez()
        {
            var (server, sync, s, key) = Setup();
            await sync.SyncAsync(s, Local, Utc);
            s.Tasks.Mark(key, ChildTaskStatus.DeclinedByChild, Local, Utc);
            s.Tasks.SetDeclineReason(key, DeclineReasons.Hard);
            s.Tasks.Mark(key, ChildTaskStatus.Assigned, Local, Utc);   // geri al
            Assert.IsEmpty(s.Tasks.Reasons);
            Assert.IsNull(s.Tasks.Find(key).DeclineReason);
            await sync.SyncAsync(s, Local, Utc);
            Assert.IsFalse(server.DeclineReasonLog.ContainsKey(key));

            Assert.IsFalse(s.Tasks.SetDeclineReason(key, DeclineReasons.Hard), "\"Yapamam\" olmayan göreve neden yazılmaz");
            Assert.IsFalse(s.Tasks.SetDeclineReason("yok|" + Day, DeclineReasons.Hard));
        }

        [Test]
        public void Gecersiz_neden_yazilmaz()
        {
            var board = new TaskBoard { Tasks = { new ChildTask { TaskId = "a", Date = Day, Status = ChildTaskStatus.DeclinedByChild } } };
            Assert.IsFalse(board.SetDeclineReason("a|" + Day, "tembel"));
            Assert.IsFalse(board.SetDeclineReason("a|" + Day, null));
            Assert.IsEmpty(board.Reasons);
        }

        // ---- gerçek sunucu çağrısı (ortak child_set_decline_reason(p_task_id, p_date, p_reason)) ----

        private sealed class FakeHttp : IHttp
        {
            public Func<string, JObject, HttpReply> Handler;
            public readonly List<(string fn, JObject args)> Calls = new List<(string, JObject)>();
            public Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                var fn = url.Substring(url.LastIndexOf('/') + 1);
                var args = string.IsNullOrEmpty(body) ? new JObject() : JObject.Parse(body);
                Calls.Add((fn, args));
                return Task.FromResult(Handler(fn, args));
            }
        }

        private static SupabaseGameService Svc(FakeHttp http) =>
            new SupabaseGameService("https://p.supabase.co/", "ANON", http, () => "TOKEN", new MemorySecureStore());

        [Test]
        public async Task Sunucu_cagrisi_sozlesmedeki_adlarla_gider()
        {
            var http = new FakeHttp { Handler = (fn, args) => new HttpReply { Status = 204, Body = "" } };
            Assert.AreEqual(ServiceError.None, await Svc(http).SetDeclineReasonAsync("t1|" + Day, DeclineReasons.NoTime));
            var call = http.Calls.Single();
            Assert.AreEqual("child_set_decline_reason", call.fn);
            Assert.AreEqual("t1", (string)call.args["p_task_id"]);
            Assert.AreEqual(Day, (string)call.args["p_date"]);
            Assert.AreEqual("no_time", (string)call.args["p_reason"]);
        }

        [Test]
        public async Task Sunucu_reddederse_kalici_ag_yoksa_gecici()
        {
            var http = new FakeHttp { Handler = (fn, args) => new HttpReply { Status = 400, Body = @"{""message"":""Yapamam kaydı bulunamadı""}" } };
            Assert.AreEqual(ServiceError.Rejected, await Svc(http).SetDeclineReasonAsync("t1|" + Day, DeclineReasons.Hard));
            http.Handler = (fn, args) => new HttpReply { Status = 0, Body = "" };
            Assert.AreEqual(ServiceError.Network, await Svc(http).SetDeclineReasonAsync("t1|" + Day, DeclineReasons.Hard));
            http.Handler = (fn, args) => new HttpReply { Status = 503, Body = "" };
            Assert.AreEqual(ServiceError.Network, await Svc(http).SetDeclineReasonAsync("t1|" + Day, DeclineReasons.Hard));
            var before = http.Calls.Count;
            Assert.AreEqual(ServiceError.Rejected, await Svc(http).SetDeclineReasonAsync("t1|" + Day, "tembel"), "geçersiz neden sunucuya gitmez");
            Assert.AreEqual(before, http.Calls.Count);
        }
    }
}
