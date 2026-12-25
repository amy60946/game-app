using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Bitki örtüsü yerleşimi (22 Aralık 2026): yolu ve oyun yerlerini kapatmaz, yer türüne göre değişir.</summary>
    public class FloraTests
    {
        private static List<Plant> _all;

        private static List<Plant> All()
        {
            if (_all != null) return _all;
            var t = TestData.Terrain(); var f = new Flora(t); _all = new List<Plant>();
            for (var j = (int)(t.MinZ / Flora.Chunk) - 1; j <= t.MaxZ / Flora.Chunk; j++)
            for (var i = (int)(t.MinX / Flora.Chunk) - 1; i <= t.MaxX / Flora.Chunk; i++) f.Fill(i, j, _all);
            var dip = new HashSet<Plant>(f.SkirtPlants); _all.RemoveAll(dip.Contains);      // yapı dibindekiler ayrı sınanır
            return _all;
        }

        [Test]
        public void Yolda_suda_yapida_ve_kapida_bitki_yok()
        {
            var t = TestData.Terrain();
            foreach (var p in All())
            {
                var at = p.Kind + " " + p.X.ToString("0.0") + ";" + p.Z.ToString("0.0");
                if (p.Kind == PlantKind.Clod) Assert.That(t.PathDistance(p.X, p.Z), Is.LessThan(Flora.PathClear), at);   // kesek yalnız patikada
                else Assert.That(t.PathDistance(p.X, p.Z), Is.GreaterThanOrEqualTo(Flora.PathClear), at);
                Assert.IsNull(t.BuildingAt(p.X, p.Z), at);
                Assert.IsFalse(t.InLake(p.X, p.Z), at);
                Assert.That(t.Height(p.X, p.Z), Is.GreaterThan(0.3f), at);
                foreach (var r in t.Regions)
                {
                    var (dx, dz) = t.Door(r); var d2 = (dx - p.X) * (dx - p.X) + (dz - p.Z) * (dz - p.Z);
                    Assert.That(d2, Is.GreaterThanOrEqualTo(9f), at + " kapı " + r.Id);
                }
            }
        }

        [Test]
        public void Yapinin_dibinde_bitki_var_kapisi_acik()
        {
            var t = TestData.Terrain(); var f = new Flora(t); var say = new Dictionary<string, int>();
            foreach (var p in f.SkirtPlants)
            {
                var r = t.BuildingAt(p.X, p.Z); Assert.IsNotNull(r, p.X.ToString("0.0") + ";" + p.Z.ToString("0.0")); say[r.Id] = say.TryGetValue(r.Id, out var n) ? n + 1 : 1;
                var (dx, dz) = t.Door(r); Assert.That((dx - p.X) * (dx - p.X) + (dz - p.Z) * (dz - p.Z), Is.GreaterThan(1f), r.Id);
            }
            TestContext.WriteLine(string.Join(", ", say.Select(k => k.Key + " " + k.Value)));
            foreach (var id in new[] { "region_home", "region_shop", "region_task_board", "region_lighthouse" }) Assert.That(say.TryGetValue(id, out var n) ? n : 0, Is.InRange(6, 60), id);
        }

        [Test]
        public void Toplanacak_esyanin_cevresi_acik_kalir()
        {
            var t = TestData.Terrain(); var f = new Flora(t); var nodes = Gathering.Place(t);
            foreach (var n in nodes) f.KeepClear(n.X, n.Z, 1.4f);
            var list = new List<Plant>();
            foreach (var n in nodes)
            {
                list.Clear(); f.Fill((int)System.Math.Floor(n.X / Flora.Chunk), (int)System.Math.Floor(n.Z / Flora.Chunk), list);
                foreach (var p in list) Assert.That((p.X - n.X) * (p.X - n.X) + (p.Z - n.Z) * (p.Z - n.Z), Is.GreaterThanOrEqualTo(1.4f * 1.4f));
            }
        }

        [Test]
        public void Karda_yalniz_kar_bitkileri_kar_bitkileri_yalniz_karda()
        {
            var t = TestData.Terrain(); var snowy = 0;
            foreach (var p in All())
            {
                var snow = t.MixAt(p.X, p.Z).Snow; var kind = p.Kind >= PlantKind.SnowTuft; if (kind) snowy++;
                if (snow > 0.3f && t.Height(p.X, p.Z) > 10f) Assert.IsTrue(kind, "karda " + p.Kind + " " + p.X + ";" + p.Z);
                if (snow <= 0.3f) Assert.IsFalse(kind, "karsız yerde " + p.Kind + " " + p.X + ";" + p.Z);
            }
            TestContext.WriteLine("KAR " + string.Join(", ", All().Where(p => p.Kind >= PlantKind.SnowTuft).GroupBy(p => p.Kind).Select(g => g.Key + " " + g.Count())));
            Assert.That(snowy, Is.InRange(120, 1600));      // tepe boş durmaz ama bembeyaz açıklık da kalır
        }

        [Test]
        public void Yedi_tur_da_var_orman_ve_cayir_farkli()
        {
            var all = All(); var f = new Flora(TestData.Terrain());
            foreach (PlantKind k in System.Enum.GetValues(typeof(PlantKind)))
                Assert.That(all.Count(p => p.Kind == k), Is.GreaterThan(25), k.ToString());
            var forest = all.Where(p => f.Shade(p.X, p.Z) > 0.6f).ToList(); var open = all.Where(p => f.Shade(p.X, p.Z) < 0.1f).ToList();
            float Share(List<Plant> l, PlantKind k) => l.Count(p => p.Kind == k) / (float)l.Count;
            Assert.That(Share(forest, PlantKind.Fern), Is.GreaterThan(Share(open, PlantKind.Fern) * 3f));
            Assert.That(Share(open, PlantKind.Daisy), Is.GreaterThan(Share(forest, PlantKind.Daisy) * 2f));
        }

        [Test]
        public void Ayni_yerde_hep_ayni_bitki_ve_olculu_sayi()
        {
            var a = new List<Plant>(); var b = new List<Plant>(); var t = TestData.Terrain();
            new Flora(t).Fill(3, 1, a); new Flora(t).Fill(3, 1, b);
            CollectionAssert.AreEqual(a, b);
            TestContext.WriteLine("toplam " + All().Count + " · " + string.Join(", ", All().GroupBy(p => p.Kind).Select(g => g.Key + " " + g.Count())));
            Assert.That(All().Count, Is.InRange(2500, 14000));           // telefon bütçesi
            Assert.That(All().All(p => p.Scale > 0.5f && p.Scale < 1.6f && p.Tone >= 0f && p.Tone <= 1f));
        }
    }
}
