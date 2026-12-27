using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Pembe ekran bekçisi (kullanıcı fotoğrafı, 23 Aralık 2026): bir nesne kaldırılırken üstündeki malzemeler topluca yok edilirse adanın ve evin
    /// ortak boyası da silinir, onu kullanan her şey pembe çizilir. Nesneye özel malzemeyi yalnız PetModels.Release yok eder.
    /// </summary>
    public class SharedMaterialTests
    {
        [Test]
        public void Nobody_destroys_the_materials_found_on_a_renderer()
        {
            var assets = Directory.GetParent(TestData.PathOfData()).Parent.FullName;   // Assets/_Pofi/Resources/Data → Assets/_Pofi
            var runtime = Path.Combine(assets, "Scripts", "Runtime");
            if (!Directory.Exists(runtime)) Assert.Ignore("Kaynak klasörü yok (paketlenmiş test).");
            var loop = new Regex(@"foreach\s*\(\s*var\s+(\w+)\s+in\s+[^)]*\.(?:sharedMaterials?|materials?)\s*\)[^;{]*\{?[^;}]*\bDestroy(?:Immediate)?\(\s*\1\s*\)");
            var direct = new Regex(@"\bDestroy(?:Immediate)?\(\s*[\w.\[\]()<>]*\.sharedMaterials?\b");
            var files = Directory.GetFiles(runtime, "*.cs", SearchOption.AllDirectories);
            Assert.That(files.Length, Is.GreaterThan(50));
            var bad = files.Where(f => Path.GetFileName(f) != "PetModels.cs")
                .Where(f => { var s = File.ReadAllText(f); return loop.IsMatch(s) || direct.IsMatch(s); }).Select(Path.GetFileName).ToList();
            Assert.That(bad, Is.Empty, "Paylaşılan malzemeyi yok edebilir; PetModels.Release kullan: " + string.Join(", ", bad));
            // kalıp gerçekten yakalıyor mu: hatayı yapan eski satır
            Assert.That(loop.IsMatch("foreach (var m in r.sharedMaterials) if (m != null && !RealAssets.IsShared(m)) Destroy(m);"));
        }
    
        /// <summary>Çentikli iPhone bekçisi (27 Aralık 2026): dünyaya bağlı arayüz öğesi ekran noktasını genişlik oranıyla çarparsa güvenli alan kadar kayar
        /// (ipucu ışığı "Adaya götür" yerine "Yaptım"ı aydınlatıyordu). Çeviri yalnız UiFrame / SafeArea.FromBottomLeft ile yapılır.</summary>
        [Test]
        public void Screen_points_are_converted_through_the_safe_area()
        {
            var assets = Directory.GetParent(TestData.PathOfData()).Parent.FullName; var runtime = Path.Combine(assets, "Scripts", "Runtime");
            if (!Directory.Exists(runtime)) Assert.Ignore("Kaynak klasörü yok (paketlenmiş test).");
            var ratio = new Regex(@"rect\.(?:width|height)\s*/\s*(?:Mathf\.Max\([^,]+,\s*)?(?:\(float\)\s*)?(?:UnityEngine\.)?Screen\.(?:width|height)");
            var bad = Directory.GetFiles(runtime, "*.cs", SearchOption.AllDirectories).Where(f => ratio.IsMatch(File.ReadAllText(f))).Select(Path.GetFileName).ToList();
            Assert.That(bad, Is.Empty, "Ekran noktası oranla çevriliyor; UiFrame kullan: " + string.Join(", ", bad));
            Assert.That(ratio.IsMatch("var k = Root.rect.width / Mathf.Max(1f, Screen.width);")); Assert.That(ratio.IsMatch("_root.rect.width / Mathf.Max(1f, UnityEngine.Screen.width)"));
        }
    }
}
