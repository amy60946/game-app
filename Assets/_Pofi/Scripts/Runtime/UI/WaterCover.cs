using System;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>Suya dalma ve yüzeye çıkma geçişi (23 Aralık 2026): su ekranı alttan kaplar, baloncuklar yükselir; ekran değişir, su çekilir. Ekranlar arası katmanda yaşar.</summary>
    public sealed class WaterCover : MonoBehaviour
    {
        private const float In = 0.34f, Out = 0.75f; private static WaterCover _live; private RectTransform _rt; private Image _fill; private CanvasGroup _cg; private RectTransform[] _b; private float[] _x, _s, _v; private float _t; private int _wait; private Action _mid; private bool _up;
        public static bool Busy => _live != null;

        public static void Play(Transform layer, Color water, bool up, Action mid)
        {
            if (_live != null) return; var rt = Ui.Fill(layer, "WaterCover"); var w = rt.gameObject.AddComponent<WaterCover>(); _live = w; w._rt = rt; w._mid = mid; w._up = up; w._cg = rt.gameObject.AddComponent<CanvasGroup>(); w._fill = rt.gameObject.AddComponent<Image>(); w._fill.color = water; w._fill.raycastTarget = true;
            const int n = 26; w._b = new RectTransform[n]; w._x = new float[n]; w._s = new float[n]; w._v = new float[n]; var icon = Ui.Icon("toy_bubble"); for (var i = 0; i < n; i++) { w._x[i] = (i + 0.5f) / n + UnityEngine.Random.Range(-0.04f, 0.04f); w._s[i] = UnityEngine.Random.Range(60f, 210f); w._v[i] = UnityEngine.Random.Range(0.8f, 1.7f); var r = Ui.Rect(rt, "b", Vector2.zero, Vector2.one * w._s[i]); var im = r.gameObject.AddComponent<Image>(); im.sprite = icon; im.color = new Color(1f, 1f, 1f, 0.75f); im.raycastTarget = false; im.preserveAspect = true; w._b[i] = r; } w.Draw(); rt.SetAsLastSibling();
        }

        private void Update()
        {
            var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (_mid != null) { _t += dt; if (_t >= In) { var m = _mid; _mid = null; _wait = 4; _t = In; m(); } }
            else if (_wait > 0) _wait--;      // yeni ekranın ilk ağır kareleri suyun arkasında geçer
            else { _t += dt; if (_t >= In + Out) { Destroy(gameObject); return; } } Draw();
        }

        private void Draw()
        {
            var i = Mathf.Clamp01(_t / In); var o = Mathf.Clamp01((_t - In) / Out); _cg.alpha = Mathf.SmoothStep(0f, 1f, i) * (1f - Mathf.SmoothStep(0f, 1f, o)); _cg.blocksRaycasts = o < 0.6f; var life = _t / (In + Out); for (var k = 0; k < _b.Length; k++) { var y = -0.15f + life * _v[k] * (_up ? 1.5f : 1.2f) + 0.35f * ((k * 7) % 5) / 5f - 0.2f; _b[k].anchorMin = _b[k].anchorMax = new Vector2(_x[k] + 0.012f * Mathf.Sin(_t * 9f + k), y); }
        }

        private void OnDestroy() { if (_live == this) _live = null; }
    }
}
