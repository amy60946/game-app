using NUnit.Framework;
using Pofi.EditorTools;
using UnityEngine;

namespace Pofi.Tests
{
    /// <summary>
    /// Bütün gölgelendiriciler iPhone için derlenir (26 Aralık 2026: Pofi/Craft yalnız iPhone'da derlenmiyordu, web önizlemesi hatayı göstermedi).
    /// </summary>
    public class ShaderMetalTests
    {
        [Test, Timeout(1500000)]
        public void Butun_golgelendiriciler_iPhone_icin_derlenir()
        {
            var bad = ShaderGuard.Metal(out var tried);
            Debug.Log($"[Pofi] iPhone gölgelendirici denemesi: {tried} sürüm, {bad.Count} hata");
            Assert.That(tried, Is.GreaterThan(100), "gölgelendiriciler bulunamadı");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }
    }
}
