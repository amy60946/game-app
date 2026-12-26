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
    /// Balina Şarkısı (iskele, 23 Aralık 2026): gün batımında iskelenin ucunda Okti, karşısında kocaman bir balina. Balina renkli ses baloncuklarıyla ezgi söyler, çocuk aynı
    /// baloncuklara dokunarak yanıtlar; her dörtlükte denizde bir dost daha belirir, sonunda balina gökkuşağının altından sıçrar. Kurallar: Pofi.Logic.Places.WhaleSong.
    /// </summary>
    public sealed class WhaleScreen : OutdoorGame
    {
        protected override string Id => "whale";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Tap, null, (Ui.Icon("toy_bubble"), Color.white), (Ui.Icon("sea_whale"), Color.white), (Ui.Icon("toy_bubble"), Color.white));
        protected override Vector3 Origin => new Vector3(-1500f, 0f, -900f);
        private static readonly string[] PadColors = { "#FF7A6B", "#FFC94D", "#4FD3C4", "#7EA8FF", "#D39BFF" };
        private static readonly int[] PadNotes = { 0, 2, 3, 4, 5 };

        private sealed class Pad { public Transform T; public Material M; public Vector3 At; public float Glow, Bounce; }
        private WhaleSong _song; private readonly List<SongEvent> _ev = new List<SongEvent>(); private readonly List<Pad> _pads = new List<Pad>(); private readonly List<Transform> _friends = new List<Transform>(); private readonly List<float> _friendK = new List<float>(); private readonly Texture2D[] _tex = new Texture2D[5];
        private Transform _okti, _pet, _whale, _rainbow; private Material _rainbowM; private HandHint _hand; private Text _count; private float _nod, _spout, _end, _idle, _dive, _bow; private int _shown = -1; private bool _photo; private Vector3 _breach;

        protected override void BuildWorld()
        {
            App.Stage.SetSkyTones(Theme.Hex("#5C86D6"), Theme.Hex("#F6B08E"), Theme.Hex("#FFD9A0"), Theme.Hex("#F7C1A0"), 0.8f, 1f); Ambient("#C4B4D6", "#CFA49B", "#6E6F92");
            Lamp("Sun", 21f, 196f, new Color(1f, 0.80f, 0.56f), 1.15f); Lamp("Rim", 38f, 20f, new Color(0.72f, 0.82f, 1f), 0.62f); Haze("#F6C6A6", 0.62f, 34f, 80f); RealSky(196f, 0.85f, 21f, 1.15f);
        }

        protected override void Restart()
        {
            NewSet("Whale"); Rnd = new System.Random(DaySeed); _song = new WhaleSong(Band, DaySeed); _pads.Clear(); _friends.Clear(); _friendK.Clear(); _end = 0f; _photo = false; _shown = -1; _nod = _spout = _idle = _dive = _bow = 0f; _rainbow = null;
            float Coast(float x, float z) => -1.6f + (-6.5f - z + 1.4f * Mathf.Sin(x * 0.2f)) * (z > -6.5f + 1.4f * Mathf.Sin(x * 0.2f) ? 0.10f : 0.42f);
            float Shore(float x, float z) => z < -9f ? 0f : (z + 9f) * 1.1f + 1.4f * Mathf.Sin(x * 0.2f);
            if (RealSea(Coast, 0f, -60f, -26f, 120f) == null) { var sea = Sea(-150f, 150f, -20f, 170f, 2.4f, Shore, 0.10f).GetComponent<MeshRenderer>().sharedMaterial;
            sea.SetColor("_Deep", Theme.Hex("#2E6E9E")); sea.SetColor("_Shallow", Theme.Hex("#4FB5B8")); sea.SetColor("_Sky", Theme.Hex("#F3B79A")); sea.SetFloat("_SpecStrength", 0.75f); sea.SetFloat("_Gloss", 90f); }
            Land("Beach", Nature.On ? (System.Func<float, float, float>)Coast : (x, z) => -1.6f + Mathf.Max(0f, -6.5f - z + 1.4f * Mathf.Sin(x * 0.2f)) * 0.42f, (x, z, y) => { var c = Color.Lerp(Sand, GrassDark, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.2f, 3f, y))); c.a = c.g > c.r ? 0f : 1f; return c; }, -40f, 40f, -26f, Nature.On ? 14f : -4f, 1.1f, 128, -3.6f);
            // iskele: iki sıra kütük, babalar, halat, fenerler
            var deck = NatureMeshes.Put(Set, "deck", Own(NatureMeshes.ToMesh(NatureShape.LogBridge(15f, 3.4f), "whaledeck"))); deck.transform.localPosition = new Vector3(-1.4f, 0.95f, -5.6f); deck.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var w = new TreeMesh(); foreach (var z in new[] { 1.4f, -2.2f, -5.8f, -9.4f }) foreach (var s in new[] { -1f, 1f }) { var x = -1.4f + s * 1.75f; NatureShape.Pole(w, new List<P3> { new P3(x, -2.2f, z), new P3(x + 0.03f, 1.0f, z), new P3(x, 1.78f, z) }, 0.17f, 0.14f, 10, true); if (z > -9f) { var rope = new List<P3>(); for (var i = 0; i <= 8; i++) { var k = i / 8f; rope.Add(new P3(x, 1.62f - 0.34f * Mathf.Sin(k * Mathf.PI), z - 3.6f * k)); } NatureShape.Pole(w, rope, 0.035f, 0.035f, 6, false); } } NatureMeshes.Put(Set, "Posts", Own(NatureMeshes.ToMesh(w, "whaleposts")));
            foreach (var s in new[] { -1f }) { var l = Model("p_lantern", Set, new Vector3(-1.4f + s * 1.45f, 1.02f, 1.25f), 1.15f, 0f, true, Theme.Hex("#C98A4B"), 0.6f); var g = GainFx.Glow(l, Theme.Hex("#FFC46B"), 0.55f, false); g.localPosition = Vector3.up * 1.1f; g.localScale = Vector3.one * 1.9f; }
            Model("p_crates", Set, new Vector3(-0.25f, 1.02f, -3.5f), 0.7f, 25f, true, Theme.Hex("#B9824E"), 0.8f);
            // ufuk: çamlı tepeler, karşı kıyıda köyün ışıkları, bulut kuşağı
            for (var i = 0; i < 7; i++) { var a = (-62f + 21f * i) * Mathf.Deg2Rad; var d = 92f + (i % 3) * 14f; var p = new Vector3(Mathf.Sin(a) * d, -4f, Mathf.Cos(a) * d); if (i == 3) continue; Rock(i % 2 == 0 ? RockKind.Boulder : RockKind.Spire, i % 5, p, 10f + (i % 3) * 4f, i * 71f); var l = new List<(Vector3, float, float)>(); for (var q = 0; q < 16; q++) l.Add((p + new Vector3(R(-11f, 11f), 5.5f + R(0f, 4f), R(-8f, 0f)), R(5f, 9f), R(0f, 360f))); Forest(i % 2 == 0 ? "t_pine0" : "t_pine1", l); }
            Clouds.Spawn(Set, new Vector3(0f, 25f, 40f), 118f, 12, -9f, 15f, 12f, 47, 15f, 165f); for (var i = 0; i < 5; i++) Rock(RockKind.Boulder, i, new Vector3(i % 2 == 0 ? -9f - i : 8.5f + i, -0.9f, 1f + i * 2.2f), R(0.8f, 1.5f), i * 60f);

            _whale = Model("sf_whale", Set, Vector3.zero, 4.6f, 0f, true, Theme.Hex("#4F7FC4"), 2f); for (var i = 0; i < 3; i++) { var calf = i == 1; _friends.Add(Model(calf ? "sf_whale" : "sf_dolphin", Set, new Vector3(0f, -9f, 0f), calf ? 1.7f : 1.4f, 0f, false, Theme.Hex("#6FA0DC"), 1f)); _friendK.Add(0f); }
            _okti = Okti(Set, out _pet); _okti.localPosition = new Vector3(-1.4f, 1.03f, 1.0f); _okti.localRotation = Quaternion.Euler(0f, -52f, 0f); if (_pet != null) RealAssets.Play(_pet, "idle", false);
            for (var i = 0; i < _song.Pads; i++)
            {
                var k = _song.Pads == 1 ? 0.5f : i / (float)(_song.Pads - 1); var at = new Vector3(Mathf.Lerp(-3.7f, 4.6f, k), 2.35f + 1.35f * Mathf.Sin(k * Mathf.PI), 4.6f); var m = InkHeart.SpriteMat(Bubble(i)); Own(m); var t = Shape("Pad" + i, Set, Unit, m, at); _pads.Add(new Pad { T = t, M = m, At = at });
            }
            Draw(0f); PlaceCamera();
        }

        /// <summary>Ses baloncuğu: cam gibi kenar + içinde kendine özgü biçim (yıldız, kabuk, damla, ay, kalp). Renk seçemeyen çocuk da biçimden ve yerden tanır.</summary>
        private Texture2D Bubble(int i)
        {
            if (_tex[i] != null) return _tex[i]; const int n = 192; var t = Own(new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }); var c = Theme.Hex(PadColors[i]); var px = new Color32[n * n];
            for (var y = 0; y < n; y++) for (var x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v); if (r > 1f) continue; var rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.50f, 0.95f, r)); var a = Mathf.Clamp01((0.96f - r) * 34f) * (0.42f + 0.50f * rim); var col = Color.Lerp(Color.Lerp(c, Color.white, 0.10f), Color.Lerp(c, Color.white, 0.55f), rim * 0.8f + 0.25f * v);
                var hl = Mathf.Clamp01(1f - Mathf.Sqrt(Mathf.Pow((u + 0.40f) * 1.5f, 2f) + Mathf.Pow((v - 0.55f) * 3.0f, 2f)) * 2.6f); col = Color.Lerp(col, Color.white, hl * 0.95f); a = Mathf.Max(a, hl * 0.95f * Mathf.Clamp01((0.96f - r) * 34f));
                var d = Glyph(i, u / 0.50f, (v + 0.02f) / 0.50f); var sh = Mathf.Clamp01(-Glyph(i, (u - 0.02f) / 0.50f, (v + 0.07f) / 0.50f) * 24f); col = Color.Lerp(col, c * 0.55f, sh * 0.55f); a = Mathf.Max(a, sh * 0.6f); var g = Mathf.Clamp01(-d * 24f); col = Color.Lerp(col, Color.white, g); a = Mathf.Max(a, g); col.a = Mathf.Clamp01(a); px[y * n + x] = col;
            }
            t.SetPixels32(px); t.Apply(true, true); return _tex[i] = t;
        }

        /// <summary>İşaretli uzaklık (içeride eksi).</summary>
        private static float Glyph(int i, float x, float y)
        {
            var r = Mathf.Sqrt(x * x + y * y); var a = Mathf.Atan2(x, y);
            switch (i)
            {
                case 0: return r - (0.66f + 0.24f * Mathf.Cos(a * 5f));                                                                           // yıldız
                case 1: { var y1 = y + 0.55f; var q = Mathf.Sqrt(x * x + y1 * y1); var an = Mathf.Abs(Mathf.Atan2(x, y1)); var rib = Mathf.Abs(Mathf.Repeat(an * 3.1f + 0.5f, 1f) - 0.5f) < 0.10f && q > 0.35f ? 0.25f : -0.3f; return Mathf.Max(Mathf.Max(q - 1.30f - 0.05f * Mathf.Cos(an * 19f), an - 1.02f), rib); }      // deniz kabuğu
                case 2: { var k = Mathf.Clamp01((y + 0.25f) / 1.2f); return Mathf.Abs(x) - Mathf.Sqrt(Mathf.Max(0f, 0.42f - Mathf.Pow(Mathf.Min(0f, y + 0.25f), 2f))) * Mathf.Pow(1f - k, 1.15f) + (y > 0.95f || y < -0.9f ? 1f : 0f); }      // damla
                case 3: { float dx = x - 0.42f, dy = y - 0.22f; return Mathf.Max(r - 0.88f, 0.74f - Mathf.Sqrt(dx * dx + dy * dy)); }              // ay
                default: { var hx = x * 1.15f; var hy = y * 1.12f + 0.02f - Mathf.Sqrt(Mathf.Abs(hx)) * 0.62f + 0.12f; return hx * hx + hy * hy - 0.70f; }      // kalp
            }
        }

        protected override void BuildHud()
        {
            _count = Pill("sea_whale"); _shown = -1; Say.Say(T("whale.go"), 3.4f);
            _again = Candy.Round(Hud, Candy.White, "sea_whale", 124f, new Vector2(1f, 0f), new Vector2(-116f, 116f), () => { if (_song.Replay()) { _idle = 0f; Audio.Sfx.Play(Audio.SfxKind.Tap); Say.Say(T("whale.listen"), 1.8f); } });
        }

        private Button _again; private float _againT;
        /// <summary>"Yeniden dinle" yalnız sıra çocuktayken; 4 saniye dokunulmazsa hafifçe zıplar.</summary>
        private void Again(float dt)
        {
            if (_again == null) return; var on = _song.State == SongState.Turn; if (_again.gameObject.activeSelf != on) _again.gameObject.SetActive(on);
            if (on && _idle > 4f && (_againT -= dt) <= 0f) { _againT = 2.6f; Bump.Play(_again.transform, 0.16f); }
        }

        protected override void Tick(float dt)
        {
            if (Playing && _song.State != SongState.Done)
            {
                _ev.Clear(); if (DebugAuto) _song.Bot(dt, _ev); else if (Pointer(out var pos, out var began) && began) { var hit = Hit(pos); if (hit >= 0) { _pads[hit].Bounce = 1f; if (_song.State == SongState.Turn) { Audio.Sfx.Note(PadNotes[hit], false); _song.Tap(hit, _ev); _idle = 0f; } } }
                _song.Step(dt, _ev); foreach (var e in _ev) On(e); if (_shown != _song.Verse && _count != null) { _shown = _song.Verse; _count.text = Mathf.Min(_shown, _song.Verses.Count) + "/" + _song.Verses.Count; }
                _idle = _song.State == SongState.Turn ? _idle + dt : 0f; if (_hand == null && _song.State == SongState.Turn && (_idle > 6f || (_song.Verse == 0 && _song.Repeats == 0 && _song.Index == 0 && _idle > 0.4f && Played == 0))) _hand = Hand(() => { var p = Anchor(_pads[_song.Now[Mathf.Min(_song.Index, _song.Now.Length - 1)]].At); return (p, p); });
                if (_hand != null && _song.State != SongState.Turn) { Destroy(_hand.gameObject); _hand = null; }
            }
            else if (Playing) End(dt);
            Again(dt); Draw(dt); PlaceCamera();
        }

        private int Hit(Vector2 pos)
        {
            var best = -1; var near = 1.45f; var ray = Cam.ScreenPointToRay(pos); for (var i = 0; i < _pads.Count; i++) { var d = Vector3.Cross(ray.direction, Root3.position + _pads[i].T.localPosition - ray.origin).magnitude; if (d < near) { near = d; best = i; } } return best;
        }

        private void On(SongEvent e)
        {
            switch (e)
            {
                case SongEvent.Note: Audio.Sfx.Note(PadNotes[_song.Lit], true); _pads[_song.Lit].Bounce = 1f; _nod = 1f; Wave(); break;
                case SongEvent.YourTurn: Say.Say(T("whale.turn"), 1.8f); if (_pet != null) RealAssets.Play(_pet, "wave"); break;
                case SongEvent.Right: _bow = 1f; for (var i = 0; i < 3; i++) if (_song.Lit >= 0) Puff.Pop(Root3.position + _pads[_song.Lit].At + Random.insideUnitSphere * 0.6f, R(0.10f, 0.2f), Color.Lerp(Theme.Hex(PadColors[_song.Lit]), Color.white, 0.4f)); break;
                case SongEvent.Again: Say.Say(T("whale.again"), 2.2f); break;
                case SongEvent.Verse: if (_song.Verse >= _song.Verses.Count - 1) Earn(-1, 22);      // ödül son ezgi tamamlanınca: gösteriyi beklemeden çıkan da alır
                    _spout = 2.6f; _idle = 0f; Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); RealAssets.Play(_pet, "happy"); if (_song.Verse < _friendK.Count) _friendK[_song.Verse] = Mathf.Max(0.01f, _friendK[_song.Verse]); Say.Say(T("whale.verse." + Mathf.Min(3, _song.Verse + 1)), 2.6f); break;
                case SongEvent.All: _end = 0f; Say.Say(T("whale.finale"), 2.6f); foreach (var p in _pads) p.Bounce = 1f; break;
            }
        }

        private void Wave() { var p = Root3.position + new Vector3(0.7f, 0.08f, 6.4f); Ripple.Quiet(p, 2.6f, 0.7f); }

        private void End(float dt)
        {
            // hatıra fotoğrafında yüzü bize döner
            _okti.localRotation = Quaternion.Slerp(_okti.localRotation, Quaternion.Euler(0f, -152f, 0f), 1f - Mathf.Exp(-4f * dt));
            var was = _end; _end += dt; if (was < 2.15f && _end >= 2.15f) { Audio.Sfx.Play(Audio.SfxKind.Splash); Audio.Haptics.Medium(); Big(new Vector3(-5.6f, 0.1f, 15f)); RealAssets.Play(_pet, "happy", false); Rainbow_(); }
            if (!_photo && _end > 3.25f) { _photo = true; Photo(); }
            if (was < 4.25f && _end >= 4.25f) { Big(new Vector3(7.8f, 0.1f, 15f)); Audio.Sfx.Play(Audio.SfxKind.Success); Confetti.Burst(App.Overlay.transform, 60, 2.6f); }
            if (_end > 6.2f) Results(T("whale.done"), -1, new[] { ("sea_whale", _song.Verses.Count.ToString()) }, 22, T("whale.fact_title"), T("whale.fact." + (1 + Played % 4)), "sea_whale");
        }

        private void Big(Vector3 at) { for (var i = 0; i < 9; i++) { var a = i / 9f * Mathf.PI * 2f; Puff.Splash(Root3.position + at + new Vector3(Mathf.Cos(a) * R(0.6f, 2.4f), 0f, Mathf.Sin(a) * R(0.6f, 2.4f)), R(1.3f, 2.2f)); } }

        private void Rainbow_()
        {
            const int n = 48; var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var c = new Color[n * 2]; var tri = new List<int>(); var all = new List<Vector3>(); var au = new List<Vector2>(); var ac = new List<Color>();
            for (var b = 0; b < 6; b++) { var r0 = 27f - b * 0.95f; for (var i = 0; i < n; i++) { var a = Mathf.PI * (0.04f + 0.92f * i / (n - 1)); foreach (var r in new[] { r0 - 0.62f, r0 + 0.62f }) { all.Add(new Vector3(1.4f + Mathf.Cos(a) * r, -3f + Mathf.Sin(a) * r * 0.80f, 58f)); au.Add(new Vector2(i / (float)n * 2f, r < r0 ? 0f : 1f)); var h = Hue(b); ac.Add(new Color(h.r, h.g, h.b, 0.62f * Mathf.Sin(a))); } if (i > 0) { var q = (b * n + i) * 2; tri.AddRange(new[] { q - 2, q - 1, q, q, q - 1, q + 1 }); } } }
            var m = Own(new Mesh { name = "rainbow" }); m.SetVertices(all); m.SetUVs(0, au); m.SetColors(ac); m.SetTriangles(tri, 0); m.RecalculateBounds(); _rainbowM = ShaderMat("Pofi/Trail", Color.white); _rainbowM.SetColor("_Color", new Color(1f, 1f, 1f, 0f)); _rainbow = Shape("Rainbow", Set, m, _rainbowM, Vector3.zero);
        }

        private static readonly float[] FriendX = { -8.2f, 9.6f, 7.0f };

        private void Draw(float dt)
        {
            var t = Time.time; var singing = _song.State == SongState.Listen; _nod = Mathf.MoveTowards(_nod, 0f, dt * 1.8f); _spout = Mathf.MoveTowards(_spout, 0f, dt); _bow = Mathf.MoveTowards(_bow, 0f, dt * 2.2f);
            if (_song.State != SongState.Done || _end < 1.9f)      // iskelenin önünde yüzünü Okti'ye dönmüş, suyun üstünde süzülür
            {
                var down = _song.State == SongState.Done ? Mathf.SmoothStep(0f, 1f, _end / 1.7f) : 0f; _whale.localPosition = new Vector3(6.2f + Mathf.Sin(t * 0.35f) * 0.5f, -0.55f + Mathf.Sin(t * 0.9f) * 0.22f + 0.38f * Mathf.Sin(_nod * Mathf.PI) + 0.30f * _bow - down * 6.6f, 13f + down * 3f); _whale.localRotation = Quaternion.Euler(-9f * Mathf.Sin(_nod * Mathf.PI) + 2f * Mathf.Sin(t * 0.8f) + down * 24f, 204f + Mathf.Sin(t * 0.35f) * 5f, 3f * Mathf.Sin(t * 0.6f) + 8f * _bow);
            }
            else { var k = Mathf.Clamp01((_end - 2.0f) / 2.35f); var a = k * Mathf.PI; _whale.localPosition = new Vector3(Mathf.Lerp(-7.6f, 9.8f, k), -3.6f + 9.6f * Mathf.Sin(a), 15f); _whale.localRotation = Quaternion.AngleAxis(Mathf.Cos(a) * 58f, Vector3.forward) * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(0f, 0f, 34f * Mathf.Sin(a)); if (k >= 1f) _whale.localPosition = new Vector3(6f, -1.4f + Mathf.Sin(t) * 0.2f, 17f); }
            if (_spout > 0f && Random.value < dt * 34f) { var top = Root3.position + _whale.localPosition + new Vector3(0f, 2.8f, -0.8f); var h = R(0f, 1f); Puff.Pop(top + new Vector3((h - 0.5f) * 2.6f, 0.4f + 3.4f * Mathf.Sin(R(0.2f, 1f) * Mathf.PI * 0.5f), 0f), R(0.16f, 0.42f), Color.Lerp(Hue((int)(h * 6f)), Color.white, 0.35f)); }
            for (var i = 0; i < _friends.Count; i++)      // her dörtlükten sonra bir dost katılır
            {
                if (_friendK[i] <= 0f) continue; _friendK[i] = Mathf.MoveTowards(_friendK[i], 1f, dt * 0.7f); var k = Mathf.Repeat(t * (i == 1 ? 0.22f : 0.42f) + i * 0.4f, 1f); var x = FriendX[i]; var hop = Mathf.Sin(k * Mathf.PI * 2f); var f = _friends[i];
                f.localPosition = new Vector3(x + (i == 1 ? 0f : Mathf.Cos(k * Mathf.PI * 2f) * -1.6f), Mathf.Lerp(-6f, i == 1 ? -0.55f + 0.25f * hop : -0.5f + 1.7f * hop, _friendK[i]), 12f + i * 2f); f.localRotation = i == 1 ? Quaternion.Euler(-4f * hop, 215f, 0f) : Quaternion.Euler(-Mathf.Cos(k * Mathf.PI * 2f) * 44f, 90f, 0f);
            }
            for (var i = 0; i < _pads.Count; i++)
            {
                var p = _pads[i]; var lit = _song.Lit == i && _song.State != SongState.Done; p.Glow = Mathf.Lerp(p.Glow, lit ? 1f : 0f, 1f - Mathf.Exp(-dt * (lit ? 26f : 8f))); p.Bounce = Mathf.MoveTowards(p.Bounce, 0f, dt * 2.4f); var gone = _song.State == SongState.Done ? Mathf.Clamp01(1f - (_end - 0.15f * i) * 1.6f) : 1f;
                var help = _song.State == SongState.Turn && _idle > 4f && _song.Now[Mathf.Min(_song.Index, _song.Now.Length - 1)] == i ? 0.5f + 0.5f * Mathf.Sin(t * 5f) : 0f; var size = 0.98f * (1f + 0.26f * p.Glow + 0.12f * help + 0.16f * Mathf.Sin(p.Bounce * Mathf.PI * 3f) * p.Bounce) * gone; p.T.localPosition = p.At + new Vector3(0f, 0.16f * Mathf.Sin(t * 1.3f + i * 1.1f), -0.5f * p.Glow); p.T.localScale = Vector3.one * Mathf.Max(0.001f, size); p.T.rotation = Cam.transform.rotation;
                var turn = _song.State == SongState.Turn ? 0.92f : singing ? 0.58f : 0.70f; var on = Mathf.Max(p.Glow, help); p.M.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Lerp(turn, 1f, on)) * new Color(Mathf.Lerp(0.90f, 1.12f, on), Mathf.Lerp(0.90f, 1.12f, on), Mathf.Lerp(0.90f, 1.12f, on), 1f));
            }
            if (_rainbowM != null) _rainbowM.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01((_end - 2.3f) / 1.2f)));
        }

        private void PlaceCamera()
        {
            var wide = Mathf.InverseLerp(1.9f, 1.33f, Aspect); var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_end - 0.4f) / 2.2f)); var t = Time.time; var eye = Vector3.Lerp(new Vector3(-2.6f + Mathf.Sin(t * 0.17f) * 0.2f, 3.1f, -6.6f - wide * 2.6f), new Vector3(-3.4f, 2.3f, -7.8f - wide * 3f), e); var to = Vector3.Lerp(new Vector3(0.35f, 2.35f, 5f), new Vector3(0.6f, 3.9f, 8f), e);
            Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = 46f;
        }

        public override string Debug(string arg)
        {
            if (arg == "finish") { for (var i = 0; i < 6000 && _song.State != SongState.Done; i++) { _ev.Clear(); _song.Bot(0.1f, _ev); _song.Step(0.1f, _ev); } for (var i = 0; i < _friendK.Count; i++) _friendK[i] = 1f; if (Playing) On(SongEvent.All); return "bitti"; }
            if (arg == "state") return "dörtlük " + _song.Verse + " " + _song.State; return base.Debug(arg);
        }
    }
}
