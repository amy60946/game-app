using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Resources.Load uzantıya bakmaz: aynı klasörde aynı adla iki dosya (x.png + x.jpg) kalırsa hangisinin geleceği belli olmaz.
    /// Yeni adalı modellerine eski boya böyle binmişti (23 Aralık 2026).
    /// </summary>
    public class ResourceNamesTests
    {
        [Test]
        public void Ayni_adla_iki_dosya_yok()
        {
            var root = Path.GetDirectoryName(TestData.PathOfData().TrimEnd(Path.DirectorySeparatorChar, '/'));
            var twice = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".meta", StringComparison.Ordinal) && !Path.GetFileName(f).StartsWith(".", StringComparison.Ordinal))
                .GroupBy(f => Path.Combine(Path.GetDirectoryName(f), Path.GetFileNameWithoutExtension(f))).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.That(twice, Is.Empty);
        }
    }
}
