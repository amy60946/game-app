using System;
using System.Collections.Generic;
using Pofi.Logic.App;
using Pofi.Logic.Reef;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Mercan Koyu (Yüzme Koyu, 22 Aralık 2026): Okti parmağın gösterdiği yere yüzer; solmuş mercan bahçelerindeki çöpleri toplayınca bahçe
    /// dalga dalga renklenir, balıklar döner ve bir deniz dostu gelir. Serbest keşif: can, süre, ceza yok. Eski üç şeritli yüzme
    /// ekranının yerine. Kurallar: Pofi.Logic.Reef.
    /// </summary>
    public sealed partial class ReefScreen : OutdoorGame
    {
        protected override string Id => "reef";
        protected override Vector3 Origin => new Vector3(-1500f, 0f, 0f);
        private static readonly int BedsId = Shader.PropertyToID("_Beds");
        private static readonly string[] Corals = { "rf_coral_a", "rf_coral_b", "rf_coral_c", "rf_kelp" };
        private static readonly string[] Trash = { "rf_bottle", "rf_bag", "rf_can" };

        private sealed class Plant { public Transform T; public Look Look; public float Dist, Pop, Size; }
        private sealed class Bed { public Garden G; public List<Plant> Plants = new List<Plant>(); public float Alive; public Transform Column, Friend; public List<Transform> Fish = new List<Transform>(); }
        private sealed class Item { public Transform T; public Func<bool> Taken; public Vector3 Home; public float Gone, Spin; }

        private ReefDive _dive;
        private Transform _set, _okti, _tilt, _pet;
        private Material _bedMat, _column;
        private Mesh _cone;
        private readonly List<Bed> _beds = new List<Bed>();
        private readonly List<Item> _litter = new List<Item>(), _shells = new List<Item>();
        private readonly List<(Transform T, Bubbles J)> _jets = new List<(Transform, Bubbles)>();
        private readonly List<Transform> _air = new List<Transform>(), _guide = new List<Transform>();
        private readonly List<ReefEvent> _events = new List<ReefEvent>();
        private readonly Vector4[] _bedData = new Vector4[8];
        private Vector3 _camAt; private float _heading, _endTimer, _airTimer; private bool _ending, _moved; private int _airNext;
        private Text _litterText, _shellText; private HandHint _hand;

        protected override string HowTo => T("mg.reef.howto", App.State.PetName);

        protected override void IntroArt(RectTransform box)
        {
            Candy.Caption(box, T("reef.friends", SeaFriends.MetCount(App), SeaFriends.Ids.Length), 28, new Vector2(0.5f, 0.27f), new Vector2(360f, 46f));
            for (var i = 0; i < SeaFriends.Ids.Length; i++)       // tanışılanlar renkli, ötekiler gölge: merak
                Ui.IconImage(box, SeaFriends.Icon(i), new Vector2(0.5f, 0.45f), 108f, new Vector2((i - 3.5f) * 112f, 0f), SeaFriends.Met(App, i) ? Color.white : new Color(0.12f, 0.25f, 0.38f, 0.35f));
        }

        protected override void BuildWorld()
        {
            Ambient("#A9DDE8", "#7FBFD0", "#5C93A0");
            Lamp("Sun", 58f, 24f, new Color(0.96f, 1f, 0.92f), 1.15f);
            Lamp("Rim", 20f, 190f, new Color(0.45f, 0.85f, 1f), 0.6f);
            _bedMat = ShaderMat("Pofi/Seabed", Theme.Hex("#D8CB98")); _bedMat.SetVector("_Origin", Origin); _bedMat.SetFloat("_HalfW", ReefDive.HalfW);
            DepthTones();
            Shape("Sand", Root3, Quad(-60f, -30f, 60f, 150f), _bedMat, Vector3.zero).GetComponent<MeshRenderer>().receiveShadows = true;
            _column = ShaderMat("Pofi/Beam", Theme.Hex("#BFF4FF")); _column.SetColor("_Color", new Color(0.75f, 1f, 0.92f)); _column.SetFloat("_Intensity", 0.34f); _column.SetFloat("_Soft", 1.8f); _column.SetFloat("_Fade", 0.9f);
            _cone = Cone(1f, 0.55f, 20);
            _okti = new GameObject("Diver").transform; _okti.SetParent(Root3, false);
            _tilt = Okti(_okti, out _pet, "glasses_snorkel"); _tilt.localScale = Vector3.one * 0.95f;
            for (var i = 0; i < 14; i++) { var g = GainFx.Glow(Root3, Theme.Hex("#D8FAFF"), 0.8f, true); g.gameObject.AddComponent<FaceCamera>(); g.localScale = Vector3.zero; _air.Add(g); }
            for (var i = 0; i < 3; i++) { var g = GainFx.Glow(Root3, Theme.Hex("#FFF2A0"), 0.9f, false); g.localScale = Vector3.zero; _guide.Add(g); }
        }

        protected override void Restart()
        {
            if (_set != null) Destroy(_set.gameObject);
            _set = new GameObject("Dive").transform; _set.SetParent(Root3, false); Set = _set;
            _swimAnim = null;   // önceki turun kutlama duruşunda kalmasın
            _beds.Clear(); _litter.Clear(); _shells.Clear(); _jets.Clear();
            var seed = Environment.TickCount; _dive = new ReefDive(Band, Played + 1, seed, SeaFriends.Order(App, seed));
            var rng = new System.Random(seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            foreach (var g in _dive.Gardens)
            {
                var bed = new Bed { G = g };
                for (var i = 0; i < 9; i++)
                {
                    var a = i * 2.4f + R(-0.2f, 0.2f); var d = 0.55f + 0.95f * Mathf.Sqrt(i) + R(-0.15f, 0.15f); var size = R(0.95f, 1.5f) * (i == 0 ? 1.35f : 1f);
                    var t = Model(Corals[i % Corals.Length], _set, new Vector3(g.X + Mathf.Cos(a) * d, 0f, g.Z + Mathf.Sin(a) * d), size, R(0f, 360f), i < 5, Theme.Hex("#FF7F7A"), 0.8f);
                    var p = new Plant { T = t, Look = new Look(t), Dist = d, Size = 1f }; p.Look.Set(new Color(0.8f, 0.86f, 0.9f), 0.92f); bed.Plants.Add(p);
                }
                bed.Column = Shape("Column", _set, _cone, _column, new Vector3(g.X, 0f, g.Z)); bed.Column.localRotation = Quaternion.LookRotation(Vector3.up); bed.Column.localScale = new Vector3(2.6f, 2.6f, 9f);
                _beds.Add(bed);
            }
            foreach (var l in _dive.Litters)
                _litter.Add(Pick(Model(Trash[l.Kind], _set, new Vector3(l.X, 0.25f, l.Z), 1.5f, R(0f, 360f), true, Theme.Hex("#6FC7E8"), 0.5f), () => l.Taken, true));
            foreach (var s in _dive.Shells)
            {
                var t = GainFx.Glow(_set, Theme.Hex("#FFE27A"), 1.1f, false); t.localPosition = new Vector3(s.X, 0.9f, s.Z); t.localScale = Vector3.one * 0.62f;
                _shells.Add(Pick(t, () => s.Taken, false));
            }
            for (var i = 0; i < _dive.Rocks.Count; i++) { var r = _dive.Rocks[i]; Model("rf_rock", _set, new Vector3(r.X, -0.1f, r.Z), r.R * 1.02f, i * 77f, true, Theme.Hex("#5F97A0"), 1.6f); }
            // kenarlar: kemerler, kayalar ve yosun — koyun çerçevesi (yüzme alanının dışında)
            for (var z = -4f; z < _dive.Config.Length + 14f; z += 5.5f)
                foreach (var s in new[] { -1f, 1f })
                {
                    Model("rf_rock", _set, new Vector3(s * R(14.4f, 16.5f), -0.3f, z + R(-1.5f, 1.5f)), R(1.7f, 2.8f), R(0f, 360f), false, Theme.Hex("#5F97A0"), 1.6f);
                    Model("rf_kelp", _set, new Vector3(s * R(13.1f, 14.2f), 0f, z + R(-2f, 2f)), R(1.1f, 1.8f), R(0f, 360f), false, Theme.Hex("#4FB86A"), 1f).gameObject.AddComponent<Sway3D>().Phase = z;
                }
            // orta kumluk boş durmasın: denizyıldızı, çakıl ve kısa yosun tutamları (yalnız süs; bahçelerin üstüne düşmez)
            for (var i = 0; i < 26; i++)
            {
                var x = R(-11f, 11f); var z = R(1f, _dive.Config.Length + 2f); var near = false;
                foreach (var g in _dive.Gardens) if (Mathf.Abs(g.X - x) < 4f && Mathf.Abs(g.Z - z) < 4f) near = true;
                if (near) continue;
                var k = i % 3;
                if (k == 0) Model("p_starfish", _set, new Vector3(x, 0.03f, z), R(0.9f, 1.4f), R(0f, 360f), false, Theme.Hex("#FF8A5C"), 0.4f);
                else if (k == 1) Model("r_pebble", _set, new Vector3(x, 0f, z), R(0.16f, 0.32f), R(0f, 360f), false, Theme.Hex("#9FB6B4"), 0.4f);
                else Model("rf_kelp", _set, new Vector3(x, 0f, z), R(0.35f, 0.55f), R(0f, 360f), false, Theme.Hex("#4FB86A"), 1f).gameObject.AddComponent<Sway3D>().Phase = z + x;
            }
            Model("rf_arch", _set, new Vector3(0f, 0f, _dive.Config.Length + 3.5f), 2.3f, 0f, false, Theme.Hex("#5F97A0"), 3f);
            foreach (var j in _dive.Jets)
            {
                var root = new GameObject("Jet").transform; root.SetParent(_set, false); root.localPosition = new Vector3(j.X, 0f, j.Z);
                for (var k = 0; k < 6; k++) { var g = GainFx.Glow(root, Theme.Hex("#BFF6FF"), 0.9f, true); g.gameObject.AddComponent<FaceCamera>(); }
                _jets.Add((root, j));
            }
            _heading = 0f; _ending = false; _moved = false; _camAt = new Vector3(0f, 0f, 3f);
            BuildDepths(); Draw(0f); PlaceCamera(1f);
        }

        private Item Pick(Transform t, Func<bool> taken, bool spin) => new Item { T = t, Taken = taken, Home = t.localPosition, Spin = spin ? 1f : 0f };

        protected override void BuildHud()
        {
            _litterText = Pill("ui_litter"); _shellText = Pill("ui_star", 1);
            if (Played < 2) _hand = Hand(() => { var n = _dive.Next(); var p = new Vector3(_dive.X, 1f, _dive.Z); var d = n == null ? Vector3.forward * 5f : Vector3.ClampMagnitude(new Vector3(n.X, 1f, n.Z) - p, 6f); return (Anchor(p), Anchor(p + d)); });
            UpdateHud();
        }

        private int _hudLitter = -1, _hudShell = -1; private bool? _swimAnim;

        private void UpdateHud()
        {
            _hudLitter = _dive.LitterCount; _hudShell = _dive.ShellCount;
            if (_litterText != null) _litterText.text = _dive.LitterCount + "/" + _dive.Litters.Count;
            if (_shellText != null) _shellText.text = _dive.ShellCount.ToString();
        }

        // ------------------------------------------------------------ akış

        private void PlaceCamera(float k)
        {
            const float pitch = 31f, fov = 47f; var back = Mathf.Lerp(12.2f, 14.6f, Mathf.InverseLerp(1.9f, 1.33f, Aspect));
            var want = new Vector3(Mathf.Clamp(_dive.X * 0.72f, -7f, 7f), 0f, _dive.Z + 1.6f + _dive.VZ * 0.25f);
            _camAt = Vector3.Lerp(_camAt, want, k);
            var rot = Quaternion.Euler(pitch, 0f, 0f); Cam.transform.SetPositionAndRotation(Root3.position + _camAt + Vector3.up * 0.8f - rot * Vector3.forward * back, rot); Cam.fieldOfView = fov;
        }

        protected override void Tick(float dt)
        {
            if (Playing && !_ending)
            {
                float? tx = null, tz = null;
                if (DebugAuto) { var p = _dive.Bot(); tx = p.X; tz = p.Z; _moved = true; }
                else if (Pointer(out var pos, out _) && OnPlane(pos, 1.1f, out var at)) { tx = at.x; tz = at.z; _moved = true; }
                _events.Clear(); _dive.Step(dt, tx, tz, _events);
                foreach (var e in _events) On(e);
                if (_hand != null && _moved && _dive.LitterCount > 0) { Destroy(_hand.gameObject); _hand = null; }
                if (_hudLitter != _dive.LitterCount || _hudShell != _dive.ShellCount) UpdateHud();   // metin yalnız değişince
            }
            else if (_ending) { _endTimer -= dt; if (_endTimer <= 0f && Playing) Finish(); }
            Depths(dt); Draw(dt); PlaceCamera(1f - Mathf.Exp(-dt * 3.2f));
        }

        private void On(ReefEvent e)
        {
            switch (e)
            {
                case ReefEvent.Shell: Audio.Sfx.Play(Audio.SfxKind.Sparkle); if (_shellText != null) Bump.Play(_shellText.transform.parent, 0.1f); break;
                case ReefEvent.Litter: Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light(); if (_litterText != null) Bump.Play(_litterText.transform.parent, 0.2f); break;
                case ReefEvent.Boost: Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light(); break;
                case ReefEvent.GardenAlive:
                    var bed = _beds[_dive.LastGarden]; var g = bed.G;
                    Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
                    SeaFriends.Meet(App, g.Friend);
                    var orbit = new GameObject("Friend").transform; orbit.SetParent(_set, false); orbit.localPosition = new Vector3(g.X, 1.5f, g.Z);
                    bed.Friend = orbit; var m = Model(SeaFriends.Model(g.Friend), orbit, new Vector3(2.7f, 0f, 0f), g.Friend == 0 ? 0.75f : 1.15f, 0f, true, Theme.Hex("#4F7FC4"), 1f);
                    m.gameObject.AddComponent<SwimBob>(); orbit.localScale = Vector3.zero;
                    for (var i = 0; i < 6; i++)
                    {
                        var f = Model(i % 2 == 0 ? "sf_fish" : "sf_fish_b", _set, Vector3.zero, 0.62f, 0f, false, Theme.Hex("#FF8A3C"), 0.4f); f.localScale = Vector3.zero; bed.Fish.Add(f);
                    }
                    if (_dive.Alive < _dive.Gardens.Count) Say.Say(T("sea.hello", T("sea." + SeaFriends.Ids[g.Friend])), 2.4f);
                    break;
                case ReefEvent.AllDone:
                    _ending = true; _endTimer = 4.4f;
                    App.RecordActivity("swim_runs");      // günlük görev sayacı (eski yüzme oyunuyla aynı)
                    Earn(_dive.Stars, _dive.SuggestedXp);
                    Confetti.Burst(App.Overlay.transform, 60, 2.6f); RealAssets.Play(_pet, "happy", false);
                    Say.Say(T("reef.all"), 3.4f);
                    break;
            }
        }

        private void Draw(float dt)
        {
            var t = Time.time; var v = new Vector2(_dive.VX, _dive.VZ); var speed = v.magnitude;
            if (speed > 0.35f) _heading = Mathf.LerpAngle(_heading, Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 6f));
            else if (_ending) _heading = Mathf.LerpAngle(_heading, 180f, 1f - Mathf.Exp(-dt * 3f));
            // yüzüş: hızlandıkça öne yatar, kulaç ritmiyle hafif yuvarlanır; dururken dik ve süzülür
            var k = Mathf.Clamp01(speed / _dive.Config.Speed); if (_ending) k = 0f;
            _okti.localPosition = new Vector3(_dive.X, 0.55f + Mathf.Sin(t * 1.6f) * 0.10f + k * 0.35f + 4.6f * _plunge * _plunge, _dive.Z);
            _okti.localRotation = Quaternion.Euler(Mathf.Lerp(k * 62f, 74f, Mathf.Clamp01(_plunge * 1.4f)), _heading, 0f);
            _tilt.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(t * 7f) * 9f * k, Mathf.Sin(t * 3.5f) * 6f * k);
            var swim = k > 0.12f;
            if (!_ending && _pet != null && _swimAnim != swim) { _swimAnim = swim; RealAssets.Play(_pet, swim ? "walk" : "idle"); }
            Air(dt, k);

            for (var i = 0; i < _bedData.Length; i++) _bedData[i] = i < _beds.Count ? new Vector4(_beds[i].G.X, _beds[i].G.Z, Garden.R, _beds[i].Alive) : Vector4.zero;
            _bedMat.SetVectorArray(BedsId, _bedData);
            foreach (var b in _beds)
            {
                var on = b.G.Alive; b.Alive = Mathf.MoveTowards(b.Alive, on ? 1f : 0f, dt / 1.8f);
                b.Column.localScale = new Vector3(2.6f, 2.6f, 9f) * (1f - b.Alive); b.Column.gameObject.SetActive(b.Alive < 0.98f);
                if (on)
                    foreach (var p in b.Plants)                 // renk ortadan dışa dalga dalga yayılır, mercan yaylanır
                    {
                        if (p.Pop >= 1f) continue;
                        var was = p.Pop; p.Pop = Mathf.Clamp01((b.Alive * 1.8f - p.Dist * 0.22f) / 0.7f); if (p.Pop <= was) continue;
                        p.Look.Set(Color.Lerp(new Color(0.8f, 0.86f, 0.9f), new Color(1.12f, 1.08f, 1.05f), p.Pop), 0.92f * (1f - p.Pop));
                        p.T.localScale = Vector3.one * p.Size * (1f + Mathf.Sin(p.Pop * Mathf.PI) * 0.3f);
                    }
                if (b.Friend != null) { b.Friend.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, b.Alive * 1.4f); b.Friend.Rotate(0f, -34f * dt, 0f); }
                for (var i = 0; i < b.Fish.Count; i++)
                {
                    var a = t * (0.9f + 0.06f * i) + i * 1.05f; var r = 3.4f + 0.5f * Mathf.Sin(t * 0.6f + i);
                    b.Fish[i].localPosition = new Vector3(b.G.X + Mathf.Cos(a) * r, 1f + 0.35f * Mathf.Sin(t * 1.3f + i * 2f), b.G.Z + Mathf.Sin(a) * r);
                    b.Fish[i].localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + Mathf.Sin(t * 9f + i) * 10f, 0f); b.Fish[i].localScale = Vector3.one * Mathf.Clamp01(b.Alive * 2f - i * 0.12f);
                }
            }
            foreach (var it in _litter) Float(it, dt, 1f);
            foreach (var it in _shells) Float(it, dt, 0.62f);
            foreach (var j in _jets)
                for (var i = 0; i < j.T.childCount; i++)
                {
                    var f = Mathf.Repeat(t * 0.5f + i / 6f, 1f); var c = j.T.GetChild(i); var full = j.J.Rest > 0f ? 0.35f : 1f;
                    c.localPosition = new Vector3(Mathf.Sin(i * 2.1f + f * 4f) * 0.5f, f * 3f, Mathf.Cos(i * 1.7f + f * 3f) * 0.5f); c.localScale = Vector3.one * Mathf.Sin(f * Mathf.PI) * 0.75f * full;
                }
            // sıradaki bahçeye doğru üç ışık tanesi (yazısız yön)
            var next = Playing && !_ending ? _dive.Next() : null;
            for (var i = 0; i < _guide.Count; i++)
            {
                if (next == null) { _guide[i].localScale = Vector3.zero; continue; }
                var to = new Vector3(next.X - _dive.X, 0f, next.Z - _dive.Z); var far = Mathf.Clamp01((to.magnitude - 4.5f) / 2f); var f = Mathf.Repeat(t * 0.6f + i / 3f, 1f);
                _guide[i].localPosition = new Vector3(_dive.X, 1.1f, _dive.Z) + to.normalized * (1.6f + f * 2.8f); _guide[i].localScale = Vector3.one * Mathf.Sin(f * Mathf.PI) * 0.55f * far;
            }
        }

        /// <summary>Ağızdan çıkan hava kabarcıkları: yüzerken sık, dururken seyrek.</summary>
        private void Air(float dt, float k)
        {
            if (_plunge > 0.05f) k = 1f;      // suya dalarken baloncuk izi
            _airTimer -= dt;
            if (_airTimer <= 0f) { _airTimer = Mathf.Lerp(0.9f, 0.22f, k); var b = _air[_airNext++ % _air.Count]; b.localPosition = _okti.localPosition + new Vector3(Mathf.Sin(Time.time * 9f) * 0.2f, 1f, 0.1f); b.localScale = Vector3.one * 0.34f; }
            foreach (var b in _air) { if (b.localScale.x <= 0f) continue; b.localPosition += new Vector3(Mathf.Sin(Time.time * 4f + b.GetSiblingIndex()) * 0.25f, 1.5f, 0f) * dt; b.localScale = Vector3.one * Mathf.Max(0f, b.localScale.x - dt * 0.16f); }
        }

        private void Float(Item it, float dt, float size)
        {
            if (it.T == null) return;
            if (it.Taken())
            {
                it.Gone += dt / 0.35f; it.T.localPosition = Vector3.Lerp(it.T.localPosition, _okti.localPosition + Vector3.up * 1.1f, it.Gone); it.T.localScale = Vector3.one * size * Mathf.Max(0f, 1f - it.Gone);
                if (it.Gone >= 1f) { Destroy(it.T.gameObject); it.T = null; }
                return;
            }
            var p = it.Home.x * 1.3f + it.Home.z;
            it.T.localPosition = it.Home + Vector3.up * (0.12f * Mathf.Sin(Time.time * 1.8f + p));
            if (it.Spin > 0f) it.T.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.1f + p) * 9f, Time.time * 14f + p * 40f, Mathf.Cos(Time.time * 0.9f + p) * 9f);
        }

        private void Finish()
        {
            var id = SeaFriends.Ids[_dive.Gardens[Mathf.Max(0, _dive.LastGarden)].Friend];
            Results(T("reef.done"), _dive.Stars, new[] { ("ui_litter", "× " + _dive.LitterCount), ("ui_star", _dive.ShellCount + "/" + _dive.Shells.Count) }, _dive.SuggestedXp, T("sea." + id), T("sea." + id + ".fact"), "sea_" + id, T("reef.next"));
        }

        public override string Debug(string arg)
        {
            if (arg == "state") return $"dalış {Played + 1} çöp {_dive.LitterCount}/{_dive.Litters.Count} bahçe {_dive.Alive}/{_dive.Gardens.Count} yıldız {_dive.ShellCount} ({_dive.X:0.0}, {_dive.Z:0.0})";
            return base.Debug(arg);
        }
    }

    /// <summary>Akıntıda salınan yosun.</summary>
    public sealed class Sway3D : MonoBehaviour
    {
        public float Phase; private Quaternion _r; private bool _ok;
        private void Update()
        {
            if (!_ok) { _r = transform.localRotation; _ok = true; }
            var t = Time.time * 0.9f + Phase; transform.localRotation = Quaternion.Euler(Mathf.Sin(t) * 5f, 0f, Mathf.Cos(t * 0.8f) * 7f) * _r;
        }
    }
}
