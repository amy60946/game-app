using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Pofi.Logic.Story
{
    /// <summary>Keşif teknesinin gidebileceği yer (story.json "places").</summary>
    public sealed class VoyagePlaceDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("name")] public string Name;
        [JsonProperty("minLevel")] public int MinLevel = 1;
    }

    /// <summary>Merak Dolabı'nın eşyası: teknenin getirdiği hatıra ve kısa, gerçek bir bilgi (story.json "curios").</summary>
    public sealed class CurioDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("place")] public string Place;
        [JsonProperty("name")] public string Name;
        [JsonProperty("fact")] public string Fact;
    }

    public sealed class VoyageState
    {
        [Newtonsoft.Json.JsonExtensionData] public IDictionary<string, Newtonsoft.Json.Linq.JToken> Unknown;   // yeni sürümün alanları kaybolmasın
        public string Place;                 // boş = tekne kıyıda
        public long SentUtc, BackUtc;        // tick
        public string Curio;                 // yolda belirlenir, dönüşte görülür (uygulama silinip açılsa da değişmez)
        public int Trips;
        public bool Told;                    // "tekne döndü" haberi verildi
        public List<string> Found = new List<string>();
    }

    /// <summary>
    /// Keşif teknesi (22 Aralık 2026; tekrarı kıran günlük döngü). Çocuk tekneye bir atıştırmalık koyar ve nereye gideceğini seçer; tekne
    /// gerçek zamanda iki saat sonra küçük bir hatırayla döner. Hatıra her zaman yenidir, dolap dolana kadar tekrar gelmez. Geciken çocuk bir
    /// şey kaybetmez: tekne kıyıda bekler, bildirim ve geri sayım baskısı yok. İnci ve Güneş Taşı vermez.
    /// </summary>
    public static class Voyage
    {
        public const int Xp = 8;
        /// <summary>Rehberin başı kalabalık olmasın: tekne kulübeden sonra (ya da 4. seviyede) kıyıya gelir.</summary>
        public static bool Open(int level, bool hutBuilt) => hutBuilt || level >= 4;
        public static readonly TimeSpan Length = TimeSpan.FromHours(2);

        public static bool Away(VoyageState st) => !string.IsNullOrEmpty(st.Place);

        /// <summary>Döndü mü. Cihaz saati gidişten öncesine alındıysa yolculuk o andan yeniden başlar: tekne ne sonsuza dek yolda kalır ne de anında döner.</summary>
        public static bool Back(VoyageState st, DateTime utc)
        {
            if (!Away(st)) return false;
            if (utc.Ticks < st.SentUtc) { st.SentUtc = utc.Ticks; st.BackUtc = (utc + Length).Ticks; }
            return utc.Ticks >= st.BackUtc;
        }

        /// <summary>Bu yerin hatıraları tamam, başka açık yerde eksik var: tekne oraya gitmez (atıştırmalık boşa harcanmasın).</summary>
        public static bool Finished(StoryBook book, VoyageState st, string place, int level) =>
            FoundIn(book, st, place) >= book.Curios.Count(c => c.Place == place) &&
            Places(book, level).Any(p => FoundIn(book, st, p.Id) < book.Curios.Count(c => c.Place == p.Id));

        public static int MinutesLeft(VoyageState st, DateTime utc) =>
            !Away(st) || Back(st, utc) ? 0 : Math.Max(1, (int)Math.Ceiling(new TimeSpan(st.BackUtc - utc.Ticks).TotalMinutes));

        public static List<VoyagePlaceDef> Places(StoryBook book, int level) => book.Places.Where(p => p.MinLevel <= level).ToList();

        public static int FoundIn(StoryBook book, VoyageState st, string place) => book.Curios.Count(c => c.Place == place && st.Found.Contains(c.Id));

        /// <summary>Dolapta eksik hatırası olan yer (hepsi doluysa yine gidilir: tekne yalnız bilgi hatırlatır).</summary>
        public static bool Send(StoryBook book, VoyageState st, string place, int level, DateTime utc, int seed)
        {
            if (Away(st) || Places(book, level).All(p => p.Id != place) || Finished(book, st, place, level)) return false;
            var all = book.Curios.Where(c => c.Place == place).ToList();
            if (all.Count == 0) return false;
            var fresh = all.Where(c => !st.Found.Contains(c.Id)).ToList();
            var pool = fresh.Count > 0 ? fresh : all;
            st.Curio = pool[(int)((uint)(seed * 31 + st.Trips * 17) % (uint)pool.Count)].Id;
            st.Place = place; st.SentUtc = utc.Ticks; st.BackUtc = (utc + Length).Ticks; st.Told = false; st.Trips++;
            return true;
        }

        /// <summary>Dönen tekneyi karşılar: hatırayı dolaba koyar. Tekne yoldaysa null. IsNew: dolapta ilk kez.</summary>
        public static (CurioDef Curio, bool IsNew)? Collect(StoryBook book, VoyageState st, DateTime utc)
        {
            if (!Back(st, utc)) return null;
            var c = book.Curios.FirstOrDefault(x => x.Id == st.Curio) ?? book.Curios.FirstOrDefault(x => x.Place == st.Place);
            st.Place = null; st.Curio = null;
            if (c == null) return null;
            var isNew = !st.Found.Contains(c.Id);
            if (isNew) st.Found.Add(c.Id);
            return (c, isNew);
        }

        /// <summary>Tekneye konacak atıştırmalık: çantada en çok olandan (tek kalanı harcamamaya çalışır). Yoksa null.</summary>
        public static string Snack(IEnumerable<KeyValuePair<string, int>> foods) =>
            foods.Where(f => f.Value > 0).OrderByDescending(f => f.Value).ThenBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Key).FirstOrDefault();
    }

    /// <summary>Teknenin kıyıdaki yeri: yürünebilir kumsal noktası ve hemen önünde açık deniz (belirlenimci).</summary>
    public static class VoyageSpot
    {
        /// <summary>X, Z çocuğun duracağı kumsal; Dx, Dz denize doğru birim yön; Out teknenin yüzdüğü uzaklık.</summary>
        public static (float X, float Z, float Dx, float Dz, float Out)? Find(Island.IslandTerrain t, float nearX, float nearZ, float maxDist = 70f)
        {
            (float, float, float, float, float)? best = null; var bestD = float.MaxValue;
            for (var x = nearX - maxDist; x <= nearX + maxDist; x += 1.5f)
                for (var z = nearZ - maxDist; z <= nearZ + maxDist; z += 1.5f)
                {
                    var d = (x - nearX) * (x - nearX) + (z - nearZ) * (z - nearZ);
                    if (d >= bestD || d > maxDist * maxDist || !t.Walkable(x, z)) continue;
                    var h = t.Height(x, z); if (h < 0.05f || h > 0.8f) continue;
                    if (t.Regions.Any(r => (r.X - x) * (r.X - x) + (r.Z - z) * (r.Z - z) < 100f)) continue;
                    for (var k = 0; k < 16; k++)
                    {
                        var a = k * Math.PI / 8; var dx = (float)Math.Cos(a); var dz = (float)Math.Sin(a);
                        var o = 0f;
                        for (var s = 2f; s <= 7f && o == 0f; s += 0.5f) if (t.Height(x + dx * s, z + dz * s) < -0.45f) o = s;
                        if (o == 0f) continue;
                        var open = true;                                  // tekne açılırken karaya çarpmasın
                        for (var s = o; s <= o + 26f && open; s += 1.5f) open = t.Height(x + dx * s, z + dz * s) < -0.3f;
                        if (!open) continue;
                        best = (x, z, dx, dz, o + 1.2f); bestD = d; break;
                    }
                }
            return best;
        }
    }
}
