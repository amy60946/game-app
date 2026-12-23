using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Kutlama yaprakları (23 Aralık 2026): konuşan Okti portresinin çevresinde yapraklar ve çiçek yaprakları döne döne yükselir,
    /// sonra ekrandan süzülüp gider. Ekranı kapatmaz, dokunmayı almaz, yazı içermez.
    /// </summary>
    public sealed class LeafParty : MonoBehaviour
    {
        private static Sprite _leaf;
        private RectTransform _follow;
        private RectTransform[] _r; private Image[] _i; private float[] _h;
        private Vector2 _c; private float _t, _size;
        private const float Life = 2.9f;

        public static void Around(RectTransform root, RectTransform target, float size, int n = 26)
        {
            if (root == null || target == null) return;
            if (Theme.ReduceMotion) n = 8;
            var holder = Ui.Fill(root, "LeafParty");
            var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            var p = holder.gameObject.AddComponent<LeafParty>();
            p._follow = target; p._size = size; p._r = new RectTransform[n]; p._i = new Image[n]; p._h = new float[n];
            var tones = new[] { "#7DBB45", "#F2A63B", "#E8792F", "#F4C64F", "#4F9E4B", "#F27FA5", "#FFD3E2" };
            for (var k = 0; k < n; k++)
            {
                p._h[k] = Random.value;
                var w = Random.Range(26f, 46f);
                p._r[k] = Ui.Rect(holder, "L", Vector2.zero, new Vector2(w * 0.62f, w));
                var im = p._r[k].gameObject.AddComponent<Image>(); im.sprite = Leaf; im.raycastTarget = false; im.color = Theme.Hex(tones[k % tones.Length]);
                p._i[k] = im;
            }
            p.LateUpdate();
        }

        /// <summary>Yaprak: iki ucu sivri, ortasında açık damar, bir yanı hafif gölgeli (renk çarpanla gelir).</summary>
        public static Sprite Leaf
        {
            get
            {
                if (_leaf != null) return _leaf;
                const int w = 62, h = 100;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "party_leaf" };
                var px = new Color[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        var v = (y + 0.5f) / h; var u = ((x + 0.5f) / w - 0.5f) * 2f;
                        var half = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pow(v, 0.8f) * Mathf.PI)), 0.75f) * 0.9f;
                        var a = Mathf.Clamp01((half - Mathf.Abs(u)) * w * 0.5f);
                        var vein = Mathf.Clamp01(1f - Mathf.Abs(u) * 12f) * 0.18f;
                        var side = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(v * 7f + Mathf.Abs(u) * 1.6f, 1f) - 0.5f) * 14f) * 0.08f;
                        var l = Mathf.Clamp01((u > 0f ? 0.8f : 0.95f) + vein + side);
                        px[y * w + x] = new Color(l, l, l, a);
                    }
                tex.SetPixels(px); tex.Apply(true, true);
                return _leaf = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        private void LateUpdate()
        {
            _t += Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_t > Life) { Destroy(gameObject); return; }
            if (_follow != null)
            {
                var sp = RectTransformUtility.WorldToScreenPoint(null, _follow.TransformPoint(_follow.rect.center));
                _c = SafeArea.FromBottomLeft((RectTransform)transform, sp);
            }
            for (var k = 0; k < _r.Length; k++)
            {
                var h = _h[k]; var g = Mathf.Repeat(h * 9.7f, 1f);
                var t = Mathf.Clamp01((_t - g * 0.5f) / (Life - 0.5f));
                var rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 1.5f), 2f);
                var fly = Mathf.Clamp01((t - 0.55f) / 0.45f);
                var a = h * 40f + _t * (4.6f - g) + rise * 3f;
                var depth = Mathf.Sin(a);                                      // öne gelen yaprak büyük, arkadaki küçük
                var x = Mathf.Cos(a) * _size * (0.55f + 0.18f * g) * (1f + fly * 1.4f);
                var y = Mathf.Lerp(-_size * 0.5f, _size * (0.35f + 0.5f * g), rise) + depth * _size * 0.1f + fly * fly * _size * 0.7f;
                _r[k].anchoredPosition = _c + new Vector2(x, y);
                _r[k].localRotation = Quaternion.Euler(0f, 0f, h * 360f + _t * (g > 0.5f ? 190f : -160f));
                var s = Mathf.Clamp01(t * 7f) * (0.85f + 0.3f * -depth);
                _r[k].localScale = new Vector3(s * Mathf.Lerp(0.35f, 1f, Mathf.Abs(Mathf.Cos(_t * 4f + h * 20f))), s, 1f);
                var c = _i[k].color; c.a = Mathf.Clamp01(t * 7f) * (1f - fly * fly); _i[k].color = c;
            }
        }
    }
}
