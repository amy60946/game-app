using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Pofi.Logic.Profile;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Supabase;

namespace Pofi.Tests.Logic
{
    public class SupabaseAuthTests
    {
        private sealed class FakeHttp : IHttp
        {
            public readonly List<(string method, string url, string body, IDictionary<string, string> headers)> Calls =
                new List<(string, string, string, IDictionary<string, string>)>();
            public Func<string, string, HttpReply> Handler = (m, u) => new HttpReply { Status = 404, Body = "{}" };

            public Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                Calls.Add((method, url, body, headers));
                return Task.FromResult(Handler(method, url));
            }
        }

        private const string Session = "{\"access_token\":\"AT\",\"refresh_token\":\"RT\",\"user\":{\"id\":\"u1\"}}";

        [Test]
        public void Code_login_creates_anonymous_session_redeems_and_stores_refresh_token()
        {
            var http = new FakeHttp
            {
                Handler = (m, u) => u.EndsWith("/auth/v1/signup") ? new HttpReply { Status = 200, Body = Session }
                    : u.EndsWith("/rpc/redeem_child_code") ? new HttpReply { Status = 200, Body = "{\"child_id\":\"c1\",\"family_id\":\"f\",\"name\":\"Nazlı\",\"avatar\":\"flamingo\",\"age_band\":\"B\"}" }
                    : new HttpReply { Status = 404 }
            };
            var store = new MemorySecureStore();
            var auth = new SupabaseAuthService("https://x.supabase.co/", "ANON", http, store);
            var r = auth.SignInWithCodeAsync(" ab12cd ").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(AgeBand.B, r.Session.AgeBand);
            Assert.AreEqual("RT", store.Get(SupabaseAuthService.RefreshKey));
            Assert.AreEqual("{\"p_code\":\"AB12CD\"}", http.Calls[1].body);
            Assert.AreEqual("Bearer AT", http.Calls[1].headers["Authorization"]);
            Assert.AreEqual("ANON", http.Calls[0].headers["apikey"]);
        }

