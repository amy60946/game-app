using NUnit.Framework;
using Pofi.EditorTools;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace Pofi.Tests
{
    /// <summary>
    /// Bütün gölgelendiriciler telefonların kendi grafik dilleri için derlenir (26 Aralık 2026: Pofi/Craft yalnız iPhone'da derlenmiyordu, web önizlemesi hatayı göstermedi).
    /// iPhone: Metal. Android: Vulkan, eski telefonlarda GLES.
    /// </summary>
    public class ShaderMetalTests
    {
        [TestCase(ShaderCompilerPlatform.Metal, BuildTarget.iOS), TestCase(ShaderCompilerPlatform.Vulkan, BuildTarget.Android), TestCase(ShaderCompilerPlatform.GLES3x, BuildTarget.Android), Timeout(1500000)]
        public void Butun_golgelendiriciler_telefonda_derlenir(ShaderCompilerPlatform api, BuildTarget phone)
        {
            var bad = ShaderGuard.Compile(api, phone, out var tried);
            Debug.Log($"[Pofi] {phone} {api} gölgelendirici denemesi: {tried} sürüm, {bad.Count} hata");
            Assert.That(tried, Is.GreaterThan(100), "gölgelendiriciler bulunamadı");
            Assert.That(bad, Is.Empty, string.Join("\n", bad));
        }
    }
}
