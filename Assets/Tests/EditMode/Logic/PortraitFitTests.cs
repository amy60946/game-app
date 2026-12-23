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

        /// <summary>Oyundaki gerçek ölçüler (res_sekil.json), bağımsız izdüşümle: kamera gibi bakar, sekiz köşe ekranın görünen bölümünde kalır.</summary>
        [TestCase("mavi", -24, 0)] [TestCase("kiskac", -16, 0)] [TestCase("pus", -10, 0)] [TestCase("tosbi", -22, 0)] [TestCase("nur", -18, .2)] [TestCase("pitir", -22, .34)] [TestCase("hisir", -20, .34)]
        public void Oyundaki_adalilar_hic_kesilmez(string who, double yaw, double from)
        {
            var parts = ResidentShape.Facing(ResidentShape.Parse(TestData.ReadText("res_sekil.json"))[who], 1.7);
            var f = PortraitFit.Solve(parts, new PortraitFit.Motion { Yaw = yaw, YawSwing = 3, Pitch = 5 }, 24, from);
            foreach (var y in new[] { yaw - 3, yaw, yaw + 3 })
                foreach (var tilt in new[] { -5.0, 0, 5 })
                    foreach (var b in parts)
                        for (var c = 0; c < 8; c++)
                        {
                            var v = new System.Numerics.Vector3((float)(b.X + ((c & 1) * 2 - 1) * b.Hx), (float)(b.Y + ((c >> 1 & 1) * 2 - 1) * b.Hy), (float)(b.Z + ((c >> 2) * 2 - 1) * b.Hz));
                            var q = System.Numerics.Quaternion.CreateFromYawPitchRoll((float)(y * Math.PI / 180), (float)(tilt * Math.PI / 180), 0);
                            var w = System.Numerics.Vector3.Transform(v, q); var half = (f.Distance + w.Z) * Math.Tan(12 * Math.PI / 180) * 2;
                            double u = .5 + (w.X - f.X) / half, h = .5 + (w.Y - f.Y) / half;
                            // portre ekran köşesinden 40/560 yana, 14/560 aşağı taşar (StoryPlayer)
                            Assert.That(u, Is.InRange(40 / 560.0, 1 - 40 / 560.0), who + " yandan"); Assert.That(h, Is.LessThan(1), who + " üstten");
                            if (from <= 0) Assert.That(h, Is.GreaterThan(14 / 560.0), who + " alttan");
                        }
        }
    }
}