        [Test]
        public void Missing_age_band_defaults_to_safest_band()
        {
            var http = new FakeHttp
            {
                Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session }
                    : new HttpReply { Status = 200, Body = "{\"child_id\":\"c1\",\"name\":\"N\",\"avatar\":\"kedi\"}" }
            };
            var r = new SupabaseAuthService("https://x", "K", http, new MemorySecureStore()).SignInWithCodeAsync("ABCDEF").Result;
            Assert.AreEqual(AgeBand.A, r.Session.AgeBand);
        }

        [Test]
        public void Invalid_code_and_network_errors_are_friendly()
        {
            var http = new FakeHttp { Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session } : new HttpReply { Status = 400, Body = "{}" } };
            var auth = new SupabaseAuthService("https://x", "K", http, new MemorySecureStore());
            Assert.AreEqual(AuthErrorKind.InvalidCode, auth.SignInWithCodeAsync("ZZZZZZ").Result.Error);
            Assert.AreEqual(AuthErrorKind.InvalidCode, auth.SignInWithCodeAsync("ZZ").Result.Error, "biçim hatası sunucuya gitmez");
            AuthErrorKind Reason(string reason) => new SupabaseAuthService("https://x", "K", new FakeHttp { Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session }
                : new HttpReply { Status = 400, Body = "{\"error\":\"invalid_code\",\"reason\":\"" + reason + "\"}" } }, new MemorySecureStore()).SignInWithCodeAsync("ABCDEF").Result.Error;
            Assert.AreEqual(AuthErrorKind.CodeExpired, Reason("expired"), "kodun süresi doldu (15 dk)");
            Assert.AreEqual(AuthErrorKind.CodeUsed, Reason("used"));
            Assert.AreEqual(AuthErrorKind.InvalidCode, Reason("not_found"));
            var limited = new SupabaseAuthService("https://x", "K", new FakeHttp { Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session } : new HttpReply { Status = 429, Body = "{\"error\":\"too_many_attempts\"}" } }, new MemorySecureStore());
            Assert.AreEqual(AuthErrorKind.Throttled, limited.SignInWithCodeAsync("ABCDEF").Result.Error, "sunucu deneme sınırı");
            var offline = new SupabaseAuthService("https://x", "K", new FakeHttp { Handler = (m, u) => new HttpReply { Status = 0 } }, new MemorySecureStore());
            Assert.AreEqual(AuthErrorKind.Network, offline.SignInWithCodeAsync("ABCDEF").Result.Error);
        }

        [Test]
        public void Restore_works_offline_and_detects_revocation_online()
        {
            var store = new MemorySecureStore();
            store.Set(SupabaseAuthService.RefreshKey, "RT");
            store.Set(SupabaseAuthService.ChildKey, "{\"ChildId\":\"c1\",\"Name\":\"N\",\"Avatar\":\"kedi\",\"AgeBand\":\"C\"}");
            var offline = new SupabaseAuthService("https://x", "K", new FakeHttp { Handler = (m, u) => new HttpReply { Status = 0 } }, store);
            Assert.AreEqual(AgeBand.C, offline.RestoreAsync().Result.AgeBand, "çevrimdışıyken de oyun açılır");

            var http = new FakeHttp
            {
                Handler = (m, u) => u.Contains("refresh_token") ? new HttpReply { Status = 200, Body = Session }
                    : u.Contains("/children") ? new HttpReply { Status = 200, Body = "[]" } : new HttpReply { Status = 404 }
            };
            var online = new SupabaseAuthService("https://x", "K", http, store);
            Assert.IsNotNull(online.RestoreAsync().Result);
            Assert.AreEqual(AuthErrorKind.Revoked, online.ValidateAsync().Result);
            online.SignOutAsync().Wait();
            Assert.IsNull(store.Get(SupabaseAuthService.RefreshKey));
        }
    
        // ---- Denetim: geçici hata oturumu kapatmaz, kod denemesi sayılmaz, kalıcı ret giriş ekranına döner

        private const string Redeem = "{\"child_id\":\"c1\",\"family_id\":\"f\",\"name\":\"N\",\"avatar\":\"kedi\",\"age_band\":\"B\"}";

        private static MemorySecureStore SignedInStore()
        {
            var http = new FakeHttp
            {
                Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session }
                    : u.EndsWith("/rpc/redeem_child_code") ? new HttpReply { Status = 200, Body = Redeem }
                    : new HttpReply { Status = 404 }
            };
            var store = new MemorySecureStore();
            Assert.IsTrue(new SupabaseAuthService("https://x", "K", http, store).SignInWithCodeAsync("ABCDEF").Result.Ok);
            return store;
        }

        /// <summary>Cihazdaki çocuk bilgisi bozuksa ya da yanıt okunamıyorsa açılış yarıda kalmaz (27 Aralık 2026 denetimi).</summary>
        [Test]
        public void Bozuk_oturum_bilgisi_acilisi_durdurmaz()
        {
            var store = SignedInStore(); var page = new FakeHttp { Handler = (m, u) => new HttpReply { Status = 200, Body = "<html>" } };
            Assert.IsNotNull(new SupabaseAuthService("https://x", "K", page, store).RestoreAsync().Result, "okunamayan yanıt: çevrimdışı gibi");
            store.Set(SupabaseAuthService.ChildKey, "{yarım"); Assert.IsNull(new SupabaseAuthService("https://x", "K", page, store).RestoreAsync().Result);
        }

        [TestCase(408, true)]
        [TestCase(429, true)]
        [TestCase(503, true)]
        [TestCase(400, false)]
        [TestCase(401, false)]
        [TestCase(403, false)]
        public void Restore_only_ends_session_on_400_401_403(int status, bool keeps)
        {
            var store = SignedInStore();
            var http = new FakeHttp { Handler = (m, u) => new HttpReply { Status = status, Body = "{}" } };
            var s = new SupabaseAuthService("https://x", "K", http, store).RestoreAsync().Result;
            Assert.AreEqual(keeps, s != null);
        }

        [TestCase(500)]
        [TestCase(503)]
        [TestCase(401)]
        public void Server_or_token_error_on_code_is_network_and_not_counted(int status)
        {
            var http = new FakeHttp
            {
                Handler = (m, u) => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session }
                    : new HttpReply { Status = status, Body = "{}" }
            };
            var auth = new SupabaseAuthService("https://x", "K", http, new MemorySecureStore());
            for (var i = 0; i < 15; i++)
                Assert.AreEqual(AuthErrorKind.Network, auth.SignInWithCodeAsync("ABCDEF").Result.Error, "deneme sayılmaz, kilitlenmez");
        }

        [Test]
        public void Permanently_rejected_refresh_ends_session_for_login()
        {
            var store = SignedInStore();
            var refreshOk = true;
            var http = new FakeHttp
            {
                Handler = (m, u) => u.Contains("grant_type=refresh_token")
                    ? (refreshOk ? new HttpReply { Status = 200, Body = Session } : new HttpReply { Status = 400, Body = "{\"error\":\"invalid_grant\"}" })
                    : new HttpReply { Status = 401, Body = "{}" }
            };
            var now = DateTime.UtcNow;
            var auth = new SupabaseAuthService("https://x", "K", http, store, () => now);
            Assert.IsNotNull(auth.RestoreAsync().Result);
            refreshOk = false;
            now = now.AddHours(2);   // erişim anahtarı eskidi
            Assert.IsFalse(auth.EnsureFreshAsync().Result);
            Assert.IsTrue(auth.RefreshRejected);
            Assert.AreEqual(AuthErrorKind.SessionEnded, auth.ValidateAsync().Result);
        }

        private sealed class GateHttp : IHttp
        {
            public TaskCompletionSource<HttpReply> Gate;
            public Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct) =>
                Gate != null ? Gate.Task : Task.FromResult(new HttpReply { Status = 200, Body = Session });
        }

        [Test]
        public async Task Late_refresh_of_old_session_does_not_overwrite_new_login()
        {
            var store = SignedInStore();
            var now = DateTime.UtcNow;
            var http = new GateHttp();
            var auth = new SupabaseAuthService("https://x", "K", http, store, () => now);
            Assert.IsNotNull(await auth.RestoreAsync());
            now = now.AddHours(2);
            http.Gate = new TaskCompletionSource<HttpReply>();
            var refresh = auth.EnsureFreshAsync();          // A'nın yenilemesi ağda bekliyor
            store.Set(SupabaseAuthService.RefreshKey, "RT_B"); // bu arada B girdi
            http.Gate.SetResult(new HttpReply { Status = 200, Body = Session });
            Assert.IsFalse(await refresh);
            Assert.AreEqual("RT_B", store.Get(SupabaseAuthService.RefreshKey), "B'nin anahtarı ezilmez");
        }
}
}
