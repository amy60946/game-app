using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Beam;
using Pofi.Logic.Cards;
using Pofi.Logic.Home;
using Pofi.Logic.Island;
using Pofi.Logic.Pet;
using Pofi.Logic.Places;
using Pofi.Logic.Profile;
using Pofi.Logic.Reef;
using Pofi.Logic.Runner;
using Pofi.Logic.Services;
using Pofi.Logic.Services.Mock;
using Pofi.Logic.State;
using Pofi.Logic.Story;
using Pofi.Logic.Tasks;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// 27 Aralık 2026 (Oguz: "her fonksiyon en az bir kere tetiklensin, sonucu okunsun, doğruluğu teyit edilsin"): kapsam ölçümünde (<c>tools/kapsam.sh</c>)
    /// hiçbir testin çalıştırmadığı işlevler. Her satır beklenen sonucu da denetler.
    /// </summary>
    public class EveryFunctionTests
    {
        private static readonly DateTime Utc = new DateTime(2026, 12, 27, 9, 0, 0, DateTimeKind.Utc);

        // ------------------------------------------------------------ doğa ağları

        private static void Solid(TreeMesh m, string who, float span)
        {
            Assert.Greater(m.Triangles, 0, who); Assert.AreEqual(m.V.Count, m.N.Count, who); Assert.AreEqual(m.Count * 2, m.Uv.Count, who); Assert.AreEqual(m.Count * 4, m.C.Count, who);
            Assert.IsTrue(m.V.All(float.IsFinite) && m.N.All(float.IsFinite) && m.Uv.All(float.IsFinite) && m.C.All(float.IsFinite), who + " sonsuz sayı");
            Assert.IsTrue(m.T.All(i => i >= 0 && i < m.Count), who + " üçgen dizini"); Assert.Less(m.V.Max(Math.Abs), span, who + " taşma");
            for (var i = 0; i < m.Count; i++) { var l = Math.Sqrt(m.N[i * 3] * m.N[i * 3] + m.N[i * 3 + 1] * m.N[i * 3 + 1] + m.N[i * 3 + 2] * m.N[i * 3 + 2]); Assert.That(l, Is.InRange(0.98, 1.02), who + " yüzey yönü"); }
            // üçgenin sarım yönü yüzey yönüyle aynı: tersse o yüz oyunda çizilmez (kütüğün kesik ucu böyle görünmüyordu)
            var ters = 0; for (var t = 0; t < m.T.Count; t += 3) { P3 P(int k) => new P3(m.V[m.T[t + k] * 3], m.V[m.T[t + k] * 3 + 1], m.V[m.T[t + k] * 3 + 2]); P3 a = P(0), b = P(1), c = P(2); float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z; var i = m.T[t] * 3;
                var d = (uy * vz - uz * vy) * m.N[i] + (uz * vx - ux * vz) * m.N[i + 1] + (ux * vy - uy * vx) * m.N[i + 2]; if (d < -1e-7f) ters++; }
            Assert.LessOrEqual(ters, 2, who + ": içe bakan yüz (oyunda delik görünür)");
        }

        [Test]
        public void Her_kaya_magara_agzi_kutuk_mantar_ve_kopru_saglam_ag_verir()
        {
            foreach (RockKind k in Enum.GetValues(typeof(RockKind))) for (var v = 0; v < 3; v++) { var far = NatureShape.Stone(k, v, 1); var near = NatureShape.Stone(k, v, 3); Solid(far, k + " uzak", 3f); Solid(near, k + " yakın", 3f); Assert.Less(far.Triangles, near.Triangles, k + " uzak hâli daha hafif"); Assert.That(NatureShape.Shape(k, v).Top, Is.InRange(0.05f, 3f), k + " tepe"); }
            for (var v = 0; v < 2; v++) { Solid(NatureShape.CaveMouth(v), "mağara", 12f); Solid(NatureShape.Rooted(v, 1f), "köklü ağaç", 40f); Solid(NatureShape.Driftwood(v), "sürüklenmiş ağaç", 2f); Solid(NatureShape.Log(v, 2f, 0.3f), "kütük", 4f); Solid(NatureShape.Stump(v), "kesik gövde", 4f); Solid(NatureShape.Mushrooms(v), "mantar", 4f); }
            Solid(NatureShape.BounceShroom(), "zıplatan mantar", 6f); Solid(NatureShape.LogBridge(6f, 1.6f), "kütük köprü", 8f); Solid(NatureShape.RopeBridge(10f, 1.4f), "ip köprü", 12f);
            var pole = new TreeMesh(); NatureShape.Pole(pole, new[] { new P3(0f, 0f, 0f), new P3(0f, 1f, 0f), new P3(0f, 2f, 0f) }, 0.1f, 0.05f, 8, true); Solid(pole, "direk", 3f);
            Assert.AreEqual(0f, NatureShape.Sag(5f, 10f), 1e-4f, "köprü ucunda sarkma yok"); Assert.Less(NatureShape.Sag(0f, 10f), -0.1f, "ortada sarkar");
        }

        // ------------------------------------------------------------ sahte sunucu (deneme kodları ve önizleme bunu kullanır)

        [Test]
        public async Task Deneme_sunucusu_gercegi_gibi_davranir()
        {
            var b = new MockBackend(TestData.Load()) { Today = new DateTime(2026, 12, 27) }; b.AgeBand = "K"; Assert.AreEqual("K", b.AgeBand);
            var w = await b.ClaimWelcomeAsync(); Assert.IsTrue(w.Ok); Assert.AreEqual(MockBackend.WelcomeCoins, w.Coins); Assert.IsTrue((await b.ClaimWelcomeAsync()).AlreadyClaimed, "ikinci kez verilmez"); Assert.AreEqual(w.Balance, await b.GetBalanceAsync());
            b.Offline = true; Assert.AreEqual(ServiceError.Network, (await b.ClaimWelcomeAsync()).Error); Assert.ThrowsAsync<OperationCanceledException>(() => b.GetBalanceAsync()); Assert.IsNull(await b.WeeklyGoalAsync()); Assert.IsNull(await b.LoadRemoteAsync()); b.Offline = false;
            await b.SaveLocalAsync("{\"a\":1}"); Assert.AreEqual("{\"a\":1}", await b.LoadLocalAsync()); Assert.IsNull(await b.MediaUrlAsync("x")); Assert.IsNotNull(await b.WeeklyGoalAsync());
            DemoParent.EnsureMail(b, Utc); var n = b.Messages.Count; Assert.Greater(n, 0); DemoParent.EnsureMail(b, Utc); Assert.AreEqual(n, b.Messages.Count, "mektuplar iki kez gelmez");
        }

        [Test]
        public async Task Deneme_ebeveyni_tekrar_dene_ve_ret_der()
        {
            var b = new MockBackend(TestData.Load()); foreach (var id in new[] { "a", "b" }) b.ParentAssign(id, "2026-12-27", id, 5);
            foreach (var t in b.AllTasks.ToList()) Assert.AreEqual(ServiceError.None, await b.SetStatusAsync(t.Key, ChildTaskStatus.ChildDone));
            Assert.AreEqual(2, DemoParent.RetryAll(b, "bir daha")); Assert.IsTrue(b.AllTasks.All(t => t.Retry && t.Status == ChildTaskStatus.Assigned && t.ParentNote == "bir daha")); Assert.AreEqual(0, DemoParent.RetryAll(b));
            b.ParentReject("a|2026-12-27", "olmadı"); Assert.AreEqual(ChildTaskStatus.RejectedByParent, b.AllTasks.First(t => t.TaskId == "a").Status); Assert.AreEqual(0, b.Coins, "ret inci vermez");
        }

        // ------------------------------------------------------------ hikâye, mevsim, metin

        [Test]
        public void Mevsim_istek_ve_ad_islevleri()
        {
            Assert.IsTrue(Seasons.Snow(new DateTime(2026, 1, 10))); Assert.IsFalse(Seasons.Snow(new DateTime(2026, 7, 10))); Assert.AreEqual("autumn", Seasons.Key(Seasons.For(new DateTime(2026, 10, 1))));
            var data = TestData.Load(); var st = new StoryState(); var id = data.Story.Requests[0].Id;
            Assert.IsTrue(ResidentRequests.Open(st, data.Story.Requests, id, 5)); Assert.IsFalse(ResidentRequests.Open(st, data.Story.Requests, id, 5), "açık istek yeniden açılmaz"); Assert.IsFalse(ResidentRequests.Open(st, data.Story.Requests, "yok", 5));
            foreach (var who in data.Story.Names.Keys) Assert.IsNotEmpty(data.Story.NameOf(who)); Assert.AreEqual("yok", data.Story.NameOf("yok")); Assert.AreEqual("", data.Story.NameOf(null));
            Assert.Greater(StoryDirector.AfterVoice(true), StoryDirector.AfterVoice(false), "konuşan değişince daha uzun nefes");
            Assert.IsFalse(Voyage.Open(3, false)); Assert.IsTrue(Voyage.Open(4, false) && Voyage.Open(1, true));
            var loc = new Pofi.Logic.Core.Localization(TestData.ReadText("tr.json")); Assert.IsNull(loc.SpokenFor(null)); Assert.IsNull(loc.SpokenFor("böyle bir cümle yok")); Assert.AreEqual("Merhaba", loc.ForFriend("Merhaba"));
        }

        // ------------------------------------------------------------ oyunlar

        [Test]
        public void Kosu_ilerleme_ve_hareket_degerleri()
        {
            var c = new RunnerCourse(Pofi.Logic.Profile.AgeBand.B, 7); var run = new RunnerRun(c); Assert.AreEqual(0f, run.Progress, 1e-3f);
            var o = c.Obstacles.First(x => x.Kind == Hazard.Block); Assert.IsTrue(c.Blocked(o.Z, o.Lane == -1 ? 0 : o.Lane)); Assert.IsFalse(c.Blocked(-50f, 0));
            var was = run.Z; run.DebugAdvance(30f); Assert.AreEqual(was + 30f, run.Z, 0.01f); Assert.Greater(run.Progress, 0f); run.DebugAdvance(1e6f); Assert.Less(run.Progress, 1f, "bitişi kendiliğinden geçmez");
        }

        [Test]
        public void Oyunlarin_son_durum_bilgileri()
        {
            var card = new Card(CardColor.Red, CardKind.Number, 5); Assert.IsTrue(card.Equals((object)new Card(CardColor.Red, CardKind.Number, 5))); Assert.AreEqual(card.GetHashCode(), new Card(CardColor.Red, CardKind.Number, 5).GetHashCode()); Assert.AreEqual("Red 5", card.ToString());
            var reef = new ReefDive(Pofi.Logic.Profile.AgeBand.B, 1, 3); Assert.AreEqual(-1, reef.LastGarden); Assert.IsNotNull(reef.Next(), "daha temizlenmemiş bahçe var");
            var drum = new DrumParade(Pofi.Logic.Profile.AgeBand.B, 5); Assert.IsTrue(drum.LastLane >= -1 && float.IsFinite((float)drum.LastTone));
            var sand = new SandPlay(); Assert.IsTrue(sand.Dirty, "ilk kare çizilir"); sand.Dirty = false; Assert.IsFalse(sand.Dirty); Assert.IsFalse(sand.Canal(0f, 0.5f), "kazılmamış kumda su yok");
            var beam = new LightWatch(Pofi.Logic.Profile.AgeBand.B, 1, 4); Assert.AreEqual(0f, beam.Progress, 0.01f);
            var fish = TestData.Load().Collection.First(x => x.Rarity > 0); Assert.AreEqual(5 * fish.Rarity + 10, Pofi.Logic.Fishing.FishingRound.Xp(fish, true)); Assert.AreEqual(5 * fish.Rarity, Pofi.Logic.Fishing.FishingRound.Xp(fish, false));
        }

        // ------------------------------------------------------------ arkadaş, ev, eşya

        [Test]
        public void Oda_ve_esya_islevleri()
        {
            var data = TestData.Load(); Assert.IsNull(data.Pet(null)); Assert.IsNull(data.Item(null)); Assert.IsNull(data.Item("yok"));   // arkadaş seçilmeden gelen haber portresi oyunu durduruyordu
            var s = GameState.NewFor("c", Utc); s.Home.Add(new Placement { ItemId = "x", X = 1, Y = 1, Rotation = 270 }); s.Home.Add(new Placement { ItemId = "uzak", X = 99, Y = 0 });
            Assert.AreEqual(Pofi.Logic.Home.PlaceResult.Ok, HomeLayout.Rotate(s, "x")); Assert.AreEqual(0, s.Home[0].Rotation, "270'ten sonra başa döner"); Assert.AreEqual(Pofi.Logic.Home.PlaceResult.NotPlaced, HomeLayout.Rotate(s, "yok"));
            HomeLayout.Clamp(s, false); Assert.AreEqual(1, s.Home.Count, "oda dışındaki kalkar");
            var hat = data.Items.First(i => i.IsWearable); s.Inventory.Add(hat); s.Inventory.Equipped[hat.Slot] = hat.Id; s.Inventory.Unequip(hat.Slot); Assert.IsFalse(s.Inventory.Equipped.ContainsKey(hat.Slot)); Assert.IsTrue(s.Inventory.Owns(hat.Id), "çıkarılan eşya kaybolmaz");
            foreach (var i in data.Items) Assert.GreaterOrEqual(Pofi.Logic.Cosmetics.ItemSurface.Of(i.Id), 0, i.Id); Assert.AreEqual(Pofi.Logic.Cosmetics.ItemSurface.None, Pofi.Logic.Cosmetics.ItemSurface.Of(null));
            var fit = WearFit.Parse(TestData.ReadText("esya_oturma.json")); Assert.AreEqual(6, fit.Bodies.Count(), "altı beden"); foreach (var b in fit.Bodies) Assert.That(fit.EyeLine(b), Is.InRange(0f, 9f), b);
            Assert.AreEqual("yavru", WearFit.BodyKey("pet_13", true)); Assert.AreEqual("genc", WearFit.BodyKey("pet_13", false)); Assert.AreEqual("pet_15", WearFit.BodyKey("pet_15", true));
        }

        [Test]
        public void Bakim_ve_arkadas_islevleri()
        {
            var stats = new PetStats(); stats.Add(StatKind.Happiness, -100f); var was = stats[StatKind.Happiness]; PetCare.Pet(stats, 3f); Assert.AreEqual(was + 3f, stats[StatKind.Happiness], 0.01f);
            stats.Add(StatKind.Home, -100f); Assert.AreNotEqual(CareResult.AlreadyClean, PetCare.Tidy(stats)); Assert.Greater(stats[StatKind.Home], 0f); Assert.IsNull(PetCare.CollectTime(Utc), "gece döngüsü kapalı: her şey hep bulunur");
            var c = new Companion { Side = -3f }; Assert.AreEqual(-1f, c.Side); c.Side = 0.2f; Assert.AreEqual(1f, c.Side);
            var face = FaceTrack.Parse(File.ReadAllText(Path.Combine(TestData.PathOfData(), "..", "Pets", "pet_15", "pet_15_yuz.json"))); var into = new float[face.Shapes.Length]; Assert.IsTrue(face.Add(face.Clips.Keys.First(), 0.2f, true, 1f, into)); Assert.IsFalse(face.Add("yok", 0f, true, 1f, into));
        }

        // ------------------------------------------------------------ ada

        [Test]
        public void Ada_islevleri()
        {
            var t = TestData.Terrain(); Assert.IsTrue(t.Temple.HasValue); var st = t.Stream; Assert.Greater(st.Lip.Y, st.Pool.Y, "şelale yukarıdan aşağı dökülür");
            Assert.AreEqual(0f, Pofi.Logic.Island.Stream.Sandy(1.2f)); Assert.AreEqual(1f, Pofi.Logic.Island.Stream.Sandy(0.5f)); Assert.AreEqual(1f, Pofi.Logic.Island.Stream.Mouth(-50f)); Assert.AreEqual(0f, Pofi.Logic.Island.Stream.Mouth(-70f)); Assert.IsTrue(Fauna.On);
            var hop = new HopMotion(); hop.Reset(1f); hop.Bounce(9f); hop.Tick(0.05f, 1f); Assert.IsTrue(hop.Y > 1.2f, "mantar zıplatır");
            var route = new GuideRoute(); route.Clear(); Assert.IsFalse(route.Planned); foreach (var side in TestData.Island().Layout.RopeSides()) Assert.IsTrue(side.All(p => p == null || p.All(float.IsFinite)), "null: halat kopar");
        }

        // ------------------------------------------------------------ uygulama akışı

        [Test]
        public void Akis_islevleri()
        {
            var data = TestData.Load(); var s = GameState.NewFor("c", Utc);
            foreach (var g in Guide.Steps) Assert.AreEqual("guide." + g.Id, g.TextKey); Assert.IsFalse(Guide.WelcomeTaskOpen(s, 1), "hoş geldin görevi sırası gelince açılır");
            Assert.AreEqual(FirstDay.Current(s, Utc, Utc) != FirstDayStep.Done, FirstDay.IsActive(s, Utc, Utc));
            foreach (var q in data.DailyQuests) Assert.Greater(Activity.QuestXp(s, new Pofi.Logic.Progression.LevelTable(data.Levels), q), 0, q.Id);
            Assert.AreEqual(1f, ViewQuality.Plain(0)); Assert.AreEqual(0f, ViewQuality.Plain(ViewQuality.Middle)); new ViewQuality(4096, -1).Rest();
            Assert.AreEqual(3, new PetPicker(new[] { "a", "b", "c" }).Count);
            var r = Routines.Group(new[] { new ChildTask { TaskId = "a", Date = "2026-12-27", RoutineId = "r", RoutinePosition = 0, Status = ChildTaskStatus.ChildDone }, new ChildTask { TaskId = "b", Date = "2026-12-27", RoutineId = "r", RoutinePosition = 1 } }, "r", new DateTime(2026, 12, 27, 9, 0, 0)); Assert.IsTrue(Routines.IsDone(r.Steps[0])); Assert.IsFalse(Routines.IsDone(r.Steps[1])); Assert.AreEqual(1, r.IndexOf(r.Steps[1]));
        }

        // ------------------------------------------------------------ kart oyunları (beklemede ama kodda), küçük oyunlar

        [Test]
        public void Kart_oyunlarinin_durum_bilgileri()
        {
            var tile = new Tile(5, 2); Assert.IsTrue(tile.Equals((object)new Tile(2, 5))); Assert.AreEqual(tile.GetHashCode(), new Tile(2, 5).GetHashCode()); Assert.AreEqual("[2|5]", tile.ToString());
            var dr = new DominoRules(); var d = DominoRules.NewGame(2, 3); Assert.AreEqual(2, dr.PlayerCount(d)); Assert.That(dr.CurrentPlayer(d), Is.InRange(0, 1)); Assert.AreEqual(d.WinnerIndex, dr.Winner(d));
            var tr = new TowerRules(); var t = TowerRules.NewGame(6, 2, 3); Assert.AreEqual(2, tr.PlayerCount(t)); Assert.That(tr.CurrentPlayer(t), Is.InRange(0, 1)); Assert.AreEqual(-1, tr.Winner(t)); t.LoserIndex = 0; Assert.AreEqual(1, tr.Winner(t)); Assert.IsNotEmpty(tr.LegalMoves(t)[0].ToString());
            var cr = new ColorMatchRules(); var c = ColorMatchRules.NewGame(new ColorMatchOptions(), 3); Assert.AreEqual(2, cr.PlayerCount(c)); Assert.That(cr.CurrentPlayer(c), Is.InRange(0, 1));
        }

        [Test]
        public void Kucuk_oyunlarin_sonuc_bilgileri()
        {
            var h = new Pofi.Logic.MiniGames.HelpPetSearch(AgeBand.B, 4); h.Guess(h.Hidden); var res = h.Finish(); Assert.Greater(res.Score, 0); Assert.That(res.SuggestedXp, Is.InRange(10, 25));
            Assert.Greater(new Pofi.Logic.MiniGames.LaneRunner("minigame_surf", AgeBand.C, 1f, 1).RowsPerSecond, new Pofi.Logic.MiniGames.LaneRunner("minigame_surf", AgeBand.K, 0f, 1).RowsPerSecond, "büyüğe daha hızlı");
            Assert.AreEqual(-1, new DiveTrip(false, AgeBand.B, 1).Last); Assert.AreEqual(-1, new SailRun(AgeBand.B, 1).LastStop); Assert.AreEqual(-1, new SoarRun(AgeBand.B, 1).LastRing);
            var fish = new Pofi.Logic.Fishing.FishingRound(new Random(1), AgeBand.B, 9, null, TestData.Load().Collection); Assert.IsNotNull(fish.Fish);
            foreach (var level in new[] { 0, 1, 2, 3 }) { var tidy = new TidyRound(5, level); Assert.AreEqual(TidyRound.Counts(level).books, tidy.Books); Assert.AreEqual(tidy.Things.Count, tidy.Left); }
            var tray = new Pofi.Logic.Shop.PearlTray(12, 40); Assert.AreEqual(0, tray.On.Count); Assert.IsTrue(tray.Add(5)); CollectionAssert.AreEqual(new[] { 5 }, tray.On);
        }

        // ------------------------------------------------------------ oturum, eşitleme, güvenlik

        [Test]
        public async Task Oturum_yonlendiricisi_ve_kilit()
        {
            var store = new MemorySecureStore(); var mock = new MockAuthService(store); var r = new RoutedAuthService(mock, null, store);
            Assert.AreEqual(AuthErrorKind.InvalidCode, await r.ValidateAsync(), "oturum yokken geçerli sayılmaz"); Assert.AreEqual(TimeSpan.Zero, r.ThrottleRemaining(DateTime.UtcNow)); Assert.IsNotNull(mock.Throttle);
            var me = await r.SignInWithCodeAsync("B2B2B2"); Assert.IsTrue(me.Ok); Assert.AreEqual(AuthErrorKind.None, await r.ValidateAsync()); Assert.IsNotEmpty(me.Session.DisplayName); Assert.IsNotNull(me.Session.Avatar);
            for (var i = 0; i < 12; i++) await r.SignInWithCodeAsync("Z9Z9Z9"); Assert.Greater(r.ThrottleRemaining(DateTime.UtcNow), TimeSpan.Zero, "çok yanlış denemede bekletir");
            var gate = new Pofi.Logic.Safety.GateLock(); gate.Fail(Utc); gate.Pass(); gate.Fail(Utc); Assert.AreEqual(TimeSpan.Zero, gate.Remaining(Utc), "doğru cevap sayacı sıfırlar"); gate.Fail(Utc); Assert.Greater(gate.Remaining(Utc), TimeSpan.Zero);
        }

        [Test]
        public async Task Deneme_sunucusu_kaydi_geri_yukler_ve_kalkan_gorevin_bekleyen_niyeti_silinir()
        {
            var data = TestData.Load(); var a = new MockBackend(data); await a.ClaimWelcomeAsync(); a.ParentAssign("a", "2026-12-27", "a", 5); a.ParentAssign("b", "2026-12-27", "b", 5);
            DemoParent.EnsureRewards(a); a.TestGrantStones(9); Assert.IsNull((await a.RequestAsync((await a.GetAsync()).Rewards[0].Id, 1)).Error); a.ParentDeductStones(1, "not"); var b = new MockBackend(data); b.Import(a.Export()); Assert.AreEqual(a.Coins, b.Coins); Assert.AreEqual(2, b.AllTasks.Count); Assert.IsTrue(b.Welcomed); Assert.AreEqual((await a.GetAsync()).Rewards.Count, (await b.GetAsync()).Rewards.Count); Assert.AreEqual(1, b.RewardRequests.Count); Assert.AreEqual(1, (await b.GetAsync()).Deductions.Count); Assert.AreEqual(a.SpendableStones, b.SpendableStones);
            var board = new TaskBoard(); board.Merge(a.AllTasks.ToList()); var key = "a|2026-12-27"; Assert.AreEqual(ChangeResult.Ok, board.Mark(key, ChildTaskStatus.ChildDone, Utc, Utc)); Assert.IsTrue(board.IsUnsent(key));
            var ev = board.Merge(a.AllTasks.Where(x => x.TaskId == "b").ToList()); Assert.IsTrue(ev.Any(e => e.Kind == TaskEventKind.Removed && e.Task.TaskId == "a")); Assert.IsFalse(board.IsUnsent(key), "silinen görevin niyeti gönderilmez");
            var sync = new SyncCoordinator(a, a, a, data); var levels = new Pofi.Logic.Progression.LevelTable(data.Levels); sync.Levels = levels; sync.Levels = null; Assert.AreSame(levels, sync.Levels, "boş tablo eskisini silmez");
        }

        [Test]
        public void Haber_ses_ve_kayit_kuyruklari()
        {
            var inbox = new NoticeInbox(); inbox.Add(new[] { new Notice() }); Assert.AreEqual(1, inbox.Count); inbox.Clear(); Assert.AreEqual(0, inbox.Count);
            var voice = new Pofi.Logic.Audio.VoiceQueue(); voice.Add("a", 0f); Assert.AreEqual(1, voice.Count); voice.Clear(); Assert.AreEqual(0, voice.Count);
            new NoAnalytics().Track("x"); var tel = new Pofi.Logic.Analytics.Telemetry(null); Assert.AreEqual(0, tel.Queued); tel.Pause(); Assert.IsFalse(tel.Resume(), "hemen dönüş yeni oturum açmaz");
            var store = new MemorySecureStore(); var g = new Pofi.Logic.Services.Supabase.SupabaseGameService("https://p.supabase.co/", "ANON", null, () => "T", store); g.MarkSeen("c", "2026-12-27T09:00:00Z"); Assert.AreEqual("2026-12-27T09:00:00Z", g.SeenFor("c")); Assert.IsNull(g.SeenFor(null));
            var auth = new Pofi.Logic.Services.Supabase.SupabaseAuthService("https://p.supabase.co", "K", null, store, () => Utc); Assert.IsNotNull(auth.Throttle); Assert.DoesNotThrow(() => auth.RememberAgeBand("B"));
            var w = new FeatureTours.World(); Assert.IsFalse(w.Unlocked("x") || w.Repaired("x")); Assert.IsNull(w.Item("x"));
            var levels = new Pofi.Logic.Progression.LevelTable(TestData.Load().Levels); levels.UseBand(AgeBand.K); Assert.AreEqual(AgeBand.K, levels.Band);
            foreach (AgeBand band in Enum.GetValues(typeof(AgeBand))) { var p = AgeBandProfile.For(band); Assert.AreEqual(band, p.Band); Assert.IsNotEmpty(p.Theme); Assert.That(p.ButtonScale, Is.InRange(0.85f, 1.4f)); }
        }

        // ------------------------------------------------------------ seyrek yollar

        [Test]
        public void Seyrek_yollar()
        {
            var data = TestData.Load(); var s = GameState.NewFor("c", Utc);
            // hediye eşyası zaten varsa ve sıradaki de varsa: hep sahip olunmayan başka bir eşya, aynısı iki kez değil
            foreach (var i in data.Items.Where(x => x.IsPlaceable).Take(6)) s.Inventory.Add(i); var gifts = Pofi.Logic.Progression.LevelGifts.Claim(s, data, new Pofi.Logic.Progression.LevelUp { From = 1, To = 20 }); Assert.AreEqual(gifts.Count, gifts.Select(x => x.Id).Distinct().Count());
            var hat = data.Items.First(i => i.IsWearable); s.Inventory.Add(hat); s.Inventory.Equipped[hat.Slot] = hat.Id; s.Inventory.Remove(hat); Assert.IsFalse(s.Inventory.Owns(hat.Id) || s.Inventory.Equipped.ContainsValue(hat.Id), "iade edilen eşya üstte kalmaz");
            // bugünkü görevde bekleyen sayaç
            var q = data.DailyQuests[0]; var ds = new Pofi.Logic.Meta.DailyQuestState(); ds.Ids.Add(q.Id); Assert.IsTrue(Pofi.Logic.Meta.DailyQuests.Waiting(ds, data, new Pofi.Logic.Meta.Counters(), q.Counter)); Assert.IsFalse(Pofi.Logic.Meta.DailyQuests.Waiting(ds, data, new Pofi.Logic.Meta.Counters(), "yok"));
            // yeni sürümün tanınmayan bulgusu: aynı yerden bir başkası
            var c = data.Story.Curios[0]; var v = new VoyageState { Place = c.Place, Curio = "bilinmeyen", SentUtc = Utc.Ticks, BackUtc = Utc.Ticks }; Assert.AreEqual(c.Place, Voyage.Collect(data.Story, v, Utc.AddMinutes(1)).Value.Curio.Place);
            // uzun haber geçmişi budanırken sunucunun hâlâ gönderdikleri kalır
            var book = new Pofi.Logic.Rewards.RewardBook(); book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot()); for (var i = 0; i < 405; i++) book.Seen.Add("eski" + i);
            book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot { Requests = { new Pofi.Logic.Rewards.RewardRequest { Id = "i" } }, Deductions = { new Pofi.Logic.Rewards.StoneDeduction { Id = "x", Amount = 1 } } }); Assert.Less(book.Seen.Count, 260); Assert.AreEqual(0, book.Apply(new Pofi.Logic.Rewards.RewardsSnapshot { Deductions = { new Pofi.Logic.Rewards.StoneDeduction { Id = "x", Amount = 1 } } }).Count, "aynı düşüş iki kez haber olmaz");
            // yağmur bahçeyi sular
            var g = new Pofi.Logic.Garden.GardenState(); g.EnsurePlots(6); var seed = data.Items.First(i => i.Category == Pofi.Logic.Data.ItemCategory.Seed); s.Inventory.Add(seed, 1); Assert.AreEqual(Pofi.Logic.Garden.GardenResult.Ok, g.Plant(0, seed, s.Inventory)); Assert.AreEqual(1, g.Rain(Utc.AddMinutes(1)));
            var spot = WearFit.Parse(TestData.ReadText("esya_oturma.json")); Assert.AreEqual(5f, new WearFit.Spot("Head", 1f, 3f, 0f, 4f).Reach, 1e-4f); Assert.AreEqual(6, spot.Bodies.Count());
        }
    }
}
