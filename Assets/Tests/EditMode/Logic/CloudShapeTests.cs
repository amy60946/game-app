using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Island;

namespace Pofi.Tests
{
    public class CloudShapeTests
    {
        [Test]
        public void Every_cloud_is_one_closed_body_that_faces_outwards()
        {
            for (var seed = 1; seed <= 6; seed++)
                foreach (var low in new[] { false, true })
                {
                    var c = new CloudShape(seed, low); var vol = 0.0; Assert.IsTrue(c.V.Concat(c.N).Concat(c.Ao).All(x => !float.IsNaN(x) && !float.IsInfinity(x)));
                    for (var i = 0; i < c.T.Length; i += 3)
                    {
                        int a = c.T[i] * 3, b = c.T[i + 1] * 3, d = c.T[i + 2] * 3; double ax = c.V[a], ay = c.V[a + 1], az = c.V[a + 2], bx = c.V[b], by = c.V[b + 1], bz = c.V[b + 2], dx = c.V[d], dy = c.V[d + 1], dz = c.V[d + 2];
                        vol += (ax * (by * dz - bz * dy) - ay * (bx * dz - bz * dx) + az * (bx * dy - by * dx)) / 6.0;
                    }
                    Assert.Greater(vol, 0.3, "bulut " + seed + ": yüzler içe bakıyor ya da hacim yok");
                    var w = Enumerable.Range(0, c.Ao.Length).Select(k => c.V[k * 3]).ToArray(); Assert.Greater(w.Max() - w.Min(), 2.4f); Assert.Less(w.Max() - w.Min(), 3.8f);
                    Assert.Greater(Enumerable.Range(0, c.Ao.Length).Min(k => c.V[k * 3 + 1]), -0.05f, "taban düz");
                }
        }
    }
}
