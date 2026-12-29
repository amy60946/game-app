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
    /// Halkalı Süzülüş (rüzgârlı tepe, 23 Aralık 2026): Okti çam ormanının üstünden kanyona dalar, bulutların arasından geçer, denizin üstünde yunuslarla süzülüp kumsala konar.
    /// Geçilen her halka kanat izini kendi rengine boyar; konunca gökte o renklerden bir kuşak kalır. Kurallar: Pofi.Logic.Places.SoarRun.
    /// </summary>
    public sealed class SoarScreen : OutdoorGame
    {
        protected override string Id => "soar";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Sweep, Ui.Icon("gd_glider"), (Ui.Icon("gd_ring"), Color.white), (Ui.Icon("gd_ring"), Color.white), (Ui.Icon("gd_ring"), Color.white));
        protected override Vector3 Origin => new Vector3(-2400f, 0f, 0f);

        private SoarRun _run; private readonly List<SoarEvent> _ev = new List<SoarEvent>(); private readonly List<LightRing> _rings = new List<LightRing>();
        private readonly List<(Vector3 P, Color C)> _path = new List<(Vector3, Color)>(); private readonly TrailRenderer[] _trails = new TrailRenderer[2]; private readonly List<Transform> _dolphins = new List<Transform>();
        private Transform _okti, _pet, _mavi, _ribbon, _rider; private GliderProp _craft; private readonly List<Transform> _dots = new List<Transform>(); private Vector2 _hold0, _aim0, _aim; private Text _count; private HandHint _hand; private Vector3 _cam; private float _roll, _pitch, _end, _maviK, _ribbonK, _log; private bool _moved, _photo; private int _shown = -1; private Color _tint = Color.white;

        private float Ground(float x, float z)
        {
            var k = z / _run.Length; var cx = SoarRun.PathX(k, _run.Phase); var n = Mathf.PerlinNoise(x * 0.05f + 9f, z * 0.05f); var n2 = Mathf.PerlinNoise(x * 0.17f, z * 0.17f + 4f); var d = Mathf.Abs(x - cx * 0.75f);
            var hills = 2.2f + n * 5.5f + n2 * 1.2f + Mathf.Max(0f, d - 13f) * 0.30f; var bed = Mathf.SmoothStep(-1.7f, 1.6f, Mathf.InverseLerp(2.6f, 7.5f, d + n2 * 2f)); var wall = bed + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(12.0f, 15.5f, d + (n - 0.5f) * 4f)) * (15f + n * 11f) + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(19f, 23f, d + n2 * 3f)) * 6f;
            var y = Mathf.Lerp(hills, wall, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.24f, k))); y = Mathf.Lerp(y, -3.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 0.60f, k)));
            var shore = _run.Length - 15f + 5f * Mathf.Sin(x * 0.07f) + x * x * 0.011f; y = Mathf.Max(y, Mathf.Lerp(-3.2f, 1.1f + Mathf.Max(0f, z - _run.Length - 12f) * 0.16f + n2 * 0.5f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shore - 9f, shore + 7f, z))));
            return Mathf.Lerp(y, -3.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(47f, 61f, Mathf.Abs(x) + n * 5f)));      // iki yanı denize iner: karanın kesik kenarı görünmez
        }

        protected override void BuildWorld()
        {
            App.Stage.SetSkyTones(Theme.Hex("#4FA8EE"), Theme.Hex("#8CCBF6"), Theme.Hex("#DDF1FB"), Theme.Hex("#DDF1FB"), 0.9f, 1f); Ambient("#AFCFE8", "#98AEB4", "#707B66");
            Lamp("Sun", 44f, -28f, new Color(1f, 0.95f, 0.84f), 1.3f); Lamp("Rim", 22f, 170f, new Color(0.75f, 0.9f, 1f), 0.4f); Haze("#BFE0F4", 0.70f, 34f, 75f); RealSky(-70f);
        }

        private static readonly Color Moss = new Color(0.17f, 0.31f, 0.14f);

        /// <summary>Uçarken alttan akan çalı, eğrelti ve çiçek öbekleri (45 m'lik dilimler, uzak ayrıntı düzeyi).</summary>
        private void Bushes(float len)
        {
            for (var z0 = -20f; z0 < len * 0.52f; z0 += 45f)
            {
                var l = new List<Plant>(); for (var i = 0; i < 150; i++)
                {
                    var z = z0 + R(0f, 45f); var cx = SoarRun.PathX(z / len, _run.Phase); var x = cx + R(-1f, 1f) * R(6f, 30f); var y = Ground(x, z); if (y < 1.1f || Mathf.Abs(Ground(x + 1f, z) - y) + Mathf.Abs(Ground(x, z + 1f) - y) > 1.3f) continue;
                    var kind = i % 5 == 0 ? PlantKind.Lupin : i % 5 == 1 ? PlantKind.Fern : i % 5 == 2 ? PlantKind.Broadleaf : PlantKind.Shrub; l.Add(new Plant { Kind = kind, X = x, Z = z, Yaw = R(0f, 360f), Scale = kind == PlantKind.Shrub ? R(1.6f, 2.8f) : R(1.5f, 2.3f), Tone = R(0f, 1f) });
                }
                if (l.Count > 0) Plants(l, Ground, true);
            }
        }

        protected override void Restart()
        {
            NewSet("Soar"); Rnd = new System.Random(DaySeed); _run = new SoarRun(Band, DaySeed); _rings.Clear(); _path.Clear(); _dolphins.Clear(); _end = 0f; _photo = false; _moved = false; _shown = -1; _maviK = 0f; _ribbonK = 0f; _ribbon = null; _tint = Color.white;
            var len = _run.Length;
            Land("Ground", Ground, (x, z, y) =>
            {
                var n = Mathf.PerlinNoise(x * 0.10f, z * 0.10f); var k = z / len; if (k > 0.55f || y < 0.75f) { var s = Color.Lerp(Sand, Grass, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.7f, 2.6f, y + n))); s.a = s.g > s.r ? 0f : 1f; return s; }
                // orman altı: koyu yosun, açıklıklarda ılık çimen, arada çiçek tarlası (benek benek) ve ince toprak izleri
                var fine = Mathf.PerlinNoise(x * 0.9f + 3f, z * 0.9f); var wood = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.62f, Mathf.PerlinNoise(x * 0.045f + 21f, z * 0.045f)));
                var c = Color.Lerp(Color.Lerp(Moss, GrassDark, n), Color.Lerp(GrassDark, Grass, 0.25f + 0.55f * n), wood) * (0.78f + 0.36f * fine);
                var bed = Mathf.PerlinNoise(x * 0.075f + 50f, z * 0.075f + 12f); if (bed > 0.60f) c = Color.Lerp(c, Color.Lerp(Theme.Hex("#9CC24A"), Theme.Hex("#C9CF5C"), n), 0.46f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.70f, bed)) * (0.6f + 0.7f * fine));
                c = Color.Lerp(c, Earth * 0.82f, 0.5f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 0.78f, Mathf.PerlinNoise(x * 0.23f + 8f, z * 0.23f)))); c.a = 0f; return c;
            }, -62f, 62f, -24f, len + 46f, 1.9f, 768);
            Bushes(len);
            if (RealSea((x, z) => Mathf.Abs(x) < 62f && z < len + 46f ? Ground(x, z) : Mathf.Max(-12f, -3.2f - 0.08f * Mathf.Max(Mathf.Abs(x) - 62f, z - len - 46f)), 0f, -150f, -34f, Mathf.Max(300f, (len + 90f) * 512f / 451f)) == null) Sea(-150f, 150f, -30f, len + 60f, 3.2f, (x, z) => { var y = Mathf.Abs(x) < 62f ? Ground(x, z) : -3f; return y > 0f ? 0f : -y * 4.2f; }, 0.10f);
            // orman: her tür kendi öbeğinde, 45 m'lik dilimlerle (arkada kalan çizilmez)
            foreach (var kind in new[] { "t_pine0", "t_pine1", "t_cypress", "t_round0", "t_birch" })
                for (var z0 = -20f; z0 < len * 0.52f; z0 += 45f)
                {
                    var l = new List<(Vector3, float, float)>(); var want = kind == "t_pine0" ? 26 : kind == "t_pine1" ? 20 : 7;
                    for (var i = 0; i < want; i++)
                    {
                        float x = R(-56f, 56f), z = z0 + R(0f, 45f); var y = Ground(x, z); var k = z / len; if (y < 0.7f || Mathf.Abs(x - SoarRun.PathX(k, _run.Phase)) < 5f && y > SoarRun.PathY(k) - 9f) continue; var slope = Mathf.Abs(Ground(x + 1f, z) - y) + Mathf.Abs(Ground(x, z + 1f) - y); if (slope > 1.5f) continue;
                        var size = R(5.5f, 9.5f); if (Mathf.Abs(x - SoarRun.PathX(k, _run.Phase)) < SoarRun.HalfW + 3f) size = Mathf.Min(size, Mathf.Max(2.2f, SoarRun.PathY(k) - y - 4.5f)); l.Add((new Vector3(x, y - 0.2f, z), size, R(0f, 360f)));
                    }
                    Forest(kind, l);
                }
            for (var i = 0; i < 26; i++) { float z = len * R(0.18f, 0.52f), cx = SoarRun.PathX(z / len, _run.Phase) * 0.75f, x = cx + (i % 2 == 0 ? 1f : -1f) * R(3f, 11f); Rock(i % 3 == 0 ? RockKind.Slab : RockKind.Boulder, i % 5, new Vector3(x, Ground(x, z) - 0.4f, z), R(0.9f, 2.4f), R(0f, 360f)); }
            // kanyonun iki yakası arasında halat köprü ve doğal kemer
            { var z = len * 0.36f; var cx = SoarRun.PathX(0.36f, _run.Phase) * 0.75f; const float span = 34f; var b = NatureMeshes.Put(Set, "bridge", Own(NatureMeshes.ToMesh(NatureShape.RopeBridge(span, 1.8f), "soarbridge"))); b.transform.localPosition = new Vector3(cx, SoarRun.PathY(0.36f) + 7.2f, z); }
            Rock(RockKind.Spire, 0, new Vector3(-24f, 3f, len * 0.30f), 7f, 30f); Rock(RockKind.Spire, 2, new Vector3(25f, 3f, len * 0.42f), 8f, 80f);
            foreach (var q in _run.Blocks)
            {
                var k = q.Z / len; if (SoarRun.ZoneOf(k) == 2)      // yüzen adacık: altı kaya, üstü çimen ve ağaç
                {
                    var t = Rock(RockKind.Slab, (int)q.Z % 5, new Vector3(q.X, q.Y - 0.6f, q.Z), q.R * 1.05f, q.Z * 7f); var top = NatureShape.Shape(RockKind.Slab, (int)q.Z % 5).Top * q.R * 1.05f; Tree((int)q.Z % 2 == 0 ? "t_blossom" : "t_pine2", new Vector3(q.X, q.Y - 0.7f + top, q.Z), q.R * 1.5f, q.Z * 3f); t.gameObject.AddComponent<SwimBob>().Rise = 0.25f; continue;
                }
                var ground = Mathf.Max(-2f, Ground(q.X, q.Z)); var body = NatureShape.Shape(RockKind.Spire, 1); var h = q.Y + q.R + 1.2f - ground; var s = Rock(RockKind.Spire, 1, new Vector3(q.X, ground - 0.5f, q.Z), q.R, q.Z * 11f); s.localScale = new Vector3(1f, h / Mathf.Max(0.5f, body.Top * q.R), 1f); if (SoarRun.ZoneOf(k) != 3 || (int)q.Z % 2 == 0) Tree("t_pine0", new Vector3(q.X, ground - 0.75f + h, q.Z), q.R * 1.7f, q.Z);
            }
            Clouds.Spawn(Set, new Vector3(0f, 9f, len * 0.60f), 34f, 12, -4f, 4f, 7f, 31); Clouds.Spawn(Set, new Vector3(0f, 26f, len * 0.62f), 40f, 9, -3f, 9f, 6f, 32); Clouds.Spawn(Set, new Vector3(0f, 34f, len * 0.5f), 150f, 12, -8f, 16f, 13f, 33);
            for (var i = 0; i < _run.Rings.Count; i++) { var g = _run.Rings[i]; var r = Ring(new Vector3(g.X, g.Y, g.Z), g.R, Hue(g.Tint), i * 0.31f); var nx = SoarRun.PathX((g.Z + 4f) / len, _run.Phase) - SoarRun.PathX((g.Z - 4f) / len, _run.Phase); r.T.localRotation = Quaternion.Euler(0f, Mathf.Atan2(nx, 8f) * Mathf.Rad2Deg, 0f); _rings.Add(r); }
            // deniz: üç yunus ve uzakta balina; kumsal: palmiyeler, şemsiye yerine çiçekli çalılar
            for (var i = 0; i < 3; i++) _dolphins.Add(Model("sf_dolphin", Set, new Vector3(0f, -4f, len * 0.8f), 1.5f, 0f, false, Theme.Hex("#5B8FC9"), 1f));
            for (var i = 0; i < 16; i++) { var x = (i - 7.5f) * 3.6f + R(-1.2f, 1.2f); var z = len + R(13f, 24f); Model("palm", Set, new Vector3(x, Ground(x, z) - 0.1f, z), R(1.1f, 1.7f), R(0f, 360f), true, Grass, 5f); }
            Harbour(len);
            var green = new List<Plant>(); for (var i = 0; i < 60; i++) { float x = R(-26f, 26f), z = len + R(13f, 30f); green.Add(new Plant { Kind = i % 5 == 0 ? PlantKind.Shrub : i % 5 == 1 ? PlantKind.Lupin : i % 5 == 2 ? PlantKind.Daisy : PlantKind.TallGrass, X = x, Z = z, Yaw = R(0f, 360f), Scale = R(0.9f, 1.4f), Tone = R(0f, 1f) }); } Plants(green, Ground);

            _okti = new GameObject("Ride").transform; _okti.SetParent(Set, false); _craft = GliderProp.Make(_okti, true); _rider = Okti(_craft.Seat, out _pet); if (_pet != null) RealAssets.Play(_pet, "idle", false);
            _dots.Clear(); for (var i = 0; i < 6; i++) { var g = GainFx.Glow(Set, Theme.Hex("#FFF6C8"), 0.9f, false); g.localScale = Vector3.zero; _dots.Add(g); } _aim = new Vector2(_run.X, _run.Y);
            for (var i = 0; i < 2; i++) _trails[i] = Trail(_okti, new Vector3(i == 0 ? -2.45f : 2.45f, 2.1f, -0.7f), 0.30f, 1.5f, Color.white); _mavi = Model("res_mavi", Set, new Vector3(0f, -60f, 0f), 0.8f, 0f, false, Color.white, 0.5f); { var rig = _mavi.GetComponentInChildren<ResidentRig>(); if (rig != null) rig.Fly = 1f; }
            _roll = _pitch = 0f; _cam = new Vector3(_run.X, _run.Y, 0f); Draw(0f); PlaceCamera(1f);
        }

        protected override void BuildHud() { _count = Pill("ui_cflower"); _shown = -1; _hand = Hand(() => (new Vector2(0.40f, 0.42f), new Vector2(0.62f, 0.55f))); Say.Say(T("soar.go"), 3f); }

        protected override void Tick(float dt)
        {
            if (Playing && !_run.Done)
            {
                float? tx = null, ty = null; if (DebugAuto) { var b = _run.Bot(); tx = b.X; ty = b.Y; _moved = true; }
                else if (Pointer(out var pos, out var began)) Steer(pos, began, out tx, out ty); else _aim = new Vector2(_run.X, _run.Y);
                if (_moved && _hand != null && _run.Passed > 0) { Destroy(_hand.gameObject); _hand = null; }
                _ev.Clear(); _run.Step(dt, tx, ty, _ev); foreach (var e in _ev) On(e); if (_shown != _run.Passed && _count != null) { _shown = _run.Passed; _count.text = _shown.ToString(); }
                if ((_log -= dt) <= 0f) { _log = 0.12f; _path.Add((new Vector3(_run.X, _run.Y + 1f, _run.Z), _tint)); }
            }
            else if (Playing) End(dt);
            Draw(dt); PlaceCamera(1f - Mathf.Exp(-dt * 5f));
        }

        /// <summary>
        /// Göreli sürüş (23 Aralık 2026, kullanıcı: "yönlendirmeyi optimize et"): parmak nereye değerse değsin taşıt sıçramaz; parmağın KAYDIĞI kadar kayar. Hedef yakındaki
        /// halkanın ortasına hafifçe çekilir: yön çocuğun, ince ayar oyunun.
        /// </summary>
        private void Steer(Vector2 pos, bool began, out float? tx, out float? ty)
        {
            if (began) { _hold0 = pos; _aim0 = new Vector2(_run.X, _run.Y); }
            var unit = 2f * 9.5f * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, Screen.height); _aim = _aim0 + (pos - _hold0) * unit * 1.45f;
            var mid = SoarRun.PathX(_run.Z / _run.Length, _run.Phase); var lim = SoarRun.HalfW + 1f; if (Mathf.Abs(_aim.x - mid) > lim) { var c = mid + Mathf.Sign(_aim.x - mid) * lim; _aim0.x += c - _aim.x; _aim.x = c; } var py = SoarRun.PathY(_run.Z / _run.Length); var cy = Mathf.Clamp(_aim.y, Mathf.Max(1.4f, py - 6f) - 1f, py + 7f); _aim0.y += cy - _aim.y; _aim.y = cy;      // sınırda parmak geri dönünce taşıt da hemen döner
            var n = NextRing(); var a = _aim; if (n >= 0) { var g = _run.Rings[n]; var d = new Vector2(g.X, g.Y) - a; var dz = g.Z - _run.Z; if (dz < 26f && d.magnitude < g.R * 1.9f) a += d * 0.55f * Mathf.InverseLerp(26f, 8f, dz); }
            tx = a.x; ty = a.y; if (((pos - _hold0) / Mathf.Max(1, Screen.height)).sqrMagnitude > 0.0009f) _moved = true;
        }

        private void On(SoarEvent e)
        {
            var at = Root3.position + _okti.localPosition + Vector3.up;
            switch (e)
            {
                case SoarEvent.Ring: _tint = Hue(_run.Rings[_run.LastRing].Tint); Audio.Sfx.Note(_run.Passed % 6, false); foreach (var t in _trails) Paint(t, _tint); for (var i = 0; i < 5; i++) Puff.Pop(at + Random.insideUnitSphere * 0.9f, R(0.12f, 0.24f), Color.Lerp(_tint, Color.white, 0.4f)); if (_count != null) Bump.Play(_count.transform.parent, 0.12f); break;
                case SoarEvent.Chain: Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Medium(); if (_maviK <= 0f) { _maviK = 0.01f; Say.Say(T("soar.mavi"), 2.4f); } break;
                case SoarEvent.Bump: Audio.Sfx.Play(Audio.SfxKind.Rustle); Audio.Haptics.Light(); for (var i = 0; i < 6; i++) Puff.Pop(at + Random.insideUnitSphere * 0.6f, 0.2f, new Color(0.75f, 0.92f, 0.55f)); break;
                case SoarEvent.Zone: if (_run.Zone > 0) Say.Say(T("soar.zone." + _run.Zone), 2.4f); break;
                case SoarEvent.Land: Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); Puff.Dust(Root3.position + _okti.localPosition, 1.4f, true); RealAssets.Play(_pet, "happy", false); Welcome(); Confetti.Burst(App.Overlay.transform, 50, 2.4f); Say.Say(T("soar.land"), 3.4f); Earn(-1, 22); Ribbon(); break;
            }
        }

        private readonly List<Transform> _hosts = new List<Transform>();
        /// <summary>Varış adası: iniş dairesi, fener ipleri, karşılayan adalılar, kulübe, tekne ve deniz kıyısı süsleri.</summary>
        private void Harbour(float len)
        {
            _hosts.Clear(); Vector3 G(float x, float z) => new Vector3(x, Ground(x, z), z); var c = G(0f, len + 6f); var sq = new GameObject("harbour").transform; sq.SetParent(Set, false); sq.localPosition = Vector3.zero;
            for (var i = 0; i < 18; i++) { var a = i / 18f * Mathf.PI * 2f; Rock(RockKind.Boulder, i % 5, G(Mathf.Cos(a) * 5.4f, c.z + Mathf.Sin(a) * 5.4f) - Vector3.up * 0.1f, R(0.22f, 0.36f), R(0f, 360f)); }
            var top = new Vector3[4]; for (var i = 0; i < 4; i++) { var at = G((i % 2 == 0 ? -1f : 1f) * 6.4f, c.z + (i < 2 ? 1.5f : 8.5f)); FestivalProps.Pole(sq, 3.8f).localPosition = at; top[i] = at + Vector3.up * 3.7f; }
            FestivalProps.Garland(sq, top[0], top[2], 0.5f, 7, 0); FestivalProps.Garland(sq, top[1], top[3], 0.5f, 7, 0); FestivalProps.Garland(sq, top[2], top[3], 0.9f, 0, 6);
            var arch = FestivalProps.Arch(sq); arch.localPosition = G(0f, c.z + 9.5f); var stall = FestivalProps.Stall(sq, 1); stall.localPosition = G(-9.5f, c.z + 7f); stall.localRotation = Quaternion.Euler(0f, 140f, 0f); var stall2 = FestivalProps.Stall(sq, 2); stall2.localPosition = G(9.5f, c.z + 7.5f); stall2.localRotation = Quaternion.Euler(0f, -140f, 0f);
            Model("b_hut", Set, G(-15f, c.z + 13f), 1f, 160f, true, Earth, 4f); Model("fn_boat_b", Set, new Vector3(13f, 0.05f, len - 11f), 1.4f, 60f, true, Earth, 2f); Model("p_starfish", Set, G(3.2f, c.z - 6.5f) + Vector3.up * 0.03f, 1.2f, 40f, false, Hue(0), 0.4f); var castle = RealAssets.ItemFootprint("decor_sandcastle", Set, 1.8f); if (castle != null) castle.localPosition = G(-6f, c.z - 6f);
            for (var i = 0; i < 14; i++) { var s = i % 2 == 0 ? -1f : 1f; var x = s * R(12f, 34f); var z = c.z + R(2f, 22f); Rock(i % 3 == 0 ? RockKind.Slab : RockKind.Boulder, i % 5, G(x, z) - Vector3.up * 0.3f, R(0.6f, 1.6f), R(0f, 360f)); }
            foreach (var (id, x, z, h) in new[] { ("res_kiskac", -3.4f, 7.2f, 1.3f), ("res_pitir", 3.2f, 7.6f, 1.4f), ("res_tosbi", 6.8f, 5.0f, 1.3f) }) { var t = RealAssets.Env(id, Set, h); if (t == null) continue; t.localPosition = G(x, c.z + z - 3f); t.localRotation = Quaternion.LookRotation(new Vector3(-x, 0f, -z)); _hosts.Add(t); }
        }

        /// <summary>Konunca karşılayanlar zıplar.</summary>
        private void Welcome() { foreach (var h in _hosts) if (h != null) h.gameObject.AddComponent<HopFor>().Init(5f, 0.35f); Whirl.Play(_okti, 2.4f, Whirl.Petals, 70); }

        /// <summary>Konunca gökte kalan kuşak: uçuşun son bölümünün yolu, geçilen halkaların renkleriyle.</summary>
        private void Ribbon()
        {
            var n = Mathf.Min(_path.Count, 130); if (n < 8) return; var v = new List<Vector3>(); var uv = new List<Vector2>(); var c = new List<Color>(); var tri = new List<int>(); var from = _path.Count - n;
            for (var i = 0; i < n; i++) { var k = i / (float)(n - 1); var p = _path[from + i]; var y = p.P.y + 5f + 13f * Mathf.Sin(k * Mathf.PI * 0.85f + 0.3f); var a = Mathf.Sin(Mathf.Clamp01(k * 4f) * Mathf.PI * 0.5f) * Mathf.Clamp01((1f - k) * 5f); var col = p.C == Color.white ? Hue(i / 22) : p.C; v.Add(new Vector3(p.P.x * 1.6f, y - 1.5f, p.P.z)); v.Add(new Vector3(p.P.x * 1.6f, y + 1.5f, p.P.z)); uv.Add(new Vector2(k * 8f, 0f)); uv.Add(new Vector2(k * 8f, 1f)); c.Add(new Color(col.r, col.g, col.b, a * 0.72f)); c.Add(c[c.Count - 1]); if (i > 0) { var b = i * 2; tri.AddRange(new[] { b - 2, b - 1, b, b, b - 1, b + 1 }); } }
            var m = Own(new Mesh { name = "ribbon" }); m.SetVertices(v); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(tri, 0); m.RecalculateBounds(); _ribbon = Shape("Ribbon", Set, m, ShaderMat("Pofi/Trail", Color.white), Vector3.zero);
        }

        private void End(float dt)
        {
            _end += dt; if (!_photo && _end > 3.4f) { _photo = true; Photo(); }
            if (_end > 4.8f) Results(T("soar.done"), -1, new[] { ("ui_cflower", _run.Passed.ToString()) }, 22, T("soar.fact_title"), T("soar.fact." + (1 + Played % 4)), "cu_feather");
        }

        private void Draw(float dt)
        {
            var t = Time.time; var air = !_run.Done; _roll = Mathf.Lerp(_roll, air ? -_run.VX * 4.2f : 0f, 1f - Mathf.Exp(-dt * 7f)); _pitch = Mathf.Lerp(_pitch, air ? 5f - _run.VY * 3.2f : 0f, 1f - Mathf.Exp(-dt * 6f));
            var y = air ? _run.Y + Mathf.Sin(t * 2.1f) * 0.10f : Ground(_run.X, _run.Z); _okti.localPosition = air ? new Vector3(_run.X, y, _run.Z) : Vector3.Lerp(_okti.localPosition, new Vector3(_run.X, y, _run.Z), 1f - Mathf.Exp(-dt * 6f)); _okti.localRotation = Quaternion.Euler(_pitch, air ? _run.VX * 1.6f : Mathf.MoveTowardsAngle(_okti.localEulerAngles.y, 0f, dt * 260f), _roll);
            _craft.Flap = air ? Mathf.Clamp01(0.25f + _run.VY * 0.10f + _run.Boost * 0.5f) : 0f; _craft.Bank = Mathf.Clamp(_run.VX * 0.16f, -1f, 1f); _rider.localRotation = Quaternion.Euler(0f, 0f, -_roll * 0.45f);      // Okti dönüşte içe yatar
            var nr = air ? NextRing() : -1; for (var i = 0; i < _dots.Count; i++) { if (nr < 0) { _dots[i].localScale = Vector3.zero; continue; } var g = _run.Rings[nr]; var f = Mathf.Repeat(t * 0.55f + i / (float)_dots.Count, 1f); var a = _okti.localPosition + Vector3.up * 1.2f; var b = new Vector3(g.X, g.Y, g.Z); var far = Mathf.Clamp01((b.z - a.z - 6f) / 8f) * Mathf.Clamp01((60f - b.z + a.z) / 10f); _dots[i].localPosition = Vector3.Lerp(a + Vector3.forward * 3f, b, f) + Vector3.up * (0.5f * Mathf.Sin(f * Mathf.PI)); _dots[i].localScale = Vector3.one * Mathf.Sin(f * Mathf.PI) * 0.42f * far; }
            for (var i = 0; i < _rings.Count; i++) { var g = _run.Rings[i]; var r = _rings[i]; var dz = g.Z - _run.Z; var show = Mathf.Clamp01((95f - dz) / 25f) * (g.Gone ? Mathf.Clamp01(1f + dz * 0.25f) : 1f); if (g.Passed) r.Gone = Mathf.Min(1f, r.Gone + dt * 1.9f); var next = i == NextRing(); r.Tint(r.Gone, show * (next ? 1f : 0.78f)); r.T.gameObject.SetActive(show > 0.01f && r.Gone < 1f); }
            if (_maviK > 0f && air) { _maviK = Mathf.MoveTowards(_maviK, 1f, dt * 0.7f); var side = new Vector3(2.7f + Mathf.Sin(t * 0.9f) * 0.5f, 1.3f + Mathf.Sin(t * 1.7f) * 0.3f, 1.2f); _mavi.localPosition = _okti.localPosition + Vector3.Lerp(new Vector3(14f, 6f, -4f), side, Mathf.SmoothStep(0f, 1f, _maviK)); _mavi.localRotation = Quaternion.Euler(0f, 0f, _roll * 0.7f); }
            for (var i = 0; i < _dolphins.Count; i++)      // denizde Okti'nin iki yanında sıçrayan yunuslar
            {
                var on = _run.Zone == 3; var k = Mathf.Repeat(t * 0.55f + i * 0.33f, 1f); var hop = Mathf.Sin(k * Mathf.PI * 2f); _dolphins[i].localPosition = new Vector3(_run.X * 0.6f + (i - 1) * 5.2f + (i == 1 ? 7.5f : 0f), on ? hop * 1.9f - 0.8f : -5f, Mathf.Min(_run.Z + 11f + i * 2.4f, _run.Length - 16f)); _dolphins[i].localRotation = Quaternion.Euler(-Mathf.Cos(k * Mathf.PI * 2f) * 42f, 0f, 0f);
                if (on && air && hop > -0.1f && hop < 0.1f && Random.value < dt * 12f) Puff.Splash(Root3.position + new Vector3(_dolphins[i].localPosition.x, 0.1f, _dolphins[i].localPosition.z), 0.8f);
            }
        }

        private int NextRing() { for (var i = 0; i < _run.Rings.Count; i++) if (!_run.Rings[i].Passed && !_run.Rings[i].Gone) return i; return -1; }

        private void PlaceCamera(float k)
        {
            var wide = Mathf.InverseLerp(1.9f, 1.33f, Aspect); var p = _okti.localPosition; var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_end / 2.6f)); _cam = Vector3.Lerp(_cam, new Vector3(p.x * 0.82f, p.y, 0f), k); _cam.z = p.z;
            var back = new Vector3(_cam.x, _cam.y + 2.9f, p.z - Mathf.Lerp(7.6f, 9f, wide)); var fore = new Vector3(p.x + 2.6f, p.y + 1.1f, p.z + 7.2f); var a = e * Mathf.PI; var mid = Vector3.Lerp(back, fore, e) + new Vector3(Mathf.Sin(a) * 6f, Mathf.Sin(a) * 1.2f, 0f);
            var to = Vector3.Lerp(new Vector3(_cam.x + _run.VX * 0.18f, _cam.y + 1.0f, p.z + 9f), new Vector3(p.x - 0.8f, p.y + 3.6f, p.z - 4f), e); Cam.transform.SetPositionAndRotation(Root3.position + mid, Quaternion.LookRotation(to - mid) * Quaternion.Euler(0f, 0f, _roll * 0.10f)); Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 54f + _run.Boost * 8f, k);
        }

        public override string Debug(string arg)
        {
            if (arg == "finish" || (arg != null && arg.StartsWith("at "))) { var to = arg == "finish" ? 2f : float.Parse(arg.Substring(3), System.Globalization.CultureInfo.InvariantCulture); _ev.Clear(); for (var i = 0; i < 9000 && !_run.Done && _run.Z / _run.Length < to; i++) { var b = _run.Bot(); _run.Step(1f / 60f, b.X, b.Y, _ev); if (i % 7 == 0) _path.Add((new Vector3(_run.X, _run.Y + 1f, _run.Z), _run.LastRing >= 0 ? Hue(_run.Rings[_run.LastRing].Tint) : Color.white)); } _okti.localPosition = new Vector3(_run.X, _run.Y, _run.Z); if (_run.Done && Playing) On(SoarEvent.Land); return "z " + _run.Z; }
            if (arg == "state") return "z " + (_run.Z / _run.Length).ToString("0.00") + " halka " + _run.Passed + "/" + _run.Rings.Count; return base.Debug(arg);
        }
    }

    /// <summary>Karşılama sevinci: verilen süre boyunca olduğu yerde zıplar, sonra kendini kaldırır.</summary>
    public sealed class HopFor : MonoBehaviour
    {
        private float _left, _height, _t; private Vector3 _base;
        public void Init(float seconds, float height) { _left = seconds; _height = height; _base = transform.localPosition; }
        private void Update()
        {
            _t += Time.deltaTime; var done = _t >= _left; var y = done ? 0f : Mathf.Abs(Mathf.Sin(_t * 5.2f)) * _height * Mathf.Clamp01((_left - _t) * 1.5f);
            transform.localPosition = _base + Vector3.up * y; if (done) Destroy(this);
        }
    }
}
