using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Pofi.Core;
using Pofi.Logic.App;
using Pofi.Logic.Pet;
using Pofi.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>Tam ekran dokunma alanı: "Oyna" oyunlarının parmak olayları.</summary>
    public sealed class TouchPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<int, Vector2> Down, Move, Up;
        private readonly Dictionary<int, Vector2> _live = new Dictionary<int, Vector2>();
        public void OnPointerDown(PointerEventData e) { _live[e.pointerId] = e.position; Down?.Invoke(e.pointerId, e.position); }
        public void OnDrag(PointerEventData e) { if (_live.ContainsKey(e.pointerId)) _live[e.pointerId] = e.position; Move?.Invoke(e.pointerId, e.position); }
        public void OnPointerUp(PointerEventData e) { _live.Remove(e.pointerId); Up?.Invoke(e.pointerId, e.position); }

        // telefon çaldı, uygulama arkaya gitti: parmağın kalktığı haberi gelmez, elde tutulan şey takılı kalmasın
        private void OnApplicationPause(bool paused) { if (paused) LetGo(); }
        private void OnApplicationFocus(bool focus) { if (!focus) LetGo(); }
        private void LetGo() { if (_live.Count == 0) return; var held = new List<KeyValuePair<int, Vector2>>(_live); _live.Clear(); foreach (var p in held) Up?.Invoke(p.Key, p.Value); }
    }

    /// <summary>
    /// "Oyna": Okti ile oynanan üç oyun (22 Aralık 2026; 23 Aralık'ta yeniden kuruldu, kullanıcı: "çocuktan bir şey yapması beklensin, bir
    /// becerisini çalıştırdığından emin ol, aynı zamanda da eğlensin"). Top: hasır çemberden geçir (nişan ve zamanlama). Baloncuk: Okti
    /// üfler, çocuk içinde aradığı şey olanı kurtarır (dikkat, örüntü). Saklambaç: kıpırtıyı fark et, ayak izini izle, karışan sepeti
    /// gözünle takip et. Kaybetme, süre ve puan yok; çarpı her an kapatır. Adada ve evde aynı oyun (<see cref="IPlayActor"/>). Bitince
    /// <c>done(true)</c>: mevcut ritim ve ödül işler. Kurallar <see cref="HoopGame"/>, <see cref="BubbleHunt"/>, <see cref="HideRound"/>, testli.
    /// </summary>
    public sealed class PlaySession : MonoBehaviour
    {
        public static PlaySession Current { get; private set; }

        private GameBootstrap _app;
        private IPlayActor _a;
        private Camera _cam;
        private RectTransform _root;
        private TouchPad _pad;
        private Action<bool> _done;
        private Coach _coach;
        private PlayToy _toy;
        private readonly List<Image> _dots = new List<Image>();
        private readonly List<GameObject> _things = new List<GameObject>();
        private bool _ended;
        private float _side, _depth, _idle;       // Okti'nin oyun alanındaki yeri
        private int _count;                       // sayılan pas/baloncuk/tur (ayıklama + erken kapama)

        private string T(string key, params object[] args) => _app.Loc.Get(key, args);

        /// <param name="toy">null: çocuk üç oyuncaktan birini seçer.</param>
        /// <param name="done">true: oynandı (sayılır); false: başlamadan kapandı.</param>
        public static PlaySession Begin(GameBootstrap app, IPlayActor actor, PlayToy? toy, Action<bool> done)
        {
            if (Current != null) Current.Finish(false);
            var go = new GameObject("PlaySession");
            var s = go.AddComponent<PlaySession>();
            Current = s;
            s._app = app; s._a = actor; s._done = done; s._cam = app.Stage.Camera;
            s._root = Ui.Fill(app.Overlay.transform, "PlaySession");
            s._root.SetAsFirstSibling();           // bildirimler ve kutlamalar üstte kalsın
            var img = s._root.gameObject.AddComponent<Image>(); img.color = new Color(0f, 0f, 0f, 0f);
            s._pad = s._root.gameObject.AddComponent<TouchPad>();
            Screens.ScreenBase.CloseButton(s._root, () => s.Close());
            s.Stand(0f, 0f);
            if (toy.HasValue) s.Play(toy.Value); else s.Pick();
            return s;
        }

        // ------------------------------------------------------------------ oyuncak seçimi

        public static string IconOf(PlayToy t) => t == PlayToy.Ball ? "toy_ball" : t == PlayToy.Bubble ? "toy_bubble" : "toy_hide";
        private static string KeyOf(PlayToy t) => t == PlayToy.Ball ? "play.ball" : t == PlayToy.Bubble ? "play.bubble" : "play.hide";

        private void Pick()
        {
            var layer = Ui.Fill(_root, "Pick"); var picked = false;      // iki parmak iki oyunu birden açmasın
            var order = PlayToys.Order((int)(_app.LocalNow.Date - new DateTime(2026, 1, 1)).TotalDays);
            Candy.Ribbon(layer, T("play.pick"), new Vector2(0.5f, 1f), new Vector2(0f, -96f), 88f, 38);      // üstte: ortadayken arkadaşın yüzünü kapatıyordu (28 Aralık 2026)
            for (var i = 0; i < order.Length; i++)
            {
                var toy = order[i];
                // günün önerisi ortada ve biraz büyük
                var x = i == 0 ? 0f : i == 1 ? -330f : 330f;
                var (b, _, _) = GoldKit.Icon3D(layer, IconOf(toy), i == 0 ? 210f : 170f, new Vector2(0.5f, 0f), new Vector2(x, 200f), Theme.Hex("#27467E"),
                    () => { if (picked) return; picked = true; Destroy(layer.gameObject); Play(toy); }, T(KeyOf(toy)), GoldKit.Tone.Green, i * 0.3f);
                Bump.Play(b.transform, 0.3f + i * 0.08f);
            }
            StartCoroutine(Wait());

            IEnumerator Wait()
            {
                while (layer != null) { Stand(0f, 0f); yield return null; }
            }
        }

        private void Play(PlayToy toy)
        {
            StopAllCoroutines();
            _toy = toy;
            StartCoroutine(toy == PlayToy.Ball ? Ball() : toy == PlayToy.Bubble ? Bubbles() : Hide());
        }

        // ------------------------------------------------------------------ ortak

        private Vector3 ToCam(Vector3 at) { var d = _cam.transform.position - at; d.y = 0f; return d.sqrMagnitude > 0.001f ? d.normalized : -_a.Away; }

        /// <summary>Okti yerinde durur, kameraya bakar.</summary>
        private void Stand(float side, float depth, string clip = "idle", float up = 0f, float squash = 0f)
        {
            _side = side; _depth = depth;
            _a.Place(side, depth, ToCam(_a.Ground(side, depth)), clip, up, squash);
        }

        private Vector3 Body(float k) => _a.Ground(_side, _depth) + Vector3.up * _a.Height * k;

        /// <summary>Hedefe koşar; koşarken yöne, varınca kameraya bakar. Yol bittiyse true.</summary>
        private bool Run(float side, float depth, float speed)
        {
            var d = new Vector2(side - _side, depth - _depth);
            var step = speed * Time.deltaTime;
            if (d.magnitude <= step) { Stand(side, depth); return true; }
            d = d.normalized;
            _side += d.x * step; _depth += d.y * step;
            _a.Place(_side, _depth, _a.Right * d.x + _a.Away * d.y, "run", 0f, 0f);
            return false;
        }

        /// <summary>Üstteki küçük tepsi: tamamlanan her adımda bir yuva dolar. <paramref name="icon"/> verilirse yuvalarda aranan şeyler durur.</summary>
        private RectTransform Tray(int n, Func<int, string> icon = null)
        {
            _dots.Clear();
            var old = _root.Find("Tray"); if (old != null) { old.name = "Old"; Destroy(old.gameObject); }
            const float cell = 84f;
            var row = Ui.Rect(_root, "Tray", new Vector2(0.5f, 1f), new Vector2(n * cell + 56f, 104f), new Vector2(0f, -72f));
            var bg = row.gameObject.AddComponent<Image>(); InfoBar.Paper(bg); bg.raycastTarget = false;
            for (var i = 0; i < n; i++)
            {
                var r = Ui.Rect(row, "D" + i, new Vector2(0f, 0.5f), new Vector2(66f, 66f), new Vector2(28f + cell * (i + 0.5f), 2f));
                var im = r.gameObject.AddComponent<Image>(); im.raycastTarget = false; im.preserveAspect = true;
                im.sprite = icon != null ? Ui.Icon(icon(i)) : GoldKit.Star; im.color = Off;
                _dots.Add(im);
            }
            Bump.Play(row, 0.18f);
            return row;
        }

        private static readonly Color Off = new Color(0.45f, 0.33f, 0.2f, 0.34f);

        private void Tick(int i)
        {
            _count++;
            if (i < 0 || i >= _dots.Count) return;
            _dots[i].color = Color.white; Bump.Play(_dots[i].transform, 0.45f);
        }

        private void Hint(string id, string key, TipGesture g, Func<Vector2> from, Func<Vector2> to)
        {
            if (_coach != null) return;
            _coach = Coach.Show(_root, "toy_" + id, T(key), g, from, to, 99);
        }

        private void NoHint() { _idle = 0f; if (_coach != null) { _coach.Done(); _coach = null; } }

        /// <summary>Bu oyuncak ilk kez mi oynanıyor (el hemen gösterilir)?</summary>
        private bool FirstTime(string id)
        {
            if (!_app.State.SeenTips.Add("toy_" + id)) return false;
            _app.Save();
            return true;
        }

        private void Say(string key) => Toast.Post(_app.Overlay.transform, _app.Theme, T(key, _app.State.PetName));

        private GameObject Keep(GameObject go) { _things.Add(go); return go; }

        private void Close() => Finish(_count > 0);

        /// <summary>Ekran değişti ya da oyun bitti: sahne toplanır, <c>done</c> bir kez çağrılır.</summary>
        public void Finish(bool played)
        {
            if (_ended) return;
            _ended = true;
            StopAllCoroutines();
            if (Current == this) Current = null;
            if (_coach != null) _coach.Done();
            foreach (var g in _things) if (g != null) Destroy(g);
            if (_root != null) Destroy(_root.gameObject);
            _a.End();
            var d = _done; _done = null;
            Destroy(gameObject);
            d?.Invoke(played);
        }

        private void OnDestroy() { if (Current == this) Current = null; }

        private IEnumerator Finale()
        {
            NoHint();
            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
            Whirl.Play(_a.Body, _a.Height, _toy == PlayToy.Bubble ? Whirl.Spray : Whirl.Petals, 80);
            if (!_a.Trick("dance", 1.9f) && !_a.Trick("dance2", 1.6f)) _a.Trick("happy", 1.4f);
            InkHeart.Spawn(_a.Body, _a.Height);
            for (var t = 0f; t < 1.9f; t += Time.deltaTime) { Stand(_side, _depth); yield return null; }
            Finish(true);
        }

        // ------------------------------------------------------------------ TOP: çemberden geçir

        private bool _held;
        private Vector2 _from, _now;
        private int _finger = int.MinValue;
        private float _wide, _tall;               // çember düzleminin eni (yanda 1 birim) ve boyu (yükseklikte 1 birim), metre

        /// <summary>Oyun düzlemi ekrana sığsın: iPad'de dar, telefonda alçak kadrajda çember dışarı taşmaz.</summary>
        private void Measure()
        {
            var g = _a.Ground(0f, 0f); var h = _a.Height; _tall = h; _wide = _a.Side * 1.1f;
            for (var k = 0; k < 14 && _cam.WorldToViewportPoint(g + Vector3.up * _tall * 2.3f).y > 0.88f; k++) _tall *= 0.93f;
            for (var k = 0; k < 14 && _cam.WorldToViewportPoint(g + _a.Right * _wide * 1.15f).x > 0.9f; k++) _wide *= 0.93f;
            _wide = Mathf.Max(0.5f, _wide);
        }

        private Vector3 Plane(float side, float height) => _a.Ground(0f, 0f) + _a.Right * side * _wide + Vector3.up * height * _tall;

        private IEnumerator Ball()
        {
            Measure();
            var game = new HoopGame(Environment.TickCount);
            Tray(HoopGame.Goal);
            var h = _a.Height;
            var r = 0.17f * Mathf.Max(0.75f, h / 1.7f);
            var ball = Keep(BeachBall.Prop(r)).transform;
            ball.position = Hand(Vector2.zero);
            var released = false; var swipe = Vector2.zero;
            _pad.Down = (id, p) => { if (_finger != int.MinValue) return; _finger = id; _held = true; _from = _now = p; };
            _pad.Move = (id, p) => { if (id == _finger) _now = p; };
            _pad.Up = (id, p) =>
            {
                if (id != _finger) return;
                _finger = int.MinValue; _held = false; _now = p;
                swipe = (p - _from) / Mathf.Max(1f, Screen.height);
                released = swipe.magnitude > 0.035f;                                  // yalnız dokunuş atış değildir
            };
            var trail = Dotted(12);
            Func<Vector2> screenBall = () => _cam.WorldToScreenPoint(ball.position);
            var clock = 0f; var hoop = NewHoop();
            Func<Vector2> screenHoop = () => hoop != null ? (Vector2)_cam.WorldToScreenPoint(hoop.position) : screenBall();
            if (FirstTime("hoop")) Hint("hoop", "play.ball_tip", TipGesture.Slide, screenBall, screenHoop);

            while (!game.Done)
            {
                // ---- nişan: parmağı sürükle, noktalı yol topun gideceği yeri gösterir
                released = false;
                while (!released)
                {
                    clock += Time.deltaTime; _idle += Time.deltaTime;
                    if (_held) NoHint(); else if (_idle > 6f) Hint("hoop", "play.ball_tip", TipGesture.Slide, screenBall, screenHoop);
                    var drag = _held ? (_now - _from) / Mathf.Max(1f, Screen.height) : Vector2.zero;
                    ball.position = Vector3.Lerp(ball.position, Hand(-drag * 0.35f), 1f - Mathf.Exp(-16f * Time.deltaTime));     // yay gerilir gibi biraz geri
                    ball.Rotate(_cam.transform.right, 40f * Time.deltaTime, UnityEngine.Space.World);
                    Wait(game, clock, hoop);
                    HoopGame.Aim(drag.x, drag.y, out var s0, out var h0);
                    Path(trail, ball.position, Plane(s0, h0), _held && drag.magnitude > 0.035f);
                    yield return null;
                }
                NoHint(); Path(trail, default, default, false);
                HoopGame.Aim(swipe.x, swipe.y, out var side, out var height);

                // ---- uçuş: çemberin hizasına kadar yay, sonra Okti'ye
                Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light();
                var a = ball.position; var b = Plane(side, height);
                for (var t = 0f; t < 1f; t += Time.deltaTime / Flight)
                {
                    clock += Time.deltaTime;
                    ball.position = Arc(a, b, t); ball.Rotate(_cam.transform.right, 620f * Time.deltaTime, UnityEngine.Space.World);
                    Wait(game, clock, hoop, side, t);
                    yield return null;
                }
                var round = game.Round; var heldHoop = game.Now.Held;
                var hit = game.Throw(side, height, clock, _wide / _tall);
                if (hit)
                {
                    Tick(round); Audio.Sfx.Note(round, false); Audio.Haptics.Medium();
                    Puff.Pop(hoop.position, 0.9f, new Color(1f, 0.86f, 0.4f));
                    Whirl.Play(hoop, 0.9f, Whirl.Petals, 34, 0.8f);
                    StartCoroutine(SpinAway(hoop, heldHoop)); hoop = null;
                }
                else { Audio.Sfx.Play(Audio.SfxKind.Rustle); StartCoroutine(Shake(hoop)); }

                // ---- Okti karşılar: alçaksa ayağıyla, yüksekse sıçrayıp başıyla
                var os = Mathf.Clamp(side * _wide, -_a.Side, _a.Side); var od = heldHoop ? 0f : BackRow;
                var from = ball.position; var to = _a.Ground(os, od) + Vector3.up * (height > 1.2f ? h * 1.25f : height < 0.5f ? r * 1.2f : h * 1.02f + r);
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.32f)
                {
                    ball.position = Vector3.Lerp(from, to, t); ball.Rotate(_cam.transform.right, 620f * Time.deltaTime, UnityEngine.Space.World);
                    var there = Run(os, od, 7f);
                    if (there && height > 1.2f) Stand(os, od, "idle", Mathf.Sin(t * Mathf.PI * 0.5f) * h * 0.3f, 0.08f);
                    yield return null;
                }
                Audio.Sfx.Play(Audio.SfxKind.Pop);
                Puff.Pop(to, 0.45f, new Color(1f, 0.95f, 0.7f));
                if (!_a.Trick(hit ? (game.Done ? "happy" : height < 0.5f ? "dance2" : "happy") : "wave", 0.7f)) _a.Trick("happy", 0.6f);
                var up0 = height > 1.2f ? h * 0.3f : 0f;

                if (game.Done)
                {
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
                    {
                        ball.position = Body(1.1f) + Vector3.up * (r + Mathf.Sin(t * Mathf.PI) * h * 1.1f);
                        ball.Rotate(_a.Right, 500f * Time.deltaTime, UnityEngine.Space.World);
                        Stand(_side, _depth);
                        yield return null;
                    }
                    Puff.Pop(ball.position, 0.8f, new Color(1f, 0.85f, 0.3f));
                    Destroy(ball.gameObject);
                    yield return Finale();
                    yield break;
                }

                // ---- geri pas + yeni çember
                if (hit) { hoop = NewHoop(); if (game.Now.Held) Say("play.ball_hold"); }
                a = ball.position;
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
                {
                    clock += Time.deltaTime;
                    ball.position = Vector3.Lerp(a, Hand(Vector2.zero), t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * h * 0.55f;
                    ball.Rotate(_cam.transform.right, -420f * Time.deltaTime, UnityEngine.Space.World);
                    if (t < 0.25f) Stand(_side, _depth, "idle", up0 * (1f - t * 4f)); else Wait(game, clock, hoop);
                    yield return null;
                }
                _held = false; _finger = int.MinValue;
            }
        }

        private const float Flight = 0.72f;
        private float BackRow => Mathf.Min(_a.Depth, 0.9f);

        /// <summary>Top uçarken izlenen yay (nişan çizgisi de aynısı).</summary>
        private Vector3 Arc(Vector3 a, Vector3 b, float t) => Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * _tall * 0.32f;

        private Transform NewHoop()
        {
            var t = Keep(HoopProp.Make()).transform;
            t.localScale = Vector3.zero;
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            return t;
        }

        /// <summary>Çember yerinde süzülür (sonuncusu Okti'nin elinde); Okti arkada heyecanla bekler, top gelirken altına koşar.</summary>
        private void Wait(HoopGame game, float clock, Transform hoop, float ballSide = 0f, float fly = 0f)
        {
            var n = game.Now; var s = n.SideAt(clock); var y = n.HeightAt(clock);
            if (hoop != null)
            {
                var want = Plane(s, y) + Vector3.up * (n.Held || Theme.ReduceMotion ? 0f : Mathf.Sin(clock * 2.1f) * 0.03f * _tall);
                hoop.position = hoop.localScale.x < 0.01f ? want : Vector3.Lerp(hoop.position, want, 1f - Mathf.Exp(-14f * Time.deltaTime));
                hoop.localScale = Vector3.one * Mathf.Lerp(hoop.localScale.x, game.Radius * _tall, 1f - Mathf.Exp(-9f * Time.deltaTime));
                hoop.rotation = Quaternion.LookRotation(_a.Away) * Quaternion.Euler(0f, Mathf.Sin(clock * 1.7f) * 9f, Mathf.Sin(clock * 1.1f) * 5f);
            }
            if (n.Held)
            {
                var sx = Mathf.Clamp(s * _wide, -_a.Side, _a.Side); var dir = sx - _side;
                _side = sx; _depth = 0f;
                _a.Place(sx, 0f, Mathf.Abs(dir) > 0.003f ? (_a.Right * Mathf.Sign(dir) + ToCam(_a.Ground(sx, 0f)) * 0.8f).normalized : ToCam(_a.Ground(sx, 0f)), Mathf.Abs(dir) > 0.003f ? "walk" : "idle", 0f, 0f);
                return;
            }
            if (fly > 0.2f) { Run(Mathf.Clamp(ballSide * _wide, -_a.Side, _a.Side), BackRow, 4.5f); return; }
            var beat = Mathf.Repeat(clock, 2.4f);
            if (Mathf.Abs(_side) > 0.05f || Mathf.Abs(_depth - BackRow) > 0.05f) { Run(0f, BackRow, 2.8f); return; }
            Stand(0f, BackRow, "idle", beat > 1.9f && !Theme.ReduceMotion ? Mathf.Sin((beat - 1.9f) / 0.5f * Mathf.PI) * 0.2f * _a.Height : 0f);
        }

        private IEnumerator SpinAway(Transform hoop, bool held)
        {
            var at = hoop.position; var s = hoop.localScale.x; var face = hoop.rotation;
            for (var t = 0f; t < 1f && hoop != null; t += Time.deltaTime / 0.95f)
            {
                hoop.position = at + Vector3.up * t * t * _tall * 0.9f;
                hoop.rotation = face * Quaternion.Euler(0f, t * 900f, 0f);
                hoop.localScale = Vector3.one * s * (t < 0.2f ? 1f + t : 1.2f * (1f - (t - 0.2f) / 0.8f));
                yield return null;
            }
            if (hoop != null) Destroy(hoop.gameObject);
        }

        private IEnumerator Shake(Transform hoop)
        {
            for (var t = 0f; t < 1f && hoop != null; t += Time.deltaTime / 0.5f) { hoop.position += _a.Right * Mathf.Sin(t * 30f) * 0.02f * (1f - t); yield return null; }
        }

        /// <summary>Topun "elde" yeri: kameranın önünde, ekranın alt ortasında; parmakla biraz kayar.</summary>
        private Vector3 Hand(Vector2 drag)
        {
            var pet = _a.Ground(0f, 0f);
            var d = Mathf.Clamp(Vector3.Distance(_cam.transform.position, pet) * 0.55f, 1.4f, 4f);
            var p = _cam.ViewportToWorldPoint(new Vector3(0.5f, 0.2f, d));
            return p + (_cam.transform.right * Mathf.Clamp(drag.x, -0.5f, 0.5f) + _cam.transform.up * Mathf.Clamp(drag.y, -0.15f, 0.5f)) * d * 0.45f;
        }

        // ---- noktalı nişan yolu (ekranda; uca doğru küçülür, ilk dörtte üçü görünür: gerisini çocuk kestirir)
        private RectTransform[] Dotted(int n)
        {
            var list = new RectTransform[n];
            for (var i = 0; i < n; i++)
            {
                var k = 1f - i / (float)n;
                var d = Ui.Rect(_root, "Aim" + i, Vector2.zero, Vector2.one * Mathf.Lerp(12f, 30f, k));
                var im = d.gameObject.AddComponent<Image>(); im.sprite = GoldKit.Disc(Color.white, Theme.Hex("#FFE9B0")); im.raycastTarget = false; im.color = new Color(1f, 1f, 1f, 0.45f + 0.5f * k);
                var sh = d.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.25f, 0.14f, 0f, 0.35f); sh.effectDistance = new Vector2(0f, -3f);
                d.gameObject.SetActive(false); list[i] = d;
            }
            return list;
        }

        private void Path(RectTransform[] dots, Vector3 a, Vector3 b, bool on)
        {
            for (var i = 0; i < dots.Length; i++)
            {
                if (dots[i].gameObject.activeSelf != on) dots[i].gameObject.SetActive(on);
                if (!on) continue;
                var t = (i + 1f + Mathf.Repeat(Time.unscaledTime * 2f, 1f)) / dots.Length * 0.78f;
                var sp = _cam.WorldToScreenPoint(Arc(a, b, t));
                dots[i].anchoredPosition = SafeArea.FromBottomLeft(_root, sp);
            }
        }

        // ------------------------------------------------------------------ BALONCUK: aradığını kurtar

        private sealed class Bub { public Transform T; public Vector3 V; public float Size, Full, Age, Phase, Boing; public int Kind; public Color Tint; }
        private readonly List<Bub> _bubs = new List<Bub>();
        private static readonly string[] BubIcons = { "shell_starfish", "shell_pearl", "shell_spiral", "shell_scallop" };
        private static readonly Color[] BubTints =
        {
            new Color(0.62f, 0.9f, 1f, 0.95f), new Color(1f, 0.75f, 0.9f, 0.95f), new Color(0.8f, 1f, 0.75f, 0.95f), new Color(1f, 0.92f, 0.65f, 0.95f),
        };

        private IEnumerator Bubbles()
        {
            var game = new BubbleHunt(Environment.TickCount);
            var h = _a.Height; var shown = -1; var spawn = 0.6f; var puff = 0f; var wandT = 0f;
            var wand = Keep(HoopProp.Make(0.16f)).transform; wand.localScale = Vector3.one * h * 0.17f;
            Tray(game.Wish.Count, i => BubIcons[game.Wish[i]]);
            shown = 0;
            var last = new Dictionary<int, Vector2>();      // her parmağın kendi izi: iki parmak birbirinin savurması sayılmasın
            _pad.Down = (id, p) => { last[id] = p; Try(p); };
            _pad.Move = (id, p) =>
            {
                // parmakla savrulan hava: yakındaki baloncuklar esintiyle itilir
                var d = last.TryGetValue(id, out var was) ? p - was : Vector2.zero; last[id] = p; if (d.sqrMagnitude < 4f) return;
                foreach (var b in _bubs)
                {
                    var c = (Vector2)_cam.WorldToScreenPoint(b.T.position);
                    if ((c - p).magnitude > Screen.height * 0.16f) continue;
                    b.V += (_cam.transform.right * d.x + _cam.transform.up * d.y) / Mathf.Max(1f, Screen.height) * 5f * h;
                    b.V = Vector3.ClampMagnitude(b.V, 2.6f * h);
                }
            };
            _pad.Up = null;
            Func<Vector2> wanted = () => { var w = Wanted(); return w != null ? (Vector2)_cam.WorldToScreenPoint(w.T.position) : new Vector2(Screen.width * 0.5f, Screen.height * 0.6f); };
            var first = FirstTime("hunt");

            while (!game.Done)
            {
                var dt = Time.deltaTime; _idle += dt; wandT += dt; puff = Mathf.MoveTowards(puff, 0f, dt / 0.8f);
                if (shown != game.Round && !game.Done)
                {
                    yield return Hold(0.66f);                               // dolan tepsi görünsün, son baloncuk yuvasına varsın (uçuş 0,6 sn)
                    Tray(game.Wish.Count, i => BubIcons[game.Wish[i]]);
                    shown = game.Round;                                     // yeni tepsi hazır: dokunuşlar yeniden sayılır
                    if (game.Ordered) Say("play.bubble_order");
                }
                var wantedOne = Wanted();
                if (wantedOne != null && wantedOne.Age > 1.2f && (first || _idle > 6f)) { first = false; Hint("hunt", "play.bubble_tip", TipGesture.Tap, wanted, null); }
                // Okti üfler: derin nefes, yanaklar şişer, baloncuk halkadan doğar
                spawn -= dt;
                var side = Mathf.Sin(wandT * 0.45f) * _a.Side * 0.45f;
                Stand(side, 0f, "idle", 0f, spawn < 0.35f ? -0.07f * (0.35f - spawn) / 0.35f : 0.09f * puff);
                wand.position = Body(0.62f) + ToCam(Body(0f)) * h * 0.42f;
                wand.rotation = Quaternion.LookRotation(ToCam(wand.position)) * Quaternion.Euler(0f, 0f, wandT * 30f);
                if (spawn <= 0f)
                {
                    spawn = _bubs.Count >= BubbleHunt.MaxAlive ? 0.5f : game.Round == 0 ? 1.25f : 1.05f;
                    if (_bubs.Count < BubbleHunt.MaxAlive) { Blow(game, wand.position); puff = 1f; }
                }
                Drift(dt, game.Slips >= 2 || _idle > 6f);
                yield return null;
            }
            _pad.Down = null; _pad.Move = null; _pad.Up = null; _finger = int.MinValue;
            yield return Hold(0.4f);
            while (_bubs.Count > 0) { var b = _bubs[0]; Burst(b); yield return new WaitForSeconds(0.07f); }
            Destroy(wand.gameObject);
            yield return Finale();

            Bub Wanted() { foreach (var b in _bubs) if (game.Wants(b.Kind) && b.Age > 0.5f) return b; return null; }

            IEnumerator Hold(float s) { for (var t = 0f; t < s; t += Time.deltaTime) { Drift(Time.deltaTime, false); Stand(_side, _depth); yield return null; } }

            void Try(Vector2 p)
            {
                var b = At(p); if (b == null || game.Done || shown != game.Round) return;
                NoHint();
                var slot = game.Tap(b.Kind);
                if (slot >= 0)
                {
                    var sp = (Vector2)_cam.WorldToScreenPoint(b.T.position);
                    Burst(b); _count++;
                    StartCoroutine(Free(b.Kind, sp, slot < _dots.Count ? _dots[slot] : null));
                    Audio.Sfx.Note(game.Freed - 1, false); Audio.Haptics.Light();
                }
                else
                {
                    // aranan bu değil: patlamaz, zıplayıp kenara kaçar
                    b.Boing = 1f; b.V += _a.Right * (b.T.position.x > _a.Ground(0f, 0f).x ? 1f : -1f) * h * 0.9f + Vector3.up * h * 0.7f;
                    Audio.Sfx.Play(Audio.SfxKind.Pop);
                }
            }

            void Drift(float dt, bool help)
            {
                for (var i = _bubs.Count - 1; i >= 0; i--)
                {
                    var b = _bubs[i]; b.Age += dt; b.Boing = Mathf.MoveTowards(b.Boing, 0f, dt / 0.7f);
                    b.Size = b.Full * Mathf.SmoothStep(0.15f, 1f, b.Age / 0.7f);
                    var g = _a.Ground(0f, 0f); var rel = b.T.position - g;
                    // yukarı ve yana süzülür; ekranın kenarından içeri yumuşakça döner
                    var v = _cam.WorldToViewportPoint(b.T.position);
                    var pull = _a.Right * ((v.x < 0.14f ? 1f : v.x > 0.86f ? -1f : 0f) * h * 1.2f) + Vector3.up * ((v.y > 0.8f ? -1f : v.y < 0.24f ? 1f : 0f) * h * 1.0f);
                    var wish = _a.Right * Mathf.Sin(b.Phase + b.Age * 0.5f) * h * 0.38f + Vector3.up * (Mathf.Sin(b.Phase * 2f + b.Age * 0.8f) * h * 0.22f + (b.Age < 2f ? h * 0.42f : 0f)) + pull;
                    b.V = Vector3.Lerp(b.V, wish, 1f - Mathf.Exp(-1.6f * dt));
                    b.T.position += b.V * dt;
                    if (Vector3.Dot(rel, _a.Away) > 0.6f * h) b.T.position -= _a.Away * dt * 0.3f;
                    var pulse = help && game.Wants(b.Kind) ? 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 0f;
                    var w = Theme.ReduceMotion ? 0f : (0.04f + 0.14f * b.Boing) * Mathf.Sin(b.Age * (5f + 12f * b.Boing) + b.Phase);
                    b.T.localScale = new Vector3(b.Size * (1f + w + pulse), b.Size * (1f - w + pulse), 1f);
                    if (b.Age > 12f && !game.Wants(b.Kind)) Burst(b);       // eskiyen boş baloncuk kendiliğinden söner (sayılmaz)
                }
            }
        }

        private void Blow(BubbleHunt game, Vector3 at)
        {
            var alive = new List<int>(); foreach (var b in _bubs) alive.Add(b.Kind);
            var kind = game.Next(alive);
            var n = new Bub { Kind = kind, Tint = BubTints[UnityEngine.Random.Range(0, BubTints.Length)], Phase = UnityEngine.Random.value * 6f, Full = _a.Height * UnityEngine.Random.Range(0.44f, 0.54f) };
            n.T = Keep(BubbleQuad(n.Tint)).transform; n.T.position = at;
            // içindeki deniz hazinesi: baloncukla birlikte kameraya bakar
            var icon = Ui.Icon(BubIcons[kind]);
            if (icon != null)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = "in"; Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(n.T, false); q.transform.localPosition = new Vector3(0f, 0f, 0.01f); q.transform.localScale = Vector3.one * 0.58f;
                var mr = q.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
                if (!InMats.TryGetValue(kind, out var m) || m == null) { InMats[kind] = m = InkHeart.SpriteMat(icon.texture); m.renderQueue = 3012; }
                mr.sharedMaterial = m;
            }
            n.V = ToCam(at) * _a.Height * 0.5f + _a.Right * UnityEngine.Random.Range(-0.6f, 0.6f) * _a.Height + Vector3.up * _a.Height * 0.4f;
            _bubs.Add(n);
            Audio.Sfx.Play(Audio.SfxKind.Whoosh);
        }

        private static readonly Dictionary<int, Material> InMats = new Dictionary<int, Material>();

        private void Burst(Bub b)
        {
            if (!_bubs.Remove(b)) return;
            Puff.Pop(b.T.position, b.Size, b.Tint);
            Destroy(b.T.gameObject);
            Audio.Sfx.Play(Audio.SfxKind.Pop);
        }

        /// <summary>Kurtulan hazine kavisle tepsideki yerine uçar, yuva renklenir.</summary>
        private IEnumerator Free(int kind, Vector2 from, Image slot)
        {
            var fly = Ui.Rect(_root, "Free", Vector2.zero, new Vector2(120f, 120f));
            var im = fly.gameObject.AddComponent<Image>(); im.sprite = Ui.Icon(BubIcons[kind]); im.preserveAspect = true; im.raycastTarget = false;
            var a = SafeArea.FromBottomLeft(_root, from);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                var b = slot != null ? SafeArea.FromBottomLeft(_root, RectTransformUtility.WorldToScreenPoint(null, slot.transform.position)) : a;
                var k = t * t * (3f - 2f * t);
                fly.anchoredPosition = Vector2.Lerp(a, b, k) + new Vector2(Mathf.Sin(k * Mathf.PI) * 90f, 0f);
                fly.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k); fly.localRotation = Quaternion.Euler(0f, 0f, k * 360f);
                yield return null;
            }
            Destroy(fly.gameObject);
            if (slot != null) { slot.color = Color.white; Bump.Play(slot.transform, 0.45f); }
            Audio.Sfx.Play(Audio.SfxKind.Chime);
        }

        private Bub At(Vector2 p)
        {
            Bub best = null; var bd = 1f;
            foreach (var b in _bubs)
            {
                var c = _cam.WorldToScreenPoint(b.T.position);
                var edge = _cam.WorldToScreenPoint(b.T.position + _cam.transform.right * b.Size * 0.5f);
                var rad = Mathf.Max(Screen.height * 0.05f, Vector2.Distance(c, edge) * 1.2f);   // küçük parmağa pay
                var d = Vector2.Distance(p, c) / rad;
                if (c.z > 0f && d < bd) { bd = d; best = b; }                                      // üst üste binende en yakın olan
            }
            return best;
        }

        private static Texture2D _bubTex;
        private static readonly Dictionary<Color, Material> BubMats = new Dictionary<Color, Material>();

        /// <summary>Kameraya dönük baloncuk: ince renkli kenar, üstte parlak hilal, içi saydam.</summary>
        private static GameObject BubbleQuad(Color tint)
        {
            if (_bubTex == null)
            {
                const int n = 128;
                _bubTex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color[n * n];
                for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var p = new Vector2(x - 63.5f, y - 63.5f) / 62f;
                    var d = p.magnitude;
                    var edge = Mathf.Clamp01((1f - d) * 30f);
                    var rim = Mathf.Pow(Mathf.Clamp01(d), 5f) * 0.85f + 0.07f;
                    var hue = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI) + d * 0.3f, 1f);
                    var c = Color.Lerp(Color.white, Color.HSVToRGB(hue, 0.45f, 1f), Mathf.Clamp01(d * 1.1f));
                    var glint = Mathf.Clamp01(1f - (p - new Vector2(-0.38f, 0.45f)).magnitude * 5.5f) + 0.6f * Mathf.Clamp01(1f - (p - new Vector2(0.45f, -0.5f)).magnitude * 9f);
                    c = Color.Lerp(c, Color.white, Mathf.Clamp01(glint * 1.6f));
                    c.a = edge * Mathf.Clamp01(rim + glint * 1.3f);
                    px[y * n + x] = c;
                }
                _bubTex.SetPixels(px); _bubTex.Apply();
            }
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "bubble";
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            if (!BubMats.TryGetValue(tint, out var mat) || mat == null)      // renk başına tek malzeme: her baloncukta yenisi birikmesin
            {
                BubMats[tint] = mat = InkHeart.SpriteMat(_bubTex);
                mat.SetColor("_Color", tint); mat.renderQueue = 3015;
            }
            r.sharedMaterial = mat;
            go.AddComponent<FaceCamera>();
            go.transform.localScale = Vector3.zero;
            return go;
        }

        // ------------------------------------------------------------------ SAKLAMBAÇ: fark et, izle, takip et

        private sealed class Spot { public Transform T; public float S, D; public Vector3 Size; }

        private IEnumerator Hide()
        {
            var game = new HideRound(Environment.TickCount);
            Tray(HideRound.Rounds);
            var h = _a.Height; var wide = Mathf.Max(1.2f, _a.Side); var spots = new List<Spot>(); var prints = new List<Transform>();
            var tapped = -1; var open = false;
            _pad.Down = (id, p) =>
            {
                if (!open) return;
                var best = float.MaxValue;
                for (var i = 0; i < spots.Count; i++)
                {
                    // sepetin ya da çalının göründüğü her yer sayılır: tutamağına ya da dibine dokunan çocuk da onu seçmiştir
                    var mid = (Vector2)_cam.WorldToScreenPoint(spots[i].T.position + Vector3.up * h * 0.5f);
                    var reach = Mathf.Max(Screen.height * 0.17f, Vector2.Distance(mid, _cam.WorldToScreenPoint(spots[i].T.position + Vector3.up * h * 1.15f)));
                    var d = Vector2.Distance(p, mid);
                    if (d < reach && d < best) { best = d; tapped = i; }
                }
                // iki saklanma yeri ekranda üst üste geldiyse dokunuş doğru olana sayılır: tur tıkanmaz
                if (tapped >= 0 && game.Spot < spots.Count && (spots[tapped].T.position - spots[game.Spot].T.position).magnitude < h * 0.5f) tapped = game.Spot;
            };
            _aims = () => spots.Where(s => s.T != null).Select(s => (Vector2)_cam.WorldToScreenPoint(s.T.position + Vector3.up * h * 1.05f)).ToList();
            var first = FirstTime("hide2");
            Func<Vector2> right = () => game.Spot < spots.Count ? (Vector2)_cam.WorldToScreenPoint(spots[game.Spot].T.position + Vector3.up * h * 0.5f) : Vector2.zero;
            while (!game.Done)
            {
                var kind = game.Kind; var round = game.Round; open = false;
                Say(kind == HideRound.Clue.Rustle ? "play.hide_tip" : kind == HideRound.Clue.Prints ? "play.hide_prints" : "play.hide_basket");
                Stand(0f, 0f); _a.Trick("wave", 1.1f);
                if (kind == HideRound.Clue.Shuffle) { Clear(); Lay(); yield return UnderBasket(); }
                else
                {
                    // çocuk gözlerini kapatır, Okti saklanır
                    yield return Lids(true);
                    Clear(); Lay();
                    Stand(spots[game.Spot].S, spots[game.Spot].D, "idle", -h * 3f);          // yerin altında: hiç görünmez
                    if (kind == HideRound.Clue.Prints) { Prints(game.Spot, false); if (game.Decoy >= 0) Prints(game.Decoy, true); }
                    yield return Lids(false);
                }
                open = true; tapped = -1; var clock = 0f; _idle = 0f;
                if (first) { first = false; Hint("hide", "play.hide_tip", TipGesture.Tap, right, null); }
                while (game.Round == round)
                {
                    clock += Time.deltaTime; _idle += Time.deltaTime;
                    var spot = game.Spot; var here = spots[spot];
                    // ilk turda kıpırdar ve hışırdar; öbürlerinde yalnız iki yanlıştan ya da uzun beklemeden sonra belli eder
                    var show = game.Hint || _idle > 10f; var alive = kind == HideRound.Clue.Rustle || show;
                    var beat = Mathf.Repeat(clock, show ? 1.5f : 2.6f);
                    if (alive && beat < Time.deltaTime && clock > 0.5f) Audio.Sfx.Play(Audio.SfxKind.Rustle);
                    for (var i = 0; i < spots.Count; i++)
                    {
                        var s = spots[i]; var w = alive && i == spot && beat < 0.6f ? Mathf.Sin(beat * 26f) * 0.05f * (1f - beat / 0.6f) * (show ? 1.8f : 1f) : 0f;
                        s.T.localScale = new Vector3(s.Size.x * (1f + w), s.Size.y * (1f - w), s.Size.z * (1f + w));
                        // sepetler boş duruşta hafifçe nefes alır
                        if (kind == HideRound.Clue.Shuffle) s.T.position = _a.Ground(s.S, s.D);
                    }
                    if (kind == HideRound.Clue.Shuffle) Stand(here.S, here.D, "idle", -h * 3f); else Stand(here.S, here.D, "idle", show ? -h * 0.32f + Mathf.Sin(clock * 3f) * h * 0.08f : -h * 3f);
                    if (tapped >= 0)
                    {
                        var i = tapped; tapped = -1; NoHint(); Audio.Haptics.Light();
                        var decoy = i == game.Decoy; var yes = game.Look(i);
                        if (kind == HideRound.Clue.Shuffle) { open = false; yield return Lift(spots[i], yes); open = !yes; }
                        else Puff.Pop(spots[i].T.position + Vector3.up * h * 0.6f, 0.7f, new Color(0.55f, 0.82f, 0.4f));
                        if (yes)
                        {
                            _count++; if (round < _dots.Count) { _dots[round].color = Color.white; Bump.Play(_dots[round].transform, 0.45f); }
                            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
                            yield return Out(here.S, here.D);
                        }
                        else { Audio.Sfx.Play(Audio.SfxKind.Rustle); if (decoy) StartCoroutine(Crab(spots[i])); }
                    }
                    yield return null;
                }
            }
            open = false;
            yield return Finale();

            void Clear() { foreach (var s in spots) if (s.T != null) Destroy(s.T.gameObject); spots.Clear(); foreach (var t in prints) if (t != null) Destroy(t.gameObject); prints.Clear(); }

            void Lay()
            {
                var n = game.Spots; var gap = wide * 2.1f / Mathf.Max(1, n - 1);
                for (var i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(-1f, 1f, i / (n - 1f)), side = x * wide * (game.Kind == HideRound.Clue.Shuffle ? 0.85f : 1.05f), depth = game.Kind == HideRound.Clue.Shuffle ? 0f : Mathf.Min(_a.Depth, 0.55f) + (i % 2 == 0 ? 0f : 0.35f);
                    var w = Mathf.Clamp(gap * 0.95f, h * 0.6f, h * 1.2f);
                    var t = game.Kind == HideRound.Clue.Shuffle ? HideoutProp.Basket(_a.Root, h * 1.12f, h * 0.98f, i) : HideoutProp.Make(_a.Root, i + game.Round * 2, h * 1.08f, w);
                    t.position = _a.Ground(side, depth); Keep(t.gameObject);
                    if (game.Kind != HideRound.Clue.Shuffle) t.rotation = Quaternion.LookRotation(_a.Away);
                    spots.Add(new Spot { T = t, S = side, D = depth, Size = t.localScale });
                }
            }

            // Okti sepetin altına girer, sepetler yer değiştirir: gözünle takip et
            IEnumerator UnderBasket()
            {
                var goal = spots[game.Spot]; var lift = h * 1.35f;
                foreach (var s in spots) s.T.position += Vector3.up * lift;
                for (var ok = false; !ok;) { ok = Run(goal.S, goal.D, 2.4f); yield return null; }
                _a.Trick("happy", 0.6f);
                for (var t = 0f; t < 0.55f; t += Time.deltaTime) { Stand(goal.S, goal.D); yield return null; }
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
                {
                    foreach (var s in spots) s.T.position = _a.Ground(s.S, s.D) + Vector3.up * lift * (1f - t * t);
                    Stand(goal.S, goal.D, "idle", 0f, -0.12f * t); yield return null;
                }
                foreach (var s in spots) { s.T.position = _a.Ground(s.S, s.D); Puff.Dust(s.T.position, 0.4f, false); }
                Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
                Stand(goal.S, goal.D, "idle", -h * 3f);
                yield return new WaitForSeconds(0.45f);
                var secs = 0.86f;
                foreach (var (a, b) in game.Swaps)
                {
                    Spot p = spots[a], q = spots[b]; float ps = p.S, pd = p.D, qs = q.S, qd = q.D; Audio.Sfx.Play(Audio.SfxKind.Whoosh);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / secs)
                    {
                        var k = t * t * (3f - 2f * t); var arc = Mathf.Sin(k * Mathf.PI) * h * 0.55f;                    // biri önden, öbürü arkadan dolaşır
                        p.S = Mathf.Lerp(ps, qs, k); p.D = Mathf.Lerp(pd, qd, k) - arc * 0.7f; q.S = Mathf.Lerp(qs, ps, k); q.D = Mathf.Lerp(qd, pd, k) + arc;
                        p.T.position = _a.Ground(0f, 0f) + _a.Right * p.S + _a.Away * p.D; q.T.position = _a.Ground(0f, 0f) + _a.Right * q.S + _a.Away * q.D;
                        p.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI) * 5f * Mathf.Sign(ps - qs)); q.T.rotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(k * Mathf.PI) * 5f * Mathf.Sign(ps - qs));
                        yield return null;
                    }
                    p.S = qs; p.D = qd; q.S = ps; q.D = pd; p.T.rotation = q.T.rotation = Quaternion.identity; p.T.position = _a.Ground(p.S, p.D); q.T.position = _a.Ground(q.S, q.D);
                    secs = Mathf.Max(0.62f, secs - 0.06f); yield return new WaitForSeconds(0.1f);
                }
            }

            IEnumerator Lift(Spot s, bool yes)
            {
                if (yes) Stand(s.S, s.D, "idle", 0f, -0.1f);
                var g = _a.Ground(s.S, s.D); Audio.Sfx.Play(Audio.SfxKind.Whoosh);
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { var k = Mathf.Sin(t * Mathf.PI * 0.5f); s.T.position = g + Vector3.up * h * 1.3f * k; s.T.rotation = Quaternion.Euler(-18f * k, 0f, 0f); if (yes) Stand(s.S, s.D); yield return null; }
                if (yes) yield break;
                Puff.Pop(g + Vector3.up * h * 0.3f, 0.5f, new Color(1f, 0.9f, 0.7f));
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { s.T.position = g + Vector3.up * h * 1.3f * (1f - t * t); s.T.rotation = Quaternion.Euler(-18f * (1f - t), 0f, 0f); yield return null; }
                s.T.position = g; s.T.rotation = Quaternion.identity;
            }

            // Okti fırlar: yay çizerek öne atlar, çevresinde yapraklar döner
            IEnumerator Out(float hs, float hd)
            {
                _a.Trick("happy", 0.8f);
                for (var t = 0f; t < 1f; t += Time.deltaTime / 0.75f)
                {
                    Stand(Mathf.Lerp(hs, hs * 0.4f, t), Mathf.Lerp(hd, -0.2f, t), "idle", Mathf.Sin(t * Mathf.PI) * h * 0.9f, 0.1f * Mathf.Cos(t * Mathf.PI));
                    yield return null;
                }
                Puff.Dust(_a.Ground(_side, _depth), 0.9f, false);
                Whirl.Play(_a.Body, h, Whirl.Leaves, 40, 0.7f);
                for (var t = 0f; t < 0.9f; t += Time.deltaTime) { Stand(_side, _depth); yield return null; }
            }

            // iz turu: Okti'nin iri üç loblu izleri ile yengecin küçük izleri ayrı yerlere gider
            void Prints(int to, bool crab)
            {
                var from = new Vector2(crab ? wide * 0.35f * (to > game.Spot ? 1f : -1f) : 0f, -0.35f); var goal = new Vector2(spots[to].S, spots[to].D - h * 0.35f); var len = (goal - from).magnitude; var step = crab ? h * 0.20f : h * 0.30f; var n = Mathf.Max(4, Mathf.RoundToInt(len / step)); var dir = (goal - from).normalized; var perp = new Vector2(-dir.y, dir.x);
                for (var i = 0; i < n; i++)
                {
                    var p = Vector2.Lerp(from, goal, (i + 0.5f) / n) + perp * ((i % 2 == 0 ? 1f : -1f) * h * (crab ? 0.05f : 0.10f) + Mathf.Sin(i * 0.9f) * h * 0.05f);
                    var t = HideoutProp.Print(_a.Root, h * (crab ? 0.17f : 0.24f), crab); t.position = _a.Ground(0f, 0f) + _a.Right * p.x + _a.Away * p.y; var g = _a.Ground(p.x, p.y); t.position = new Vector3(t.position.x, g.y + 0.015f, t.position.z);
                    t.rotation = Quaternion.LookRotation(_a.Right * dir.x + _a.Away * dir.y); Keep(t.gameObject); prints.Add(t);
                }
            }

            // yanlış izin sonunda yengeç: yan yan kaçar
            IEnumerator Crab(Spot s)
            {
                var c = RealAssets.EnvFootprint("p_crab", _a.Root, h * 0.42f); if (c == null) yield break; Keep(c.gameObject); var dir = s.S >= 0f ? 1f : -1f;
                for (var t = 0f; t < 1f && c != null; t += Time.deltaTime / 1.8f)
                {
                    c.position = _a.Ground(s.S, s.D - h * 0.5f) + _a.Right * dir * t * wide * 1.6f + Vector3.up * Mathf.Abs(Mathf.Sin(t * 24f)) * h * 0.05f; c.rotation = Quaternion.LookRotation(ToCam(c.position)) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 24f) * 6f); yield return null;
                }
                if (c != null) Destroy(c.gameObject);
            }
        }

        /// <summary>Göz kapakları: iki yumuşak perde kapanır, "1, 2, 3" sayılır, açılır.</summary>
        private IEnumerator Lids(bool close)
        {
            var old = _root.Find("Lids");
            var lids = old != null ? (RectTransform)old : Ui.Fill(_root, "Lids");
            if (old == null)
                for (var i = 0; i < 2; i++)
                {
                    var r = Ui.Rect(lids, i == 0 ? "Top" : "Bottom", new Vector2(0.5f, i == 0 ? 1f : 0f), Vector2.zero);
                    r.anchorMin = new Vector2(0f, i == 0 ? 1f : 0f); r.anchorMax = new Vector2(1f, i == 0 ? 1f : 0f); r.pivot = new Vector2(0.5f, i == 0 ? 1f : 0f);
                    var im = r.gameObject.AddComponent<Image>(); im.color = new Color(0.12f, 0.2f, 0.42f, 1f); im.raycastTarget = false;
                }
            var full = _root.rect.height * 0.5f + 4f;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { Set(close ? t : 1f - t); if (close) Stand(0f, 0f); yield return null; }
            Set(close ? 1f : 0f);
            if (!close) { Destroy(lids.gameObject); yield break; }
            var num = Candy.Caption(lids, "1", 150, new Vector2(0.5f, 0.5f), new Vector2(300f, 220f));
            for (var i = 1; i <= 3; i++)
            {
                num.text = i.ToString(); Bump.Play(num.transform, 0.3f); Audio.Sfx.Play(Audio.SfxKind.Tap);
                yield return new WaitForSeconds(0.5f);
            }
            Destroy(num.gameObject);

            void Set(float k)
            {
                k = k * k * (3f - 2f * k);
                foreach (RectTransform r in lids) r.sizeDelta = new Vector2(0f, full * k);
            }
        }

        // ------------------------------------------------------------------ ayıklama

        /// <summary>"toy ball|bubble|hide|act|state|close": bulutta ekran görüntüsü için. act: Top'ta çembere nişan alıp atar.</summary>
        public string Debug(string arg)
        {
            switch (arg)
            {
                case "act": StartCoroutine(_toy == PlayToy.Ball ? AutoThrow() : _toy == PlayToy.Bubble ? AutoPop() : Search()); break;
                case "aim": StartCoroutine(AutoThrow(true)); break;
                case "close": Close(); break;
            }
            return $"{_toy} sayı={_count} yer={_side:0.0},{_depth:0.0} alan={_a.Side:0.0}×{_a.Depth:0.0} düzlem={_wide:0.00}×{_tall:0.00} baloncuk={_bubs.Count}";
        }

        private Func<List<Vector2>> _aims;       // deneme dokunuşu: saklanma yerlerinin üst ucu (tutamak), çocuğun da dokunduğu yer

        private IEnumerator Search()
        {
            for (var i = 0; i < 6 && _toy == PlayToy.Hide; i++)
            {
                var at = _aims?.Invoke(); if (at == null || at.Count == 0) yield break;
                _pad.Down?.Invoke(77, at[i % at.Count]); yield return new WaitForSeconds(0.45f);
            }
        }

        private IEnumerator AutoPop() { for (var i = 0; i < 6; i++) { foreach (var b in _bubs.ToArray()) if (b.T != null) { _pad.Down?.Invoke(77, _cam.WorldToScreenPoint(b.T.position)); _pad.Up?.Invoke(77, Vector2.zero); } yield return new WaitForSeconds(0.4f); } }

        private IEnumerator AutoThrow(bool hold = false)
        {
            var hoop = GameObject.Find("hoop"); if (hoop == null) yield break; var rel = hoop.transform.position - _a.Ground(0f, 0f);
            var to = new Vector2(Vector3.Dot(rel, _a.Right) / _wide * 0.40f, (rel.y / _tall - 0.12f) / 2.1f * 0.42f) * Screen.height; var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);
            _pad.Down?.Invoke(77, c); for (var i = 1; i <= 12; i++) { _pad.Move?.Invoke(77, c + to * i / 12f); yield return new WaitForSeconds(0.04f); }
            if (hold) yield return new WaitForSeconds(4f);
            _pad.Up?.Invoke(77, c + to);
        }
    }
}
