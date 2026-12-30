using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Açılış yükleme ekranı (Y1–Y5, 23 Ekim 2026, kullanıcı onayı): her açılışta hikâyeyle eşleşen başka bir 3B görsel
    /// (ulaşılan bölümden, art arda aynısı gelmez), üstte ad, altta tek kısa ipucu. En az 1,2 sn görünür; oyun hazır olunca
    /// bulutlar kenarlardan gelip iki yana aralanır (sis temamız) ve ekran açılır. WebGL'de bu işi index.html yapar.
    /// </summary>
    public sealed class LoadingCover : MonoBehaviour
    {
        private const float MinShow = 1.2f, Gather = 0.45f, Part = 1f;
        private float _t, _closeAt = -1f;

        /// <summary>Açılış kapağı ekranda: ödül kutlamaları ada görünene kadar bekler (<see cref="StageView.Hidden"/>).</summary>
        public static bool Showing { get; private set; }
        private void OnDestroy() => Showing = false;

        private RectTransform _left, _right;
        private CanvasGroup _group;
        private Image _fill;

        public static LoadingCover Show(Transform overlay, Theme th, Sprite art, string tip)
        {
            var root = Ui.Fill(overlay, "LoadingCover");
            root.SetAsLastSibling();
            var c = root.gameObject.AddComponent<LoadingCover>(); Showing = true;
            c._group = root.gameObject.AddComponent<CanvasGroup>();
            var bg = root.gameObject.AddComponent<Image>(); bg.color = th.Sky;   // görsel yoksa gökyüzü
            if (art != null)
            {
                var pic = Ui.Fill(root, "Art");
                var img = pic.gameObject.AddComponent<Image>(); img.sprite = art; img.raycastTarget = false;
                var fit = pic.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.rect.width / art.rect.height;
            }
            Shade(root, true); Shade(root, false);
            // logo ve ilerleme çubuğu görselin boş köşesinde: kimsenin yüzünü kapatmaz (Oguz, 30 Aralık 2026). Genişlik ekrana göre, iPad'de küçülür
            var low = art != null && art.texture.name.Contains("residents");      // bütün adalılar üstte: köşe çimende
            var logo = Ui.Rect(root, "LogoSpot", new Vector2(0f, 0f), Vector2.zero);
            logo.anchorMin = new Vector2(low ? 0.03f : 0.63f, low ? 0.15f : 0.96f); logo.anchorMax = new Vector2(low ? 0.205f : 0.96f, logo.anchorMin.y); logo.pivot = new Vector2(0.5f, low ? 0f : 1f);
            var tex = Resources.Load<Texture2D>("Art/logo");              // dosya yoksa yazı
            var size = logo.gameObject.AddComponent<AspectRatioFitter>(); size.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; size.aspectRatio = tex != null ? (float)tex.width / tex.height : 2.26f;
            if (tex != null) { var im = logo.gameObject.AddComponent<RawImage>(); im.texture = tex; im.raycastTarget = false; }
            else Candy.Caption(logo, "Leikki Oyun", 64, new Vector2(0.5f, 0.5f), new Vector2(800f, 130f), Vector2.zero, Candy.Deep(Candy.Orange));
            // ilerleme: ahşap olukta dolan bal (açılış süresince)
            var bar = Ui.Rect(logo, "Bar", Vector2.zero, new Vector2(0f, 58f), new Vector2(0f, -36f));
            bar.anchorMin = new Vector2(0.1f, 0f); bar.anchorMax = new Vector2(0.9f, 0f);
            var trough = bar.gameObject.AddComponent<Image>(); trough.raycastTarget = false; trough.type = Image.Type.Sliced; trough.sprite = Skin.Track ?? Ui.Rounded; if (Skin.Track == null) trough.color = new Color(0.30f, 0.18f, 0.08f, 0.85f); trough.pixelsPerUnitMultiplier = 5.4f;
            var slot = Ui.Fill(bar, "Slot"); slot.offsetMin = new Vector2(18f, 17f); slot.offsetMax = new Vector2(-18f, -17f);
            var fill = Ui.Fill(slot, "Fill"); fill.anchorMax = new Vector2(0f, 1f);
            c._fill = Ui.Panel(fill, Theme.Hex("#F6B032"), 12f); c._fill.raycastTarget = false;
            if (!string.IsNullOrEmpty(tip))
            {
                var t = Candy.Banner(root, Candy.White, "ui_hand", new Vector2(0.5f, 0f), new Vector2(0f, 70f), 1100f, 36, false);
                t.SetText(tip);
            }
            c._left = Cloud(root, true); c._right = Cloud(root, false);
            return c;
        }

        /// <summary>Oyun hazır: en az 1,2 sn dolunca bulutlar aralanır ve kapak kalkar.</summary>
        public void Close() { if (_closeAt < 0f) _closeAt = Mathf.Max(_t, MinShow); }

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            var fillTarget = _closeAt < 0f ? Mathf.Min(0.9f, _t / 2.5f) : 1f;
            var ft = (RectTransform)_fill.transform;
            ft.anchorMax = new Vector2(Mathf.MoveTowards(ft.anchorMax.x, fillTarget, Time.unscaledDeltaTime * 1.5f), 1f);
            if (_closeAt < 0f || _t < _closeAt) return;
            var k = _t - _closeAt;
            var W = ((RectTransform)transform).rect.width;
            if (!_left.gameObject.activeSelf) { _left.gameObject.SetActive(true); _right.gameObject.SetActive(true); }
            if (k < Gather)
            {
                // bulutlar ortaya toplanır
                var e = Mathf.SmoothStep(0f, 1f, k / Gather);
                _left.anchoredPosition = new Vector2(Mathf.Lerp(0f, W * 0.6f, e), 0f);     // sağ kenarı ortaya gelir
                _right.anchoredPosition = new Vector2(Mathf.Lerp(0f, -W * 0.6f, e), 0f);
                return;
            }
            var p = Mathf.Clamp01((k - Gather) / Part);
            var q = 1f - Mathf.Pow(1f - p, 3f);
            _left.anchoredPosition = new Vector2(Mathf.Lerp(W * 0.6f, -W * 0.1f, q), 0f);   // iki yana aralanır
            _right.anchoredPosition = new Vector2(Mathf.Lerp(-W * 0.6f, W * 0.1f, q), 0f);
            _group.alpha = 1f - Mathf.Clamp01((k - Gather - 0.15f) / 0.5f);
            _group.blocksRaycasts = _group.alpha > 0.5f;
            if (p >= 1f) Destroy(gameObject);
        }

        private static void Shade(RectTransform root, bool top)
        {
            var s = Ui.Rect(root, top ? "ShadeTop" : "ShadeBottom", new Vector2(0.5f, top ? 1f : 0f), Vector2.zero);
            s.anchorMin = new Vector2(0f, top ? 0.62f : 0f); s.anchorMax = new Vector2(1f, top ? 1f : 0.3f); s.sizeDelta = Vector2.zero;
            var g = s.gameObject.AddComponent<RawImage>(); g.raycastTarget = false;
            g.texture = Gradient(top); g.color = new Color(0.04f, 0.16f, 0.31f, 0.5f);
        }

        private static readonly Dictionary<bool, Texture2D> Grads = new Dictionary<bool, Texture2D>();

        private static Texture2D Gradient(bool top)
        {
            if (Grads.TryGetValue(top, out var t) && t != null) return t;
            t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < 32; y++) { var a = top ? y / 31f : 1f - y / 31f; t.SetPixel(0, y, new Color(1f, 1f, 1f, a * a)); }
            t.Apply();
            return Grads[top] = t;
        }

        /// <summary>
        /// Bulut perdesi: gövdesi ekranın yarısını örten beyaz alan, ön kenarı yumuşak yuvarlak öbekler. Perde yalnız geçişte görünür: beklerken kapalıdır,
        /// yoksa ön kenarı ekranın iki yanından taşıyordu (Oguz, 30 Aralık 2026: "sağda ve solda beyaz kareler").
        /// </summary>
        private static RectTransform Cloud(RectTransform root, bool left)
        {
            // dış kenara yaslı, ekranın dışında başlar (anchoredPosition 0 = tam dışarıda)
            var c = Ui.Rect(root, left ? "CloudL" : "CloudR", new Vector2(left ? 0f : 1f, 0.5f), Vector2.zero);
            c.anchorMin = new Vector2(left ? -0.75f : 1f, 0f); c.anchorMax = new Vector2(left ? 0f : 1.75f, 1f); c.pivot = new Vector2(left ? 1f : 0f, 0.5f); c.anchoredPosition = Vector2.zero;
            var body = Ui.Fill(c, "Body"); if (left) body.offsetMax = new Vector2(-230f, 0f); else body.offsetMin = new Vector2(230f, 0f);
            var fill = body.gameObject.AddComponent<Image>(); fill.color = Puffs; fill.raycastTarget = false;
            // ön kenardan içeri uzaklık, yükseklik, çap
            foreach (var (x, y, d) in new[] { (250f, 0.02f, 520f), (330f, 0.98f, 560f), (190f, 0.24f, 420f), (260f, 0.44f, 560f), (180f, 0.66f, 440f), (270f, 0.82f, 480f) })
            {
                var p = Ui.Rect(c, "Puff", new Vector2(left ? 1f : 0f, y), new Vector2(d, d), new Vector2(left ? -x : x, 0f));
                var img = p.gameObject.AddComponent<RawImage>(); img.texture = Puff(); img.color = Puffs; img.raycastTarget = false;
            }
            c.gameObject.SetActive(false);
            return c;
        }

        private static readonly Color Puffs = new Color(0.97f, 0.985f, 1f, 1f);
        private static Texture2D _puff;

        /// <summary>Kenarı yumuşayan beyaz daire.</summary>
        private static Texture2D Puff()
        {
            if (_puff != null) return _puff;
            const int n = 128; var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var r = Mathf.Sqrt((x + 0.5f - n / 2) * (x + 0.5f - n / 2) + (y + 0.5f - n / 2) * (y + 0.5f - n / 2)) / (n / 2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.72f, 0.99f, r))));
            }
            _puff = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; _puff.SetPixels32(px); _puff.Apply(false, true);
            return _puff;
        }
    }
}
