using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Bulut Basamakları (Dağ, 23 Aralık 2026): ay ışığının süzüldüğü mağara dibinden rüzgârla çıkılır, çamlı yarın halat köprüsünden geçilir, bulutların üstündeki zirveye varılır.
    /// Dokun: kısa atlayış · basılı tut, bırak: uzun atlayış. Yetmeyen atlayışı Pus'un bulutu tutar. Toplanan ışıklar zirvede çiçek açar. Kurallar: Pofi.Logic.Places.ClimbRun.
    /// </summary>
    public sealed class ClimbScreen : OutdoorGame
    {
        protected override string Id => "climb";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Hold, Ui.Portrait(App.State.PetId), (Ui.Icon("mat_stone"), Color.white), (Ui.Icon("mat_stone"), Color.white), (Ui.Icon("mat_stone"), Color.white));
        protected override Vector3 Origin => new Vector3(-1500f, 0f, 700f);

        private ClimbRun _run; private readonly List<ClimbEvent> _ev = new List<ClimbEvent>();
        private Transform _okti, _pet, _cloud, _gust, _shade; private GlidePose _glide; private LightRing _charge; private HandHint _hand; private Text _seedText;
        private readonly List<LightRing> _marks = new List<LightRing>(); private readonly Dictionary<int, Transform> _seeds = new Dictionary<int, Transform>(); private readonly Dictionary<int, Vector3> _seedHome = new Dictionary<int, Vector3>();
        private readonly List<(Vector3 At, float Reach, Color C, float Power)> _glow = new List<(Vector3, float, Color, float)>();      // mağaranın kendi ışıkları: mantar, kristal
        private readonly List<Transform> _blooms = new List<Transform>(); private readonly List<Transform> _shake = new List<Transform>();
        private float _face = 1f, _squash = 1f, _spin, _end, _light, _sway, _look; private bool _held, _photo, _told; private Vector3 _cam; private int _shown = -1;

        protected override void BuildWorld()
        {
            Haze("#BFDDF2", 0.62f, 26f, 60f); Mood(0f);
            var far = new GameObject("Far").transform; far.SetParent(Root3, false); Set = far;
            // yarın arkasındaki dünya: deniz, çamlı tepeler, bulut kümeleri
            float Hill(float x, float z)
            {
                var d = Mathf.Abs(x) * 0.018f; var y = -19f + 25f * Mathf.PerlinNoise(x * 0.021f + 3f, z * 0.024f + 8f) * Mathf.Clamp01(0.25f + d) + 6f * Mathf.PerlinNoise(x * 0.09f, z * 0.09f); if (!Nature.On) return y;
                var kiyi = Mathf.Min(Mathf.InverseLerp(34f, 56f, z + 5f * (Mathf.PerlinNoise(x * 0.06f, 2f) - 0.5f)), Mathf.Min(Mathf.InverseLerp(120f, 104f, z), Mathf.InverseLerp(150f, 128f, Mathf.Abs(x)))); return Mathf.Lerp(-21f, y, Mathf.SmoothStep(0f, 1f, kiyi));      // tepeler havada kesilmez: her yanda denize iner
            }
            var near = RealSea((x, z) => z < 34f || z > 124f || Mathf.Abs(x) > 150f ? -28f : Hill(x, z), -16f, -200f, 20f, 400f); if (near == null) Sea(-240f, 240f, 30f, 420f, 9f, null, 0.25f).localPosition = Vector3.up * -16f;
            Land("Hills", Hill, (x, z, y) => { var c = Color.Lerp(GrassDark, Grass, Mathf.PerlinNoise(x * 0.11f, z * 0.11f)); if (near == null) return c; c = Color.Lerp(Sand, c, Mathf.InverseLerp(-15.2f, -14f, y)); c.a = c.g > c.r ? 0f : 1f; return c; }, -150f, 150f, 34f, 120f, near != null ? 2.5f : 4f, 128, near != null ? -19.5f : -2.4f);
            foreach (var kind in new[] { "t_pine0", "t_pine1", "t_round1" })
            {
                var l = new List<(Vector3, float, float)>(); for (var i = 0; i < 80; i++) { float x = R(-125f, 125f), z = R(36f, 100f), y = Hill(x, z); if (y > -13f) l.Add((new Vector3(x, y - 0.3f, z), R(6f, 10f), R(0f, 360f))); } Forest(kind, l);
            }
            Clouds.Spawn(far, new Vector3(0f, 12f, 40f), 95f, 9, -8f, 26f, 9f, 21, 10f, 170f);
            Set = null;      // uzak manzara turdan tura kalır
        }

        private static Color[] Tones(params string[] h) { var c = new Color[h.Length]; for (var i = 0; i < c.Length; i++) c[i] = Theme.Hex(h[i]); return c; }
        private static readonly Color[] SkyT = Tones("#5C86C8", "#5FB4F0", "#7DB7F2"), MidT = Tones("#86B2E2", "#9AD3F7", "#FFD9B0"), HorT = Tones("#BBD5EE", "#D9F0FB", "#FFE9CC"), AmbSky = Tones("#7C97CC", "#A9CBE6", "#D9CBE6"), AmbMid = Tones("#6680AE", "#93A9B4", "#D8BFB4"), AmbLow = Tones("#4C5E80", "#6F7A68", "#B79F96"), SunT = Tones("#BFD8FF", "#FFF1D6", "#FFDDB0"), RimT = Tones("#7FA8FF", "#BFE4FF", "#FFC7D6");
        private static readonly float[] SunPower = { 1.15f, 1.25f, 1.2f };

        private void Mood(float k)
        {
            // 0 mağara (ay ışığı) · 1 yar (ikindi) · 2 bulut üstü (altın saat)
            _light = k; var at = Mathf.Min(1, (int)k); Color C(Color[] a) => Color.Lerp(a[at], a[at + 1], k - at);
            App.Stage.SetSkyTones(C(SkyT), C(MidT), C(HorT), C(HorT), 0.6f, k > 0.5f ? 0.8f : 0.2f);
            RenderSettings.ambientSkyColor = C(AmbSky); RenderSettings.ambientEquatorColor = C(AmbMid); RenderSettings.ambientGroundColor = C(AmbLow);
            Lamp("Sun", 46f, C(SunT), SunPower, k); Lamp("Rim", 24f, 200f, C(RimT), 0.5f);
            // gerçek görünüm: mağarada gün ışığı ağızdan sızar (kısık, serin), yarda ikindi, bulutların üstünde altın saat
            var open = Mathf.Clamp01(k); if (RealSky(-40f, Mathf.Clamp01(k - 1f) * 0.7f, 42f, Mathf.Lerp(0.34f, 1.25f, open), Mathf.Lerp(0.55f, 1f, open)) && open < 1f) Lamp("Sun", 42f, -40f, Color.Lerp(new Color(0.72f, 0.85f, 1f), Nature.SunColor, open), Mathf.Lerp(0.34f, 1.25f, open));
        }

        private void Lamp(string name, float pitch, Color c, float[] power, float k) { var i = Mathf.Min(1, (int)k); Lamp(name, pitch, 28f, c, Mathf.Lerp(power[i], power[i + 1], k - i)); }

        private float PillarHalf(float y) { var cave = _run.Path.Find(l => l.Kind == LedgeKind.Gust).Y; var top = _run.Path[_run.Path.Count - 1].Y; return y < cave + 3f ? 40f : Mathf.Lerp(13.5f, 6.5f, Mathf.InverseLerp(cave + 3f, top, y)); }

        protected override void Restart()
        {
            NewSet("Climb");
            Rnd = new System.Random(DaySeed); _run = new ClimbRun(ClimbCourse.Build(Band, DaySeed)); _marks.Clear(); _seeds.Clear(); _seedHome.Clear(); _blooms.Clear(); _shake.Clear(); _glow.Clear(); _end = 0f; _photo = false; _held = false; _spin = 0f; _shown = -1; Mood(0f);
            var path = _run.Path; var caveTop = path.Find(l => l.Kind == LedgeKind.Gust).Y + 3f; var top = path[path.Count - 1];
            Wall(caveTop, top.Y);
            var green = new List<Plant>(); var tops = new Dictionary<int, float>(); var pines = new List<(Vector3, float, float)>();
            for (var i = 0; i < path.Count; i++)
            {
                var l = path[i]; var at = new Vector3(l.X, l.Y, l.Z);
                if (l.Kind == LedgeKind.Top) Summit(at);
                else
                {
                    var sky = l.Kind == LedgeKind.Cloud; var v = i % 5; var r = l.Kind == LedgeKind.Bridge || l.Kind == LedgeKind.Gust ? 1.7f : sky ? R(1.25f, 1.45f) : R(1.05f, 1.35f); var body = NatureShape.Shape(RockKind.Slab, v); var flat = r > 1.5f ? 0.55f : 0.8f; var rock = Rock(RockKind.Slab, v, new Vector3(l.X, l.Y - body.Top * r * flat, l.Z + 0.55f), r, R(0f, 360f)); rock.localScale = new Vector3(rock.localScale.x, rock.localScale.y * flat, rock.localScale.z);      // yassı: alttaki basamakta duran Okti'nin başını örtmesin
                    _shake.Add(rock);
                    // bulutların üstünde: basılan yer çimenli kaya, bulut yalnız altında ve arkasında (üstünde durulan taş hep görünür); yarda: kaya duvara bir kökle bağlanır
                    if (sky) { Clouds.Spawn(Set, at + new Vector3(0f, -1.25f, 1.7f), 0.6f, 2, -0.15f, 0.1f, 1.5f, 40 + i); Rock(RockKind.Boulder, (i + 2) % 5, new Vector3(l.X, l.Y - 1.35f, l.Z + 0.75f), r * 0.62f, i * 50f); }
                    else if (l.Zone == ClimbZone.Cliff && l.Kind == LedgeKind.Rock) Rock(RockKind.Boulder, (i + 1) % 5, new Vector3(l.X + R(-0.3f, 0.3f), l.Y - 1.15f, l.Z + 1.75f), r * 0.95f, i * 63f);
                    for (var q = 0; q < 6; q++) { var a = R(0f, 6.28f); var d = r * R(0.45f, 0.80f); green.Add(new Plant { Kind = l.Zone == ClimbZone.Cave ? (q % 2 == 0 ? PlantKind.Clover : PlantKind.Fern) : sky ? (q % 3 == 0 ? PlantKind.Daisy : PlantKind.Clover) : q % 3 == 0 ? PlantKind.Daisy : q % 3 == 1 ? PlantKind.TallGrass : PlantKind.Clover, X = l.X + Mathf.Cos(a) * d, Z = l.Z + 0.75f + Mathf.Abs(Mathf.Sin(a)) * d * 0.7f, Yaw = R(0f, 360f), Scale = R(0.5f, 0.85f), Tone = R(0f, 1f) }); tops[green.Count - 1] = l.Y - 0.05f; }
                    if (l.Zone == ClimbZone.Cliff && i % 2 == 0) { var s = l.X > 0f ? 1f : -1f; var px = l.X + s * R(1.6f, 2.6f); pines.Add((new Vector3(px, l.Y - 0.9f, 1.5f), R(2.6f, 4.4f), R(0f, 360f))); Rock(RockKind.Boulder, i % 5, new Vector3(px, l.Y - 1.5f, 1.8f), R(0.8f, 1.2f), R(0f, 360f)); }
                    if (l.Zone == ClimbZone.Cave)
                    {
                        var s = i % 2 == 0 ? 1f : -1f; var m = Model("kr_shroom", Set, new Vector3(l.X + s * R(0.75f, 1.0f), l.Y - 0.08f, l.Z + R(0.7f, 1.1f)), R(0.7f, 1.2f), R(0f, 360f), false); var g = GainFx.Glow(m, Theme.Hex(i % 2 == 0 ? "#7DF3E1" : "#B7A2FF"), 0.45f, false); g.localPosition = Vector3.up * 0.45f; g.localScale = Vector3.one * (Nature.On ? 0.7f : 1.3f); _glow.Add((m.localPosition + new Vector3(0f, 0.65f, -0.35f), 4.2f, new Color(0.45f, 1f, 0.88f), 1.5f));
                        if (i % 2 == 0) { var cr = Model("kr_cluster_a", Set, new Vector3(l.X - s * R(2.2f, 3.4f), l.Y - R(0.4f, 1.2f), 2.2f), R(0.8f, 1.3f), R(0f, 360f), false); _glow.Add((cr.localPosition + new Vector3(0f, 0.8f, -0.8f), 5.5f, new Color(0.62f, 0.56f, 1f), 2.2f)); }
                    }
                }
                if (l.Seed) { var a = path[i - 1]; var g = GainFx.Glow(Set, Theme.Hex(l.Zone == ClimbZone.Cave ? "#8FF7E6" : "#FFE27A"), 1.15f, false); g.localPosition = new Vector3((a.X + l.X) * 0.5f, (a.Y + l.Y) * 0.5f + (l.Far ? 2.3f : 1.5f), l.Z); g.localScale = Vector3.one * 0.62f; _seeds[i] = g; _seedHome[i] = g.localPosition; }
                var ring = Ring(at + Vector3.up * 0.06f, l.Far ? 1.0f : 0.7f, l.Far ? Theme.Hex("#FFC23D") : Theme.Hex("#9BE8FF"), i * 0.37f); ring.T.localRotation = Quaternion.Euler(90f, 0f, 0f); ring.Tint(0f, 0f); _marks.Add(ring);
                if (l.Kind == LedgeKind.Bridge)
                {
                    var b = path[i + 1]; var len = Mathf.Abs(b.X - l.X); var br = NatureMeshes.Put(Set, "bridge", Own(NatureMeshes.ToMesh(NatureShape.RopeBridge(len, 1.35f), "climbbridge"))); br.transform.localPosition = new Vector3((l.X + b.X) * 0.5f, (l.Y + b.Y) * 0.5f, l.Z); br.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.Y - l.Y, b.X - l.X) * Mathf.Rad2Deg * (b.X > l.X ? 1f : 1f) + (b.X > l.X ? 0f : 180f)); if (b.X < l.X) br.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(l.Y - b.Y, l.X - b.X) * Mathf.Rad2Deg);
                }
                if (l.Kind == LedgeKind.Gust)
                {
                    _gust = new GameObject("Gust").transform; _gust.SetParent(Set, false); _gust.localPosition = at; for (var k = 0; k < 5; k++) { var g = GainFx.Glow(_gust, Theme.Hex("#D9FBFF"), 0.7f, true); g.localRotation = Quaternion.Euler(90f, 0f, 0f); }
                    Beams(new[] { (at + new Vector3(0f, -9f, 0.6f), 26f, 1.7f), (at + new Vector3(-2.6f, -8f, 1f), 24f, 0.8f), (at + new Vector3(2.4f, -9f, 0.2f), 25f, 1.1f) }, Theme.Hex("#CFE4FF"), 0.26f);
                }
            }
            var idx = 0; var hs = new List<float>(); foreach (var p in green) hs.Add(tops[idx++]); idx = 0; Plants(green, (x, z) => hs[Mathf.Min(hs.Count - 1, idx++)]);
            if (pines.Count > 0) Forest("t_pine0", pines, false, true);
            // zirveye yaklaşırken çevreyi saran bulut denizi ve mağara ağzının iki yanındaki karanlık kayalar (derinlik)
            var cy = path.Find(l => l.Zone == ClimbZone.Cloud).Y; Clouds.Spawn(Set, new Vector3(0f, cy - 3.2f, 6f), 17f, 12, -1.5f, 1.2f, 3.6f, 77, 0f, 180f); Clouds.Spawn(Set, new Vector3(0f, cy - 4.5f, 0f), 13f, 6, -1f, 0.5f, 2.2f, 78, 200f, 340f);
            Rock(RockKind.Spire, 1, new Vector3(-11.5f, caveTop - 7f, 0.2f), 3.0f, 40f); Rock(RockKind.Boulder, 2, new Vector3(11.5f, caveTop - 5f, -0.4f), 2.6f, 80f); Rock(RockKind.Boulder, 3, new Vector3(-11.8f, caveTop - 1f, 0.2f), 2.3f, 10f);

            _okti = Okti(Set, out _pet); if (_pet != null) { RealAssets.Play(_pet, "idle", false); _glide = GlidePose.Add(_pet); }
            _cloud = Model("res_pus", Set, new Vector3(0f, -50f, 0f), 1.15f, 180f, false, Color.white, 0.8f);
            _shade = ContactShadow.Create(Set); _charge = Ring(Vector3.zero, 0.9f, Theme.Hex("#FFFFFF"), 0.2f); _charge.T.localRotation = Quaternion.Euler(90f, 0f, 0f); _charge.Tint(0f, 0f);
            var n = path.Count > 1 ? Mathf.Sign(path[1].X - path[0].X) : 1f; _face = n; _look = n; _cam = new Vector3(0f, 1.6f, 0f); Draw(0f); PlaceCamera(1f);
        }

        /// <summary>Yarın yüzü: mağarada yanlardan sarar, yukarıda bağımsız bir kaya kulesine daralır.</summary>
        private void Wall(float caveTop, float top)
        {
            const float step = 0.55f; float y0 = -7f, y1 = top - 0.4f; const int Cap = 7; int nx = 88, nw = Mathf.CeilToInt((y1 - y0) / step), ny = nw + Cap; var v = new Vector3[(nx + 1) * (ny + 1)]; var c = new Color[v.Length]; var tri = new List<int>();
            for (var j = 0; j <= ny; j++) for (var i = 0; i <= nx; i++)
            {
                if (j > nw)      // zirvenin üstü: duvar kâğıt gibi bitmez, arkaya doğru yuvarlanıp alçalır
                {
                    var t = (j - nw) / (float)Cap; var b = v[nw * (nx + 1) + i]; var n = Mathf.PerlinNoise(b.x * 0.45f + 3f, t * 2.6f + 1f) - 0.5f;
                    v[j * (nx + 1) + i] = new Vector3(b.x * (1f - 0.10f * t), b.y + 0.22f * Mathf.Sin(t * 2.2f) - 3.2f * t * t * t + 0.5f * n * t, b.z + 6.5f * t); c[j * (nx + 1) + i] = c[nw * (nx + 1) + i]; continue;
                }
                var y = Mathf.Lerp(y0, y1, j / (float)nw); var x = (i / (float)nx - 0.5f) * 48f; var w = PillarHalf(y); var ax = Mathf.Abs(x); var cave = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(caveTop - 2.5f, caveTop + 2f, y));
                var z = 2.3f + 1.7f * (Mathf.PerlinNoise(x * 0.23f + 5f, y * 0.20f) - 0.5f) + 0.8f * (Mathf.PerlinNoise(x * 0.7f, y * 0.6f + 9f) - 0.5f) + 0.5f * Mathf.Abs(Mathf.Repeat(y * 0.31f + x * 0.06f, 1f) - 0.5f);
                z += Mathf.Lerp(ax > w ? (ax - w) * (ax - w) * 0.9f : ax * ax * 0.012f, -Mathf.Pow(Mathf.Max(0f, ax - 6.5f), 1.35f) * 0.62f, cave); if (y > caveTop && y < caveTop + 1.6f) z -= 0.9f * (1f - Mathf.Abs(y - caveTop - 0.8f) / 0.8f);      // mağara ağzının üstünde saçak
                v[j * (nx + 1) + i] = new Vector3(x, y - (ax > w ? (ax - w) * (ax - w) * 0.8f * (1f - cave) : 0f), z); c[j * (nx + 1) + i] = new Color(Mathf.Lerp(0.95f, 0.62f, cave), 0.5f, Mathf.Lerp(0.75f, 0.45f, cave), 0f);
            }
            for (var j = 0; j < ny; j++) for (var i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + 1, d = a + nx + 1, e = d + 1; if (v[a].z > 60f && v[b].z > 60f) continue; tri.Add(a); tri.Add(d); tri.Add(b); tri.Add(b); tri.Add(d); tri.Add(e); }
            var m = Own(new Mesh { name = "cliff", vertices = v, colors = c }); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateBounds(); var face = Own(new Material(NatureMeshes.Mat)); face.SetFloat("_Scale", 0.8f); face.SetColor("_BaseColor", new Color(1.22f, 1.20f, 1.18f)); var r = NatureMeshes.Put(Set, "Cliff", m, face); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Summit(Vector3 at)
        {
            var body = NatureShape.Shape(RockKind.Slab, 1); Rock(RockKind.Slab, 1, at + new Vector3(0f, -body.Top * 4.4f, 1.2f), 4.4f, 20f);
            var flag = Model("b_summit_v6", Set, at + new Vector3(-2.3f, -0.1f, 2.4f), 1.7f, 0f, true, Theme.Hex("#C9B08A"), 1.4f); _shake.Add(flag);
            for (var i = 0; i < 16; i++)      // toplanan ışıklar burada çiçek açar
            {
                var a = i * 2.399f; var d = 0.9f + 0.55f * Mathf.Sqrt(i); var root = new GameObject("Bloom").transform; root.SetParent(Set, false); root.localPosition = at + new Vector3(Mathf.Cos(a) * d, 0f, 0.9f + Mathf.Abs(Mathf.Sin(a)) * d * 0.7f); var keep = Set; Set = root;
                Plants(new[] { new Plant { Kind = i % 3 == 0 ? PlantKind.Lupin : i % 3 == 1 ? PlantKind.Daisy : PlantKind.Poppy, Yaw = i * 50f, Scale = R(1.0f, 1.35f), Tone = R(0f, 1f) } }, (x, z) => 0f); Set = keep; root.localScale = Vector3.zero; _blooms.Add(root);
            }
        }

        /// <summary>El sıradaki basamağı gösterir; Okti'nin üstünü örtmez.</summary>
        private (Vector2, Vector2) HandAt() { var n = _run.Next; var p = Anchor(n != null ? new Vector3(n.X, n.Y + 0.1f, n.Z - 0.3f) : _okti.localPosition + Vector3.up * 0.8f); return (p, p); }

        protected override void BuildHud()
        {
            _seedText = Pill("ui_cflower"); _shown = -1; _told = false; Say.Say(T("climb.tap"), 3.2f);
            _hand = Hand(HandAt);
        }

        protected override void Tick(float dt)
        {
            if (Playing && !_run.Done)
            {
                _ev.Clear();
                if (DebugAuto) _run.Bot(dt, _ev);
                else
                {
                    var down = Pointer(out _, out var began); if (began) { _run.Press(_ev); _held = true; } else if (!down && _held) { _held = false; _run.Release(_ev); }
                }
                _run.Step(dt, _ev); foreach (var e in _ev) On(e);
                if (_shown != _run.Seeds && _seedText != null) { _shown = _run.Seeds; _seedText.text = _shown.ToString(); }
            }
            else if (Playing) End(dt);
            Draw(dt); PlaceCamera(1f - Mathf.Exp(-dt * 3.4f));
        }

        private void On(ClimbEvent e)
        {
            switch (e)
            {
                case ClimbEvent.Full: Audio.Sfx.Play(Audio.SfxKind.Chime); Audio.Haptics.Light(); break;
                case ClimbEvent.Hop: Audio.Sfx.Play(Audio.SfxKind.Whoosh); RealAssets.Play(_pet, "jump"); break;
                case ClimbEvent.Leap: Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Medium(); RealAssets.Play(_pet, "jump"); _spin = 1f; if (_hand != null) { Destroy(_hand.gameObject); _hand = null; } break;
                case ClimbEvent.Land:
                    Audio.Sfx.Step(true); _squash = 0.72f; Puff.Dust(Root3.position + _okti.localPosition, _run.Leaping ? 1f : 0.6f, _run.Here.Kind == LedgeKind.Cloud); if (_run.At == 1 && _hand != null) { Destroy(_hand.gameObject); _hand = null; }
                    if (_run.Next != null && _run.Next.Far && !_told) { _told = true; Say.Say(T("climb.hold"), 3.6f); _hand = Hand(HandAt); }
                    break;
                case ClimbEvent.Seed: Audio.Sfx.Play(Audio.SfxKind.Sparkle); if (_seedText != null) Bump.Play(_seedText.transform.parent, 0.16f); break;
                case ClimbEvent.Slip: Audio.Sfx.Play(Audio.SfxKind.Pop); if (_run.Slips == 0) Say.Say(T("climb.pus"), 2.4f); break;
                case ClimbEvent.Back: _squash = 0.8f; if (_run.Slips >= 1) Say.Say(T("climb.hold"), 3f); break;
                case ClimbEvent.Gust: Say.Say(T("climb.gust"), 2.6f); Audio.Sfx.Play(Audio.SfxKind.Success); RealAssets.Play(_pet, "happy", false); break;
                case ClimbEvent.Bridge: RealAssets.Play(_pet, "walk", false); break;
                case ClimbEvent.Zone: if (_run.Here.Zone == ClimbZone.Cloud) Say.Say(T("climb.cloud"), 2.6f); break;
                case ClimbEvent.Top: _end = 0f; if (_hand != null) { Destroy(_hand.gameObject); _hand = null; } Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); Confetti.Burst(App.Overlay.transform, 60, 2.6f); RealAssets.Play(_pet, "happy", false); Say.Say(T("climb.top"), 3.4f); Earn(-1, 24); break;
            }
        }

        private void End(float dt)
        {
            _end += dt; for (var i = 0; i < _blooms.Count; i++) { var k = Mathf.Clamp01((_end - 0.5f - i * 0.14f) / 0.5f); if (i < 5 + _run.Seeds) _blooms[i].localScale = Vector3.one * (k <= 0f ? 0f : Mathf.LerpUnclamped(0f, 1f, 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f))); }
            if (!_photo && _end > 3.6f) { _photo = true; Photo(); }
            if (_end > 5f) Results(T("climb.done"), -1, new[] { ("ui_cflower", _run.Seeds.ToString()) }, 24, T("climb.fact_title"), T("climb.fact." + (1 + Played % 4)), "cu_feather");
        }

        private void Draw(float dt)
        {
            var t = Time.time; _run.Where(out var x, out var y, out var z); var st = _run.State; var next = _run.Next; if (next != null && st != ClimbState.Fall) { var s = Mathf.Sign(next.X - _run.Here.X); _face = Mathf.MoveTowards(_face, s, dt * (st == ClimbState.Stand ? 7f : 14f)); }      // atlarken yüzü hep gideceği basamakta
            else if (_run.Done) _face = Mathf.MoveTowards(_face, 0f, dt * 3f);
            _sway = Mathf.Lerp(_sway, st == ClimbState.Walk ? 1f : 0f, 1f - Mathf.Exp(-dt * 6f));
            _okti.localPosition = new Vector3(x, y, z); _spin = Mathf.MoveTowards(_spin, 0f, dt / 0.80f); var yaw = Mathf.Lerp(180f, 105f, Mathf.Abs(_face)) * (_face < 0f ? -1f : 1f); if (_run.Done) yaw = 180f + 30f * Mathf.Sin(t * 0.8f) * 0.3f;
            var gust = st == ClimbState.Walk && _run.Here.Kind == LedgeKind.Gust; if (gust) yaw += _run.T * 540f; var flip = _spin > 0f ? 360f * (1f - Mathf.SmoothStep(0f, 1f, 1f - _spin)) : 0f;
            _okti.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(flip, 0f, 0f); if (_spin > 0f) _okti.localPosition += Vector3.up * 0.8f - _okti.localRotation * Vector3.up * 0.8f;
            _squash = Mathf.Lerp(_squash, st == ClimbState.Charge ? Mathf.Lerp(0.94f, 0.70f, _run.Charge) : 1f, 1f - Mathf.Exp(-dt * 11f)); var wide = 1f + (1f - _squash) * 0.55f; if (st == ClimbState.Charge && _run.Charge >= _run.Need) wide += 0.02f * Mathf.Sin(t * 42f); _okti.localScale = new Vector3(wide, _squash, wide);
            if (_glide != null) _glide.Open = gust || (st == ClimbState.Fall && _run.T > 0.12f);
            {      // yumuşak gölge hep altındaki basamakta: atlarken önce küçülüp sonra varacağı yerde büyür
                var a = _run.Here; var b = next ?? a; var over = st == ClimbState.Air && _run.T > 0.5f ? b : a; var hop = st == ClimbState.Air || st == ClimbState.Fall ? Mathf.Clamp01(Mathf.Abs(x - over.X) / 1.5f) : 0f; var on = _run.Here.Kind == LedgeKind.Bridge && st == ClimbState.Walk || gust;
                _shade.gameObject.SetActive(!on && hop < 0.98f); _shade.localPosition = new Vector3(Mathf.Lerp(x, over.X, hop), over.Y + 0.05f, z + 0.05f); _shade.localScale = Vector3.one * (1.5f * (1f - hop) + 0.01f);
            }
            // dolan halka: yetince altın olur
            var ck = st == ClimbState.Charge ? _run.Charge : 0f; _charge.T.localPosition = _okti.localPosition + Vector3.up * 0.09f; _charge.T.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.35f, ck); _charge.M.SetColor("_Color", _run.Charge >= _run.Need ? Theme.Hex("#FFC23D") : Color.white); _charge.Tint(0f, Mathf.Clamp01(ck * 3f));
            for (var i = 0; i < _marks.Count; i++) { var on = i == _run.At + 1 && !_run.Done && st != ClimbState.Air ? 1f : 0f; var m = _marks[i]; m.Gone = Mathf.MoveTowards(m.Gone, on, dt * 3.5f); m.Tint(0f, m.Gone * 0.95f); if (m.Gone > 0f) m.T.localPosition = new Vector3(_run.Path[i].X, _run.Path[i].Y + 0.07f + 0.05f * Mathf.Sin(t * 3f), _run.Path[i].Z); }
            foreach (var kv in _seeds) { if (kv.Value == null) continue; if (kv.Key <= _run.At || (kv.Key == _run.At + 1 && st == ClimbState.Air && _run.T > 0.45f)) { var to = _okti.localPosition + Vector3.up; kv.Value.localPosition = Vector3.Lerp(kv.Value.localPosition, to, 1f - Mathf.Exp(-dt * 12f)); kv.Value.localScale = Vector3.MoveTowards(kv.Value.localScale, Vector3.zero, dt * 2.2f); } else { kv.Value.localScale = Vector3.one * (0.62f + 0.08f * Mathf.Sin(t * 4f + kv.Key)); kv.Value.localPosition = Vector3.Lerp(kv.Value.localPosition, _seedHome[kv.Key], 1f - Mathf.Exp(-dt * 8f)); } }
            if (st == ClimbState.Fall && _run.T > 0.2f) { var target = _okti.localPosition + new Vector3(0f, -0.95f, 0f); _cloud.localPosition = _cloud.localPosition.y < _okti.localPosition.y - 8f ? target + new Vector3(0f, -4f, 0f) : Vector3.Lerp(_cloud.localPosition, target, 1f - Mathf.Exp(-dt * 13f)); } else _cloud.localPosition += Vector3.down * dt * 5f;
            if (_gust != null) for (var i = 0; i < _gust.childCount; i++) { var k = Mathf.Repeat(t * 0.32f + i / (float)_gust.childCount, 1f); var c = _gust.GetChild(i); c.localPosition = new Vector3(Mathf.Sin(k * 9f + i) * 0.25f, k * 8f, 0f); c.localScale = Vector3.one * Mathf.Lerp(1.6f, 2.8f, k) * Mathf.Sin(k * Mathf.PI); }
            var want = _run.Here.Zone == ClimbZone.Cave ? (_run.Here.Kind == LedgeKind.Gust && st == ClimbState.Walk ? _run.T : 0f) : _run.Here.Zone == ClimbZone.Cliff ? 1f : 2f; if (Mathf.Abs(_light - want) > 0.002f) Mood(Mathf.MoveTowards(_light, want, dt * 0.55f));
            if (Nature.On) { Nature.LampsBegin(); if (_light < 0.99f) foreach (var g in _glow) if (Mathf.Abs(g.At.y - _okti.localPosition.y) < 7f) Nature.Lamp(Root3.position + g.At, g.Reach, g.C, g.Power * (1f - 0.8f * _light) * (0.94f + 0.06f * Mathf.Sin(t * 1.1f + g.At.x))); Nature.LampsEnd(); }
        }

        private void PlaceCamera(float k)
        {
            var p = _okti.localPosition; _look = Mathf.Lerp(_look, _face, k * 0.4f); var end = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_end / 3f)); var back = Mathf.Lerp(8.0f, 9.8f, Mathf.InverseLerp(1.9f, 1.33f, Aspect)) + end * 1.4f;
            var want = new Vector3(p.x * 0.9f + _look * 1.0f, p.y + 1.35f, 0f); _cam = Vector3.Lerp(_cam, want, k); var side = Mathf.Sin(Time.time * 0.21f) * 0.25f - _look * 1.5f * (1f - end) + end * 4.2f;
            var eye = _cam + new Vector3(side, 2.5f + end * 0.3f, -back); var to = _cam + new Vector3(0f, 0.15f + end * 0.2f, 0.6f); Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = 44f;
        }

        public override string Debug(string arg)
        {
            if (arg == "finish") { _ev.Clear(); for (var i = 0; i < 20000 && !_run.Done; i++) { _run.Bot(1f / 30f, _ev); _run.Step(1f / 30f, _ev); } if (_run.Done && Playing) On(ClimbEvent.Top); return "at " + _run.At; }
            if (arg != null && arg.StartsWith("at ")) { var n = int.Parse(arg.Substring(3)); _ev.Clear(); for (var i = 0; i < 20000 && _run.At < n; i++) { _run.Bot(1f / 30f, _ev); _run.Step(1f / 30f, _ev); } _cam = _okti.localPosition; return "at " + _run.At; }
            if (arg == "state") return "at " + _run.At + "/" + _run.Path.Count + " " + _run.State + " seeds " + _run.Seeds; return base.Debug(arg);
        }
    }
}
