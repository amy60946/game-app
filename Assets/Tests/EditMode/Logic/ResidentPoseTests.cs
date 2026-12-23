using System;
using NUnit.Framework;
using Pofi.Logic.App;

namespace Pofi.Tests.Logic
{
    /// <summary>Adalıların yüzü ve duruşu: her ruh hâli ayrışır, konuşunca ağız oynar, hiçbir değer taşmaz ya da sıçramaz.</summary>
    public class ResidentPoseTests
    {
        private const float Dt = 1f / 30f;
        private static readonly string[] Who = { "kiskac", "mavi", "pus", "tosbi", "pitir", "hisir", "nur" };
        private static ResidentPose Run(string who, ResidentPose.Input n, float sec) { var p = new ResidentPose(who); for (var t = 0f; t < sec; t += Dt) p.Tick(Dt, n); return p; }
        private static ResidentPose.Bone B(ResidentPose p, string b) => p.Bones[ResidentPose.Of(b)];

        [Test]
        public void Hicbir_karakterde_deger_bozulmaz([ValueSource(nameof(Who))] string who)
        {
            foreach (var mood in ResidentPose.Moods)
            {
                var p = new ResidentPose(who);
                for (var i = 0; i < 900; i++)
                {
                    if (i == 300) p.React();
                    if (i == 500) p.Idle(i / 100 % 3);
                    p.Tick(Dt, new ResidentPose.Input { Mood = mood, Talking = i % 200 < 80, Speed = i % 300 < 90 ? 2f : 0f, Step = i * .3f, Fly = i % 400 < 100 ? 1f : 0f, Flap = 1f, Climb = 4f, Turn = 200f, Look = .8f, LookYaw = 170f, LookPitch = -60f, Waiting = 5f });
                    foreach (var b in p.Bones)
                    {
                        foreach (var v in new[] { b.Rx, b.Ry, b.Rz }) Assert.That(!float.IsNaN(v) && Math.Abs(v) < 180f, who + " " + mood + " açı " + v);
                        foreach (var v in new[] { b.Px, b.Py, b.Pz }) Assert.That(!float.IsNaN(v) && Math.Abs(v) < .3f, who + " " + mood + " kayma " + v);
                        Assert.That(b.S > 0f && b.S < 1.5f && b.Sy > 0f && b.Sy < 1.5f);
                    }
                    foreach (var v in new[] { p.Smile, p.Sad, p.Oh, p.Open }) Assert.That(v, Is.InRange(0f, 1f));
                }
            }
        }

        [Test]
        public void Ruh_halleri_yuzde_ayrisir()
        {
            ResidentPose M(string m) => Run("tosbi", new ResidentPose.Input { Mood = m }, 2f);
            Assert.That(M("sevinc").Smile, Is.GreaterThan(.8f)); Assert.That(M("uzgun").Sad, Is.GreaterThan(.8f)); Assert.That(M("saskin").Oh, Is.GreaterThan(.8f));
            Assert.That(B(M("uzgun"), "brow_l").Rz, Is.GreaterThan(8f)); Assert.That(B(M("kararli"), "brow_l").Rz, Is.LessThan(-8f));
            Assert.That(B(M("uzgun"), "brow_r").Rz, Is.LessThan(-8f), "sağ kaş solun aynası");
        }

        [Test]
        public void Bilinmeyen_ruh_hali_normal_sayilir() => Assert.That(Run("pus", new ResidentPose.Input { Mood = "boyle-bir-sey-yok" }, 1f).Sad, Is.EqualTo(0f));

        [Test]
        public void Konusunca_agiz_acilir_susunca_kapanir()
        {
            var p = new ResidentPose("mavi"); var max = 0f; var beak = 0f;
            for (var i = 0; i < 90; i++) { p.Tick(Dt, new ResidentPose.Input { Mood = "normal", Talking = true }); max = Math.Max(max, p.Open); beak = Math.Max(beak, B(p, "beak_low").Rx); }
            Assert.That(max, Is.GreaterThan(.5f)); Assert.That(beak, Is.GreaterThan(8f));
            for (var i = 0; i < 15; i++) p.Tick(Dt, new ResidentPose.Input { Mood = "normal" });
            Assert.That(p.Open, Is.EqualTo(0f));
        }

        [Test]
        public void Arada_goz_kirpar([ValueSource(nameof(Who))] string who)
        {
            var p = new ResidentPose(who); var n = 0; var was = false;
            for (var i = 0; i < 600; i++) { p.Tick(Dt, new ResidentPose.Input { Mood = "normal" }); var shut = B(p, "lid_l").Rx > 45f; if (shut && !was) n++; was = shut; }
            Assert.That(n, Is.InRange(3, 14));
        }

        [Test]
        public void Mavi_ucarken_kanat_acar_yerde_kapatir()
        {
            var air = Run("mavi", new ResidentPose.Input { Mood = "normal", Fly = 1f, Flap = 1f, Speed = 5f }, 1f); var land = Run("mavi", new ResidentPose.Input { Mood = "normal" }, 1f);
            Assert.That(B(air, "wing_l").S, Is.GreaterThan(.95f)); Assert.That(B(air, "fold_l").S, Is.LessThan(.01f)); Assert.That(B(air, "leg_l").Rx, Is.GreaterThan(50f), "bacaklar toplanır");
            Assert.That(B(land, "wing_l").S, Is.LessThan(.01f)); Assert.That(B(land, "fold_l").S, Is.EqualTo(1f));
        }

        [Test]
        public void Mavi_kanadi_iki_yone_cirpar()
        {
            var p = new ResidentPose("mavi"); float lo = 999f, hi = -999f;
            for (var i = 0; i < 60; i++) { p.Tick(Dt, new ResidentPose.Input { Mood = "normal", Fly = 1f, Flap = 1f }); var a = B(p, "wing_l").Rz; lo = Math.Min(lo, a); hi = Math.Max(hi, a); Assert.That(B(p, "wing_r").Rz, Is.EqualTo(-a).Within(.001f)); }
            Assert.That(lo, Is.LessThan(-35f)); Assert.That(hi, Is.GreaterThan(20f));
        }

        [Test]
        public void Yururken_bacaklar_ters_evrede()
        {
            foreach (var who in new[] { "mavi", "tosbi", "nur" })
            {
                var p = new ResidentPose(who); var wide = 0f;
                for (var i = 0; i < 60; i++) { p.Tick(Dt, new ResidentPose.Input { Mood = "normal", Speed = 2f, Step = i * .3f }); wide = Math.Max(wide, Math.Abs(B(p, "leg_l").Rx - B(p, "leg_r").Rx)); Assert.That(B(p, "leg_l").Rx * B(p, "leg_r").Rx, Is.LessThanOrEqualTo(.001f)); }
                Assert.That(wide, Is.GreaterThan(15f), who);
            }
        }

        [Test]
        public void Dokununca_sevinir_sonra_eski_haline_doner()
        {
            var p = new ResidentPose("kiskac"); p.React(); var max = 0f;
            for (var i = 0; i < 60; i++) { p.Tick(Dt, new ResidentPose.Input { Mood = "normal" }); max = Math.Max(max, p.Smile); }
            Assert.That(max, Is.GreaterThan(.9f)); Assert.That(p.Reacting, Is.False); Assert.That(p.Smile, Is.LessThan(.3f));
        }
    }
}
