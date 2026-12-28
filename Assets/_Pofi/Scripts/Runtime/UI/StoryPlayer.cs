using System.Collections.Generic;
using Pofi.Logic.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Hikâye sahnesi sunumu (Ö4/H1, 23 Ekim 2026; görünüş seçimi v4 taslaklarında S1/S2):
    /// <see cref="Mode.Cinema"/> = üst/alt bant, alt boyda krem kutu, ad etiketi (S1); <see cref="Mode.Island"/> = ada hafif kısılır,
    /// konuşan alttan yükselir, yanında balon, son satırda tek büyük düğme (S2). Her yere dokununca: yazı tamamlanır / sıradaki satır.
    /// "Atla" sahneyi geçer. 5 yaş ve altında satırlar kendiliğinden ilerler. Metin yaş grubuna göre (StoryDirector.Text).
    /// </summary>
    public sealed class StoryPlayer : MonoBehaviour
    {
        /// <summary>Film: konuşanlar sahnede oynar, kutu ve portre yoktur; yazı alt banttadır, son cümlede düğme beklenmez.</summary>
        public enum Mode { Cinema, Island, Film }
        /// <summary>Film: yeni cümle başladı (sıra numarası); sahnenin oyunu buna göre akar.</summary>
        public static System.Action<int> LineStarted;
        /// <summary>Film: sahnedeki hareket sürerken true döner, sıradaki cümle bekler.</summary>
        public static System.Func<bool> Hold;
        /// <summary>Cümle yazıldı ve okuması bitti.</summary>
        public static bool LineSaid => _current == null || (!_current._typing && !Audio.Voice.IsSpeaking(_current._full));
        public static bool Playing { get; private set; }
        /// <summary>Cümlenin ne kadarı söylendi (0..1): kaydı varsa sese, yoksa yazıya göre.</summary>
        public static float Progress => _current == null ? 1f : Audio.Voice.IsSpeaking(_current._full) ? Audio.Voice.PlayedPartOf(_current._full) : _current._typing && !_current._spoke ? Mathf.Clamp01(_current._shown / Mathf.Max(1f, _current._full.Length)) : 1f;
        /// <summary>Film: altyazı bandının üst kenarı, ekranın ortasından aşağı (yarım yüksekliğe oran). iPad'de iki satırlık cümlede bant yükselir.</summary>
        public static float Band
        {
            get
            {
                var p = _current; if (p == null || p._mode != Mode.Film || p._barBottom == null || p._box == null || Screen.height < 2) return Logic.Story.FilmFrame.Bottom;
                var canvas = p._barBottom.GetComponentInParent<Canvas>(); var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                var edge = RectTransformUtility.WorldToScreenPoint(cam, p._barBottom.position + p._barBottom.up * (FilmBar(p._box.sizeDelta.y) * p._barBottom.lossyScale.y));
                return Mathf.Clamp(1f - 2f * edge.y / Screen.height, 0.45f, Logic.Story.FilmFrame.Bottom);
            }
        }
        private static float FilmBar(float box) => Mathf.Max(144f, box + 8f);
        /// <summary>Şu an cümlesi okunan (yazılan) kişi; sustuysa null.</summary>
        public static string Talker => _current != null && !LineSaid ? _current._lastWho : null;
        /// <summary>Konuşan değişince (K: adadaki 3B adalı kendisi tepki verir).</summary>
        public static event System.Action<string> Speaker;
        private static StoryPlayer _current;

        /// <summary>Oynayan sahneyi bitir (ada ekranı kapanırken: sahne başka pencerenin üstünde kalmasın).</summary>
        public static void Stop() { if (_current != null) Destroy(_current.gameObject); }

        private StoryScene _scene;
        private StoryBook _book;
        private Mode _mode;
        private Logic.Profile.AgeBand _band;
        private string _petName, _petId;
        private System.Action _done;
        private int _i = -1;
        private string _full = "";
        private float _shown, _auto, _wait, _lineT;
        private bool _queued, _spoke;   // erken dokunuş: cümlenin 3. saniyesinde geçer (sohbet hızı, 26 Ekim 2026)
        private bool _typing;
        private Theme _th;
        private RectTransform _root, _barTop, _barBottom, _box, _bubble, _portrait, _name;
        private Text _text, _nameText;
        private Image _portraitImg;
        private LivePortrait _live;              // 3B canlı portre (yoksa _portraitImg)
        private RectTransform _leaves;
        private Button _go;
        private VoiceButton _voice;
        private float _bars, _rise;
        private string _lastWho, _goText, _skipText;

        private static readonly Dictionary<string, string> PortraitIcons = new Dictionary<string, string>
        {
            { "kiskac", "res_crab" }, { "mavi", "res_seagull" }, { "tosbi", "res_turtle" }, { "pitir", "decor_palm" }, { "hisir", "decor_palm" },
        };

        /// <summary>
        /// Adalının konuşma portresi (24 Ekim 2026): oyundaki 3B modelden çizilmiş Resources/Portraits/res_&lt;kim&gt;
        /// (art/scripts/resident_portraits.py: Kıskaç, Mavi, Pus); yoksa eski simge. Anlatıcı ve Okti için null.
        /// </summary>
        public static Sprite ResidentPortrait(string who)
        {
            if (string.IsNullOrEmpty(who) || who == "narrator" || who == "okti") return null;
            var pic = Ui.Portrait("res_" + who);
            if (pic != null) return pic;
            return PortraitIcons.TryGetValue(who, out var icon) ? Ui.Icon(icon) : null;
        }

        public static void Play(Transform overlay, Theme th, StoryBook book, StoryScene scene, Mode mode, Logic.Profile.AgeBand band,
            string petName, string petId, string goText, string skipText, System.Action done)
        {
            if (scene == null || scene.Lines.Count == 0) { done?.Invoke(); return; }
            var root = Ui.Fill(overlay, "Story");
            var p = root.gameObject.AddComponent<StoryPlayer>();
            p._th = th; p._book = book; p._scene = scene; p._mode = mode; p._band = band;
            p._petName = petName; p._petId = petId; p._done = done; p._root = root; p._goText = goText; p._skipText = skipText;
            p.Build();
            Playing = true; _current = p; Audio.Music.Scene(true);
            p.Next();
        }

        private void Build()
        {
            // her yere dokun: ilerle (aynı zamanda adaya dokunuşu keser)
            var hit = _root.gameObject.AddComponent<Image>();
            hit.color = _mode == Mode.Island ? new Color(0.02f, 0.06f, 0.16f, 0.22f) : new Color(0f, 0f, 0f, 0.12f);
            var tap = _root.gameObject.AddComponent<Button>(); tap.transition = Selectable.Transition.None; tap.targetGraphic = hit;
            tap.onClick.AddListener(Tap);
            // konuşma kutusu ekranın ALT kenarında (kullanıcı, 24 Ekim 2026: "baloncuklar ekranın ortasında çıkıyor, alt kenara al");
            // konuşan karakter kutunun yanında, alt köşede ayakta: adalılar solda, Okti sağda. Ada ortası açık kalır.
            if (_mode == Mode.Cinema || _mode == Mode.Film) { _barTop = Bar(true); _barBottom = Bar(false); }
            _box = Ui.Rect(_root, "Box", new Vector2(0.5f, 0f), new Vector2(1300f, 200f), new Vector2(0f, BoxBottom + 100f));
            var paper = _box.gameObject.AddComponent<Image>(); InfoBar.Paper(paper); paper.raycastTarget = false; paper.enabled = _mode != Mode.Film;
            var psh = _box.gameObject.AddComponent<Shadow>(); psh.effectColor = new Color(0.1f, 0.07f, 0.02f, 0.3f); psh.effectDistance = new Vector2(0f, -8f);
            _text = Ui.Label(_box, "", _th.Font(_mode == Mode.Cinema ? 46 : 44), InfoBar.Ink, new Vector2(0.5f, 0.45f), new Vector2(1200f, 160f), FontStyle.Bold, TextAnchor.MiddleLeft);
            _bubble = _box;
            if (_mode == Mode.Film) { _text.color = Color.white; psh.enabled = false; hit.color = new Color(0f, 0f, 0f, 0f); }
            if (_mode == Mode.Island)
            {
                _go = Ui.Button(_root, _th, _goText, new Vector2(0.5f, 0f), new Vector2(340f, 112f), Finish, true, new Vector2(0f, 300f), 52, false);
                _go.gameObject.SetActive(false);
            }
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _voice = VoiceButton.Attach(_box); _voice.Line = true;   // sesli okuma hoparlörü kutunun köşesinde
            _portrait = Ui.Rect(_root, "Portrait", new Vector2(0f, 0f), new Vector2(PortraitSize, PortraitSize));
            _portrait.pivot = new Vector2(0.5f, 0f);
            var pic = Ui.Rect(_portrait, "Pic", new Vector2(0.5f, 0f), new Vector2(PortraitSize * 0.8f, PortraitSize * 0.8f)); pic.pivot = new Vector2(0.5f, 0f);
            _portraitImg = pic.gameObject.AddComponent<Image>(); _portraitImg.preserveAspect = true; _portraitImg.raycastTarget = false;
            _portrait.SetAsLastSibling();   // karakter kutunun kenarının önünde durur
            var liveRt = Ui.Rect(_portrait, "Live", new Vector2(0.5f, 0f), new Vector2(PortraitSize, PortraitSize)); liveRt.pivot = new Vector2(0.5f, 0f);
            if (Core.GameBootstrap.Instance != null && _mode != Mode.Film) _live = LivePortrait.Create(liveRt, Core.GameBootstrap.Instance);
            // köşeden çıkan gür yapraklar: gövdenin altı yaprakların arkasında kalır (konuşan adanın içinden çıkmış gibi)
            var leaf = Skin.Plain("leaf_corner");
            if (leaf != null && _mode != Mode.Film)
            {
                _leaves = Ui.Rect(_root, "Leaves", new Vector2(0f, 0f), new Vector2(400f, 400f)); _leaves.pivot = new Vector2(0f, 0f);
                var li = _leaves.gameObject.AddComponent<Image>(); li.sprite = leaf; li.preserveAspect = true; li.raycastTarget = false;
            }
            _name = Ui.Rect(_mode == Mode.Cinema ? _box : _bubble, "Name", new Vector2(0f, 1f), new Vector2(320f, 64f), new Vector2(200f, 0f));
            var plate = Skin.Load9("gk_nameplate", 48f);
            if (plate != null) { var pi = _name.gameObject.AddComponent<Image>(); pi.sprite = plate; pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 1.5f; pi.raycastTarget = false; }
            else Ui.Panel(_name, Theme.Hex("#E14652"), 18f).raycastTarget = false;
            _plate = plate != null;
            _nameText = Ui.Label(_name, "", _th.Font(38), Color.white, new Vector2(0.5f, 0.5f), new Vector2(300f, 60f), FontStyle.Bold);
            // filmde üst bandın içinde durur: resmin üstündeyken konuşanın gözüne biniyordu (iPad, 28 Aralık 2026). Geniş ekranda ekranın yuvarlak köşesinden içeride
            var film = _mode == Mode.Film; var skip = Ui.Button(_root, _th, _skipText, new Vector2(1f, 1f), new Vector2(200f, film ? 64f : 72f), Finish, false, film ? new Vector2(Screen.width > Screen.height * 1.7f ? -220f : -150f, -36f) : new Vector2(-150f, _mode == Mode.Cinema ? -55f : -150f), film ? 32 : 34, false);
            if (film && skip.targetGraphic != null) skip.targetGraphic.raycastPadding = new Vector4(-24f, -56f, -24f, -8f);      // bant ince, dokunma yeri parmak boyunda
            skip.transform.SetAsLastSibling();
        }

        private bool _plate;   // oyma ahşap ad etiketi (renk değişmez)
        private const float PortraitSize = 560f;
        /// <summary>Kutunun alt kenarı: sinemada alt bandın biraz üstü, adada ekranın dibi.</summary>
        private float BoxBottom => _mode == Mode.Film ? 2f : _mode == Mode.Cinema ? 36f : 26f;

        /// <summary>Kutuyu tam metne göre boyutlar: tek satır sığarsa genişlik yazı kadar, sığmazsa en geniş ve satır sayısı kadar yükseklik.</summary>
        private void Fit(RectTransform box, float maxW, float minW, float padX, float padY, float minH)
        {
            var tr = _text.rectTransform;
            _text.text = _full;
            _text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var pref = _text.preferredWidth;
            var w = Mathf.Clamp(pref + padX * 2f, minW, maxW);
            tr.sizeDelta = new Vector2(w - padX * 2f, 10f);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var h = Mathf.Max(minH, _text.preferredHeight + padY * 2f);
            box.sizeDelta = new Vector2(w, h);
            tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.anchoredPosition = new Vector2(0f, -4f);
            tr.sizeDelta = new Vector2(w - padX * 2f, h - padY * 2f + 8f);
            _text.text = "";
        }

        private RectTransform Bar(bool top)
        {
            var b = Ui.Rect(_root, top ? "BarTop" : "BarBottom", new Vector2(0.5f, top ? 1f : 0f), Vector2.zero);
            b.anchorMin = new Vector2(0f, top ? 1f : 0f); b.anchorMax = new Vector2(1f, top ? 1f : 0f);
            b.pivot = new Vector2(0.5f, top ? 1f : 0f); b.anchoredPosition = Vector2.zero; b.sizeDelta = Vector2.zero;
            var img = b.gameObject.AddComponent<Image>(); img.color = Color.black; img.raycastTarget = false;
            return b;
        }

        private void Tap()
        {
            if (_mode == Mode.Film && Hold != null && Hold()) { _queued = true; return; }   // sahnedeki hareket yarıda kesilmez
            if (_typing) { _typing = false; _shown = _full.Length; _text.text = _full; _wait = 0f; return; }
            if (_go != null && _i == _scene.Lines.Count - 1) return;   // son satır: tek düğme (ses sürerken düğme henüz görünmese de)
            if (_lineT < (_spoke ? StoryDirector.VoicedMinLine : StoryDirector.MinLineGap)) { _queued = true; return; }   // sessiz cümlede en az 3 sn
            Next();
        }

        private void Next()
        {
            _i++;
            if (_i >= _scene.Lines.Count) { Finish(); return; }
            var l = _scene.Lines[_i];
            _full = StoryHero.Text(StoryDirector.Text(l, _band), _petName);
            _shown = 0f; _typing = true; _text.text = ""; _wait = 0f; _lineT = 0f; _queued = false; _spoke = false;
            _voice.SetText(_full);
            Audio.Voice.SayLine(_full);   // önceden kaydedilmiş ses (anlatıcı / Okti / adalı); kaydı yoksa önceki satırın sesi de susar; başka cümleyi kesmez
            var narrator = l.Who == "narrator";
            _name.gameObject.SetActive(!narrator);
            _nameText.text = narrator ? "" : StoryHero.Text(_book.NameOf(l.Who), _petName);
            var okti = l.Who == "okti";
            if (!_plate) _name.GetComponent<Image>().color = okti ? Theme.Hex("#2E6FE0") : Theme.Hex("#E14652");
            _text.fontStyle = narrator ? FontStyle.Italic : FontStyle.Bold;
            _text.alignment = narrator ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            var film = _mode == Mode.Film;
            if (film) _text.alignment = TextAnchor.MiddleCenter;
            var pic = film ? null : okti ? Ui.Portrait(_petId) : ResidentPortrait(l.Who);
            _portrait.gameObject.SetActive(!film && (pic != null || LivePortrait.Has(l.Who)));
            var live = _live != null && !narrator && _live.Show(l.Who);
            if (_live != null && narrator) _live.Talking = false;
            _portraitImg.enabled = !live && pic != null; _portraitImg.sprite = pic;
            var any = live || pic != null;
            _portrait.gameObject.SetActive(any);
            if (_leaves != null)
            {
                _leaves.gameObject.SetActive(any);
                _leaves.anchorMin = _leaves.anchorMax = new Vector2(okti ? 1f : 0f, 0f);
                _leaves.localScale = new Vector3(okti ? -1f : 1f, 1f, 1f);
                _leaves.SetAsLastSibling();
            }
            // konuşan alt köşede: adalı solda, Okti sağda; yeni konuşan alttan yükselir
            _portrait.anchorMin = _portrait.anchorMax = new Vector2(okti ? 1f : 0f, 0f);
            if (_lastWho != l.Who) { _rise = 0f; if (!film) Speaker?.Invoke(l.Who); }
            _lastWho = l.Who;
            // kutu yazının ihtiyacı kadar (kullanıcı, 23 Ekim 2026: "gereksiz yer kaplamasın"), alt kenarda; karakter varsa onun
            // yanına kayar (üst üste binmez). Genişlik ekrana göre: karakterin yeri kadar boşluk bırakılır.
            var rootW = Mathf.Max(1200f, _root.rect.width);
            var side = any && !film ? PortraitSize * 0.7f : 0f;
            var maxW = film ? Mathf.Min(2100f, rootW - 160f) : Mathf.Min(1500f, rootW - side - 120f);   // filmde cümle tek satıra sığar, alt bandı aşmaz
            if (film)
            {
                _text.fontSize = _th.Font(54); _text.horizontalOverflow = HorizontalWrapMode.Overflow; _text.text = _full; var need = _text.preferredWidth + 112f;
                if (need > maxW) _text.fontSize = _th.Font(Mathf.Max(44, Mathf.FloorToInt(54f * maxW / need) - 1));   // az taşan cümle biraz küçülür, çok uzunu iki satır
            }
            Fit(_box, maxW, 420f, 56f, 34f, 130f);
            var x = film || !any ? 0f : (okti ? -1f : 1f) * Mathf.Min(side * 0.5f + 30f, (rootW - _box.sizeDelta.x) * 0.5f - 40f);
            _box.anchoredPosition = new Vector2(x, BoxBottom + _box.sizeDelta.y * 0.5f);
            if (_go != null)
            {
                _go.gameObject.SetActive(false);
                ((RectTransform)_go.transform).anchoredPosition = new Vector2(x + _box.sizeDelta.x * 0.5f - 190f, BoxBottom + _box.sizeDelta.y + (_box.sizeDelta.x < 740f ? 112f : 70f));   // kısa cümlede kutu dar: düğme ad etiketine binmesin
            }
            if (film) LineStarted?.Invoke(_i); else Audio.Sfx.Play(Audio.SfxKind.Tap);
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            _bars = Mathf.MoveTowards(_bars, 1f, dt / 0.35f);
            if (_barTop != null) { var h = Mathf.SmoothStep(0f, 120f, _bars); _barTop.sizeDelta = new Vector2(0f, h * (_mode == Mode.Film ? 0.6f : 1f)); _barBottom.sizeDelta = new Vector2(0f, _mode == Mode.Film ? h / 120f * FilmBar(_box.sizeDelta.y) : h); }
            _rise = Mathf.MoveTowards(_rise, 1f, dt / 0.35f);
            var k = 1f - Mathf.Pow(1f - _rise, 3f);
            var okti = _lastWho == "okti";
            _portrait.anchoredPosition = new Vector2((okti ? -1f : 1f) * (PortraitSize * 0.5f - 40f), -14f - (1f - k) * PortraitSize);
            if (_leaves != null) _leaves.anchoredPosition = new Vector2(0f, -40f - (1f - k) * 300f + Mathf.Sin(Time.unscaledTime * 1.3f) * 4f);
            if (_live != null) _live.Talking = Audio.Voice.IsSpeaking(_full) || _typing;
            _lineT += dt;
            // yeni cümle yumuşak belirir (sert geçiş yok)
            var tc = _text.color; tc.a = Mathf.Clamp01(_lineT / 0.25f); _text.color = tc;
            if (_typing)
            {
                _shown += dt * 32f;   // saniyede 32 harf (konuşma hızına yakın)
                var n = Mathf.Min(_full.Length, (int)_shown);
                if (_text.text.Length != n) _text.text = _full.Substring(0, n);
                if (n >= _full.Length) _typing = false;
            }
            else
            {
                _wait += dt;
                if (_go != null && _i == _scene.Lines.Count - 1 && !_go.gameObject.activeSelf && _wait > 0.3f) { _go.gameObject.SetActive(true); Bump.Play(_go.transform, 0.3f); }
                if (_mode == Mode.Film && _lineT > 16f) { Next(); return; }   // güvenlik: ses ya da hareket takılırsa film durmaz
                if (Audio.Voice.IsSpeaking(_full)) { _wait = 0f; _spoke = true; }   // okuma bitmeden geçmez; bekleme sesten sonra sayılır
                // sesli okunduysa cümle zaten okundu: konuşma gibi kısa nefes (GB20, 2 Kasım 2026); sessizse okuma süresi (yazılma süresi düşülür)
                var lastLine = _go != null && _i == _scene.Lines.Count - 1;
                var turn = !lastLine && _i + 1 < _scene.Lines.Count && _scene.Lines[_i + 1].Who != _lastWho;
                var need = _spoke ? StoryDirector.AfterVoice(turn) : Mathf.Max(1.2f, StoryDirector.LineHold(_band, _full.Length) - _full.Length / 32f);
                var minLine = _spoke ? StoryDirector.VoicedMinLine : StoryDirector.MinLineGap;
                if (!lastLine && _lineT >= minLine && (_queued || _wait > need) && (_mode != Mode.Film || Hold == null || !Hold())) Next();   // film: hareket bitmeden geçmez, takılırsa 16 sn
            }
        }

        private void Finish()
        {
            if (_done == null) return;
            var d = _done; _done = null;
            Playing = false;
            Audio.Voice.StopIf(_full);
            Destroy(gameObject);
            d();
        }

        private void OnDestroy()
        {
            Audio.Voice.StopIf(_full);
            Audio.Music.Scene(false);
            Playing = false;
            if (_current == this) _current = null;
            if (_done != null) { var d = _done; _done = null; d(); }
        }
    }
}
