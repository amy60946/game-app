using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Pofi.Logic.Story
{
    /// <summary>Filmin tek hareketi: kim (null = sahne), ne yapar, nasıl.</summary>
    public sealed class FilmStep
    {
        public string Who, Verb;
        public string[] Args = Array.Empty<string>();
        public string A(int i, string or = "") => i < Args.Length ? Args[i] : or;
        public float F(int i, float or = 0f) => i < Args.Length && float.TryParse(Args[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : or;
    }

    /// <summary>Sahnedeki oyuncu ya da eşya: yeri Okti'ye göre (ileri, kameraya doğru), metre.</summary>
    public sealed class FilmPart
    {
        public string Id, Kind;      // Kind null = adalı, dolu = eşya
        public float Along, Side, Up;
        public bool Hidden;
        /// <summary>Denizde ya da uzakta durur: sahnenin yeri seçilirken yeri aranmaz.</summary>
        public bool Far => Kind != null && (Kind == "boat" || Kind.StartsWith("skiff", System.StringComparison.Ordinal) || Kind == "tower" || Kind == "mark");
    }

    /// <summary>Bir hikâye sahnesinin sahnelenişi: yer, oyuncular, her cümlenin hareketleri.</summary>
    public sealed class FilmScript
    {
        public string Id, Place = "here", Back = "";
        public float OktiAlong, OktiSide;
        public bool OktiHidden;
        public readonly List<FilmPart> Cast = new List<FilmPart>();
        public readonly List<List<FilmStep>> Lines = new List<List<FilmStep>>();
    }

    /// <summary>
    /// Ana hikâyenin çizgi film gibi oynanışı (23 Aralık 2026, kullanıcı: bütün ana sahneler). Kaynak Resources/Data/film.txt;
    /// dilin tarifi docs/HIKAYE.md "Film". Cümleler burada YAZMAZ: metin story.json'dadır, sıra numarasıyla eşleşir.
    /// </summary>
    public sealed class FilmBook
    {
        public static readonly string[] Residents = { "kiskac", "mavi", "pus", "tosbi", "pitir", "hisir", "nur" };
        public static readonly string[] Moods = { "normal", "sevinc", "saskin", "uzgun", "korku", "kararli", "uykulu" };
        public static readonly string[] Props =
        {
            "pot", "sign", "coconut", "parcel", "stone", "plank", "crystal", "lid", "list", "log", "lantern", "boat", "skiff", "skiff2", "skiff3", "page", "letter", "mushroom", "rock", "bell", "bellpost", "leaf", "flower", "bucket", "smallcrystal", "butterfly", "mark", "tower", "bridge", "bridge1", "ceiling", "list8",
        };
        public static readonly string[] Places = { "here", "shop", "board", "hut", "home", "cove", "pier", "cave", "lighthouse", "mountain", "grove", "camp", "garden", "festival" };
        private static readonly Dictionary<string, int> Global = new Dictionary<string, int>
        {
            { "wait", 1 }, { "said", 0 }, { "until", 1 }, { "cam", 1 }, { "move", 2 }, { "fx", 1 }, { "sfx", 1 }, { "fog", 1 }, { "dusk", 1 }, { "quake", 1 },
        };
        private static readonly Dictionary<string, int> Acts = new Dictionary<string, int>
        {
            { "hop", 0 }, { "puff", 1 }, { "lean", 1 }, { "look", 1 }, { "go", 2 }, { "arc", 5 }, { "float", 1 }, { "shiver", 1 }, { "mood", 1 }, { "show", 0 }, { "hide", 0 },
            { "spin", 1 }, { "nod", 0 }, { "no", 0 }, { "clip", 1 }, { "react", 1 }, { "ride", 2 }, { "sail", 1 }, { "drop", 0 }, { "at", 2 }, { "snap", 1 }, { "crouch", 1 }, { "touch", 1 }, { "point", 1 },
        };
        public static readonly string[] Shots = { "wide", "two", "close", "over", "low", "high", "land", "at", "up", "sea", "top", "show", "vista" };
        public static readonly string[] Effects = { "puffs", "glow", "ring", "confetti", "rain", "dust", "leaves", "beams", "path", "stars", "petals" };
        public static readonly string[] Reacts = { "wave", "clap", "dance", "tickle", "ink_heart", "jump" };

        public readonly Dictionary<string, FilmScript> Scenes = new Dictionary<string, FilmScript>();

        public FilmScript For(string id) => id != null && Scenes.TryGetValue(id, out var s) ? s : null;

        public static FilmBook Parse(string text)
        {
            var book = new FilmBook(); FilmScript s = null; List<FilmStep> line = null;
            foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                var t = raw.Trim();
                if (t.Length == 0 || t.StartsWith("//")) continue;
                if (t[0] == '#') { s = new FilmScript { Id = t.Substring(1).Trim() }; book.Scenes[s.Id] = s; line = null; continue; }
                if (s == null) continue;
                if (t.StartsWith("yer:"))
                {
                    var p = Words(t.Substring(4)); if (p.Length > 0) s.Place = p[0];
                    foreach (var w in p.Skip(1)) if (w.StartsWith("back:")) s.Back = w.Substring(5);
                    continue;
                }
                if (t.StartsWith("oyuncu:"))
                {
                    foreach (var one in t.Substring(7).Split(';'))
                    {
                        var p = Words(one); if (p.Length == 0) continue;
                        var at = p[0].IndexOf('@'); var hidden = p.Contains("gizli"); p = p.Where(x => x != "gizli").ToArray();
                        var st = new FilmStep { Args = p };
                        if (p[0] == "okti") { s.OktiAlong = st.F(1); s.OktiSide = st.F(2); s.OktiHidden = hidden; continue; }
                        s.Cast.Add(new FilmPart { Id = at > 0 ? p[0].Substring(0, at) : p[0], Kind = at > 0 ? p[0].Substring(at + 1) : null, Along = st.F(1), Side = st.F(2), Up = st.F(3), Hidden = hidden });
                    }
                    continue;
                }
                var colon = t.IndexOf(':');
                if (colon > 0 && int.TryParse(t.Substring(0, colon), out _)) { line = new List<FilmStep>(); s.Lines.Add(line); t = t.Substring(colon + 1); }
                if (line == null) continue;
                foreach (var one in t.Split(';'))
                {
                    var p = Words(one); if (p.Length == 0) continue;
                    if (Global.ContainsKey(p[0])) line.Add(new FilmStep { Verb = p[0], Args = p.Skip(1).ToArray() });
                    else line.Add(new FilmStep { Who = p[0], Verb = p.Length > 1 ? p[1] : "", Args = p.Skip(2).ToArray() });
                }
            }
            return book;
        }

        private static string[] Words(string t) => t.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Cümlenin hareketleri en az bu kadar sürer (okuma süresi hariç).</summary>
        public static float Seconds(List<FilmStep> line) => line.Where(x => x.Verb == "wait").Sum(x => x.F(0));

        /// <summary>Yazım denetimi: bilinmeyen ad, eksik değer, cümle sayısı uyuşmazlığı, uzayan sahne.</summary>
        public List<string> Validate(StoryBook story)
        {
            var bad = new List<string>();
            foreach (var s in Scenes.Values)
            {
                var scene = story.Scene(s.Id);
                if (scene == null) { bad.Add(s.Id + ": böyle bir sahne yok"); continue; }
                if (s.Lines.Count != scene.Lines.Count) bad.Add($"{s.Id}: {scene.Lines.Count} cümle, {s.Lines.Count} hareket satırı");
                if (!Places.Contains(s.Place)) bad.Add($"{s.Id}: yer {s.Place}");
                if (s.Back != "" && s.Back != "sea" && !Places.Contains(s.Back)) bad.Add($"{s.Id}: arka {s.Back}");
                var ids = new HashSet<string>(s.Cast.Select(c => c.Id)) { "okti" };
                if (ids.Count != s.Cast.Count + 1) bad.Add(s.Id + ": aynı ad iki kez");
                foreach (var c in s.Cast) if (c.Kind == null ? !Residents.Contains(c.Id) : !Props.Contains(c.Kind)) bad.Add($"{s.Id}: oyuncu {c.Id}@{c.Kind}");
                foreach (var l in scene.Lines) if (l.Who != "narrator" && !ids.Contains(l.Who) && !(l.Who == "nur" && s.Cast.Any(c => c.Kind == "page"))) bad.Add($"{s.Id}: konuşan {l.Who} sahnede yok");
                for (var i = 0; i < s.Lines.Count; i++)
                {
                    var at = $"{s.Id} {i + 1}";
                    if (Seconds(s.Lines[i]) > 7f) bad.Add($"{at}: {Seconds(s.Lines[i])} sn bekleme");
                    if (i == 0 && s.Lines[i].All(x => x.Verb != "cam")) bad.Add(at + ": ilk planı yok");
                    foreach (var x in s.Lines[i]) Check(x, ids, at, bad);
                }
            }
            return bad;
        }

        private static void Check(FilmStep x, HashSet<string> ids, string at, List<string> bad)
        {
            var name = at + ": " + x.Who + " " + x.Verb + " " + string.Join(" ", x.Args);
            if (x.Who != null && !ids.Contains(x.Who)) { bad.Add(name + " (kim?)"); return; }
            if (!(x.Who == null ? Global : Acts).TryGetValue(x.Verb, out var need)) { bad.Add(name + " (ne?)"); return; }
            if (x.Args.Length < need) { bad.Add(name + " (eksik)"); return; }
            var a = x.A(0);
            var ok = true;
            switch (x.Verb)
            {
                case "cam": ok = Shots.Contains(a) && (a == "two" || a == "over" ? ids.Contains(x.A(1)) && ids.Contains(x.A(2)) : a == "show" ? Places.Contains(x.A(1)) : a != "close" && a != "low" && a != "up" && a != "top" || ids.Contains(x.A(1))); break;
                case "fx": ok = Effects.Contains(a) && (ids.Contains(x.A(1, "okti")) || a == "path" && x.A(1) == "sea"); break;
                case "mood": ok = Moods.Contains(a); break;
                case "react": ok = x.Who == "okti" && Reacts.Contains(a); break;
                case "clip": ok = x.Who == "okti"; break;
                case "ride": ok = ids.Contains(a); break;
                case "touch": ok = a == "off" || ids.Contains(a); break;
                case "point": ok = a == "off" || a == "back" || ids.Contains(a); break;
                case "look": ok = a == "cam" || a == "back" || a == "away" || ids.Contains(a) || float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out _); break;
                case "move": ok = a == "push" || a == "orbit" || a == "rise" || a == "slide" || a == "follow"; break;
                case "fog": ok = a == "on" || a == "lift" || a == "puff"; break;
                case "until": ok = x.F(0) > 0f && x.F(0) <= 1f; break;
                case "wait": case "puff": case "lean": case "go": case "float": case "dusk": case "quake": ok = float.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out _); break;
            }
            if (!ok) bad.Add(name);
        }
    }
}
