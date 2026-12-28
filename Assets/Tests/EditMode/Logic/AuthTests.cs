using System;
using NUnit.Framework;
using Pofi.Logic.Auth;
using Pofi.Logic.Profile;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;

namespace Pofi.Tests.Logic
{
    public class AuthTests
    {
        private DateTime _now = new DateTime(2026, 10, 13, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void Code_is_normalized_and_validated()
        {
            Assert.AreEqual("AB12CD", ChildCode.Normalize(" ab 12-cd "));
            Assert.IsTrue(ChildCode.IsWellFormed("AB12CD"));
            Assert.IsFalse(ChildCode.IsWellFormed("AB12C"));
            // QR / bağlantı (akislar §2.0)
            Assert.AreEqual("AB12CD", ChildCode.FromScan("pofiadasi://baglan?kod=AB12CD"));
            Assert.AreEqual("AB12CD", ChildCode.FromScan("POFIADASI://Baglan/?KOD=ab12cd"));
            Assert.AreEqual("AB12CD", ChildCode.FromScan(" ab12-cd "));
            Assert.IsNull(ChildCode.FromScan("https://example.com/baglan?kod=AB12CD"));
            Assert.IsNull(ChildCode.FromScan("pofiadasi://baska?kod=AB12CD"));
            // Leikki'nin kurulum kartındaki indirme karesi: kod değil, ayrı söylenir; eski adres (moyoapp.com.tr) de tanınır
            Assert.IsNull(ChildCode.FromScan("https://leikki.com.tr/oyun/indir"));
            Assert.IsTrue(ChildCode.IsDownloadLink("https://leikki.com.tr/oyun/indir"));
            Assert.IsTrue(ChildCode.IsDownloadLink("https://www.leikki.com.tr/oyun"));
            Assert.IsFalse(ChildCode.IsDownloadLink("https://leikki.com.tr/destek"));
            Assert.IsFalse(ChildCode.IsDownloadLink("https://leikki.com.tr.example.com/oyun/indir"));
            Assert.IsNull(ChildCode.FromScan("https://moyoapp.com.tr/oyun/indir"));
            Assert.IsTrue(ChildCode.IsDownloadLink("https://moyoapp.com.tr/oyun/indir"));
            Assert.IsTrue(ChildCode.IsDownloadLink(" https://www.moyoapp.com.tr/oyun/indir/?k=1 "));
            Assert.IsFalse(ChildCode.IsDownloadLink("https://example.com/oyun/indir"));
            Assert.IsFalse(ChildCode.IsDownloadLink("https://moyoapp.com.tr/destek"));
            Assert.IsFalse(ChildCode.IsDownloadLink("pofiadasi://baglan?kod=AB12CD"));
            Assert.IsFalse(ChildCode.IsDownloadLink(null));
            Assert.IsNull(ChildCode.FromScan("pofiadasi://baglan?kod=AB12"));
            Assert.IsNull(ChildCode.FromScan("Merhaba dünya!"));
            Assert.IsNull(ChildCode.FromScan(""));
            Assert.AreEqual("", ChildCode.Normalize(null));
        }

        [Test]
        public void Turkish_dotless_i_is_not_turned_into_valid_char_silently()
        {
            // "ı" ve "İ" kodda geçemez (sunucu yalnızca A-Z0-9 üretir) → atılır, kod kısa kalır.
            Assert.AreEqual("A1A1A", ChildCode.Normalize("a1a1aı"));
        }

        [Test]
        public void Valid_code_signs_in_and_is_restored_on_next_launch()
        {
            var store = new MemorySecureStore();
            var auth = new MockAuthService(store, () => _now);
            var r = auth.SignInWithCodeAsync("b2b2b2").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(AgeBand.B, r.Session.AgeBand);

            var again = new MockAuthService(store, () => _now);
            var restored = again.RestoreAsync().Result;
            Assert.IsNotNull(restored);
            Assert.AreEqual("child_b", restored.ChildId);
        }

        [Test]
        public void Too_many_wrong_codes_throttle_then_release()
        {
            var auth = new MockAuthService(new MemorySecureStore(), () => _now);
            for (var i = 0; i < 4; i++)
                Assert.AreEqual(AuthErrorKind.InvalidCode, auth.SignInWithCodeAsync("ZZZZZZ").Result.Error);
            Assert.AreEqual(AuthErrorKind.Throttled, auth.SignInWithCodeAsync("A1A1A1").Result.Error);
            _now = _now.AddSeconds(16);
            Assert.IsTrue(auth.SignInWithCodeAsync("A1A1A1").Result.Ok);
        }

        [Test]
        public void Throttle_backs_off_exponentially_with_cap()
        {
            var t = new LoginThrottle(freeAttempts: 3, baseDelaySeconds: 15, maxDelaySeconds: 60);
            for (var i = 0; i < 3; i++) t.RecordFailure(_now);
            Assert.IsTrue(t.CanTry(_now));
            t.RecordFailure(_now);
            Assert.AreEqual(15, t.Remaining(_now).TotalSeconds, 0.01);
            t.RecordFailure(_now);
            Assert.AreEqual(30, t.Remaining(_now).TotalSeconds, 0.01);
            t.RecordFailure(_now); t.RecordFailure(_now);
            Assert.AreEqual(60, t.Remaining(_now).TotalSeconds, 0.01);
        }

        [Test]
        public void Revoked_code_is_detected_and_local_progress_is_not_touched()
        {
            var store = new MemorySecureStore();
            store.Set("pofi.save", "{\"xp\":120}");
            var auth = new MockAuthService(store, () => _now);
            Assert.IsTrue(auth.SignInWithCodeAsync("A1A1A1").Result.Ok);
            auth.Revoke("child_a");
            Assert.AreEqual(AuthErrorKind.Revoked, auth.ValidateAsync().Result);
            auth.SignOutAsync().Wait();
            Assert.AreEqual("{\"xp\":120}", store.Get("pofi.save"));
        }

        [Test]
        public void Age_band_profiles_follow_spec()
        {
            Assert.IsTrue(AgeBandProfile.For(AgeBand.A).VoiceAlwaysOn);
            Assert.IsFalse(AgeBandProfile.For(AgeBand.B).VoiceAlwaysOn);
            Assert.IsTrue(AgeBandProfile.For(AgeBand.C).SubtitlesDefaultOn);
            Assert.IsFalse(AgeBandProfile.For(AgeBand.C).VoiceDefaultOn);
            Assert.AreEqual(AgeBand.A, AgeBandProfile.Parse("x"));
            Assert.AreEqual(AgeBand.C, AgeBandProfile.Parse(" c "));
        }

        /// <summary>Kameraya hangi kare gelirse gelsin oyun takılmaz; kod çıkarsa da hep 6 harf/rakamdır (27 Aralık 2026).</summary>
        [Test]
        public void Bozuk_kare_ve_baglanti_oyunu_takmaz()
        {
            var r = new System.Random(27); const string parts = "pofiadasi://baglan?kod=AB12CD&%zz%C3%28%00ığüşÖ😀 -/?=&:#\n\t\u0000https://moyoapp.com.tr/oyun";
            var seeds = new[] { "pofiadasi://baglan?kod=AB12CD", "pofiadasi://", "pofiadasi://baglan?", "pofiadasi://baglan?kod", "pofiadasi://baglan?kod=%", "pofiadasi://baglan?kod=%41%42%31%32%43%44", "pofiadasi://baglan?=&&=&kod=AB12CD", "https://moyoapp.com.tr/oyun/indir", "://", "\ud800" };
            Assert.AreEqual("AB12CD", ChildCode.FromScan(seeds[5])); Assert.AreEqual("AB12CD", ChildCode.FromScan(seeds[6]));
            for (var i = 0; i < 20000; i++)
            {
                var t = new System.Text.StringBuilder(seeds[i % seeds.Length]);
                for (var n = r.Next(6); n > 0; n--) { var at = r.Next(t.Length + 1); if (r.Next(3) == 0 && at < t.Length) t.Remove(at, 1); else t.Insert(at, parts[r.Next(parts.Length)]); }
                if (i % 500 == 0) t.Append('A', 50000);
                var text = t.ToString(); string code = null; Assert.DoesNotThrow(() => { code = ChildCode.FromScan(text); ChildCode.IsDownloadLink(text); ChildCode.Normalize(text); }, text.Length > 200 ? "uzun" : text);
                if (code != null) { Assert.AreEqual(ChildCode.Length, code.Length, text); foreach (var ch in code) Assert.IsTrue(ch >= 'A' && ch <= 'Z' || ch >= '0' && ch <= '9', text); }
            }
        }
    }
}
