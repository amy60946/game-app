using System;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Kapılar patikaya bakar (26 Aralık 2026, Oguz: "mağara girişi deniz tarafına bakıyor"). Pişirme betiği (terrain_v6.py) mağaranın yönünü
    /// "ağız +z" sayar, oyun ise "ön −z": iki yön karışınca ağız uçuruma dönmüştü. Asıl kaynak regions.json.
    /// </summary>
    public class DoorTests
    {
        private static IslandTerrain T => TestData.Terrain();

        [Test]
        public void Patika_kapinin_onune_gelir()
        {
            var open = new[] { "region_home", "region_coconut_grove" };      // ev bahçesine bakar, hindistan cevizi bahçesi açık kumsalda
            var bad = T.Regions.Select(r => { var (x, z) = T.Door(r); return (r.Id, D: T.PathDistance(x, z)); }).Where(x => x.D > 4f && !open.Contains(x.Id)).ToList();
            Assert.IsEmpty(bad, string.Join(", ", bad.Select(b => $"{b.Id} {b.D:0.0} m")));
        }

        [Test]
        public void Magaranin_agzi_adaya_bakar()
        {
            var cave = T.Regions.First(r => r.Id == "region_cave"); var (x, z) = T.Door(cave);
            Assert.Less(x * x + z * z, cave.X * cave.X + cave.Z * cave.Z, "ağız ada ortasından uzağa bakıyor");
            Assert.IsTrue(T.Walkable(x, z));
        }

        [Test]
        public void Dukkanin_onunde_esya_yolu_kapatmaz()
        {
            var shop = ShopYard.Shop(T); var (dx, dz) = T.Door(shop);
            Assert.IsTrue(T.Walkable(dx, dz));
            foreach (var (lx, lz) in new[] { (0f, 4.3f), (-2f, 4.6f), (2f, 4.6f), (-5.1f, 1.5f), (0f, 6.6f) })
            {
                var (x, z) = ShopYard.At(shop, lx, lz); Assert.IsTrue(T.Walkable(x, z), $"yerel {lx}; {lz}");
            }
            foreach (var w in ShopYard.Things)
            {
                var (x, z) = ShopYard.At(shop, w.X, w.Z); Assert.IsFalse(T.Walkable(x, z), w.Kind + " içinden geçiliyor");
                Assert.Greater(Math.Sqrt((x - dx) * (x - dx) + (z - dz) * (z - dz)), w.Radius + 1.2, w.Kind + " kapıya çok yakın");
                Assert.Less(Math.Abs(T.Height(x, z) - T.Height(shop.X, shop.Z)), 0.12f, w.Kind + " havada ya da gömülü kalır");
            }
        }
    }
}
