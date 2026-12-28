using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Home;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Evi süsle (FR-ISL-3; 23 Aralık 2026'da sürükle bırak): oda üstten görünür, alttaki tepsiden eşya odaya sürüklenir, yerdeki hasır yuvalardan
    /// birine oturur. Yerleşmiş eşya sürüklenerek taşınır, dokununca döner, tepsiye bırakılınca kalkar. Soldaki boya kutuları duvarı boyar.
    /// </summary>
    public sealed class DecorateScreen : ScreenBase
    {
        private const float TrayH = 214f;
        private RectTransform _tray; private SpeechBubble _bubble; private int _page; private bool _tour; private Coach _coach; private RectTransform _firstItem;
        private readonly Dictionary<(int, int), Transform> _cells = new Dictionary<(int, int), Transform>(); private Transform _cellRoot, _ghost; private string _held; private bool _fromTray, _moved; private Vector2 _press; private (int, int)? _over; private int _finger = int.MinValue; private float _show;

        private bool Expanded => App.Levels.IsUnlocked("home_expansion", App.Level);
        private Transform Placed(string id) { var root = App.Stage.HomeItems == null ? null : App.Stage.HomeItems.Find(HomeProps.RootName); return root == null ? null : root.Find(id); }

        protected override void Build()
        {
            App.Stage.AllowDrag = false; App.Stage.SetRoom(true, App.State.HomePaint); App.Stage.ShowPet(App.Data.Pet(App.State.PetId), App.Growth, App.State.Inventory.Equipped.Values); App.Stage.Perform(new Vector3(0f, 0f, 0.1f), 180f, 0f);
            App.Stage.SetCamera(new Vector3(0f, 3.95f, -6.15f), 30f, 34f); Rebuild();
            var pad = Ui.Fill(Root, "Pad"); var im = pad.gameObject.AddComponent<Image>(); im.color = new Color(0f, 0f, 0f, 0f); var tp = pad.gameObject.AddComponent<TouchPad>(); tp.Down = Down; tp.Move = Move; tp.Up = Up;
            Header(T("decor.title")); _bubble = Bubble();
            _cellRoot = new GameObject("Cells").transform; _cellRoot.SetParent(App.Stage.transform, false); var (w, h) = HomeLayout.Size(Expanded);
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) if (!HomeLayout.IsPetCell(x, y, Expanded)) { var c = Craft.Put(_cellRoot, "decor_cell", Cell, null, false); c.localPosition = HomeProps.CellToLocal(x, y, Expanded) + Vector3.up * 0.03f; c.localScale = Vector3.zero; _cells[(x, y)] = c; }
            _tray = Ui.Rect(Root, "Tray", new Vector2(0.5f, 0f), new Vector2(100f, TrayH), Vector2.zero); _tray.anchorMin = new Vector2(0f, 0f); _tray.anchorMax = new Vector2(1f, 0f); _tray.pivot = new Vector2(0.5f, 0f); _tray.offsetMin = new Vector2(120f, 18f); _tray.offsetMax = new Vector2(-120f, 18f + TrayH); var bg = _tray.gameObject.AddComponent<Image>(); InfoBar.Paper(bg);
            BottomStack.Floor = TrayH + 26f; Paints(); NavBar(AppPage.Home);
            _tour = Hints.On(App.State) && FeatureTours.DecorPending(App.State, id => App.Levels.IsUnlocked(id, App.Level)); if (!_tour) _bubble.Say(T("decor.hint"), 5f); Fill();
        }

        private static void Cell(Craft c)
        {
            c.With("#FFF2CC", Craft.Weave, 1.05f, 0.35f).Push(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Ring(0.36f, 0.022f, 30, 5).Pop(); for (var i = 0; i < 4; i++) { var t = (45f + 90f * i) * Mathf.Deg2Rad; c.With("#FFC95E", Craft.Paint, 1.05f, 0.35f).Push(new Vector3(Mathf.Cos(t) * 0.36f, 0.01f, Mathf.Sin(t) * 0.36f)).Ball(new Vector3(0.05f, 0.022f, 0.05f), 10, 5).Pop(); }
        }

        /// <summary>Solda boya kutuları: duvarın lambrisi o renge boyanır (ücretsiz, geri alınır).</summary>
        private void Paints()
        {
            var marks = new GameObject[HomeSet.Paints.Length]; void Mark() { for (var j = 0; j < marks.Length; j++) if (marks[j] != null) marks[j].SetActive(j == Mathf.Clamp(App.State.HomePaint, 0, marks.Length - 1)); }      // hangi rengin seçili olduğu görünür
            for (var i = 0; i < HomeSet.Paints.Length; i++)
            {
                var k = i; var b = Candy.Round(Root, Theme.Hex(HomeSet.Paints[i][1]), null, 102f, new Vector2(0f, 0.5f), new Vector2(82f + 112f * (i % 2), 148f - 112f * (i / 2)), null); Ui.Panel(Ui.Rect(b.transform, "Paint", new Vector2(0.5f, 0.5f), new Vector2(70f, 70f)), Theme.Hex(HomeSet.Paints[i][1]), 35f).raycastTarget = false;
                marks[i] = Ui.IconImage(b.transform, "ui_check", new Vector2(0.5f, 0.5f), 50f).gameObject; foreach (var g in marks[i].GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                b.onClick.AddListener(() => { if (App.State.HomePaint == k) return; App.State.HomePaint = k; Mark(); App.Stage.SetRoom(true, k); App.Save(); Audio.Sfx.Play(Audio.SfxKind.Splash); Bump.Play(b.transform, 0.3f); RealAssets.Play(App.Stage.Pet, "happy"); });
            }
            Mark(); Candy.Ribbon(Root, T("decor.paint"), new Vector2(0f, 0.5f), new Vector2(138f, 240f), 60f, 26);
        }

        private void Rebuild() => App.Stage.SetHomeItems(App.State.Home, Expanded);
        private void Fill()
        {
            Ui.Clear(_tray); _firstItem = null; var free = HomeLayout.Unplaced(App.State, App.Data); if (free.Count == 0) { Ui.Label(_tray, T("decor.none"), Th.Font(34), InfoBar.Ink, new Vector2(0.5f, 0.5f), new Vector2(760f, 150f), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(-170f, 0f)); Candy.Pill(_tray, Candy.Green, T("wardrobe.to_shop"), new Vector2(0.5f, 0.5f), new Vector2(300f, 100f), new Vector2(400f, 0f), () => App.Open(AppPage.Shop), null, 34); Tour(); return; }
            var width = ((RectTransform)Root).rect.width - 240f; const float cell = 168f; var per = Mathf.Max(3, Mathf.FloorToInt((width - 200f) / cell)); var pages = (free.Count + per - 1) / per; _page = Mathf.Clamp(_page, 0, pages - 1); var shown = free.Skip(_page * per).Take(per).ToList();
            for (var i = 0; i < shown.Count; i++)
            {
                var it = shown[i]; var r = Ui.Rect(_tray, it.Id, new Vector2(0.5f, 0.5f), new Vector2(150f, 176f), new Vector2((i - (shown.Count - 1) * 0.5f) * cell, 0f)); var hit = r.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0.004f); Ui.IconImage(r, it.Id, new Vector2(0.5f, 0.63f), 118f);
                var label = Ui.Label(r, it.Name, Th.Font(22), InfoBar.Ink, new Vector2(0.5f, 0.13f), new Vector2(162f, 58f), FontStyle.Bold); label.lineSpacing = 0.82f; label.resizeTextForBestFit = true; label.resizeTextMinSize = 19; label.resizeTextMaxSize = Th.Font(22); label.raycastTarget = false;
                var d = r.gameObject.AddComponent<DragItem>(); d.Layer = Root; d.Dragging = pos => { if (_held == null) Grab(it.Id, true); if (_held == it.Id && _fromTray) Carry(pos); }; d.Cancelled = () => { if (_held == it.Id && _fromTray) Drop(); }; d.Dropped = pos => { if (_held == it.Id) Release(pos); return true; }; d.Tapped = () => _bubble.Say(T("decor.drag_it"), 4f); if (i == 0) _firstItem = r;
            }
            if (pages > 1) { if (_page > 0) Candy.Round(_tray, Candy.Blue, "ui_next", 86f, new Vector2(0f, 0.5f), new Vector2(56f, 0f), () => { _page--; Fill(); }).transform.localRotation = Quaternion.Euler(0f, 0f, 180f); if (_page < pages - 1) Candy.Round(_tray, Candy.Blue, "ui_next", 86f, new Vector2(1f, 0.5f), new Vector2(-56f, 0f), () => { _page++; Fill(); }); }
            Tour();
        }

        // ------------------------------------------------------------------ sürükleme

        private void Down(int id, Vector2 pos)
        {
            if (_held != null) return; string best = null; var d = Screen.height * 0.12f; foreach (var p in App.State.Home) { var t = Placed(p.ItemId); if (t == null) continue; var k = Vector2.Distance(pos, App.Stage.Camera.WorldToScreenPoint(t.position + Vector3.up * 0.35f)); if (k < d) { d = k; best = p.ItemId; } }
            if (best == null) { if (App.Stage.PetHit(pos)) App.Stage.Hop(); return; } _finger = id; _press = pos; _moved = false; Grab(best, false);
        }
        private void Move(int id, Vector2 pos) { if (id != _finger || _held == null) return; if (!_moved && (pos - _press).magnitude > Screen.height * 0.025f) _moved = true; if (_moved) Carry(pos); }
        private void Up(int id, Vector2 pos)
        {
            if (id != _finger || _held == null) return; _finger = int.MinValue; if (_moved) { Release(pos); return; }
            HomeLayout.Rotate(App.State, _held); var turned = _held; Drop(); Audio.Sfx.Play(Audio.SfxKind.Pop); App.Save(); Rebuild(); var t = Placed(turned); if (t != null) Bump.Play(t, 0.12f);
        }

        private void Grab(string id, bool tray)
        {
            _held = id; _fromTray = tray; _over = null; if (_coach != null) { _coach.Done(); _coach = null; } _ghost = tray ? new GameObject("Held").transform : Placed(id);
            if (tray) { _ghost.SetParent(App.Stage.transform, false); if (HomeCraft.Build(id, _ghost) == null) RealAssets.ItemFootprint(id, _ghost, 1f, 180f); _moved = true; } Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
        }

        private void Carry(Vector2 pos)
        {
            if (_ghost == null) return; var ray = App.Stage.Camera.ScreenPointToRay(pos + Vector2.up * Screen.height * 0.03f); if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var k) == false) return; var w = ray.GetPoint(k); w.x = Mathf.Clamp(w.x, -3.2f, 3.2f); w.z = Mathf.Clamp(w.z, -2.4f, 2.6f);
            _over = null; var best = 0.75f; foreach (var c in _cells) { var at = HomeLayout.At(App.State, c.Key.Item1, c.Key.Item2); if (at != null && at.ItemId != _held) continue; var d = new Vector2(c.Value.position.x - w.x, c.Value.position.z - w.z).magnitude; if (d < best) { best = d; _over = c.Key; } }
            if (OverTray(pos)) _over = null; _ghost.position = Vector3.Lerp(_ghost.position, w + Vector3.up * 0.22f, 0.6f);
        }
        private bool OverTray(Vector2 pos) => RectTransformUtility.RectangleContainsScreenPoint(_tray, pos, null);

        private void Release(Vector2 pos)
        {
            Carry(pos); var id = _held; var ok = false; var first = false;      // hedef son hareketten değil, bırakılan yerden
            if (_over.HasValue && !OverTray(pos))
            {
                var (x, y) = _over.Value; var r = _fromTray ? HomeLayout.Place(App.State, App.Data.Item(id), x, y, Expanded) : HomeLayout.Move(App.State, id, x, y, Expanded); ok = r == PlaceResult.Ok; first = ok && _fromTray;
            }
            else if (!_fromTray && OverTray(pos)) { HomeLayout.Remove(App.State, id); ok = true; }
            Drop(); Rebuild(); if (!ok) { Fill(); return; } App.Save(); Audio.Sfx.Play(first ? Audio.SfxKind.Success : Audio.SfxKind.Pop); Audio.Haptics.Light(); var t = Placed(id); if (t != null) { Bump.Play(t, 0.16f); if (first) Puff.Dust(t.position + Vector3.up * 0.1f, 0.6f, false); }
            if (first)
            {
                App.Stage.Hop(); App.RecordActivity("home_tidied");
                if (_tour) { _tour = false; FeatureTours.Mark(App.State, FeatureTours.DecorDone); App.Save(); _bubble.Say(T("decor.tour_done"), 6f); Audio.Voice.Say(T("decor.tour_done")); }
            }
            Fill();
        }
        private void Drop() { if (_fromTray && _ghost != null) Destroy(_ghost.gameObject); _ghost = null; _held = null; _over = null; }

        private void Update()
        {
            // yuvalar yalnız bir eşya eldeyken görünür; altındaki büyür
            _show = Mathf.MoveTowards(_show, _held != null && _moved ? 1f : 0f, Time.deltaTime * 5f); foreach (var c in _cells) { var at = HomeLayout.At(App.State, c.Key.Item1, c.Key.Item2); var free = at == null || at.ItemId == _held; var s = free ? _show * (_over.HasValue && _over.Value.Equals(c.Key) ? 1.28f + 0.05f * Mathf.Sin(Time.time * 7f) : 0.82f) : 0f; c.Value.localScale = Vector3.Lerp(c.Value.localScale, Vector3.one * s, 1f - Mathf.Exp(-14f * Time.deltaTime)); }
        }

        /// <summary>İlk süsleme (Moyo Oyun 12): el tepsideki eşyayı odadaki boş yuvaya taşır.</summary>
        private void Tour()
        {
            if (_coach != null) { _coach.Done(); _coach = null; } if (!_tour) return; if (_firstItem == null) { _bubble.Say(T("decor.tour_none"), 6f); return; }
            var it = _firstItem; Transform to = null; var best = float.MaxValue; foreach (var c in _cells) if (HomeLayout.At(App.State, c.Key.Item1, c.Key.Item2) == null) { var d = (c.Value.position - new Vector3(-1.4f, 0f, 0.4f)).sqrMagnitude; if (d < best) { best = d; to = c.Value; } } if (to == null) return; var cam = App.Stage.Camera; var target = to.position;
            _coach = Coach.Show(Root, "tour_decor_place", T("decor.tour_pick"), TipGesture.Drag, () => RectTransformUtility.WorldToScreenPoint(null, it.position), () => cam.WorldToScreenPoint(target), 99, null, null, T("decor.tour_pick"), Ui.Icon(it.name)); Spotlight.ForDrag(_coach, () => RectTransformUtility.WorldToScreenPoint(null, it.position), () => cam.WorldToScreenPoint(target), 150f);
        }

        private void OnDisable() { if (_coach != null) _coach.Done(); if (_cellRoot != null) Destroy(_cellRoot.gameObject); if (_fromTray && _ghost != null) Destroy(_ghost.gameObject); if (App != null && App.Stage != null) App.Stage.EndPerform(); }
    }
}
