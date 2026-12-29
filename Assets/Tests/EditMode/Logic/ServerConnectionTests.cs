using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using Pofi.Logic.Profile;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>M4: sunucu ayarı, deneme/gerçek kod yönlendirmesi, anahtar yenileme ve kayıt yedeğinden geri yükleme.</summary>
    public class ServerConnectionTests
    {
        private sealed class FakeHttp : IHttp
        {
            public readonly List<string> Urls = new List<string>();
            /// <summary>Sunucu zamanlı yedek işlevleri (game_save_read/sync) bu sahte sunucuda yok sayılır; true ise Handler yanıtlar.</summary>
            public bool ServerClock;
            public Func<string, HttpReply> Handler = u => new HttpReply { Status = 404, Body = "{}" };
            /// <summary>Çıkış yanıtı bekletilir (yavaş ağ).</summary>
            public TaskCompletionSource<HttpReply> Logout;
            public Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                Urls.Add(url); if (Logout != null && url.Contains("/logout")) return Logout.Task;
                if (!ServerClock && (url.EndsWith("/game_save_read") || url.EndsWith("/game_save_sync")))
                    return Task.FromResult(new HttpReply { Status = 404, Body = "{\"code\":\"PGRST202\"}" });
                return Task.FromResult(Handler(url));
            }
        }

        private static string Jwt(string role)
        {
            string B64(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            return B64("{\"alg\":\"HS256\"}") + "." + B64("{\"iss\":\"supabase\",\"role\":\"" + role + "\"}") + ".imza";
        }

        private DateTime _now = new DateTime(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

        private const string Session = "{\"access_token\":\"AT\",\"refresh_token\":\"RT\",\"expires_in\":3600,\"user\":{\"id\":\"u1\"}}";
        private const string Redeemed = "{\"child_id\":\"c-real\",\"family_id\":\"f\",\"name\":\"Efe\",\"avatar\":\"kedi\",\"age_band\":\"B\"}";

        private static FakeHttp ServerOk() => new FakeHttp
        {
            Handler = u => u.EndsWith("/signup") || u.Contains("refresh_token") ? new HttpReply { Status = 200, Body = Session }
                : u.EndsWith("/rpc/redeem_child_code") ? new HttpReply { Status = 200, Body = Redeemed }
                : new HttpReply { Status = 404, Body = "{}" }
        };

        // ------------------------------------------------------------ ayar

        [Test]
        public void Empty_or_broken_config_means_mock()
        {
            Assert.IsFalse(ServerConfig.Parse(null).IsConfigured);
            Assert.IsFalse(ServerConfig.Parse("{ bozuk").IsConfigured);
            Assert.IsFalse(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"\"}").IsConfigured);
            Assert.IsFalse(ServerConfig.Parse("{\"url\":\"http://p.supabase.co\",\"publishableKey\":\"sb_publishable_x\"}").IsConfigured, "https şart");
            var ok = ServerConfig.Parse("{\"url\":\" https://p.supabase.co \",\"publishableKey\":\"sb_publishable_abc\"}");
            Assert.IsTrue(ok.IsConfigured);
            Assert.AreEqual("https://p.supabase.co", ok.Url);
            Assert.IsTrue(ok.DemoCodes, "deneme kodları varsayılan açık");
            Assert.IsFalse(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"sb_publishable_abc\",\"demoCodes\":false}").DemoCodes,
                "mağaza derlemesi (tools/ci/server-config.sh STORE_BUILD) deneme kodlarını kapatır");
        }

        [Test]
        public void Secret_keys_are_never_accepted()
        {
            Assert.IsTrue(ServerConfig.LooksSecret("sb_secret_abc"));
            Assert.IsTrue(ServerConfig.LooksSecret(Jwt("service_role")));
            Assert.IsFalse(ServerConfig.LooksSecret(Jwt("anon")));
            Assert.IsFalse(ServerConfig.LooksSecret("sb_publishable_abc"));
            Assert.IsFalse(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"" + Jwt("service_role") + "\"}").IsConfigured);
            Assert.IsTrue(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"" + Jwt("anon") + "\"}").IsConfigured);
        }

        // ------------------------------------------------------------ yönlendirme

        [Test]
        public async Task Demo_codes_go_to_mock_real_codes_go_to_server()
        {
            var store = new MemorySecureStore();
            var http = ServerOk();
            var router = new RoutedAuthService(new MockAuthService(store, () => _now),
                new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now), store);

            var demo = await router.SignInWithCodeAsync("a1a1a1");
            Assert.IsTrue(demo.Ok);
            Assert.IsTrue(router.IsMock);
            Assert.AreEqual(0, http.Urls.Count, "deneme kodu sunucuya gitmez");

            var real = await router.SignInWithCodeAsync("XK7P2Q");
            Assert.IsTrue(real.Ok);
            Assert.IsTrue(router.IsServer);
            Assert.AreEqual("c-real", real.Session.ChildId);
            Assert.IsNull(store.Get(MockAuthService.SessionKey), "eski deneme oturumu kapandı");

            // Uygulama yeniden açılır: kod tekrar sorulmaz, gerçek oturum geri gelir.
            var again = new RoutedAuthService(new MockAuthService(store, () => _now),
                new SupabaseAuthService("https://p.supabase.co", "K", ServerOk(), store, () => _now), store);
            var restored = await again.RestoreAsync();
            Assert.AreEqual("c-real", restored.ChildId);
            Assert.AreEqual(AgeBand.B, restored.AgeBand);
            Assert.IsTrue(again.IsServer);
        }

        /// <summary>Çıkış yanıtı beklenirken yeni kodla girilirse yeni oturumun yolu silinmez, uygulama yeniden açılınca oturum durur (27 Aralık 2026 denetimi).</summary>
        [Test]
        public async Task Geciken_cikis_yeni_oturumu_silmez()
        {
            var store = new MemorySecureStore(); var http = ServerOk(); http.Logout = new TaskCompletionSource<HttpReply>();
            RoutedAuthService New() => new RoutedAuthService(new MockAuthService(store, () => _now), new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now), store);
            var router = New(); Assert.IsTrue((await router.SignInWithCodeAsync("XK7P2Q")).Ok);
            var leaving = router.SignOutAsync(); Assert.IsTrue((await router.SignInWithCodeAsync("XK7P2Q")).Ok);
            http.Logout.SetResult(new HttpReply { Status = 204 }); await leaving;
            Assert.IsTrue(router.IsServer); Assert.IsNotNull(await New().RestoreAsync(), "yeniden açılınca kod sorulmaz");
        }

        [Test]
        public async Task Demo_code_does_not_wipe_the_real_family_session()
        {
            var store = new MemorySecureStore();
            var router = new RoutedAuthService(new MockAuthService(store, () => _now),
                new SupabaseAuthService("https://p.supabase.co", "K", ServerOk(), store, () => _now), store);
            await router.SignInWithCodeAsync("XK7P2Q");
            var token = store.Get(SupabaseAuthService.RefreshKey);
            Assert.IsNotNull(token);
            Assert.IsTrue((await router.SignInWithCodeAsync("A1A1A1")).Ok);
            Assert.AreEqual(token, store.Get(SupabaseAuthService.RefreshKey), "güvenlik M3: aile bağlantısı kopmaz");
        }

        [Test]
        public async Task Without_server_everything_is_mock_and_old_sessions_restore()
        {
            var store = new MemorySecureStore();
            var mock = new MockAuthService(store, () => _now);
            await mock.SignInWithCodeAsync("B2B2B2");     // M4 öncesi kurulum: yalnız sahte oturum kayıtlı

            var router = new RoutedAuthService(new MockAuthService(store, () => _now), null, store);
            Assert.AreEqual("child_b", (await router.RestoreAsync()).ChildId);
            Assert.IsTrue(router.IsMock);
            Assert.IsTrue(router.DemoCodesEnabled);
            Assert.AreEqual(AuthErrorKind.InvalidCode, (await router.SignInWithCodeAsync("XK7P2Q")).Error);
        }

        [Test]
        public async Task Demo_codes_can_be_disabled_for_real_builds()
        {
            var store = new MemorySecureStore();
            var http = new FakeHttp { Handler = u => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session } : new HttpReply { Status = 400, Body = "{}" } };
            var router = new RoutedAuthService(new MockAuthService(store, () => _now),
                new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now), store, demoCodes: false);
            Assert.IsFalse(router.DemoCodesEnabled);
            Assert.AreEqual(AuthErrorKind.InvalidCode, (await router.SignInWithCodeAsync("A1A1A1")).Error);
            Assert.IsTrue(http.Urls.Any(u => u.EndsWith("/rpc/redeem_child_code")), "kod sunucuya gitti");
        }

        /// <summary>Denemeden mağaza sürümüne geçen telefonda deneme oturumu açılmaz; saklı gerçek aile oturumu varsa o açılır (29 Aralık 2026).</summary>
        [Test]
        public async Task Magaza_surumu_denemeden_kalan_oturumu_acmaz()
        {
            RoutedAuthService New(ISecureStore st, bool demo) => new RoutedAuthService(new MockAuthService(st, () => _now), new SupabaseAuthService("https://p.supabase.co", "K", ServerOk(), st, () => _now), st, demo);
            var store = new MemorySecureStore(); Assert.IsTrue((await New(store, true).SignInWithCodeAsync("B2B2B2")).Ok);
            Assert.IsNotNull(await New(store, true).RestoreAsync(), "deneme sürümünde deneme oturumu sürer");
            var shop = New(store, false); Assert.IsNull(await shop.RestoreAsync(), "mağaza sürümünde giriş ekranı açılır");
            Assert.IsFalse(shop.IsMock); Assert.IsNull(store.Get(MockAuthService.SessionKey), "deneme oturumu kapandı");
            Assert.IsTrue((await shop.SignInWithCodeAsync("XK7P2Q")).Ok); Assert.IsTrue(shop.IsServer, "gerçek kodla girilir");

            store = new MemorySecureStore(); var family = New(store, true); Assert.IsTrue((await family.SignInWithCodeAsync("XK7P2Q")).Ok); Assert.IsTrue((await family.SignInWithCodeAsync("A1A1A1")).Ok);
            shop = New(store, false); var back = await shop.RestoreAsync(); Assert.IsNotNull(back, "aile bağlantısı durur, kod yeniden sorulmaz"); Assert.AreEqual("c-real", back.ChildId); Assert.IsTrue(shop.IsServer);
        }

        [Test]
        public async Task Sign_out_forgets_side_but_keeps_nothing_dangling()
        {
            var store = new MemorySecureStore();
            var router = new RoutedAuthService(new MockAuthService(store, () => _now),
                new SupabaseAuthService("https://p.supabase.co", "K", ServerOk(), store, () => _now), store);
            await router.SignInWithCodeAsync("XK7P2Q");
            await router.SignOutAsync();
            Assert.IsNull(store.Get(RoutedAuthService.ModeKey));
            Assert.IsNull(store.Get(SupabaseAuthService.RefreshKey));
            Assert.IsNull(await router.RestoreAsync());
        }

        [Test]
        public async Task Sign_out_also_ends_the_server_session()
        {
            var store = new MemorySecureStore();
            var http = ServerOk();
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            await auth.SignOutAsync();
            Assert.IsTrue(http.Urls.Any(u => u.EndsWith("/auth/v1/logout")), "sunucudaki oturum da kapatıldı (yenileme anahtarı geçersiz)");
            Assert.IsNull(store.Get(SupabaseAuthService.RefreshKey));
            Assert.IsNull(auth.Current);
        }

        private sealed class HoldLogout : IHttp
        {
            public IHttp Inner; public readonly TaskCompletionSource<bool> Held = new TaskCompletionSource<bool>(), Release = new TaskCompletionSource<bool>();
            public async Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct)
            {
                if (url.EndsWith("/logout")) { Held.TrySetResult(true); await Release.Task; }
                return await Inner.SendAsync(method, url, headers, body, ct);
            }
        }

        [Test]
        public async Task Cikis_beklerken_yeni_kodla_girilirse_yeni_oturum_silinmez()
        {
            var store = new MemorySecureStore(); var http = new HoldLogout { Inner = ServerOk() };
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            var leave = auth.SignOutAsync(); await http.Held.Task;
            Assert.IsTrue((await auth.SignInWithCodeAsync("XK7P2Q")).Ok);
            http.Release.SetResult(true); await leave;
            Assert.IsNotNull(auth.Current, "geciken çıkış yeni oturumu kapatmaz");
            Assert.IsNotNull(store.Get(SupabaseAuthService.RefreshKey));
        }

        [Test]
        public async Task Sign_out_without_network_still_forgets_the_device_session()
        {
            var store = new MemorySecureStore();
            var http = ServerOk();
            var now = _now;
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            http.Handler = u => new HttpReply { Status = 0 };      // ağ yok
            now = now.AddHours(2);                                 // erişim anahtarı eskidi: yenileme de düşer
            await auth.SignOutAsync();
            Assert.IsNull(store.Get(SupabaseAuthService.RefreshKey));
            Assert.IsNull(store.Get(SupabaseAuthService.ChildKey));
            Assert.IsNull(auth.AccessToken);
        }

        // ------------------------------------------------------------ araya giren sayfa (okul, otel ağı, ebeveyn filtresi)

        [TestCase(200)] [TestCase(400)] [TestCase(401)] [TestCase(403)] [TestCase(451)] [TestCase(511)]
        public async Task A_network_filter_page_never_ends_the_session(int status)
        {
            var store = new MemorySecureStore(); var http = ServerOk(); var now = _now;
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            var refresh = store.Get(SupabaseAuthService.RefreshKey);
            http.Handler = u => new HttpReply { Status = status, Body = "<html><body>Bu site engellendi</body></html>" };
            now = now.AddHours(2);
            Assert.IsFalse(await auth.EnsureFreshAsync());
            Assert.IsFalse(auth.RefreshRejected, "filtre sayfası oturumu bitirmez");
            Assert.AreNotEqual(AuthErrorKind.Revoked, await auth.ValidateAsync());
            Assert.AreEqual(refresh, store.Get(SupabaseAuthService.RefreshKey));
            var again = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => now);
            Assert.IsNotNull(await again.RestoreAsync(), "açılışta da çocuk adasında kalır");
        }

        [TestCase(200)] [TestCase(403)] [TestCase(404)] [TestCase(511)]
        public async Task A_network_filter_page_is_not_a_wrong_code(int status)
        {
            var page = new HttpReply { Status = status, Body = "<html>Giriş yapın</html>" };
            var first = new SupabaseAuthService("https://p.supabase.co", "K", new FakeHttp { Handler = u => page }, new MemorySecureStore(), () => _now);
            Assert.AreEqual(AuthErrorKind.Network, (await first.SignInWithCodeAsync("XK7P2Q")).Error);
            var http = new FakeHttp { Handler = u => u.EndsWith("/signup") ? new HttpReply { Status = 200, Body = Session } : page };
            var store = new MemorySecureStore(); var second = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now);
            for (var i = 0; i < 12; i++) Assert.AreEqual(AuthErrorKind.Network, (await second.SignInWithCodeAsync("XK7P2Q")).Error, "deneme sayılmaz, bekletmez");
            Assert.IsNull(store.Get(SupabaseAuthService.ChildKey));
        }

        [Test]
        public async Task A_key_left_by_a_deleted_app_is_removed_on_first_launch()
        {
            var store = new MemorySecureStore(); store.Set(SupabaseAuthService.RefreshKey, "eski");      // iPhone: anahtar zinciri silinmeden kalır
            var router = new RoutedAuthService(new MockAuthService(store), new SupabaseAuthService("https://p.supabase.co", "K", ServerOk(), store, () => _now), store);
            Assert.IsNull(await router.RestoreAsync());
            Assert.IsNull(store.Get(SupabaseAuthService.RefreshKey));
            await router.SignInWithCodeAsync("XK7P2Q"); router.Server.DropOrphan();
            Assert.IsNotNull(store.Get(SupabaseAuthService.RefreshKey), "bağlı çocuğun anahtarına dokunulmaz");
        }

        // ------------------------------------------------------------ anahtar yenileme / bağlantı kaldırma

        [Test]
        public async Task Access_token_is_refreshed_only_when_about_to_expire()
        {
            var store = new MemorySecureStore();
            var http = ServerOk();
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            var calls = http.Urls.Count;

            Assert.IsTrue(await auth.EnsureFreshAsync());
            Assert.AreEqual(calls, http.Urls.Count, "taze anahtar: istek yok");

            _now = _now.AddMinutes(58);
            Assert.IsTrue(await auth.EnsureFreshAsync());
            Assert.IsTrue(http.Urls.Last().Contains("grant_type=refresh_token"));
            Assert.AreEqual(_now.AddSeconds(3600), auth.AccessExpiresUtc);
        }

        [Test]
        public async Task Expired_token_is_not_mistaken_for_revocation()
        {
            var store = new MemorySecureStore();
            var http = ServerOk();
            var auth = new SupabaseAuthService("https://p.supabase.co", "K", http, store, () => _now);
            await auth.SignInWithCodeAsync("XK7P2Q");
            http.Handler = u => new HttpReply { Status = 401, Body = "{}" };
            Assert.AreNotEqual(AuthErrorKind.Revoked, await auth.ValidateAsync());
        }

        [Test]
        public async Task Server_hiccup_on_restore_keeps_session()
        {
            var store = new MemorySecureStore();
            await new SupabaseAuthService("https://p", "K", ServerOk(), store, () => _now).SignInWithCodeAsync("XK7P2Q");
            var flaky = new SupabaseAuthService("https://p", "K", new FakeHttp { Handler = u => new HttpReply { Status = 503 } }, store, () => _now);
            Assert.IsNotNull(await flaky.RestoreAsync(), "geçici sunucu hatasında kod yeniden sorulmaz");
        }

        // ------------------------------------------------------------ kayıt yedeği

        private static GameState Pet(string child, long ticks) =>
            new GameState { ChildId = child, PetId = "pet_03", PetName = "Pofi", LastSavedUtcTicks = ticks };

        [Test]
        public void Remote_backup_wins_on_new_device_or_when_newer()
        {
            Assert.IsTrue(SaveRestore.PreferRemote(Pet("c1", 10), "c1", localHasPet: false, localSavedUtcTicks: 0), "yeni telefon");
            Assert.IsTrue(SaveRestore.PreferRemote(Pet("c1", 20), "c1", true, 10), "başka cihazda daha yeni");
            Assert.IsFalse(SaveRestore.PreferRemote(Pet("c1", 10), "c1", true, 20), "yerel daha yeni");
            Assert.IsFalse(SaveRestore.PreferRemote(Pet("c2", 99), "c1", false, 0), "başka çocuğun kaydı");
            Assert.IsFalse(SaveRestore.PreferRemote(new GameState { ChildId = "c1", LastSavedUtcTicks = 99 }, "c1", false, 0), "petsiz yedek işe yaramaz");
            Assert.IsFalse(SaveRestore.PreferRemote(null, "c1", false, 0));
        }

        [Test]
        public async Task Unreachable_backup_is_not_treated_as_missing()
        {
            var offline = new SupabaseGameService("https://p", "K", new FakeHttp { Handler = u => new HttpReply { Status = 0 } }, () => "T", new MemorySecureStore());
            var r = await SaveRestore.CheckAsync(offline, "c1", false, 0);
            Assert.IsFalse(r.Reached, "ulaşılamadı: senkron yerel kaydı sunucuya yazmasın");

            var empty = new SupabaseGameService("https://p", "K", new FakeHttp { Handler = u => new HttpReply { Status = 200, Body = "null" } }, () => "T", new MemorySecureStore());
            r = await SaveRestore.CheckAsync(empty, "c1", false, 0);
            Assert.IsTrue(r.Reached);
            Assert.IsNull(r.Adopt);

            var json = SaveCodec.Serialize(Pet("c1", 0), new DateTime(2026, 10, 14, 0, 0, 0, DateTimeKind.Utc));
            var backup = new SupabaseGameService("https://p", "K", new FakeHttp { Handler = u => new HttpReply { Status = 200, Body = json } }, () => "T", new MemorySecureStore());
            r = await SaveRestore.CheckAsync(backup, "c1", false, 0);
            Assert.AreEqual("pet_03", r.Adopt.PetId);
        }
    }
}
