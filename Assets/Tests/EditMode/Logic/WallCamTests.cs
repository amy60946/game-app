using System;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Yar dibinde kamera kayanın içine girmez, açık yana kayar (28 Aralık 2026).</summary>
    public sealed class WallCamTests
    {
        [Test]
        public void Arkasi_acikken_kamera_tam_arkada_kalir()
        {
            Assert.AreEqual(0f, WallCam.Side(_ => 5f, 0f));
            Assert.AreEqual(0f, WallCam.Side(_ => 5f, 80f), "yer açılınca geri döner");
        }

        [Test]
        public void Arkasi_kayaysa_en_az_donusle_acik_yana_kayar()
        {
            Assert.AreEqual(55f, WallCam.Side(a => Math.Abs(a) < 50f ? 1f : 5f, 0f));
            Assert.AreEqual(-55f, WallCam.Side(a => a > -50f ? 1f : 5f, 0f));
            Assert.AreEqual(-55f, WallCam.Side(a => Math.Abs(a) < 50f ? 1f : 5f, -20f), "başladığı yandan vazgeçmez");
            Assert.AreEqual(80f, WallCam.Side(a => a == 80f ? 3f : 1f, 0f), "tam yer yoksa en geniş yan");
            Assert.AreEqual(0f, WallCam.Side(_ => 1f, 0f), "her yan kapalıysa yerinde kalır");
        }

        [Test]
        public void Sinirda_gidip_gelmez()
        {
            Assert.AreEqual(0f, WallCam.Side(a => a == 0f ? 2.6f : 5f, 0f));
            Assert.AreNotEqual(0f, WallCam.Side(a => a == 0f ? 2.6f : 5f, 40f));
        }

        /// <summary>Adanın yürünen yerlerinde, sekiz yöne bakarken: kamera kayanın içinde kalan yer neredeyse hiç yok.</summary>
        [Test]
        public void Adada_yar_dibinde_kamera_kayanin_icinde_kalmaz()
        {
            var t = TestData.Terrain(); int all = 0, before = 0, after = 0; var worst = "";
            for (var x = -95f; x <= 95f; x += 2.5f)
                for (var z = -70f; z <= 95f; z += 2.5f)
                {
                    if (!t.OnFoot(x, z)) continue;
                    var y = t.Height(x, z) + 1.35f;
                    for (var k = 0; k < 8; k++)
                    {
                        var yaw = k * 45f; all++;
                        float Clear(float turn, float pitch) => Room(t, x, y, z, yaw + turn, pitch, 5.2f);
                        var pitch = 42f; foreach (var p in new[] { 14f, 20f, 30f, 42f }) if (Clear(0f, p) >= 5.2f) { pitch = p; break; }
                        if (Clear(0f, pitch) >= 1.9f) continue;
                        before++;
                        var side = WallCam.Side(a => Clear(a, pitch), 0f);
                        if (Clear(side, pitch) < 1.9f) { after++; worst += $" ({x};{z};{yaw})"; }
                    }
                }
            TestContext.WriteLine($"{all} bakış, kayanın içinde: önce {before}, şimdi {after}{worst}");
            Assert.Greater(before, 0, "ölçü yar diplerini görmeli");
            Assert.LessOrEqual(after, before / 20);
        }

        /// <summary>Arkadaşın başından kameraya doğru, araziye değmeden gidilen uzaklık.</summary>
        private static float Room(IslandTerrain t, float x, float y, float z, float yaw, float pitch, float far)
        {
            var a = yaw * Math.PI / 180.0; var e = pitch * Math.PI / 180.0; float dx = (float)(-Math.Sin(a) * Math.Cos(e)), dz = (float)(-Math.Cos(a) * Math.Cos(e)), dy = (float)Math.Sin(e);
            for (var d = 0.2f; d < far; d += 0.1f) if (t.Height(x + dx * d, z + dz * d) > y + dy * d) return d;
            return far;
        }
    }
}
