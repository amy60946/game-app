using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Ödül anları (22 Aralık 2026, kullanıcı: "reward momentlarını oyuna uyarla"): ödül kendiliğinden belirmez, çocuk eliyle açar.
    /// Hepsi beklenirse kendiliğinden biter (takılma yok) ve ödülü yalnız GÖSTERİR: kazanç bu ekrandan önce kayda geçmiştir.
    /// </summary>
    public sealed class ChestMoment : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform _chest, _root, _card;
        private Image _img, _ring;
        private RawImage _rays;
        private Sprite _prize;
        private string _label;
        private Action _done;
        private float _t, _fill, _tick, _last, _shake, _open = -1f;
        private bool _held;
        private Coach _coach;
        private const float HoldFor = 1.1f, AutoAfter = 5f;
        public const string TipId = "chest_hold";
        private static int _alive;
        private void OnEnable() => _alive++;
        private void OnDisable() => _alive--;
        /// <summary>Bir ödül anı ekranda: arkadaki ipuçları görünmez olur, bitince geri gelir.</summary>
        /// <summary>Başka bir kutlama ekranda: istiridye onun üstüne açılmaz, bitince yükselir (27 Aralık 2026).</summary>
        public static bool OtherMoment => _alive > 0 || GrowUpCard.Showing || Screens.LevelUpCelebration.Showing;
        public static bool AnyMoment => _alive > 0 || OysterMoment.Showing || GrowUpCard.Showing || Screens.LevelUpCelebration.Showing;

        /// <summary>Günlük sandık: basılı tut, sarsılsın, patlasın; içinden ödül kartı çıkar.</summary>
        public static void Play(Core.GameBootstrap app, Sprite prize, string label, Action done)
        {
            var closed = Ui.Icon("mo_chest");
            if (closed == null) { done?.Invoke(); return; }
            var root = Ui.Fill(app.Overlay.transform, "ChestMoment");
            var c = root.gameObject.AddComponent<ChestMoment>();
            c._root = root; c._prize = prize; c._label = label; c._done = done;
            var veil = root.gameObject.AddComponent<Image>(); veil.color = new Color(0.02f, 0.06f, 0.14f, 0.55f);
            var layer = Ui.FitLayer(root, "Layer", 1300f);
            var rays = Ui.Rect(layer, "Rays", new Vector2(0.5f, 0.54f), new Vector2(1000f, 1000f));
            c._rays = rays.gameObject.AddComponent<RawImage>(); c._rays.texture = Screens.LevelUpCelebration.RaysTex(); c._rays.color = Color.clear; c._rays.raycastTarget = false;
            var ring = Ui.Rect(layer, "Ring", new Vector2(0.5f, 0.52f), new Vector2(560f, 560f));
            c._ring = ring.gameObject.AddComponent<Image>(); c._ring.sprite = GoldKit.Annulus; c._ring.color = new Color(1f, 0.82f, 0.3f, 0.95f);
            c._ring.type = Image.Type.Filled; c._ring.fillMethod = Image.FillMethod.Radial360; c._ring.fillOrigin = 2; c._ring.fillAmount = 0f; c._ring.raycastTarget = false;
            c._chest = Ui.Rect(layer, "Chest", new Vector2(0.5f, 0.52f), new Vector2(460f, 460f));
            c._img = c._chest.gameObject.AddComponent<Image>(); c._img.sprite = closed; c._img.preserveAspect = true; c._img.raycastTarget = false;
            Bump.Play(c._chest, 0.5f);
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            c._coach = Coach.Show(root, TipId, app.Loc.Get("chest.hold"), Logic.App.TipGesture.Tap,
                () => RectTransformUtility.WorldToScreenPoint(null, c._chest.position), null, 99);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_open >= 0f) { _last = _open; return; }      // konfeti atarken ekran kapanmaz
            _held = true; _fill = Mathf.Min(1f, _fill + 0.18f);      // kısa dokunuşlar da ilerletir (basılı tutamayan çocuk)
            if (_coach != null) { _coach.Done(); _coach = null; }
            Audio.Sfx.Play(Audio.SfxKind.Tap); Audio.Haptics.Light();
        }

        public void OnPointerUp(PointerEventData e) => _held = false;

        private void Update()
        {
            var dt = Time.unscaledDeltaTime; _t += dt;
            if (_open < 0f)
            {
                if (_t > AutoAfter) _held = true;
                _fill = Mathf.Clamp01(_fill + (_held ? dt / HoldFor : -dt * 0.12f));
                _ring.fillAmount = _fill;
                var calm = Theme.ReduceMotion ? 0f : 1f; _shake += dt * Mathf.Lerp(12f, 26f, _fill);      // faz birikir: salınım dolumla hızlanır ama saniyede 4'ü geçmez
                _chest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_shake) * (1f + 6f * _fill) * (_held || _fill > 0.02f ? 1f : 0.15f) * calm);
                var s = 1f + 0.14f * _fill + (_held ? Mathf.Sin(_shake * 0.5f) * 0.02f * calm : Mathf.Sin(_t * 3f) * 0.015f);
                _chest.localScale = new Vector3(s * (1f + _fill * 0.05f), s * (1f - _fill * 0.05f), 1f);
                if (_held && (_tick -= dt) <= 0f) { _tick = Mathf.Lerp(0.2f, 0.07f, _fill); Audio.Haptics.Light(); if (_fill < 0.95f) Audio.Sfx.Play(Audio.SfxKind.Rustle); }
                if (_fill >= 1f) Burst();
                return;
            }
            var before = _open; _open += dt;
            for (var i = 0; i < 4; i++) if (before < 0.06f + i * 0.09f && _open >= 0.06f + i * 0.09f) Audio.Sfx.Harp(i == 3 ? 5 : i + (i > 1 ? 1 : 0));
            if (_card != null && before < 0.78f && _open >= 0.78f) { Party.Ring(_card, new Color(1f, 0.82f, 0.4f), 380f); Audio.Sfx.Harp(7); }
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, -_t * 16f);
            _rays.color = new Color(1f, 0.85f, 0.45f, Mathf.Clamp01(_open / 0.3f) * 0.34f);
            _chest.localScale = Vector3.one * (1f + 0.25f * Mathf.Exp(-6f * _open) * Mathf.Cos(_open * 22f));
            _ring.color = new Color(1f, 0.9f, 0.6f, Mathf.Clamp01(1f - _open * 3f)); _ring.transform.localScale = Vector3.one * (1f + _open * 3f);
            if (_card != null)
            {
                // kart sandıktan yükselir, yükselirken bir tur döner
                var k = Mathf.Clamp01((_open - 0.12f) / 0.65f); var e = 1f - Mathf.Pow(1f - k, 3f);
                _card.anchoredPosition = new Vector2(0f, Mathf.Lerp(-20f, 250f, e) + (k >= 1f ? Mathf.Sin(_t * 2f) * 8f : 0f));
                var turn = Theme.ReduceMotion ? 1f : Mathf.Cos((1f - e) * Mathf.PI * 2f);
                _card.localScale = new Vector3(turn, 1f, 1f) * Mathf.Lerp(0.2f, 1f, e);
            }
            if ((_open > 3f && _open - _last > 1.8f) || _open > 9f) Finish();
        }

        private void Burst()
        {
            _open = 0f; _held = false;
            if (_coach != null) { _coach.Done(); _coach = null; }
            _chest.localRotation = Quaternion.identity;
            var o = Ui.Icon("mo_chest_open"); if (o != null) _img.sprite = o;
            Audio.Sfx.Knock(1); Audio.Haptics.Medium(); World.HitStop.Do(); var up = new Vector2(Screen.width * 0.5f, Screen.height * 0.55f);
            PartyBits.Burst(_root, up, PartyBits.Joy, 18, new Vector2(-420f, 900f), 420f, 3f); PartyBits.Burst(_root, up, PartyBits.Joy, 18, new Vector2(420f, 900f), 420f, 3f);
            _root.gameObject.AddComponent<ConfettiHand>();   // açıldıktan sonra parmakla konfeti atılır
            if (_prize == null) return;
            _card = Ui.Rect(_chest.parent, "Card", new Vector2(0.5f, 0.52f), new Vector2(300f, 340f));
            var bg = _card.gameObject.AddComponent<Image>(); bg.raycastTarget = false;
            if (Skin.Card != null) { Skin.Apply(bg, Skin.Card, 200f); bg.color = Color.white; }
            else { bg.sprite = Ui.Rounded; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.96f, 0.86f); }
            var pr = Ui.Rect(_card, "Prize", new Vector2(0.5f, 0.6f), new Vector2(200f, 200f));
            var pi = pr.gameObject.AddComponent<Image>(); pi.sprite = _prize; pi.preserveAspect = true; pi.raycastTarget = false;
            if (!string.IsNullOrEmpty(_label)) Candy.Caption(_card, _label, 38, new Vector2(0.5f, 0.16f), new Vector2(280f, 90f));
            _card.localScale = Vector3.zero;
        }

        private void Finish()
        {
            var d = _done; _done = null;
            Destroy(gameObject);
            d?.Invoke();
        }

    }

    /// <summary>
    /// Ada şu an görünmüyor mu: açılış kapağı, hikâye ya da film. Bu sırada gelen ödül yazılır ama gösterisi sonraya kalır
    /// (26 Aralık 2026: gece onaylanan adımların incisi oyunun açılışında gelmiş, kutlaması görülmemişti).
    /// </summary>
    public static class StageView
    {
        public static bool Hidden => LoadingCover.Showing || StoryPlayer.Playing || FilmPlayer.Playing;
        /// <summary>Gösteri adımı: açılıştaki uzun bir kare kutlamanın içinden atlamasın.</summary>
        public static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.1f);
    }

    /// <summary>
    /// Ebeveyn onayı inci getirince: istiridye alt kenardan yükselir, dokununca (ya da az sonra kendiliğinden) açılır, inciler sayaca uçar.
    /// Dokunmayı yalnız istiridyenin kendisi alır; ada yürümeye devam eder.
    /// </summary>
    public sealed class OysterMoment : MonoBehaviour, IPointerDownHandler
    {
        private RectTransform _shell;
        private Image _img;
        private CanvasGroup _group;
        private string _text;
        private Transform _overlay;
        private int _coins;
        private float _t, _open = -1f;
        private bool _reserved, _flown;
        private RectTransform _pearl, _heart; private Image _halo; private Text _num;

        /// <summary>İstiridye ekranda: seviye kutlaması üstüne binmez, kapanınca açılır.</summary>
        private static readonly System.Collections.Generic.List<OysterMoment> Line = new System.Collections.Generic.List<OysterMoment>();
        public static bool Showing => Line.Count > 0;
        private Action _done;

        public static bool Play(Transform overlay, string text, int coins, Action done = null)
        {
            var closed = Ui.Icon("mo_oyster");
            if (closed == null || coins <= 0) return false;
            var root = Ui.Fill(overlay, "OysterMoment");
            var layer = Ui.FitLayer(root, "Layer", 1300f);
            var rt = Ui.Rect(layer, "Oyster", new Vector2(0.5f, 0f), new Vector2(300f, 300f));
            var m = rt.gameObject.AddComponent<OysterMoment>();
            m._shell = rt; m._overlay = overlay; m._coins = coins; m._root = root.gameObject;
            m._group = root.gameObject.AddComponent<CanvasGroup>();
            m._img = rt.gameObject.AddComponent<Image>(); m._img.sprite = closed; m._img.preserveAspect = true;
            m._text = text;
            RewardFlight.Reserve("coin", coins); m._reserved = true; m._done = done; Line.Add(m);      // sayaç inciler uçana dek eski sayıyı gösterir
            Audio.Sfx.Play(Audio.SfxKind.Whoosh);
            return true;
        }

        private GameObject _root;

        public void OnPointerDown(PointerEventData e) { if (_open < 0f && _t > 0.35f) Open(); }

        private void Update()
        {
            if (_open < 0f && (StageView.Hidden || ChestMoment.OtherMoment || Line[0] != this)) { _group.alpha = 0f; _group.blocksRaycasts = false; _t = 0f; return; }      // açılış, hikâye ya da film bitsin, istiridye sonra yükselir
            if (_open < 0f) { _group.alpha = 1f; _group.blocksRaycasts = true; }      // beklerken alttaki "Harika!" düğmesine basılabilsin (27 Aralık 2026)
            var dt = StageView.Step; _t += dt;
            if (_open < 0f)
            {
                var k = Mathf.Clamp01(_t / 0.45f); var e = 1f - Mathf.Pow(1f - k, 3f);
                _shell.anchoredPosition = new Vector2(0f, Mathf.Lerp(-200f, 270f, e));
                var beat = Mathf.Repeat(_t, 0.7f);
                _shell.localRotation = Quaternion.Euler(0f, 0f, !Theme.ReduceMotion && _t > 0.5f && beat < 0.35f ? Mathf.Sin(beat * 50f) * 7f * (1f - beat / 0.35f) : 0f);
                if (_t > 2.1f) Open();
                return;
            }
            var was = _open; _open += dt;
            _shell.localScale = Vector3.one * (1f + (Theme.ReduceMotion ? 0.05f : 0.2f) * Mathf.Exp(-6f * _open) * Mathf.Cos(_open * 18f));
            // sakin ve sıcak: inci yavaşça yükselir, arkasında kalp atar, sayı belirir; hızlı sayaç ve büyük patlama yok
            var k2 = Party.K(_open, 0.12f, 0.75f); _pearl.localScale = Vector3.one * (Party.Spring(k2, 0.07f) * (1f - Party.K(_open, 1.75f, 0.2f))); _pearl.anchoredPosition = new Vector2(0f, Mathf.Lerp(-10f, 150f, Party.Out(k2)) + Mathf.Sin(_t * 2.2f) * 5f);
            var beat2 = 1f + (Theme.ReduceMotion ? 0f : 0.07f * Mathf.Max(0f, Mathf.Sin(_open * 7.5f))); _heart.localScale = Vector3.one * (Party.Spring(Party.K(_open, 0.5f, 0.5f), 0.1f) * beat2 * (1f - Party.K(_open, 2.3f, 0.3f))); _heart.anchoredPosition = _pearl.anchoredPosition + new Vector2(0f, 6f);
            _halo.color = new Color(1f, 0.86f, 0.72f, 0.75f * k2 * (1f - Party.K(_open, 1.9f, 0.7f))); _halo.rectTransform.anchoredPosition = _pearl.anchoredPosition; _num.color = new Color(1f, 1f, 1f, Party.K(_open, 0.75f, 0.25f) * (1f - Party.K(_open, 1.7f, 0.2f)));
            if (was < 0.55f && _open >= 0.55f) Audio.Sfx.Harp(0, 0.8f); if (was < 0.78f && _open >= 0.78f) Audio.Sfx.Harp(2, 0.8f); if (was < 1.01f && _open >= 1.01f) Audio.Sfx.Harp(3, 0.8f);
            if (!_flown && _open >= 1.75f) { _flown = true; Release(); RewardFlight.Fly(_overlay, "coin", "ui_coin", _coins, RectTransformUtility.WorldToScreenPoint(null, _pearl.position)); }
            _group.alpha = Mathf.Clamp01((3.3f - _open) / 0.4f);
            if (_open > 3.3f) { Line.Remove(this); var d = _done; _done = null; Destroy(_root); d?.Invoke(); }
        }

        private void Open()
        {
            _open = 0f;
            _shell.localRotation = Quaternion.identity;
            var o = Ui.Icon("mo_oyster_open"); if (o != null) _img.sprite = o;
            _img.raycastTarget = false;
            if (Core.GameBootstrap.Instance != null) Toast.Cheer(_overlay, Core.GameBootstrap.Instance.Theme, _text, true);   // yazı alt şeritte, yanında kutlayan Okti
            Audio.Haptics.Medium(); Audio.Sfx.Knock(0); Audio.Sfx.Pearl();
            _halo = Party.Soft(_shell, Color.clear, new Vector2(0.5f, 0.5f), 520f);
            _heart = Ui.IconImage(_shell, "ui_heart", new Vector2(0.5f, 0.5f), 250f) ?? Ui.Rect(_shell, "Heart", new Vector2(0.5f, 0.5f), Vector2.zero); _heart.localScale = Vector3.zero;
            _pearl = Ui.IconImage(_shell, "ui_coin", new Vector2(0.5f, 0.5f), 150f) ?? Ui.Rect(_shell, "Pearl", new Vector2(0.5f, 0.5f), Vector2.zero); _pearl.localScale = Vector3.zero;
            _num = Candy.Caption(_shell, "+" + _coins, 62, new Vector2(0.5f, 0.5f), new Vector2(300f, 90f), new Vector2(150f, 150f)); _num.color = Color.clear;
            PartyBits.Burst((RectTransform)_root.transform, RectTransformUtility.WorldToScreenPoint(null, _shell.position), PartyBits.Warm, 14, new Vector2(0f, 520f), 260f, 3f);
        }

        private void Release() { if (_reserved) { _reserved = false; RewardFlight.Reserve("coin", -_coins); } }
        private void OnDestroy() { Release(); Line.Remove(this); }
    }

    /// <summary>Parmakla konfeti: dokunulan ya da savrulan yerden, savurma yönünde bir tutam kâğıt fırlar.</summary>
    public sealed class ConfettiHand : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private float _next;

        public void OnPointerDown(PointerEventData e) => Fire((RectTransform)transform, e.position, Vector2.up * 700f, 10);

        public void OnDrag(PointerEventData e)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.06f;
            Fire((RectTransform)transform, e.position, Vector2.ClampMagnitude(e.delta * 40f, 1300f) + Vector2.up * 220f, 4);
        }

        public static void Fire(RectTransform root, Vector2 screen, Vector2 v, int n) { PartyBits.Burst(root, screen, PartyBits.Joy, n, v, 420f, 2.2f); Audio.Haptics.Light(); }
    }

    /// <summary>
    /// Günün yolu: gün içinde yeni bir durak tamamlanınca ekranın üstünden beş taşlık yol iner, Okti'nin yüzü o taşa zıplar, yol çekilir.
    /// Kalıcı gösterge değildir; seri, geri sayım, kaçırma yok. Kurallar <see cref="Logic.Meta.DayPath"/>.
    /// </summary>
    public sealed class DayPathStrip : MonoBehaviour
    {
        private static readonly string[] Icons = { "ui_heart", "toy_ball", "ui_search", "ui_gift", "ui_star" };
        private RectTransform _strip, _token;
        private readonly List<RectTransform> _stones = new List<RectTransform>();
        private int _from, _to;
        private float _t;
        private bool _landed;
        private string _end, _child;
        private Core.GameBootstrap _app;
        private const float Gap = 150f;
        public static bool Showing { get; private set; }

        public static void Show(Core.GameBootstrap app, bool[] done, int stop, Sprite face)
        {
            var root = Ui.Fill(app.Overlay.transform, "DayPath");
            var cg = root.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            var s = root.gameObject.AddComponent<DayPathStrip>();
            Showing = true;
            s._app = app; s._to = stop; s._child = app.State.ChildId;
            s._from = -1; for (var i = 0; i < done.Length; i++) if (done[i] && i != stop) s._from = i;   // önceki duraktan gelir
            s._strip = Ui.Rect(root, "Strip", new Vector2(0.5f, 1f), new Vector2(Gap * 5f + 90f, 170f), new Vector2(0f, 200f));
            var bg = s._strip.gameObject.AddComponent<Image>(); bg.raycastTarget = false;
            if (Skin.Card != null) { Skin.Apply(bg, Skin.Card, 150f); bg.color = new Color(1f, 1f, 1f, 0.96f); }
            else { bg.sprite = Ui.Rounded; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.96f, 0.86f, 0.96f); }
            var all = true;
            for (var i = 0; i < 5; i++)
            {
                all &= done[i];
                if (i > 0)
                    for (var k = 1; k <= 2; k++)      // taşlar arası ayak izi noktaları
                    {
                        var d = Ui.Rect(s._strip, "Dot", new Vector2(0.5f, 0.42f), new Vector2(12f, 12f), new Vector2((i - 2f) * Gap - Gap + Gap * (0.35f + 0.15f * k), 0f));
                        var di = d.gameObject.AddComponent<Image>(); di.sprite = Ui.Rounded; di.color = new Color(0.72f, 0.55f, 0.3f, 0.6f); di.raycastTarget = false;
                    }
                var st = Ui.Rect(s._strip, "Stone" + i, new Vector2(0.5f, 0.42f), new Vector2(96f, 96f), new Vector2((i - 2f) * Gap, 0f));
                var im = st.gameObject.AddComponent<Image>(); im.raycastTarget = false;
                im.sprite = done[i] ? GoldKit.GoldDisc : GoldKit.Disc(Theme.Hex("#E9E2D2"), Theme.Hex("#CFC4AC"));
                var ic = Ui.IconImage(st, Icons[i], new Vector2(0.5f, 0.5f), 58f);
                if (ic != null && !done[i]) ic.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.45f);
                s._stones.Add(st);
            }
            s._token = Ui.Rect(s._strip, "Token", new Vector2(0.5f, 0.42f), new Vector2(92f, 92f));
            var ti = s._token.gameObject.AddComponent<Image>(); ti.sprite = face != null ? face : GoldKit.Star; ti.preserveAspect = true; ti.raycastTarget = false;
            s._end = all ? app.Loc.Get("daypath.done", app.State.PetName) : null;
            s.Token(0f);
        }

        private Vector2 At(int i) => new Vector2((i < 0 ? -3f : i - 2f) * Gap, 44f);

        private void Token(float k)
        {
            var a = At(_from); var b = At(_to);
            var hops = Mathf.Max(1, Mathf.Abs(_to - _from));
            _token.anchoredPosition = Vector2.Lerp(a, b, k) + Vector2.up * Mathf.Abs(Mathf.Sin(k * hops * Mathf.PI)) * 46f;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime; _t += dt;
            var show = 3.3f;
            var inK = Mathf.Clamp01(_t / 0.35f); var outK = Mathf.Clamp01((_t - show) / 0.3f);
            _strip.anchoredPosition = new Vector2(0f, Mathf.Lerp(200f, -120f, (1f - Mathf.Pow(1f - inK, 3f)) * (1f - outK * outK)));
            var k = Mathf.Clamp01((_t - 0.6f) / (0.35f * Mathf.Max(1, Mathf.Abs(_to - _from))));
            Token(Mathf.SmoothStep(0f, 1f, k));
            if (!_landed && k >= 1f)
            {
                _landed = true;
                Bump.Play(_stones[_to], 0.4f); Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Light();
                if (_end != null && _app.State != null && _app.State.ChildId == _child)      // oturum kapandıysa önceki çocuğun haberi gösterilmez
                {
                    ConfettiHand.Fire((RectTransform)transform, new Vector2(Screen.width * 0.5f, Screen.height * 0.8f), Vector2.up * 300f, 26);
                    Toast.Post(_app.Overlay.transform, _app.Theme, _end);
                }
            }
            if (outK >= 1f) Destroy(gameObject);
        }

        private void OnDestroy() => Showing = false;
    }
}
