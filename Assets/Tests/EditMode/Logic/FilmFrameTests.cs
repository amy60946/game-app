using System;
using NUnit.Framework;
using Pofi.Logic.Story;

namespace Pofi.Tests.Logic
{
    /// <summary>Film planında baş üst bandın altında kalmaz (28 Aralık 2026, geniş iPhone ekranı).</summary>
    public class FilmFrameTests
    {
        private static readonly float Tan = (float)Math.Tan(20 * Math.PI / 180);
        private static float At(float part, float tan) => (float)Math.Atan(part * tan);

        [Test]
        public void Bas_iceride_ise_kadraj_degismez()
        {
            Assert.That(FilmFrame.Fit(At(0.8f, Tan), At(-0.6f, Tan), Tan, out var tilt, out var wide), Is.False);
            Assert.That(tilt, Is.EqualTo(0f)); Assert.That(wide, Is.EqualTo(Tan));
        }

        [Test]
        public void Az_tasan_basta_kamera_yalniz_yukari_bakar()
        {
            var hi = At(1f, Tan); Assert.That(FilmFrame.Fit(hi, At(-0.4f, Tan), Tan, out var tilt, out var wide), Is.True);
            Assert.That(wide, Is.EqualTo(Tan)); Assert.That(Math.Tan(hi - tilt), Is.EqualTo(FilmFrame.Top * Tan).Within(1e-4));
        }

        [TestCase(1.49f, -0.28f)]      // ch7_found: Seki yokuşu çıkınca
        [TestCase(1.2f, -0.68f)]
        public void Ayaklar_da_sigmiyorsa_gorus_acilir(float top, float feet)
        {
            float hi = At(top, Tan), lo = At(feet, Tan); Assert.That(FilmFrame.Fit(hi, lo, Tan, out var tilt, out var wide), Is.True);
            Assert.That(wide, Is.InRange(Tan * 1.001f, Tan * FilmFrame.MaxWiden));
            Assert.That(Math.Tan(hi - tilt), Is.LessThanOrEqualTo(FilmFrame.Top * wide + 1e-3f), "baş"); Assert.That(Math.Tan(lo - tilt), Is.GreaterThanOrEqualTo(-FilmFrame.Bottom * wide - 1e-3f), "ayak");
        }

        [Test]
        public void One_tasan_kafanin_payi_yalniz_yukaridaki_basa_eklenir()
        {
            // iPhone, ch7_found: Seki 4,2 m uzakta, 2,05 m boyunda; burnu kameraya dönük, tepesi eksenden hesaplanandan yukarıda çiziliyordu
            var axis = (float)Math.Atan2(1.25, 4.2); var head = FilmFrame.Head(1.25f, 4.2f, 2.05f);
            Assert.That(Math.Tan(head) / Math.Tan(axis), Is.InRange(1.08, 1.15));
            Assert.That(FilmFrame.Head(-0.4f, 4.2f, 2.05f), Is.EqualTo((float)Math.Atan2(-0.4, 4.2)).Within(1e-6f), "eksenin altı");
            Assert.That(FilmFrame.Head(0.5f, 0.6f, 2.05f), Is.EqualTo((float)Math.Atan2(0.5, 0.42)).Within(1e-5f), "çok yakında pay sınırlı");
        }

        [Test]
        public void Yakin_planda_cene_altyazinin_ustunde_kalir()
        {
            // iPad, ch7_truth: Pus kabarınca iki satırlık altyazı ağzını kapatıyordu; baş üstte zaten sığıyor
            float hi = At(0.6f, Tan), chin = At(-0.68f, Tan); const float band = 0.58f;
            Assert.That(FilmFrame.Fit(hi, chin, Tan, out _, out _, band), Is.False, "ayak için kadraj değişmez");
            Assert.That(FilmFrame.Fit(hi, chin, Tan, out var tilt, out var wide, band, true), Is.True); Assert.That(tilt, Is.LessThan(0f)); Assert.That(wide, Is.EqualTo(Tan));
            Assert.That(Math.Tan(chin - tilt), Is.EqualTo(-band * Tan).Within(1e-3)); Assert.That(Math.Tan(hi - tilt), Is.LessThan(FilmFrame.Top * Tan));
            // ikisi birden sığmıyorsa görüş açılır, ikisi de içeride kalır
            hi = At(1.1f, Tan); Assert.That(FilmFrame.Fit(hi, chin, Tan, out tilt, out wide, band, true), Is.True); Assert.That(wide, Is.GreaterThan(Tan));
            Assert.That(Math.Tan(chin - tilt), Is.GreaterThanOrEqualTo(-band * wide - 1e-3)); Assert.That(Math.Tan(hi - tilt), Is.LessThanOrEqualTo(FilmFrame.Top * wide + 1e-3));
        }

        [Test]
        public void Sigmayacak_kadar_uzunsa_once_bas_gorunur()
        {
            var hi = At(4f, Tan); FilmFrame.Fit(hi, At(-0.7f, Tan), Tan, out var tilt, out var wide);
            Assert.That(wide, Is.EqualTo(Tan * FilmFrame.MaxWiden).Within(1e-5f)); Assert.That(Math.Tan(hi - tilt), Is.EqualTo(FilmFrame.Top * wide).Within(1e-3));
        }

        [Test]
        public void Ayagi_zaten_altta_olan_ve_bozuk_deger_gorusu_acmaz()
        {
            FilmFrame.Fit(At(0.9f, Tan), At(-1.6f, Tan), Tan, out _, out var wide); Assert.That(wide, Is.LessThan(Tan * 1.1f));
            Assert.That(FilmFrame.Fit(float.NaN, 0f, Tan, out var tilt, out _), Is.False); Assert.That(tilt, Is.EqualTo(0f));
            Assert.That(FilmFrame.Fit(1f, 0f, 0f, out _, out _), Is.False);
        }

        /// <summary>Kum tepesi kamerayla oyuncunun arasında: kamera tepeyi aşacak kadar yükselir; düz yerde yerinden oynamaz (29 Aralık 2026).</summary>
        [Test]
        public void Yer_oyuncuyu_ortmez()
        {
            var body = new[] { (0f, 0.5f, 0f) }; Assert.AreEqual(1.1f, FilmFrame.Clear((x, z) => 0f, 6f, 1.1f, 0f, body), 1e-4f, "düz yerde kadraj aynı kalır");
            float Hill(float x, float z) => 1.6f * (float)System.Math.Exp(-(x - 3.5f) * (x - 3.5f)); var y = FilmFrame.Clear(Hill, 6f, 0.8f, 0f, body); Assert.Greater(y, 0.8f);
            for (var t = 0f; t < 0.8f; t += 0.05f) Assert.Greater(y + (0.5f - y) * t, Hill(6f - 6f * t, 0f), "bakış tepenin üstünden geçer");
            Assert.LessOrEqual(FilmFrame.Clear((x, z) => x > 2f && x < 5f ? 30f : 0f, 6f, 1f, 0f, body), 1f + FilmFrame.MaxRise + 1e-4f, "duvarın üstüne çıkmaya çalışmaz");
            Assert.GreaterOrEqual(FilmFrame.Clear((x, z) => x * 0.9f, 6f, 1f, 0f, body), 5.4f + 0.25f, "kamera yamacın içinde kalmaz");
        }
    }
}
