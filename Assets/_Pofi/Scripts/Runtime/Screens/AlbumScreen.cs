using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Meta;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Defter (M7, FR-META-1/2): koleksiyon (böcek, kabuk, ada sakini, balık), rozetler, Okti'nin günlüğü (H5) ve hikâye
    /// (izlenen sahneler + fener bekçisinin bulunan sayfaları, H3).
    /// </summary>
    public sealed class AlbumScreen : ScreenBase
    {
        private const int TabCollection = 0, TabBadges = 1, TabDiary = 2, TabStory = 3, TabHowTo = 4, TabCurio = 5;
        private static int _tab;

        /// <summary>Defter rozetler sekmesiyle açılsın (adadaki pet kartına dokununca, XP takibi M4).</summary>
        public static void ShowBadges() => _tab = TabBadges;
        /// <summary>Defter "Nasıl oynanır" sekmesiyle açılsın (K6 A).</summary>
        public static void ShowHowTo() => _tab = TabHowTo;
        private RectTransform _list;
        private readonly Button[] _tabs = new Button[6]; private float _pitch = 98f;
        private static readonly string[] Cats = { "bug", "shell", "resident", "fish" };

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            Page.Desk(Root); Header(T("album.title"));
            var names = new[] { "album.tab.collection", "album.tab.badges", "album.tab.diary", "album.tab.story", "album.tab.howto", "album.tab.curio" };
            _pitch = Mathf.Clamp((Ui.CanvasHeight(Root) - HeaderHeight - 60f) / _tabs.Length, 98f, 124f);      // parmak boyu: sayfanın altındaki boş yer sekmelere verilir
            for (var i = 0; i < _tabs.Length; i++)
            {
                var k = i;
                _tabs[i] = Ui.Button(Root, Th, T(names[i]), new Vector2(0f, 1f), new Vector2(300f, _pitch - 10f), () => { _tab = k; Fill(); }, false, default, 36, false);   // hepsi aynı gövde; seçili olanı Tab() boyar
                var rt = (RectTransform)_tabs[i].transform;
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(36f, -(HeaderHeight + 10f) - i * _pitch);
                if (Skin.Plain("tab_off") != null) Divider(rt, i);
            }
            _list = Ui.ScrollList(Leaf(), Vector2.zero, Vector2.one, 18f);
            NavBar(AppPage.Home);
            Fill();
        }

        /// <summary>Defterin sayfası: masanın üstünde duran büyük kâğıt; liste onun içinde kayar.</summary>
        private RectTransform Leaf()
        {
            var rt = Ui.Fill(Root, "Leaf"); rt.offsetMin = new Vector2(362f, 34f); rt.offsetMax = new Vector2(-40f, -(HeaderHeight + 12f)); Page.Sheet(rt);
            var inside = Ui.Fill(rt, "Inside"); var pad = Mathf.Max(30f, (Ui.CanvasWidth(Root) - 402f - 1360f) * 0.5f); inside.offsetMin = new Vector2(pad, 30f); inside.offsetMax = new Vector2(-pad, -30f); return inside;
        }

        private static readonly string[] TabIcons = { "shell_scallop", "ui_trophy", "ui_date", "ui_album", "ui_hand", "cu_compass" };

        /// <summary>Defter ayracı (26 Aralık 2026): deri parça, seçilince sayfayla aynı kâğıt; sağ ucu sayfanın altına girer. Solunda bölümün simgesi.</summary>
        private void Divider(RectTransform rt, int i)
        {
            rt.sizeDelta = new Vector2(344f, _pitch - 6f);
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) if (g.gameObject != rt.gameObject && g != _tabs[i].targetGraphic && !(g is Text)) g.gameObject.SetActive(false);
            var img = _tabs[i].targetGraphic as Image; if (img != null) { img.sprite = Skin.Plain("tab_off"); img.type = Image.Type.Simple; img.color = Color.white; }
            Ui.IconImage(rt, TabIcons[i], new Vector2(0f, 0.5f), 62f, new Vector2(58f, 1f));
            var t = rt.GetComponentInChildren<Text>(); var l = t.rectTransform; l.anchorMin = Vector2.zero; l.anchorMax = Vector2.one; l.offsetMin = new Vector2(100f, 4f); l.offsetMax = new Vector2(-26f, -2f);
            t.alignment = TextAnchor.MiddleLeft; t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 34;
        }

        private void Tab(Button b, bool on)
        {
            var skin = Skin.Plain(on ? "tab_on" : "tab_off");
            if (skin != null && b.targetGraphic is Image img) { img.sprite = skin; img.color = Color.white; b.GetComponentInChildren<Text>().color = on ? Page.Ink : Theme.Hex("#FFF0D0"); return; }
            b.targetGraphic.color = on ? Th.Primary : Th.Secondary;
            b.GetComponentInChildren<Text>().color = on ? Th.PrimaryText : Th.SecondaryText;
        }

        private void Fill()
        {
            for (var i = 0; i < _tabs.Length; i++) Tab(_tabs[i], _tab == i);
            Ui.Clear(_list);
            if (_tab == TabBadges) Badges();
            else if (_tab == TabDiary) DiaryPage();
            else if (_tab == TabStory) StoryPage();
            else if (_tab == TabHowTo) HowToPage();
            else if (_tab == TabCurio) CurioPage();
            else Collection();
        }

        private void Collection()
        {
            var need = App.Levels.UnlockLevel("collection_book");
            if (App.Level < need)
            {
                var row = Ui.Row(_list, "Locked", 200f);
                Page.Note(row, Page.Plain);
                Ui.Stretch(Ui.Label(row, T("album.locked", TurkishSuffix.Locative(need)), Th.Font(42), Th.SubtleText, new Vector2(0.5f, 0.5f), Vector2.zero).rectTransform);
                return;
            }
            foreach (var cat in Cats)
            {
                var all = App.Data.Collection.Where(e => e.Category == cat).ToList();
                var (found, total) = CollectionBook.Completion(App.Data.Collection, App.State.Collection, cat);
                Page.Head(_list, cat, T("album.cat." + cat) + "  " + T("album.count", found, total), Th);
                var row = Ui.Row(_list, cat + "_items", 242f);
                for (var i = 0; i < all.Count; i++)
                {
                    var e = all[i];
                    var have = App.State.Collection.Contains(e.Id);
                    var cell = Ui.Rect(row, e.Id, new Vector2(0.125f + i * 0.25f, 0.5f), new Vector2(236f, 236f));
                    Page.Case(cell, have);
                    var dot = Ui.Rect(cell, "Icon", new Vector2(0.5f, 0.60f), new Vector2(112f, 112f));
                    if (have) Ui.Panel(dot, new Color(RarityColor(e.Rarity).r, RarityColor(e.Rarity).g, RarityColor(e.Rarity).b, 0.32f), 56f).raycastTarget = false;      // nadirlik: arkadaki yumuşak leke
                    var pic = Ui.IconImage(dot, e.Id, new Vector2(0.5f, 0.5f), 132f, default, have ? (Color?)null : Page.Shade);   // bulunmayan: siluet
                    if (!have && pic == null) Ui.Label(dot, T("album.unknown"), Th.Font(60), Color.white, new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), FontStyle.Bold);
                    Ui.Label(cell, have ? e.Name : App.Level >= e.Level ? T("album.not_yet") : T("album.at_level", e.Level), Th.Font(27), have ? Page.Ink : Page.InkSoft, new Vector2(0.5f, 0.19f), new Vector2(220f, 70f), FontStyle.Bold);
                }
            }
        }

        // ------------------------------------------------------------------ H5 Okti'nin günlüğü
        /// <summary>Merak Dolabı: keşif teknesinin getirdikleri, yer yer raflarda. Bulunana dokununca bilgisi okunur; bulunmayan siluet.</summary>
        private void CurioPage()
        {
            var book = App.Data.Story; var found = App.State.Story.Voyage?.Found ?? new System.Collections.Generic.List<string>();
            foreach (var pl in book.Places)
            {
                var all = book.Curios.Where(c => c.Place == pl.Id).ToList();
                Page.Head(_list, pl.Id, pl.Name + "  " + T("album.count", all.Count(c => found.Contains(c.Id)), all.Count), Th);
                var row = Ui.Row(_list, pl.Id + "_items", 242f);
                for (var i = 0; i < all.Count; i++)
                {
                    var c = all[i]; var have = found.Contains(c.Id);
                    var cell = Ui.Rect(row, c.Id, new Vector2(0.125f + i * 0.25f, 0.5f), new Vector2(236f, 236f));
                    var bg = Page.Case(cell, have); bg.raycastTarget = have;
                    Ui.IconImage(cell, c.Id, new Vector2(0.5f, 0.6f), 140f, default, have ? (Color?)null : Page.Shade);
                    Ui.Label(cell, have ? c.Name : T("album.unknown"), Th.Font(27), have ? Page.Ink : Page.InkSoft, new Vector2(0.5f, 0.19f), new Vector2(222f, 62f), FontStyle.Bold);
                    if (!have) continue;
                    var b = cell.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => CurioCard(c));
                }
            }
        }

        private void CurioCard(Logic.Story.CurioDef c)
        {
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            RectTransform root = null; root = Modal(700f, out var box, true, () => { Audio.Voice.StopIf(c.Fact); if (root != null) Destroy(root.gameObject); }); ModalTitle(box, c.Name);
            var pic = Ui.IconImage(box, c.Id, new Vector2(0.5f, 0.56f), 270f); if (pic != null) pic.gameObject.AddComponent<SpinPop>().Pop = true;
            var fact = Ui.Label(box, c.Fact, Th.Font(40), Th.Text, new Vector2(0.5f, 0.2f), new Vector2(840f, 150f), FontStyle.Bold);
            VoiceButton.Attach(fact.rectTransform, new Vector2(30f, 0f)).SetText(c.Fact); Audio.Voice.Say(c.Fact);
        }

        private void DiaryPage()
        {
            Logic.Story.Diary.Record(App.State.Story, App.State.Counters, App.LocalNow);   // bugünün sayfası güncel
            var days = App.State.Story.Diary;
            PhotoRows();
            if (days.Count == 0) { Note(T("diary.empty", App.State.PetName)); return; }
            for (var i = days.Count - 1; i >= 0; i--)
            {
                var e = days[i]; if (e == null || e.Lines == null || e.Day <= 0 || e.Day > System.DateTime.MaxValue.Ticks / System.TimeSpan.TicksPerDay) continue;      // bozuk satır bütün günlüğü kapatmasın
                var date = new System.DateTime(e.Day * System.TimeSpan.TicksPerDay);
                var lines = e.Lines.FindAll(l => App.Loc.Has(l.Key)); if (lines.Count == 0) continue;      // kaldırılan bir oyunun eski satırı "[anahtar]" diye görünmesin
                var h = 96f + lines.Count * 66f;
                var row = Ui.Row(_list, "Day" + e.Day, h);
                Page.Note(row, Page.Plain);
                var head = Ui.Label(row, date.ToString("d MMMM", new System.Globalization.CultureInfo("tr-TR")), Th.Font(40), Theme.Hex("#8A5A22"), new Vector2(0.5f, 1f), new Vector2(1180f, 80f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0f, -44f));
                Span(head, 44f, 44f);
                for (var j = 0; j < lines.Count; j++)
                {
                    var l = lines[j];
                    var t = Ui.Label(row, "• " + T(l.Key, l.Args), Th.Font(38), Theme.Hex("#4A2C0A"), new Vector2(0.5f, 1f), new Vector2(1180f, 64f), FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0f, -110f - j * 66f));
                    Span(t, 44f, 44f); Ui.FitDown(t);      // kâğıt dar da olsa kartın içinde
                }
            }
        }

        private readonly System.Collections.Generic.List<Texture2D> _photos = new System.Collections.Generic.List<Texture2D>();
        private void ClearPhotos() { foreach (var t in _photos) if (t != null) Destroy(t); _photos.Clear(); }
        private void OnDestroy() => ClearPhotos();

        /// <summary>Anı resimleri: yer oyunlarının sonunda çekilenler (yalnız bu cihazda). Dokununca büyür.</summary>
        private void PhotoRows()
        {
            ClearPhotos(); var ids = Memories.Ids.Where(Memories.Has).ToList(); var head = Ui.Row(_list, "PhotoHead", 70f); Ui.Stretch(Ui.Label(head, ids.Count > 0 ? T("album.photos") : T("album.photos_hint"), Th.Font(ids.Count > 0 ? 42 : 34), Page.InkSoft, new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
            for (var i = 0; i < ids.Count; i += 3)
            {
                var row = Ui.Row(_list, "Photos" + i, 330f); for (var k = i; k < Mathf.Min(i + 3, ids.Count); k++)
                {
                    var id = ids[k]; var tex = Memories.Load(id); if (tex == null) continue; _photos.Add(tex); var f = Memories.Frame(row, tex, new Vector2(0.18f + 0.32f * (k - i), 0.54f), 340f, (k % 2 == 0 ? -1f : 1f) * 1.6f); f.sizeDelta += new Vector2(0f, 26f); Ui.Label(f, T("mg." + id + ".title"), Th.Font(27), Theme.Hex("#5B4636"), new Vector2(0.5f, 0.09f), new Vector2(340f, 44f), FontStyle.Bold).raycastTarget = false;
                    var bg = f.GetComponent<Image>(); bg.raycastTarget = true; var b = f.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => { Audio.Sfx.Play(Audio.SfxKind.Pop); Modal(760f, out var box); ModalTitle(box, T("mg." + id + ".title")); Memories.Frame(box, tex, new Vector2(0.5f, 0.47f), 860f, -1f); });
                }
            }
        }

        // ------------------------------------------------------------------ hikâye: bölümler, izlenen sahneler, bekçinin sayfaları
        private void StoryPage()
        {
            var book = App.Data.Story;
            var st = App.State.Story;
            var chapter = book.ChapterFor(st);
            foreach (var c in book.Chapters)
            {
                var open = c.Number <= chapter;
                Page.Head(_list, "Ch" + c.Number, open ? T(book.ChapterDone(st, c.Number) ? "story.chapter_done" : "story.chapter", c.Number, c.Title) : T("story.chapter_locked", c.Number, c.Hint), Th, open);
                if (!open) continue;
                if (!string.IsNullOrEmpty(c.Job)) Note(T(book.ChapterDone(st, c.Number) ? "story.job_done" : "story.job", c.Job));
                SceneRows(book.Scenes.Where(s => s.Chapter == c.Number && !s.Side));
            }
            // Yarım İşler: her adalının bitiremediği iş, evde yapılan maceraların becerisiyle ilerler (yalnız tanışılan adalılar)
            var jobs = book.Jobs.Where(j => { var first = book.Scenes.FirstOrDefault(s => s.Job == j.Skill); return first != null && (string.IsNullOrEmpty(first.After) || st.Seen.Contains(first.After)); }).ToList();
            if (jobs.Count > 0)
            {
                Page.Head(_list, "JobsHead", T("jobs.title"), Th); Note(T("jobs.hint"));
                foreach (var j in jobs)
                {
                    var step = Mathf.Min(book.JobStep(st, j.Skill), j.Steps.Count - 1);
                    var r = Ui.Row(_list, "Job_" + j.Skill, 130f); Page.Note(r, Page.Plain);
                    var pic = StoryPlayer.ResidentPortrait(j.Who); if (pic != null) { var im = Ui.Rect(r, "Pic", new Vector2(0.06f, 0.5f), new Vector2(112f, 112f)).gameObject.AddComponent<Image>(); im.sprite = pic; im.preserveAspect = true; im.raycastTarget = false; }
                    Span(Ui.Label(r, j.Title, Th.Font(36), Th.Text, new Vector2(0.44f, 0.72f), new Vector2(840f, 50f), FontStyle.Bold, TextAnchor.MiddleLeft), 156f, 290f);
                    Span(Ui.Label(r, j.Steps[step], Th.Font(32), Page.InkSoft, new Vector2(0.44f, 0.33f), new Vector2(840f, 72f), FontStyle.Normal, TextAnchor.MiddleLeft), 156f, 290f);
                    Ui.Label(r, T("jobs.step", Logic.Tasks.SkillCatalog.Label(j.Skill), step, j.Steps.Count - 1), Th.Font(28), Page.InkSoft, new Vector2(1f, 0.5f), new Vector2(250f, 100f), FontStyle.Bold).rectTransform.anchoredPosition = new Vector2(-150f, 0f);
                }
                SceneRows(book.Scenes.Where(s => !string.IsNullOrEmpty(s.Job)));
            }
            var side = book.Scenes.Where(s => s.Side && string.IsNullOrEmpty(s.Job) && st.Seen.Contains(s.Id)).ToList();
            if (side.Count > 0) { Page.Head(_list, "SideHead", T("story.side"), Th); SceneRows(side); }
            void SceneRows(IEnumerable<Logic.Story.StoryScene> scenes)
            {
                foreach (var sc in scenes)
                {
                    if (!st.Seen.Contains(sc.Id)) continue;
                    var r = Ui.Row(_list, sc.Id, 110f);
                    Page.Note(r, Page.Plain);
                    var sum = Ui.Label(r, Logic.Story.StoryHero.Text(sc.Summary, App.State.PetName), Th.Font(36), Th.Text, new Vector2(0.45f, 0.5f), new Vector2(1000f, 100f), FontStyle.Normal, TextAnchor.MiddleLeft);
                    var two = _list.rect.width > 400f && sum.preferredWidth > _list.rect.width - 300f;      // dar ekranda (iPad) iki satıra taşan özet kartın kenarına değmesin
                    if (two) { var le = r.GetComponent<LayoutElement>(); le.preferredHeight = le.minHeight = 144f; r.sizeDelta = new Vector2(r.sizeDelta.x, 144f); sum.rectTransform.sizeDelta = new Vector2(1000f, 124f); }
                    Span(sum, 44f, 250f);
                    var scene = sc;
                    Ui.Button(r, Th, T("story.replay"), new Vector2(0.9f, 0.5f), new Vector2(200f, 80f), () => Replay(scene), true, default, 32, false);
                }
            }
            if (st.IntroSeen && book.Scenes.Count > 0 && book.Scenes[0].Trigger == Logic.Story.StoryDirector.Intro)
            {
                var r = Ui.Row(_list, "intro", 110f);
                Page.Note(r, Page.Plain);
                Span(Ui.Label(r, T("story.intro"), Th.Font(36), Th.Text, new Vector2(0.45f, 0.5f), new Vector2(1000f, 100f), FontStyle.Normal, TextAnchor.MiddleLeft), 44f, 250f);
                var intro = book.Scenes[0];
                Ui.Button(r, Th, T("story.replay"), new Vector2(0.9f, 0.5f), new Vector2(200f, 80f), () => UI.FilmPlayer.Play(App.Overlay.transform, Th, intro, Th.Band, Logic.App.PetRoster.FirstName, T("story.skip"), T("story.go"), null), true, default, 32, false);   // giriş filmi (F)
            }
            var pages = Logic.Story.LorePages.Found(book, st);
            Page.Head(_list, "PagesHead", T("lore.title", pages.Count, book.Pages.Count), Th);
            if (pages.Count == 0) { Note(T("lore.none")); return; }
            foreach (var p in pages)
            {
                var r = Ui.Row(_list, p.Id, 150f);
                Page.Note(r, Page.Plain);
                Span(Ui.Label(r, p.Number + ".  " + p.Text, Th.Font(34), Theme.Hex("#4A2C0A"), new Vector2(0.5f, 0.5f), new Vector2(1220f, 140f), FontStyle.Italic, TextAnchor.MiddleLeft), 44f, 44f);
            }
        }

        /// <summary>Yazıyı satırın soluna ve sağdaki düğmenin önüne yaslar: dar ekranda (iPad) taşmaz, sığmazsa küçülür.</summary>
        private static void Span(Text label, float left, float right)
        {
            var rt = label.rectTransform; var y = rt.anchorMin.y; var h = rt.sizeDelta.y; var at = rt.anchoredPosition.y;      // alttaki satırlar yerinde kalsın (Günlük'te hepsi üst üste biniyordu)
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
            rt.offsetMin = new Vector2(left, at - h * 0.5f); rt.offsetMax = new Vector2(-right, at + h * 0.5f);
            label.resizeTextMaxSize = label.fontSize; label.resizeTextMinSize = 22; label.resizeTextForBestFit = true;
        }

        /// <summary>İzlenmiş sahneyi yeniden oku (yaş grubuna göre metin). Sahne sunumu (S1/S2) onaylanınca oyun içi sunumla değişir.</summary>
        private void Replay(Logic.Story.StoryScene scene)
        {
            var root = Modal(1100f, out var box);
            var band = Th.Band;
            var lines = scene.Lines.Select(l => (l.Who == "narrator" ? "" : Logic.Story.StoryHero.Text(App.Data.Story.NameOf(l.Who), App.State.PetName) + ": ") + Logic.Story.StoryHero.Text(Logic.Story.StoryDirector.Text(l, band), App.State.PetName));
            var t = Ui.Label(box, string.Join("\n\n", lines), Th.Font(38), Th.Text, new Vector2(0.5f, 0.56f), new Vector2(1000f, 560f), FontStyle.Normal, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Button(box, Th, T("common.ok"), new Vector2(0.5f, 0.1f), new Vector2(300f, 100f), () => Destroy(root.gameObject), true, default, 40, false);
        }

        // ------------------------------------------------------------------ K6 A: nasıl oynanır + ipuçlarını aç/kapat
        private void HowToPage()
        {
            var on = Hints.On(App.State);
            var top = Ui.Row(_list, "Hints", 150f);
            Page.Note(top, Page.Plain);
            var info = Ui.Label(top, T(on ? "howto.hints_on" : "howto.hints_off"), Th.Font(36), Th.Text, new Vector2(0.38f, 0.5f), new Vector2(860f, 130f), FontStyle.Bold, TextAnchor.MiddleLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap; Span(info, 44f, 400f);
            Ui.Button(top, Th, T(on ? "howto.turn_off" : "howto.turn_on"), new Vector2(1f, 0.5f), new Vector2(330f, 90f), () =>
            {
                if (Hints.On(App.State)) App.TurnHintsOff(); else App.TurnHintsOn();
                Fill();
            }, !on, new Vector2(-205f, 0f), 32, false);
            foreach (var c in Hints.Cards)
            {
                var r = Ui.Row(_list, "HowTo " + c.Id, 170f);
                Page.Note(r, Page.Plain);
                var icon = Ui.Icon(c.Icon);
                if (icon != null)
                {
                    var pic = Ui.Rect(r, "Pic", new Vector2(0f, 0.5f), new Vector2(120f, 120f), new Vector2(100f, 0f)).gameObject.AddComponent<Image>();
                    pic.sprite = icon; pic.preserveAspect = true; pic.raycastTarget = false;
                }
                Span(Ui.Label(r, T("howto." + c.Id + ".title"), Th.Font(40), Theme.Hex("#8A5A22"), new Vector2(0.55f, 0.74f), new Vector2(1080f, 60f), FontStyle.Bold, TextAnchor.MiddleLeft), 184f, 120f);
                var t = Ui.Label(r, T("howto." + c.Id + ".text"), Th.Font(34), Theme.Hex("#4A2C0A"), new Vector2(0.55f, 0.32f), new Vector2(1080f, 96f), FontStyle.Normal, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap; Span(t, 184f, 44f); Ui.FitDown(t);      // iPad'in dar kâğıdında simgenin üstüne binmesin (27 Aralık 2026)
                // kartın sesli okunuşu (yalnız kaydı varsa hoparlör görünür; başlık + metin tek kayıt)
                VoiceButton.Attach(r).SetText(T("howto." + c.Id + ".title") + ". " + T("howto." + c.Id + ".text"));
            }
        }

        private void Note(string text)
        {
            var row = Ui.Row(_list, "Note", 180f);
            Page.Note(row, Page.Plain);
            Ui.Stretch(Ui.Label(row, text, Th.Font(40), Th.SubtleText, new Vector2(0.5f, 0.5f), Vector2.zero).rectTransform);
        }

        private static Color RarityColor(int r) => r >= 3 ? Theme.Hex("#A77BFF") : r == 2 ? Theme.Hex("#3DC9FF") : Theme.Hex("#7BD66B");

        private void Badges()
        {
            foreach (var b in App.Data.Badges)
            {
                var have = App.State.Badges.Contains(b.Id);
                var row = Ui.Row(_list, b.Id, 150f);
                Page.Note(row, have ? Page.Plain : Page.Faded);
                var medal = Ui.Rect(row, "Medal", new Vector2(0.09f, 0.5f), new Vector2(100f, 100f));
                var disc = medal.gameObject.AddComponent<Image>(); disc.sprite = GoldKit.GoldDisc; disc.raycastTarget = false; disc.color = have ? Color.white : new Color(0.88f, 0.84f, 0.80f, 0.8f);
                Ui.IconImage(medal, have ? "ui_trophy" : "ui_star", new Vector2(0.5f, 0.5f), have ? 76f : 60f, default, have ? (Color?)null : Page.Shade);
                Ui.Label(row, b.Name, Th.Font(42), Page.Ink, new Vector2(0.48f, 0.62f), new Vector2(620f, 60f), FontStyle.Bold, TextAnchor.MiddleLeft);
                var prog = Mathf.Min(b.Target, App.State.Counters.Total(b.Counter));
                var bar = Ui.Bar(row, new Vector2(0.48f, 0.28f), new Vector2(620f, 20f), new Color(0.42f, 0.27f, 0.12f, 0.20f), Theme.Hex("#5DB04A"), 10f);
                Ui.SetBar(bar, (float)prog / b.Target);
                Ui.Label(row, T("album.badge_progress", prog, b.Target), Th.Font(36), Page.InkSoft, new Vector2(0.9f, 0.5f), new Vector2(180f, 60f), FontStyle.Bold);
            }
        }
    }
}
