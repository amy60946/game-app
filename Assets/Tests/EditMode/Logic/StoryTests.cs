using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;
using Pofi.Logic.Meta;
using Pofi.Logic.Profile;
using Pofi.Logic.State;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    public class StoryTests
    {
        private static readonly DateTime Local = new DateTime(2026, 10, 23, 10, 0, 0);
        private static StoryBook Book => TestData.Load().Story;
        private static readonly HashSet<string> None = new HashSet<string>();
        private static int NoEvent(string e) => 0;

        [Test]
        public void Hikaye_verisi_tutarli()
        {
            var spots = new HashSet<string>(TestData.Load().SunBook.Spots.Select(s => s.Id));
            var errors = Book.Validate(spots);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            Assert.AreEqual(8, Book.Chapters.Count);
            Assert.AreEqual(6, Book.Jobs.Count, "altı beceri, altı yarım iş");
            CollectionAssert.AreEquivalent(Pofi.Logic.Tasks.SkillCatalog.All, Book.Jobs.Select(j => j.Skill));
            foreach (var j in Book.Jobs) CollectionAssert.AreEqual(new[] { 1 }.Concat(Pofi.Logic.Tasks.RealTaskRewards.TierStars), Book.Scenes.Where(x => x.Job == j.Skill).Select(x => StoryDirector.Parse(x.Arg).need), j.Skill + ": yıldız eşikleri");
            foreach (var id in new[] { StoryScenes.Board, StoryScenes.MaviCame, StoryScenes.HutFog, StoryScenes.Sheep, StoryScenes.Tosbi, StoryScenes.PusFled, StoryScenes.HideStart, StoryScenes.HideEnd, StoryScenes.Rain }) Assert.IsNotNull(Book.Scene(id), id);
            var mains = Book.Scenes.Where(x => !x.Side && x.Trigger != StoryDirector.Intro).ToList();
            for (var i = 1; i < mains.Count; i++) Assert.IsTrue(mains[i].Id == StoryScenes.MaviCame || !string.IsNullOrEmpty(mains[i].After), mains[i].Id + ": ana hikâye tek sıra (Mavi rehberi atlayana da gelir)");
            Assert.AreEqual(9, Book.Pages.Count);
            Assert.IsTrue(Book.Scenes.Any(s => s.Trigger == StoryDirector.Intro), "giriş filmi var");
            // dört taşlı kapanış: her onarım noktasının bir sahnesi
            foreach (var id in spots) Assert.IsTrue(Book.Scenes.Any(s => s.Trigger == StoryDirector.Spot && s.Arg == id), id);
            Assert.IsTrue(Book.Requests.All(r => string.IsNullOrEmpty(r.RewardItem) || TestData.Load().Item(r.RewardItem) != null), "ödül eşyası var");
        }

        /// <summary>Oyunu taklit eder: seviye, onarım noktaları, sayaçlar ve gün; sırası gelen sahneleri oynatıp adlarını döndürür.</summary>
        private sealed class Island
        {
            public readonly StoryState St = new StoryState(); public readonly HashSet<string> Spots = new HashSet<string>(); public readonly Dictionary<string, int> C = new Dictionary<string, int>();
            public int Level = 1, Day = 100; public readonly List<string> Played = new List<string>();
            public int Count(string n) => C.TryGetValue(n, out var v) ? v : 0;
            public void Did(string n, int k = 1) => C[n] = Count(n) + k;
            public string[] Play()
            {
                var now = new List<string>();
                for (var g = 0; g < 200; g++)
                {
                    var s = StoryDirector.Next(Book, St, Level, Spots, Count, Day); if (s == null) break;
                    StoryDirector.MarkSeen(St, Book, s, Count, Day); now.Add(s.Id);
                }
                Played.AddRange(now); return now.ToArray();
            }
        }

        private static Island Fresh() { var i = new Island(); StoryDirector.Init(i.St, Book, false, 1, None, NoEvent, 100); return i; }

        [Test]
        public void Hikaye_oyunla_birlikte_bastan_sona_yurur()
        {
            var i = Fresh();
            CollectionAssert.AreEqual(new[] { "intro", "ch1_open" }, i.Play()); Assert.IsTrue(i.St.IntroSeen);
            Assert.IsEmpty(i.Play(), "Kıskaç'a gitmeden sıradaki yok"); Assert.AreEqual(1, Book.ChapterFor(i.St));
            i.Did("kiskac_met"); CollectionAssert.AreEqual(new[] { "ch1_coconut" }, i.Play());
            i.Did("coconut_delivered"); CollectionAssert.AreEqual(new[] { "ch1_thanks" }, i.Play()); Assert.IsTrue(Book.ChapterDone(i.St, 1));
            i.Did("mavi_arrived"); CollectionAssert.AreEqual(new[] { "ch2_open" }, i.Play());
            i.Did(Pofi.Logic.App.Guide.BoardCounter); CollectionAssert.AreEqual(new[] { "ch2_board" }, i.Play());
            i.Spots.Add("spot_hut_fog"); CollectionAssert.AreEqual(new[] { "ch2_fog" }, i.Play());
            i.Did("hut_built"); CollectionAssert.AreEqual(new[] { "ch2_close" }, i.Play());
            Assert.AreEqual(PusMood.Absent, StoryDirector.Pus(i.St));
            i.Spots.Add("spot_fog_cove"); CollectionAssert.AreEqual(new[] { "ch3_sheep" }, i.Play()); Assert.AreEqual(PusMood.Sheep, StoryDirector.Pus(i.St));
            i.Day++; CollectionAssert.AreEqual(new[] { "ch3_close" }, i.Play(), "sıradaki bölüm aynı gün yığılmaz");
            i.Day++; CollectionAssert.AreEqual(new[] { "ch4_open" }, i.Play());
            i.Spots.Add("spot_pier_bridge"); CollectionAssert.AreEqual(new[] { "ch4_close" }, i.Play()); Assert.IsTrue(i.St.Pages.Contains("page_1"), "Tosbi sayfayı verir");
            i.Day++; CollectionAssert.AreEqual(new[] { "ch5_open" }, i.Play());
            i.Spots.Add("spot_cave_path"); CollectionAssert.AreEqual(new[] { "ch5_close" }, i.Play());
            i.Day++; CollectionAssert.AreEqual(new[] { "ch6_open" }, i.Play());
            i.Spots.Add("spot_lighthouse"); CollectionAssert.AreEqual(new[] { "ch6_close" }, i.Play()); Assert.AreEqual(PusMood.Absent, StoryDirector.Pus(i.St), "Pus ürküp kaçtı");
            i.Did("lighthouse_lit"); i.Did("beam_played"); CollectionAssert.AreEqual(new[] { "ch6_nur" }, i.Play());
            i.Day++; CollectionAssert.AreEqual(new[] { "ch7_open" }, i.Play()); Assert.AreEqual(PusMood.Hiding, StoryDirector.Pus(i.St));
            i.Did("pus_found"); CollectionAssert.AreEqual(new[] { "ch7_found" }, i.Play());
            i.Did("pus_found"); Assert.IsEmpty(i.Play()); i.Did("pus_found"); CollectionAssert.AreEqual(new[] { "ch7_truth" }, i.Play());
            i.Did("festival_lit"); i.Level = 4; Assert.IsEmpty(i.Play());
            i.Level = 12; CollectionAssert.AreEqual(new[] { "ch7_invite", "grow_genc", "grow_yetiskin" }, i.Play(), "önce ana hikâye; davetten önceki şenlik sayılmaz");
            i.Did("festival_lit"); CollectionAssert.AreEqual(new[] { "ch7_close" }, i.Play()); Assert.AreEqual(PusMood.Friend, StoryDirector.Pus(i.St));
            i.Did("climb_played"); i.Day++; i.Level = 13; CollectionAssert.AreEqual(new[] { "ch8_open" }, i.Play());
            i.Did("climb_played"); CollectionAssert.AreEqual(new[] { "ch8_peak" }, i.Play());
            i.Did("beam_played"); CollectionAssert.AreEqual(new[] { "ch8_light" }, i.Play());
            i.Day++; CollectionAssert.AreEqual(new[] { "ch8_close" }, i.Play()); Assert.AreEqual(PusMood.Rain, StoryDirector.Pus(i.St));
            Assert.AreEqual(8, Book.ChapterFor(i.St)); for (var c = 1; c <= 8; c++) Assert.IsTrue(Book.ChapterDone(i.St, c), c + ". bölüm");
            Assert.AreEqual(i.Played.Count, i.Played.Distinct().Count(), "sahne bir kez");
        }

        [Test]
        public void Taslar_hikayeyi_gecince_yanlis_soz_soylenmez()
        {
            var i = Fresh(); foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", "hut_built", Pofi.Logic.App.Guide.BoardCounter }) i.Did(e);
            foreach (var s in TestData.Load().SunBook.Spots) i.Spots.Add(s.Id);
            var played = i.Play();
            CollectionAssert.DoesNotContain(played, "ch4_open", "köprü bitmişken 'köprü yarım' denmez"); CollectionAssert.DoesNotContain(played, "ch5_open"); CollectionAssert.DoesNotContain(played, "ch6_open");
            Assert.AreEqual("ch6_close", played.Last(), "aynı gün fenere kadar yetişir"); Assert.IsTrue(i.St.Seen.Contains("ch4_open"), "Tosbi yine de adada");
        }

        [Test]
        public void Yarim_is_gunde_bir_ve_sirayla()
        {
            var i = Fresh(); i.Play(); foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", Pofi.Logic.App.Guide.BoardCounter }) i.Did(e); i.Play();
            i.C["star_teamwork"] = 15; i.C["star_focus"] = 1;
            CollectionAssert.AreEqual(new[] { "job_teamwork_1" }, i.Play()); Assert.IsEmpty(i.Play());
            i.Day++; CollectionAssert.AreEqual(new[] { "job_teamwork_2" }, i.Play()); i.Day++; i.Play(); i.Day++; CollectionAssert.AreEqual(new[] { "job_focus_1" }, i.Play());
            Assert.AreEqual(3, Book.JobStep(i.St, "teamwork")); Assert.AreEqual(1, Book.JobStep(i.St, "focus"));
            var s = new GameState { ChildId = "c" }; s.Skills.Stars["teamwork"] = 7; s.Counters.Totals["hut_built"] = 1;
            Assert.AreEqual(7, StoryDirector.Count(s, "star_teamwork")); Assert.AreEqual(1, StoryDirector.Count(s, "hut_built")); Assert.AreEqual(0, StoryDirector.Count(s, "yok"));
        }

        [Test]
        public void Rehberi_atlayan_ve_eski_kayitli_oyuncu_takilmaz()
        {
            var s = new GameState { ChildId = "c" }; Assert.AreEqual(0, StoryDirector.Count(s, "board_guided")); Assert.AreEqual(0, StoryDirector.Count(s, "lighthouse_lit"));
            s.Counters.Totals["mavi_arrived"] = 1; s.SunStones.Placed["spot_hut_fog"] = 1; s.Gather.HutBuilt = true; s.Events.FinalCelebrated = true;
            foreach (var n in new[] { "kiskac_met", "coconut_delivered", "board_guided", "hut_built", "lighthouse_lit" }) Assert.AreEqual(1, StoryDirector.Count(s, n), n);
        }

        [Test]
        public void Saat_geri_alininca_gun_yeniden_sayilmaz()
        {
            Assert.IsTrue(StoryDirector.NewDay(101, 100)); Assert.IsFalse(StoryDirector.NewDay(100, 100)); Assert.IsFalse(StoryDirector.NewDay(99, 100));
            Assert.IsTrue(StoryDirector.NewDay(60, 100), "çok ileri kalmış saat düzeltildi");
        }

        [Test]
        public void Pus_yokken_onunla_konusulmaz()
        {
            var i = Fresh(); foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", "hut_built", Pofi.Logic.App.Guide.BoardCounter }) i.Did(e);
            foreach (var x in new[] { "spot_hut_fog", "spot_fog_cove", "spot_pier_bridge", "spot_cave_path", "spot_lighthouse" }) i.Spots.Add(x);
            i.Play(); Assert.IsTrue(i.St.Seen.Contains("ch6_close")); i.Did("star_kindness", 5); i.Day++;
            CollectionAssert.DoesNotContain(i.Play(), "job_kindness_1"); i.Did("lighthouse_lit"); i.Did("beam_played"); i.Play(); i.Day++;
            i.Play(); i.Did("pus_found"); CollectionAssert.AreEqual(new[] { "ch7_found", "job_kindness_1" }, i.Play().Where(x => !x.StartsWith("ex_")), "bulununca atkı sürer");
        }

        [Test]
        public void Eski_surume_donup_gelen_kayit_ve_sisli_yer()
        {
            var i = Fresh(); i.Play(); i.St.Seen.Add("ch7_open"); i.St.Seen.Add("ch7_close"); i.St.Seen.Add("ch8_close");
            Assert.IsFalse(StoryDirector.Init(i.St, Book, true, 14, i.Spots, i.Count, i.Day)); Assert.AreEqual(PusMood.Absent, StoryDirector.Pus(i.St)); Assert.AreEqual(1, Book.ChapterFor(i.St)); Assert.IsTrue(i.St.Seen.Contains("ch1_open"));
            var m = new Island { Level = 15 }; m.Spots.Add("spot_hut_fog"); m.Spots.Add("spot_fog_cove"); foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", "hut_built", "lighthouse_lit" }) m.Did(e);
            StoryDirector.Init(m.St, Book, true, 15, m.Spots, m.Count, m.Day); m.Play(); Assert.IsFalse(m.St.Seen.Contains("ch4_close"), "köprü hâlâ sisli"); Assert.AreEqual(PusMood.Sheep, StoryDirector.Pus(m.St));
        }

        [Test]
        public void Onculu_yasanmamis_yan_sahne_izlenmis_sayilmaz()
        {
            var st = new StoryState(); StoryDirector.Init(st, Book, true, 4, None, e => e == "leaves_danced" || e == "pus_rained" || e == "reef_played" ? 1 : 0, 5);
            Assert.IsFalse(st.Seen.Contains("ex_leaf")); Assert.IsFalse(st.Seen.Contains("ex_rain")); Assert.IsTrue(st.IntroSeen);
        }

        [Test]
        public void Eski_oyuncuya_gecmis_sahneler_yigilmaz()
        {
            // eski dokuz bölümlük hikâyeyi bitirmiş oyuncu: fenere kadarki sahneler Defter'de, dönüm noktası ve sonrası yeni
            var i = new Island { Level = 15 }; i.St.Initialized = true; i.St.IntroSeen = true; i.St.Pages.Add("page_3"); i.St.Friendship["mavi"] = 2;
            foreach (var id in new[] { "intro", "ch1_open", "ch1_board", "ch2_open", "ch2_fog", "ch4_open", "ch9_close" }) i.St.Seen.Add(id);
            foreach (var s in TestData.Load().SunBook.Spots) i.Spots.Add(s.Id);
            foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", "hut_built", "lighthouse_lit", "beam_played", "festival_lit", "climb_played", "star_teamwork", "leaves_danced" }) i.Did(e);
            Assert.IsTrue(StoryDirector.Init(i.St, Book, true, 15, i.Spots, i.Count, i.Day), "hikâye yenilendi"); Assert.IsFalse(StoryDirector.Init(i.St, Book, true, 15, i.Spots, i.Count, i.Day), "bir kez");
            CollectionAssert.AreEqual(new[] { "ch6_close", "ch6_nur" }, i.Play().Where(x => !Book.Scene(x).Side)); Assert.IsFalse(i.St.Seen.Contains("ch9_close"));
            Assert.IsTrue(i.St.Pages.Contains("page_3")); Assert.AreEqual(2, i.St.Friendship["mavi"]); Assert.IsTrue(i.St.Seen.Contains("ch4_open"));
            i.Day++; CollectionAssert.AreEqual(new[] { "ch7_open" }, i.Play().Where(x => !Book.Scene(x).Side));

            // yolun ortasındaki oyuncu: yalnız en son yaşadığı an oynar
            var m = new Island { Level = 7 }; m.Spots.Add("spot_hut_fog"); m.Spots.Add("spot_fog_cove"); foreach (var e in new[] { "kiskac_met", "coconut_delivered", "mavi_arrived", "hut_built" }) m.Did(e);
            Assert.IsFalse(StoryDirector.Init(m.St, Book, true, 7, m.Spots, m.Count, m.Day)); Assert.IsTrue(m.St.IntroSeen, "eski oyuncu filmi görmez");
            CollectionAssert.AreEqual(new[] { "ch3_sheep" }, m.Play().Where(x => !Book.Scene(x).Side)); Assert.GreaterOrEqual(StoryDirector.Replayable(Book, m.St).Count, 5, "Defter'de durur");
            // rehberin ilk adımlarındaki oyuncu
            var y = new Island { Level = 2 }; StoryDirector.Init(y.St, Book, true, 2, None, y.Count, y.Day); CollectionAssert.AreEqual(new[] { "ch1_open" }, y.Play());
        }

        [Test]
        public void Yas_grubuna_gore_metin()
        {
            var l = new StoryLine { Text = "Uzun cümle", Short = "Kısa", Teen = "Esprili" };
            Assert.AreEqual("Kısa", StoryDirector.Text(l, AgeBand.A));
            Assert.AreEqual("Kısa", StoryDirector.Text(l, AgeBand.K));
            Assert.AreEqual("Uzun cümle", StoryDirector.Text(l, AgeBand.B));
            Assert.AreEqual("Esprili", StoryDirector.Text(l, AgeBand.C));
            Assert.AreEqual("Uzun cümle", StoryDirector.Text(new StoryLine { Text = "Uzun cümle" }, AgeBand.C));
            Assert.Greater(StoryDirector.AutoAdvance(AgeBand.K), 0f);
            Assert.AreEqual(0f, StoryDirector.AutoAdvance(AgeBand.B));
            // sohbet hızı (26 Ekim 2026): cümle başına en az 3 sn (K 4 sn), uzun cümlede okuma süresi
            Assert.AreEqual(3f, StoryDirector.LineHold(AgeBand.B, 10));
            Assert.AreEqual(4f, StoryDirector.LineHold(AgeBand.K, 10));
            Assert.Greater(StoryDirector.LineHold(AgeBand.C, 90), 6f);
            var st = new StoryState(); Assert.AreEqual(0, Book.ChapterFor(st)); st.Seen.Add("job_focus_1"); Assert.AreEqual(0, Book.ChapterFor(st), "yan sahne bölüm açmaz");
            st.Seen.Add("ch4_open"); Assert.AreEqual(4, Book.ChapterFor(st)); Assert.IsFalse(Book.ChapterDone(st, 4));
        }

        [Test]
        public void Mevsimler_gercek_takvimden()
        {
            Assert.AreEqual(Season.Autumn, Seasons.For(Local));
            Assert.AreEqual(Season.Winter, Seasons.For(new DateTime(2027, 1, 10)));
            Assert.AreEqual(Season.Spring, Seasons.For(new DateTime(2027, 4, 1)));
            Assert.AreEqual(Season.Summer, Seasons.For(new DateTime(2027, 7, 1)));
            Assert.IsTrue(Seasons.HolidayLights(new DateTime(2026, 12, 25)));
            Assert.IsTrue(Seasons.HolidayLights(new DateTime(2027, 1, 5)));
            Assert.IsFalse(Seasons.HolidayLights(new DateTime(2027, 1, 6)));
            Assert.IsFalse(Seasons.HolidayLights(new DateTime(2026, 12, 19)));
        }

        [Test]
        public void Gunluk_gunun_anilarini_yazar_puan_yok()
        {
            var st = new StoryState(); var c = new Counters();
            Assert.IsNull(Diary.Record(st, c, Local), "boş günde sayfa yok");
            c.Add("pet_fed", 2, Local); c.Add("gathered", 4, Local); c.Add("tasks_approved", 1, Local); c.Add("item_bought", 1, Local);
            var e = Diary.Record(st, c, Local);
            Assert.AreEqual(Diary.MaxLines, e.Lines.Count);
            Assert.AreEqual("diary.task", e.Lines[0].Key, "gerçek görev en üstte");
            Assert.AreEqual("4", e.Lines[1].Args[0]);
            Diary.Record(st, c, Local);
            Assert.AreEqual(1, st.Diary.Count, "aynı gün güncellenir");
            for (var d = 1; d <= 70; d++) { c.Add("pet_fed", 1, Local.AddDays(d)); Diary.Record(st, c, Local.AddDays(d)); }
            Assert.AreEqual(Diary.Keep, st.Diary.Count);
        }

        [Test]
        public void Gorunen_istek_kisi_basina_bir_gunlukte_en_cok_iki()
        {
            RequestDef D(string id, string who) => new RequestDef { Id = id, Who = who };
            var defs = new List<RequestDef> { D("a1", "a"), D("a2", "a"), D("b1", "b"), D("c1", "c"), D("hikaye", "a") };
            var st = new StoryState(); foreach (var d in defs) st.Requests.Add(new OpenRequest { Id = d.Id });
            CollectionAssert.AreEqual(new[] { "hikaye", "b1", "c1" }, ResidentRequests.Visible(st, defs, "hikaye").Select(d => d.Id).ToArray());
            st.Requests.RemoveAll(o => o.Id == "hikaye");
            CollectionAssert.AreEqual(new[] { "a1", "b1" }, ResidentRequests.Visible(st, defs, "hikaye").Select(d => d.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "b1", "c1" }, ResidentRequests.Visible(st, defs, "hikaye", w => w != "a").Select(d => d.Id).ToArray());
        }

        [Test]
        public void Pus_yagmuru_tarih_geri_alininca_yeniden_yagmaz()
        {
            var s = new StoryState(); Assert.IsTrue(s.CanRain(100)); s.Rained(100);
            Assert.IsFalse(s.CanRain(100)); Assert.IsFalse(s.CanRain(98)); Assert.IsTrue(s.CanRain(101));
            s.Rained(400);   // saat yanlışlıkla çok ileri
            Assert.IsFalse(s.CanRain(100), "ileri gitmeden önceki gün de kullanılmış sayılır");
            Assert.IsTrue(s.CanRain(101), "yanlış kurulmuş ileri tarih yağmuru sonsuza dek kapatmaz"); s.Rained(101);
            Assert.IsFalse(s.CanRain(101)); Assert.IsFalse(s.CanRain(90)); Assert.IsTrue(s.CanRain(102));
            Assert.IsFalse(s.CanRain(400), "geri dönünce aynı gün yeniden yağmaz");
        }

        [Test]
        public void Taninmayan_alan_kaydedince_korunur()
        {
            var json = SaveCodec.Serialize(new GameState { ChildId = "c1" }, Local).Replace("\"Story\":{", "\"Gelecek\":{\"x\":1},\"Story\":{\"YeniAlan\":7,").Replace("\"Voyage\":{", "\"Voyage\":{\"Rota\":5,");
            var s = SaveCodec.Deserialize(json); Assert.IsNotNull(s);
            var again = SaveCodec.Serialize(s, Local);
            StringAssert.Contains("\"Gelecek\":{\"x\":1}", again); StringAssert.Contains("\"YeniAlan\":7", again); StringAssert.Contains("\"Rota\":5", again);
        }

        [Test]
        public void Adali_istekleri_gunde_bir_en_cok_iki_coin_yok()
        {
            var defs = Book.Requests; var st = new StoryState();
            ResidentRequests.Refresh(st, defs, 100, 3, "c1");
            ResidentRequests.Refresh(st, defs, 100, 3, "c1");
            Assert.AreEqual(1, st.Requests.Count, "günde bir");
            ResidentRequests.Refresh(st, defs, 101, 3, "c1");
            ResidentRequests.Refresh(st, defs, 102, 3, "c1");
            Assert.AreEqual(ResidentRequests.MaxOpen, st.Requests.Count, "en çok iki, süre dolmaz");
            Assert.IsTrue(st.Requests.All(o => defs.First(d => d.Id == o.Id).MinLevel <= 3));
            Assert.AreEqual(2, st.Requests.Select(o => defs.First(d => d.Id == o.Id).Who).Distinct().Count(), "bir adalının tek açık isteği");
            var hid = new StoryState(); hid.Requests.Add(new OpenRequest { Id = defs.First(d => d.Who == "tosbi").Id, Day = 1 });
            for (var d = 2; d < 40; d++) ResidentRequests.Refresh(hid, defs, d, 15, "c1", w => w != "tosbi");
            Assert.AreEqual(3, hid.Requests.Count, "görünmeyen istek sınırı doldurmaz"); Assert.AreEqual(1, hid.Requests.Count(o => defs.First(d => d.Id == o.Id).Who == "tosbi"));
            var have = new Dictionary<string, int> { ["stone"] = 9, ["branch"] = 9, ["wood"] = 9, ["food_coconut"] = 9 };
            var id = st.Requests[0].Id;
            var done = ResidentRequests.Fulfill(st, defs, id, k => have.TryGetValue(k, out var n) ? n : 0, (k, n) => have[k] -= n);
            Assert.IsNotNull(done);
            Assert.AreEqual(9 - done.Count, have[done.Need]);
            Assert.AreEqual(1, st.Friendship[done.Who]);
            Assert.AreEqual(1, st.Requests.Count);
            Assert.IsNull(ResidentRequests.Fulfill(st, defs, "yok", _ => 99, (k, n) => { }));
            Assert.IsTrue(defs.All(d => d.Need != "coin" && d.RewardItem != "coin"), "coin yalnız gerçek görevden");
        }

        [Test]
        public void Adali_istegi_malzemeyle_karsilanir_odul_esya()
        {
            var data = TestData.Load();
            var s = new GameState { ChildId = "c1" };
            s.Story.Requests.Add(new OpenRequest { Id = "req_kiskac_stone", Day = 1 });
            Assert.IsNull(Residents.Fulfill(s, data, "req_kiskac_stone"), "taş yokken olmaz");
            s.Gather.Materials[Gathering.Stone] = 5;
            var d = Residents.Fulfill(s, data, "req_kiskac_stone");
            Assert.IsNotNull(d);
            Assert.AreEqual(2, Gathering.Count(s.Gather, Gathering.Stone), "3 taş verildi");
            Assert.IsTrue(s.Inventory.Owns("decor_sandcastle"), "ödül eşyası");
            Assert.AreEqual(1, s.Story.Friendship["kiskac"]);
            Assert.IsTrue(Residents.Home.ContainsKey(d.Who));
            foreach (var r in Book.Requests) Assert.IsTrue(Residents.Home.ContainsKey(r.Who), r.Id + " adalının yeri var");
        }

        [Test]
        public void Gunun_surprizleri_belirlenimci_ve_bir_kez()
        {
            var defs = Book.Surprises;
            var a = DailySurprises.ForDay(defs, 200, "c1", 5).Select(s => s.Id).ToList();
            var b = DailySurprises.ForDay(defs, 200, "c1", 5).Select(s => s.Id).ToList();
            CollectionAssert.AreEqual(a, b);
            Assert.AreEqual(3, a.Count);
            Assert.IsTrue(DailySurprises.ForDay(defs, 200, "c1", 1).All(s => s.MinLevel <= 1));
            var st = new StoryState();
            Assert.IsTrue(DailySurprises.Take(st, 200, a[0]));
            Assert.IsFalse(DailySurprises.Take(st, 200, a[0]), "aynı gün ikinci kez ödül yok");
            Assert.IsTrue(DailySurprises.Take(st, 201, a[0]), "ertesi gün yeniden");
        }

        [Test]
        public void Surprizler_kiyida_ya_da_iceride_belirlenimci_yerde()
        {
            var terrain = TestData.Terrain();
            var defs = Book.Surprises;
            var a = SurprisePlaces.Place(defs, 300, "c1", terrain);
            var b = SurprisePlaces.Place(defs, 300, "c1", terrain);
            Assert.GreaterOrEqual(a.Count, defs.Count - 1, "neredeyse hepsine yer bulunur");
            CollectionAssert.AreEqual(a.Select(s => s.X), b.Select(s => s.X));
            foreach (var s in a)
            {
                Assert.IsTrue(terrain.Walkable(s.X, s.Z), s.Def.Id);
                var h = terrain.Height(s.X, s.Z);
                if (SurprisePlaces.Shore(s.Def.Kind)) Assert.LessOrEqual(h, SurprisePlaces.ShoreTop, s.Def.Id + " kıyıda");
                else Assert.Greater(h, SurprisePlaces.ShoreTop, s.Def.Id + " içeride");
            }
        }

        /// <summary>
        /// "Adada bir sürpriz bul" görevi her gün tamamlanabilir (26 Aralık 2026, 3. seviyede oklar boş yere götürüyordu): her seviyede en az bir
        /// sürpriz vardır ve hepsine Evim'in kapısından yürünerek, düğmenin çıktığı uzaklığa kadar varılır.
        /// </summary>
        [Test]
        public void Her_gun_her_surprize_yuruyerek_varilir()
        {
            var terrain = TestData.Terrain();
            var home = terrain.Regions.First(r => r.Id == "region_home"); var (hx, hz) = terrain.Door(home);
            var bad = new System.Collections.Generic.List<string>();
            foreach (var child in new[] { "c1", "cocuk-2" })
                foreach (var level in new[] { 1, 3, 6 })
                    for (var day = 700; day < 712; day++)
                    {
                        var spots = SurprisePlaces.Place(DailySurprises.ForDay(Book.Surprises, day, child, level), day, child, terrain);
                        if (spots.Count == 0) bad.Add($"{child} sv{level} gün {day}: sürpriz yok");
                        foreach (var s in spots)
                        {
                            var path = terrain.FindPath(hx, hz, s.X, s.Z);
                            var far = path == null || path.Count == 0 ? 999f : (float)Math.Sqrt(Math.Pow(path[path.Count - 1].x - s.X, 2) + Math.Pow(path[path.Count - 1].z - s.Z, 2));
                            if (far > 2.4f) bad.Add($"{child} sv{level} gün {day} {s.Def.Id} ({s.X:0}; {s.Z:0}): {far:0.0} m kala yol bitiyor");
                        }
                    }
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(12)));
        }

        /// <summary>Aynı kural Pus'un saklandığı köşeler ve bütün kapılar için: ok gösterilen her yere yürüyerek varılır.</summary>
        [Test]
        public void Pusun_yerlerine_ve_butun_kapilara_yuruyerek_varilir()
        {
            var terrain = TestData.Terrain(); var bad = new System.Collections.Generic.List<string>();
            var (hx, hz) = terrain.Door(terrain.Regions.First(r => r.Id == "region_home"));
            void Check(string who, float x, float z, float ok)
            {
                var path = terrain.FindPath(hx, hz, x, z);
                var far = path == null || path.Count == 0 ? (Math.Abs(x - hx) + Math.Abs(z - hz) < 1f ? 0f : 999f) : (float)Math.Sqrt(Math.Pow(path[path.Count - 1].x - x, 2) + Math.Pow(path[path.Count - 1].z - z, 2));
                if (far > ok) bad.Add($"{who} ({x:0}; {z:0}): {far:0.0} m kala yol bitiyor");
            }
            for (var day = 0; day < PusPlaces.All.Length; day++) { var p = PusPlaces.Today(terrain, day); Check("Pus " + day, p.x, p.z, 3.2f); }
            foreach (var r in terrain.Regions) { var d = terrain.Door(r); Check(r.Id, d.x, d.z, 2.4f); }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Bekcinin_sayfalari_bolum_acilinca_yerinde_bulunur()
        {
            var st = new StoryState();
            Assert.IsNull(LorePages.OnRegion(Book, st, 4, "region_pier"), "5. bölümden önce iskele sayfası yok");
            Assert.AreEqual("page_5", LorePages.OnRegion(Book, st, 5, "region_pier").Id);
            Assert.IsNull(LorePages.OnRegion(Book, st, 5, "region_pier"), "bir kez");
            Assert.AreEqual("page_2", LorePages.OnSparkle(Book, st, 5, 100).Id);
            Assert.IsNull(LorePages.OnSparkle(Book, st, 5, 100), "parıltıdan günde bir");
            Assert.AreEqual("page_4", LorePages.OnSparkle(Book, st, 5, 101).Id);
            StoryDirector.MarkSeen(st, Book, Book.Scene("ch4_close"), NoEvent, 1);   // page_1: Tosbi köprü bitince verir
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 5 }, LorePages.Found(Book, st).Select(p => p.Number));
            Assert.AreEqual("page_9", LorePages.OnPlace(Book, st, 6, LorePages.Lighthouse).Id);
        }

        [Test]
        public void Okti_tepkisi_art_arda_ayni_olmaz()
        {
            var st = new StoryState(); string last = null;
            for (var i = 0; i < 12; i++) { var r = OktiReactions.Next(st); Assert.AreNotEqual(last, r); last = r; }
            Assert.AreEqual(OktiReactions.All.Length, OktiReactions.All.Distinct().Count());
        }

        [Test]
        public void Yukleme_gorseli_ulasilan_bolumden_ve_tekrar_etmez()
        {
            var st = new StoryState(); string last = null;
            for (var i = 0; i < 10; i++)
            {
                var a = LoadingArts.Pick(Book, st, 2, i * 7919);
                Assert.LessOrEqual(a.Chapter, 2, "sürpriz bozulmaz");
                Assert.AreNotEqual(last, a.Id);
                last = a.Id;
            }
            CollectionAssert.Contains(new[] { "load_beach", "load_okti", "load_lighthouse" }, LoadingArts.Pick(Book, new StoryState(), 0, 5).Id, "giriş bölümü: Y1–Y3");
            var ready = new System.Collections.Generic.HashSet<string> { "load_okti" };
            Assert.AreEqual("load_okti", LoadingArts.Pick(Book, new StoryState(), 9, 3, ready.Contains).Id, "görseli olmayan seçilmez");
        }

        [Test]
        public void Santiye_malzeme_geldikce_yukselir()
        {
            var g = new GatherState();
            Assert.AreEqual(0, Gathering.HutStage(g));
            g.Materials[Gathering.Wood] = 3;
            Assert.AreEqual(1, Gathering.HutStage(g));
            g.Materials[Gathering.Wood] = 6; g.Materials[Gathering.Branch] = 4;
            Assert.AreEqual(2, Gathering.HutStage(g));
            g.Materials[Gathering.Stone] = 9;
            Assert.AreEqual(3, Gathering.HutStage(g), "fazlası sayılmaz, hazır");
            Assert.AreEqual(1f, Gathering.HutProgress(g));
            Assert.IsTrue(Gathering.Build(g));
            Assert.AreEqual(4, Gathering.HutStage(g));
        }

        [Test]
        public void Hikaye_kaydi_saklanir()
        {
            var s = new GameState { ChildId = "c" };
            s.Story.Seen.Add("intro"); s.Story.IntroSeen = true; s.Story.Pages.Add("page_1");
            var back = SaveCodec.Deserialize(SaveCodec.Serialize(s, DateTime.UtcNow));
            Assert.IsTrue(back.Story.IntroSeen);
            Assert.IsTrue(back.Story.Seen.Contains("intro"));
            Assert.IsTrue(back.Story.Pages.Contains("page_1"));
            Assert.IsTrue(back.Settings.StoryOn, "hikâye varsayılan açık");
        }
    }
}
