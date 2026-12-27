using System;
using System.Collections;
using System.Collections.Generic;
using Pofi.Logic.App;
using Pofi.Logic.Crystal;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Kristal Işığı (Mağara, 22 Aralık 2026): Okti'nin fenerinden çıkan ışını ayna kristallerine dokunup çevirerek kristal çiçeklere ulaştır.
    /// Üç oda; süre ve kaybetme yok, ipucu ücretsiz ve takılınca kendiliğinden gelir. Eski düz "Mağara Keşfi" ekranının yerine.
    /// Kurallar ve oda üretimi: Pofi.Logic.Crystal.
    /// </summary>
    public sealed class CrystalScreen : GameScreen3D
    {
        protected override string Id => "crystal";
        protected override Vector3 Origin => new Vector3(-1200f, 0f, 0f);
        private const string RoomKey = "crystal_room";      // kalıcı oda ilerlemesi (cihaz sayacı)
        private const float Y = 0.62f;                      // ışının yüksekliği

        private sealed class Piece { public Transform T; public Look Look; public float Angle, Goal, Lit, Pop, Turn; public Transform Glow; public Cell Cell; public int X, Z; }

        private CrystalRoom _room;
        private Transform _board, _okti, _pet;
        private Material _ray, _core;
        private Mesh _tube;
        private Look _cavern;
        private readonly Dictionary<(int, int), Piece> _pieces = new Dictionary<(int, int), Piece>();
        private readonly List<(Transform T, float Delay)> _tiles = new List<(Transform, float)>();
        private readonly List<(Transform Halo, Transform Core, Transform Dot)> _beams = new List<(Transform, Transform, Transform)>();
        private int _solved, _hints, _roomNo;
        private readonly List<(Vector3, float, Color, float)> _edge = new List<(Vector3, float, Color, float)>();      // kenardaki kristallerin ışığı: yer, erim, renk, güç
        private float _idle, _build, _traceAt, _bright, _brightGoal;
        private bool _busy, _hintOn;
        private Text _roomText;
        private readonly List<Image> _dots = new List<Image>();
        private Transform _hintRing; private HandHint _hand; private (int X, int Z) _hintAt;

        protected override string HowTo => T("mg.crystal.howto");

        protected override void IntroArt(RectTransform box)
        {
            Ui.IconImage(box, "ui_cmirror", new Vector2(0.38f, 0.45f), 200f);
            Ui.IconImage(box, "ui_cflower", new Vector2(0.63f, 0.45f), 210f);
            Candy.Caption(box, T("crystal.room", App.State.Counters.Total(RoomKey) + 1), 28, new Vector2(0.5f, 0.27f), new Vector2(260f, 46f));
        }

        protected override void BuildWorld()
        {
            App.Stage.SetSkyTones(Theme.Hex("#120E26"), Theme.Hex("#1B1538"), Theme.Hex("#2A2150"), Theme.Hex("#1B1538"), 0f, 0f);
            Ambient("#8C82C4", "#7A70AE", "#4A4274");
            Lamp("Sun", 52f, -28f, new Color(0.86f, 0.84f, 1f), 0.85f);
            Lamp("Rim", 20f, 160f, new Color(0.45f, 0.9f, 1f), 0.6f);
            Nature.Cave(App.Stage, Root3.position + new Vector3(0.3f, 0f, 0.3f));
            var cave = Model("kr_cavern", Root3, new Vector3(0f, -0.35f, 3.2f), 1f, 0f, false, Theme.Hex("#574D80"), 1f);
            _cavern = new Look(cave);
            _ray = ShaderMat("Pofi/Beam", Theme.Hex("#FFE08A")); _ray.SetColor("_Color", new Color(1f, 0.78f, 0.36f)); _ray.SetFloat("_Intensity", 0.75f); _ray.SetFloat("_Soft", 2.2f); _ray.SetFloat("_Fade", 0f); _ray.SetFloat("_Dust", 0.2f);
            _core = ShaderMat("Pofi/Beam", Theme.Hex("#FFF6D8")); _core.SetColor("_Color", new Color(1f, 0.95f, 0.78f)); _core.SetFloat("_Intensity", 1.3f); _core.SetFloat("_Soft", 1f); _core.SetFloat("_Fade", 0f); _core.SetFloat("_Dust", 0f);
            _tube = Cone(1f, 1f, 12);
            _okti = Okti(Root3, out _pet);
            // salonun kenarları: parlayan kristal öbekleri ve mantarlar (tahtanın dışında), arkada üç büyük öbek; ışıkları taşa vurur. y: kr_cavern zemininin o noktadaki yüksekliği (magara.py yazar)
            string[] edge = { "kr_cluster_a", "kr_shroom", "kr_cluster_b", "kr_shroom" }; string[] edgeHex = { "#5FD8F2", "#5FF2C0", "#B48AF0", "#5FF2C0" };
            float[] ex = { -6.6f, -5.6f, 6.5f, 5.7f, -7.6f, 7.7f, -3.4f, 3.6f, 0.2f, -9.2f, 8.9f, -1.6f }, ez = { 2.6f, 4.3f, 1.4f, 3.9f, -0.6f, -1.6f, 5.4f, 5.6f, 6.2f, 5.6f, 5.9f, 8.6f };
            float[] ey = { -0.21f, -0.18f, -0.26f, -0.28f, -0.29f, -0.23f, -0.16f, -0.18f, -0.25f, 0.51f, 0.59f, -0.20f }, big = { 2.3f, 1.9f, 2.1f };
            _edge.Clear();
            for (var i = 0; i < ex.Length; i++)
            {
                var k = i < 9 ? i % 4 : i == 9 ? 0 : 2; var s = i < 9 ? (k % 2 == 0 ? 1.15f : 1.35f) * (1f + 0.12f * (i % 3)) : big[i - 9];
                var gem = k % 2 != 0 ? edge[k] : i == 4 ? "ek_citrine" : i == 6 ? "ek_rose" : k == 0 ? "ek_quartz" : "ek_amethyst"; var hex = i == 4 ? "#F2B65F" : i == 6 ? "#F29AC0" : edgeHex[k];
                Model(gem, Root3, new Vector3(ex[i], ey[i], ez[i]), s, i * 67f, true, Theme.Hex(hex), 1f);
                _edge.Add((new Vector3(ex[i], ey[i] + 0.75f * s, ez[i] - 0.25f), i < 9 ? 4.2f : 7f, Theme.Hex(hex), (k % 2 == 0 ? 1.3f : 0.9f) * (i < 9 ? 1f : 2.2f)));
                if (Nature.On) continue;
                var pool = GainFx.Glow(Root3, Theme.Hex(edgeHex[k]), 0.42f, false); pool.localPosition = new Vector3(ex[i], 0.35f, ez[i] - 0.1f); pool.localScale = Vector3.one * 3.4f;
            }
            _edge.Sort((a, b) => b.Item4.CompareTo(a.Item4));      // güçlüler önce: eski telefonda ilk birkaçı kalır
            // havada süzülen kristal tozu
            var rng = new System.Random(3);
            string[] tint = { "#7FE8F2", "#E6A8FF", "#FFE2A0" };
            for (var i = 0; i < 22; i++)
            {
                var g = GainFx.Glow(Root3, Theme.Hex(tint[i % 3]), 0.7f, false); g.localScale = Vector3.one * Mathf.Lerp(0.10f, 0.26f, (float)rng.NextDouble());
                g.localPosition = new Vector3(Mathf.Lerp(-8f, 8f, (float)rng.NextDouble()), Mathf.Lerp(0.8f, 5f, (float)rng.NextDouble()), Mathf.Lerp(0f, 7f, (float)rng.NextDouble()));
                g.gameObject.AddComponent<DriftMote>().Phase = i * 0.7f;
            }
        }

        protected override void Restart() { _solved = 0; _hints = 0; _roomNo = App.State.Counters.Total(RoomKey) + 1; NewRoom(); }

        private Vector3 At(int x, int z) => new Vector3(x - (_room.W - 1) * 0.5f, 0f, z - (_room.H - 1) * 0.5f);

        private void NewRoom()
        {
            if (_board != null) Destroy(_board.gameObject);
            _board = new GameObject("Board").transform; _board.SetParent(Root3, false);
            _pieces.Clear(); _tiles.Clear(); _beams.Clear(); ClearHint();
            _room = CrystalRoom.Create(Band, _roomNo, _roomNo * 7919 + (int)Band * 131 + _solved);
            for (var x = 0; x < _room.W; x++)
                for (var z = 0; z < _room.H; z++)
                {
                    var c = _room.Cells[x, z]; var root = new GameObject("Cell").transform; root.SetParent(_board, false); root.localPosition = At(x, z);
                    var tile = Model("kr_tile", root, Vector3.zero, 1f, ((x * 7 + z * 13) % 4) * 90f, false, Theme.Hex("#625A86"), 0.9f);
                    new Look(tile).Set((x + z) % 2 == 0 ? new Color(1.10f, 1.08f, 1.04f) : new Color(0.88f, 0.87f, 0.86f));
                    _tiles.Add((root, 0.05f * (x + z)));
                    if (c.Kind == CellKind.Empty) continue;
                    var p = new Piece { Cell = c, X = x, Z = z };
                    var name = c.Kind == CellKind.Mirror ? "kr_mirror" : c.Kind == CellKind.Prism ? "kr_prism" : c.Kind == CellKind.Flower ? "kr_flower" : c.Kind == CellKind.Lantern ? "kr_lantern" : "kr_rock";
                    p.T = Model(name, root, Vector3.zero, c.Kind == CellKind.Lantern ? 0.98f : 0.95f, 0f, true, Theme.Hex("#7FE8F2"), 0.6f);
                    p.Look = new Look(p.T);
                    p.Angle = p.Goal = c.Kind == CellKind.Lantern ? c.Dir * 90f : c.Kind == CellKind.Mirror ? (c.Slash ? -45f : 45f) : c.Kind == CellKind.Rock ? (x * 53 + z * 91) % 360 : 0f;
                    if (c.Kind == CellKind.Lantern || c.Kind == CellKind.Flower)
                    {
                        p.Glow = GainFx.Glow(root, c.Kind == CellKind.Lantern ? Theme.Hex("#FFD56A") : Theme.Hex("#FFB070"), 1.1f, false); p.Glow.localPosition = new Vector3(0f, 0.6f, 0f);
                        p.Glow.localScale = c.Kind == CellKind.Lantern ? Vector3.one * (Nature.On ? 1.5f : 1.9f) : Vector3.zero;
                    }
                    if (c.Kind == CellKind.Mirror && c.Fixed) p.Look.Set(new Color(0.66f, 0.70f, 0.78f));
                    p.T.localRotation = Quaternion.Euler(0f, p.Angle, 0f);
                    _pieces[(x, z)] = p;
                }
            _build = 0f; _busy = false; _idle = 0f; _brightGoal = 0f;
            Redraw(); PlaceCamera();
        }

        private void PlaceCamera()
        {
            const float pitch = 50f, fov = 36f;
            var tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var dist = Mathf.Max((_room.W + 3.6f) * 0.5f / (tan * Aspect), (_room.H + 2.4f) * 0.5f * Mathf.Sin(pitch * Mathf.Deg2Rad) / tan + 1.6f);
            var dir = Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward;
            Cam.transform.SetPositionAndRotation(Root3.position + new Vector3(0f, 0.3f, 0.35f) - dir * dist, Quaternion.Euler(pitch, 0f, 0f));
            Cam.fieldOfView = fov;
            _okti.localPosition = new Vector3(-(_room.W * 0.5f + 0.85f), -0.27f, -_room.H * 0.5f + 0.7f);
            // 4:3 ekranda yana sığmaz: görünen sol kenarın içinde, tahtanın ön köşesinde durur
            var edge = -tan * Aspect * (dist - 1.6f) + 0.75f;
            if (_okti.localPosition.x < edge) _okti.localPosition = new Vector3(edge, -0.27f, -_room.H * 0.5f - 0.55f);
            _okti.localScale = Vector3.one * 0.8f; _okti.localRotation = Quaternion.Euler(0f, 142f, 0f);
        }

        protected override void BuildHud()
        {
            _roomText = GoldKit.CurrencyPill(Hud, "ui_cflower", new Vector2(0f, 1f), new Vector2(150f * GoldKit.K * 0.5f + 40f, -70f));
            _dots.Clear();
            for (var i = 0; i < CrystalRun.Rooms; i++)
            {
                var d = Ui.IconImage(Hud, "ui_crystal", new Vector2(0.5f, 1f), 74f, new Vector2((i - 1) * 86f, -66f));
                if (d != null) _dots.Add(d.GetComponent<Image>());
            }
            var b = Candy.Round(Hud, Candy.White, "ui_search", 128f, new Vector2(1f, 0f), new Vector2(-104f, 118f), () => ShowHint(true));
            Candy.Caption(b.transform, T("crystal.hint"), 26, new Vector2(0.5f, 0f), new Vector2(170f, 40f), new Vector2(0f, -14f));
            if (Played == 0) ShowHint(false);
            UpdateHud();
        }

        private void UpdateHud()
        {
            if (_roomText != null) _roomText.text = _room.Lit.Count + "/" + _room.Flowers;
            for (var i = 0; i < _dots.Count; i++) if (_dots[i] != null) _dots[i].color = i < _solved ? Color.white : new Color(0.35f, 0.32f, 0.5f, 0.6f);
        }

        // ------------------------------------------------------------ ışın

        /// <summary>Işın yolunu yeniden kurar; parçalar fenerden çiçeğe doğru sırayla uzar (ışığın yolculuğu görünür).</summary>
        private void Redraw()
        {
            foreach (var b in _beams) { Destroy(b.Halo.gameObject); Destroy(b.Core.gameObject); Destroy(b.Dot.gameObject); }
            _beams.Clear(); _traceAt = 0f;
            foreach (var r in _room.Rays)
            {
                var d = new Vector3(CrystalRoom.DX[r.Dir], 0f, CrystalRoom.DZ[r.Dir]); var from = At(r.X, r.Z) + Vector3.up * Y;
                Transform Tube(Material m) { var t = Shape("Ray", _board, _tube, m, from); t.localRotation = Quaternion.LookRotation(d); t.localScale = Vector3.zero; return t; }
                var dot = GainFx.Glow(_board, Theme.Hex("#FFE6A0"), 0.9f, false); dot.localPosition = from; dot.localScale = Vector3.zero;
                _beams.Add((Tube(_ray), Tube(_core), dot));
            }
        }

        private void DrawBeams(float dt)
        {
            _traceAt += dt / 0.055f; var pulse = 1f + 0.12f * Mathf.Sin(Time.time * 4f);
            for (var i = 0; i < _beams.Count && i < _room.Rays.Count; i++)
            {
                var r = _room.Rays[i]; var len = Mathf.Clamp01(_traceAt - r.Order) * (r.Ends ? 0.58f : 1f); var b = _beams[i];
                b.Halo.localScale = len <= 0f ? Vector3.zero : new Vector3(0.17f * pulse, 0.17f * pulse, len); b.Core.localScale = len <= 0f ? Vector3.zero : new Vector3(0.045f, 0.045f, len);
                b.Dot.localScale = len <= 0f ? Vector3.zero : Vector3.one * ((r.Ends ? 0.7f : 0.42f) * pulse);
                b.Dot.localPosition = b.Halo.localPosition + b.Halo.localRotation * Vector3.forward * len;
            }
            var end = 0; foreach (var r in _room.Rays) end = Mathf.Max(end, r.Order);
            foreach (var kv in _pieces)
            {
                var p = kv.Value;
                if (p.Cell.Kind == CellKind.Flower)
                {
                    var on = _room.Lit.Contains(kv.Key) && _traceAt > OrderAt(kv.Key) + 1f;
                    if (on && p.Lit <= 0f) { p.Pop = 1f; Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Light(); }
                    p.Lit = Mathf.MoveTowards(p.Lit, on ? 1f : 0f, dt * 3f); p.Pop = Mathf.MoveTowards(p.Pop, 0f, dt * 1.8f);
                    p.T.localScale = Vector3.one * (Mathf.Lerp(0.78f, 1.05f, p.Lit) + Mathf.Sin(p.Pop * Mathf.PI) * 0.28f);
                    p.T.localRotation = Quaternion.Euler(0f, p.Turn = (p.Turn + p.Lit * dt * 24f) % 360f, 0f);
                    p.Look.Set(Color.Lerp(new Color(0.40f, 0.42f, 0.62f), new Color(1.25f, 1.12f, 0.95f), p.Lit), 0.55f * (1f - p.Lit));
                    if (p.Glow != null) p.Glow.localScale = Vector3.one * p.Lit * (2.2f + 0.2f * Mathf.Sin(Time.time * 3f));
                }
                else if (p.Cell.Kind == CellKind.Mirror)
                {
                    p.Angle = Mathf.MoveTowards(p.Angle, p.Goal, dt * 420f); p.Pop = Mathf.MoveTowards(p.Pop, 0f, dt * 3f);
                    p.T.localRotation = Quaternion.Euler(0f, p.Angle, 0f); p.T.localScale = Vector3.one * (1f + Mathf.Sin(p.Pop * Mathf.PI) * 0.14f);
                }
            }
        }

        private int OrderAt((int X, int Z) f)
        {
            foreach (var r in _room.Rays) if (r.X + CrystalRoom.DX[r.Dir] == f.X && r.Z + CrystalRoom.DZ[r.Dir] == f.Z) return r.Order;
            return 0;
        }

        // ------------------------------------------------------------ akış

        protected override void Tick(float dt)
        {
            PlaceCamera();
            _build += dt;
            foreach (var t in _tiles)                                  // taşlar dalga dalga yerden yükselir
            {
                var k = Mathf.Clamp01((_build - t.Delay) / 0.45f); var e = 1f - Mathf.Pow(1f - k, 3f);
                var p = t.T.localPosition; p.y = Mathf.Lerp(-2.6f, 0f, e) + Mathf.Sin(k * Mathf.PI) * 0.12f; t.T.localPosition = p;
            }
            var ready = _build > 0.05f * (_room.W + _room.H) + 0.5f;
            _bright = Mathf.MoveTowards(_bright, _brightGoal, dt * 1.4f);
            _cavern.Set(Color.Lerp(Nature.On ? Color.white : new Color(0.62f, 0.60f, 0.80f), Nature.On ? new Color(1.14f, 1.12f, 1.08f) : new Color(1.18f, 1.10f, 1.2f), _bright));
            if (ready) DrawBeams(dt);
            Lights();
            if (!Playing || _busy || !ready) return;
            _idle += dt;
            if (DebugAuto) { if (_idle > 0.8f) { var h = _room.Hint(); if (h.HasValue) Turn(h.Value.X, h.Value.Z); } return; }
            if (Pointer(out var pos, out var began) && began && OnPlane(pos, 0.45f, out var at)) Tap(at);
            if (_idle > CrystalRun.HintAfter && !_hintOn) ShowHint(false);
        }

        /// <summary>Fenerin, açan çiçeklerin ve kenardaki kristallerin ışığı yakındaki taşa ve arkadaşın yüzüne vurur.</summary>
        private void Lights()
        {
            if (!Nature.On) return;
            Nature.LampsBegin(); var o = Root3.position; var f = 1f + 0.05f * Mathf.Sin(Time.time * 7.3f) + 0.04f * Mathf.Sin(Time.time * 11.9f);
            foreach (var p in _pieces.Values) if (p.Cell.Kind == CellKind.Lantern) Nature.Lamp(p.T.position + Vector3.up * 0.6f, 3.6f, new Color(1f, 0.72f, 0.36f), 1.6f * f);
            foreach (var p in _pieces.Values) if (p.Cell.Kind == CellKind.Flower) Nature.Lamp(p.T.position + Vector3.up * 0.7f, 3f, new Color(1f, 0.70f, 0.46f), 1.3f * p.Lit);
            for (var i = 0; i < _edge.Count; i++) Nature.Lamp(o + _edge[i].Item1, _edge[i].Item2, _edge[i].Item3, _edge[i].Item4 * (0.92f + 0.08f * Mathf.Sin(Time.time * 0.9f + i * 1.7f)) * (1f + 0.25f * _bright));
            Nature.LampsEnd();
        }

        private void Tap(Vector3 at)
        {
            (int X, int Z)? best = null; var bd = 0.85f;
            foreach (var kv in _pieces)
            {
                if (!_room.CanTurn(kv.Key.Item1, kv.Key.Item2)) continue;
                var c = At(kv.Key.Item1, kv.Key.Item2); var d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(at.x, at.z));
                if (d < bd) { bd = d; best = kv.Key; }
            }
            if (best.HasValue) Turn(best.Value.X, best.Value.Z);
        }

        private void Turn(int x, int z)
        {
            if (!_room.Turn(x, z)) return;
            var p = _pieces[(x, z)]; p.Goal = p.Goal > 0f ? -45f : 45f; p.Pop = 1f; _idle = 0f;
            Audio.Sfx.Play(Audio.SfxKind.Clink); Audio.Haptics.Light();
            if (_hintOn && _hintAt == (x, z)) ClearHint();
            Redraw(); UpdateHud();
            if (_room.Solved) StartCoroutine(Solved());
        }

        private IEnumerator Solved()
        {
            _busy = true; ClearHint();
            var last = 0; foreach (var r in _room.Rays) last = Mathf.Max(last, r.Order);
            // ilerleme ve ödül animasyondan ÖNCE kaydedilir: ışığın akışı sürerken çıkan çocuk emeğini yitirmez
            _solved++; App.State.Counters.SetMax(RoomKey, _roomNo); _roomNo++; App.Save();
            if (_solved >= CrystalRun.Rooms) Earn(CrystalRun.Stars(_solved, _hints), CrystalRun.Xp(_solved, _hints));
            yield return new WaitForSeconds(0.1f + last * 0.055f + 0.35f);
            _brightGoal = 1f;
            UpdateHud();
            Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
            RealAssets.Play(_pet, "happy");
            StarSparkles.Around(App.Overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.3f, 0.22f), 18, _solved, 1.6f);
            Say.Say(T("crystal.good." + (1 + _solved % 3)), 1.8f);
            yield return new WaitForSeconds(1.9f);
            if (_solved < CrystalRun.Rooms) { NewRoom(); UpdateHud(); yield break; }
            Confetti.Burst(App.Overlay.transform, 60, 2.4f);
            yield return new WaitForSeconds(0.8f);
            Results(T("crystal.done"), CrystalRun.Stars(_solved, _hints), new[] { ("ui_cflower", T("crystal.rooms", _solved)) }, CrystalRun.Xp(_solved, _hints),
                T("runner.fact_title"), T("crystal.fact." + (1 + Played % 8)), "ui_crystal", T("crystal.next"));
        }

        private void ShowHint(bool asked)
        {
            if (_busy || _room.Solved) return;
            var h = _room.Hint(); if (!h.HasValue) return;
            ClearHint(); _hintOn = true; _hintAt = h.Value; _idle = 0f; if (asked) _hints++;
            var c = At(h.Value.X, h.Value.Z);
            _hintRing = GainFx.Glow(_board, Theme.Hex("#FFE27A"), 1.2f, true); _hintRing.localPosition = c + Vector3.up * 0.06f; _hintRing.localRotation = Quaternion.Euler(90f, 0f, 0f); _hintRing.localScale = Vector3.one * 1.7f;
            _hintRing.gameObject.AddComponent<PulseRing>();
            _hand = Hand(() => (Anchor(c + new Vector3(0.5f, 0.6f, -0.5f)), Anchor(c + Vector3.up * 0.5f)));
        }

        private void ClearHint()
        {
            _hintOn = false;
            if (_hintRing != null) Destroy(_hintRing.gameObject); _hintRing = null;
            if (_hand != null) Destroy(_hand.gameObject); _hand = null;
        }

        public override string Debug(string arg)
        {
            if (arg == "state") return $"oda {_roomNo} ({_room.W}x{_room.H}) çözülen {_solved} çiçek {_room.Lit.Count}/{_room.Flowers} hamle {_room.Moves}";
            if (arg == "hint") { ShowHint(true); return "ipucu"; }
            if (arg != null && arg.StartsWith("room ") && int.TryParse(arg.Substring(5), out var n)) { _roomNo = n; NewRoom(); UpdateHud(); return "oda " + n; }
            return base.Debug(arg);
        }
    }

    /// <summary>Havada ağır ağır süzülen ışık tanesi.</summary>
    public sealed class DriftMote : MonoBehaviour
    {
        public float Phase; private Vector3 _p; private bool _ok;
        private void Update()
        {
            if (!_ok) { _p = transform.localPosition; _ok = true; }
            var t = Time.time * 0.35f + Phase; transform.localPosition = _p + new Vector3(Mathf.Sin(t) * 0.6f, Mathf.Sin(t * 1.7f) * 0.35f, Mathf.Cos(t * 0.8f) * 0.4f);
        }
    }

    /// <summary>Yerde nefes alan ipucu halkası.</summary>
    public sealed class PulseRing : MonoBehaviour
    {
        private Vector3 _s; private void Awake() => _s = transform.localScale;
        private void Start() => _s = transform.localScale;
        private void Update() => transform.localScale = _s * (1f + 0.14f * Mathf.Sin(Time.time * 4.5f));
    }
}
