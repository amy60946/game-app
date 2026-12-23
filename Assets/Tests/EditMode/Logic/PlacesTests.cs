using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic;
using Pofi.Logic.Profile;
using Pofi.Logic.Places;

namespace Pofi.Tests
{
    /// <summary>Tırmanış, süzülme, yelken ve balina şarkısı: her tohumda biter, ceza yok, yol hep geçilebilir.</summary>
    public class PlacesTests
    {
        private static readonly AgeBand[] Bands = { AgeBand.K, AgeBand.A, AgeBand.B, AgeBand.C };
        private const float Dt = 1f / 30f;

        [Test]
        public void Tirmanis_her_yasta_zirveye_cikar()
        {
            foreach (var b in Bands) for (var s = 0; s < 40; s++)
            {
                var run = new ClimbRun(ClimbCourse.Build(b, s)); var ev = new List<ClimbEvent>(); var t = 0f; while (!run.Done && t < 240f) { run.Bot(Dt, ev); run.Step(Dt, ev); t += Dt; }
                Assert.IsTrue(run.Done, b + " " + s); Assert.IsFalse(ev.Contains(ClimbEvent.Slip)); Assert.AreEqual(1, ev.Count(e => e == ClimbEvent.Gust)); Assert.AreEqual(1, ev.Count(e => e == ClimbEvent.Bridge)); Assert.AreEqual(2, ev.Count(e => e == ClimbEvent.Zone));
                for (var i = 1; i < run.Path.Count; i++) { Assert.Greater(run.Path[i].Y, run.Path[i - 1].Y); Assert.IsFalse(run.Path[i].Far && run.Path[i - 1].Far, "art arda uzun"); Assert.Less(Math.Abs(run.Path[i].X), 16f); }
                Assert.IsTrue(run.Path[3].Far, "uzun atlayış üçüncüde öğrenilir");
            }
        }

        [Test]
        public void Yetmeyen_atlayis_ayni_basamaga_geri_doner()
        {
            var run = new ClimbRun(ClimbCourse.Build(AgeBand.A, 4)); var ev = new List<ClimbEvent>(); while (run.At < 2) { run.Bot(Dt, ev); run.Step(Dt, ev); }
            ev.Clear(); while (run.State != ClimbState.Stand) run.Step(Dt, ev); run.Press(ev); run.Step(Dt, ev); run.Release(ev); for (var i = 0; i < 90; i++) run.Step(Dt, ev);
            Assert.AreEqual(2, run.At); Assert.AreEqual(ClimbState.Stand, run.State); Assert.Contains(ClimbEvent.Slip, ev); Assert.AreEqual(1, run.Slips); run.Where(out var x, out var y, out _); Assert.AreEqual(run.Here.X, x, 0.001f); Assert.AreEqual(run.Here.Y, y, 0.001f);
        }

        [Test]
        public void Ayak_izi_kopmadan_ilerler()
        {
            var run = new ClimbRun(ClimbCourse.Build(AgeBand.B, 9)); var ev = new List<ClimbEvent>(); run.Where(out var px, out var py, out _);
            for (var i = 0; i < 6000 && !run.Done; i++) { run.Bot(1f / 60f, ev); run.Step(1f / 60f, ev); run.Where(out var x, out var y, out _); Assert.Less(Math.Abs(x - px) + Math.Abs(y - py), 0.45f, "adım " + run.At + " " + run.State + " " + run.T); px = x; py = y; }
        }

        [Test]
        public void Suzulus_biter_ve_yolu_izleyen_halkalarin_cogundan_gecer()
        {
            foreach (var b in Bands) for (var s = 0; s < 30; s++)
            {
                var run = new SoarRun(b, s); var ev = new List<SoarEvent>(); var t = 0f; while (!run.Done && t < 90f) { var (x, y) = run.Bot(); run.Step(Dt, x, y, ev); t += Dt; }
                Assert.IsTrue(run.Done); Assert.That(t, Is.InRange(24f, 60f)); Assert.GreaterOrEqual(run.Passed, run.Rings.Count * 0.85f, b + " " + s + " halka"); Assert.LessOrEqual(ev.Count(e => e == SoarEvent.Bump), 2, b + " " + s); Assert.AreEqual(3, ev.Count(e => e == SoarEvent.Zone));
            }
        }

        [Test]
        public void Suzulus_dokunmadan_da_sona_varir()
        {
            var run = new SoarRun(AgeBand.K, 3); var ev = new List<SoarEvent>(); for (var i = 0; i < 90 * 30 && !run.Done; i++) run.Step(Dt, null, null, ev); Assert.IsTrue(run.Done);
        }

