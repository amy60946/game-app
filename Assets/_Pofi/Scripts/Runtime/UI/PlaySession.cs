using System;
using System.Collections;
using System.Collections.Generic;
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
        public void OnPointerDown(PointerEventData e) => Down?.Invoke(e.pointerId, e.position);
        public void OnDrag(PointerEventData e) => Move?.Invoke(e.pointerId, e.position);
        public void OnPointerUp(PointerEventData e) => Up?.Invoke(e.pointerId, e.position);
    }

    /// <summary>
    /// "Oyna" (22 Aralık 2026, kullanıcı: "sadece bir tuşa basılıyor, bir aksiyonla harmanlansın"): Okti ile gerçekten oynanan üç oyun.
    /// Top: parmakla at, Okti koşup kafa/ayak/zıplayışla karşılar, geri atar. Baloncuk: basılı tut, büyüsün; dokunarak ya da Okti'nin
    /// sıçrayışıyla patlasın. Saklambaç: gözler kapanır, Okti saklanır, kıkırdayan çalıyı bul. Kaybetme, süre ve puan yok; çarpı her an
    /// kapatır. Adada ve evde aynı oyun (<see cref="IPlayActor"/>). Bitince <c>done(true)</c>: mevcut ritim ve ödül işler.
    /// Kurallar <see cref="Logic.Pet.BallPass"/> ve arkadaşlarında, testli.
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
            var layer = Ui.Fill(_root, "Pick");
            var order = PlayToys.Order((int)(_app.LocalNow.Date - new DateTime(2026, 1, 1)).TotalDays);
            Candy.Caption(layer, T("play.pick"), 64, new Vector2(0.5f, 1f), new Vector2(1200f, 100f), new Vector2(0f, -110f));
            for (var i = 0; i < order.Length; i++)
            {
                var toy = order[i];
                // günün önerisi ortada ve biraz büyük
                var x = i == 0 ? 0f : i == 1 ? -330f : 330f;
                var (b, _, _) = GoldKit.Icon3D(layer, IconOf(toy), i == 0 ? 210f : 170f, new Vector2(0.5f, 0f), new Vector2(x, 200f), Theme.Hex("#27467E"),
                    () => { Destroy(layer.gameObject); Play(toy); }, T(KeyOf(toy)), GoldKit.Tone.Green, i * 0.3f);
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

        private void Dots(int n)
        {
            var row = Ui.Rect(_root, "Dots", new Vector2(0.5f, 1f), new Vector2(n * 62f, 60f), new Vector2(0f, -64f));
            for (var i = 0; i < n; i++)
            {
                var r = Ui.Rect(row, "D" + i, new Vector2(0f, 0.5f), new Vector2(50f, 50f), new Vector2(31f + i * 62f, 0f));
                var im = r.gameObject.AddComponent<Image>(); im.sprite = GoldKit.Star; im.raycastTarget = false; im.color = new Color(1f, 1f, 1f, 0.35f);
                _dots.Add(im);
            }
        }

        private void Tick(int i)
        {
            _count = Mathf.Max(_count, i + 1);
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
            Confetti.Burst(_root, 60, 1.8f);
            if (!_a.Trick("dance", 1.9f) && !_a.Trick("spin", 1.6f)) _a.Trick("happy", 1.4f);
            InkHeart.Spawn(_a.Body, _a.Height);
            for (var t = 0f; t < 1.9f; t += Time.deltaTime) { Stand(_side, _depth); yield return null; }
            Finish(true);
        }

        // ------------------------------------------------------------------ TOP

        private bool _held, _tapped;
        private Vector2 _from, _now;
        private float _downAt;
        private BallThrow? _throw;
        private int _finger = int.MinValue;

        private IEnumerator Ball()
        {
            var pass = new BallPass();
            Dots(BallPass.Goal);
            var r = 0.17f * Mathf.Max(0.75f, _a.Height / 1.7f);
            var ball = Keep(BeachBall.Prop(r)).transform;
            _pad.Down = (id, p) => { if (_finger != int.MinValue) return; _finger = id; _held = true; _from = _now = p; _downAt = Time.unscaledTime; _tapped = true; };
            _pad.Move = (id, p) => { if (id == _finger) _now = p; };
            _pad.Up = (id, p) =>
            {
                if (id != _finger) return;
                _finger = int.MinValue; _held = false; _now = p;
                var h = Mathf.Max(1f, Screen.height);
                _throw = BallThrow.From((p.x - _from.x) / h, (p.y - _from.y) / h, Time.unscaledTime - _downAt);
            };
            Func<Vector2> screenBall = () => _cam.WorldToScreenPoint(ball.position);
            Func<Vector2> screenPet = () => _cam.WorldToScreenPoint(Body(0.8f));
            if (FirstTime("ball")) Hint("ball", "play.ball_tip", TipGesture.Slide, screenBall, screenPet);
            var volley = false;
            while (true)
            {
                // elde: top ekranın altında, parmağı izler
                _throw = null; var hold = 0f;
                while (_throw == null && !volley)
                {
                    hold += Time.deltaTime; _idle += Time.deltaTime;
                    if (_held) NoHint();
                    else if (_idle > 5f) Hint("ball", "play.ball_tip", TipGesture.Slide, screenBall, screenPet);
                    var drag = _held ? (_now - _from) / Mathf.Max(1f, Screen.height) : Vector2.zero;
                    ball.position = Vector3.Lerp(ball.position, Hand(drag), 1f - Mathf.Exp(-18f * Time.deltaTime));
                    ball.Rotate(_cam.transform.right, 40f * Time.deltaTime, UnityEngine.Space.World);
                    // Okti sabırsızlanır: sağa sola sallanır, arada zıplar
                    var beat = Mathf.Repeat(hold, 2.4f);
                    var up = beat > 1.9f && !Theme.ReduceMotion ? Mathf.Sin((beat - 1.9f) / 0.5f * Mathf.PI) * 0.22f * _a.Height : 0f;
                    Stand(_side, _depth, "idle", up, up > 0f ? 0.06f : 0f);
                    yield return null;
                }
                var th = _throw ?? new BallThrow(ThrowKind.Arc, UnityEngine.Random.Range(-0.8f, 0.8f), 0.1f, 1.1f, 0.85f);
                NoHint(); _throw = null;
                Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light();
                yield return Fly(ball, r, th);
                var fresh = pass.Pass(th.Kind);
                Tick(pass.Passes - 1);
                if (fresh && pass.Passes > 1) StarSparkles.Around(_root, new Vector2(0.5f, 0.6f), new Vector2(0.18f, 0.2f), 7, pass.Passes, 1f);
                if (pass.Done)
                {
                    // final: Okti topu havaya diker, iner inmez kutlar
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 1.1f)
                    {
                        ball.position = Body(1.1f) + Vector3.up * (r + Mathf.Sin(t * Mathf.PI) * _a.Height * 1.1f);
                        ball.Rotate(_a.Right, 500f * Time.deltaTime, UnityEngine.Space.World);
                        Stand(_side, _depth);
                        yield return null;
                    }
                    Puff.Pop(ball.position, 0.8f, new Color(1f, 0.85f, 0.3f));
                    Destroy(ball.gameObject);
                    yield return Finale();
                    yield break;
                }
                // geri atış: ele yakınken dokunulursa beklemeden paslaşma sürer (altın iz)
                volley = false; _tapped = false;
                var a = ball.position; var secs = 0.95f;
                for (var t = 0f; t < 1f; t += Time.deltaTime / secs)
                {
                    ball.position = Vector3.Lerp(a, Hand(Vector2.zero), t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * _a.Height * 0.55f;
                    ball.Rotate(_cam.transform.right, -420f * Time.deltaTime, UnityEngine.Space.World);
                    Run(0f, 0f, 2.6f);
                    if (_tapped && t < 0.55f) _tapped = false;     // erken dokunuş sayılmaz, ceza da yok
                    if (_tapped) { volley = true; _finger = int.MinValue; _held = false; break; }
                    yield return null;
                }
                _throw = null;
                if (volley) { Puff.Pop(ball.position, 0.6f, new Color(1f, 0.82f, 0.25f)); Audio.Sfx.Play(Audio.SfxKind.Sparkle); }
                else Audio.Sfx.Play(Audio.SfxKind.Tap);
            }
        }

        /// <summary>Topun "elde" yeri: kameranın önünde, ekranın alt ortasında; parmakla biraz kayar.</summary>
        private Vector3 Hand(Vector2 drag)
        {
            var pet = _a.Ground(0f, 0f);
            var d = Mathf.Clamp(Vector3.Distance(_cam.transform.position, pet) * 0.55f, 1.4f, 4f);
            var p = _cam.ViewportToWorldPoint(new Vector3(0.5f, 0.2f, d));
            return p + (_cam.transform.right * Mathf.Clamp(drag.x, -0.5f, 0.5f) + _cam.transform.up * Mathf.Clamp(drag.y, -0.15f, 0.5f)) * d * 0.45f;
        }

        /// <summary>Top uçar, Okti yetişir ve atışın türüne göre karşılar.</summary>
        private IEnumerator Fly(Transform ball, float r, BallThrow th)
        {
            float s = th.Side * _a.Side, dp = th.Depth * (th.Depth > 0f ? _a.Depth : 0.8f);
            var h = _a.Height;
            var a = ball.position; var g = _a.Ground(s, dp);
            var touch = th.Kind == ThrowKind.Roll ? r : th.Kind == ThrowKind.High ? h * 1.45f : th.Kind == ThrowKind.Far ? h * 0.75f : h * 1.02f + r;
            var b = g + Vector3.up * touch;
            var dist = new Vector2(s - _side, dp - _depth).magnitude;
            var speed = Mathf.Max(1.6f, dist / (th.Seconds * 0.78f));
            for (var t = 0f; t < 1f; t += Time.deltaTime / th.Seconds)
            {
                var p = Vector3.Lerp(a, b, t);
                if (th.Kind == ThrowKind.Roll)
                {
                    // yere iner, küçük sekmelerle yuvarlanır
                    var fall = Mathf.Clamp01(t / 0.3f);
                    p.y = Mathf.Lerp(a.y, g.y + r, fall * fall) + (t > 0.3f ? Mathf.Abs(Mathf.Sin((t - 0.3f) * 13f)) * 0.18f * (1f - t) : 0f);
                }
                else p.y += Mathf.Sin(t * Mathf.PI) * th.Apex * h;
                ball.position = p;
                ball.Rotate(_cam.transform.right, 520f * Time.deltaTime, UnityEngine.Space.World);
                var there = Run(s, dp, speed);
                if (there && th.Kind == ThrowKind.High && t > 0.72f)
                    Stand(s, dp, "idle", Mathf.Sin((t - 0.72f) / 0.28f * Mathf.PI * 0.5f) * h * 0.5f, 0.1f);   // tepeye sıçrar
                yield return null;
            }
            Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
            Puff.Pop(b, 0.45f, new Color(1f, 0.95f, 0.7f));
            // karşılama: kafa (zıplama), ayak (dönüş), tepede yakalama, uzakta kapıp sevinme
            var clip = th.Kind == ThrowKind.Roll ? "spin" : th.Kind == ThrowKind.Far ? "wave" : "happy";
            if (!_a.Trick(clip, 0.6f)) _a.Trick("happy", 0.6f);
            var top = th.Kind == ThrowKind.High ? h * 0.5f : 0f;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.34f)
            {
                var up = top * (1f - t * t) + (th.Kind == ThrowKind.Arc ? Mathf.Sin(t * Mathf.PI) * 0.2f * h : 0f);
                Stand(s, dp, "idle", up, -0.14f * Mathf.Sin(t * Mathf.PI));
                ball.position = b + Vector3.up * Mathf.Sin(t * Mathf.PI * 0.5f) * 0.35f * h;
                ball.Rotate(_a.Right, 700f * Time.deltaTime, UnityEngine.Space.World);
                yield return null;
            }
            if (top > 0f) Puff.Dust(_a.Ground(s, dp), 0.6f, false);
        }

        // ------------------------------------------------------------------ BALONCUK

        private sealed class Bub { public Transform T; public Vector3 V; public float Size, Age, Phase; public Color Tint; }
        private readonly List<Bub> _bubs = new List<Bub>();
        private static readonly Color[] BubTints =
        {
            new Color(0.62f, 0.9f, 1f, 0.95f), new Color(1f, 0.75f, 0.9f, 0.95f), new Color(0.8f, 1f, 0.75f, 0.95f), new Color(1f, 0.92f, 0.65f, 0.95f),
        };

        private IEnumerator Bubbles()
        {
            var game = new BubbleBlow();
            Dots(BubbleBlow.Goal);
            Bub blow = null; var held = 0f; var made = 0; var next = 2.4f; Bub chase = null;
            var h = _a.Height;
            _pad.Down = (id, p) =>
            {
                var hit = At(p);
                if (hit != null) { PopIt(hit); return; }
                if (_finger != int.MinValue || _bubs.Count >= BubbleBlow.MaxAlive) return;
                _finger = id; _now = p; held = 0f; NoHint();
                blow = new Bub { Tint = BubTints[made++ % BubTints.Length], Phase = UnityEngine.Random.value * 6f };
                blow.T = Keep(BubbleQuad(blow.Tint)).transform;
                Audio.Sfx.Play(Audio.SfxKind.Rustle);
            };
            _pad.Move = (id, p) =>
            {
                if (id == _finger) _now = p;
                else { var hit = At(p); if (hit != null) PopIt(hit); }
            };
            _pad.Up = (id, p) => { if (id == _finger) Release(); };
            Func<Vector2> centre = () => new Vector2(Screen.width * 0.5f, Screen.height * 0.3f);
            if (FirstTime("bubble")) Hint("bubble", "play.bubble_tip", TipGesture.Tap, centre, null);

            while (!game.Done)
            {
                var dt = Time.deltaTime;
                _idle += dt;
                if (_idle > 6f && _bubs.Count == 0 && blow == null) Hint("bubble", "play.bubble_tip", TipGesture.Tap, centre, null);
                if (blow != null)
                {
                    held += dt; _idle = 0f;
                    blow.Size = BubbleBlow.Size(held) * h * 0.42f;
                    blow.T.position = _cam.ScreenToWorldPoint(new Vector3(_now.x, _now.y, Dist() * 0.6f));
                    Shape(blow, held);
                    if (held > BubbleBlow.FullSeconds + 0.5f) Release();   // tam büyüdü: kendiliğinden kopar
                }
                for (var i = _bubs.Count - 1; i >= 0; i--)
                {
                    var b = _bubs[i];
                    b.Age += dt;
                    var home = _a.Ground(0f, 0f) + Vector3.up * h * 0.95f;
                    // Okti'nin yanına süzülür, sonra çevresinde yavaşça alçalıp yükselir
                    b.V = Vector3.Lerp(b.V, (home + _a.Right * Mathf.Sin(b.Phase + b.Age * 0.5f) * _a.Side + Vector3.up * Mathf.Sin(b.Phase * 2f + b.Age * 0.9f) * h * 0.45f - b.T.position) * 0.6f, 1f - Mathf.Exp(-1.2f * dt));
                    b.T.position += b.V * dt;
                    Shape(b, b.Age);
                    if (b.Age > 9f) PopIt(b);
                }
                // Okti en yakın baloncuğun altına koşar, sıçrayıp burnuyla patlatır
                next -= dt;
                if (chase != null && !_bubs.Contains(chase)) chase = null;
                if (next <= 0f && _bubs.Count > 0)
                {
                    if (chase == null) foreach (var b in _bubs) if (b.Age > 1.6f && (chase == null || b.T.position.y < chase.T.position.y)) chase = b;
                    if (chase != null)
                    {
                        var rel = chase.T.position - _a.Ground(0f, 0f);
                        if (Run(Mathf.Clamp(Vector3.Dot(rel, _a.Right), -_a.Side, _a.Side), Mathf.Clamp(Vector3.Dot(rel, _a.Away), -0.4f, _a.Depth), 3f))
                        {
                            _a.Trick("happy", 0.6f);
                            var popped = false;
                            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
                            {
                                Stand(_side, _depth, "idle", Mathf.Sin(t * Mathf.PI) * h * 0.55f, 0.08f * Mathf.Cos(t * Mathf.PI));
                                if (!popped && t > 0.4f) { popped = true; if (_bubs.Contains(chase)) PopIt(chase); }
                                yield return null;
                            }
                            Puff.Dust(_a.Ground(_side, _depth), 0.4f, false);
                            chase = null; next = 2.6f;
                        }
                    }
                    else Stand(_side, _depth);
                }
                else Stand(_side, _depth);
                yield return null;
            }
            // son baloncuk patladı: dokunma kapanır, şişirilen yarım baloncuk bırakılır (silinmiş nesne listeye girmesin)
            _pad.Down = null; _pad.Move = null; _pad.Up = null; _finger = int.MinValue;
            if (blow != null && blow.T != null) Destroy(blow.T.gameObject);
            blow = null;
            while (_bubs.Count > 0) { PopIt(_bubs[0]); yield return new WaitForSeconds(0.08f); }
            yield return Finale();

            float Dist() => Mathf.Clamp(Vector3.Distance(_cam.transform.position, _a.Ground(0f, 0f)), 2f, 8f);
            void Release()
            {
                _finger = int.MinValue;
                if (blow == null) return;
                blow.V = _cam.transform.forward * 1.2f + Vector3.up * 0.5f;
                _bubs.Add(blow); blow = null;
                Audio.Sfx.Play(Audio.SfxKind.Whoosh);
            }
            void PopIt(Bub b)
            {
                if (!_bubs.Remove(b)) return;
                Puff.Pop(b.T.position, b.Size, b.Tint);
                Destroy(b.T.gameObject);
                Audio.Sfx.Play(game.Popped % 3 == 2 ? Audio.SfxKind.Chime : Audio.SfxKind.Pop); Audio.Haptics.Light();
                game.Pop(); Tick(game.Popped - 1);
            }
        }

        private Bub At(Vector2 p)
        {
            foreach (var b in _bubs)
            {
                var c = _cam.WorldToScreenPoint(b.T.position);
                var edge = _cam.WorldToScreenPoint(b.T.position + _cam.transform.right * b.Size * 0.5f);
                var rad = Mathf.Max(Screen.height * 0.05f, Vector2.Distance(c, edge) * 1.25f);   // küçük parmağa pay
                if (c.z > 0f && Vector2.Distance(p, c) < rad) return b;
            }
            return null;
        }

        private static void Shape(Bub b, float t)
        {
            var w = Theme.ReduceMotion ? 0f : 0.05f * Mathf.Sin(t * 5f + b.Phase);
            b.T.localScale = new Vector3(b.Size * (1f + w), b.Size * (1f - w), 1f);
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

        // ------------------------------------------------------------------ SAKLAMBAÇ

        private IEnumerator Hide()
        {
            var game = new HideRound(Environment.TickCount);
            Dots(HideRound.Rounds);
            var h = _a.Height;
            var spots = new List<(Transform T, float S, float D, Vector3 Size)>();
            var tapped = -1;
            _pad.Down = (id, p) =>
            {
                var best = Screen.height * 0.16f;
                for (var i = 0; i < spots.Count; i++)
                {
                    var c = (Vector2)_cam.WorldToScreenPoint(spots[i].T.position + Vector3.up * h * 0.5f);
                    var d = Vector2.Distance(p, c);
                    if (d < best) { best = d; tapped = i; }
                }
                // iki saklanma yeri ekranda üst üste geldiyse dokunuş doğru olana sayılır: tur tıkanmaz
                if (tapped >= 0 && game.Spot < spots.Count && (spots[tapped].T.position - spots[game.Spot].T.position).magnitude < h * 0.6f) tapped = game.Spot;
            };
            var first = FirstTime("hide");
            while (!game.Done)
            {
                // çocuk gözlerini kapatır, Okti saklanır
                Stand(0f, 0f); _a.Trick("wave", 1.1f);
                yield return Lids(true);
                foreach (var s in spots) if (s.T != null) Destroy(s.T.gameObject);
                spots.Clear();
                var n = game.Spots;
                for (var i = 0; i < n; i++)
                {
                    var x = Mathf.Lerp(-1f, 1f, i / (n - 1f));
                    float side = x * Mathf.Max(1.2f, _a.Side) * 1.05f, depth = Mathf.Min(_a.Depth, 0.5f) + (i % 2 == 0 ? 0f : 0.35f);
                    var t = _a.Hideout((i + game.Round * 2) % 5, h * 1.05f, Mathf.Clamp(Mathf.Max(1.2f, _a.Side) * 2.1f / (n - 1f) * 0.92f, h * 0.6f, h * 1.25f));
                    if (t == null) { t = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; t.localScale = Vector3.one * h; }
                    t.position = _a.Ground(side, depth);
                    Keep(t.gameObject);
                    spots.Add((t, side, depth, t.localScale));
                }
                var round = game.Round; tapped = -1;
                var (_, hs, hd, _) = spots[game.Spot];
                Stand(hs, hd, "idle", -h * 3f);          // yerin altında: hiç görünmez
                yield return Lids(false);
                var clock = 0f; _idle = 0f;
                if (first) { first = false; Hint("hide", "play.hide_tip", TipGesture.Tap, () => _cam.WorldToScreenPoint(spots[game.Spot].T.position + Vector3.up * h * 0.5f), null); }
                while (game.Round == round)
                {
                    clock += Time.deltaTime; _idle += Time.deltaTime;
                    var spot = game.Spot;
                    // saklandığı yer arada bir titrer ve kıkırdar; iki yanlıştan ya da uzun beklemeden sonra başı görünür
                    var show = game.Hint || _idle > 9f;
                    var every = show ? 1.5f : 2.6f;
                    var beat = Mathf.Repeat(clock, every);
                    if (beat < Time.deltaTime && clock > 0.5f) Audio.Sfx.Play(Audio.SfxKind.Rustle);
                    for (var i = 0; i < spots.Count; i++)
                    {
                        var s = spots[i];
                        var w = i == spot && beat < 0.6f ? Mathf.Sin(beat * 26f) * 0.05f * (1f - beat / 0.6f) * (show ? 1.8f : 1f) : 0f;
                        s.T.localScale = new Vector3(s.Size.x * (1f + w), s.Size.y * (1f - w), s.Size.z * (1f + w));
                    }
                    Stand(hs, hd, "idle", show ? -h * 0.35f + Mathf.Sin(clock * 3f) * h * 0.08f : -h * 3f);
                    if (tapped >= 0)
                    {
                        var i = tapped; tapped = -1; NoHint();
                        var at = spots[i].T.position + Vector3.up * h * 0.7f;
                        Puff.Pop(at, 0.7f, new Color(0.55f, 0.82f, 0.4f));
                        Audio.Haptics.Light();
                        if (game.Look(i))
                        {
                            Tick(game.Round - 1);
                            Audio.Sfx.Play(Audio.SfxKind.Success);
                            // Okti fırlar: yay çizerek öne atlar, döner
                            _a.Trick("happy", 0.8f);
                            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.75f)
                            {
                                Stand(Mathf.Lerp(hs, hs * 0.4f, t), Mathf.Lerp(hd, -0.2f, t), "idle", Mathf.Sin(t * Mathf.PI) * h * 0.9f, 0.1f * Mathf.Cos(t * Mathf.PI));
                                yield return null;
                            }
                            Puff.Dust(_a.Ground(_side, _depth), 0.9f, false);
                            StarSparkles.Around(_root, new Vector2(0.5f, 0.5f), new Vector2(0.2f, 0.22f), 9, game.Round, 1.1f);
                            for (var t = 0f; t < 0.7f; t += Time.deltaTime) { Stand(_side, _depth); yield return null; }
                        }
                        else Audio.Sfx.Play(Audio.SfxKind.Rustle);
                    }
                    yield return null;
                }
            }
            yield return Finale();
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

        /// <summary>"toy ball|bubble|hide|act|state|close": bulutta ekran görüntüsü için.</summary>
        public string Debug(string arg)
        {
            var c = new Vector2(Screen.width * 0.5f, Screen.height * 0.25f);
            switch (arg)
            {
                case "act":
                    if (_toy == PlayToy.Ball) { _pad.Down?.Invoke(77, c); _pad.Up?.Invoke(77, c + new Vector2(UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(0.1f, 0.5f)) * Screen.height); }
                    else if (_toy == PlayToy.Bubble) StartCoroutine(Blow(c));
                    else StartCoroutine(Search());
                    break;
                case "close": Close(); break;
            }
            return $"{_toy} sayı={_count} yer={_side:0.0},{_depth:0.0} alan={_a.Side:0.0}×{_a.Depth:0.0} baloncuk={_bubs.Count}";
        }

        private IEnumerator Search()
        {
            for (var i = 0; i < 9 && _toy == PlayToy.Hide; i++)
            { _pad.Down?.Invoke(77, new Vector2(Screen.width * (0.1f + i * 0.1f), Screen.height * 0.45f)); yield return new WaitForSeconds(0.25f); }
        }

        private IEnumerator Blow(Vector2 c)
        {
            _pad.Down?.Invoke(77, c); yield return new WaitForSeconds(0.9f); _pad.Up?.Invoke(77, c);
        }
    }
}
