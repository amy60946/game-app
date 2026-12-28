using System;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Tapınağa çıkan patikada dik kaya basamağı kalmaz (28 Aralık 2026).</summary>
    public class TemplePathTests
    {
        [Test]
        public void Tapinak_patikasi_yumusak_cikar()
        {
            var f = TestData.Island().Field; var l = TemplePath.Line; var worst = 0f;
            for (var i = 0; i < l.Length - 1; i++)
                for (var k = 0; k < 8; k++)
                {
                    float dx = l[i + 1][0] - l[i][0], dz = l[i + 1][1] - l[i][1], t = k / 8f, len = (float)Math.Sqrt(dx * dx + dz * dz) / 8f;
                    var a = f.Height(l[i][0] + dx * t, l[i][1] + dz * t); var b = f.Height(l[i][0] + dx * (t + 0.125f), l[i][1] + dz * (t + 0.125f));
                    worst = Math.Max(worst, Math.Abs(b - a) / len);
                }
            Assert.That(worst, Is.LessThan(0.62f), "patikanın en dik yeri");
        }

        [Test]
        public void Rampa_yalniz_patikanin_cevresini_degistirir()
        {
            var raw = new BakedField(3, 2, 0f, 0f, 1f, new[] { 1f, 2f, 3f, 4f, 5f, 6f }, new byte[0][]);
            var f = TemplePath.Smooth(raw);
            Assert.That(f.Height(1f, 0f), Is.EqualTo(2f)); Assert.That(f.Height(0f, 0f), Is.EqualTo(1f));
        }
    }
}
