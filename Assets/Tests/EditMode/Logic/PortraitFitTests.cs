using System;
using System.Collections.Generic;
using NUnit.Framework;
using Pofi.Logic.App;

namespace Pofi.Tests.Logic
{
    /// <summary>Konuşan karakterin portresi: yanlardan ve üstten hiç kesilmez (Oguz, 23 Aralık 2026: bulutun sağ kenarı kesikti).</summary>
    public class PortraitFitTests
    {
        private static readonly PortraitFit.Motion Move = new PortraitFit.Motion { Yaw = -20, YawSwing = 8, Roll = 4, Hop = .04 };

        private static IEnumerable<TestCaseData> Shapes()
        {
            yield return new TestCaseData(new List<PortraitFit.Box> { new PortraitFit.Box(0, .5, 0, .95, .5, .4) }).SetName("geniş bulut");
            yield return new TestCaseData(new List<PortraitFit.Box> { new PortraitFit.Box(0, .5, 0, .2, .5, .2) }).SetName("ince uzun");
            yield return new TestCaseData(new List<PortraitFit.Box> { new PortraitFit.Box(0, .5, 0, .3, .5, .3), new PortraitFit.Box(.7, .9, 0, .25, .1, .1) }).SetName("bir yana taşan");
        }

        [TestCaseSource(nameof(Shapes))]
        public void Yanlar_ve_ust_hep_kadrajda(List<PortraitFit.Box> parts)
        {
            foreach (var from in new[] { 0.0, .2, .34, .5 })
            {
                var f = PortraitFit.Solve(parts, Move, 24, from);
                PortraitFit.Extent(parts, Move, f, out var x0, out var x1, out var y0, out var y1);
                Assert.That(double.IsNaN(f.Distance) || f.Distance <= 0, Is.False);
                var half = f.Distance * Math.Tan(24 * Math.PI / 360);      // kare çerçevenin yarısı (m)
                Assert.That(x0, Is.GreaterThan(f.X - half), "sol taştı"); Assert.That(x1, Is.LessThan(f.X + half), "sağ taştı");
                Assert.That(y1, Is.LessThan(f.Y + half), "üst taştı");
                if (!f.Cropped) Assert.That(y0, Is.GreaterThan(f.Y - half), "alt taştı");
            }
        }
    }
}
