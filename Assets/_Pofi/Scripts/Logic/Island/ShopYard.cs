using System;
using System.Linq;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Dükkânın önündeki küçük pazar yeri (26 Aralık 2026, Oguz: "Mağaza önü tasarımsız görünüyor"). Patika dükkânın arkasından geçiyordu, çocuğun
    /// girdiği ön taraf boş çimendi. Eşyanın yerleri burada durur: görünüş (World/ShopFront) ve yürüme engeli aynı listeden okunur.
    /// Ölçüler dükkânın kendi eksenlerinde: +z kapı yönü, +x kapıdan bakınca batı (dere) tarafı.
    /// </summary>
    public static class ShopYard
    {
        public const string Region = "region_shop";
        public enum Kind { ShellStall, Barrels, Bench, FlowerTub, Pole, Sign }

        public readonly struct Thing
        {
            public readonly Kind Kind; public readonly float X, Z, Yaw, Radius;
            public Thing(Kind kind, float x, float z, float yaw, float radius) { Kind = kind; X = x; Z = z; Yaw = yaw; Radius = radius; }
        }

        public static readonly Thing[] Things =
        {
            new Thing(Kind.ShellStall, 3.75f, 3.45f, -78f, 0.95f),
            new Thing(Kind.Barrels, -3.55f, 3.05f, 20f, 0.70f),
            new Thing(Kind.Bench, -3.15f, 6.45f, 156f, 0.55f),
            new Thing(Kind.FlowerTub, -4.45f, 5.45f, 0f, 0.40f),
            new Thing(Kind.FlowerTub, 3.95f, 5.10f, 70f, 0.40f),
            new Thing(Kind.Pole, -4.45f, 6.45f, 0f, 0.40f),
            new Thing(Kind.Pole, 3.35f, 5.85f, 0f, 0.40f),
            new Thing(Kind.Sign, -5.95f, -0.55f, 0f, 0.40f),
        };

        /// <summary>Dükkân eksenindeki nokta adada nerede?</summary>
        public static (float x, float z) At(RegionDef shop, float x, float z)
        {
            var a = shop.Yaw * Math.PI / 180.0; float sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
            return (shop.X - x * cos - z * sin, shop.Z + x * sin - z * cos);
        }

        public static RegionDef Shop(IslandTerrain t) => t.Regions.FirstOrDefault(r => r.Id == Region);
    }
}
