using System;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    public class CoastFieldTests
    {
        [Test]
        public void Yuvarlak_adada_uzaklik_yaricapla_ayni()
        {
            // yarıçapı 20 m, kumsalı 0,07 eğimli ada
            var f = CoastField.Build((x, z) => (20f - MathF.Sqrt(x * x + z * z)) * 0.07f, -40f, -40f, 40f, 40f, 160);
            for (var j = 4; j < f.Nz - 4; j += 3) for (var i = 4; i < f.Nx - 4; i += 3)
            {
                float x = f.X0 + (i + 0.5f) * f.W / f.Nx, z = f.Z0 + (j + 0.5f) * f.D / f.Nz, r = MathF.Sqrt(x * x + z * z); if (r < 3f || r > 36f) continue;
                Assert.That(f.Shore[j * f.Nx + i], Is.EqualTo(r - 20f).Within(0.35f), $"{x:0.0} {z:0.0}");
            }
        }

        [Test]
        public void Adanin_kiyisinda_isaret_yukseklikle_ayni_ve_sicrama_yok()
        {
            var t = TestData.Terrain(); var f = CoastField.Build(t.Height, t.MinX, t.MinZ, t.MaxX, t.MaxZ, 512); var cell = f.W / f.Nx;
            for (var j = 1; j < f.Nz; j++) for (var i = 1; i < f.Nx; i++)
            {
                var k = j * f.Nx + i; var s = f.Shore[k];
                if (Math.Abs(s) > 0.05f && s < 1f) Assert.That(s > 0f, Is.EqualTo(f.Height[k] < 0f), $"{i} {j} {s} {f.Height[k]}");
                if (s > -1f) Assert.That(Math.Abs(s - f.Shore[k - 1]), Is.LessThan(cell * 1.9f), $"yatay {i} {j}");
                if (s > -1f) Assert.That(Math.Abs(s - f.Shore[k - f.Nx]), Is.LessThan(cell * 1.9f), $"dikey {i} {j}");
            }
        }
    }
}