        [Test]
        public void Yelkenli_uc_mektubu_dagitip_limana_doner()
        {
            foreach (var b in Bands) for (var s = 0; s < 60; s++)
            {
                var run = new SailRun(b, s); var ev = new List<SailEvent>(); var t = 0f; while (!run.Done && t < 200f) { var (x, z) = run.Bot(); run.Step(Dt, x, z, ev); t += Dt; }
                Assert.IsTrue(run.Done, b + " " + s + " " + run.X + ";" + run.Z + " " + run.Delivered); Assert.AreEqual(3, run.Delivered); Assert.AreEqual(3, run.Stops.Select(q => q.Who).Distinct().Count()); Assert.AreEqual(1, ev.Count(e => e == SailEvent.Whale));
            }
        }

        [Test]
        public void Balina_sarkisi_dogru_yanitla_biter_yanlista_yeniden_soyler()
        {
            foreach (var b in Bands) for (var s = 0; s < 40; s++)
            {
                var g = new WhaleSong(b, s); var ev = new List<SongEvent>(); foreach (var v in g.Verses) { Assert.IsTrue(v.All(p => p >= 0 && p < g.Pads)); for (var i = 2; i < v.Length; i++) Assert.IsFalse(v[i] == v[i - 1] && v[i] == v[i - 2]); }
                for (var i = 0; i < 1200 && g.State != SongState.Turn; i++) g.Step(Dt, ev); g.Tap((g.Now[0] + 1) % g.Pads, ev); Assert.Contains(SongEvent.Again, ev); Assert.AreEqual(0, g.Verse);
                for (var i = 0; i < 6000 && g.State != SongState.Done; i++) { g.Bot(Dt, ev); g.Step(Dt, ev); } Assert.AreEqual(SongState.Done, g.State); Assert.AreEqual(3, ev.Count(e => e == SongEvent.Verse)); Assert.AreEqual(1, ev.Count(e => e == SongEvent.All));
            }
        }
    
        [Test]
        public void Yer_oyunlarinin_birlesik_metinleri_tabloda_var()
        {
            var loc = new Pofi.Logic.Core.Localization(Pofi.Tests.Logic.TestData.ReadText("tr.json")); var keys = new System.Collections.Generic.List<string>();
            foreach (var g in new[] { "climb", "soar", "sail", "whale" }) { keys.Add("mg." + g + ".title"); keys.Add("mg." + g + ".howto"); for (var i = 1; i <= 4; i++) keys.Add(g + ".fact." + i); }
            for (var i = 1; i <= 3; i++) { keys.Add("soar.zone." + i); keys.Add("whale.verse." + i); } foreach (var w in new[] { "kiskac", "tosbi", "pitir", "hisir", "mavi" }) keys.Add("sail.thanks." + w);
            foreach (var k in keys) Assert.IsTrue(loc.Has(k), k);
        }

        [Test]
        public void Kumda_kanal_denizden_dolar_kule_yerinde_kalir()
        {
            var p = new SandPlay(); var ev = new System.Collections.Generic.List<SandEvent>(); Assert.IsTrue(SandPlay.Base(0f, 0.5f) > SandPlay.Tide && SandPlay.Base(0f, SandPlay.Depth) < SandPlay.Tide, "kara burada, deniz uzakta");
            Assert.IsTrue(p.Put(SandTool.Bucket, 0f, 1.6f, ev)); Assert.IsFalse(p.Put(SandTool.Bucket, 0.1f, 1.6f, ev), "kulenin üstüne kule gelmez"); var y = p.Height(0f, 1.6f);
            p.Dig(1.2f, 1.6f, 1.2f, 2.4f); for (var i = 0; i < 400; i++) p.Step(0.05f, ev); Assert.AreEqual(0, p.WetDug, "denize bağlı olmayan çukur kuru kalır");
            p.Dig(1.2f, 2.2f, 1.2f, SandPlay.Depth - 0.15f); for (var i = 0; i < 400; i++) p.Step(0.05f, ev); Assert.IsTrue(p.WetDug > 20, "kanal doldu: " + p.WetDug); CollectionAssert.Contains(ev, SandEvent.Water);
            p.Dig(-1.4f, 1.6f, 1.4f, 1.6f); p.Dig(-1.4f, 1.6f, -1.4f, 3f); for (var i = 0; i < 400; i++) p.Step(0.05f, ev); Assert.IsTrue(p.Moat, "hendek: " + p.WetDug); Assert.AreEqual(y, p.Height(0f, 1.6f), 0.02f, "kazma kulenin altını oymaz");
            Assert.IsTrue(p.Put(SandTool.Decor, 0.1f, 1.6f, ev)); Assert.AreEqual(p.Parts[0].Y + SandPlay.Top(0), p.Parts[1].Y, 0.001f, "süs kulenin tepesine oturur"); Assert.IsFalse(p.Put(SandTool.Bucket, 40f, 1f, ev));
            for (var i = 0; i < 80; i++) p.Put(SandTool.Decor, -3f + i * 0.07f, 0.8f, ev); Assert.AreEqual(SandPlay.MaxParts, p.Parts.Count); CollectionAssert.Contains(ev, SandEvent.Full); Assert.IsTrue(p.CanFinish);
        }

