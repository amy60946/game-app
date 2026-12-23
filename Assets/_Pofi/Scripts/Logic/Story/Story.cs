using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Story
{
    // Hikâye (kullanıcı onayı 23 Ekim 2026; metin: "Pofi Adası Hikâyesi" belgesi). Veri Resources/Data/story.json'da;
    // metin değişikliği kod değiştirmez. Sahneler adanın üstünde oynar (portre + balon); her sahne bir kez, sonra Defter'de.

    /// <summary>Bir konuşma satırı. <see cref="Text"/> varsayılan (B grubu); A ve K için kısa, C için esprili sürüm olabilir.</summary>
    public sealed class StoryLine
    {
        [JsonProperty("who")] public string Who;      // narrator, okti, kiskac, pitir, hisir, mavi, tosbi, nur, pus
        [JsonProperty("text")] public string Text;
        [JsonProperty("a")] public string Short;      // A (6–8) ve K (≤5)
        [JsonProperty("c")] public string Teen;       // C (13 ve üstü)
        [JsonProperty("mood")] public string Mood;    // happy, surprised, sad, think (portre ifadesi)
    }

    public sealed class StoryScene
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("chapter")] public int Chapter;
        [JsonProperty("trigger")] public string Trigger;   // intro | level | spot | event
        [JsonProperty("arg")] public string Arg;           // seviye no, onarım noktası kimliği ya da sayaç adı
        [JsonProperty("after")] public string After;       // önce bu sahne izlenmiş olmalı (ana hikâye tek sıra; yan sahne zamanı gelmeden çıkmaz)
        [JsonProperty("until")] public string Until;       // bu sahne izlendiyse artık oynamaz (sır açıldıktan sonra anlamı kalmayan yan sahne)
        [JsonProperty("before")] public string Before;     // bu onarım noktası çoktan açıldıysa sahne atlanır, Defter'de durur ("köprü yarım!" köprü bitince söylenmez)
        [JsonProperty("nextDay")] public bool NextDay;     // son ana sahneden en erken ertesi gün (taş hikâyeyi beklerse beklemez, StoryDirector.Next)
        [JsonProperty("fresh")] public bool Fresh;         // olay, öncül sahneden SONRA yeniden yaşanmalı (ör. şenlik önceden kutlanmış olabilir)
        [JsonProperty("side")] public bool Side;           // yan sahne: bölümü ilerletmez, ana sahneden sonra gelir
        [JsonProperty("job")] public string Job;           // Yarım İşler: hangi becerinin adalısı (SkillCatalog anahtarı)
        [JsonProperty("page")] public string Page;         // sahneyle birlikte verilen günlük sayfası
        [JsonProperty("summary")] public string Summary;   // hikâye kapalıyken tek satırlık balon
        [JsonProperty("art")] public string Art;           // sahne/yükleme görseli (Resources/Art/Story/<art>)
        [JsonProperty("lines")] public List<StoryLine> Lines = new List<StoryLine>();
    }

    public sealed class StoryChapterDef
    {
        [JsonProperty("n")] public int Number;
        [JsonProperty("title")] public string Title;
        [JsonProperty("hint")] public string Hint;         // kapalıyken: nasıl açılır (kısa, çocuğa)
        [JsonProperty("job")] public string Job;           // Okti'nin listesindeki iş (sekiz iş = sekiz bölüm)
    }

    /// <summary>
    /// Yarım İş (yeni hikâye, 23 Aralık 2026): her adalının bitiremediği bir iş var ve bir beceriye bağlı. Ebeveynin onayladığı görev o becerinin
    /// yıldızını artırır, yıldız eşiklerinde (RealTaskRewards.TierStars ve ilk yıldız) adalının işi bir adım ilerler. İlerleme geri gitmez.
    /// </summary>
    public sealed class HalfJobDef
    {
        [JsonProperty("skill")] public string Skill;
        [JsonProperty("who")] public string Who;
        [JsonProperty("title")] public string Title;
        [JsonProperty("steps")] public List<string> Steps = new List<string>();   // 0 = başlangıç, sonra her sahne bir adım
    }

    /// <summary>Fener bekçisinin günlük sayfası (H3).</summary>
    public sealed class LorePageDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("n")] public int Number;
        [JsonProperty("text")] public string Text;
        [JsonProperty("where")] public string Where;       // tosbi | sparkle | region:<id> | lighthouse
        [JsonProperty("chapter")] public int Chapter;      // bu bölümden itibaren bulunabilir
    }

    /// <summary>Adalı isteği (H4). Ödül eşya/XP; coin asla (coin yalnız onaylı gerçek görevden).</summary>
    public sealed class RequestDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("who")] public string Who;
        [JsonProperty("text")] public string Text;
        [JsonProperty("need")] public string Need;         // malzeme ya da eşya kimliği
        [JsonProperty("count")] public int Count = 1;
        [JsonProperty("reward")] public string RewardItem; // eşya kimliği (boş olabilir)
        [JsonProperty("xp")] public int Xp;
        [JsonProperty("minLevel")] public int MinLevel = 1;
    }

    /// <summary>Günün küçük sürprizi (O3): kaçırılırsa ceza yok.</summary>
    public sealed class SurpriseDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("kind")] public string Kind;          // bottle, crabs, butterfly, shells, starfish, gull
        [JsonProperty("minLevel")] public int MinLevel = 1;
        [JsonProperty("xp")] public int Xp = 3;
        [JsonProperty("say")] public string Say;
    }

    /// <summary>Yükleme görseli (hikâyeyle eşleşen; yalnız ulaşılmış bölümünkiler).</summary>
    public sealed class LoadingArtDef
    {
        [JsonProperty("id")] public string Id;
        [JsonProperty("chapter")] public int Chapter;
        [JsonProperty("tip")] public string Tip;
    }

    public sealed class StoryBook
    {
        /// <summary>Hikâyenin sürümü: kayıttaki sürüm küçükse <see cref="StoryDirector.Init"/> eski ilerlemeyi yeni hikâyeye taşır.</summary>
        [JsonProperty("version")] public int Version = 1;
        [JsonProperty("jobs")] public List<HalfJobDef> Jobs = new List<HalfJobDef>();
        [JsonProperty("chapters")] public List<StoryChapterDef> Chapters = new List<StoryChapterDef>();
        [JsonProperty("scenes")] public List<StoryScene> Scenes = new List<StoryScene>();
        [JsonProperty("pages")] public List<LorePageDef> Pages = new List<LorePageDef>();
        [JsonProperty("requests")] public List<RequestDef> Requests = new List<RequestDef>();
        [JsonProperty("surprises")] public List<SurpriseDef> Surprises = new List<SurpriseDef>();
        [JsonProperty("places")] public List<VoyagePlaceDef> Places = new List<VoyagePlaceDef>();
        [JsonProperty("curios")] public List<CurioDef> Curios = new List<CurioDef>();
        [JsonProperty("arts")] public List<LoadingArtDef> Arts = new List<LoadingArtDef>();
        [JsonProperty("names")] public Dictionary<string, string> Names = new Dictionary<string, string>();

        public static StoryBook Parse(string json) =>
            string.IsNullOrWhiteSpace(json) ? new StoryBook() : JsonConvert.DeserializeObject<StoryBook>(json) ?? new StoryBook();

        public StoryScene Scene(string id) => Scenes.FirstOrDefault(s => s.Id == id);
        public string NameOf(string who) => who != null && Names.TryGetValue(who, out var n) ? n : who ?? "";

        /// <summary>Çocuğun hikâyede ulaştığı bölüm (0 = giriş). Seviyeden değil, izlenen ana sahnelerden: hikâye ile oyun birlikte ilerler.</summary>
        public int ChapterFor(StoryState st) => st == null ? 0 : Scenes.Where(s => !s.Side && st.Seen.Contains(s.Id)).Select(s => s.Chapter).DefaultIfEmpty(0).Max();

        /// <summary>Bölüm bitti mi: bütün ana sahneleri izlendi (Okti'nin listesinde işin üstü çizilir).</summary>
        public bool ChapterDone(StoryState st, int chapter) => st != null && Scenes.Any(s => !s.Side && s.Chapter == chapter) && Scenes.Where(s => !s.Side && s.Chapter == chapter).All(s => st.Seen.Contains(s.Id));

        /// <summary>Yarım işte kaçıncı adımdayız (izlenen sahne sayısı).</summary>
        public int JobStep(StoryState st, string skill) => st == null ? 0 : Scenes.Count(s => s.Job == skill && st.Seen.Contains(s.Id));

        public List<string> Validate(ISet<string> spots)
        {
            var e = new List<string>();
            foreach (var g in Scenes.GroupBy(s => s.Id).Where(g => g.Count() > 1)) e.Add("sahne tekrar: " + g.Key);
            foreach (var s in Scenes)
            {
                if (s.Lines.Count == 0) e.Add(s.Id + ": satır yok");
                if (s.Lines.Count > 6) e.Add(s.Id + ": en çok 6 satır");
                foreach (var l in s.Lines)
                {
                    if (string.IsNullOrWhiteSpace(l.Text)) e.Add(s.Id + ": boş satır");
                    else if (l.Text.Split(' ').Length > 14) e.Add(s.Id + ": satır uzun: " + l.Text);
                    if (l.Who != "narrator" && !Names.ContainsKey(l.Who ?? "")) e.Add(s.Id + ": bilinmeyen konuşan " + l.Who);
                }
                foreach (var link in new[] { s.After, s.Until })
                    if (!string.IsNullOrEmpty(link) && Scenes.All(o => o.Id != link)) e.Add(s.Id + ": bilinmeyen sahne bağı " + link);
                if (!string.IsNullOrEmpty(s.After) && Scenes.FindIndex(o => o.Id == s.After) > Scenes.IndexOf(s)) e.Add(s.Id + ": öncülü dosyada sonra geliyor");
                if (s.Fresh && string.IsNullOrEmpty(s.After)) e.Add(s.Id + ": fresh için öncül gerekir");
                if (!string.IsNullOrEmpty(s.Page) && Pages.All(p => p.Id != s.Page)) e.Add(s.Id + ": bilinmeyen sayfa " + s.Page);
                if (!string.IsNullOrEmpty(s.Job) && Jobs.All(j => j.Skill != s.Job)) e.Add(s.Id + ": bilinmeyen yarım iş " + s.Job);
                if (s.Trigger == StoryDirector.Level && !int.TryParse(s.Arg, out _)) e.Add(s.Id + ": seviye sayı olmalı");
                if (s.Trigger == StoryDirector.Spot && spots != null && !spots.Contains(s.Arg)) e.Add(s.Id + ": bilinmeyen onarım noktası " + s.Arg);
                if (string.IsNullOrWhiteSpace(s.Summary)) e.Add(s.Id + ": özet yok");
            }
            foreach (var j in Jobs)
                if (j.Steps.Count != Scenes.Count(s => s.Job == j.Skill) + 1) e.Add(j.Skill + ": yarım iş adımı sayısı sahnelerle tutmuyor");
            foreach (var r in Requests)
            {
                if (r.Count < 1) e.Add(r.Id + ": adet en az 1");
                if (!Names.ContainsKey(r.Who ?? "")) e.Add(r.Id + ": bilinmeyen adalı " + r.Who);
                if (string.IsNullOrWhiteSpace(r.Need) || string.IsNullOrWhiteSpace(r.Text)) e.Add(r.Id + ": istek eksik");
            }
            return e;
        }
    }

    [Serializable]
    public sealed class OpenRequest
    { [Newtonsoft.Json.JsonExtensionData] public IDictionary<string, Newtonsoft.Json.Linq.JToken> Unknown;
        public string Id;
        public int Day;      // geldiği gün (süre dolmaz; yalnız sıralama için)
    }

    [Serializable]
    public sealed class DiaryLine
    {
        public string Key;          // tr.json anahtarı (diary.*)
        public string[] Args = new string[0];
    }

    [Serializable]
    public sealed class DiaryEntry
    {
        public int Day;
        public List<DiaryLine> Lines = new List<DiaryLine>();
    }

    /// <summary>Hikâye ve günlük ada hayatı kaydı (oyun kaydında).</summary>
    [Serializable]
    public sealed class StoryState
    {
        /// <summary>
        /// Yağmur günde bir. Tarih geri alınınca yeniden yağmaz; ama saat bir ara çok ileri kurulup düzeltildiyse (bir haftadan fazla fark)
        /// eski ileri tarih yağmuru sonsuza dek kapatmaz: geçmişte kalan günler ayrı sayılır, hiçbir gün iki kez kullanılmaz.
        /// </summary>
        public bool CanRain(int day) => day > RainDay || (RainDay - day > 7 && day > RainPast);
        public void Rained(int day) 
        {
            if (day <= RainDay) { RainPast = day; return; }
            if (day - RainDay > 7) RainPast = Math.Max(RainPast, RainDay);   // uzun sıçrama yanlış saat olabilir: önceki son gün unutulmasın
            RainDay = day;
        }
        public int RainPast;

        /// <summary>Kaydın hikâye sürümü (0 = 23 Aralık 2026 öncesi dokuz bölümlük hikâye).</summary>
        public int Version;
        /// <summary>Son ana sahnenin ve son yarım iş sahnesinin günü (ertesi güne bırakılan sahneler; günde en çok bir yarım iş).</summary>
        public int MainDay, JobDay;
        /// <summary>Pus'un saklandığı yerde en son bulunduğu gün (saklambaç günde bir).</summary>
        public int PusDay;
        /// <summary>"fresh" sahnelerin başlangıç sayımı: öncül sahne izlendiğinde olay sayacı kaçtı.</summary>
        public Dictionary<string, int> Marks = new Dictionary<string, int>();

        /// <summary>Bu sürümün tanımadığı alanlar (daha yeni sürümün kaydı) yeniden kaydedilirken korunur.</summary>
        [Newtonsoft.Json.JsonExtensionData] public IDictionary<string, Newtonsoft.Json.Linq.JToken> Unknown;

        public bool Initialized;
        public bool IntroSeen;
        public HashSet<string> Seen = new HashSet<string>();
        public HashSet<string> Pages = new HashSet<string>();
        public int PageDay;          // parıltıdan sayfa en son hangi gün çıktı (günde bir)
        public List<OpenRequest> Requests = new List<OpenRequest>();
        public int RequestDay;
        public Dictionary<string, int> Friendship = new Dictionary<string, int>();
        public List<DiaryEntry> Diary = new List<DiaryEntry>();
        public string LastArt;
        public int Reactions;
        public int SurpriseDay;
        public int RainDay;          // Pus'un bahçeye son yağmur yağdırdığı gün (bölüm 9'dan sonra)
        public HashSet<string> SurprisesTaken = new HashSet<string>();
        public VoyageState Voyage = new VoyageState();      // keşif teknesi + Merak Dolabı (eski kayıtta yoksa boş başlar)
    }

    /// <summary>Kodun bildiği sahneler: adadaki kişi ve yerler hikâyenin neresinde olduğumuza buradan bakar.</summary>
    public static class StoryScenes
    {
        public const string Board = "ch2_board", MaviCame = "ch2_open", HutFog = "ch2_fog";
        /// <summary>Koydaki sis kalktı: Pus "koyun" olarak adada.</summary>
        public const string Sheep = "ch3_sheep";
        public const string Tosbi = "ch4_open";
        /// <summary>Fener yandı, Pus kaçtı.</summary>
        public const string PusFled = "ch6_close";
        /// <summary>Saklambaç: Pus her gün başka bir yerde saklanır; şenlikte aramıza döner.</summary>
        public const string HideStart = "ch7_open", PusFound = "ch7_found", HideEnd = "ch7_close";
        /// <summary>Son: Pus adanın yağmur bulutu.</summary>
        public const string Rain = "ch8_close";
    }

    /// <summary>Pus adada nerede ve ne hâlde.</summary>
    public enum PusMood { Absent, Sheep, Hiding, Friend, Rain }

    /// <summary>
    /// Hangi sahne ne zaman oynar. Ana hikâye tek sıradır (<see cref="StoryScene.After"/>): önceki sahne yaşanmadan sonraki gelmez, böylece
    /// fener yandıktan sonra fenerin parçası aranmaz. Tetikler: ilk giriş, seviye, Güneş Taşı onarımı, olay sayacı ("ad" ya da "ad:kaç"),
    /// ya da yalnız öncül (<see cref="Chain"/>). Yan sahneler ana sahneden sonra gelir.
    /// </summary>
    public static class StoryDirector
    {
        public const string Intro = "intro", Level = "level", Spot = "spot", Event = "event", Chain = "next";
        /// <summary>Beceri yıldızı sayacı: "star_teamwork" → SkillState.StarsOf("teamwork").</summary>
        public const string StarPrefix = "star_";

        /// <summary>Olay sayaçları oyun kaydından; beceri yıldızları da sayaç gibi okunur.</summary>
        public static int Count(State.GameState s, string name) =>
            s == null || string.IsNullOrEmpty(name) ? 0 : name.StartsWith(StarPrefix, StringComparison.Ordinal) ? s.Skills.StarsOf(name.Substring(StarPrefix.Length)) : Math.Max(s.Counters.Total(name), Known(s, name) ? 1 : 0);

        /// <summary>Sayacı olmayan ama oyunun başka yerinden yaşandığı belli olan anlar: rehberi atlayan oyuncu ve eski kayıtlar hikâyede takılmaz.</summary>
        private static bool Known(State.GameState s, string name)
        {
            switch (name)
            {
                case "kiskac_met": case "coconut_delivered": return s.Counters.Total("mavi_arrived") > 0;   // Mavi, ceviz teslim edildikten sonra gelir
                case "board_guided": return s.SunStones != null && Island.SunStoneBook.PlacedTotal(s.SunStones) > 0;   // ilk taş panodan alınır
                case "hut_built": return s.Gather != null && s.Gather.HutBuilt;
                case "lighthouse_lit": return s.Events != null && s.Events.FinalCelebrated;
                default: return false;
            }
        }

        /// <summary>"ad:kaç" → (ad, kaç); sayı yoksa 1.</summary>
        public static (string name, int need) Parse(string arg)
        {
            var i = arg == null ? -1 : arg.LastIndexOf(':');
            return i > 0 && int.TryParse(arg.Substring(i + 1), out var n) ? (arg.Substring(0, i), n) : (arg ?? "", 1);
        }

        /// <summary>Sahnenin kendi koşulu sağlandı mı (izlenmiş olsun olmasın; öncül ve gün ayrıca).</summary>
        public static bool Due(StoryScene s, StoryState st, int level, ICollection<string> repairedSpots, Func<string, int> count)
        {
            switch (s.Trigger)
            {
                case Intro: case Chain: return true;
                case Level: return int.TryParse(s.Arg, out var lv) && level >= lv;
                case Spot: return repairedSpots != null && repairedSpots.Contains(s.Arg);
                case Event:
                    if (count == null) return false;
                    var (name, need) = Parse(s.Arg);
                    return count(name) >= need + (s.Fresh && st != null && st.Marks.TryGetValue(s.Id, out var m) ? m : 0);
                default: return false;
            }
        }

        /// <summary>
        /// İlk kurulum ve sürüm geçişi. Yeni oyuncu filmden başlar. Hikâyeden (ya da bu hikâye sürümünden) önce başlamış oyuncuya geçmiş
        /// sahneler yığılmaz: oyunda çoktan yaşanmış yere kadarki ana sahneler izlenmiş sayılır (Defter'de durur), en son olanı oynar.
        /// Feneri yakmış oyuncu da yeni hikâyenin dönüm noktasını kaçırmaz: <see cref="StoryScenes.PusFled"/> ve sonrası hep oynar.
        /// Eski hikâyeden gelen kayıtta true döner (ekran "hikâye yenilendi" der).
        /// </summary>
        public static bool Init(StoryState st, StoryBook book, bool existingPlayer, int level, ICollection<string> spots, Func<string, int> count, int day)
        {
            if (st.Initialized && st.Version >= book.Version)
            {
                // eski uygulamaya dönülüp gelindiyse o sürüm aynı kimlikleri kendi hikâyesiyle yazmış olabilir: öncülü yaşanmamış ana sahne yaşanmamıştır
                foreach (var s in book.Scenes)
                    if (!s.Side && !string.IsNullOrEmpty(s.After) && !st.Seen.Contains(s.After)) { st.Seen.Remove(s.Id); st.Marks.Remove(s.Id); }
                return false;
            }
            var renewed = st.Initialized;
            st.Initialized = true; st.Version = book.Version;
            if (renewed)
            {
                // eski hikâyenin kimlikleri yeni hikâyede başka sahne demek: filme dokunulmaz, gerisi oyundaki duruma göre yeniden kurulur.
                // Rehberin beklediği anlar (Mavi geldi) eski kayıtta yaşandıysa korunur.
                var keep = st.Seen.Where(id => id == Intro || id == StoryScenes.MaviCame || id == StoryScenes.HutFog).ToList();
                st.Seen.Clear(); foreach (var id in keep) st.Seen.Add(id);
                st.Marks.Clear();
            }
            else if (!existingPlayer) return false;
            st.IntroSeen = true;
            foreach (var s in book.Scenes.Where(s => s.Trigger == Intro)) st.Seen.Add(s.Id);
            var main = book.Scenes.Where(s => !s.Side && s.Trigger != Intro).ToList();
            // en ileri yaşanmış ana sahne: yalnız kendi koşulu olanlar sayılır ("next" kendiliğinden doğrudur, ilerleme göstermez).
            // Seviye tek başına bölüm atlatmaz: şenlik ve zirve sahnelerinin öncülü fenerdir.
            var last = main.FindLastIndex(s => (s.Trigger == Spot || s.Trigger == Event) && !s.Fresh && Due(s, st, level, spots, count));
            var first = main.FindIndex(s => s.Id == StoryScenes.PusFled);
            // sayaç ileri olsa da yeri hâlâ sisli olan sahnenin ötesi yaşanmış sayılmaz
            var foggy = main.FindIndex(s => s.Trigger == Spot && !Due(s, st, level, spots, count));
            if (foggy >= 0) last = Math.Min(last, main.FindLastIndex(foggy, foggy + 1, s => (s.Trigger == Spot || s.Trigger == Event) && !s.Fresh && Due(s, st, level, spots, count)));
            if (last < 0) last = main.FindLastIndex(s => s.Trigger == Level && string.IsNullOrEmpty(s.After) && Due(s, st, level, spots, count));
            if (first >= 0) last = Math.Min(last, first);
            for (var i = 0; i < last; i++) MarkSeen(st, book, main[i], count, 0);
            // yan sahneler: olmuş olanlar Defter'de durur, yığılmaz; öncülü yaşanmamış olan zamanı gelince oynar
            foreach (var s in book.Scenes.Where(s => s.Side))
                if ((string.IsNullOrEmpty(s.After) || st.Seen.Contains(s.After)) && Due(s, st, level, spots, count)) MarkSeen(st, book, s, count, 0);
            st.MainDay = 0; st.JobDay = 0;
            return renewed;
        }

        /// <summary>
        /// Şimdi oynaması gereken sahne (yoksa null). Önce ana hikâye, sonra yan sahneler, dosyadaki sırayla. "Ertesi gün" kuralı hikâyeyi
        /// soluklandırır; ama çocuk sıradaki yeri çoktan onardıysa (taş hikâyenin önüne geçtiyse) beklemez, sahneler sırayla yetişir.
        /// Yarım iş sahnesi günde en çok bir.
        /// </summary>
        public static StoryScene Next(StoryBook book, StoryState st, int level, ICollection<string> spots, Func<string, int> count, int day)
        {
            bool Ready(StoryScene s) => !st.Seen.Contains(s.Id) && !(s.Trigger == Intro && st.IntroSeen)
                && (string.IsNullOrEmpty(s.After) || st.Seen.Contains(s.After)) && (string.IsNullOrEmpty(s.Until) || !st.Seen.Contains(s.Until))
                && Due(s, st, level, spots, count);
            // sıradaki yer sahnesinden önce onarıldıysa o yeri tanıtan sahne artık doğru değil: oynamadan geçilir
            foreach (var s in book.Scenes)
                if (!s.Side && !string.IsNullOrEmpty(s.Before) && Ready(s) && spots != null && spots.Contains(s.Before)) st.Seen.Add(s.Id);
            var pusHere = PusHere(st);   // Pus kaçmış ya da henüz bulunmamışken onunla konuşulan yan sahne bekler
            var hurry = book.Scenes.Any(s => !s.Side && s.Trigger == Spot && !st.Seen.Contains(s.Id) && Due(s, st, level, spots, count));
            foreach (var s in book.Scenes)
                if (!s.Side && Ready(s) && (!s.NextDay || hurry || NewDay(day, st.MainDay))) return s;
            foreach (var s in book.Scenes)
                if (s.Side && Ready(s) && (string.IsNullOrEmpty(s.Job) || NewDay(day, st.JobDay)) && (pusHere || !s.Lines.Any(l => l.Who == "pus"))) return s;
            return null;
        }

        /// <summary>Sahne izlendi: günü, sahneyle gelen sayfa ve ardından "yeniden" yaşanması beklenen olayların sayımı yazılır.</summary>
        public static void MarkSeen(StoryState st, StoryBook book, StoryScene s, Func<string, int> count, int day)
        {
            if (s == null) return;
            st.Seen.Add(s.Id);
            if (s.Trigger == Intro) st.IntroSeen = true;
            else if (!s.Side) st.MainDay = day;
            if (!string.IsNullOrEmpty(s.Job)) st.JobDay = day;
            if (!string.IsNullOrEmpty(s.Page)) st.Pages.Add(s.Page);
            if (book == null || count == null) return;
            foreach (var n in book.Scenes) if (n.Fresh && n.After == s.Id && !st.Seen.Contains(n.Id)) st.Marks[n.Id] = count(Parse(n.Arg).name);
        }

        /// <summary>Yeni gün mü: saat birkaç gün geri alınınca aynı gün ikinci kez sayılmaz; bir haftadan uzun geri dönüş düzeltilmiş saattir.</summary>
        public static bool NewDay(int day, int last) => day > last || last - day > 7;

        private static bool PusHere(StoryState st)
        {
            var mood = Pus(st);
            return mood != PusMood.Absent && (mood != PusMood.Hiding || st.Seen.Contains(StoryScenes.PusFound));
        }

        /// <summary>Pus şimdi nerede: koydan çıkana dek yok, sonra "koyun", fener yanınca kaçar, saklambaçta her gün başka yerde, şenlikten sonra arkadaş, en son yağmur.</summary>
        public static PusMood Pus(StoryState st)
        {
            if (st == null || !st.Seen.Contains(StoryScenes.Sheep)) return PusMood.Absent;
            if (st.Seen.Contains(StoryScenes.Rain)) return PusMood.Rain;
            if (st.Seen.Contains(StoryScenes.HideEnd)) return PusMood.Friend;
            if (st.Seen.Contains(StoryScenes.HideStart)) return PusMood.Hiding;
            return st.Seen.Contains(StoryScenes.PusFled) ? PusMood.Absent : PusMood.Sheep;
        }

        /// <summary>Yaş grubuna göre metin: A ve K kısa sürümü, C esprili sürümü (yoksa varsayılan).</summary>
        public static string Text(StoryLine l, AgeBand band)
        {
            if ((band == AgeBand.A || band == AgeBand.K) && !string.IsNullOrWhiteSpace(l.Short)) return l.Short;
            if (band == AgeBand.C && !string.IsNullOrWhiteSpace(l.Teen)) return l.Teen;
            return l.Text;
        }

        /// <summary>K (≤5) için kendiliğinden ilerleme süresi (saniye); diğerleri dokunuşla ilerler.</summary>
        public static float AutoAdvance(AgeBand band) => band == AgeBand.K ? 4f : 0f;

        /// <summary>Sesi olmayan cümlede en kısa süre (kullanıcı, 26 Ekim 2026: "en az 3 saniye, konuşma gibi akıcı, çocuk takip edebilsin").</summary>
        public const float MinLineGap = 3f;

        /// <summary>
        /// Sesli cümle: ses bitince bu kadar nefes, sonra sıradaki cümle (kullanıcı, 2 Kasım 2026: "sohbetler arası çok boşluk kalıyor").
        /// Gerçek konuşmada sıra değişimi ~0,2–0,5 sn; konuşan değişince biraz daha uzun.
        /// </summary>
        public const float VoicedBreath = 0.45f, VoicedBreathTurn = 0.7f;

        /// <summary>Sesli cümle ekranda en az bu kadar kalır (çok kısa "Merhaba!" bile göz ucuyla okunabilsin).</summary>
        public const float VoicedMinLine = 1.4f;

        /// <summary>Sesli cümleden sonra sıradakine geçiş beklemesi: aynı konuşan sürdürüyorsa kısa nefes, konuşan değişiyorsa biraz uzun.</summary>
        public static float AfterVoice(bool speakerChanges) => speakerChanges ? VoicedBreathTurn : VoicedBreath;

        /// <summary>
        /// Sohbet kendiliğinden ilerler: cümle yazılıp sesi bittikten sonra okuma süresi kadar bekler (en az 3 sn, K'de 4 sn;
        /// uzun cümlede saniyede ~14 harf + 1,2 sn). Dokunuş daha erken geçirir ama cümlenin başından 3 sn dolmadan değil.
        /// </summary>
        public static float LineHold(AgeBand band, int chars) => Math.Max(band == AgeBand.K ? 4f : MinLineGap, 1.2f + chars / 14f);

        /// <summary>Defter → Hikâye: izlenmiş sahneler, sırayla.</summary>
        public static List<StoryScene> Replayable(StoryBook book, StoryState st) => book.Scenes.Where(s => st.Seen.Contains(s.Id)).ToList();
    }
}
