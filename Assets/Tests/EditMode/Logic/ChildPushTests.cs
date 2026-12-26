using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Supabase;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Çocuğa anlık bildirim, oyun tarafı (K7 B; ortak akislar.md "Çocuğa push"): varsayılan kapalı; yalnız ebeveyn Moyo'da açtıysa ve
    /// ilk macera onaylandıysa davet; ısrar yok; izin verildiyse cihaz anahtarı her oturumda yeniden kaydedilir.
    /// </summary>
    public class ChildPushTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc);
        private const string Token = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
        // FCM biçiminde uydurma anahtar (Android): proje öneki + ":" + harf, rakam, "_", "-"
        private static readonly string FcmToken = "dQw4w9WgXcQ:APA91b" + string.Concat(Enumerable.Repeat("Hk-9_zQ2xLm", 13));

        [Test]
        public void Davet_ilk_acilista_cikar_ebeveyni_ve_onayli_macerayi_beklemez()
        {
            // kullanıcı kararı 19 Aralık 2026: izin ilk açılışta; cihaz anahtarı yine yalnız ebeveyn açınca kaydedilir (ShouldRegister)
            var st = new ChildPushState();
            Assert.IsTrue(ChildPush.ShouldOffer(st), "ilk açılışta davet");
            Assert.IsFalse(ChildPush.ShouldOffer(null));
            Assert.IsFalse(ChildPush.ShouldRegister(new ChildPushState { Allowed = true }, false), "izin verildi ama ebeveyn açmadı: anahtar kaydedilmez");
        }

        [Test]
        public void Soru_en_cok_iki_kez_ikincisi_ilk_Yaptimdan_sonra()
        {
            // kullanıcı kararı 26 Aralık 2026 ("uygun"): ikinci soru süreye değil çocuğun ilk "Yaptım"ına bağlı
            var st = new ChildPushState();
            Assert.IsFalse(ChildPush.TaskDone(st), "ilk soru daha çıkmadı: sıra değişmez");
            Assert.IsTrue(ChildPush.ShouldOffer(st));
            ChildPush.MarkShown(st, Now);
            Assert.IsFalse(ChildPush.ShouldOffer(st), "\"Yaptım\" demeden yeniden sorulmaz");
            Assert.IsTrue(ChildPush.TaskDone(st)); Assert.IsFalse(ChildPush.TaskDone(st), "yalnız ilk \"Yaptım\"");
            Assert.IsTrue(ChildPush.ShouldOffer(st), "beklemeden, hemen");
            ChildPush.MarkShown(st, Now.AddMinutes(1));
            Assert.AreEqual(ChildPush.MaxOffers, st.Shown);
            Assert.IsFalse(ChildPush.TaskDone(st)); Assert.IsFalse(ChildPush.ShouldOffer(st), "ikinci soru sonuncusu");
        }

        [Test]
        public void Evet_diyene_ya_da_izni_reddedene_yeniden_sorulmaz()
        {
            var yes = new ChildPushState(); ChildPush.MarkShown(yes, Now); ChildPush.Accept(yes);
            Assert.IsFalse(ChildPush.TaskDone(yes)); Assert.IsFalse(ChildPush.ShouldOffer(yes));
            var denied = new ChildPushState(); ChildPush.MarkShown(denied, Now); ChildPush.Deny(denied);
            Assert.IsFalse(ChildPush.TaskDone(denied)); Assert.IsFalse(ChildPush.ShouldOffer(denied));
        }

        [Test]
        public void Anahtar_zaten_aciksa_simdi_degilin_ardindan_hemen_sorulmaz()
        {
            var st = new ChildPushState(); ChildPush.MarkShown(st, Now);       // ağ yoktu: soru, anahtar okunmadan önce çıktı
            Assert.IsTrue(ChildPush.ParentSwitch(st, true)); Assert.IsFalse(ChildPush.ParentSwitch(st, true));
            Assert.IsFalse(ChildPush.ShouldOffer(st), "ilk okunan açık yeni bir istek değil");
            ChildPush.TaskDone(st); ChildPush.MarkShown(st, Now);
            ChildPush.ParentSwitch(st, false); Assert.IsTrue(ChildPush.ParentSwitch(st, true));
            Assert.IsTrue(ChildPush.ShouldOffer(st), "ebeveyn kapatıp yeniden açtı"); ChildPush.MarkShown(st, Now);
            Assert.IsFalse(ChildPush.ShouldOffer(st), "yalnız bir kez daha");
        }

        [Test]
        public void Veli_istemezse_bir_daha_sorulmaz_kabul_ederse_anahtar_her_oturumda_kaydedilir()
        {
            var st = new ChildPushState();
            ChildPush.Refuse(st);
            Assert.IsFalse(ChildPush.ShouldOffer(st));
            Assert.IsFalse(ChildPush.ShouldRegister(st, true), "istemeyen velinin cihazı kaydedilmez");

            ChildPush.Accept(st);   // fikrini değiştirdi (Ayarlar › Çocuğa bildirim)
            Assert.IsTrue(st.Allowed); Assert.IsFalse(st.Refused);
            Assert.IsFalse(ChildPush.ShouldOffer(st), "izin verildiyse davet yok");
            Assert.IsTrue(ChildPush.ShouldRegister(st, true));
            Assert.IsFalse(ChildPush.ShouldRegister(st, false), "ebeveyn Moyo'da kapattıysa kayıt yapılmaz");
            Assert.IsFalse(ChildPush.ShouldRegister(null, true));
        }

        [Test]
        public void Cihaz_anahtari_onaltilik_ve_en_az_64_karakter()
        {
            Assert.IsTrue(ChildPush.ValidToken(Token));
            Assert.IsFalse(ChildPush.ValidToken(null));
            Assert.IsFalse(ChildPush.ValidToken(""));
            Assert.IsFalse(ChildPush.ValidToken(Token.Substring(1)), "kısa");
            Assert.IsFalse(ChildPush.ValidToken(Token.Substring(1) + "G"), "onaltılık değil");
            Assert.IsFalse(ChildPush.ValidToken(Token.ToUpperInvariant()), "küçük harfe çevrilmiş olmalı (PushBridge)");
        }

        [Test]
        public void Durum_kayitla_birlikte_saklanir()
        {
            var s = GameState.NewFor("child_a", Now);
            ChildPush.MarkShown(s.Push, Now); ChildPush.Accept(s.Push); s.Push.Token = Token;
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now));
            Assert.IsTrue(back.Push.Allowed);
            Assert.AreEqual(1, back.Push.Shown);
            Assert.AreEqual(Token, back.Push.Token);
            var old = SaveCodec.Deserialize(SaveCodec.Serialize(s, Now).Replace("\"Push\":", "\"PushEski\":"));
            Assert.IsNotNull(old.Push, "eski kayıtta alan yoksa boş durumla açılır");
            Assert.IsFalse(old.Push.Allowed);
        }

        [Test]
        public void Bildirim_derlemesi_varsayilan_kapali()
        {
            Assert.IsFalse(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"k\"}").Push, "işaretsiz derlemede bildirim akışı yok");
            Assert.IsTrue(ServerConfig.Parse("{\"url\":\"https://p.supabase.co\",\"publishableKey\":\"k\",\"push\":true}").Push);
            Assert.IsFalse(ServerConfig.Parse(TestDataText("server.json")).Push, "depodaki ayar kapalı kalır (yalnız ios.yml \"push\" girdisi açar)");
        }

        private static string TestDataText(string name) => System.IO.File.ReadAllText(System.IO.Path.Combine(TestData.PathOfData(), name));

        // ---- gerçek sunucu çağrıları (ortak veritabani.md: child_push_settings_me, register_push_token, unregister_push_token) ----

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

        private static HttpReply R(int status, string body) => new HttpReply { Status = status, Body = body };

        [Test]
        public async Task Ebeveynin_ayari_okunur_bilinmiyorsa_null()
        {
            var http = new FakeHttp { Handler = (fn, a) => R(200, @"{""enabled"":true,""quiet_from"":""20:30"",""quiet_to"":""08:00"",""school_quiet"":true}") };
            Assert.AreEqual(true, await Svc(http).ChildPushEnabledAsync());
            Assert.AreEqual("child_push_settings_me", http.Calls.Single().fn);
            http.Handler = (fn, a) => R(200, @"{""enabled"":false}");
            Assert.AreEqual(false, await Svc(http).ChildPushEnabledAsync());
            http.Handler = (fn, a) => R(200, "null");
            Assert.AreEqual(false, await Svc(http).ChildPushEnabledAsync(), "satır yoksa kapalı");
            http.Handler = (fn, a) => R(404, "");
            Assert.IsNull(await Svc(http).ChildPushEnabledAsync(), "eski sunucu: bilinmiyor, akış başlamaz");
            http.Handler = (fn, a) => R(0, null);
            Assert.IsNull(await Svc(http).ChildPushEnabledAsync(), "ağ yok: bilinmiyor");
        }

        [Test]
        public async Task Cihaz_anahtari_cocuk_ve_ios_olarak_kaydedilir_cikista_silinir()
        {
            var http = new FakeHttp { Handler = (fn, a) => R(204, "") };
            Assert.AreEqual(ServiceError.None, await Svc(http).RegisterPushTokenAsync(Token));
            var reg = http.Calls.Single();
            Assert.AreEqual("register_push_token", reg.fn);
            Assert.AreEqual(Token, (string)reg.args["p_token"]);
            Assert.AreEqual("child", (string)reg.args["p_app"]);
            Assert.AreEqual("ios", (string)reg.args["p_platform"]);

            Assert.AreEqual(ServiceError.None, await Svc(http).UnregisterPushTokenAsync(Token));
            Assert.AreEqual("unregister_push_token", http.Calls.Last().fn);
            Assert.AreEqual(Token, (string)http.Calls.Last().args["p_token"]);

            var n = http.Calls.Count;
            Assert.AreEqual(ServiceError.Rejected, await Svc(http).RegisterPushTokenAsync("bozuk"), "geçersiz anahtar sunucuya gitmez");
            Assert.AreEqual(n, http.Calls.Count);
            http.Handler = (fn, a) => R(503, "");
            Assert.AreEqual(ServiceError.Network, await Svc(http).RegisterPushTokenAsync(Token), "geçici hata: sonraki oturumda yeniden");
        }

        [Test]
        public void Android_anahtari_FCM_bicimi_ve_platformu()
        {
            Assert.IsTrue(ChildPush.ValidFcmToken(FcmToken));
            Assert.AreEqual("android", ChildPush.PlatformOf(FcmToken));
            Assert.AreEqual("ios", ChildPush.PlatformOf(Token));
            Assert.IsNull(ChildPush.PlatformOf("bozuk"));
            Assert.IsFalse(ChildPush.ValidToken(FcmToken), "iOS denetimi FCM anahtarını almaz");
            Assert.IsFalse(ChildPush.ValidFcmToken(FcmToken.Replace(":", "")), "öneksiz");
            Assert.IsFalse(ChildPush.ValidFcmToken(FcmToken + " "), "boşluk");
            Assert.IsFalse(ChildPush.ValidFcmToken(FcmToken + new string('a', 200)), "sunucu 300 karakterden uzununu almaz");
        }

        [Test]
        public async Task Android_anahtari_android_olarak_ve_harfleri_degismeden_kaydedilir()
        {
            var http = new FakeHttp { Handler = (fn, a) => R(204, "") };
            Assert.AreEqual(ServiceError.None, await Svc(http).RegisterPushTokenAsync(FcmToken));
            var reg = http.Calls.Single();
            Assert.AreEqual(FcmToken, (string)reg.args["p_token"]);
            Assert.AreEqual("android", (string)reg.args["p_platform"]);
        }

        [Test]
        public void Cihazda_izin_yoksa_acik_sayilmaz_ve_yeniden_sorulur()
        {
            // 25 Aralık 2026: ebeveyn Moyo'da açmıştı, cihaz anahtarı yoktu; oyun sessizce "açık" sanıp bir daha sormuyordu
            var now = new DateTime(2026, 12, 25, 18, 0, 0, DateTimeKind.Utc);
            var st = new ChildPushState { Allowed = true, Shown = ChildPush.MaxOffers, LastShownUtcTicks = now.Ticks };
            Assert.IsFalse(ChildPush.ShouldOffer(st));
            Assert.IsTrue(ChildPush.Lost(st));
            Assert.IsTrue(ChildPush.ShouldOffer(st));
            Assert.IsFalse(ChildPush.Lost(st), "ikinci kez değişiklik yok: kart sayacı sıfırlanmaz");
        }

        [Test]
        public void Ebeveyn_anahtari_acinca_sonra_denmis_kart_yeniden_cikar()
        {
            var now = new DateTime(2026, 12, 25, 18, 0, 0, DateTimeKind.Utc);
            var st = new ChildPushState { Shown = ChildPush.MaxOffers, LastShownUtcTicks = now.Ticks, Refused = true };
            Assert.IsTrue(ChildPush.ParentSwitch(st, false), "ilk okuma kaydedilir"); Assert.IsFalse(ChildPush.ParentSwitch(st, false));
            Assert.IsFalse(ChildPush.ShouldOffer(st));
            Assert.IsTrue(ChildPush.ParentSwitch(st, true));
            Assert.IsTrue(ChildPush.ShouldOffer(st));
            ChildPush.Refuse(st);
            Assert.IsFalse(ChildPush.ParentSwitch(st, true), "anahtar açık kaldıkça ret geçerli");
            Assert.IsFalse(ChildPush.ShouldOffer(st));
            ChildPush.Deny(st); ChildPush.ParentSwitch(st, false); Assert.IsTrue(ChildPush.ParentSwitch(st, true));
            Assert.IsFalse(ChildPush.ShouldOffer(st), "telefon izni reddedilmiş: pencere ikinci kez açılmaz"); Assert.IsTrue(ChildPush.ShouldRegister(st, true), "ayarlardan açılırsa kaydedilir");
            var off = new ChildPushState(); Assert.IsTrue(ChildPush.Check(off, "off")); Assert.IsFalse(ChildPush.ShouldOffer(off), "bildirim telefonda kapalı: soru boşuna çıkmaz");
        }

        [Test]
        public void Izin_cihaz_ayarindan_acilinca_anahtar_kaydedilir()
        {
            var st = new ChildPushState();
            ChildPush.Deny(st);
            Assert.IsFalse(ChildPush.ShouldOffer(st), "kart yinelenmez");
            Assert.IsTrue(ChildPush.ShouldRegister(st, true));
            Assert.IsFalse(ChildPush.ShouldRegister(st, false));
            ChildPush.Accept(st);
            Assert.IsTrue(st.Allowed); Assert.IsFalse(st.Refused); Assert.IsFalse(st.Denied);
        }

        [Test]
        public void Yeniden_kurulumda_izin_hic_sorulmadiysa_eski_durum_silinir_ve_kart_cikar()
        {
            var now = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc);
            foreach (var old in new[]
            {
                new ChildPushState { Allowed = true, Token = "eski" },
                new ChildPushState { Refused = true, Shown = 1 },
                new ChildPushState { Shown = ChildPush.MaxOffers, LastShownUtcTicks = now.Ticks },
            })
            {
                Assert.IsFalse(ChildPush.ShouldOffer(old));
                Assert.IsTrue(ChildPush.Check(old, "unasked"));
                Assert.IsTrue(ChildPush.ShouldOffer(old));
                Assert.IsNull(old.Token);
                Assert.IsFalse(ChildPush.Check(old, "unasked"), "yalnız bir kez");
            }
        }

        [Test]
        public void Eski_ebeveyn_kapili_kartin_sayilari_cocugun_sorusunu_engellemez()
        {
            // Oyun 63 (26 Aralık 2026): eski kartı kapatmış oyuncuya yeni soru hiç çıkmıyordu, iPhone Ayarlar'da oyun görünmüyordu
            var now = new DateTime(2026, 12, 26, 13, 0, 0, DateTimeKind.Utc);
            foreach (var old in new[]
            {
                new ChildPushState { Known = true, Shown = ChildPush.MaxOffers, LastShownUtcTicks = now.Ticks },
                new ChildPushState { Known = true, Shown = 1, LastShownUtcTicks = now.Ticks },
                new ChildPushState { Known = true, Refused = true, Shown = 1 },
            })
            {
                Assert.IsFalse(ChildPush.ShouldOffer(old));
                Assert.IsTrue(ChildPush.Renew(old)); ChildPush.Check(old, "unasked");
                Assert.IsTrue(ChildPush.ShouldOffer(old));
                ChildPush.MarkShown(old, now);
                Assert.IsFalse(ChildPush.Renew(old), "yalnız bir kez"); Assert.IsFalse(ChildPush.ShouldOffer(old));
            }
            var allowed = new ChildPushState { Known = true, Allowed = true };
            ChildPush.Renew(allowed); ChildPush.Check(allowed, null); Assert.IsTrue(allowed.Allowed); Assert.IsFalse(ChildPush.ShouldOffer(allowed));
            var denied = new ChildPushState { Known = true, Refused = true, Denied = true };
            ChildPush.Renew(denied); ChildPush.Check(denied, "off"); Assert.IsFalse(ChildPush.ShouldOffer(denied), "iPhone izni reddedilmiş: yalnız Ayarlar'dan");
            var fresh = new ChildPushState(); ChildPush.MarkShown(fresh, now); Assert.IsFalse(ChildPush.Renew(fresh), "yeni oyuncuya aynı gün iki kez sorulmaz");
        }

        [Test]
        public void Cihaz_denetimi_bu_cihazdaki_karari_bozmaz()
        {
            var now = new DateTime(2026, 12, 26, 9, 0, 0, DateTimeKind.Utc);
            var refused = new ChildPushState();
            ChildPush.Refuse(refused);
            Assert.IsFalse(ChildPush.Check(refused, "unasked"));
            Assert.IsTrue(refused.Refused, "veli bu cihazda istemedi: yeniden sorulmaz");

            var shown = new ChildPushState();
            ChildPush.MarkShown(shown, now);
            Assert.IsTrue(ChildPush.Check(shown, "unasked"));
            Assert.AreEqual(1, shown.Shown, "kart bugün çıktı: hemen yeniden çıkmaz");

            var ok = new ChildPushState { Allowed = true };
            Assert.IsFalse(ChildPush.Check(ok, "failed"));
            Assert.IsFalse(ok.Known, "yanıt yoksa sonraki oturumda yeniden");
            Assert.IsTrue(ChildPush.Check(ok, null));
            Assert.IsTrue(ok.Allowed);

            var closed = new ChildPushState { Allowed = true };
            Assert.IsTrue(ChildPush.Check(closed, "off"));
            Assert.IsTrue(closed.Denied); Assert.IsFalse(closed.Allowed);
        }
    }
}
