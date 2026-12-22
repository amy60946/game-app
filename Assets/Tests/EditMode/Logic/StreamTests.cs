using System;
using System.IO;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    public class StreamTests
    {
        private static IslandTerrain _t;
        private static IslandTerrain T => _t ?? (_t = TestData.Terrain());

        [Test]
        public void Water_only_runs_downhill_and_stays_above_its_bed()
        {
            var s = T.Stream; Assert.IsNotNull(s);
            foreach (var l in new[] { s.Upper, s.Lower })
                for (var i = 0; i < l.Count; i++)
                {
                    if (i > 0) Assert.LessOrEqual(l[i].Y, l[i - 1].Y + 1e-4f);
                    var bed = T.Baked.Field.Height(l[i].X, l[i].Z);
                    Assert.Less(bed, l[i].Y + (l[i].Y < 0.2f ? 0.05f : -0.03f), $"yatak suyun üstünde: {l[i].X:0.0} {l[i].Z:0.0}");
                    Assert.Greater(bed, l[i].Y - 0.9f, $"yatak çok derin: {l[i].X:0.0} {l[i].Z:0.0}");
                }
        }

        [Test]
        public void Stream_never_closes_a_way()
        {
            // dere boyunca iki yaka arası her yerde yürünür (yardaki düşüş hariç); köprülerin üstü de
            var s = T.Stream; var blocked = 0; var all = 0;
            foreach (var p in s.Upper) { if (p.S < 2f || p.Z < -35f) continue; all++; if (!T.Walkable(p.X, p.Z)) blocked++; }
            Assert.Less(blocked, all * 0.12f, "dere içi yürünmüyor");
            foreach (var d in IslandTerrain.Decks)
                for (var a = -d.Length * 0.5f - 1f; a <= d.Length * 0.5f + 1f; a += 0.25f)
                {
                    var q = d.Yaw * Math.PI / 180.0; float x = d.X + a * (float)Math.Cos(q), z = d.Z - a * (float)Math.Sin(q);
                    Assert.IsTrue(T.Walkable(x, z), $"köprü {(d.Rope ? "halat" : "kütük")} {a:0.0} m yürünmüyor (yükseklik {T.Height(x, z):0.00})");
                    if (Math.Abs(a) < 1f) Assert.Greater(T.Height(x, z), s.Upper[60].Y, "köprü suyun altında");
                }
        }

        [Test]
        public void Wild_things_are_placed_beside_the_paths_not_on_them()
        {
            int N(WildKind k) => System.Linq.Enumerable.Count(T.Wild, w => w.Kind == k);
            Console.WriteLine($"kaya {N(WildKind.RootedRock)} kütük {N(WildKind.GiantLog)} mantar {N(WildKind.Mushrooms)} yar çamı {Wilds.Cliffs(T, T.Props()).Count}");
            foreach (var w in T.Wild) Console.WriteLine($"{w.Kind} {w.X:0.0} {w.Z:0.0} yön {w.Yaw:0} boy {w.Size:0.0}");
            Assert.GreaterOrEqual(N(WildKind.RootedRock), 5); Assert.GreaterOrEqual(N(WildKind.GiantLog), 4);
            foreach (var w in T.Wild) { Assert.Greater(T.PathDistance(w.X, w.Z), 1.3f); Assert.IsFalse(T.InStream(w.X, w.Z)); }
            Assert.GreaterOrEqual(Wilds.Cliffs(T, T.Props()).Count, 25);
        }

        [Test]
        public void Doors_paths_and_gathering_stay_dry()
        {
            foreach (var r in T.Regions) if (!r.Water) Assert.IsFalse(T.InStream(r.X, r.Z), r.Id);
            Assert.IsFalse(T.InStream(-22f, -23f));
        }

        [Test]
        public void Kopru_tablasi_bastan_sona_yurunur()
        {
            foreach (var d in IslandTerrain.Decks)
            {
                var a = d.Yaw * System.Math.PI / 180.0; float c = (float)System.Math.Cos(a), s = (float)System.Math.Sin(a);
                for (var al = -d.Length * 0.5f + 0.3f; al < d.Length * 0.5f - 0.3f; al += 0.2f) Assert.IsTrue(T.Walkable(d.X + al * c, d.Z - al * s), $"{d.X} köprüsü {al:0.0}");
            }
            var rope = IslandTerrain.Decks[1]; Assert.AreEqual(NatureShape.Sag(0f, rope.Length), rope.Arc, 0.001f, "görünen tahta = yürünen tahta");
        }

        [Test]
        public void Yar_camlarinin_govdesinden_gecilmez() { Assert.Greater(T.CliffPines.Count, 10); foreach (var w in T.CliffPines) Assert.IsFalse(T.Walkable(w.X, w.Z)); }
    }
}
