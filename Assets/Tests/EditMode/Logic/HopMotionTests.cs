using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    /// <summary>Zıplama fiziği ve yüzülebilen su (22 Aralık 2026).</summary>
    public class HopMotionTests
    {
        private const float Dt = 1f / 60f;

        private static float Peak(HopMotion h, float ground, int second = -1)
        {
            var top = h.Y;
            for (var i = 0; i < 300; i++)
            {
                if (i == second) Assert.AreEqual(HopMotion.Event.SecondJump, h.Press());
                var ev = h.Tick(Dt, ground);
                if (h.Y > top) top = h.Y;
                if (ev == HopMotion.Event.Landed) return top;
            }
            Assert.Fail("inmedi"); return 0f;
        }

        [Test]
        public void Ziplar_iner_ve_ikinci_ziplama_daha_yuksege_cikar()
        {
            var h = new HopMotion(); h.Reset(2f);
            Assert.AreEqual(HopMotion.Event.Jumped, h.Press());
            var one = Peak(h, 2f);
            Assert.That(one - 2f, Is.InRange(1.0f, 1.5f));
            Assert.AreEqual(2f, h.Y, 1e-4f);
            h.Reset(2f); h.Press();
            Assert.Greater(Peak(h, 2f, 18), one + 0.5f);
        }

        [Test]
        public void Havada_ucuncu_ziplama_yok_ama_inmeden_hemen_onceki_basis_sayilir()
        {
            var h = new HopMotion(); h.Reset(0f); h.Press(); h.Tick(Dt, 0f); h.Tick(Dt, 0f); h.Press();
            for (var i = 0; i < 15; i++) h.Tick(Dt, 0f);
            Assert.AreEqual(HopMotion.Event.None, h.Press());
            var guard = 0;
            while (h.Y > 0.35f || h.Vy > 0f) { h.Tick(Dt, 0f); Assert.Less(guard++, 300); }
            h.Press();
            var again = false;
            for (var i = 0; i < 12; i++) again |= h.Tick(Dt, 0f) == HopMotion.Event.Jumped;
            Assert.IsTrue(again);
        }

        [Test]
        public void Yuksek_basamaktan_duser_kucuk_basamagi_izler()
        {
            var h = new HopMotion(); h.Reset(3f);
            h.Tick(Dt, 2.8f); Assert.IsFalse(h.Air); Assert.AreEqual(2.8f, h.Y, 1e-4f);
            h.Tick(Dt, 1.5f); Assert.IsTrue(h.Air);
            Assert.AreEqual(HopMotion.Event.Jumped, h.Press(), "kenardan yeni ayrılınca zıplama sayılır");
        }

        [Test]
        public void Esneme_sinirli_ve_soner()
        {
            var h = new HopMotion(); h.Reset(0f); h.Press();
            for (var i = 0; i < 400; i++) { h.Tick(i % 7 == 0 ? 0.2f : Dt, 0f); Assert.That(h.Squash, Is.InRange(-0.33f, 0.23f)); }
            Assert.AreEqual(0f, h.Squash, 0.01f);
        }

        [Test]
        public void Yuzulen_su_yurunen_yerle_cakismaz_ve_her_yerinden_kiyiya_cikilir()
        {
            var t = TestData.Terrain();
            int swim = 0, deep = 0;
            for (var x = t.MinX; x <= t.MaxX; x += 0.5f)
            for (var z = t.MinZ; z <= t.MaxZ; z += 0.5f)
            {
                if (!t.Swimmable(x, z)) continue;
                swim++;
                Assert.IsFalse(t.Walkable(x, z));
                if (t.WaterDepth(x, z) > 0.4f) deep++;
            }
            TestContext.WriteLine($"yüzülebilen hücre {swim}, derin {deep}");
            Assert.Greater(swim, 2000); Assert.Greater(deep, 1000);
            for (var x = t.MinX; x <= t.MaxX; x += 6.5f)
            for (var z = t.MinZ; z <= t.MaxZ; z += 6.5f)
                if (t.Swimmable(x, z))
                {
                    Assert.IsFalse(float.IsNaN(t.NearestWalkable(x, z, IslandTerrain.SwimReach + 6f).x), $"{x},{z}");
                    if (t.Walkable(x, z)) continue;
                    var path = t.PathAshore(x, z);      // yalnız sudan geçer, karada biter
                    Assert.IsNotEmpty(path, $"{x},{z}");
                    for (var i = 0; i < path.Count - 1; i++) Assert.IsTrue(t.Swimmable(path[i].x, path[i].z), $"{x},{z} → {path[i]}");
                    var at = (x, z);
                    foreach (var p in path)      // duraklar arasındaki doğru da engele girmez
                    {
                        for (var k = 0f; k <= 1f; k += 0.05f)
                        {
                            float px = at.x + (p.x - at.x) * k, pz = at.z + (p.z - at.z) * k;
                            Assert.IsTrue(t.Swimmable(px, pz) || t.Walkable(px, pz), $"{x},{z} arada {px},{pz}");
                        }
                        at = p;
                    }
                    Assert.IsTrue(t.Walkable(path[path.Count - 1].x, path[path.Count - 1].z), $"{x},{z} kıyı");
                }
        }

        [Test]
        public void Acik_denizdeki_adaciga_yuzerek_gidilir()
        {
            var t = TestData.Terrain();
            const float s = 0.5f;
            var seen = new System.Collections.Generic.HashSet<(int, int)>(); var q = new System.Collections.Generic.Queue<(int, int)>();
            var st = t.NearestWalkable(t.PlazaX, t.PlazaZ);
            q.Enqueue(((int)(st.x / s), (int)(st.z / s))); var best = 999f; var at = (0f, 0f);
            while (q.Count > 0)
            {
                var (i, j) = q.Dequeue();
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (i + di, j + dj); float x = n.Item1 * s, z = n.Item2 * s;
                    if (seen.Contains(n) || !(t.Walkable(x, z) || t.Swimmable(x, z))) continue;
                    seen.Add(n); q.Enqueue(n);
                    var d = (float)System.Math.Sqrt((x - 24) * (x - 24) + (z + 79) * (z + 79));
                    if (d < best && t.Walkable(x, z)) { best = d; at = (x, z); }
                }
            }
            TestContext.WriteLine($"yüzülen adacık: merkeze {best:0.0} m, {at}, yükseklik {t.Height(24, -79):0.0}, yürünür {t.Walkable(24, -79)}");
            Assert.Less(best, 7.5f);
        }

        [Test]
        public void Yuksekten_suzulur_basinca_kapanir()
        {
            var h = new HopMotion(); h.Reset(10f);
            var opened = 0; var t = 0f;
            while (t < 1.2f) { if (h.Tick(0.02f, 0f) == HopMotion.Event.GlideOpened) opened++; t += 0.02f; }
            Assert.AreEqual(1, opened); Assert.IsTrue(h.Gliding); Assert.Less(-h.Vy, 2.2f); Assert.Greater(h.Y, 6f);
            Assert.AreEqual(HopMotion.Event.GlideClosed, h.Press()); Assert.IsFalse(h.Gliding);
            for (t = 0f; t < 2f && h.Air; t += 0.02f) Assert.AreNotEqual(HopMotion.Event.GlideOpened, h.Tick(0.02f, 0f));
            Assert.IsFalse(h.Air);
        }

        [Test]
        public void Inilmez_yerde_havada_kalir_sonra_iner()
        {
            var h = new HopMotion(); h.Reset(3f);
            for (var t = 0f; t < 6f; t += 0.02f) h.Tick(0.02f, 0f, false);
            Assert.IsTrue(h.Air); Assert.Greater(h.Y, 0.3f);
            for (var t = 0f; t < 3f && h.Air; t += 0.02f) h.Tick(0.02f, 0f);
            Assert.IsFalse(h.Air); Assert.AreEqual(0f, h.Y, 1e-3f);
        }

        [Test]
        public void Inilmez_yerde_kapatilsa_da_yere_gomulmez_ve_inince_biter()
        {
            var h = new HopMotion(); h.Reset(4f);
            for (var t = 0f; t < 0.6f; t += 0.02f) h.Tick(0.02f, 0f, false);
            h.Press();
            for (var t = 0f; t < 5f; t += 0.02f) { h.Tick(0.02f, 0f, false, 2.4f); Assert.Greater(h.Y, -0.01f); }
            Assert.Greater(h.Y, 1.5f);
            for (var t = 0f; t < 4f && h.Air; t += 0.02f) h.Tick(0.02f, 0f);
            Assert.IsFalse(h.Air); Assert.IsFalse(h.Gliding);
        }

        [Test]
        public void Suzulunen_her_yerden_inilecek_yer_bulunur()
        {
            var t = TestData.Terrain(); var none = 0; var n = 0; var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var x = t.MinX + 2f; x < t.MaxX - 2f; x += 4f)
            for (var z = t.MinZ + 2f; z < t.MaxZ - 2f; z += 4f)
            {
                if (t.Landable(x, z) || !t.GlideOver(x, z, 45f)) continue;
                n++; if (float.IsNaN(t.NearestLandable(x, z).x)) { none++; TestContext.WriteLine($"iniş yok {x:0},{z:0}"); }
            }
            TestContext.WriteLine($"denenen {n}, iniş yok {none}, {clock.ElapsedMilliseconds} ms");
            clock.Restart(); t.WindSpots(3); TestContext.WriteLine($"rüzgâr yerleri {clock.ElapsedMilliseconds} ms");
            Assert.Greater(n, 20); Assert.AreEqual(0, none);
        }

        [Test]
        public void Yardan_atlayinca_acilir_kapatilinca_acilmaz()
        {
            var h = new HopMotion(); h.Reset(5f); Assert.IsFalse(h.Open());
            h.Press(); h.Tick(0.02f, 5f); Assert.IsTrue(h.Open()); Assert.IsFalse(h.Open());
            h.Press(); Assert.IsFalse(h.Gliding); Assert.IsFalse(h.Open());
        }

        [Test]
        public void Ruzgar_tavana_kadar_kaldirir()
        {
            var h = new HopMotion(); h.Reset(0f);
            for (var t = 0f; t < 5f; t += 0.02f) { h.Lift(0.02f, 7f); h.Tick(0.02f, 0f); }
            Assert.IsTrue(h.Gliding); Assert.Greater(h.Y, 5f); Assert.Less(h.Y, 7.5f);
        }

        [Test]
        public void Ruzgar_yerleri_yuksekte_ve_inis_adaya_bagli()
        {
            var t = TestData.Terrain(); var w = t.WindSpots(3);
            foreach (var s in w) TestContext.WriteLine($"rüzgâr {s.x:0.0},{s.z:0.0} yön {s.dx:0.0},{s.dz:0.0} yar {s.drop:0.0} yükseklik {t.Height(s.x, s.z):0.0}");
            Assert.AreEqual(3, w.Count);
            foreach (var s in w) Assert.IsTrue(t.Landable(s.x, s.z));
            Assert.IsFalse(float.IsNaN(t.NearestLandable(0f, 30f).x));
        }

        [Test]
        public void Ruzgarla_yukselip_ileri_suzulen_uzaga_ve_guvenli_yere_iner()
        {
            // PetWalker'ın sayıları: kalkışta 1,6 m/sn, süzülürken 6,2 m/sn, rüzgâr en çok 2,6 sn, tavan +9 m
            var t = TestData.Terrain();
            foreach (var s in t.WindSpots(3))
            {
                var h = new HopMotion(); h.Reset(t.Height(s.x, s.z)); float x = s.x, z = s.z, top = h.Y + 9f, lift = 2.6f, high = h.Y, time = 0f;
                const float dt = 0.02f;
                do
                {
                    if (lift > 0f) { lift -= dt; if (h.Y > top - 0.9f) lift = 0f; else h.Lift(dt, top); }
                    var v = lift > 0f ? 1.6f : 6.2f; float nx = x + s.dx * v * dt, nz = z + s.dz * v * dt;
                    if (t.GlideOver(nx, nz, h.Y)) { x = nx; z = nz; }
                    var land = t.Landable(x, z); if (!land && h.Above < 2.6f) break;      // buradan sonrası otomatik iniş
                    h.Tick(dt, t.Height(x, z), land, t.GlideClear(x, z)); high = System.Math.Max(high, h.Y); time += dt;
                } while (h.Air && time < 40f);
                var far = System.Math.Sqrt((x - s.x) * (x - s.x) + (z - s.z) * (z - s.z));
                TestContext.WriteLine($"süzüldü {s.x:0},{s.z:0}: {far:0} m, {time:0.0} sn, yükseldi {high - t.Height(s.x, s.z):0.0} m");
                Assert.Less(time, 40f); Assert.Greater(far, 14.0); Assert.Greater(high - t.Height(s.x, s.z), 6f);
                Assert.IsFalse(float.IsNaN(t.NearestLandable(x, z).x));
            }
        }

        [Test]
        public void Golde_yuzulur()
        {
            var t = TestData.Terrain(); var l = t.Baked.Layout.Lake;
            Assert.IsTrue(t.Swimmable(l.X, l.Z));
            Assert.AreEqual(l.Level, t.WaterLevel(l.X, l.Z), 1e-4f);
        }
    }
}
