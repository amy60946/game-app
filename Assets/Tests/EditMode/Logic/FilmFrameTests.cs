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
    }
}