        [Test]
        public void Kumsal_hep_bitirilebilir_ve_geri_alinir()
        {
            var ev = new List<SandEvent>(); var p = new SandPlay(); for (var i = 0; i < 80; i++) p.Put(SandTool.Decor, -3f + i * 0.07f, 0.8f, ev); Assert.AreEqual(SandPlay.MaxParts - 1, p.Parts.Count, "son yer ilk kulenin");
            Assert.IsTrue(p.Put(SandTool.Bucket, 0f, 1.8f, ev)); Assert.IsTrue(p.CanFinish); Assert.IsFalse(p.Put(SandTool.Bucket, 2f, 1.8f, ev));
            Assert.IsTrue(p.Undo()); Assert.AreEqual(0, p.Towers); Assert.IsFalse(p.CanFinish); while (p.Undo()) { } Assert.AreEqual(0, p.Decors); Assert.IsFalse(p.Undo());
        }

        [Test]
        public void Her_yeri_kazan_cocuk_da_kule_dikebilir()
        {
            var ev = new List<SandEvent>(); var p = new SandPlay(); for (var pass = 0; pass < 4; pass++) for (var z = 0.4f; z < 5.3f; z += 0.2f) p.Dig(-4.1f, z, 4.1f, z); for (var i = 0; i < 1200; i++) p.Step(0.05f, ev); Assert.Less(p.Height(0f, 2f), SandPlay.Tide - 0.05f);
            for (var i = 0; i < 3; i++) Assert.IsTrue(p.Put(SandTool.Bucket, -2f + 2f * i, 2f, ev)); Assert.IsTrue(p.CanFinish); Assert.Greater(p.Height(0f, 2f), SandPlay.Tide); Assert.AreEqual(1, p.Guests); Assert.IsTrue(p.Undo()); Assert.AreEqual(0, p.Guests, "kulesi kalmayan yengeç gider");
        }

        [Test]
        public void Kova_cukuru_doldururken_yandaki_kuleyi_gommez()
        {
            var ev = new List<SandEvent>(); var p = new SandPlay(); Assert.IsTrue(p.Put(SandTool.Bucket, 0f, 2f, ev)); for (var pass = 0; pass < 6; pass++) for (var z = 1.2f; z < 2.8f; z += 0.1f) p.Dig(-1.4f, z, 1.4f, z); for (var i = 0; i < p.H.Length; i++) p.H[i] = Math.Min(p.H[i], SandPlay.Tide - 0.08f); var k = SandPlay.At((int)System.Math.Round((0.25f + SandPlay.HalfX) / SandPlay.Cell), (int)System.Math.Round(2f / SandPlay.Cell)); var before = p.H[k];
            for (var x = 0.60f; x < 0.95f; x += 0.02f) if (p.Put(SandTool.Bucket, x, 2f, ev)) break; Assert.AreEqual(2, p.Towers); Assert.AreEqual(before, p.H[k], 1e-5f);
        }

        [Test]
        public void Once_kanal_sonra_kule_de_hendek_sayilir()
        {
            var ev = new List<SandEvent>(); var p = new SandPlay(); p.Dig(-1.4f, 5f, -1.4f, 1.6f); p.Dig(1.4f, 5f, 1.4f, 1.6f); p.Dig(-1.4f, 1.6f, 1.4f, 1.6f); p.Dig(-1.4f, 1.6f, 1.4f, 1.6f); p.Dig(-1.4f, 5f, -1.4f, 1.6f); p.Dig(1.4f, 5f, 1.4f, 1.6f); p.Dig(-1.4f, 5f, -1.4f, 1.6f);
            for (var i = 0; i < 900; i++) p.Step(0.05f, ev); Assert.That(p.WetDug, Is.GreaterThanOrEqualTo(SandPlay.MoatCells)); Assert.IsFalse(p.Moat); ev.Clear(); Assert.IsTrue(p.Put(SandTool.Bucket, 0f, 2.6f, ev)); CollectionAssert.Contains(ev, SandEvent.Moat);
        }

        [Test]
        public void Sarki_yeniden_dinlenir_ve_yanlis_sayilmaz()
        {
            var ev = new List<SongEvent>(); var s = new WhaleSong(AgeBand.A, 3); Assert.IsFalse(s.Replay()); for (var i = 0; i < 400 && s.State != SongState.Turn; i++) s.Step(0.05f, ev);
            Assert.IsTrue(s.Replay()); Assert.AreEqual(0, s.Repeats); for (var i = 0; i < 400 && s.State != SongState.Turn; i++) s.Step(0.05f, ev); Assert.AreEqual(SongState.Turn, s.State);
        }
}
}
