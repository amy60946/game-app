using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Ceviz Yakala (hindistan cevizi bahçesi, 23 Aralık 2026; eski düz sepet oyununun yerine). Palmiye hışırdar, çocuk neyin düşeceğine bakar, Okti'yi
    /// başındaki sepetle altına götürür; yalnız Kıskaç'ın siparişindekiler sayılır. Üç sipariş el arabasını doldurur, sonra ceviz yağmuru başlar.
    /// Kurallar: <see cref="NutOrders"/>.
    /// </summary>
    public sealed class CoconutScreen : OutdoorGame
    {
        protected override string Id => "coconut";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Catch, Ui.Icon("gd_basket"), (Ui.Icon("ui_coconut"), Color.white), (Ui.Icon("food_banana"), Color.white), (Ui.Icon("ui_date"), Color.white));
        protected override Vector3 Origin => new Vector3(-1500f, 0f, -900f);
        private const float PlayZ = 0.2f, PalmZ = 0.95f;

        private sealed class Fly { public Transform T; public Vector3 From, To; public float K, Sec, Arc, Spin, Rest; public Transform Into; public bool Sfx; }
        private NutOrders _g; private readonly List<NutEvent> _ev = new List<NutEvent>(); private readonly Dictionary<Falling, Transform> _fruit = new Dictionary<Falling, Transform>(); private readonly List<Transform> _crowns = new List<Transform>(), _inBasket = new List<Transform>(); private readonly List<float> _shake = new List<float>(); private readonly List<Fly> _fly = new List<Fly>(); private readonly List<(Transform T, float Left)> _sand = new List<(Transform, float)>();
        private int _pile; private Transform _okti, _pet, _basket, _cart, _crab; private float _x, _v, _tall = 1.6f, _squash, _end, _crabHop, _hop; private RectTransform _strip; private readonly List<(NutKind Kind, Image Icon)> _slots = new List<(NutKind, Image)>(); private HandHint _hand; private bool _photo, _paid, _saidWrong; private int _bag; private string _clip;

        protected override void BuildWorld() { App.Stage.SetSkyTones(Theme.Hex("#3FA2EC"), Theme.Hex("#8FD2F8"), Theme.Hex("#E9F7FB"), Theme.Hex("#D5EDF7"), 0.9f, 1f); Ambient("#B9DAEE", "#C8BEA6", "#A28F70"); Lamp("Sun", 46f, -34f, new Color(1f, 0.95f, 0.85f), 1.28f); Lamp("Rim", 26f, 160f, new Color(0.78f, 0.93f, 1f), 0.35f); Haze("#CDE8F4", 0.5f, 30f, 70f); RealSky(-34f); }

        private static float Shore(float x) => 7.5f + 0.7f * Mathf.Sin(x * 0.33f) + 0.35f * Mathf.Sin(x * 0.9f + 1f);
        private static float Ground(float x, float z) => 0.03f * Mathf.Sin(x * 1.7f + z) * Mathf.Sin(z * 1.3f) - Mathf.Max(0f, z - Shore(x) + 2.2f) * 0.15f + Mathf.Max(0f, Mathf.Abs(x) - 7f) * 0.09f;

        /// <summary>Denizin tabanı: kumsal + açıktaki iki kayanın eteği (dibinde köpük ve sığ turkuaz olmazsa kaya suyun üstünde asılı duruyor gibi görünür).</summary>
        private static float Bed(float x, float z) => Mathf.Max(Ground(x, z), Mathf.Max(Skirt(x + 17f, z - 27f, 2.1f), Skirt(x - 20f, z - 33f, 4.4f)));
        private static float Skirt(float x, float z, float r) => Mathf.Min(0.1f, -0.30f - (Mathf.Sqrt(x * x + z * z) - r) * 0.55f);

        protected override void Restart()
        {
            NewSet("Grove"); Rnd = new System.Random(DaySeed); _g = new NutOrders(Band, DaySeed); _fruit.Clear(); _crowns.Clear(); _shake.Clear(); _fly.Clear(); _sand.Clear(); _inBasket.Clear(); _x = _v = _squash = _end = _crabHop = _hop = 0f; _photo = _paid = _saidWrong = false; _clip = null;
            Land("Beach", Ground, (x, z, y) => { var n = Mathf.PerlinNoise(x * 0.5f + 3f, z * 0.5f); var c = Color.Lerp(Sand, Sand * 0.93f, n); c = Color.Lerp(c, new Color(0.74f, 0.62f, 0.44f), Mathf.InverseLerp(Shore(x) - 1.9f, Shore(x) - 0.4f, z) * 0.7f); c = Color.Lerp(c, Color.Lerp(GrassDark, Grass, n), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.2f, 8.2f, Mathf.Abs(x) + n * 1.5f))); c.a = c.g > c.r ? 0f : 1f; return c; }, -30f, 30f, -8f, Nature.On ? 30f : 16f, 0.5f, 256, -4.2f);
            if (RealSea(Bed, -0.30f, -45f, -10f, 90f) == null) Sea(-110f, 110f, 5f, 130f, 1.6f, (x, z) => (z - Shore(x)) * 1.1f, 0.06f).localPosition = Vector3.down * 0.30f;
            for (var i = 0; i < _g.Palms; i++) { var k = (int)NutOrders.Tree(i); var p = GroveCraft.Palm(k, Set, out var cr); var c = GroveCraft.Crown(k); p.localPosition = new Vector3(_g.PalmX(i) - c.x, -0.04f, PalmZ - c.z - GroveCraft.Hang(k).z - (PalmZ - PlayZ)); _crowns.Add(cr); _shake.Add(0f); }
            for (var i = 0; i < 12; i++) { var s = i % 2 == 0 ? -1f : 1f; var x = s * R(6.6f, 16f); var z = R(1.5f, 7f); Model("palm", Set, new Vector3(x, Ground(x, z) - 0.1f, z), R(0.95f, 1.35f), R(0f, 360f), true, Grass, 5f); }
            for (var i = 0; i < 9; i++) { var s = i % 2 == 0 ? -1f : 1f; var x = s * R(4.6f, 11f); var z = R(3.4f, 7.4f); Rock(i % 3 == 0 ? RockKind.Slab : RockKind.Boulder, i % 5, new Vector3(x, Ground(x, z) - 0.2f, z), R(0.35f, 0.95f), R(0f, 360f)); } Rock(RockKind.Spire, 2, new Vector3(-17f, -2.3f, 27f), 3.8f, 30f); Rock(RockKind.Boulder, 1, new Vector3(20f, -2.6f, 33f), 4.4f, 90f);
            var green = new List<Plant>(); for (var i = 0; i < 90; i++) { var s = i % 2 == 0 ? -1f : 1f; green.Add(new Plant { Kind = i % 5 == 0 ? PlantKind.Fern : i % 5 == 1 ? PlantKind.Daisy : i % 5 == 2 ? PlantKind.Clover : PlantKind.Shrub, X = s * R(6.8f, 17f), Z = R(-4f, 6.5f), Yaw = R(0f, 360f), Scale = R(0.7f, 1.2f), Tone = R(0f, 1f) }); } Plants(green, Ground);
            Clouds.Spawn(Set, new Vector3(0f, 22f, 46f), 105f, 10, -6f, 14f, 11f, 63, 12f, 168f);
            var right = _g.PalmX(_g.Palms - 1) + 1.95f; _cart = GroveCraft.Cart(Set); _cart.localPosition = new Vector3(right, 0f, -0.15f); _cart.localRotation = Quaternion.Euler(0f, 16f, 0f); _crab = RealAssets.Env("res_kiskac", Set, 1.15f); if (_crab != null) { _crab.localPosition = new Vector3(right + 0.15f, 0f, 1.35f); _crab.localRotation = Quaternion.Euler(0f, 195f, 0f); }
            _okti = Okti(Set, out _pet); _okti.localPosition = new Vector3(0f, 0f, PlayZ); _okti.localRotation = Quaternion.Euler(0f, 180f, 0f); _tall = 0f; foreach (var r in _okti.GetComponentsInChildren<SkinnedMeshRenderer>()) _tall = Mathf.Max(_tall, (r.bounds.max.y - Root3.position.y) / 1.06f); if (_tall < 0.8f || _tall > 2.6f) _tall = 1.55f;
            _basket = GroveCraft.Basket(Set); Anim("idle"); Draw(0f); PlaceCamera();
        }

        // ------------------------------------------------------------ gösterge: sipariş kâğıdı

        protected override void BuildHud()
        {
            Say.Say(T("nut.go"), 4f); Audio.Voice.Say(T("nut.go")); Order(); if (Played < 2) _hand = Hand(() => { var y = Anchor(new Vector3(0f, 0.9f, PlayZ)).y; return (new Vector2(0.32f, y), new Vector2(0.68f, y)); });
        }

        private static string Icon(NutKind k) => k == NutKind.Banana ? "food_banana" : k == NutKind.Date ? "ui_date" : k == NutKind.Golden ? "ui_coconut_gold" : "ui_coconut";

        private void Order()
        {
            if (_strip != null) Destroy(_strip.gameObject); _slots.Clear(); if (_g.Shower || _g.Order >= _g.Orders.Count) return; var o = _g.Orders[_g.Order]; var n = o.Values.Sum(); _strip = Ui.Rect(Hud, "Order", new Vector2(0.5f, 1f), new Vector2(n * 104f + 150f, 136f), new Vector2(0f, -88f)); InfoBar.Paper(_strip.gameObject.AddComponent<Image>()); Ui.IconImage(_strip, "res_crab", new Vector2(0f, 0.5f), 100f, new Vector2(66f, 0f)); var i = 0;
            foreach (var p in o) for (var k = 0; k < p.Value; k++) { var r = Ui.IconImage(_strip, Icon(p.Key), new Vector2(0f, 0.5f), 96f, new Vector2(168f + i++ * 104f, 0f)); var im = r != null ? r.GetComponentInChildren<Image>() : null; if (im == null) continue; im.color = new Color(1f, 0.97f, 0.90f, 0.46f); /* istenen meyve kendi rengiyle, yarı saydam */ if (k < p.Value - _g.Left[p.Key]) im.color = Color.white; /* teslim sürerken yakalanan yeni siparişte tikli gelir */ _slots.Add((p.Key, im)); } Bump.Play(_strip, 0.25f);
        }
        private void Tick1(NutKind k) { var i = _slots.FindIndex(s => s.Icon.color.a < 0.9f && s.Kind == k); if (i < 0) return; _slots[i].Icon.color = Color.white; Bump.Play(_slots[i].Icon.transform, 0.45f); }

        // ------------------------------------------------------------ oyun

        protected override void Tick(float dt)
        {
            if (Playing && !_g.Done)
            {
                var to = _x; if (DebugAuto) to = _g.Bot(_x); else if (Pointer(out var pos, out _)) { to = AtX(pos); if (_hand != null && _g.Caught > 0) { Destroy(_hand.gameObject); _hand = null; } } var edge = _g.PalmX(_g.Palms - 1) + 0.75f; to = Mathf.Clamp(to, -edge, edge); var was = _x; _x = Mathf.MoveTowards(Mathf.Lerp(_x, to, 1f - Mathf.Exp(-13f * dt)), to, dt * 0.6f); _v = Mathf.Lerp(_v, dt > 0f ? (_x - was) / dt : 0f, 1f - Mathf.Exp(-12f * dt));
                _ev.Clear(); _g.Step(dt, _x, _ev); foreach (var e in _ev) On(e);
            }
            else { _v = Mathf.Lerp(_v, 0f, 1f - Mathf.Exp(-8f * dt)); if (Playing) Finale(dt); }
            Draw(dt); PlaceCamera();
        }
        private float AtX(Vector2 pos) { var ray = Cam.ScreenPointToRay(pos); var k = (Root3.position.z + PlayZ - ray.origin.z) / Mathf.Max(0.01f, ray.direction.z); return ray.origin.x + ray.direction.x * k - Root3.position.x; }
        private float Rim => _tall + 0.42f;
        private Vector3 HangAt(Falling f) { var k = (int)NutOrders.Tree(f.Palm); return new Vector3(_g.PalmX(f.Palm), 0f, PlayZ) + new Vector3(0f, GroveCraft.Crown(k).y + GroveCraft.Hang(k).y, 0f); }

        private void On(NutEvent e)
        {
            var f = e.Item; Transform t = null; if (f != null) _fruit.TryGetValue(f, out t);
            switch (e.Kind)
            {
                case NutEventKind.Shake: t = GroveCraft.Fruit((int)f.Kind, Set); if (t == null) break; _fruit[f] = t; t.localPosition = HangAt(f); _shake[f.Palm] = 1f; Audio.Sfx.Play(Audio.SfxKind.Rustle); for (var i = 0; i < 4; i++) Puff.Pop(Root3.position + HangAt(f) + new Vector3(R(-0.5f, 0.5f), R(0f, 0.5f), 0f), R(0.05f, 0.10f), Theme.Hex(i % 2 == 0 ? "#8CC65A" : "#C4DE8A")); break;
                case NutEventKind.Drop: if (f.Kind != NutKind.Leaf) Audio.Sfx.Play(Audio.SfxKind.Whoosh); break;
                case NutEventKind.Caught:
                    _fruit.Remove(f); _squash = 1f; Audio.Sfx.Note(_g.Shower ? _g.Caught % 5 : Mathf.Min(4, _slots.Count(s => s.Icon.color.a > 0.9f)), false); Audio.Sfx.Play(f.Kind == NutKind.Golden ? Audio.SfxKind.Sparkle : Audio.SfxKind.Pop); Audio.Haptics.Light(); Tick1(e.As); if (f.Kind == NutKind.Golden && !_g.Shower) Say.Say(T("nut.golden"), 3f);
                    if (t != null) { t.SetParent(_basket, true); if (_inBasket.Count == 0) _pile = 0; var n = _pile++ % 14; var a = n * 2.4f; t.localPosition = new Vector3(Mathf.Cos(a) * (n % 6 == 0 ? 0f : 0.24f), 0.22f + 0.13f * (n / 6) + 0.03f * (n % 2), Mathf.Sin(a) * (n % 6 == 0 ? 0f : 0.22f)); t.localRotation = Quaternion.Euler(R(-30f, 30f), R(0f, 360f), R(-30f, 30f)); _inBasket.Add(t); if (_inBasket.Count > 14) { Destroy(_inBasket[0].gameObject); _inBasket.RemoveAt(0); } } break;
                case NutEventKind.Bounced:
                    _fruit.Remove(f); _squash = 0.5f; Audio.Sfx.Play(Audio.SfxKind.Clink); if (t != null) { var s = R(0f, 1f) > 0.5f ? 1f : -1f; _fly.Add(new Fly { T = t, From = t.localPosition, To = new Vector3(_x + s * R(1.1f, 1.7f), 0.14f, PlayZ - R(0.3f, 0.9f)), Sec = 0.8f, Arc = 0.9f, Spin = 300f * s, Rest = 2.6f }); } if (!_saidWrong) { _saidWrong = true; Say.Say(T("nut.wrong"), 4f); Audio.Voice.Say(T("nut.wrong")); } break;
                case NutEventKind.Missed: _fruit.Remove(f); if (t != null) _fly.Add(new Fly { T = t, From = t.localPosition, To = new Vector3(t.localPosition.x, f.Kind == NutKind.Leaf ? 0.05f : 0.14f, PlayZ - 0.1f), Sec = f.Kind == NutKind.Leaf ? 0.8f : 0.22f, Spin = 90f, Rest = 2.6f, Sfx = f.Kind != NutKind.Leaf }); break;
                case NutEventKind.OrderDone: StartCoroutine(Deliver()); break;
                case NutEventKind.Finished: if (!_paid) { _paid = true; Pay(); } break;      // ödül bittiği AN: o karede çıkan da alır
                case NutEventKind.Shower: Say.Say(T("nut.shower"), 4f); Audio.Voice.Say(T("nut.shower")); if (_strip != null) Destroy(_strip.gameObject, 0.8f); _strip = null; _slots.Clear(); break;
            }
        }

        /// <summary>Sipariş tamam: sepettekiler birer birer arabaya uçar, Kıskaç zıplar, yeni kâğıt gelir.</summary>
        private IEnumerator Deliver()
        {
            Audio.Sfx.Play(Audio.SfxKind.Success); _hop = 1f; var all = _inBasket.ToList(); _inBasket.Clear(); var last = _g.Order; for (var i = 0; i < all.Count; i++) { var t = all[i]; if (t == null) continue; t.SetParent(Set, true); _fly.Add(new Fly { T = t, From = t.localPosition, To = _cart.localPosition + _cart.localRotation * new Vector3(-0.45f + 0.22f * ((i + last * 2) % 5), 0.62f + 0.13f * (last - 1), -0.22f + 0.22f * (i % 3)), Sec = 0.7f, Arc = 1.7f, Spin = 200f, Rest = -1f, Sfx = true }); _crabHop = 1f; yield return new WaitForSeconds(0.11f); }
            yield return new WaitForSeconds(0.7f); if (Set == null || _g.Shower || _g.Order >= _g.Orders.Count) yield break; Order(); var say = T(_g.Order == 1 ? "nut.order2" : "nut.order3"); Say.Say(say, 4f); Audio.Voice.Say(say);
        }

        private void Finale(float dt)
        {
            var was = _end; _end += dt; if (was < 0.2f && _end >= 0.2f) { StartCoroutine(Deliver()); Confetti.Burst(App.Overlay.transform, 70, 3f); Anim("happy"); Say.Say(T("nut.done"), 4f); Audio.Voice.Say(T("nut.done")); } if (!_paid) { _paid = true; Pay(); }
            if (!_photo && _end > 2.4f) { _photo = true; Photo(); } if (_end > 4.6f) Results(T("nut.done_title"), -1, new[] { ("food_coconut", "+" + _bag) }, Mathf.Min(40, 10 + _g.Caught), T("whale.fact_title"), T("nut.fact." + (1 + Played % 4)), "ui_coconut");
        }

        /// <summary>Yakalananlardan iki üç ceviz çantaya girer (Kıskaç'ın isteği ve rehberin ceviz adımı bunları sayar).</summary>
        private void Pay()
        {
            Earn(-1, Mathf.Min(40, 10 + _g.Caught)); _bag = Mathf.Clamp(_g.Coconuts / 4, 2, 3); var item = App.Data.Item(Gathering.CoconutItem); if (item == null) return;
            App.SaveTogether(() => { App.State.Inventory.Add(item, _bag); App.RecordActivity("coconuts_caught", _g.Coconuts); App.RecordActivity("coconut_picked", _bag); if (App.State.Inventory.CountOf(item.Id) >= Logic.App.Guide.CoconutsNeeded && Logic.App.Guide.Is(App.State, App.Level, "coconut")) App.RecordActivity("coconuts_ready"); });
        }

        // ------------------------------------------------------------ çizim

        private void Anim(string clip) { if (_clip == clip || _pet == null) return; _clip = clip; RealAssets.Play(_pet, clip, clip != "happy"); }

        private void Draw(float dt)
        {
            var t = Time.time; _squash = Mathf.MoveTowards(_squash, 0f, dt * 3.4f); _hop = Mathf.MoveTowards(_hop, 0f, dt * 1.6f); _crabHop = Mathf.MoveTowards(_crabHop, 0f, dt * 2.2f); var sq = _squash * Mathf.Cos((1f - _squash) * 13f) * 0.12f; var run = Mathf.Abs(_v); if (Playing && !_g.Done) Anim(run > 2.4f ? "run" : run > 0.35f ? "walk" : "idle"); var bob = run > 0.35f ? 0.035f * Mathf.Abs(Mathf.Sin(t * 11f)) : 0.012f * Mathf.Sin(t * 2.4f); var up = 0.42f * Mathf.Sin(_hop * Mathf.PI);
            _okti.localPosition = new Vector3(_x, up, PlayZ); _okti.localRotation = Quaternion.Slerp(_okti.localRotation, Quaternion.Euler(0f, 180f - Mathf.Clamp(_v * 24f, -78f, 78f), 0f), 1f - Mathf.Exp(-10f * dt)); _okti.localScale = new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f); _basket.localPosition = new Vector3(_x - _v * 0.012f, _tall * (1f - sq) - 0.06f + bob + up, PlayZ); _basket.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(_v * 2.6f, -11f, 11f)); _basket.localScale = new Vector3(1f + sq, 1f - sq, 1f + sq);
            for (var i = 0; i < _crowns.Count; i++) { _shake[i] = Mathf.MoveTowards(_shake[i], 0f, dt / Mathf.Max(0.3f, _g.Shake)); var s = _shake[i]; _crowns[i].localRotation = Quaternion.Euler(2f * Mathf.Sin(t * 1.1f + i) + 6f * s * Mathf.Sin(t * 27f), 3f * Mathf.Sin(t * 0.8f + i * 2f), 2f * Mathf.Sin(t * 1.4f + i) + 7f * s * Mathf.Sin(t * 31f)); }
            foreach (var p in _fruit) { var f = p.Key; var from = HangAt(f); if (f.State == NutState.Shaking) { var k = Mathf.Clamp01(f.T * 5f); p.Value.localPosition = from; p.Value.localRotation = Quaternion.Euler(0f, 0f, 16f * Mathf.Sin(t * 24f)); p.Value.localScale = Vector3.one * (f.Kind == NutKind.Banana ? 1.05f : 1f) * k * (1.25f + 0.08f * Mathf.Sin(t * 12f)); } else { var k = Mathf.Clamp01(f.T / _g.FallTime(f)); var leaf = f.Kind == NutKind.Leaf; p.Value.localPosition = new Vector3(Mathf.Lerp(from.x, f.X, k) + (leaf ? 0.35f * Mathf.Sin(k * 9f) * (1f - k) : 0f), Mathf.Lerp(from.y, Rim, leaf ? k : Mathf.Lerp(k, k * k, 0.6f)), PlayZ); p.Value.localScale = Vector3.one * (f.Kind == NutKind.Banana ? 1.05f : 1f) * 1.2f; p.Value.localRotation = leaf ? Quaternion.Euler(20f * Mathf.Sin(k * 9f), k * 200f, 25f * Mathf.Cos(k * 9f)) : Quaternion.Euler(0f, 0f, (f.Palm % 2 == 0 ? 1f : -1f) * k * 200f); } }
            for (var i = _fly.Count - 1; i >= 0; i--) { var f = _fly[i]; if (f.T == null) { _fly.RemoveAt(i); continue; } f.K = Mathf.Min(1f, f.K + dt / f.Sec); f.T.localPosition = Vector3.Lerp(f.From, f.To, f.K) + Vector3.up * f.Arc * 4f * f.K * (1f - f.K); f.T.Rotate(0f, 0f, f.Spin * dt, Space.World); if (f.K < 1f) continue; _fly.RemoveAt(i); if (f.Sfx) { Audio.Sfx.Play(Audio.SfxKind.Tap); Puff.Dust(f.T.position, 0.3f, true); } if (f.Rest > 0f) _sand.Add((f.T, f.Rest)); else f.T.localScale = Vector3.one * 0.85f; }
            for (var i = _sand.Count - 1; i >= 0; i--) { var (o, left) = _sand[i]; left -= dt; if (o == null) { _sand.RemoveAt(i); continue; } if (left < 0.5f) o.localScale = Vector3.one * Mathf.Clamp01(left * 2f) * 1.2f; if (left <= 0f) { Destroy(o.gameObject); _sand.RemoveAt(i); } else _sand[i] = (o, left); }
            if (_crab != null) { var y = 0.5f * Mathf.Sin(_crabHop * Mathf.PI); _crab.localPosition = new Vector3(_crab.localPosition.x, y, _crab.localPosition.z); _crab.localRotation = Quaternion.Euler(0f, 195f + 7f * Mathf.Sin(t * 1.8f), 3f * Mathf.Sin(t * 3.1f)); }
        }

        private void PlaceCamera()
        {
            var wide = Mathf.InverseLerp(1.95f, 1.33f, Aspect); var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_end - 0.2f) / 2.2f)); var side = _g.PalmX(_g.Palms - 1) * 0.16f; var eye = Vector3.Lerp(new Vector3(side + _x * 0.10f, 2.75f, -7.9f - wide * 2.4f), new Vector3(_cart.localPosition.x * 0.62f, 1.9f, -5.6f - wide * 1.6f), e); var to = Vector3.Lerp(new Vector3(side + _x * 0.14f, 2.35f, 1f), new Vector3(_cart.localPosition.x * 0.62f, 1.25f, 0.4f), e); Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = 44f; if (e > 0f) _x = Mathf.Lerp(_x, _cart.localPosition.x - 1.75f, e * 0.06f);
        }

        public override string Debug(string arg) { if (arg == "state") return "sipariş " + _g.Order + " yakalanan " + _g.Caught + " canlı " + _g.Live.Count + (_g.Shower ? " yağmur" : "") + (_g.Done ? " bitti" : "") + " boy " + _tall.ToString("0.00"); return base.Debug(arg); }
    }
}
