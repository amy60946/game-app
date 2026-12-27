using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pofi.Core
{
    /// <summary>
    /// Yerleşim denetimi (26 Aralık 2026; <c>PofiDebug layout</c>): açık ekrandaki her düğme parmak gibi yoklanır. Yalnız ölçer, hiçbir şeyi değiştirmez.
    /// Üç soru: düğmenin üstünü başka bir şey örtüyor mu, parmağa göre küçük mü (<see cref="Finger"/> mm altı), ekranın dışına taşıyor mu; ayrıca kesilen yazı.
    /// Pencerenin arkasında kalan (bütünüyle örtülü) düğme sorun sayılmaz.
    /// </summary>
    public static class LayoutCheck
    {
        /// <summary>En küçük dokunma boyu (mm): iPhone'da 44 nokta ≈ 6,9 mm, Android'de 48 dp ≈ 7,6 mm.</summary>
        public const float Finger = 6.7f;
        private const int Grid = 7;

        public static string Run(string name)
        {
            var events = EventSystem.current; if (events == null) return "[yerleşim] olay sistemi yok";
            var dpi = UI.TouchRoom.Dpi; var bad = new List<string>(); var n = 0;
            var hits = new List<RaycastResult>(); var at = new PointerEventData(events); var c = new Vector3[4];
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (!b.isActiveAndEnabled || !b.interactable || Alpha(b.transform) < 0.1f) continue;
                var r = Box((RectTransform)b.transform, c); if (r.width < 2f || r.height < 2f) continue;
                int mine = 0, seen = 0, off = 0; string over = null;
                for (var i = 0; i < Grid; i++)
                    for (var j = 0; j < Grid; j++)
                    {
                        var p = new Vector2(r.xMin + r.width * (i + 0.5f) / Grid, r.yMin + r.height * (j + 0.5f) / Grid);
                        if (p.x < 0f || p.y < 0f || p.x > Screen.width || p.y > Screen.height) { off++; continue; }
                        at.position = p; hits.Clear(); events.RaycastAll(at, hits); if (hits.Count == 0) continue;
                        seen++; var top = hits[0].gameObject.transform;
                        if (top.IsChildOf(b.transform) || ExecuteEvents.GetEventHandler<IPointerClickHandler>(top.gameObject) == b.gameObject) mine++;
                        else over = Path(top);
                    }
                if (mine == 0) continue;                       // pencerenin arkasında ya da kaydırma alanının dışında
                n++; var who = Title(b);
                if (off > Grid) bad.Add($"{who}: %{off * 100 / (Grid * Grid)} ekran dışında");
                if (mine < seen * 0.8f) bad.Add($"{who}: %{(seen - mine) * 100 / seen} örtülü ({over})");
                float w = r.width, h = r.height; var g = UI.TouchRoom.Touched(b);      // görünmeyen dokunma payıyla (UI/TouchRoom)
                if (g != null && !(b.GetComponent<UI.Bleed>() != null)) { var gr = UI.TouchRoom.On(g.rectTransform); var k = gr.width / Mathf.Max(1f, g.rectTransform.rect.width); w = Mathf.Max(w, gr.width - (g.raycastPadding.x + g.raycastPadding.z) * k); h = Mathf.Max(h, gr.height - (g.raycastPadding.y + g.raycastPadding.w) * k); }
                var mm = Mathf.Min(w, h) / dpi * 25.4f; if (mm < Finger) bad.Add($"{who}: {mm:0.0} mm, parmağa küçük");
            }
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.1f || Alpha(t.transform) < 0.1f) continue;
                var r = Box(t.rectTransform, c); if (r.xMax < 0f || r.yMax < 0f || r.xMin > Screen.width || r.yMin > Screen.height) continue;
                var shown = t.cachedTextGenerator.characterCountVisible; var plain = t.supportRichText && t.text.IndexOf('<') >= 0 ? 0 : t.text.TrimEnd().Length;
                if (plain > 0 && shown > 0 && shown < plain) bad.Add($"yazı kesik: \"{Short(t.text)}\" ({shown}/{plain})");
            }
            var s = new StringBuilder($"[yerleşim] {name} {Screen.width}x{Screen.height} {dpi:0} dpi · {n} düğme, {bad.Count} sorun");
            foreach (var x in bad) s.Append("\n[yerleşim]   ").Append(x);
            return s.ToString();
        }

        internal static Rect Box(RectTransform rt, Vector3[] c)
        {
            rt.GetWorldCorners(c); var canvas = rt.GetComponentInParent<Canvas>(); var root = canvas != null ? canvas.rootCanvas : null;
            var cam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            Vector2 a = new Vector2(float.MaxValue, float.MaxValue), b = -a;
            foreach (var w in c) { var p = RectTransformUtility.WorldToScreenPoint(cam, w); a = Vector2.Min(a, p); b = Vector2.Max(b, p); }
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        internal static float Alpha(Transform t)
        {
            var a = 1f;
            for (; t != null; t = t.parent) { var g = t.GetComponent<CanvasGroup>(); if (g == null) continue; a *= g.alpha; if (g.ignoreParentGroups) break; }
            return a;
        }

        internal static string Title(Component b) { var t = b.GetComponentInChildren<Text>(); return t != null && !string.IsNullOrWhiteSpace(t.text) ? $"\"{Short(t.text)}\"" : Path(b.transform); }
        private static string Path(Transform t) => (t.parent != null ? t.parent.name + "/" : "") + t.name;
        private static string Short(string s) { s = s.Replace('\n', ' '); return s.Length > 36 ? s.Substring(0, 36) + "…" : s; }
    }
}
