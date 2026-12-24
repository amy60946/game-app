using Pofi.Logic.Core;

namespace Pofi.Logic.Story
{
    /// <summary>
    /// Hikâyenin kahramanı çocuğun seçtiği arkadaştır (24 Aralık 2026). Metin Okti'ye göre yazılıdır (docs/hikaye/senaryo.txt);
    /// başka arkadaşta ad değişir, ahtapota özgü birkaç söz de ona uyan biçimine döner. Giriş filminin
    /// resimlerinde Seki vardır: orada ad hep onunki (<see cref="Pofi.Logic.App.PetRoster.FirstName"/>).
    /// </summary>
    public static class StoryHero
    {
        private static readonly (string from, string to)[] Swaps =
        {
            ("küçük ahtapot Okti", "küçük Okti"), ("Ahtapot Okti", "Okti"), ("Sekiz koluyla sekiz işe", "Bir solukta sekiz işe"),
            ("artık yetişkin bir ahtapot", "artık kocaman"), (" Artık genç bir ahtapot.", " Boyu uzadı."),
            // zirvede kol şakası: yalnız Okti'nin sekiz kolu var, ötekilerin iki
            ("Öteki yedisi manzaraya bakıyor", "Öteki de manzarayı gösteriyor"), ("Yedisi dinleniyor", "Öteki dinleniyor"),
            ("Öteki yedisi izinde", "Öteki izinde"), ("sekizi de meşgul", "ikisi de meşgul"),
        };

        public static string Text(string text, string hero)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (string.IsNullOrEmpty(hero)) hero = "Okti";
            if (hero != "Okti") foreach (var (from, to) in Swaps) text = text.Replace(from, to);
            return Localization.Named(text.Replace("{pet}", hero), hero);
        }
    }
}
