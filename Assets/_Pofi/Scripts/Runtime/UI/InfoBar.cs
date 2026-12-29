using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Ekranın alt kenarındaki yazılar üst üste binmesin: her yazı sırasını ve boyunu bildirir, alttakinin üstüne dizilir
    /// (23 Aralık 2026). Sıra 0 = ipucu şeridi (en altta), 1 = konuşma ve haber, 2 = bildirim.
    /// </summary>
    public static class BottomStack
    {
        private sealed class Entry { public UnityEngine.Object Owner; public int Order; public Func<float> Height; public RectTransform Root; }
        private static readonly List<Entry> All = new List<Entry>();
        /// <summary>Bu ekranda alt ortada başka bir şey varsa (eşya tepsisi, büyük düğme) yazılar onun üstünden başlar.</summary>
        public static float Floor;
        /// <summary>Sağ alt köşede düğmesi olan ekran (Evim'in bakım düğmeleri): yazılar bu kadar genişliğe girmez, gerekirse sola kayar.</summary>
        public static float RightRoom;
        /// <summary>Küçülen ipucu hapının yatay yeri (0,5 = orta). Dükkân'da ürün kâğıdının dışına alınır: fiyatı örtüyordu (28 Aralık 2026).</summary>
        public static float PillX = 0.5f;
        public static float Shift(float width, float box) => RightRoom <= 0f ? 0f : Mathf.Min(0f, width * 0.5f - RightRoom - box * 0.5f);
        private const float Edge = 16f, Gap = 10f;

        /// <param name="root">Yazının durduğu alan: güvenli alanın içindeki şerit, tam ekrandaki haberden yukarıda başlar.</param>
        public static void Add(UnityEngine.Object owner, int order, Func<float> height, RectTransform root = null)
        {
            Remove(owner);
            All.Add(new Entry { Owner = owner, Order = order, Height = height, Root = root });
        }

        public static void Remove(UnityEngine.Object owner) => All.RemoveAll(e => e.Owner == null || e.Owner == owner);

        /// <summary>Bu yazının alt kenarı (tuval birimi): altındaki görünür yazıların üstü.</summary>
        public static float Bottom(UnityEngine.Object owner)
        {
            var y = Edge + Floor;
            Entry me = null;
            foreach (var e in All) if (e.Owner == owner) { me = e; break; }
            if (me == null) return y;
            float mine = Base(me.Root), up = 0f;
            foreach (var e in All)
            {
                if (e == me || e.Owner == null || e.Order > me.Order || (e.Order == me.Order && All.IndexOf(e) > All.IndexOf(me))) continue;
                var h = e.Height();
                if (h > 1f) { y += h + Gap; up = Mathf.Max(up, Base(e.Root) - mine); }
            }
            return y + up;
        }

        /// <summary>Alanın alt kenarı ekranın altından ne kadar yukarıda (tuval birimi; iPhone'da ev çubuğu payı).</summary>
        private static float Base(RectTransform root)
        {
            var canvas = root != null ? root.GetComponentInParent<Canvas>() : null; if (canvas == null) return 0f; var all = (RectTransform)canvas.rootCanvas.transform;
            return all.InverseTransformPoint(root.TransformPoint(new Vector3(0f, root.rect.yMin))).y - all.rect.yMin;
        }
    }

    /// <summary>
    /// Alt kenarda bilgi şeridi (23 Aralık 2026, kullanıcı: "yazılı bilgi içerikleri iPad'de ekranın ortasında çıkıyor; alt kenarda
    /// görünmeli ki ekranı kapatmasın"). Bütün konuşma balonları, haberler ve bildirimler bunu kullanır: krem parşömen, koyu yazı,
    /// solda (varsa) konuşanın canlı portresi, köşede hoparlör. Genişlik yazı kadar; uzun yazı iki satır, sonra küçülür. Joystick ile
    /// eylem tuşunun arasında kalır.
    /// </summary>
    public sealed class InfoBar : MonoBehaviour
    {
        private RectTransform _root, _box, _face;
        private CanvasGroup _group;
        private Image _bg, _faceImg;
        private Text _text;
        private VoiceButton _voice;
        private LivePortrait _live;
        private Theme _th;
        private Core.GameBootstrap _app;
        private Action _tap;
        private Button _btn;
        private float _left, _in, _y = -1f, _h;
        private string _said;

        private const float FaceW = 210f, PadX = 40f;
        public static readonly Color Ink = Theme.Hex("#4A2C0A");

        public bool Showing => _left > 0f;

        /// <param name="order">Alt kenar sırası (<see cref="BottomStack"/>).</param>
        public static InfoBar Create(Transform parent, Theme th, int order = 1)
        {
            var root = Ui.Fill(parent, "InfoBar");
            var b = root.gameObject.AddComponent<InfoBar>();
            b._root = root; b._th = th; b._app = Core.GameBootstrap.Instance;
            b._group = root.gameObject.AddComponent<CanvasGroup>();
            b._group.alpha = 0f; b._group.blocksRaycasts = false; b._group.interactable = false;
            b._box = Ui.Rect(root, "Box", new Vector2(0.5f, 0f), new Vector2(600f, 92f));
            b._box.pivot = new Vector2(0.5f, 0f);
            b._bg = b._box.gameObject.AddComponent<Image>();
            Paper(b._bg);
            b._bg.raycastTarget = false;
            var sh = b._box.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.1f, 0.07f, 0.02f, 0.28f); sh.effectDistance = new Vector2(0f, -7f);
            b._text = Ui.Label(b._box, "", th.Font(34), Ink, new Vector2(0.5f, 0.5f), new Vector2(500f, 80f), FontStyle.Bold);
            b._text.lineSpacing = 0.9f;
            b._face = Ui.Rect(b._box, "Face", new Vector2(0f, 0f), new Vector2(FaceW, FaceW), new Vector2(0f, 0f));
            b._face.pivot = new Vector2(0.5f, 0f);
            b._face.gameObject.SetActive(false);
            b._voice = VoiceButton.Attach(b._box, new Vector2(-6f, 2f));
            BottomStack.Add(b, order, () => b != null && b._group != null && b.isActiveAndEnabled && b._left > 0f ? b._h : 0f, root);
            return b;
        }

        /// <summary>Parşömen yüzü (gk_parchment; yoksa kart, o da yoksa düz krem).</summary>
        public static void Paper(Image img)
        {
            var sp = Skin.Load9("gk_parchment", 64f);
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.9f; img.color = Color.white; return; }
            img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = new Color(1f, 0.97f, 0.88f, 0.98f);
        }

        /// <param name="who">Konuşan (okti, mavi…): solda canlı portre; null: yalnız yazı.</param>
        /// <param name="icon">Portre yoksa solda gösterilecek simge.</param>
        public void Show(string text, float seconds = 3.5f, string who = null, Sprite icon = null, Action tap = null, bool speak = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            _said = text;
            var fresh = _left <= 0f;
            _voice.SetText(text);
            if (speak && Audio.Voice.Say(text)) seconds = Mathf.Max(seconds, 4.5f);
            _left = seconds;
            _tap = tap;
            SetTap(tap != null);
            Face(who, icon);
            Fit(text);
            if (fresh) _in = 0f;
        }

        public void Hide() => _left = 0f;

        /// <summary>Portre sevinsin (kutlama).</summary>
        public void Cheer(bool dance) { if (_live != null && _live.isActiveAndEnabled) _live.Cheer(dance); }
        public RectTransform FaceRect => _face.gameObject.activeSelf ? _face : null;

        private void SetTap(bool on)
        {
            if (on && _btn == null)
            {
                _btn = _box.gameObject.AddComponent<Button>(); _btn.transition = Selectable.Transition.None; _btn.targetGraphic = _bg;
                _btn.onClick.AddListener(() => { var a = _tap; if (a == null || _left <= 0f) return; Audio.Sfx.Play(Audio.SfxKind.Tap); Hide(); a(); });
                _box.gameObject.AddComponent<PressBounce>();
            }
            _bg.raycastTarget = on;
            _group.blocksRaycasts = _group.interactable = on;
        }

        private void Face(string who, Sprite icon)
        {
            var live = false;
            if (who != null && LivePortrait.Has(who) && _app != null)
            {
                if (_live == null)
                {
                    var l = Ui.Rect(_face, "Live", new Vector2(0.5f, 0f), new Vector2(FaceW * 1.16f, FaceW * 1.16f));
                    l.pivot = new Vector2(0.5f, 0f);
                    _live = LivePortrait.Create(l, _app);
                }
                _live.gameObject.SetActive(true);
                live = _live.Show(who);
            }
            if (!live && _live != null) _live.gameObject.SetActive(false);
            if (!live && icon != null)
            {
                if (_faceImg == null)
                {
                    var f = Ui.Rect(_face, "Pic", new Vector2(0.5f, 0.42f), new Vector2(FaceW * 0.72f, FaceW * 0.72f));
                    _faceImg = f.gameObject.AddComponent<Image>(); _faceImg.preserveAspect = true; _faceImg.raycastTarget = false;
                }
                _faceImg.sprite = icon;
            }
            if (_faceImg != null) _faceImg.gameObject.SetActive(!live && icon != null);
            _face.gameObject.SetActive(live || icon != null);
        }

        /// <summary>Kutuyu yazıya göre boyutlar: tek satır → iki satır → yazı küçülür.</summary>
        private void Fit(string text)
        {
            var w = Mathf.Max(900f, _root.rect.width);
            var max = Mathf.Clamp(w - 1040f, 760f, 1300f); if (BottomStack.RightRoom > 0f) max = Mathf.Min(max, Mathf.Max(520f, w - BottomStack.RightRoom - 40f));      // sağdaki kâğıdın (dolap) soluna sığar
            var face = _face.gameObject.activeSelf ? FaceW * 0.72f : 0f;
            var room = max - face - PadX * 2f;
            var rt = _text.rectTransform;
            _text.text = text;
            var size = _th.Font(34);
            for (var i = 0; i < 6; i++)
            {
                _text.fontSize = size;
                _text.horizontalOverflow = HorizontalWrapMode.Overflow;
                var one = _text.preferredWidth;
                if (one <= room) { Place(one, 92f); return; }
                _text.horizontalOverflow = HorizontalWrapMode.Wrap;
                var half = Mathf.Min(room, Mathf.Max(one * 0.56f, 420f));
                rt.sizeDelta = new Vector2(half, 400f);
                var h = _text.preferredHeight;
                if (h <= size * 2.75f) { Place(half, h + 40f); return; }
                rt.sizeDelta = new Vector2(room, 400f);
                h = _text.preferredHeight;
                if (h <= size * 2.75f || i == 5) { Place(room, h + 40f); return; }
                size = Mathf.RoundToInt(size * 0.92f);
            }

            void Place(float textW, float height)
            {
                _h = Mathf.Max(92f, height);
                _box.sizeDelta = new Vector2(textW + face + PadX * 2f + 8f, _h);
                rt.sizeDelta = new Vector2(textW + 8f, _h);
                rt.anchoredPosition = new Vector2(face * 0.5f, 1f);
                _face.anchoredPosition = new Vector2(PadX * 0.6f + face * 0.5f, 6f);
                _text.alignment = face > 0f ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            }
        }

        private void LateUpdate()
        {
            var dt = Time.unscaledDeltaTime;
            if (_left > 0f && !(Audio.Voice.IsSpeaking(_said) && _left < 0.6f)) _left -= dt;      // okuma bitmeden şerit kapanmaz
            var on = _left > 0f;
            _in = Mathf.MoveTowards(_in, on ? 1f : 0f, dt / (on ? 0.28f : 0.18f));
            _group.alpha = Mathf.Clamp01(_in * 1.6f);
            if (!on) { _group.blocksRaycasts = false; if (_in <= 0f) { if (_live != null && _live.gameObject.activeSelf) _live.gameObject.SetActive(false); _y = -1f; return; } }
            var want = BottomStack.Bottom(this);
            _y = _y < 0f ? want : Mathf.Lerp(_y, want, 1f - Mathf.Exp(-12f * dt));
            var k = 1f - Mathf.Pow(1f - _in, 3f);
            _box.anchoredPosition = new Vector2(BottomStack.Shift(_root.rect.width, _box.sizeDelta.x), _y - (1f - k) * (_h + 40f));
            if (_live != null) _live.Talking = Audio.Voice.IsSpeaking(_said);
        }

        private void OnDisable() { _left = 0f; _in = 0f; if (_group != null) _group.alpha = 0f; }
        private void OnDestroy() => BottomStack.Remove(this);
    }
}
