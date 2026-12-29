using System;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Gerçekçi hayvanlar: kaplumbağa kendi köşesinde kalır, arkadaşa tepki verir; ayaklar kaymaz, kanatlar düzgün açılır.</summary>
    public class FaunaTests
    {
        private static readonly IslandTerrain T = TestData.Terrain();

        [Test]
        public void Kaplumbagalarin_yeri_kuru_duz_ve_patikanin_disinda()
        {
            Assert.That(FaunaSpots.Tortoises.Length, Is.GreaterThanOrEqualTo(2));
            foreach (var (x, z, r) in FaunaSpots.Tortoises)
            {
                Assert.That(Tortoise.Fits(T, x, z), $"({x}; {z})");
                var ok = 0; for (var i = 0; i < 200; i++) { var a = i * 2.39996; var q = r * Math.Sqrt((i + 0.5) / 200.0); if (Tortoise.Fits(T, x + (float)(Math.Cos(a) * q), z + (float)(Math.Sin(a) * q))) ok++; }
                Assert.That(ok, Is.GreaterThan(110), $"({x}; {z}) çevresi dar: {ok}/200");
            }
        }

        [Test]
        public void Kaplumbaga_on_dakika_gezer_kosesinden_cikmaz()
        {
            foreach (var (x, z, r) in FaunaSpots.Tortoises)
            {
                var k = new Tortoise(T, x, z, r, 0.72f, 5); float yol = 0f, px = k.X, pz = k.Z; var otla = false;
                for (var i = 0; i < 18000; i++)
                {
                    k.Step(1f / 30f, 500f, 500f, 0f, 1f); yol += IslandTerrain.Dist(px, pz, k.X, k.Z); px = k.X; pz = k.Z; otla |= k.State == Tortoise.Mood.Graze;
                    Assert.That(Tortoise.Fits(T, k.X, k.Z)); Assert.That(IslandTerrain.Dist(x, z, k.X, k.Z), Is.LessThan(r + 1.5f));
                }
                Assert.That(yol, Is.GreaterThan(15f), "yerinde kaldı"); Assert.That(otla, "hiç otlamadı");
            }
        }

        [Test]
        public void Kosarak_gelince_saklanir_sakin_gelince_bakar()
        {
            var (x, z, r) = FaunaSpots.Tortoises[0]; var k = new Tortoise(T, x, z, r, 0.72f, 2);
            for (var i = 0; i < 60; i++) k.Step(1f / 30f, k.X + 1.8f, k.Z, 1f, 0.9f); Assert.That(k.State, Is.EqualTo(Tortoise.Mood.Hide)); Assert.That(k.Hide, Is.GreaterThan(0.95f));
            for (var i = 0; i < 480; i++) k.Step(1f / 30f, k.X + 2f, k.Z, 0f, 0.9f); Assert.That(k.State, Is.EqualTo(Tortoise.Mood.Look), "arkadaş durunca başını çıkarır"); Assert.That(k.Hide, Is.LessThan(0.1f)); Assert.That(k.LookUp, Is.GreaterThan(10f)); Assert.That(Math.Abs(k.LookYaw), Is.LessThan(45f), "arkadaşa döner");
        }

        [Test]
        public void Ustune_gelen_arkadasa_yer_verir()
        {
            var (x, z, r) = FaunaSpots.Tortoises[0]; var k = new Tortoise(T, x, z, r, 0.72f, 2); float px = k.X + 0.2f, pz = k.Z;
            for (var i = 0; i < 60; i++) { k.Step(1f / 30f, px, pz, 0.5f, 0.9f); k.MakeRoom(px, pz, 1f / 30f); }
            Assert.That(IslandTerrain.Dist(px, pz, k.X, k.Z), Is.GreaterThan(Tortoise.Touch - 0.05f));
        }

        [Test]
        public void Yerdeki_ayak_duz_hizla_geriye_gider_ve_hep_en_az_iki_ayak_yerde()
        {
            for (var i = 0; i < 200; i++)
            {
                var p = i / 200f; var yerde = 0; foreach (var o in new[] { 0f, 0.25f, 0.5f, 0.75f }) if (TortoisePose.Foot(p + o).lift <= 0f) yerde++; Assert.That(yerde, Is.GreaterThanOrEqualTo(2));
                var (a, l) = TortoisePose.Foot(p); var (b, l2) = TortoisePose.Foot(p + 0.001f); if (l <= 0f && l2 <= 0f && b < a) Assert.That(a - b, Is.EqualTo(2f * 0.001f / TortoisePose.Duty).Within(2e-4f));
            }
        }

        [Test]
        public void Duruslar_her_an_sonlu_ve_olculu()
        {
            var k = new Bend[TortoisePose.Bones.Length]; var m = new Bend[GullPose.Bones.Length]; var g = new GullPose(); var r = new Random(3); float F() => (float)r.NextDouble();
            for (var i = 0; i < 4000; i++)
            {
                TortoisePose.Eval(k, F(), F() * 3f, F() * 300f - 150f, F() * 90f - 45f, F(), F(), i * 0.03f); g.Eval(m, F(), F() * 80f - 40f, F() * 60f, F() * 80f - 40f, F() * 4f, F(), i * 0.03f, F() * 0.05f);
                foreach (var o in new[] { k, m }) foreach (var b in o) { foreach (var v in new[] { b.X, b.Y, b.Z, b.Fwd, b.Up, b.S }) Assert.That(!float.IsNaN(v) && !float.IsInfinity(v)); Assert.That(Math.Abs(b.X), Is.LessThan(125f)); Assert.That(Math.Abs(b.Y), Is.LessThan(90f)); Assert.That(Math.Abs(b.Z), Is.LessThan(90f)); Assert.That(b.S, Is.InRange(GullPose.Gone * 0.99f, 1.001f)); }
            }
        }

        [Test]
        public void Marti_yerde_kapali_havada_acik_kanatli()
        {
            var o = new Bend[GullPose.Bones.Length]; var g = new GullPose(); int hum = Array.IndexOf(GullPose.Bones, "humerus_L"), kap = Array.IndexOf(GullPose.Bones, "kapali_L");
            g.Eval(o, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0.02f); Assert.That(o[hum].S, Is.LessThan(0.02f)); Assert.That(o[kap].S, Is.GreaterThan(0.98f));
            for (var i = 0; i < 60; i++) g.Eval(o, 1f, 20f, 0f, 0f, 0f, 0f, i * 0.02f, 0.02f); Assert.That(o[hum].S, Is.GreaterThan(0.98f)); Assert.That(o[kap].S, Is.LessThan(0.02f));
            Assert.That(o[hum].Z, Is.LessThan(0f), "sol kanat yukarı = eksi yatış"); Assert.That(o[hum + 1].Z, Is.EqualTo(-o[hum].Z).Within(1e-4f));
        }
    }
}
