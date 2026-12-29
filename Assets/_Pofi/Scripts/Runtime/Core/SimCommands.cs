#if POFI_SIM
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pofi.Core
{
    /// <summary>
    /// Yalnız Mac'teki iPhone ve Android benzetiminde derlenir (ios.yml ve ci.yml "sim" → BuildScript POFI_SIM): uygulamanın belge klasöründeki pofi_cmd.txt dosyasına yazılan
    /// <see cref="DebugCommands"/> satırlarını sırayla çalıştırır, sonucu günlüğe yazar. Telefona giden sürümde bu dosya yoktur.
    /// </summary>
    public sealed class SimCommands : MonoBehaviour
    {
        private string _path; private float _next, _t0; private int _frames; private float _worst;

        private void Start()
        {
#if UNITY_6000_0_OR_NEWER
            Debug.developerConsoleEnabled = false;
#endif
            _path = Path.Combine(Application.persistentDataPath, "pofi_cmd.txt"); _t0 = Time.realtimeSinceStartup; Debug.Log("[PofiSim] hazır " + _path + " · " + SystemInfo.graphicsDeviceType + " · " + SystemInfo.deviceModel);
        }

        private void Update()
        {
            _frames++; _worst = Mathf.Max(_worst, Time.unscaledDeltaTime);
            if (Time.realtimeSinceStartup < _next) return; _next = Time.realtimeSinceStartup + 0.1f;
            if (!File.Exists(_path)) return;
            string[] lines; try { lines = File.ReadAllLines(_path); File.Delete(_path); } catch (IOException) { return; }
            foreach (var l in lines)
            {
                var c = l.Trim(); if (c.Length == 0) continue;
                if (c == "fps") { var s = Time.realtimeSinceStartup - _t0; Debug.Log($"[PofiSim] fps {_frames / Mathf.Max(s, 0.01f):0.0} · en uzun kare {_worst * 1000f:0} ms"); _frames = 0; _worst = 0f; _t0 = Time.realtimeSinceStartup; continue; }
                Debug.Log("[PofiSim] > " + c);
                if (c == "buttons") { Debug.Log(ButtonTour.List()); continue; }
                if (c.StartsWith("press ")) { Debug.Log("[düğme] bas " + ButtonTour.Press(c.Substring(6))); continue; }
                if (c == "scroll") { Debug.Log("[kaydır] " + ButtonTour.Scroll()); continue; }
                if (c == "save") { Dump(); continue; }
                if (c == "acik") { Debug.Log("[açık] " + Showing()); continue; }
                if (c.StartsWith("parmak ")) { StartCoroutine(ButtonTour.Finger(c.Substring(7))); continue; }
                if (SimStudio.Run(c, gameObject)) continue;      // mağaza çekimi: foto, kamera, oklar
                SendMessage("PofiDebug", c);
            }
        }

        /// <summary>
        /// Ekranda şu an ne var: sayfa, hikâye, oyun, mevsim ve üstte açılan her şey. Deneme betiği komuttan önceki ve sonraki satırı karşılaştırır: "komut kabul edildi"
        /// yetmez, sahnenin gerçekten açıldığı okunur (28 Aralık 2026: başlamayan oyunlar geçti sayılmıştı).
        /// </summary>
        private string Showing()
        {
            var app = GetComponent<GameBootstrap>(); if (app == null) app = FindAnyObjectByType<GameBootstrap>(); if (app == null) return "-";
            var s = new System.Text.StringBuilder(app.Page.ToString()); var play = UI.PlaySession.Current;
            s.Append(" | hikâye=").Append(UI.StoryPlayer.Playing).Append(" | oyun=").Append(play != null ? play.Debug("state") : "yok");
            s.Append(" | mevsim=").Append(Shader.GetGlobalFloat("_PofiAutumn").ToString("0.00")).Append('/').Append(Shader.GetGlobalFloat("_PofiSnow").ToString("0.00")).Append(" | üstte=");
            foreach (Transform t in app.Overlay.transform) if (t.gameObject.activeSelf) s.Append(t.name).Append(',');
            s.Append(" | ışık=").Append(FindAnyObjectByType<World.HolidayLights>() != null);
            s.Append(" | pencere="); foreach (var m in FindObjectsByType<UI.ModalMark>(FindObjectsSortMode.None)) s.Append(Read(m.transform));
            s.Append(" | kutlama="); foreach (var q in FindObjectsByType<UI.PartyQueue>(FindObjectsSortMode.None)) if (q.transform.childCount > 0) s.Append(Read(q.transform.GetChild(0)));
            s.Append(" | haber="); foreach (var b in FindObjectsByType<UI.InfoBar>(FindObjectsSortMode.None)) if (b.Showing) s.Append(Read(b.transform));
            return s.ToString();
        }

        /// <summary>Pencerede okunan ilk üç yazı (görünmeyenler sayılmaz): "[Keşif Teknesi; Tekne nereye gitsin?]".</summary>
        private static string Read(Transform root)
        {
            var s = new System.Text.StringBuilder("["); var n = 0;
            foreach (var t in root.GetComponentsInChildren<Text>())
            {
                if (n == 3) break; if (string.IsNullOrWhiteSpace(t.text) || t.color.a < 0.05f) continue; var alpha = 1f; for (var p = t.transform; p != null; p = p.parent) if (p.TryGetComponent<CanvasGroup>(out var g)) alpha *= g.alpha;
                if (alpha < 0.05f) continue; var x = t.text.Replace('\n', ' '); if (n++ > 0) s.Append("; "); s.Append(x.Length > 40 ? x.Substring(0, 40) : x);
            }
            return s.Append(']').ToString();
        }

        /// <summary>O anki kaydın tamamı belge klasörüne yazılır: deneme betiği önceki kayıtla karşılaştırıp dokunuşun ne yaptığını okur.</summary>
        private void Dump()
        {
            var app = GetComponent<GameBootstrap>(); if (app == null) app = FindAnyObjectByType<GameBootstrap>();
            var file = Path.Combine(Application.persistentDataPath, "pofi_kayit.json");
            File.WriteAllText(file, app == null || app.State == null ? "{}" : Logic.State.SaveCodec.Serialize(app.State, app.UtcNow));
            Debug.Log("[kayit] " + (app != null ? app.Page.ToString() : "-") + " " + file);
        }
    }

    /// <summary>
    /// Ekrandaki her düğmeyi parmak gibi basarak deneme (27 Aralık 2026, Oguz: "her bir özellik tetiklensin, atlanan yer olmasın"). Düğme, üstünde başka bir şey varsa
    /// gerçekten basılamaz: dokunuş olay sisteminden geçer. Betik: <c>tools/cihaz/dugmeler.py</c>.
    /// </summary>
    public static class ButtonTour
    {
        private const int Grid = 5;

        private sealed class Spot { public Component Target; public string Path, Title; public Vector2 At; public string Kind; }

        public static string List()
        {
            var s = new System.Text.StringBuilder(); var n = 0;
            foreach (var x in Find()) s.Append("\n[düğme] ").Append(n++).Append(" | ").Append(x.Kind).Append(" | ").Append(x.Path).Append(" | ").Append(x.Title).Append(" | ").Append((int)x.At.x).Append(' ').Append((int)x.At.y);
            return "[düğme] toplam " + n + s;
        }

        /// <summary>press 3 (sıra) ya da press Kart/Al (yolun sonu) ya da press "Yazı".</summary>
        public static string Press(string arg)
        {
            var all = Find(); Spot hit = null;
            if (int.TryParse(arg, out var i)) hit = i >= 0 && i < all.Count ? all[i] : null;
            else foreach (var x in all) if (x.Path == arg || x.Path.EndsWith("/" + arg) || x.Title == arg) { hit = x; break; }
            if (hit == null) return "yok: " + arg;
            var events = EventSystem.current; var data = new PointerEventData(events) { position = hit.At, pressPosition = hit.At, button = PointerEventData.InputButton.Left, clickCount = 1, eligibleForClick = true };
            var hits = new List<RaycastResult>(); events.RaycastAll(data, hits); if (hits.Count == 0) return "boş: " + hit.Path;
            data.pointerCurrentRaycast = data.pointerPressRaycast = hits[0]; var top = hits[0].gameObject;
            var click = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top); var down = ExecuteEvents.ExecuteHierarchy(top, data, ExecuteEvents.pointerDownHandler);
            data.pointerPress = down != null ? down : click; if (down != null) ExecuteEvents.Execute(down, data, ExecuteEvents.pointerUpHandler);
            if (click != null) ExecuteEvents.Execute(click, data, ExecuteEvents.pointerClickHandler);
            return hit.Path + " | " + hit.Title + (click == null ? " | dokunuş alan yok" : "");
        }

        /// <summary>parmak x0 y0 x1 y1 sn: ekran oranlarıyla basar, sürükler, o kadar saniye tutar, bırakır (yürütme yeri, sürükleyip besleme). Dokunuş olay sisteminden geçer.</summary>
        public static System.Collections.IEnumerator Finger(string arg)
        {
            var a = arg.Split(' '); var v = new float[5]; var ci = System.Globalization.CultureInfo.InvariantCulture;
            for (var i = 0; i < 5; i++) if (i >= a.Length || !float.TryParse(a[i], System.Globalization.NumberStyles.Float, ci, out v[i])) { Debug.Log("[parmak] yazım: parmak x0 y0 x1 y1 sn"); yield break; }
            var from = new Vector2(v[0] * Screen.width, v[1] * Screen.height); var to = new Vector2(v[2] * Screen.width, v[3] * Screen.height); var events = EventSystem.current; if (events == null) yield break;
            var data = new PointerEventData(events) { pointerId = 7, position = from, pressPosition = from, button = PointerEventData.InputButton.Left, clickCount = 1, eligibleForClick = true, useDragThreshold = false };
            var hits = new List<RaycastResult>(); events.RaycastAll(data, hits); 
            if (hits.Count == 0)
            {
                if (Object.FindAnyObjectByType<Screens.MapScreen>() == null) { Debug.Log("[parmak] boş yer"); yield break; }
                for (float t = 0f, end = v[4] + 0.25f; t < end; t += Time.unscaledDeltaTime) { Screens.MapScreen.SimPos = Vector2.Lerp(from, to, t / 0.25f); yield return null; }
                Screens.MapScreen.SimPos = null; Debug.Log("[parmak] bitti ada"); yield break;
            }
            data.pointerCurrentRaycast = data.pointerPressRaycast = hits[0]; var top = hits[0].gameObject; var name = top.name; var down = ExecuteEvents.ExecuteHierarchy(top, data, ExecuteEvents.pointerDownHandler); var drag = ExecuteEvents.GetEventHandler<IDragHandler>(top);
            data.pointerPress = down; data.pointerDrag = drag; if (drag != null) { ExecuteEvents.Execute(drag, data, ExecuteEvents.beginDragHandler); data.dragging = true; }
            for (float t = 0f, end = v[4] + 0.25f; t < end; t += Time.unscaledDeltaTime)
            {
                var p = Vector2.Lerp(from, to, t / 0.25f); data.delta = p - data.position; data.position = p; if (drag != null && data.delta.sqrMagnitude > 0f) ExecuteEvents.Execute(drag, data, ExecuteEvents.dragHandler);
                yield return null;
            }
            if (down != null) ExecuteEvents.Execute(down, data, ExecuteEvents.pointerUpHandler); if (drag != null) ExecuteEvents.Execute(drag, data, ExecuteEvents.endDragHandler);
            Debug.Log("[parmak] bitti " + name);
        }

        /// <summary>En üstteki kayan listeyi bir ekran boyu ilerletir: "yol | devam", "yol | son" (yer kalmadı) ya da "yok".</summary>
        public static string Scroll()
        {
            var events = EventSystem.current; if (events == null) return "yok";
            var hits = new List<RaycastResult>(); var at = new PointerEventData(events); var c = new Vector3[4];
            foreach (var r in Object.FindObjectsByType<ScrollRect>(FindObjectsSortMode.None))
            {
                if (!r.isActiveAndEnabled || r.content == null) continue; var view = r.viewport != null ? r.viewport : (RectTransform)r.transform; var box = LayoutCheck.Box(view, c); if (box.width < 2f || box.height < 2f) continue;
                at.position = box.center; hits.Clear(); events.RaycastAll(at, hits); if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(r.transform)) continue;      // üstünde pencere var
                var tall = r.content.rect.height - view.rect.height; var wide = r.content.rect.width - view.rect.width; var down = r.vertical && tall > 2f; if (!down && !(r.horizontal && wide > 2f)) continue;
                r.StopMovement(); var was = down ? 1f - r.verticalNormalizedPosition : r.horizontalNormalizedPosition; var path = r.transform.parent != null ? r.transform.parent.name + "/" + r.name : r.name; if (was > 0.995f) return path + " | son";
                var to = Mathf.Min(1f, was + 0.8f * (down ? view.rect.height / tall : view.rect.width / wide)); if (down) r.verticalNormalizedPosition = 1f - to; else r.horizontalNormalizedPosition = to; return path + " | devam";
            }
            return "yok";
        }

        private static List<Spot> Find()
        {
            var list = new List<Spot>(); var events = EventSystem.current; if (events == null) return list;
            var hits = new List<RaycastResult>(); var at = new PointerEventData(events); var c = new Vector3[4];
            var all = new List<Component>(); foreach (var b in Object.FindObjectsByType<Button>(FindObjectsSortMode.None)) if (b.isActiveAndEnabled && b.interactable) all.Add(b);
            foreach (var d in Object.FindObjectsByType<UI.DragItem>(FindObjectsSortMode.None)) if (d.isActiveAndEnabled && d.GetComponent<Button>() == null) all.Add(d);
            foreach (var t in Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)) if (t.isActiveAndEnabled && t.interactable) all.Add(t);
            foreach (var b in all)
            {
                if (LayoutCheck.Alpha(b.transform) < 0.1f) continue; var r = LayoutCheck.Box((RectTransform)b.transform, c); if (r.width < 2f || r.height < 2f) continue;
                Vector2? spot = null; var best = float.MaxValue;
                for (var i = 0; i < Grid; i++)
                    for (var j = 0; j < Grid; j++)
                    {
                        var p = new Vector2(r.xMin + r.width * (i + 0.5f) / Grid, r.yMin + r.height * (j + 0.5f) / Grid); if (p.x < 0f || p.y < 0f || p.x > Screen.width || p.y > Screen.height) continue;
                        var d = (p - r.center).sqrMagnitude; if (d >= best) continue; at.position = p; hits.Clear(); events.RaycastAll(at, hits); if (hits.Count == 0) continue; var top = hits[0].gameObject;
                        var h = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top);
                        var inner = h != null && h != b.gameObject && h.transform.IsChildOf(b.transform);      // dokunuşu içindeki başka bir parça yutuyor (menü kartı): arka alan başka noktadan basılır
                        if (h == b.gameObject || (!inner && top.transform.IsChildOf(b.transform))) { spot = p; best = d; }
                    }
                if (spot != null) list.Add(new Spot { Target = b, Path = Full(b.transform), Title = LayoutCheck.Title(b), At = spot.Value, Kind = b.GetType().Name });
            }
            list.Sort((x, y) => { var k = string.CompareOrdinal(x.Path, y.Path); if (k == 0) k = y.At.y.CompareTo(x.At.y); return k != 0 ? k : x.At.x.CompareTo(y.At.x); });
            return list;
        }

        private static string Full(Transform t) { var s = t.name; for (var k = 0; k < 3 && t.parent != null && t.parent.GetComponent<Canvas>() == null; k++) { t = t.parent; s = t.name + "/" + s; } return s; }
    }
}
#endif
