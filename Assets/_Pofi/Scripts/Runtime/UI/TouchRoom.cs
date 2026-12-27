using System.Collections.Generic;
using Pofi.Logic.App;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Ekrandaki küçük düğmelere görünmeyen dokunma payı verir (<see cref="TouchArea"/>, testli); görünüş ve yerleşim değişmez.
    /// Yeni düğmeler saniyede üç kez aranır, yerine oturan düğmenin payı bir kez hesaplanır.
    /// </summary>
    public sealed class TouchRoom : MonoBehaviour
    {
        private sealed class One { public Rect At; public int Seen; public bool Done; }

        private readonly Dictionary<int, One> _seen = new Dictionary<int, One>();
        private readonly List<Graphic> _padded = new List<Graphic>();      // pay verilenler; kapalı menüdekiler de (ekran boyu değişince hepsi sıfırlanır)
        private readonly List<(Button B, Graphic G, Rect R)> _now = new List<(Button, Graphic, Rect)>();
        private readonly List<TouchArea.Box> _others = new List<TouchArea.Box>();
        private readonly HashSet<int> _live = new HashSet<int>(); private readonly List<int> _gone = new List<int>();
        private static Selectable[] _all = new Selectable[128]; private static readonly Vector3[] C = new Vector3[4]; private float _next; private Vector2Int _screen;

        /// <summary>Ekranın gerçek inç başına noktası; benzetimdeki iPhone 326 der, telefonunki 460.</summary>
        public static float Dpi
        {
            get
            {
                float d = Screen.dpi, w = Mathf.Max(Screen.width, Screen.height), h = Mathf.Min(Screen.width, Screen.height); if (d < 1f) d = 326f;
                return Application.platform == RuntimePlatform.IPhonePlayer && w / h > 1.9f && h > 1000f ? Mathf.Max(d, 456f) : d;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < _next) return; _next = Time.unscaledTime + 0.34f; Scan();
        }

        private void Scan()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen != _screen) { _screen = screen; foreach (var g in _padded) if (g != null) g.raycastPadding = Vector4.zero; _padded.Clear(); foreach (var o in _seen.Values) { o.Done = false; o.Seen = 0; } }      // katlanan telefon, pencere boyu
            if (Selectable.allSelectableCount > _all.Length) _all = new Selectable[Selectable.allSelectableCount * 2];
            var n = Selectable.AllSelectablesNoAlloc(_all); _live.Clear(); var fresh = false;
            for (var i = 0; i < n; i++) { var id = _all[i].GetInstanceID(); _live.Add(id); if (!_seen.TryGetValue(id, out var o)) { _seen[id] = new One(); fresh = true; } else if (!o.Done) fresh = true; }
            if (_seen.Count > _live.Count) { _gone.Clear(); foreach (var k in _seen.Keys) if (!_live.Contains(k)) _gone.Add(k); foreach (var k in _gone) _seen.Remove(k); _padded.RemoveAll(g => g == null); }
            if (!fresh) { System.Array.Clear(_all, 0, n); return; }
            _now.Clear(); for (var i = 0; i < n; i++) if (_all[i] is Button b && Touched(b) is Graphic g) _now.Add((b, g, On(g.rectTransform)));
            var want = Mathf.Min(TouchArea.Inch * Dpi, Screen.height * 0.12f);
            foreach (var (b, g, r) in _now)
            {
                if (!_seen.TryGetValue(b.GetInstanceID(), out var o) || o.Done) continue; o.Seen++;
                var still = o.Seen > 1 && (r.center - o.At.center).sqrMagnitude < 9f && Mathf.Abs(r.width - o.At.width) < 0.04f * r.width; o.At = r; if (!still && o.Seen < 9 || r.width < 2f || r.height < 2f) continue;
                o.Done = true; if (r.width >= want && r.height >= want || g.raycastPadding != Vector4.zero || g.GetComponent<Bleed>() != null) continue;
                _others.Clear(); foreach (var q in _now) if (q.B != b) _others.Add(new TouchArea.Box(q.R.xMin, q.R.yMin, q.R.xMax, q.R.yMax));
                var p = TouchArea.Pad(new TouchArea.Box(r.xMin, r.yMin, r.xMax, r.yMax), _others, want); var k = g.rectTransform.rect.width / r.width; g.raycastPadding = new Vector4(-p.L * k, -p.B * k, -p.R * k, -p.T * k); _padded.Add(g);
            }
            System.Array.Clear(_all, 0, n); _now.Clear();
        }

        /// <summary>Dokunuşu alan yüz: düğmenin kendi görseli, yoksa ilk dokunulan çocuğu.</summary>
        public static Graphic Touched(Button b)
        {
            if (b == null) return null; if (b.targetGraphic != null && b.targetGraphic.raycastTarget && b.targetGraphic.isActiveAndEnabled) return b.targetGraphic;
            foreach (var g in b.GetComponentsInChildren<Graphic>()) if (g.raycastTarget && g.isActiveAndEnabled) return g; return null;
        }

        /// <summary>Ekrandaki dikdörtgeni (piksel).</summary>
        public static Rect On(RectTransform rt)
        {
            rt.GetWorldCorners(C); var canvas = rt.GetComponentInParent<Canvas>(); var root = canvas != null ? canvas.rootCanvas : null; var cam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            Vector2 a = new Vector2(float.MaxValue, float.MaxValue), b = -a; foreach (var w in C) { var p = RectTransformUtility.WorldToScreenPoint(cam, w); a = Vector2.Min(a, p); b = Vector2.Max(b, p); } return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }
    }
}
