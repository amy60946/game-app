using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Oyun giriş kartının ortasındaki küçük canlı gösterim: el, oyunda yapılacak hareketi yapar; okumayan çocuk da bakınca anlar.
    /// Gezdir (el ardında araç, uğradığı şey zıplar), Dokun (sırayla), Tut (kısa: yakına, uzun: uzağa), Vuruş (fener halkaya inince), Yakala (düşen meyve sepete).
    /// </summary>
    public sealed class GestureDemo : MonoBehaviour
    {
        public enum Move { Sweep, Tap, Hold, Beat, Catch }

        private const float W = 800f, H = 262f, Loop = 4.2f;
        private Move _move; private RectTransform _hand, _runner, _grow; private RectTransform[] _at; private Image _ripple; private float _t0;

        public static GestureDemo Show(RectTransform box, Move move, Sprite runner, params (Sprite Art, Color Tint)[] targets)
        {
            var rt = Ui.Rect(box, "GestureDemo", new Vector2(0.5f, 0.46f), new Vector2(W, H)); var back = Ui.Panel(rt, new Color(0.42f, 0.27f, 0.12f, 0.13f), 34f); back.raycastTarget = false;
            var d = rt.gameObject.AddComponent<GestureDemo>(); d._move = move; d._t0 = Time.unscaledTime; var n = targets.Length; d._at = new RectTransform[n];
            if (move == Move.Beat) for (var i = 0; i < n; i++) Pic(rt, Ui.Icon("yer_davul") ?? GoldKit.Annulus, Spot(move, i, n), 128f, Color.white);      // boş çember değil, oyundaki davul
            for (var i = 0; i < n; i++) d._at[i] = Pic(rt, targets[i].Art, Spot(move, i, n), move == Move.Hold ? 128f : 96f, targets[i].Tint);
            if (move == Move.Hold) d._grow = Pic(rt, GoldKit.Annulus, Vector2.zero, 60f, new Color(1f, 0.80f, 0.25f, 0.95f));
            if (runner != null) d._runner = Pic(rt, runner, Vector2.zero, move == Move.Catch ? 142f : 112f, Color.white); if (runner != null && move == Move.Hold) d._runner.SetSiblingIndex(d._at[0].GetSiblingIndex());
            var rip = Pic(rt, GoldKit.Annulus, Vector2.zero, 90f, new Color(1f, 0.85f, 0.35f, 0f)); d._ripple = rip.GetComponent<Image>();
            d._hand = Pic(rt, Ui.Icon("ui_hand"), Vector2.zero, 108f, Color.white); d._hand.pivot = new Vector2(0.24f, 0.92f); d.Update(); return d;
        }

        private static RectTransform Pic(Transform p, Sprite s, Vector2 at, float size, Color tint)
        {
            var rt = Ui.Rect(p, "pic", new Vector2(0.5f, 0.5f), new Vector2(size, size), at); var im = rt.gameObject.AddComponent<Image>(); im.sprite = s; im.color = s != null ? tint : Color.clear; im.preserveAspect = true; im.raycastTarget = false; return rt;
        }

        private static Vector2 Spot(Move m, int i, int n)
        {
            var u = n > 1 ? i / (n - 1f) : 0.5f;
            switch (m)
            {
                case Move.Sweep: return new Vector2(Mathf.Lerp(-150f, 300f, u), i % 2 == 0 ? 44f : -44f);
                case Move.Hold: return new Vector2(i == 0 ? -270f : i == 1 ? -70f : 262f, i == 0 ? -62f : i == 1 ? -40f : 6f);
                case Move.Beat: return new Vector2(Mathf.Lerp(-240f, 240f, u), -62f);
                case Move.Catch: return new Vector2(Mathf.Lerp(-250f, 250f, u), 74f);
                default: return new Vector2(Mathf.Lerp(-230f, 230f, u), 10f);
            }
        }

        private void Update()
        {
            var t = Theme.ReduceMotion ? 0.4f : Mathf.Repeat((Time.unscaledTime - _t0) / Loop, 1f); var n = _at.Length; var ripple = 0f; var at = Vector2.zero;
            switch (_move)
            {
                case Move.Sweep:
                {
                    var x = Mathf.Lerp(-330f, 340f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.82f))); at = new Vector2(x, Wave(x)); var near = 0f;
                    for (var i = 0; i < n; i++) { var s = Spot(_move, i, n); near = Mathf.Max(near, Pop(i, (x - s.x) / 670f)); }
                    if (_runner != null) { _runner.anchoredPosition = at; _runner.localRotation = Quaternion.Euler(0f, 0f, (Wave(x + 20f) - Wave(x)) * 0.7f); }
                    ripple = near; Hand(at + new Vector2(26f, -30f), 1f, t); break;
                }
                case Move.Tap:
                {
                    var f = t / 0.88f * n; var i0 = Mathf.Clamp((int)f, 0, n - 1); var k = Mathf.Clamp01(f - i0); var from = i0 == 0 ? new Vector2(-330f, -60f) : Spot(_move, i0 - 1, n); at = Vector2.Lerp(from, Spot(_move, i0, n), Mathf.SmoothStep(0f, 1f, k / 0.55f)); var press = Bump01((k - 0.55f) / 0.3f);
                    for (var i = 0; i < n; i++) Pop(i, (f - i - 0.62f) * 0.16f, false); ripple = Mathf.Clamp01((k - 0.62f) / 0.38f); if (k < 0.62f) ripple = 0f; Hand(at + new Vector2(4f, -8f), 1f - 0.16f * press, t); break;
                }
                case Move.Hold:
                {
                    // kısa dokunuş: yakındaki taşa; basılı tutup bırakma: uzaktakine
                    Vector2 up = new Vector2(0f, 60f), a = Spot(_move, 0, n) + up, b = Spot(_move, 1, n) + up, c = Spot(_move, 2, n) + up; var p = a; var press = 0f; var charge = 0f;
                    if (t < 0.12f) press = Bump01((t - 0.04f) / 0.08f); else if (t < 0.28f) p = Hop(a, b, (t - 0.12f) / 0.16f, 46f); else if (t < 0.36f) p = b; else if (t < 0.64f) { p = b; press = 1f; charge = (t - 0.36f) / 0.28f; } else if (t < 0.84f) p = Hop(b, c, (t - 0.64f) / 0.20f, 92f); else p = c;
                    if (_runner != null) { _runner.anchoredPosition = p; _runner.localScale = new Vector3(1f + 0.12f * charge, 1f - 0.16f * charge, 1f); }
                    var hand = new Vector2(70f, -44f); _grow.anchoredPosition = hand + new Vector2(-4f, 8f); _grow.sizeDelta = Vector2.one * Mathf.Lerp(46f, 128f, charge); _grow.GetComponent<Image>().color = new Color(1f, 0.80f, 0.25f, charge > 0f ? 0.95f : press * 0.6f); Hand(hand, 1f - 0.16f * press, t); break;
                }
                case Move.Beat:
                {
                    var f = t / 0.9f * n; var press = 0f; var hx = Spot(_move, 0, n).x;
                    for (var i = 0; i < n; i++)
                    {
                        var k = f - i; var s = Spot(_move, i, n); var fall = Mathf.Clamp01(k / 0.72f); _at[i].anchoredPosition = new Vector2(s.x, Mathf.Lerp(118f, s.y, fall)); var burst = Mathf.Clamp01((k - 0.72f) / 0.28f);
                        _at[i].localScale = Vector3.one * (1f + 0.55f * burst); Alpha(_at[i], k < 0f ? 0f : Mathf.Min(1f, k * 6f) * (1f - burst)); if (k >= 0f && k < 1f) { hx = Mathf.Lerp(i == 0 ? s.x : Spot(_move, i - 1, n).x, s.x, Mathf.SmoothStep(0f, 1f, k / 0.5f)); press = Bump01((k - 0.62f) / 0.24f); ripple = burst; at = s; } else if (k >= 1f) hx = s.x;
                    }
                    Hand(new Vector2(hx + 4f, -66f), 1f - 0.16f * press, t); break;
                }
                default:
                {
                    var f = t / 0.92f * n; var i0 = Mathf.Clamp((int)f, 0, n - 1); var k = Mathf.Clamp01(f - i0); var x = Mathf.Lerp(i0 == 0 ? 0f : Spot(_move, i0 - 1, n).x, Spot(_move, i0, n).x, Mathf.SmoothStep(0f, 1f, k / 0.6f)); at = new Vector2(x, -58f);
                    for (var i = 0; i < n; i++) { var g = f - i; var s = Spot(_move, i, n); var fall = Mathf.Clamp01((g - 0.25f) / 0.6f); _at[i].anchoredPosition = new Vector2(s.x + (g > 0f && g < 0.25f ? Mathf.Sin(g * 90f) * 5f : 0f), Mathf.Lerp(s.y, -40f, fall * fall)); Alpha(_at[i], g > 0.88f ? 0f : 1f); }
                    if (_runner != null) { _runner.anchoredPosition = at; var c = Bump01((k - 0.82f) / 0.18f); _runner.localScale = new Vector3(1f + 0.10f * c, 1f - 0.10f * c, 1f); } ripple = 0f; Hand(at + new Vector2(20f, -14f), 1f, t); break;
                }
            }
            var rr = (RectTransform)_ripple.transform; rr.anchoredPosition = at; rr.sizeDelta = Vector2.one * Mathf.Lerp(70f, 168f, ripple); _ripple.color = new Color(1f, 0.85f, 0.35f, ripple > 0f && ripple < 1f ? (1f - ripple) * 0.9f : 0f);
        }

        private void Hand(Vector2 at, float scale, float t) { _hand.anchoredPosition = at; _hand.localScale = Vector3.one * scale; Alpha(_hand, Theme.ReduceMotion ? 1f : Mathf.Clamp01(Mathf.Min(t * 14f, (1f - t) * 12f))); }
        /// <summary>Uğranan şey zıplar; <paramref name="since"/> uğrama anından beri geçen pay. Dönen: halka için 0..1.</summary>
        private float Pop(int i, float since, bool shrink = true)
        {
            var k = Mathf.Clamp01(since / 0.13f); _at[i].localScale = Vector3.one * (since <= 0f ? 1f : 1f + 0.32f * Mathf.Sin(k * Mathf.PI) + (shrink ? 0.06f * k : 0f)); return since > 0f && k < 1f ? k : 0f;
        }
        private static Vector2 Hop(Vector2 a, Vector2 b, float k, float h) => Vector2.Lerp(a, b, k) + Vector2.up * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * h;
        private static float Wave(float x) => 44f * Mathf.Cos((x + 150f) / 225f * Mathf.PI);
        private static float Bump01(float k) => k <= 0f || k >= 1f ? 0f : Mathf.Sin(k * Mathf.PI);
        private static void Alpha(RectTransform rt, float a) { var im = rt.GetComponent<Image>(); var c = im.color; c.a = a; im.color = c; }
    }
}
