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
        private readonly Button[] _tabs = new Button[6];
        private static readonly string[] Cats = { "bug", "shell", "resident", "fish" };

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            Header(T("album.title"));
            var names = new[] { "album.tab.collection", "album.tab.badges", "album.tab.diary", "album.tab.story", "album.tab.howto", "album.tab.curio" };
            for (var i = 0; i < _tabs.Length; i++)
            {
                var k = i;
                _tabs[i] = Ui.Button(Root, Th, T(names[i]), new Vector2(0f, 1f), new Vector2(300f, 88f), () => { _tab = k; Fill(); }, false, default, 36, false);   // hepsi aynı gövde; seçili olanı Tab() boyar
                var rt = (RectTransform)_tabs[i].transform;
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(36f, -(HeaderHeight + 10f) - i * 98f);
            }
            _list = Ui.ScrollList(CenterColumn("List", 1300f, HeaderHeight, NavHeight, true), Vector2.zero, Vector2.one, 18f);
            NavBar(AppPage.Home);
            Fill();
        }

        private void Tab(Button b, bool on)
        {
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
                Ui.Panel(row, Th.Panel, Th.Radius);
                Ui.Stretch(Ui.Label(row, T("album.locked", need), Th.Font(42), Th.SubtleText, new Vector2(0.5f, 0.5f), Vector2.zero).rectTransform);
                return;
            }
            foreach (var cat in Cats)
            {
                var all = App.Data.Collection.Where(e => e.Category == cat).ToList();
                var (found, total) = CollectionBook.Completion(App.Data.Collection, App.State.Collection, cat);
                var head = Ui.Row(_list, cat, 80f);
                Ui.Stretch(Ui.Label(head, T("album.cat." + cat) + "  " + T("album.count", found, total), Th.Font(46), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
                var row = Ui.Row(_list, cat + "_items", 230f);
                for (var i = 0; i < all.Count; i++)
                {
                    var e = all[i];
                    var have = App.State.Collection.Contains(e.Id);
                    var cell = Ui.Rect(row, e.Id, new Vector2(0.125f + i * 0.25f, 0.5f), new Vector2(230f, 220f));
                    Ui.Panel(cell, have ? Th.Panel : new Color(1f, 1f, 1f, 0.45f), Th.Radius).raycastTarget = false;
                    var dot = Ui.Rect(cell, "Icon", new Vector2(0.5f, 0.62f), new Vector2(110f, 110f));
                    Ui.Panel(dot, have ? RarityColor(e.Rarity) : new Color(0f, 0f, 0f, 0.15f), 55f).raycastTarget = false;
                    var pic = Ui.IconImage(dot, e.Id, new Vector2(0.5f, 0.5f), 130f, default, have ? (Color?)null : new Color(0.1f, 0.12f, 0.2f, 0.45f));   // bulunmayan: siluet
                    if (!have && pic == null) Ui.Label(dot, T("album.unknown"), Th.Font(60), Color.white, new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), FontStyle.Bold);
                    Ui.Label(cell, have ? e.Name : "Sv " + e.Level, Th.Font(28), Th.Text, new Vector2(0.5f, 0.17f), new Vector2(220f, 70f), FontStyle.Bold);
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
                var head = Ui.Row(_list, pl.Id, 70f);
                Ui.Stretch(Ui.Label(head, pl.Name + "  " + T("album.count", all.Count(c => found.Contains(c.Id)), all.Count), Th.Font(42), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
                var row = Ui.Row(_list, pl.Id + "_items", 230f);
                for (var i = 0; i < all.Count; i++)
                {
                    var c = all[i]; var have = found.Contains(c.Id);
                    var cell = Ui.Rect(row, c.Id, new Vector2(0.125f + i * 0.25f, 0.5f), new Vector2(236f, 222f));
                    var bg = Ui.Panel(cell, have ? Th.Panel : new Color(1f, 1f, 1f, 0.45f), Th.Radius); bg.raycastTarget = have;
                    Ui.IconImage(cell, c.Id, new Vector2(0.5f, 0.6f), 140f, default, have ? (Color?)null : new Color(0.1f, 0.12f, 0.2f, 0.4f));
                    Ui.Label(cell, have ? c.Name : T("album.unknown"), Th.Font(28), Th.Text, new Vector2(0.5f, 0.15f), new Vector2(222f, 62f), FontStyle.Bold);
                    if (!have) continue;
                    var b = cell.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => CurioCard(c));
                }
            }
        }

        private void CurioCard(Logic.Story.CurioDef c)
        {
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            Modal(700f, out var box); ModalTitle(box, c.Name);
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
                var e = days[i];
                var date = new System.DateTime(e.Day * System.TimeSpan.TicksPerDay);
                var h = 96f + e.Lines.Count * 66f;
                var row = Ui.Row(_list, "Day" + e.Day, h);
                Ui.Panel(row, new Color(1f, 0.97f, 0.88f, 0.96f), Th.Radius);
                Ui.Label(row, date.ToString("d MMMM", new System.Globalization.CultureInfo("tr-TR")), Th.Font(40), Theme.Hex("#8A5A22"),
                    new Vector2(0.5f, 1f), new Vector2(1180f, 80f), FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform.anchoredPosition = new Vector2(0f, -44f);
                for (var j = 0; j < e.Lines.Count; j++)
                {
                    var l = e.Lines[j];
                    var t = Ui.Label(row, "• " + T(l.Key, l.Args), Th.Font(38), Theme.Hex("#4A2C0A"), new Vector2(0.5f, 1f), new Vector2(1180f, 64f), FontStyle.Normal, TextAnchor.MiddleLeft);
                    t.rectTransform.anchoredPosition = new Vector2(0f, -110f - j * 66f);
                }
            }
        }

        private readonly System.Collections.Generic.List<Texture2D> _photos = new System.Collections.Generic.List<Texture2D>();
        private void ClearPhotos() { foreach (var t in _photos) if (t != null) Destroy(t); _photos.Clear(); }
        private void OnDestroy() => ClearPhotos();

        /// <summary>Anı resimleri: yer oyunlarının sonunda çekilenler (yalnız bu cihazda). Dokununca büyür.</summary>
        private void PhotoRows()
        {
            ClearPhotos(); var ids = Memories.Ids.Where(Memories.Has).ToList(); var head = Ui.Row(_list, "PhotoHead", 70f); Ui.Stretch(Ui.Label(head, ids.Count > 0 ? T("album.photos") : T("album.photos_hint"), Th.Font(ids.Count > 0 ? 42 : 34), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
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
            var chapter = book.ChapterFor(App.Level);
            foreach (var c in book.Chapters)
            {
                var open = c.Number <= chapter;
                var row = Ui.Row(_list, "Ch" + c.Number, 90f);
                Ui.Stretch(Ui.Label(row, open ? T("story.chapter", c.Number, c.Title) : T("story.chapter_locked", c.Number, c.Level), Th.Font(42),
                    open ? Color.white : new Color(1f, 1f, 1f, 0.6f), new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
                if (!open) continue;
                foreach (var sc in book.Scenes)
                {
                    if (sc.Chapter != c.Number || !st.Seen.Contains(sc.Id)) continue;
                    var r = Ui.Row(_list, sc.Id, 110f);
                    Ui.Panel(r, Th.Panel, Th.Radius);
                    Ui.Label(r, sc.Summary, Th.Font(36), Th.Text, new Vector2(0.45f, 0.5f), new Vector2(1000f, 100f), FontStyle.Normal, TextAnchor.MiddleLeft);
                    var scene = sc;
                    Ui.Button(r, Th, T("story.replay"), new Vector2(0.9f, 0.5f), new Vector2(200f, 80f), () => Replay(scene), true, default, 32, false);
                }
            }
            if (st.IntroSeen && book.Scenes.Count > 0 && book.Scenes[0].Trigger == Logic.Story.StoryDirector.Intro)
            {
                var r = Ui.Row(_list, "intro", 110f);
                Ui.Panel(r, Th.Panel, Th.Radius);
                Ui.Label(r, T("story.intro"), Th.Font(36), Th.Text, new Vector2(0.45f, 0.5f), new Vector2(1000f, 100f), FontStyle.Normal, TextAnchor.MiddleLeft);
                var intro = book.Scenes[0];
                Ui.Button(r, Th, T("story.replay"), new Vector2(0.9f, 0.5f), new Vector2(200f, 80f), () => UI.FilmPlayer.Play(App.Overlay.transform, Th, intro, Th.Band, App.State.PetName, T("story.skip"), T("story.go"), null), true, default, 32, false);   // giriş filmi (F)
            }
            var pages = Logic.Story.LorePages.Found(book, st);
            var head = Ui.Row(_list, "PagesHead", 90f);
            Ui.Stretch(Ui.Label(head, T("lore.title", pages.Count, book.Pages.Count), Th.Font(42), Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold, TextAnchor.MiddleLeft).rectTransform);
            if (pages.Count == 0) { Note(T("lore.none")); return; }
            foreach (var p in pages)
            {
                var r = Ui.Row(_list, p.Id, 150f);
                Ui.Panel(r, new Color(1f, 0.95f, 0.82f, 0.97f), Th.Radius);
                Ui.Label(r, p.Number + ".  " + p.Text, Th.Font(34), Theme.Hex("#4A2C0A"), new Vector2(0.5f, 0.5f), new Vector2(1220f, 140f), FontStyle.Italic, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>İzlenmiş sahneyi yeniden oku (yaş grubuna göre metin). Sahne sunumu (S1/S2) onaylanınca oyun içi sunumla değişir.</summary>
        private void Replay(Logic.Story.StoryScene scene)
        {
            var root = Modal(1100f, out var box);
            var band = Th.Band;
            var lines = scene.Lines.Select(l => (l.Who == "narrator" ? "" : App.Data.Story.NameOf(l.Who).Replace("{pet}", App.State.PetName) + ": ") + Logic.Story.StoryDirector.Text(l, band));
            var t = Ui.Label(box, string.Join("\n\n", lines), Th.Font(38), Th.Text, new Vector2(0.5f, 0.56f), new Vector2(1000f, 560f), FontStyle.Normal, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Button(box, Th, T("common.ok"), new Vector2(0.5f, 0.1f), new Vector2(300f, 100f), () => Destroy(root.gameObject), true, default, 40, false);
        }

        // ------------------------------------------------------------------ K6 A: nasıl oynanır + ipuçlarını aç/kapat
        private void HowToPage()
        {
            var on = Hints.On(App.State);
            var top = Ui.Row(_list, "Hints", 150f);
            Ui.Panel(top, Th.Panel, Th.Radius);
            var info = Ui.Label(top, T(on ? "howto.hints_on" : "howto.hints_off"), Th.Font(36), Th.Text, new Vector2(0.38f, 0.5f), new Vector2(860f, 130f), FontStyle.Bold, TextAnchor.MiddleLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            Ui.Button(top, Th, T(on ? "howto.turn_off" : "howto.turn_on"), new Vector2(0.85f, 0.5f), new Vector2(330f, 90f), () =>
            {
                if (Hints.On(App.State)) App.TurnHintsOff(); else App.TurnHintsOn();
                Fill();
            }, !on, default, 32, false);
            foreach (var c in Hints.Cards)
            {
                var r = Ui.Row(_list, "HowTo " + c.Id, 170f);
                Ui.Panel(r, new Color(1f, 0.97f, 0.88f, 0.96f), Th.Radius);
                var icon = Ui.Icon(c.Icon);
                if (icon != null)
                {
                    var pic = Ui.Rect(r, "Pic", new Vector2(0.07f, 0.5f), new Vector2(120f, 120f)).gameObject.AddComponent<Image>();
                    pic.sprite = icon; pic.preserveAspect = true; pic.raycastTarget = false;
                }
                Ui.Label(r, T("howto." + c.Id + ".title"), Th.Font(40), Theme.Hex("#8A5A22"), new Vector2(0.55f, 0.74f), new Vector2(1080f, 60f), FontStyle.Bold, TextAnchor.MiddleLeft);
                var t = Ui.Label(r, T("howto." + c.Id + ".text"), Th.Font(34), Theme.Hex("#4A2C0A"), new Vector2(0.55f, 0.32f), new Vector2(1080f, 96f), FontStyle.Normal, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                // kartın sesli okunuşu (yalnız kaydı varsa hoparlör görünür; başlık + metin tek kayıt)
                VoiceButton.Attach(r).SetText(T("howto." + c.Id + ".title") + ". " + T("howto." + c.Id + ".text"));
            }
        }

        private void Note(string text)
        {
            var row = Ui.Row(_list, "Note", 180f);
            Ui.Panel(row, Th.Panel, Th.Radius);
            Ui.Stretch(Ui.Label(row, text, Th.Font(40), Th.SubtleText, new Vector2(0.5f, 0.5f), Vector2.zero).rectTransform);
        }

        private static Color RarityColor(int r) => r >= 3 ? Theme.Hex("#A77BFF") : r == 2 ? Theme.Hex("#3DC9FF") : Theme.Hex("#7BD66B");

        private void Badges()
        {
            foreach (var b in App.Data.Badges)
            {
                var have = App.State.Badges.Contains(b.Id);
                var row = Ui.Row(_list, b.Id, 150f);
                Ui.Panel(row, have ? Th.Panel : new Color(1f, 1f, 1f, 0.6f), Th.Radius);
                var medal = Ui.Rect(row, "Medal", new Vector2(0.09f, 0.5f), new Vector2(100f, 100f));
                Ui.Panel(medal, have ? Theme.Hex("#FFC400") : new Color(0f, 0f, 0f, 0.12f), 50f).raycastTarget = false;
                Ui.Label(row, b.Name, Th.Font(42), Th.Text, new Vector2(0.48f, 0.62f), new Vector2(620f, 60f), FontStyle.Bold, TextAnchor.MiddleLeft);
                var prog = Mathf.Min(b.Target, App.State.Counters.Total(b.Counter));
                var bar = Ui.Bar(row, new Vector2(0.48f, 0.28f), new Vector2(620f, 20f), new Color(0f, 0f, 0f, 0.08f), Th.Primary, 10f);
                Ui.SetBar(bar, (float)prog / b.Target);
                Ui.Label(row, T("album.badge_progress", prog, b.Target), Th.Font(36), Th.SubtleText, new Vector2(0.9f, 0.5f), new Vector2(180f, 60f), FontStyle.Bold);
            }
        }
    }
}
