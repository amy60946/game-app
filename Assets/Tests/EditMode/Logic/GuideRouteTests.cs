using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Yol okları yürünebilir yoldan gider (Moyo Oyun 1): kuşbakışı düz çizgi değil, dokun-yürü ile aynı rota.</summary>
    public class GuideRouteTests
    {
        private const float StartAt = 1.8f, Step = 2.1f, StopShort = 2.4f;
        private static IslandTerrain _t;
        private static IslandTerrain T => _t ?? (_t = TestData.Terrain());   // oyundaki pişmiş v6 adası

        /// <summary>Meydandan düz çizgiyle gidilemeyen (arada göl, kaya, yapı ya da deniz olan) ilk kapı.</summary>
        private static (float x, float z) BlockedDoor()
        {
            foreach (var r in T.Regions)
            {
                var d = T.Door(r);
                if (IslandTerrain.Dist(T.PlazaX, T.PlazaZ, d.x, d.z) < 25f) continue;
                if (!T.LineWalkable(T.PlazaX, T.PlazaZ, d.x, d.z) && T.FindPath(T.PlazaX, T.PlazaZ, d.x, d.z).Count > 0) return d;
            }
            Assert.Fail("adada düz çizgiyle gidilemeyen bir kapı olmalı");
            return (0f, 0f);
        }

        [Test]
        public void Oklar_yurunebilir_yoldan_gider()
        {
            var door = BlockedDoor();
            var route = new GuideRoute();
            route.Plan(T, T.PlazaX, T.PlazaZ, door.x, door.z);
            Assert.Greater(route.Points.Count, 2, "yol engelin çevresinden dolanır (en az bir dönüş)");

            // Okti rota boyunca yürürken her adımda dizilen okların hepsi yürünebilir yerde
            var spots = new List<GuideRoute.Spot>();
            var all = 0;
            for (var i = 0; i < route.Points.Count - 1; i++)
            {
                var p = route.Points[i];
                route.Sample(p.x, p.z, StartAt, Step, StopShort, 14, spots);
                foreach (var s in spots)
                {
                    var n = T.NearestWalkable(s.X, s.Z, 1f);
                    Assert.IsFalse(float.IsNaN(n.x), $"ok ({s.X:0.0}; {s.Z:0.0}) yürünemeyen yerde");
                    Assert.AreEqual(1f, s.Dx * s.Dx + s.Dz * s.Dz, 0.01f, "ok yürüme yönüne bakar");
                    all++;
                }
            }
            Assert.Greater(all, 5);
            Assert.AreEqual(1, route.Plans, "rota üzerinde yürürken yol yeniden aranmaz");
        }

        [Test]
        public void Oklar_esit_aralikli_ve_hedefe_varmadan_biter()
        {
            var door = BlockedDoor();
            var route = new GuideRoute();
            route.Plan(T, T.PlazaX, T.PlazaZ, door.x, door.z);
            var spots = new List<GuideRoute.Spot>();
            var n = route.Sample(T.PlazaX, T.PlazaZ, StartAt, Step, StopShort, 10, spots);
            Assert.AreEqual(10, n, "uzun yolda en çok 10 ok");
            Assert.AreEqual(StartAt, IslandTerrain.Dist(T.PlazaX, T.PlazaZ, spots[0].X, spots[0].Z), 0.3f, "ilk ok Okti'nin hemen önünde");
            for (var i = 1; i < n; i++)
                Assert.LessOrEqual(IslandTerrain.Dist(spots[i - 1].X, spots[i - 1].Z, spots[i].X, spots[i].Z), Step + 0.01f, "aralık adımı geçmez (dönüşte kısalır)");

            // hedefin dibinde ok kalmaz
            var end = route.Points[route.Points.Count - 1];
            Assert.AreEqual(0, route.Sample(end.x, end.z, StartAt, Step, StopShort, 10, spots));
        }

        [Test]
        public void Rotadan_ayrilinca_ya_da_hedef_kayinca_yol_yeniden_aranir()
        {
            var door = BlockedDoor();
            var route = new GuideRoute();
            Assert.IsTrue(route.NeedsPlan(T.PlazaX, T.PlazaZ, door.x, door.z), "rota yokken");
            route.Plan(T, T.PlazaX, T.PlazaZ, door.x, door.z);
            Assert.IsFalse(route.NeedsPlan(T.PlazaX, T.PlazaZ, door.x, door.z));

            // rota üzerinde ilerlemek yeniden aratmaz; kalan yol kısalır
            var before = route.Remaining();
            var a = route.Points[0]; var b = route.Points[1];
            var mid = ((a.x + b.x) * 0.5f, (a.z + b.z) * 0.5f);
            Assert.IsFalse(route.NeedsPlan(mid.Item1, mid.Item2, door.x, door.z));
            Assert.Less(route.Remaining(), before);

            // hedef biraz kayarsa (en yakın kütük değişti) aynı rota kalır, çok kayarsa yenilenir
            Assert.IsFalse(route.NeedsPlan(mid.Item1, mid.Item2, door.x + 0.5f, door.z));
            Assert.IsTrue(route.NeedsPlan(mid.Item1, mid.Item2, door.x + 6f, door.z + 6f));

            // rotadan uzaklaşınca yenilenir
            var len = IslandTerrain.Dist(a.x, a.z, b.x, b.z);
            var off = (mid.Item1 - (b.z - a.z) / len * 6f, mid.Item2 + (b.x - a.x) / len * 6f);
            Assert.IsTrue(route.NeedsPlan(off.Item1, off.Item2, door.x, door.z));
        }

        [Test]
        public void Yol_bulunamazsa_duz_cizgi()
        {
            var route = new GuideRoute();
            route.Plan(null, 0f, 0f, 0f, 20f);
            var spots = new List<GuideRoute.Spot>();
            Assert.Greater(route.Sample(0f, 0f, StartAt, Step, StopShort, 10, spots), 3);
            Assert.IsTrue(spots.All(s => System.Math.Abs(s.X) < 0.001f && s.Dz > 0.99f));
        }
    }
}
