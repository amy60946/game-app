using System.Collections;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Progression;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Arkadaş seçme ekranı (24 Aralık 2026, kullanıcı: "oyun giriş ekranında ilgili tasarım diliyle karakter seçim ekranı").
    /// Solda canlı koyda (<see cref="World.CoveSet"/>) seçilen arkadaş: kendiliğinden selam verir, dokununca ya da "Numaranı göster"
    /// ile kendi dansını yapar, parmakla çevrilir. Altında beşinin de yuvarlak portresi: hepsi birden görünür, tek dokunuşla değişir.
    /// Sağda Okti'nin masasındaki kâğıt (<see cref="Page"/>): adı ahşap levhada, türü ve kendi ağzından tek cümle. Tek yeşil düğme;
    /// "emin misin" sorusu yok, çünkü adaya gelmiş arkadaşlar arasında avatar menüsünden her zaman geçilir (<see cref="AppPage.Friend"/>).
    /// İlk seçim beşi arasından serbesttir; ötekiler onaylanan maceralarla gelir (<see cref="FriendArrivals"/>, 24 Aralık 2026): gelmemiş olanın
    /// portresi soluktur, karaktere yine bakılır, düğmenin yerinde kaç macera kaldığı yazar.
    /// Çocuk ad yazmaz: ad karakterin kendi adıdır. İlk açılışta önce giriş filmi (F) oynar.
    /// </summary>
    public sealed class PetSelectScreen : ScreenBase
    {
        private const float PetX = 0.34f, CardX = 0.765f, Face = 168f;

        private PetPicker _picker;
        private RectTransform _card, _plaque, _row;
        private Text _name, _species, _line;
        private RectTransform[] _faces;
        private CanvasGroup[] _rings;
        private bool _going, _said, _change;
        private VoiceButton _voice;
        private GameObject _pick; private RectTransform _left; private Text _leftText;   // gelmemiş arkadaşta düğmenin yerine "N macera sonra geliyor"
        private float _t = 9f;

        protected override void Build()
        {
            _change = App.State != null && !string.IsNullOrEmpty(App.State.PetId);   // adadan gelindi: arkadaşını değiştiriyor
            _picker = new PetPicker(PetRoster.PickList(App.Data).Select(p => p.Id).ToList());
            if (_change) _picker.JumpTo(App.State.PetId);
            App.Stage.AllowDrag = true;
            App.Stage.SetScene(World.CoveSet.Build, World.Nature.Begin);   // canlı koy (23 Aralık 2026; giriş ekranıyla aynı yer)
            var fit = Ui.FitScale(1920f, Root.rect.width > 1f ? Root.rect.width : 1920f);
            PetCamera(PetX, Mathf.Lerp(0.36f, 0.27f, fit), Mathf.Lerp(0.68f, 0.83f, fit));             // karakter solda kumda, altında portreler, sağında kâğıt
            App.Stage.Swiped = dir => { if (_going) return; if (dir < 0) _picker.Next(); else _picker.Prev(); Show(true); };
            App.Stage.Tapped = pos => { if (!_going && App.Stage.PetHit(pos)) App.Stage.Dance(); };

            // 1920 birim genişliğe göre kurulur: 4:3 iPad'de hep birlikte küçülür, geniş telefonda aynı boyda kalır
            var page = Ui.FitLayer(Root, "Selection", 1920f);
            Candy.Ribbon(page, T("pet.pick_title"), new Vector2(CardX, 1f), new Vector2(Ui.CanvasWidth(Root) >= 1800f ? 0f : -24f, -84f), 130f, 54);   // kâğıdın üstünde: ortadayken arkadaşın yüzünü kapatıyordu (26 Aralık 2026)
            StarSparkles.Around(Root, new Vector2(PetX, 0.56f), new Vector2(0.15f, 0.24f), 7, 3, 0f);

            BuildCard(page);
            BuildFaces(page);
            var pill = (RectTransform)Candy.Pill(page, Candy.Green, T(_change ? "pet.pick_change" : "pet.pick_button"), new Vector2(CardX, 0.15f), new Vector2(600f, 140f), Vector2.zero, Pick, null, 54).transform;
            pill.gameObject.AddComponent<Hover>(); _pick = pill.gameObject;
            BuildLeft(page);
            if (_change) CloseRect = (RectTransform)CloseButton(Root, () => { if (!_going) App.Open(AppPage.Map); }).transform;
            if (_change) MusicButton.SetVisible(false); else MusicButton.Place(MusicButton.Corner);   // başlığın sağı: çarpı varken ona yer kalmaz (müzik avatar menüsünde de var)

            Show(false);
            if (!_change && FirstDay.Current(App.State, App.LocalNow, App.UtcNow) == FirstDayStep.Story) IntroFilm();
        }

        /// <summary>Kâğıt: adı levhada, türü, tanıtım cümlesi, "Numaranı göster".</summary>
        private void BuildCard(RectTransform page)
        {
            _card = Ui.Rect(page, "Info", new Vector2(CardX, 0.52f), new Vector2(720f, 470f));
            Page.Sheet(_card);
            _card.gameObject.AddComponent<ClickSink>();   // karta dokunuş karakteri çevirmez
            _plaque = Ui.Rect(_card, "Plaque", new Vector2(0.5f, 1f), new Vector2(360f, 104f), new Vector2(0f, -8f));
            Page.Plaque(_plaque);
            _name = Ui.Label(_plaque, "", Th.Font(58), Page.Cream, new Vector2(0.5f, 0.53f), new Vector2(560f, 90f), FontStyle.Bold); _name.raycastTarget = false;
            _species = Ui.Label(_card, "", 32, Page.InkSoft, new Vector2(0.5f, 0.785f), new Vector2(560f, 46f), FontStyle.Bold);
            _line = Ui.Label(_card, "", 38, Page.Ink, new Vector2(0.5f, 0.525f), new Vector2(490f, 158f), FontStyle.Bold);
            _line.resizeTextForBestFit = true; _line.resizeTextMinSize = 26; _line.resizeTextMaxSize = 38; _line.verticalOverflow = VerticalWrapMode.Truncate; _line.lineSpacing = 0.94f;
            _voice = VoiceButton.Attach(_card, new Vector2(-62f, -223f));   // kaydı varsa hoparlör görünür; yazının dışında, kâğıdın sağında
            Candy.Pill(_card, Candy.Orange, T("pet.pick_show"), new Vector2(0.5f, 0.17f), new Vector2(430f, 92f), Vector2.zero, () => { if (!_going) App.Stage.Dance(); }, null, 38);
        }

        /// <summary>Beş portre karakterin altında yan yana; seçili olan büyür, altın halkası yanar.</summary>
        private void BuildFaces(RectTransform page)
        {
            var n = _picker.Count; var step = Mathf.Min(Face + 18f, 960f / n); var size = step - 18f;
            _row = Ui.Rect(page, "Faces", new Vector2(PetX, 0.135f), new Vector2(step * n, size));
            var pets = PetRoster.PickList(App.Data); _faces = new RectTransform[n]; _rings = new CanvasGroup[n];
            for (var i = 0; i < n; i++)
            {
                var def = pets[i]; var id = def.Id;
                var rt = _faces[i] = Ui.Rect(_row, "Pick " + id, new Vector2(0.5f, 0.5f), new Vector2(size, size), new Vector2((i - (n - 1) / 2f) * step, 0f));
                var glow = Ui.Rect(rt, "Glow", new Vector2(0.5f, 0.5f), new Vector2(size * 1.16f, size * 1.16f));
                var gi = glow.gameObject.AddComponent<Image>(); gi.sprite = GoldKit.Disc(Color.white, Theme.Hex("#FFE07A")); gi.raycastTarget = false;
                _rings[i] = glow.gameObject.AddComponent<CanvasGroup>();
                var tone = Theme.Hex(def.MainColor);
                var inner = GoldKit.RimDisc(rt, Color.Lerp(tone, Color.white, 0.72f), Color.Lerp(tone, Color.white, 0.38f), 8f);
                var sp = Ui.Portrait(id);
                if (sp != null)
                {
                    inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                    var pic = Ui.Rect(inner, "Pic", new Vector2(0.5f, 0.5f), new Vector2(size * 0.96f, size * 0.96f), new Vector2(0f, -size * 0.02f)).gameObject.AddComponent<Image>();
                    pic.sprite = sp; pic.preserveAspect = true; pic.raycastTarget = false;
                    if (!FriendArrivals.IsOpen(App.State, id)) pic.color = new Color(0.62f, 0.66f, 0.74f, 0.55f);   // daha gelmedi: soluk
                }
                var hit = Ui.Rect(rt, "Hit", new Vector2(0.5f, 0.5f), new Vector2(step, step)).gameObject.AddComponent<Image>(); hit.color = Color.clear;
                var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = hit; btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { if (_going) return; if (_picker.Current == id) { App.Stage.Dance(); return; } _picker.JumpTo(id); Show(true); });
            }
        }

        /// <summary>İlk açılış (Ö5 + F): giriş filmi. Bir kez gösterilir; Defter → Hikâye'den yeniden izlenir.</summary>
        private void IntroFilm()
        {
            var book = App.Data.Story;
            var intro = book != null ? book.Scenes.FirstOrDefault(s => s.Trigger == Logic.Story.StoryDirector.Intro) : null;
            UI.FilmPlayer.Play(App.Overlay.transform, Th, intro, Th.Band, PetRoster.FirstName, T("story.skip"), T("story.go"), () =>
            {
                Onboarding.Done(App.State, Onboarding.Story);
                App.State.Story.IntroSeen = true; App.State.Story.Seen.Add(Logic.Story.StoryDirector.Intro);   // adada yeniden oynamasın
                App.Save();
                if (this != null && isActiveAndEnabled && _line != null) Audio.Voice.Say(_line.text, true);   // film bitti: karşıdaki arkadaş kendini tanıtır
            });
        }

        private void Show(bool greet)
        {
            var def = App.Data.Pet(_picker.Current);
            App.Stage.ShowPet(def, _change ? App.Growth : GrowthStage.Yavru);   // herkes çocuk boyunda başlar (Sv 5 ve Sv 10'da büyür)
            _t = 0f;
            if (greet) { Audio.Sfx.Play(Audio.SfxKind.Pop); World.RealAssets.Play(App.Stage.Pet, "wave"); }
            _name.text = def.Name;
            _plaque.sizeDelta = new Vector2(Mathf.Clamp(_name.preferredWidth + 150f, 300f, 600f), 104f);
            _species.text = def.Species;
            _line.text = def.Feature;
            _voice?.SetText(_line.text);
            if (_said || greet) Audio.Voice.Say(_line.text, true);   // seçince kendini tanıtır; ilk açılışta film sürerken konuşmaz
            _said = true;
            var open = FriendArrivals.IsOpen(App.State, def.Id);
            _pick.SetActive(open); _left.gameObject.SetActive(!open);
            if (!open) _leftText.text = T("friend.left", FriendArrivals.Left(App.State, App.Data, def.Id));
        }

        /// <summary>Gelmemiş arkadaş: düğmenin yerinde sakin bir kâğıt; düğme gibi durmaz, basılmaz.</summary>
        private void BuildLeft(RectTransform page)
        {
            _left = Ui.Rect(page, "Left", new Vector2(CardX, 0.15f), new Vector2(620f, 112f));
            Page.Note(_left, Page.Plain);
            _leftText = Ui.Label(_left, "", 40, Page.Ink, new Vector2(0.5f, 0.5f), new Vector2(560f, 70f), FontStyle.Bold); _leftText.raycastTarget = false;
        }

        private void Update()
        {
            if (_faces == null) return;
            var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); _t += dt;
            var k = Theme.ReduceMotion ? 1f : 1f - Mathf.Exp(-14f * dt);
            for (var i = 0; i < _faces.Length; i++)
            {
                var on = i == _picker.Index;
                _faces[i].localScale = Vector3.Lerp(_faces[i].localScale, Vector3.one * (on ? 1.12f : 0.92f), k);
                _rings[i].alpha = Mathf.Lerp(_rings[i].alpha, on ? 1f : 0f, k);
            }
            // kâğıt değişince hafifçe yerleşir
            var u = Theme.ReduceMotion ? 1f : Mathf.Clamp01(_t / 0.35f); u = 1f - (1f - u) * (1f - u);
            _card.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, u);
            _card.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-1.6f, 0f, u));
        }

        /// <summary>İlk girişte bildirim izni burada sorulur (kullanıcı kararı 26 Aralık 2026): film bitti, adanın rehberi daha başlamadı.</summary>
        private IEnumerator AskThenGo()
        {
            yield return new WaitForSecondsRealtime(0.9f);
            ChildPushAsk(() => { if (this != null && isActiveAndEnabled) StartCoroutine(GoAfter(0f)); });
        }

        /// <summary>Seçim tamam: ad karakterin kendi adı, hoş geldin hediyesi bir kez; kısa sevinçten sonra ada.</summary>
        private void Pick()
        {
            if (_going || !FriendArrivals.IsOpen(App.State, _picker.Current)) return;
            _going = true;
            var id = _picker.Current;
            if (!_change || id != App.State.PetId) { PetChange.Choose(App.State, id, App.Data, App.Starter); FriendArrivals.Sync(App.State, App.Data); App.Save(); }
            App.Stage.Swiped = null;
            App.Stage.Tapped = null;
            App.Stage.AllowDrag = false;
            App.Stage.Hop();
            StartCoroutine(!_change && App.PushOfferDue ? AskThenGo() : GoAfter(0.9f));
        }

        private IEnumerator GoAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            App.EnterIsland();
        }

        private void OnDisable()
        {
            if (App != null && App.Stage != null) { App.Stage.Tapped = null; App.Stage.Swiped = null; }
            UI.FilmPlayer.Stop();
        }
    }
}
