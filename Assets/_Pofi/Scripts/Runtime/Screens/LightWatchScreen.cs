using System;
using System.Collections.Generic;
using Pofi.Logic.App;
using Pofi.Logic.Beam;
using Pofi.Logic.Island;
using Pofi.Logic.Economy;
using Pofi.Logic.Progression;
using Pofi.Logic.Story;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Fener Nöbeti (Deniz Feneri, 22 Aralık 2026): Okti fenerin balkonunda; çocuk ışığı parmağıyla denizde gezdirir, ışığı gören tekneler
    /// arkasından yelken açar. Kayaların arasından limana getirilir; yakamozlar parlar, gizli bir deniz dostu su yüzüne çıkar. Gün doğunca
    /// kalan tekneler yolunu kendi bulur (kaybetmek yok). İlk gelişte önce fener yakılır; eski "sekiz dokunuşla tırman" ekranının yerine
    /// geçer, final ödülü (100 XP, hikâye sayfası) aynı kurallarla burada verilir. Kurallar: Pofi.Logic.Beam.
    /// </summary>
    public sealed partial class LightWatchScreen : OutdoorGame
    {
        protected override string Id => "beam";
        protected override Vector3 Origin => new Vector3(-900f, 0f, 0f);

        private const float CamY = 12.5f, CamZ = -9f, Pitch = 24f, BoatScale = 1.5f;
        private static readonly int SpotId = Shader.PropertyToID("_Spot"), DawnId = Shader.PropertyToID("_Dawn"), OriginId = Shader.PropertyToID("_Origin"),
            RocksId = Shader.PropertyToID("_SeaRocks"), IntensityId = Shader.PropertyToID("_Intensity"), HorizonId = Shader.PropertyToID("_Horizon");
        private static readonly string[] BoatModels = { "fn_boat_a", "fn_boat_b", "fn_boat_c" };
        private static readonly string[] BoatColors = { "#E2583E", "#2F8FB8", "#3F9F6C" };

        private sealed class BoatView { public Boat B; public Transform T, Lamp, Ring; public Look Look; public float Lit, Hop, Moor; public Vector3 Slot; public float Bump; }
        private sealed class SparkView { public SeaSpark S; public Transform T; public float Gone; public float Phase; }

        private LightWatch _watch;
        private Material _sea, _beam;
        private bool _real;                                            // yeni görünüm: ayın yolu düşen gerçek deniz, dolunay, tekne ve liman fenerlerinin ışığı
        private const float MoonYaw = 212f;
        private Transform _cone, _lamp, _set, _okti, _pet, _friend, _friendHint, _gallery;
        private readonly List<BoatView> _boats = new List<BoatView>();
        private readonly List<SparkView> _sparks = new List<SparkView>();
        private readonly List<(Look L, float X, float Z)> _rocks = new List<(Look, float, float)>();
        private readonly List<Transform> _fogs = new List<Transform>();
        private readonly List<WatchEvent> _events = new List<WatchEvent>();
        private readonly Vector4[] _rockData = new Vector4[12];
        private Vector2 _light = new Vector2(0f, 14f), _aim = new Vector2(0f, 14f);
        private float _power, _dawn, _endTimer, _friendT, _shown;
        private bool _ending, _moved, _saidBump;
        private float _wait; private int _hudHome = -1, _hudSpark = -1;
        private Text _homeText, _sparkText; private Image _night;
        private HandHint _hand;
        private int Night => Played + 1;
        private bool FirstLight => !App.State.Events.FinalCelebrated;

        protected override string HowTo => T(FirstLight ? "beam.first" : "mg.beam.howto", App.State.PetName);
        protected override string StartText => T(FirstLight ? "beam.ignite" : "mg.start");

        protected override void IntroArt(RectTransform box)
        {
            Ui.IconImage(box, "ui_boat", new Vector2(0.36f, 0.45f), 210f);
            Ui.IconImage(box, "ui_star", new Vector2(0.52f, 0.52f), 90f);
            Ui.IconImage(box, "sea_whale", new Vector2(0.68f, 0.42f), 170f);
            Candy.Caption(box, T("beam.night", Night), 28, new Vector2(0.5f, 0.27f), new Vector2(260f, 46f));
        }

        // ------------------------------------------------------------ dünya

        protected override void BuildWorld()
        {
            _real = RealSky(MoonYaw); Tones(0f);
            if (!_real)
            {
                _sea = ShaderMat("Pofi/NightSea", Theme.Hex("#16305C"));
                _sea.SetVector(OriginId, Origin);
                Shape("Sea", Root3, Quad(-420f, -14f, 420f, 560f), _sea, Vector3.zero);
                Stars(Root3, 210, 11, 520f, 75f);
                var moon = new GameObject("Moon").transform; moon.SetParent(Root3, false); moon.localPosition = new Vector3(118f, 74f, 480f);
                GainFx.Glow(moon, Theme.Hex("#8FA6E8"), 0.34f, false).localScale = Vector3.one * 150f;
                GainFx.Glow(moon, Theme.Hex("#FFF3D0"), 2.6f, false).localScale = Vector3.one * 34f;
            }
            _gallery = Model("fn_gallery", Root3, new Vector3(0f, CamY - 4.5f, CamZ + 0.4f), 1.25f, 0f, false);
            if (!_real) new Look(_gallery).Set(new Color(0.62f, 0.62f, 0.84f));
            var harbor = Model("fn_harbor", Root3, new Vector3(0f, 0f, SeaMap.HarborZ - 0.8f), 1f, 0f, false, Theme.Hex("#96693F"), 2f);
            if (!_real) new Look(harbor).Set(new Color(0.86f, 0.78f, 0.8f));
            foreach (var x in new[] { -3.1f, 3.1f }) Lantern(x < 0f ? "#FF8A5C" : "#7FD6AE", new Vector3(x, 2.25f, SeaMap.HarborZ + 1.2f), 1.7f);
            foreach (var x in new[] { -3.5f, 3.5f }) Lantern("#FFD56A", new Vector3(x, 2.1f, SeaMap.HarborZ - 1.9f), 1.3f);
            _beam = ShaderMat("Pofi/Beam", Theme.Hex("#FFE2A0"));
            _beam.SetColor("_Color", new Color(1f, 0.88f, 0.60f)); _beam.SetFloat("_Soft", 1.6f); _beam.SetFloat("_Fade", 0.72f);
            _cone = Shape("Beam", Root3, Cone(0.05f, 1f, 28), _beam, new Vector3(0f, CamY + 4.2f, CamZ - 1.5f));
            _okti = Okti(Root3, out _pet);
            _okti.localRotation = Quaternion.Euler(0f, -32f, 0f);        // denize bakar, yüzünün yarısı görünür
            foreach (var r in _okti.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lamp = GainFx.Glow(_okti, Theme.Hex("#FFD58A"), _real ? 0f : 0.35f, false); _lamp.localPosition = new Vector3(0f, 1f, -0.4f); _lamp.localScale = Vector3.one * 3.2f;
        }

        private readonly List<(Vector3 At, Color C, float Size)> _lanterns = new List<(Vector3, Color, float)>();
        private void Lantern(string hex, Vector3 pos, float size)
        {
            var g = GainFx.Glow(Root3, Theme.Hex(hex), _real ? 0.45f : 1.1f, false); g.localPosition = pos; g.localScale = Vector3.one * size; _lanterns.Add((pos, Theme.Hex(hex), size));
        }

        /// <summary>Gece (0) → gün doğumu (1): gök, ışık ve ortam rengi birlikte.</summary>
        private void Tones(float d)
        {
            if (_real)
            {
                var k = Mathf.SmoothStep(1f, 0f, d);
                Nature.Night(MoonYaw, k, d * 0.85f); Lamp("Rim", 30f, -20f, Color.black, 0f);
                Lamp("Sun", Mathf.Lerp(34f, 24f, d), MoonYaw, Color.Lerp(new Color(1f, 0.76f, 0.52f), new Color(0.81f, 0.89f, 1f), k), Mathf.Lerp(1.15f, 1f, k)); return;
            }
            Color C(string a, string b) => Color.Lerp(Theme.Hex(a), Theme.Hex(b), d);
            var hor = C("#46589A", "#FFC9A0");
            App.Stage.SetSkyTones(C("#0A1030", "#5C8FD6"), C("#1C2A60", "#9DBDE8"), hor, C("#16305C", "#8FB8C8"), d * 0.35f, 0f);
            RenderSettings.ambientSkyColor = C("#7C88C8", "#B9C6E8"); RenderSettings.ambientEquatorColor = C("#6E76AE", "#E8C7B4"); RenderSettings.ambientGroundColor = C("#3E4876", "#8E9AAE");
            Lamp("Sun", Mathf.Lerp(38f, 14f, d), Mathf.Lerp(205f, 190f, d), C("#AFC2FF", "#FFD2A2"), Mathf.Lerp(0.75f, 1.2f, d));
            Lamp("Rim", 30f, -20f, C("#FFE2A6", "#FFE9CC"), 0.55f);
            if (_sea != null) { _sea.SetFloat(DawnId, d); _sea.SetColor(HorizonId, hor); }
        }

        protected override void Restart()
        {
            NewSet("Night"); _set = Set;
            _boats.Clear(); _sparks.Clear(); _rocks.Clear(); _fogs.Clear();
            _watch = new LightWatch(Band, Night, Environment.TickCount);
            for (var i = 0; i < _rockData.Length; i++) _rockData[i] = Vector4.zero;
            for (var i = 0; i < _watch.Map.Rocks.Count; i++)
            {
                var r = _watch.Map.Rocks[i];
                var t = Model(r.Variant == 0 ? "fn_rock_a" : "fn_rock_b", _set, new Vector3(r.X, -0.25f, r.Z), r.R * 1.05f, r.X * 47f, false, Theme.Hex("#6D6F86"), 1.6f);
                _rocks.Add((new Look(t), r.X, r.Z));
                if (i < _rockData.Length) _rockData[i] = new Vector4(r.X, r.Z, r.R * 1.05f, 0f);
            }
            if (_sea != null) _sea.SetVectorArray(RocksId, _rockData);
            if (_real) { var sea = RealSea(Bed, 0f, -34f, -13f, 68f); if (sea != null) foreach (var m in sea.GetComponentsInChildren<MeshRenderer>(true)) if (m.sharedMaterial != null) m.sharedMaterial.SetFloat("_Dipsiz", 1f); }      // gecede çizilmiş dip yok
            foreach (var s in _watch.Map.Sparks)
            {
                var g = GainFx.Glow(_set, Theme.Hex("#6FF2E4"), 1.0f, false); g.localPosition = new Vector3(s.X, 0.35f, s.Z);
                _sparks.Add(new SparkView { S = s, T = g, Phase = s.X * 1.7f + s.Z });
            }
            foreach (var f in _watch.Map.Fogs)
            {
                var root = new GameObject("Fog").transform; root.SetParent(_set, false);
                for (var k = 0; k < 6; k++)
                {
                    var a = k * 1.05f; var g = GainFx.Glow(root, Theme.Hex("#8E9CCB"), 0.26f, false);
                    g.localPosition = new Vector3(Mathf.Cos(a) * f.R * 0.55f, 0.9f + 0.4f * (k % 3), Mathf.Sin(a) * f.R * 0.55f); g.localScale = new Vector3(f.R * 1.9f, f.R * 0.95f, 1f);
                }
                _fogs.Add(root);
            }
            _friendHint = GainFx.Glow(_set, Theme.Hex("#9FD8FF"), 0.55f, true);
            _friendHint.localPosition = new Vector3(_watch.Map.FriendX, 0.08f, _watch.Map.FriendZ); _friendHint.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _friend = null; _friendT = 0f;
            _light = _aim = new Vector2(0f, 14f); _dawn = 0f; _shown = 0f; _ending = false; _moved = false; _saidBump = false; _wait = 0f;
            _power = FirstLight ? 0f : 0.35f;
            BuildGuest(); Tones(0f); PlaceCamera(); Draw(0f);
        }

        /// <summary>Denizin dibi: açık derin; kayaların ve mendireğin çevresinde sığlaşır, köpük ve turkuaz oradan gelir.</summary>
        private float Bed(float x, float z)
        {
            var y = -2.8f;      // haritanın dışındaki derinlikle aynı: kenarı denizde koyu bir köşe bırakmaz
            foreach (var r in _watch.Map.Rocks) y = Mathf.Max(y, (r.R * 0.60f - Mathf.Sqrt((x - r.X) * (x - r.X) + (z - r.Z) * (z - r.Z))) * 1.3f);
            var hz = z - (SeaMap.HarborZ - 0.8f); var a = Mathf.Clamp01((hz + 2.6f) / 4.6f); var dx = Mathf.Abs(x) - (4.4f - 1.3f * a * a); var dz = hz - (-2.6f + 4.6f * a);
            y = Mathf.Max(y, (0.34f - Mathf.Sqrt(dx * dx + dz * dz)) * 1.3f);
            return Mathf.Min(y, 0.6f);
        }

        protected override void BuildHud()
        {
            _homeText = Pill("ui_boat"); _sparkText = Pill("ui_star", 1);
            var l = 40f + 2f * 150f * GoldKit.K + 50f; var r = Width + MusicButton.NextToClose - 90f; var w = Mathf.Clamp(r - l, 200f, 560f);
            var bar = Ui.Rect(Hud, "Night", new Vector2(0f, 1f), new Vector2(w, 40f), new Vector2((l + r) * 0.5f, -66f));
            _night = Ui.Bar(GoldKit.RimCapsule(bar, Theme.Hex("#1C2A60"), Theme.Hex("#0F1840")), new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0f, 0f, 0f, 0f), Theme.Hex("#FFB45C"), 16f);
            Ui.Stretch(_night.transform.parent as RectTransform);
            if (Played < 2) _hand = Hand(HandPath);
            if (FirstLight) { Audio.Sfx.Play(Audio.SfxKind.Whoosh); Say.Say(T("beam.lit"), 2.6f); }
            UpdateHud();
        }

        /// <summary>İlk oyunlarda el, tekneden limana doğru gider: "ışığı bu yolda sürükle".</summary>
        private (Vector2, Vector2) HandPath()
        {
            var from = new Vector3(0f, 0f, 20f);
            foreach (var b in _boats) if (b.B.Active) { from = b.T.localPosition; break; }
            return (Anchor(from), Anchor(Vector3.Lerp(from, new Vector3(SeaMap.HarborX, 0f, SeaMap.HarborZ + 2f), 0.8f)));
        }

        private void UpdateHud()
        {
            if (_homeText != null) _homeText.text = _watch.HomeCount + "/" + _watch.Config.Boats;
            _hudHome = _watch.HomeCount; _hudSpark = _watch.Sparks;
            if (_sparkText != null) _sparkText.text = _watch.Sparks.ToString();
            if (_night != null) Ui.SetBar(_night, _watch.Progress);
        }

        // ------------------------------------------------------------ akış

        private void PlaceCamera()
        {
            var sway = Theme.ReduceMotion ? 0f : Mathf.Sin(Time.time * 0.35f) * 0.12f;
            var tall = Mathf.Clamp(1.78f / Aspect, 1f, 1.4f);            // iPad (4:3): deniz yana sığsın diye biraz geriden ve geniş
            Cam.transform.SetPositionAndRotation(Root3.position + new Vector3(sway, CamY + (tall - 1f) * 5f, CamZ - (tall - 1f) * 7f), Quaternion.Euler(Pitch, sway * 0.6f, 0f));
            Cam.fieldOfView = Mathf.Lerp(50f, 56f, (tall - 1f) / 0.4f);
            var side = Mathf.Min(3.1f, 4.4f * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Aspect * 0.60f);
            _okti.localPosition = new Vector3(-side, CamY - 3.65f, CamZ + 3.0f);
        }

        protected override void Tick(float dt)
        {
            PlaceCamera();
            if (Playing && !_ending)
            {
                _power = Mathf.MoveTowards(_power, 1f, dt * 0.55f);
                if (DebugAuto) { var p = _watch.Bot(dt); _aim = _light = new Vector2(p.X, p.Z); _moved = true; }
                else if (Pointer(out var pos, out _) && OnPlane(pos, 0f, out var at)) { _aim = new Vector2(Mathf.Clamp(at.x, -SeaMap.HalfW, SeaMap.HalfW), Mathf.Clamp(at.z, 3f, SeaMap.Far)); _moved = true; }
                _light = Vector2.Lerp(_light, _aim, 1f - Mathf.Exp(-dt * 11f));
                _events.Clear();
                _wait += dt;
                if (_moved || _watch.Time < 3f || _wait > 14f) _watch.Step(dt, _light.x, _light.y, _events);   // çocuk ışığı ilk kez oynatana kadar gece en çok ~10 sn beklemede
                foreach (var e in _events) On(e);
                if (_hand != null && _watch.HomeCount > 0) { Destroy(_hand.gameObject); _hand = null; }
                if (_hudHome != _watch.HomeCount || _hudSpark != _watch.Sparks) UpdateHud();   // metin yalnız değişince (her kare çöp üretmesin)
                else if (_night != null) Ui.SetBar(_night, _watch.Progress);
            }
            else if (_ending)
            {
                _dawn = Mathf.MoveTowards(_dawn, 1f, dt / 2.6f); Tones(_dawn);
                _endTimer -= dt;
                if (_endTimer <= 0f && Playing) Finish();
            }
            else _power = Mathf.MoveTowards(_power, FirstLight ? 0f : 0.35f, dt);
            Draw(dt);
        }

        private void On(WatchEvent e)
        {
            switch (e)
            {
                case WatchEvent.BoatArrives: AddBoat(_watch.Boats[_watch.Boats.Count - 1]); break;
                case WatchEvent.BoatHome:
                    Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Medium();
                    Bump.Play(_homeText.transform.parent, 0.2f);
                    RealAssets.Play(_pet, "happy");
                    StarSparkles.Around(App.Overlay.transform, Anchor(new Vector3(SeaMap.HarborX, 0.5f, SeaMap.HarborZ)), new Vector2(0.1f, 0.08f), 9, _watch.HomeCount, 1.2f);
                    Say.Say(T("beam.home." + (1 + _watch.HomeCount % 3)), 1.8f);
                    break;
                case WatchEvent.Bump:
                    Audio.Sfx.Play(Audio.SfxKind.Pop); Audio.Haptics.Light();
                    foreach (var b in _boats) if (b.B.Cooldown > 0.8f) { b.Bump = 1f; Nature.Ring(b.T.position, 1.4f); }
                    if (!_saidBump) { _saidBump = true; Say.Say(T("beam.bump"), 2.6f); }
                    break;
                case WatchEvent.Spark: Audio.Sfx.Play(Audio.SfxKind.Sparkle); if (_sparkText != null) Bump.Play(_sparkText.transform.parent, 0.12f); break;
                case WatchEvent.FriendFound:
                    Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium();
                    _friend = Model(SeaFriends.Model(_watch.Map.Friend), _set, new Vector3(_watch.Map.FriendX, -2f, _watch.Map.FriendZ), 1.5f, 0f, false, Theme.Hex("#4F7FC4"), 1.4f);
                    _friendHint.gameObject.SetActive(false);
                    SeaFriends.Meet(App, _watch.Map.Friend);
                    Say.Say(T("sea.hello", T("sea." + SeaFriends.Ids[_watch.Map.Friend])), 2.4f);
                    break;
                case WatchEvent.Dawn:
                    _ending = true; _endTimer = 4.2f; var final = FirstLight; App.SaveTogether(Reward);
                    if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
                    if (_watch.AllHome) Confetti.Burst(App.Overlay.transform, 60, 2.4f);
                    Audio.Sfx.Play(Audio.SfxKind.Success);
                    RealAssets.Play(_pet, "wave", false);
                    if (!final) Say.Say(T(_watch.AllHome ? "beam.all_home" : "beam.dawn"), 3.4f);
                    break;
            }
        }

        private void AddBoat(Boat b)
        {
            var k = b.Id % BoatModels.Length;
            var t = new GameObject("Boat").transform; t.SetParent(_set, false);
            Model(BoatModels[k], t, Vector3.zero, BoatScale, 0f, false, Theme.Hex(BoatColors[k]), 1.2f);
            var v = new BoatView { B = b, T = t, Look = new Look(t), Slot = new Vector3(-2.7f + b.Id % 5 * 1.35f, 0f, SeaMap.HarborZ - 0.2f - b.Id / 5 * 1.3f) };
            v.Lamp = GainFx.Glow(t, Theme.Hex("#FFC860"), _real ? 0.5f : 1.2f, false); v.Lamp.localPosition = new Vector3(0f, 1.25f, 1.45f); v.Lamp.localScale = Vector3.one * 1.5f;
            v.Ring = GainFx.Glow(t, Theme.Hex("#BFE6FF"), 0.8f, true); v.Ring.localRotation = Quaternion.Euler(90f, 0f, 0f); v.Ring.localPosition = new Vector3(0f, 0.06f, 0f); v.Ring.gameObject.SetActive(false);
            _boats.Add(v);
        }

        private void Draw(float dt)
        {
            var r = _watch.Radius; _shown = Mathf.Lerp(_shown, r, dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 5f));
            var glow = _power * (1f - _dawn * 0.85f);
            if (_sea != null) _sea.SetVector(SpotId, new Vector4(_light.x, _light.y, Mathf.Max(0.2f, _shown), glow));
            var target = new Vector3(_light.x, 0f, _light.y); var dir = target - _cone.localPosition;
            _cone.localRotation = Quaternion.LookRotation(dir); _cone.localScale = new Vector3(_shown * 0.92f, _shown * 0.72f, dir.magnitude);
            _beam.SetFloat(IntensityId, (_real ? 0.20f : 0.42f) * glow);
            var night = _real ? Color.Lerp(new Color(5.4f, 5.9f, 7.0f), new Color(2.2f, 2.1f, 2.1f), _dawn) : Color.Lerp(new Color(0.74f, 0.80f, 1.12f), Color.white, _dawn); var warm = _real ? Color.white : new Color(1.22f, 1.08f, 0.82f);
            if (_real)
            {
                Nature.Beacon(Root3.position + target, _shown, glow, Root3.position + _cone.localPosition, new Color(1f, 0.89f, 0.66f));
                var sc = Root3.position; Nature.LampsBegin(); var on = 1f - 0.8f * _dawn;
                Nature.Lamp(sc + _okti.localPosition + new Vector3(0.9f, 2.0f, -0.5f), 5.5f, new Color(1f, 0.80f, 0.52f), 1.5f * on * (0.4f + 0.6f * _power));      // fener odasından sızan ışık
                foreach (var l in _lanterns) Nature.Lamp(sc + l.At, 2.6f * l.Size, l.C, 1.3f * on);
                foreach (var b in _boats) Nature.Lamp(b.T.position + b.T.rotation * new Vector3(0f, 1.5f, 1.35f), 2.8f, new Color(1f, 0.72f, 0.38f), 1.1f * on * (0.92f + 0.08f * Mathf.Sin(Time.time * 5f + b.B.Id)));
                Nature.LampsEnd();
            }
            float Lit(float x, float z) => Mathf.Clamp01((r * 1.1f - Vector2.Distance(_light, new Vector2(x, z))) / (r * 0.45f)) * glow;
            foreach (var k in _rocks) k.L.Set(Color.Lerp(night, warm, Lit(k.X, k.Z)));
            Guest(dt, Lit(_gAt.x, _gAt.z) > 0.45f);
            for (var i = 0; i < _fogs.Count; i++) { var f = _watch.Map.Fogs[i]; _fogs[i].localPosition = new Vector3(f.X, 0f, f.Z); _fogs[i].gameObject.SetActive(_dawn < 0.6f); }

            foreach (var b in _boats)
            {
                var t = b.T; var bob = Mathf.Sin(Time.time * 1.7f + b.B.Id * 1.9f);
                var pos = new Vector3(b.B.X, 0f, b.B.Z); var yaw = b.B.Heading;
                if (b.B.Home || _ending)                                  // limana giren (ya da gün doğunca yolunu bulan) tekne yerine yanaşır
                {
                    b.Moor = Mathf.MoveTowards(b.Moor, 1f, dt / (b.B.Home ? 1.1f : 3f)); var k = Mathf.SmoothStep(0f, 1f, b.Moor);
                    pos = Vector3.Lerp(pos, b.Slot, k); yaw = Mathf.LerpAngle(yaw, 180f, k);
                    if (b.B.Home && b.Hop < 1f) b.Hop = Mathf.Min(1f, b.Hop + dt / 0.6f);
                }
                b.Bump = Mathf.MoveTowards(b.Bump, 0f, dt * 1.6f);
                pos = Float(pos, -0.12f + bob * 0.07f, 0.7f, out var tilt); pos.y += Mathf.Sin(b.Hop * Mathf.PI) * 0.7f - (_real ? 0.36f : 0f);
                t.localPosition = pos;
                t.localRotation = tilt * Quaternion.Euler(bob * 2.2f - b.B.Speed * 0.9f, yaw, Mathf.Cos(Time.time * 1.3f + b.B.Id) * 3.2f + Mathf.Sin(b.Bump * 18f) * 14f * b.Bump);
                b.Lit = Mathf.Lerp(b.Lit, b.B.Home ? 1f : Lit(b.B.X, b.B.Z), 1f - Mathf.Exp(-dt * 6f));
                b.Look.Set(Color.Lerp(night, warm, b.Lit));
                b.Ring.gameObject.SetActive(!_real && b.Bump > 0.01f); b.Ring.localScale = Vector3.one * Mathf.Lerp(6f, 2f, b.Bump);
                b.Lamp.localScale = Vector3.one * (1.35f + 0.15f * Mathf.Sin(Time.time * 5f + b.B.Id));
            }
            foreach (var s in _sparks)
            {
                if (s.T == null) continue;
                if (s.S.Taken)
                {
                    s.Gone += dt / 0.7f; s.T.localPosition += Vector3.up * dt * 3.2f; s.T.localScale = Vector3.one * Mathf.Max(0f, 1f - s.Gone) * 1.7f;
                    if (s.Gone >= 1f) { Destroy(s.T.gameObject); s.T = null; }
                }
                else s.T.localScale = Vector3.one * (0.5f + 0.22f * Mathf.Sin(Time.time * 2.6f + s.Phase) + s.S.Lit * 5f) * (1f - _dawn);
            }
            if (_friendHint != null && _friendHint.gameObject.activeSelf)
            {
                // yalnız ışık yaklaşınca belli olan halkalar: merak uyandırır, yer göstermez
                var close = Mathf.Clamp01(1.6f - Vector2.Distance(_light, new Vector2(_watch.Map.FriendX, _watch.Map.FriendZ)) / (r * 1.4f)) * glow;
                _friendHint.localScale = Vector3.one * close * (1.2f + Mathf.Repeat(Time.time * 0.7f, 1f) * 1.8f + _watch.FriendLit * 1.6f);
            }
            if (_friend != null)
            {
                // sudan sıçrar, sonra çevrede daire çizerek yüzer
                _friendT += dt; var c = new Vector3(_watch.Map.FriendX, 0f, _watch.Map.FriendZ);
                var a = _friendT * 0.9f; var jump = Mathf.Repeat(_friendT, 5f) / 1.5f;
                var y = jump < 1f ? -0.8f + Mathf.Sin(jump * Mathf.PI) * 2.6f : -0.35f + Mathf.Sin(_friendT * 2f) * 0.08f;
                _friend.localPosition = c + new Vector3(Mathf.Cos(a) * 1.9f, y, Mathf.Sin(a) * 1.9f);
                _friend.localRotation = Quaternion.Euler(jump < 1f ? Mathf.Lerp(-42f, 42f, jump) : 0f, -a * Mathf.Rad2Deg, Mathf.Sin(_friendT * 3f) * 6f);
            }
        }

        /// <summary>Gece bittiği an (kutlama sürerken çıkılsa da kaybolmaz): fener finali + bu nöbetin ödülü.</summary>
        private void Reward()
        {
            var res = _watch.Result(); var app = App;
            // ilk nöbet = adanın finali: eski ekranın ödülü ve hikâye sayfası aynen
            if (IslandEvents.ClaimFinal(app.State.Events))
            {
                CoinBurst.Play(app.Overlay.transform, Th, T("event.lighthouse.final", app.State.PetName));
                app.GrantXp(IslandEvents.FinalXp, XpSource.Achievement);
                app.RecordActivity("lighthouse_lit");
                var page = LorePages.OnPlace(app.Data.Story, app.State.Story, app.Data.Story.ChapterFor(app.State.Story), LorePages.Lighthouse);
                if (page != null)
                    Toast.Post(app.Overlay.transform, Th, T("lore.found", page.Number));
            }
            app.State.Counters.SetMax("beam_night", Night);
            Earn(res.Stars, res.SuggestedXp);
        }

        private void Finish()
        {
            var res = _watch.Result();
            string title, fact, icon;
            if (res.Friend) { var id = SeaFriends.Ids[_watch.Map.Friend]; title = T("sea." + id); fact = T("sea." + id + ".fact"); icon = SeaFriends.Icon(_watch.Map.Friend); }
            else { title = T("runner.fact_title"); fact = T("beam.fact." + (1 + Played % 6)); icon = "ui_boat"; }
            Results(T(res.AllHome ? "beam.done_all" : "beam.done"), res.Stars, new[] { ("ui_boat", res.Home + "/" + res.Boats), ("ui_star", "× " + res.Sparks) }, res.SuggestedXp, title, fact, icon, T("beam.next"));
        }

        public override string Debug(string arg)
        {
            if (arg == "finish") { while (!_watch.Over) _watch.Step(0.2f, 0f, 14f); _ending = true; _endTimer = 0.2f; return "gün doğdu"; }
            if (arg != null && arg.StartsWith("guest")) return DebugGuest(arg);
            if (arg == "state") return $"gece {Night} tekne {_watch.HomeCount}/{_watch.Config.Boats} yakamoz {_watch.Sparks} dost {_watch.FriendFound} sekme {_watch.Bumps} {_watch.Time:0}s";
            return base.Debug(arg);
        }
    }
}
