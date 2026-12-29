using System;
using System.Collections;
using System.Collections.Generic;
using Pofi.Core;
using Pofi.Logic.App;
using Pofi.Logic.Home;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// "Evi topla" (23 Aralık 2026, kullanıcı: "sürükle bırak… çocuk becerisini kullansın"): odaya dağılmış oyuncak ve giysiler kendi sepetine,
    /// kitaplar boyuna uyan göze sürüklenir. Yanlış yere bırakılan şey yerine döner, nedeni söylenir; süre, puan, kaybetme yok. Çarpı her an kapatır.
    /// Kurallar <see cref="TidyRound"/> (testli). Bitince <c>done(true)</c>: evin göstergesi ve sayaç eskisi gibi işler.
    /// </summary>
    public sealed class TidySession : MonoBehaviour
    {
        public static TidySession Current { get; private set; }

        private sealed class Piece { public TidyThing T; public Transform Tr; public Vector3 Home; public Quaternion Rot; public bool Busy; }

        private GameBootstrap _app; private Camera _cam; private RectTransform _root; private Action<bool> _done; private Coach _coach; private TidyRound _round; private int[] _gaps;
        private readonly List<Piece> _pieces = new List<Piece>(); private readonly List<Image> _dots = new List<Image>(); private readonly Transform[] _homes = new Transform[3];
        private Transform _set; private Piece _held; private int _finger = int.MinValue, _placed; private float _idle, _said; private bool _ended, _finale;
        private static readonly Vector3 OktiAt = new Vector3(0.10f, 0f, 1.45f);

        private string T(string key) => _app.Loc.Get(key, _app.State.PetName);

        public static TidySession Begin(GameBootstrap app, Action<bool> done)
        {
            if (Current != null) Current.Finish(false);
            var s = new GameObject("TidySession").AddComponent<TidySession>(); Current = s; s._app = app; s._done = done; s._cam = app.Stage.Camera; s.Build(); return s;
        }

        private void Build()
        {
            _root = Ui.Fill(_app.Overlay.transform, "TidySession"); _root.SetAsFirstSibling(); var img = _root.gameObject.AddComponent<Image>(); img.color = new Color(0f, 0f, 0f, 0f);
            var pad = _root.gameObject.AddComponent<TouchPad>(); pad.Down = Down; pad.Move = Move; pad.Up = Up; Screens.ScreenBase.CloseButton(_root, () => Finish(_round != null && _round.Done));      // kutlama sürerken kapatılan toplama da sayılır
            var band = _app.Theme.Band; var level = band == Logic.Profile.AgeBand.K ? 0 : band == Logic.Profile.AgeBand.A ? 1 : band == Logic.Profile.AgeBand.B ? 2 : 3;
            var seed = _app.State.Counters.Totals.TryGetValue("home_tidied", out var n) ? (int)(n * 13 + 5) : 5; _round = new TidyRound(seed, level); _gaps = TidyRound.Gaps(seed, _round.Books);
            _set = new GameObject("Tidy").transform; _set.SetParent(_app.Stage.transform, false);
            // ön sıradaki ev eşyaları kenara çekilir, duvar dibindekiler yerinde kalır
            if (_app.Stage.HomeItems != null) foreach (Transform t in _app.Stage.HomeItems.GetComponentsInChildren<Transform>(true)) if (t.parent != null && t.parent.name == HomeProps.RootName && t.localPosition.z < 1.6f) t.gameObject.SetActive(false);
            var aspect = Mathf.Clamp(_cam.aspect, 1.25f, 2.2f); var wide = Mathf.Lerp(1.62f, 2.25f, Mathf.InverseLerp(1.33f, 1.9f, aspect));
            _app.Stage.Glide(new Vector3(0f, 2.75f, -6.1f), 17f, 34f, 0.7f); _app.Stage.Perform(OktiAt, 180f, 0f);
            _homes[(int)TidyKind.Toy] = HomeCraft.Basket(0, _set); _homes[(int)TidyKind.Toy].localPosition = new Vector3(-wide + 0.05f, 0f, 0.62f); _homes[(int)TidyKind.Cloth] = HomeCraft.Basket(1, _set); _homes[(int)TidyKind.Cloth].localPosition = new Vector3(-wide + 1.02f, 0f, 0.80f);
            _homes[(int)TidyKind.Book] = HomeCraft.Rack(_gaps, _set); _homes[(int)TidyKind.Book].localPosition = new Vector3(wide - 0.30f, 0f, 0.62f);
            foreach (var t in _round.Things)
            {
                var tr = HomeCraft.Thing(t.Kind, t.Look, _set); var lying = t.Kind == TidyKind.Book; var y = lying ? HomeCraft.BookWidth * 0.5f + 0.01f : t.Kind == TidyKind.Cloth ? 0.16f : 0.18f; if (t.Kind == TidyKind.Toy && t.Look == 3) y = 0.175f; if (t.Kind == TidyKind.Toy && t.Look == 1) y = 0.10f;
                var p = new Piece { T = t, Tr = tr, Home = new Vector3(t.X * wide * 0.92f, y, -1.35f + 0.82f * t.Z), Rot = lying ? Quaternion.Euler(0f, t.Yaw, 90f) : Quaternion.Euler(t.Kind == TidyKind.Cloth ? 38f : 0f, t.Yaw, 0f) }; tr.localPosition = p.Home; tr.localRotation = p.Rot; _pieces.Add(p);
            }
            Tray(); StartCoroutine(Enter());
        }

        private void Tray()
        {
            var n = _round.Things.Count; const float cell = 66f; var row = Ui.Rect(_root, "Tray", new Vector2(0.5f, 1f), new Vector2(n * cell + 56f, 92f), new Vector2(0f, -66f)); var bg = row.gameObject.AddComponent<Image>(); InfoBar.Paper(bg); bg.raycastTarget = false;
            for (var i = 0; i < n; i++) { var r = Ui.Rect(row, "D" + i, new Vector2(0f, 0.5f), new Vector2(54f, 54f), new Vector2(28f + cell * (i + 0.5f), 2f)); var im = r.gameObject.AddComponent<Image>(); im.sprite = GoldKit.Star; im.preserveAspect = true; im.raycastTarget = false; im.color = new Color(0.45f, 0.33f, 0.2f, 0.34f); _dots.Add(im); }
        }

        private IEnumerator Enter()
        {
            for (var t = 0f; t < 0.75f; t += Time.deltaTime) { var i = 0; foreach (var h in _homes) h.localScale = Vector3.one * Ease(t * 2f - 0.1f * i++); i = 0; foreach (var p in _pieces) p.Tr.localScale = Vector3.one * Ease(t * 2.4f - 0.3f - 0.07f * i++); yield return null; }
            foreach (var h in _homes) h.localScale = Vector3.one; foreach (var p in _pieces) p.Tr.localScale = Vector3.one; if (_app.State.SeenTips.Add("tidy_drag")) { _app.Save(); Hint(); }
        }
        private static float Ease(float k) { k = Mathf.Clamp01(k); return k <= 0f ? 0.001f : 1f + 2.02f * Mathf.Pow(k - 1f, 3f) + 1.02f * (k - 1f) * (k - 1f); }

        private Vector2 Screen01(Vector3 world) => _cam.WorldToScreenPoint(world);
        private Vector3 Goal(TidyThing t) => t.Kind == TidyKind.Book ? GapAt(Array.IndexOf(_gaps, t.Size)) : _homes[(int)t.Kind].position + Vector3.up * 0.48f;
        private Vector3 GapAt(int i) => _homes[(int)TidyKind.Book].position + new Vector3(HomeCraft.GapX(i, _gaps.Length), HomeCraft.GapFloor + HomeCraft.BookHeight(_gaps[i]) * 0.5f + 0.01f, -0.02f);

        private void Hint()
        {
            if (_coach != null) return; Piece p = null; foreach (var q in _pieces) if (!q.T.Placed && !q.Busy && (p == null || q.T.Kind != TidyKind.Book && p.T.Kind == TidyKind.Book)) p = q; if (p == null) return;
            var key = p.T.Kind == TidyKind.Book ? "tidy.tip_book" : "tidy.tip"; _coach = Coach.Show(_root, "tidy", T(key), TipGesture.Drag, () => Screen01(p.Tr.position), () => Screen01(Goal(p.T)), 99);
        }
        private void NoHint() { _idle = 0f; if (_coach != null) { _coach.Done(); _coach = null; } }

        private void Down(int id, Vector2 pos)
        {
            if (_held != null || _ended) return; NoHint(); Piece best = null; var d = Screen.height * 0.105f;
            foreach (var p in _pieces) if (!p.T.Placed && !p.Busy) { var k = Vector2.Distance(pos, Screen01(p.Tr.position)); if (k < d) { d = k; best = p; } }
            if (best == null) return; _held = best; _finger = id; Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light(); Move(id, pos);
        }

        private void Move(int id, Vector2 pos)
        {
            if (_held == null || id != _finger) return; var ray = _cam.ScreenPointToRay(pos + Vector2.up * Screen.height * 0.045f); var plane = new Plane(-_cam.transform.forward, new Vector3(0f, 0.55f, -0.15f));
            if (plane.Raycast(ray, out var k)) { var w = ray.GetPoint(k); w.y = Mathf.Max(0.16f, w.y); _held.Tr.position = Vector3.Lerp(_held.Tr.position, w, 0.65f); } _held.Tr.localRotation = Quaternion.Slerp(_held.Tr.localRotation, Quaternion.identity, 0.25f);
        }

        private void Up(int id, Vector2 pos)
        {
            if (_held == null || id != _finger) return; var p = _held; _held = null; _finger = int.MinValue; TidyKind? home = null; var gap = -1; var best = Screen.height * 0.15f; var at = pos + Vector2.up * Screen.height * 0.03f;
            foreach (TidyKind k in Enum.GetValues(typeof(TidyKind)))
            {
                if (k == TidyKind.Book) { for (var i = 0; i < _gaps.Length; i++) { var d = Vector2.Distance(at, Screen01(GapAt(i))); if (d < best && (p.T.Kind != TidyKind.Book || Free(i))) { best = d; home = k; gap = i; } } }
                else { var d = Vector2.Distance(at, Screen01(_homes[(int)k].position + Vector3.up * 0.30f)); if (d < best) { best = d; home = k; } }
            }
            switch (_round.Drop(p.T, home, gap < 0 ? -1 : _gaps[gap]))
            {
                case TidyDrop.Placed: StartCoroutine(Put(p, gap)); break;
                case TidyDrop.WrongHome: Say("tidy.wrong_home"); StartCoroutine(Back(p, true)); break;
                case TidyDrop.WrongGap: Say(_gaps[gap] < p.T.Size ? "tidy.gap_short" : "tidy.gap_tall"); StartCoroutine(Back(p, true)); break;
                default: StartCoroutine(Back(p, false)); break;
            }
        }
        private bool Free(int gap) { foreach (var q in _pieces) if (q.T.Kind == TidyKind.Book && q.T.Placed && q.T.Size == _gaps[gap]) return false; return true; }
        private void Say(string key) { if (Time.unscaledTime < _said) return; _said = Time.unscaledTime + 3.5f; Toast.Post(_app.Overlay.transform, _app.Theme, T(key)); }

        private IEnumerator Put(Piece p, int gap)
        {
            p.Busy = true; var book = p.T.Kind == TidyKind.Book; Vector3 from = p.Tr.position, to; var rot = p.Tr.rotation; Quaternion end;
            if (book) { to = GapAt(gap); end = Quaternion.identity; } else { var a = _placed * 2.4f; to = _homes[(int)p.T.Kind].position + new Vector3(Mathf.Cos(a) * 0.13f, 0.34f, Mathf.Sin(a) * 0.13f); end = Quaternion.Euler(20f * Mathf.Cos(a), a * 40f, 14f); }
            var up = book ? 0.08f : 0.42f; for (var t = 0f; t < 1f; t += Time.deltaTime / 0.34f) { p.Tr.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * up * Mathf.Sin(t * Mathf.PI); p.Tr.rotation = Quaternion.Slerp(rot, end, t); yield return null; }
            p.Tr.position = to; p.Tr.rotation = end; Audio.Sfx.Play(book ? Audio.SfxKind.Clink : Audio.SfxKind.Rustle); Audio.Sfx.Play(Audio.SfxKind.Sparkle); Audio.Haptics.Light();
            if (_placed < _dots.Count) { _dots[_placed].color = Color.white; Bump.Play(_dots[_placed].transform, 0.45f); } _placed++; var h = _homes[(int)p.T.Kind]; for (var t = 0f; t < 1f; t += Time.deltaTime / 0.28f) { var k = Mathf.Sin(t * Mathf.PI) * 0.07f; h.localScale = new Vector3(1f + k, 1f - k, 1f + k); yield return null; } h.localScale = Vector3.one; p.Busy = false;
            if (_round.Done) { if (!_finale) { _finale = true; StartCoroutine(Finale()); } } else if (_placed % 3 == 0) RealAssets.Play(_app.Stage.Pet, "happy");
        }

        private IEnumerator Back(Piece p, bool wrong)
        {
            p.Busy = true; if (wrong) { Audio.Sfx.Play(Audio.SfxKind.Whoosh); var o = p.Tr.position; for (var t = 0f; t < 1f; t += Time.deltaTime / 0.24f) { p.Tr.position = o + Vector3.right * 0.07f * Mathf.Sin(t * 18f) * (1f - t); yield return null; } }
            Vector3 from = p.Tr.position; var rot = p.Tr.localRotation; for (var t = 0f; t < 1f; t += Time.deltaTime / 0.36f) { p.Tr.position = Vector3.Lerp(from, p.Tr.parent.TransformPoint(p.Home), Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * 0.25f * Mathf.Sin(t * Mathf.PI); p.Tr.localRotation = Quaternion.Slerp(rot, p.Rot, t); yield return null; } p.Tr.localPosition = p.Home; p.Tr.localRotation = p.Rot; p.Busy = false;
        }

        private IEnumerator Finale()
        {
            NoHint(); yield return new WaitForSeconds(0.25f); RealAssets.Play(_app.Stage.Pet, "happy"); Audio.Sfx.Play(Audio.SfxKind.Success); InkHeart.Spawn(_app.Stage.PetAnchor, _app.Stage.PetHeight); foreach (var s in new[] { -1f, 1f }) ConfettiHand.Fire(_root, new Vector2(Screen.width * (0.5f + 0.32f * s), Screen.height * 0.24f), new Vector2(-s * 260f, 1150f), 26); yield return new WaitForSeconds(1.7f); Finish(true);
        }

        private void Update()
        {
            if (_ended || _app == null) return; _app.Stage.Perform(OktiAt, 180f + 8f * Mathf.Sin(Time.time * 0.5f), 0f); if (_held == null && !_round.Done && (_idle += Time.deltaTime) > 9f) Hint();
        }

        /// <summary>Ayıklama: sıradaki şeyi kendi yerine koyar.</summary>
        public string DebugStep() { foreach (var p in _pieces) if (!p.T.Placed && !p.Busy) { _round.Drop(p.T, p.T.Kind, p.T.Size); StartCoroutine(Put(p, Array.IndexOf(_gaps, p.T.Size))); return p.T.Kind + " " + _round.Left; } return "bitti"; }

        public void Finish(bool tidied)
        {
            if (_ended) return; _ended = true; StopAllCoroutines(); if (Current == this) Current = null; if (_coach != null) _coach.Done(); if (_set != null) Destroy(_set.gameObject); if (_root != null) Destroy(_root.gameObject);
            if (_app != null && _app.Stage != null) _app.Stage.EndPerform(); var d = _done; _done = null; Destroy(gameObject); d?.Invoke(tidied);
        }
        private void OnDestroy() { if (Current == this) Current = null; }
    }
}
