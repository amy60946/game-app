using System.Linq;
using NUnit.Framework;
using Pofi.Logic.Cosmetics;

namespace Pofi.Tests.Logic
{
    public class ItemSurfaceTests
    {
        [Test] public void Her_giyilenin_dokusu_belli()
        {
            var items = TestData.Load().Items.Where(i => i.Category == "accessory" || i.Category == "clothes").Select(i => i.Id).ToList();
            Assert.Greater(items.Count, 50); Assert.IsEmpty(items.Where(i => !ItemSurface.Knows(i)));
        }

        [TestCase("Items/hoodie_soft/skin_pet_15", "hoodie_soft")] [TestCase("Items/base_top/shell", "base_top")] [TestCase("Env/palm/palm", null)]
        public void Dosya_yolundan_esya(string path, string id) => Assert.AreEqual(id, ItemSurface.IdOf(path));

        [Test] public void Iplik_inceligi_yuzeyden_olculur() { Assert.AreEqual(2f, ItemSurface.MetresPerUv(4f, 1f), 1e-5f); Assert.AreEqual(0f, ItemSurface.MetresPerUv(1f, 0f)); }
    }
}
