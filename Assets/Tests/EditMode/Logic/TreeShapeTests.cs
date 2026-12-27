using System;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    public class TreeShapeTests
    {
        /// <summary>Yüzlerin ne kadarı (alanca) kendi normaliyle aynı yana bakar? Ters örülen yüz oyunda hiç çizilmez (arka yüzler atılır).</summary>
        private static float Facing(TreeMesh m)
        {
            double ok = 0, all = 0; float X(int i, int k) => m.V[i * 3 + k]; float Nn(int i, int k) => m.N[i * 3 + k];
            for (var t = 0; t < m.T.Count; t += 3)
            {
                int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2]; double ux = X(b, 0) - X(a, 0), uy = X(b, 1) - X(a, 1), uz = X(b, 2) - X(a, 2), vx = X(c, 0) - X(a, 0), vy = X(c, 1) - X(a, 1), vz = X(c, 2) - X(a, 2);
                double cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx, area = Math.Sqrt(cx * cx + cy * cy + cz * cz); if (area < 1e-9) continue; all += area;
                if (cx * (Nn(a, 0) + Nn(b, 0) + Nn(c, 0)) + cy * (Nn(a, 1) + Nn(b, 1) + Nn(c, 1)) + cz * (Nn(a, 2) + Nn(b, 2) + Nn(c, 2)) > 0) ok += area;
            }
            return all <= 0 ? 1f : (float)(ok / all);
        }

        /// <summary>27 Aralık 2026: mağaranın kaya kütlesi ters örülmüştü; arkasındaki ışık perdesi adada televizyon ekranı gibi görünüyordu.</summary>
        [Test]
        public void Butun_kaya_ve_kutuk_yuzleri_disa_bakar()
        {
            var all = new System.Collections.Generic.List<(string, TreeMesh)>();
            foreach (RockKind k in Enum.GetValues(typeof(RockKind))) for (var v = 0; v < 4; v++) all.Add((k + " " + v, NatureShape.Stone(k, v, 2)));
            for (var v = 0; v < 4; v++) { all.Add(("rooted" + v, NatureShape.Rooted(v, 1f))); all.Add(("log" + v, NatureShape.Log(v, 2f, 0.3f))); all.Add(("driftwood" + v, NatureShape.Driftwood(v))); all.Add(("stump" + v, NatureShape.Stump(v))); all.Add(("mushrooms" + v, NatureShape.Mushrooms(v))); }
            all.Add(("bounce", NatureShape.BounceShroom())); all.Add(("logbridge", NatureShape.LogBridge(5f, 1.6f))); all.Add(("ropebridge", NatureShape.RopeBridge(6f, 1.6f))); all.Add(("cave", NatureShape.CaveMouth(2)));
            var bad = all.Select(x => (x.Item1, Facing(x.Item2))).Where(x => x.Item2 < 0.97f).ToList(); Assert.IsEmpty(bad, string.Join(" · ", bad));
            // kaya: dışarı; mağara: dış kabuk dışarı, tünelin içi içeri
            var cave = NatureShape.CaveMouth(2); var w = NatureShape.CaveRing + 1;
            float Out(int row) => Enumerable.Range(0, w).Average(i => { var q = (row * w + i) * 3; var r = Math.Sqrt(cave.V[q] * cave.V[q] + cave.V[q + 1] * cave.V[q + 1]); return (float)((cave.N[q] * cave.V[q] + cave.N[q + 1] * cave.V[q + 1]) / Math.Max(r, 1e-6)); });
            Assert.Greater(Out(4), 0.4f, "dış kabuk dışa bakar"); Assert.Less(Out(NatureShape.CaveLip + 12), -0.4f, "tünelin içi görünür");
            foreach (RockKind k in Enum.GetValues(typeof(RockKind)))
            {
                var m = NatureShape.Stone(k, 1, 2); var cy = Enumerable.Range(0, m.Count).Average(i => m.V[i * 3 + 1]);
                Assert.Greater(Enumerable.Range(0, m.Count).Average(i => m.N[i * 3] * m.V[i * 3] + m.N[i * 3 + 1] * (m.V[i * 3 + 1] - cy) + m.N[i * 3 + 2] * m.V[i * 3 + 2]), 0f, k + " içe bakıyor");
            }
        }

        [Test]
        public void Every_tree_is_finite_grounded_and_within_budget()
        {
            foreach (TreeKind k in Enum.GetValues(typeof(TreeKind)))
                for (var v = 0; v < TreeShape.Variants(k); v++)
                {
                    var near = TreeShape.Build(k, v, false); var far = TreeShape.Build(k, v, true);
                    foreach (var m in new[] { near, far })
                    {
                        Assert.IsTrue(m.V.All(float.IsFinite) && m.N.All(float.IsFinite) && m.C.All(c => c >= 0f && c <= 1.001f), k + " " + v);
                        // yaprak kartı resmin içinde kalır; gövdedeki kesik dal yüzü (y + 10) birim dairede: yaş halkaları özden kabuğa çizilir
                        for (var i = 0; i < m.Count; i++)
                        {
                            float u = m.Uv[i * 2], w = m.Uv[i * 2 + 1]; var cut = m.C[i * 4 + 3] > 0.75f && w > 5f;
                            Assert.IsTrue(cut ? u * u + (w - 10f) * (w - 10f) < 1.01f : u >= -0.001f && u <= 1.001f && w >= -0.001f && w <= 1.001f, k + " kart taşması");
                        }
                        Assert.IsTrue(m.T.All(i => i >= 0 && i < m.Count));
                        var y = Enumerable.Range(0, m.Count).Select(i => m.V[i * 3 + 1]).ToList();
                        Assert.That(y.Min(), Is.InRange(-0.45f, 0.06f), k + " taban"); Assert.That(y.Max(), Is.InRange(0.7f, 1.6f), k + " boy");
                    }
                    Assert.Less(near.Triangles, 2700, k + " yakın"); Assert.Less(far.Triangles, 620, k + " uzak"); Assert.Less(far.Triangles, near.Triangles * 0.62f);
                }
        }

        [Test]
        public void Grown_trees_show_cut_branches_only_up_close()
        {
            bool Cut(TreeMesh m) => Enumerable.Range(0, m.Count).Any(i => m.Uv[i * 2 + 1] > 5f);
            foreach (var k in new[] { TreeKind.Pine, TreeKind.Round, TreeKind.Birch, TreeKind.Blossom }) { Assert.IsTrue(Cut(TreeShape.Build(k, 0, false)), k + " yakın"); Assert.IsFalse(Cut(TreeShape.Build(k, 0, true)), k + " uzak"); }
            Assert.IsFalse(Cut(TreeShape.Build(TreeKind.Bush, 0, false)));
        }

        [Test]
        public void Same_variant_is_always_the_same_tree()
        {
            var a = TreeShape.Build(TreeKind.Pine, 2, false); var b = TreeShape.Build(TreeKind.Pine, 2, false);
            CollectionAssert.AreEqual(a.V, b.V); Assert.AreNotEqual(a.V.Count, TreeShape.Build(TreeKind.Pine, 3, false).V.Count);
        }
    }
}
