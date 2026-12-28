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
                if (!Hears(b)) { bad.Add($"{Title(b)}: ölü düğme, dokunuşu duyan yüzeyi yok"); continue; }      // Güneş Taşı sayacı böyle günlerce çalışmadı: "tap" komutu düğmeyi doğrudan çağırdığı için görünmüyordu (29 Aralık 2026)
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
                var ink = Ink(t, c); if (ink.width < 2f || ink.yMax < 0f || ink.yMin > Screen.height) continue; var unit = Unit(t.rectTransform);
                // satırının kenarından taşan yazı (dar iPad kâğıdı, 27 Aralık 2026)
                var row = RowOf(t.transform); if (row != null) { var card = Box(row, c); if (ink.xMin < card.xMin + 6f * unit || ink.xMax > card.xMax - 6f * unit) bad.Add($"yazı kartından taşıyor: \"{Short(t.text)}\""); }
                // yanındaki simge ya da düğme yazının üstünde
                var home = t.transform.parent; if (home == null || t.GetComponentInParent<Button>() != null) continue;
                for (var i = 0; i < home.childCount; i++)
                {
                    var o = home.GetChild(i); if (o == t.transform || !o.gameObject.activeInHierarchy) continue; var im = o.GetComponent<Image>(); if (im == null || !im.enabled || im.sprite == null || im.color.a < 0.3f || Alpha(o) < 0.1f) continue;
                    var b = Box((RectTransform)o, c); if (im.preserveAspect && im.sprite.rect.height > 0f) { var k = im.sprite.rect.width / im.sprite.rect.height; var bw = Mathf.Min(b.width, b.height * k); var bh = Mathf.Min(b.height, b.width / k); b = new Rect(b.center.x - bw / 2f, b.center.y - bh / 2f, bw, bh); }
                    if (b.xMin <= ink.xMin + 4f * unit && b.xMax >= ink.xMax - 4f * unit) continue;      // yazının zemini
                    var x = Mathf.Min(b.xMax, ink.xMax) - Mathf.Max(b.xMin, ink.xMin); var y = Mathf.Min(b.yMax, ink.yMax) - Mathf.Max(b.yMin, ink.yMin);
                    if (x > 14f * unit && y > 14f * unit) bad.Add($"üst üste: \"{Short(t.text)}\" ile {o.name}");
                }
            }
            var s = new StringBuilder($"[yerleşim] {name} {Screen.width}x{Screen.height} {dpi:0} dpi · {n} düğme, {bad.Count} sorun");
            foreach (var x in bad) s.Append("\n[yerleşim]   ").Append(x);
            return s.ToString();
        }

        /// <summary>Düğmenin kendisinde ya da içinde, dokunuşu ona ileten bir çizim var mı?</summary>
        private static bool Hears(Button b)
        {
            foreach (var g in b.GetComponentsInChildren<Graphic>()) if (g.raycastTarget && g.isActiveAndEnabled && ExecuteEvents.GetEventHandler<IPointerClickHandler>(g.gameObject) == b.gameObject) return true;
            return false;
        }

        /// <summary>Yazının ekranda gerçekten kapladığı yer (kutusu değil).</summary>
        private static Rect Ink(Text t, Vector3[] c)
        {
            var v = t.cachedTextGenerator.verts; if (v.Count < 4) return default; Vector2 a = new Vector2(float.MaxValue, float.MaxValue), b = -a; var k = 1f / Mathf.Max(0.01f, t.pixelsPerUnit);
            for (var i = 0; i < v.Count; i++) { var p = (Vector2)v[i].position * k; if (i % 4 == 0 && i + 2 < v.Count && (v[i].position - v[i + 2].position).sqrMagnitude < 0.01f) { i += 3; continue; } a = Vector2.Min(a, p); b = Vector2.Max(b, p); }
            if (a.x > b.x) return default; var box = Box(t.rectTransform, c); var r = t.rectTransform.rect; if (r.width < 1f || r.height < 1f) return default; float sx = box.width / r.width, sy = box.height / r.height;
            return Rect.MinMaxRect(box.xMin + (a.x - r.xMin) * sx, box.yMin + (a.y - r.yMin) * sy, box.xMin + (b.x - r.xMin) * sx, box.yMin + (b.y - r.yMin) * sy);
        }

        private static float Unit(RectTransform rt) { var canvas = rt.GetComponentInParent<Canvas>(); return canvas != null ? canvas.rootCanvas.scaleFactor : 1f; }

        /// <summary>Yazının durduğu liste satırı (kayan listenin doğrudan çocuğu); listede değilse null.</summary>
        private static RectTransform RowOf(Transform t)
        {
            var list = t.GetComponentInParent<ScrollRect>(); if (list == null || list.content == null) return null;
            while (t != null && t.parent != list.content) t = t.parent;
            return t as RectTransform;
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
