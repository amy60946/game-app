using System;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests.Logic
{
    public class TreeShapeTests
    {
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
                        Assert.IsTrue(m.Uv.All(u => u >= -0.001f && u <= 1.001f), k + " kart taşması");
                        Assert.IsTrue(m.T.All(i => i >= 0 && i < m.Count));
                        var y = Enumerable.Range(0, m.Count).Select(i => m.V[i * 3 + 1]).ToList();
                        Assert.That(y.Min(), Is.InRange(-0.45f, 0.06f), k + " taban"); Assert.That(y.Max(), Is.InRange(0.7f, 1.6f), k + " boy");
                    }
                    Assert.Less(near.Triangles, 2700, k + " yakın"); Assert.Less(far.Triangles, 620, k + " uzak"); Assert.Less(far.Triangles, near.Triangles * 0.62f);
                }
        }

        [Test]
        public void Same_variant_is_always_the_same_tree()
        {
            var a = TreeShape.Build(TreeKind.Pine, 2, false); var b = TreeShape.Build(TreeKind.Pine, 2, false);
            CollectionAssert.AreEqual(a.V, b.V); Assert.AreNotEqual(a.V.Count, TreeShape.Build(TreeKind.Pine, 3, false).V.Count);
        }
    }
}
