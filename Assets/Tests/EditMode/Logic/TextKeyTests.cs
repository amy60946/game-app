using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Pofi.Tests.Logic
{
    /// <summary>
    /// Ekrana teknik yazı çıkmasın bekçisi (27 Aralık 2026): kodda istenen her yazı anahtarı tr.json'da vardır (olmayanı ekranda
    /// "[anahtar]" diye görünür) ve hiçbir ekran hata nesnesinin iletisini çocuğa göstermez.
    /// </summary>
    public class TextKeyTests
    {
        private static readonly Regex Call = new Regex(@"\b(?:T|Loc\.Get|loc\.Get)\(([^;]{0,300}?)\)");
        private static readonly Regex Key = new Regex("\"([a-z][a-z0-9_]*(?:\\.[a-z0-9_]+)+)\"(?! ?\\+)");
        private static readonly Regex Leak = new Regex(@"\b(?:e|ex|err|x)\.Message\b|\breq\.error\b");

        private static IEnumerable<string> Sources()
        {
            var scripts = Path.Combine(Directory.GetParent(TestData.PathOfData()).Parent.FullName, "Scripts");
            if (!Directory.Exists(scripts)) Assert.Ignore("Kaynak klasörü yok (paketlenmiş test).");
            return Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories);
        }

        [Test]
        public void Every_text_key_used_in_code_exists()
        {
            var tr = JObject.Parse(File.ReadAllText(Path.Combine(TestData.PathOfData(), "tr.json")));
            var have = new HashSet<string>(tr.Descendants().OfType<JProperty>().Select(p => p.Name));
            var bad = new SortedSet<string>(); var seen = 0;
            foreach (var f in Sources())
                foreach (Match c in Call.Matches(File.ReadAllText(f)))
                    foreach (Match k in Key.Matches(c.Groups[1].Value))
                    {
                        seen++; var id = k.Groups[1].Value;
                        if (!have.Contains(id) && !id.EndsWith("_")) bad.Add(Path.GetFileName(f) + ":" + id);      // "_" ile biten: anahtarın parçası
                    }
            Assert.That(seen, Is.GreaterThan(500), "kalıp yazı çağrılarını bulmuyor");
            Assert.That(bad, Is.Empty, "tr.json'da olmayan anahtar: " + string.Join(", ", bad));
        }

        /// <summary>"Seviye {0} açılır!" yazıları eki sayıya göre alır (3'te, 6'da, 8'de): düz sayı verilirse cümle bozulur ("Seviye 8 açılır!", 27 Aralık 2026).</summary>
        [Test]
        public void Level_sentences_get_the_right_suffix()
        {
            var tr = JObject.Parse(File.ReadAllText(Path.Combine(TestData.PathOfData(), "tr.json")));
            var keys = tr.Descendants().OfType<JProperty>().Where(p => p.Value.Type == JTokenType.String && Regex.IsMatch((string)p.Value, @"Seviye \{\d\} açılır")).Select(p => p.Name).ToList();
            Assert.That(keys, Is.Not.Empty);
            var bad = new List<string>();
            foreach (var f in Sources())
                foreach (var line in File.ReadLines(f))
                    foreach (var k in keys) if (line.Contains("T(\"" + k + "\"") && !line.Contains("TurkishSuffix.Locative")) bad.Add(Path.GetFileName(f) + ":" + k);
            Assert.That(bad, Is.Empty, "ek verilmeden yazılan seviye cümlesi: " + string.Join(", ", bad));
        }

        [Test]
        public void No_screen_shows_an_exception_message()
        {
            var bad = new List<string>();
            foreach (var f in Sources())
            {
                var n = 0;
                foreach (var line in File.ReadLines(f))
                {
                    n++;
                    if (Leak.IsMatch(line) && !line.Contains("Debug.Log")) bad.Add(Path.GetFileName(f) + ":" + n);
                }
            }
            Assert.That(bad, Is.Empty, "hata iletisi günlük dışında kullanılıyor: " + string.Join(", ", bad));
        }
    }
}
