using System;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Mavi yol arkadaşı: Okti yürürken yanında yürür, hızlanınca ya da havalanınca uçup yetişir, yavaşlayınca konar.</summary>
    public class CompanionTests
    {
        private const float Dt = 1f / 60f;
        private static float Flat(float x, float z) => 0f;
        private static bool Free(float x, float z) => true;

        private static float Dist(Companion c, Companion.Leader l) => (float)Math.Sqrt((c.X - l.X) * (c.X - l.X) + (c.Z - l.Z) * (c.Z - l.Z));

        /// <summary>Okti ileri (z) gider; en büyük kare başı kaymayı döndürür.</summary>
        private static float Go(Companion c, ref Companion.Leader l, float seconds, float speed, bool off = false, Func<float, float, bool> free = null)
        {
            var max = 0f; l.Speed = speed; l.OffGround = off;
            for (var t = 0f; t < seconds; t += Dt)
            {
                l.X += (float)Math.Sin(l.Yaw * Math.PI / 180) * speed * Dt; l.Z += (float)Math.Cos(l.Yaw * Math.PI / 180) * speed * Dt;
                float x = c.X, y = c.Y, z = c.Z; c.Tick(Dt, l, Flat, free ?? Free);
                max = Math.Max(max, (float)Math.Sqrt((c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y) + (c.Z - z) * (c.Z - z)));
            }
            return max;
        }

        private static Companion Beside() { var c = new Companion(); c.Place(1.15f, 0f, -0.25f, 0f, false); return c; }

        [Test]
        public void Okti_yururken_yaninda_yerde_yurur()
        {
            var c = Beside(); var l = new Companion.Leader(); Go(c, ref l, 5f, 2.4f);
            Assert.That(c.Flying, Is.False); Assert.That(c.Y, Is.EqualTo(0f)); Assert.That(c.Step, Is.GreaterThan(5f)); Assert.That(Dist(c, l), Is.LessThan(2.2f));
        }

        [Test]
        public void Arada_kaya_varsa_ustunden_ucar_ve_yanina_konar()
        {
            // x = 2..3 arası kaya; Mavi 4.5'te, Okti 0'da duruyor (uzaklık kalkış eşiğinin altında)
            bool Rock(float x, float z) => x < 2f || x > 3f;
            var c = new Companion(); c.Place(4.3f, 0f, -0.25f, 0f, false); var l = new Companion.Leader(); var flew = false;
            for (var i = 0; i < 900; i++) { c.Tick(Dt, l, Flat, Rock); flew |= c.Flying; }
            Assert.That(flew, Is.True); Assert.That(c.Flying, Is.False); Assert.That(c.X, Is.LessThan(2f)); Assert.That(Dist(c, l), Is.LessThan(2f)); Assert.That(c.Y, Is.EqualTo(0f));
        }

        [Test]
        public void Dar_gecitte_konacak_yer_bulur([Values(0f, 30f, 60f, 90f, 135f, 200f)] float yaw, [Values(0.3f, 0.5f)] float half)
        {
            bool Lane(float x, float z) => Math.Abs(x) < half;      // iki yanı kapalı
            var c = new Companion(); c.Place(0f, 0f, -3.5f, 0f, false); var l = new Companion.Leader { Yaw = yaw };
            for (var i = 0; i < 900; i++) c.Tick(Dt, l, Flat, Lane);
            Assert.That(c.Flying, Is.False); Assert.That(c.Y, Is.EqualTo(0f)); Assert.That(Lane(c.X, c.Z), Is.True); Assert.That(Dist(c, l), Is.InRange(0.6f, 2f));
        }

        [Test]
        public void Yol_gosterirken_yanindan_ayrilmaz_hedef_yanindan_gider()
        {
            // hedef solda (−x): sağdaki Mavi sola geçer, yakında kalır
            var c = Beside(); var l = new Companion.Leader { LeadX = -1f }; Go(c, ref l, 4f, 0f);
            Assert.That(c.X, Is.LessThan(-0.8f)); Assert.That(Dist(c, l), Is.LessThan(2.6f));
            // hedef ileride: Okti yürürken onun biraz önünde, yanında
            l.LeadX = 0f; l.LeadZ = 1f; Go(c, ref l, 5f, 2.0f);
            Assert.That(c.Z - l.Z, Is.InRange(-0.6f, 1.2f)); Assert.That(Dist(c, l), Is.LessThan(2.2f));
        }

        /// <summary>Konuk sağda, sol yan dolu (ev, posta kutusu): Mavi konuğun yanına değil arkaya geçer; konuk gidince yine serbest (29 Aralık 2026).</summary>
        [Test]
        public void Konugun_yanina_gecmez([Values(0f, 90f, 180f)] float yaw)
        {
            bool Porch(float x, float z) => x > -0.5f; var c = Beside(); c.Side = -1f; c.Guest = (1f, 0f); var l = new Companion.Leader { Yaw = yaw };
            for (var i = 0; i < 900; i++) c.Tick(Dt, l, Flat, Porch);
            Assert.That(c.X, Is.LessThan(0.35f)); Assert.That(c.Flying, Is.False); Assert.That(Dist(c, l), Is.InRange(0.6f, 2f));
            c.Guest = (0f, 0f); l.Yaw = 0f; for (var i = 0; i < 900; i++) c.Tick(Dt, l, Flat, Porch); Assert.That(c.X, Is.GreaterThan(0.6f));
        }

        [Test]
        public void Hedef_yani_kapaliysa_Oktinin_icine_girmez()
        {
            var c = Beside(); var l = new Companion.Leader { LeadX = -1f };
            for (var i = 0; i < 300; i++) { c.Tick(0.02f, l, (x, z) => 0f, (x, z) => x > -0.4f); Assert.That(Dist(c, l), Is.GreaterThan(0.8f)); }
        }

        [Test]
        public void Dusuk_kare_hizinda_da_yetisir()
        {
            var c = Beside(); var l = new Companion.Leader { Speed = 5.2f };
            for (var i = 0; i < 40; i++) { l.Z += 5.2f * 0.2f; c.Tick(0.2f, l, Flat, Free); }
            Assert.That(Dist(c, l), Is.LessThan(2.6f));
        }

        [Test]
        public void Okti_kosunca_kalkar_ve_yetisir()
        {
            var c = Beside(); var l = new Companion.Leader(); Go(c, ref l, 1.2f, 5.2f);
            Assert.That(c.Flying, Is.True); Assert.That(c.Y, Is.GreaterThan(0.6f));
            Go(c, ref l, 3f, 5.2f); Assert.That(Dist(c, l), Is.LessThan(2f)); Assert.That(c.Fly, Is.EqualTo(1f).Within(.01f));
        }

        [Test]
        public void Durunca_suzulup_yanina_konar()
        {
            var c = Beside(); var l = new Companion.Leader(); Go(c, ref l, 3f, 5.2f); Go(c, ref l, 4f, 0f);
            Assert.That(c.Flying, Is.False); Assert.That(c.Y, Is.EqualTo(0f).Within(.001f)); Assert.That(c.Fly, Is.EqualTo(0f).Within(.001f)); Assert.That(Dist(c, l), Is.LessThan(1.9f)); Assert.That(c.Waiting, Is.GreaterThan(.5f));
        }

        [Test]
        public void Uzakta_kalinca_ucarak_gelir_hic_sicramaz()
        {
            var c = new Companion(); c.Place(25f, 0f, 10f, 0f, false); var l = new Companion.Leader();
            var max = Go(c, ref l, 1f, 0f); Assert.That(c.Flying, Is.True);
            max = Math.Max(max, Go(c, ref l, 8f, 0f)); Assert.That(Dist(c, l), Is.LessThan(1.9f)); Assert.That(c.Flying, Is.False);
            Assert.That(max, Is.LessThan(Companion.FlyMax * Dt * 1.35f));
        }

        [Test]
        public void Okti_suzulurken_ya_da_yuzerken_yere_inmez()
        {
            var c = Beside(); var l = new Companion.Leader { Y = 3f }; Go(c, ref l, 4f, 1f, off: true);
            Assert.That(c.Flying, Is.True); Assert.That(c.Y, Is.GreaterThan(3.5f));
        }

        [Test]
        public void Sinirda_kararsizlik_yok()
        {
            var c = Beside(); var l = new Companion.Leader(); var changes = 0; var was = false;
            for (var i = 0; i < 40; i++) { Go(c, ref l, .25f, i % 2 == 0 ? 3.0f : 3.5f); if (c.Flying != was) { changes++; was = c.Flying; } }
            Assert.That(changes, Is.LessThanOrEqualTo(2));
        }

        [Test]
        public void Bir_yani_dolu_ise_obur_yana_gecer_engele_basmaz()
        {
            bool OnlyLeft(float x, float z) => x < 0.5f;
            var c = new Companion(); c.Place(-1f, 0f, 0f, 0f, false); var l = new Companion.Leader();
            for (var i = 0; i < 300; i++) { Go(c, ref l, Dt, 2f, false, OnlyLeft); if (!c.Flying && c.Fly < .01f) Assert.That(OnlyLeft(c.X, c.Z), Is.True); }
            Assert.That(c.X, Is.LessThan(0f)); Assert.That(Dist(c, l), Is.LessThan(2.2f));
        }

        [Test]
        public void Inis_yeri_yoksa_havada_bekler()
        {
            var c = Beside(); var l = new Companion.Leader(); Go(c, ref l, 2f, 5.2f, false, (x, z) => false); Go(c, ref l, 3f, 0f, false, (x, z) => false);
            Assert.That(c.Flying, Is.True); Assert.That(c.Y, Is.GreaterThan(.8f));
        }
    }
}
