using System;
using System.IO;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Yar dibinde sivri kum piramidi kalmaz; yar, düzlük ve yürünen yerler aynı kalır (28 Aralık 2026).</summary>
    public class BluntTests
    {
        private static BakedField Field(int n, Func<int, int, float> f)
        {
            var h = new float[n * n]; for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) h[j * n + i] = f(i, j);
            return new BakedField(n, n, 0f, 0f, 1f, h, new byte[0][]);
        }

        [Test]
        public void Capraz_giden_yar_dibi_duz_bolunur()
        {
            // 00 alçak, ötekiler yüksek ya da tersi: köşegen aynı yükseklikteki iki köşeyi birleştirir, sivri üçgen kalmaz
            Assert.That(BakedField.Slash(1f, 0f, 4f, 1f), Is.True); Assert.That(BakedField.Slash(0f, 1f, 1f, 4f), Is.False); Assert.That(BakedField.Slash(2f, 2f, 2f, 2f), Is.False, "düzlükte eski bölünme");
        }

        [Test]
        public void Tek_kose_ucu_iner_yar_ve_yokus_kalir()
        {
            var tip = Field(9, (i, j) => i == 4 && j == 4 ? 3f : 0f).Blunt(); Assert.That(tip.Height(4f, 4f), Is.EqualTo(0.2f).Within(1e-5f));
            var cliff = Field(9, (i, j) => i >= 5 ? 6f : 0f).Blunt(); Assert.That(cliff.Height(5f, 4f), Is.EqualTo(6f)); Assert.That(cliff.Height(4f, 4f), Is.EqualTo(0f));
            var slope = Field(9, (i, j) => i * 0.7f).Blunt(); Assert.That(slope.Height(4f, 4f), Is.EqualTo(2.8f).Within(1e-4f));
        }

        [Test]
        public void Adada_yurunen_yerler_ayni_kalir_suslar_yerde_durur()
        {
            var raw = BakedField.Parse(File.ReadAllBytes(Path.Combine(TestData.PathOfData(), "island_v6.bytes"))); var island = TestData.Island(); var f = island.Field;
            var spikes = 0; var layout = BakedLayout.Parse(TestData.ReadText("island_v6_layout.json"));
            for (var x = f.X0 + 1f; x < f.X1 - 1f; x += f.Step) for (var z = f.Z0 + 1f; z < f.Z1 - 1f; z += f.Step) if (raw.Height(x, z) - f.Height(x, z) > 0.3f) spikes++;
            Assert.That(spikes, Is.InRange(200, 3000), "yalnız uçlar iner");
            for (var i = 0; i < layout.Props.Count; i++) { var p = island.Layout.Props[i]; var q = layout.Props[i]; Assert.That(p.Y - raw.Blunt().Height(p.X, p.Z), Is.EqualTo(q.Y - raw.Height(p.X, p.Z)).Within(1e-3f), p.Asset); if (i > 40) break; }
        }

        [Test]
        public void Adada_yaya_alani_acilip_kapanmaz()
        {
            var map = new IslandMap(TestData.ReadText("regions.json"), new Pofi.Logic.Progression.LevelTable(TestData.Load().Levels)); var now = TestData.Terrain();
            var old = new BakedIsland { Field = BakedField.Parse(File.ReadAllBytes(Path.Combine(TestData.PathOfData(), "island_v6.bytes"))), Layout = BakedLayout.Parse(TestData.ReadText("island_v6_layout.json")), Stream = new Pofi.Logic.Island.Stream() };
            old.Field = TemplePath.Smooth(old.Stream.Carve(old.Field)); var was = new IslandTerrain(map.Regions, map.Terrain, old);
            int same = 0, opened = 0, shut = 0;
            for (var x = now.MinX; x < now.MaxX; x += 0.5f) for (var z = now.MinZ; z < now.MaxZ; z += 0.5f) { var a = was.OnFoot(x, z); var b = now.OnFoot(x, z); if (a && b) same++; else if (b) opened++; else if (a) shut++; }
            TestContext.WriteLine($"aynı {same}, açılan {opened}, kapanan {shut}");
            Assert.That(same, Is.GreaterThan(5000)); Assert.That(opened, Is.LessThan(same / 100)); Assert.That(shut, Is.LessThan(same / 200));
        }
    }
}
