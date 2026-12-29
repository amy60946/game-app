using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Yutulan kod bekçisi (27 Aralık 2026): tek satırlık uzun bloklarda araya giren "//" satırın gerisini yorum yapar; derleyici bir şey
    /// demez, kod hiç çalışmaz (seviye kutlamasında ışık geçişi, basamak oyununda son bakış böyle kaybolmuştu).
    /// </summary>
    public class SwallowedCodeTests
    {
        private static readonly Regex Text = new Regex("\"(\\\\.|[^\"\\\\])*\"");
        private static readonly Regex Code = new Regex(@"(^|[;{}\s])(if ?\(|else\b|for ?\(|foreach ?\(|return\b|var \w+ =|[_A-Za-z][\w.\[\]]*\([^)]*\);|[_A-Za-z][\w.]* [-+*]?= [^=].*;)");

        private static bool Swallows(string line)
        {
            var s = Text.Replace(line, "\"\"");
            var k = s.IndexOf("//", System.StringComparison.Ordinal);
            if (k < 0 || s.Substring(0, k).Trim().Length == 0) return false;   // tek başına yorum satırı
            var c = s.Substring(k + 2);
            return c.TrimEnd().EndsWith(";") && Code.IsMatch(c);
        }

        [Test]
        public void No_code_hides_behind_a_trailing_comment()
        {
            var assets = Directory.GetParent(TestData.PathOfData()).Parent.FullName;
            var scripts = Path.Combine(assets, "Scripts");
            if (!Directory.Exists(scripts)) Assert.Ignore("Kaynak klasörü yok (paketlenmiş test).");
            var bad = new List<string>();
            foreach (var f in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
            {
                var n = 0;
                foreach (var line in File.ReadLines(f)) { n++; if (Swallows(line)) bad.Add(Path.GetFileName(f) + ":" + n); }
            }
            Assert.That(bad, Is.Empty, "Yorumun içinde kalmış kod: " + string.Join(", ", bad));
            // kalıp gerçekten yakalıyor mu: hatalı eski satırlar
            Assert.That(Swallows("if (t > end) ShowGo();      // yazı oturmadan düğme gelmez if (At(end + 0.7f)) _port.Sweep();"));
            Assert.That(Swallows("x = 1f; }      // yüzü gideceği yerde else if (_run.Done) _face = 0f;"));
            Assert.That(!Swallows("a = 1; // kısa açıklama; ikinci cümle"));
        }
    }
}
