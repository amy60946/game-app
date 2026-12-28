using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Serbest dalış (23 Aralık 2026, kullanıcı: "videodaki detaylarla denize dalıp yüzebilme; gölette de"): adada yüzerken "Dalış" ile iner. Giriş kartı, süre, hava sayacı ve yıldız yok;
    /// çocuk parmağıyla yön verir, dokununca kulaç atar, üstteki üç gölgeye benzeyen eşyayı yosunların arasında arar. Üçü bulununca dipteki dev istiridye açılır. Yüzeye çıkınca Okti adada
    /// daldığı yerde belirir. Kurallar: Pofi.Logic.Places.DiveTrip.
    /// </summary>
    public sealed class DiveScreen : OutdoorGame
    {
        /// <summary>Adaya dönüşte Okti suyun altından çıksın (MapScreen bir kez okur).</summary>
        public static bool CameUp;
        protected override string Id => "dive";
        protected override Vector3 Origin => new Vector3(-1800f, 0f, 1200f);
        private bool _lake; private DiveTrip _trip; private Material _bed, _top, _weed; private Transform _okti, _lean, _pet, _lid, _clam, _turtle; private readonly List<Transform> _finds = new List<Transform>(), _jelly = new List<Transform>(), _air = new List<Transform>(), _help = new List<Transform>(), _snow = new List<Transform>();
        private readonly float[] _gone = new float[3], _airT = new float[18]; private readonly List<DiveEvent> _ev = new List<DiveEvent>(); private readonly RawImage[] _slot = new RawImage[3]; private Texture2D _shots; private Button _act; private Image _actIcon; private Text _actText; private HandHint _hand;
        private Vector2 _from; private bool _held; private float _down, _far, _bank, _leanNow, _camYaw, _camPitch, _open, _t, _airNext, _photoT, _splash, _steered; private bool _atTop, _helped; private string _clip; private Vector3 _camPos; private static readonly Color Shade = new Color(0.07f, 0.20f, 0.27f, 0.88f);

        private string Deep => _lake ? "#23705A" : "#1C7890";

        protected override void Intro() { Begin(); }      // kart yok: su ekranı kapladığı an dalış başlar

        protected override void BuildWorld()
        {
            _lake = App.MiniGameId == "dive_lake"; NoiseMap.Ensure(); if (_lake) Ambient("#C6EDCF", "#86BFA0", "#4F8070"); else Ambient("#C2EEF0", "#7FC6CE", "#4A8894"); Lamp("Sun", 56f, 24f, new Color(1f, 0.99f, 0.90f), 1.25f); Lamp("Rim", 14f, 200f, _lake ? new Color(0.55f, 0.95f, 0.70f) : new Color(0.40f, 0.82f, 1f), 0.55f);
            if (_lake) App.Stage.SetSkyTones(Theme.Hex("#8FCFA6"), Theme.Hex("#3E8F72"), Theme.Hex("#23705A"), Theme.Hex("#174C40"), 0f, 0f); else App.Stage.SetSkyTones(Theme.Hex("#79D2DA"), Theme.Hex("#2F96AC"), Theme.Hex("#1C7890"), Theme.Hex("#124F63"), 0f, 0f); Haze(Deep, 0.96f, _lake ? 4f : 6f, _lake ? 8f : 12f);
            Nature.Dive(App.Stage, Origin.y + (_lake ? 7.5f : 11f), _lake); _bed = ShaderMat("Pofi/Deep", Sand); if (_lake) { _bed.SetColor("_Sand", new Color(0.72f, 0.66f, 0.44f)); _bed.SetColor("_Shade", new Color(0.33f, 0.44f, 0.30f)); _bed.SetColor("_Moss", new Color(0.24f, 0.44f, 0.17f)); }
            _top = ShaderMat("Pofi/Surface", Theme.Hex("#8FE0E8")); _top.SetColor("_Water", Theme.Hex(_lake ? "#2F8A6C" : "#2490A8")); _top.SetColor("_Sky", _lake ? new Color(0.78f, 0.93f, 0.80f) : new Color(0.72f, 0.93f, 0.96f)); _top.SetFloat("_Rough", _lake ? 0.35f : 0.65f); _weed = ShaderMat("Pofi/Flora", Color.white); _weed.SetFloat("_Wind", 0.8f); _weed.SetVector("_Far", new Vector4(90f, 100f, 0f, 0f));
            _okti = new GameObject("Diver").transform; _okti.SetParent(Root3, false); _lean = Okti(_okti, out _pet, "glasses_snorkel"); for (var i = 0; i < _airT.Length; i++) { _air.Add(Bubble(0.9f)); _airT[i] = 9f; } for (var i = 0; i < Column + Trail; i++) _help.Add(Bubble(1f)); for (var i = 0; i < 24; i++) _snow.Add(Bubble(0.35f));
        }

        private Transform Bubble(float power) { var g = GainFx.Glow(Root3, Theme.Hex("#D8FAFF"), power, true); g.gameObject.AddComponent<FaceCamera>(); g.localScale = Vector3.zero; return g; }

        private Vector3 At(float x, float z, float up = 0f) => new Vector3(x, _trip.Bed(x, z) + up, z);
        private bool Free(float x, float z, float r) { if (x * x + z * z < (3.2f + r) * (3.2f + r)) return false; foreach (var f in _trip.Finds) if ((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z) < (0.9f + r) * (0.9f + r)) return false; return true; }

        protected override void Restart()
        {
            NewSet("Water"); _finds.Clear(); _jelly.Clear(); _open = 0f; _t = 0f; _photoT = 0f; _helped = false; _clip = null; for (var i = 0; i < 3; i++) _gone[i] = 0f; var seed = DaySeed + (_lake ? 977 : 0); Rnd = new System.Random(seed); _trip = new DiveTrip(_lake, Band, seed); float r = _trip.R, d = _trip.Depth;
            Ground(r); _bed.SetVector("_Top", new Vector4(Root3.position.y + d, d, _lake ? 0f : 1f, 0f)); Lid(r * 1.5f, d); Weeds(r, d); Stones(r); if (_lake) Pads(r, d); else Reef(r);
            for (var i = 0; i < 3; i++)
            {
                var f = _trip.Finds[i]; var n = new GameObject("find").transform; n.SetParent(Set, false); n.localPosition = new Vector3(f.X, f.Y - 0.42f, f.Z); n.localRotation = Quaternion.Euler(R(-9f, 6f), Mathf.Atan2(f.X, f.Z) * Mathf.Rad2Deg + R(-40f, 40f), R(-10f, 10f)); SeaFinds.Build(f.Kind, n).localScale = Vector3.one * 1.35f; _finds.Add(n);
            }
            Shots();
            _clam = SeaFinds.Clam(Set, out _lid); _clam.localPosition = At(0f, 0f, -0.12f); _clam.localRotation = Quaternion.Euler(0f, 0f, 0f); for (var i = 0; i < 7; i++) { var j = Model("sf_jelly", Set, At(0f, 0f, 0.7f), 0.5f, i * 51f, false, Hue(i), 0.6f); var g = GainFx.Glow(j, Hue(i), 0.9f, false); g.gameObject.AddComponent<FaceCamera>(); g.localScale = Vector3.one * 1.6f; j.localScale = Vector3.zero; _jelly.Add(j); }
            Life(r, d); var sh = new List<(Vector3, float, float)>(); for (var i = 0; i < 16; i++) { var a = i * 2.4f; var q = r * 0.78f * Mathf.Sqrt((i + 0.5f) / 16f); sh.Add((At(Mathf.Cos(a) * q, Mathf.Sin(a) * q), d + 1f, R(0.6f, 1.5f))); } Beams(sh, _lake ? new Color(0.86f, 1f, 0.72f) : new Color(0.74f, 1f, 0.95f), _lake ? 0.30f : 0.26f);
            _camYaw = _trip.Yaw; _camPitch = _trip.Pitch * 0.5f; _splash = 1f; _steered = 0f; Draw(0f); Camera(1f, 1f);
        }

        // ------------------------------------------------------------ yer

        private void Ground(float r)
        {
            var step = _lake ? 0.62f : 0.85f; var ext = r * 1.26f; var n = Mathf.CeilToInt(ext * 2f / step) + 1; var v = new Vector3[n * n]; var t = new List<int>(n * n * 6); for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) { float x = Mathf.Lerp(-ext, ext, i / (float)(n - 1)), z = Mathf.Lerp(-ext, ext, j / (float)(n - 1)); v[j * n + i] = new Vector3(x, _trip.Bed(x, z), z); }
            for (var j = 0; j < n - 1; j++) for (var i = 0; i < n - 1; i++) { int a = j * n + i, b = a + 1, c = a + n, e = c + 1; if (v[a].y > _trip.Depth + 1f && v[b].y > _trip.Depth + 1f && v[c].y > _trip.Depth + 1f && v[e].y > _trip.Depth + 1f) continue; t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(e); }
            var m = Own(new Mesh { name = "bed" }); if (v.Length > 65000) m.indexFormat = IndexFormat.UInt32; m.vertices = v; m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); Shape("Bed", Set, m, _bed, Vector3.zero).GetComponent<MeshRenderer>().receiveShadows = true;
        }

        private void Lid(float ext, float y)
        {
            const int n = 34; var v = new Vector3[n * n]; var t = new int[(n - 1) * (n - 1) * 6]; var q = 0; for (var j = 0; j < n; j++) for (var i = 0; i < n; i++) v[j * n + i] = new Vector3(Mathf.Lerp(-ext, ext, i / (n - 1f)), y, Mathf.Lerp(-ext, ext, j / (n - 1f))); for (var j = 0; j < n - 1; j++) for (var i = 0; i < n - 1; i++) { int a = j * n + i, c = a + n; t[q++] = a; t[q++] = a + 1; t[q++] = c; t[q++] = a + 1; t[q++] = c + 1; t[q++] = c; }
            var m = Own(new Mesh { name = "surface", vertices = v, triangles = t }); m.RecalculateNormals(); m.RecalculateBounds(); var s = Shape("Surface", Set, m, _top, Vector3.zero).GetComponent<MeshRenderer>(); s.shadowCastingMode = ShadowCastingMode.Off; s.receiveShadows = false;
        }

        private void Weeds(float r, float d)
        {
            // yüzeye uzanan yosun ormanı: sık öbekler ve aralarında geçit; dipte ince ot
            var tall = new List<Vector4>(); var low = new List<Vector4>(); for (var i = 0; i < 1500 && tall.Count < (_lake ? 300 : 430); i++) { var a = R(0f, 6.283f); var q = r * Mathf.Sqrt(R(0.06f, 0.98f)); float x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; var m = Mathf.PerlinNoise(x * 0.16f + 20f, z * 0.16f + 3f); if (m < 0.55f && q < r * 0.84f || !Free(x, z, 0.5f)) continue; var b = _trip.Bed(x, z); var h = Mathf.Min(d - b - 0.25f, R(2.6f, 6.0f) * (0.6f + m)); if (h > 0.8f) tall.Add(new Vector4(x, b - 0.12f, z, h)); }
            Shape("Kelp", Set, Own(SeaDepths.Kelp(tall, 31, _lake ? 0.8f : 1.05f)), _weed, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (var i = 0; i < 1300; i++) { float x = R(-r, r) * 0.86f, z = R(-r, r) * 0.86f; var m = Mathf.PerlinNoise(x * 0.27f + 50f, z * 0.27f + 9f); if (m < 0.54f || !Free(x, z, 0f) || x * x + z * z > r * r * 0.74f) continue; for (var k = 0; k < 4; k++) { float px = x + R(-0.2f, 0.2f), pz = z + R(-0.2f, 0.2f); low.Add(new Vector4(px, _trip.Bed(px, pz) - 0.05f, pz, R(0.25f, 0.55f) + 1.4f * (m - 0.54f))); } }
            Shape("Meadow", Set, Own(SeaDepths.Kelp(low, 37, 0.24f, 4)), _weed, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private void Stones(float r)
        {
            var i = 0; foreach (var m in _trip.Mounds) for (var k = 0; k < 4; k++) { var a = R(0f, 6.283f); var q = m.W * R(0.35f, 0.95f); float x = m.X + Mathf.Cos(a) * q, z = m.Z + Mathf.Sin(a) * q; if (!Free(x, z, 0.8f)) continue; Rock(k == 0 ? RockKind.Boulder : k == 1 ? RockKind.Spire : RockKind.Slab, i++ % 5, At(x, z, -0.18f), k == 0 ? R(0.8f, 1.5f) : R(0.35f, 0.8f), R(0f, 360f)); }
            for (var k = 0; k < 22; k++) { float a = R(0f, 6.283f), q = r * R(0.15f, 0.8f), x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q; if (Free(x, z, 0.2f)) Rock(RockKind.Pebble, k % 5, At(x, z, -0.03f), R(0.12f, 0.30f), R(0f, 360f)); }
        }

        private void Reef(float r)
        {
            string[] coral = { "rf_coral_a", "rf_coral_b", "rf_coral_c" }; foreach (var m in _trip.Mounds) for (var k = 0; k < 5; k++) { var a = R(0f, 6.283f); var q = m.W * R(0.1f, 0.9f); float x = m.X + Mathf.Cos(a) * q, z = m.Z + Mathf.Sin(a) * q; if (Free(x, z, 0.5f)) Model(coral[k % 3], Set, At(x, z, -0.06f), R(0.9f, 1.7f), R(0f, 360f), k < 2, Theme.Hex("#FF7F7A"), 0.8f); }
            var s = _trip.Mounds[0]; var w = new Vector3(-s.X, 0f, -s.Z) * 0.92f; if (Free(w.x, w.z, 1.4f)) { var b = Model("fn_boat_b", Set, At(w.x, w.z, 0.15f), 1.9f, 0f, true, Theme.Hex("#6A5A48"), 2f); b.localRotation = Quaternion.Euler(8f, R(0f, 360f), -34f); }
            var g = _trip.Mounds[3]; if (Free(g.X * 0.8f, g.Z * 0.8f, 1.6f)) Model("rf_arch", Set, At(g.X * 0.8f, g.Z * 0.8f, -0.2f), 2.1f, Mathf.Atan2(g.X, g.Z) * Mathf.Rad2Deg, true, Theme.Hex("#5F97A0"), 3f); for (var k = 0; k < 16; k++) { float x = R(-r, r) * 0.6f, z = R(-r, r) * 0.6f; if (Free(x, z, 0f)) Model("p_starfish", Set, At(x, z, 0.03f), R(0.8f, 1.3f), R(0f, 360f), false, Theme.Hex("#FF8A5C"), 0.4f); }
        }

        /// <summary>Göl: yüzeyde nilüfer yaprakları (alttan ışığı süzer), dibe inen saplar, tomurcuklar; dipte batık dev kütük.</summary>
        private void Pads(float r, float d)
        {
            var c = new Craft(); for (var i = 0; i < 34; i++)
            {
                var a = i * 2.4f + R(-0.3f, 0.3f); var q = r * Mathf.Lerp(0.30f, 0.92f, Mathf.Sqrt((i + 0.5f) / 34f)); float x = Mathf.Cos(a) * q, z = Mathf.Sin(a) * q, s = R(0.55f, 1.15f), y = d + 0.02f, b = _trip.Bed(x, z); if (b > d - 0.3f) continue;
                c.With(i % 3 == 0 ? "#5E9A3E" : "#6FAE4A", Craft.Cloth).Push(new Vector3(x, y, z), Quaternion.Euler(0f, i * 77f, 0f)).Sheet(22, 3, (u, w) => { var e = Mathf.Lerp(0.16f, 6.12f, u); return new Vector3(Mathf.Cos(e) * w * s, 0.03f * Mathf.Sin(e * 5f) * w, Mathf.Sin(e) * w * s); }, new Vector2(2f, 1f), false, (u, w) => 0.72f + 0.35f * w).Pop();
                c.With("#5C7F3C", Craft.Cloth, 0.9f).Tube(new[] { new Vector3(x, y - 0.02f, z), new Vector3(x + R(-0.5f, 0.5f), Mathf.Lerp(b, y, 0.6f), z + R(-0.5f, 0.5f)), new Vector3(x + R(-0.7f, 0.7f), Mathf.Lerp(b, y, 0.3f), z + R(-0.7f, 0.7f)), new Vector3(x + R(-0.9f, 0.9f), b - 0.1f, z + R(-0.9f, 0.9f)) }, k => 0.030f, 6);
            }
            Shape("Pads", Set, Own(c.Mesh("pads")), Craft.TwoSided, Vector3.zero).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var m = _trip.Mounds[1]; var t = NatureMeshes.Wild(Set, new WildSpot { Kind = WildKind.GiantLog, Variant = 1, Size = 1.4f, Yaw = 0f }); if (t != null) { t.localPosition = At(m.X * 0.7f, m.Z * 0.7f, 0.5f); t.localRotation = Quaternion.Euler(0f, R(0f, 360f), 11f); }
        }

        private void Life(float r, float d)
        {
            Vector3 Diver() => new Vector3(_trip.X, _trip.Y, _trip.Z); for (var n = 0; n < 2; n++) { var k = n; var ph = k * 3.1f; var q = r * (k == 0 ? 0.36f : 0.55f); var s = FishSchool.Create(Set, _weed, _lake ? k == 0 ? "#E8743B" : "#7FA05A" : k == 0 ? "#F2A23A" : "#2F7FB8", "#F7EFD2", 5 + k); s.Diver = Diver; s.Path = () => { var t = Time.time * (0.10f + 0.03f * k) + ph; return new Vector3(Mathf.Cos(t) * q, d * (0.40f + 0.12f * k) + 0.7f * Mathf.Sin(t * 2.3f), Mathf.Sin(t) * q); }; }
            _turtle = Model("sf_turtle", Set, Vector3.zero, _lake ? 1.0f : 1.7f, 0f, true, Theme.Hex("#6FA86A"), 1.2f); _turtle.gameObject.AddComponent<Paddle>().Set(r * 0.5f, d * 0.62f, 0.16f); if (_lake) return; var ray = Model("sf_ray", Set, Vector3.zero, 1.8f, 0f, true, Theme.Hex("#5B7FA8"), 1.4f); ray.gameObject.AddComponent<Paddle>().Set(r * 0.66f, d * 0.30f, -0.11f); Model("sf_seahorse", Set, At(_trip.Mounds[2].X * 0.86f, _trip.Mounds[2].Z * 0.86f, 1.9f), 1.2f, R(0f, 360f), false, Theme.Hex("#F2B33D"), 0.6f).gameObject.AddComponent<SwimBob>();
        }

        /// <summary>Üç nesnenin resmi tek şeritte: üstte önce gölge, bulununca renkli.</summary>
        private void Shots()
        {
            const int H = 200; var booth = new GameObject("booth").transform; booth.SetParent(Root3, false); booth.localPosition = new Vector3(0f, -160f, 0f); var cg = new GameObject("cam"); cg.transform.SetParent(booth, false); cg.transform.localPosition = new Vector3(0f, 0f, -4f); var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = 0.62f; cam.aspect = 3f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 8f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
            for (var i = 0; i < 3; i++) { var h = new GameObject("h").transform; h.SetParent(booth, false); var f = SeaFinds.Build(_trip.Finds[i].Kind, h); var b = f.GetComponentInChildren<MeshFilter>().sharedMesh.bounds; var s = 1.06f / Mathf.Max(b.size.x, b.size.y); f.localScale = Vector3.one * s; f.localPosition = -b.center * s; h.localPosition = new Vector3((i - 1) * 1.24f, 0f, 0f); h.localRotation = Quaternion.Euler(-6f, 12f, 0f); }
            var rt = RenderTexture.GetTemporary(H * 3, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4); var act = RenderTexture.active; try { cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; _shots = Own(new Texture2D(H * 3, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }); _shots.ReadPixels(new Rect(0, 0, H * 3, H), 0, 0); _shots.Apply(false, true); } finally { cam.targetTexture = null; RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt); booth.gameObject.SetActive(false); Destroy(booth.gameObject); }
        }

        // ------------------------------------------------------------ gösterge

        protected override void BuildHud()
        {
            for (var i = 0; i < 3; i++)
            {
                var s = Ui.Rect(Hud, "Slot" + i, new Vector2(0.5f, 1f), new Vector2(148f, 148f), new Vector2((i - 1) * 160f, -92f)); var im = s.gameObject.AddComponent<Image>(); im.sprite = GoldKit.GoldDisc; im.raycastTarget = false; im.preserveAspect = true; var inner = Ui.Rect(s, "In", new Vector2(0.5f, 0.5f), new Vector2(116f, 116f)); var bg = inner.gameObject.AddComponent<Image>(); bg.sprite = GoldKit.Disc(GoldKit.CreamTop, GoldKit.CreamBot); bg.raycastTarget = false;
                var p = Ui.Rect(inner, "Pic", new Vector2(0.5f, 0.5f), new Vector2(96f, 96f)); var raw = p.gameObject.AddComponent<RawImage>(); raw.texture = _shots; raw.uvRect = new Rect(i / 3f, 0f, 1f / 3f, 1f); raw.color = _trip.Finds[i].Got ? Color.white : Shade; raw.raycastTarget = false; _slot[i] = raw;
            }
            BuildMark(); var (b, icon, lab) = GoldKit.Icon3D(Hud, "act_swim", 190f, new Vector2(1f, 0f), new Vector2(-170f, 170f), Theme.Hex("#4E2E14"), Act, T("dive.stroke"), GoldKit.Tone.Green, 0.2f, "act_base"); _act = b; _actIcon = icon; _actText = lab; _atTop = false; if (Played < 3) { _hand = Hand(() => (new Vector2(0.40f, 0.34f), new Vector2(0.52f, 0.50f))); Say.Say(T("dive.first", App.State.PetName), 6f); }
        }

        private void Act() { if (_atTop) Surface(); else Stroke(); }
        private void Stroke() { _trip.Stroke(); _steered = 1f; Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light(); for (var i = 0; i < 5; i++) Puffs(0.35f); }
        private void Surface() { var app = App; if (WaterCover.Busy) return; Audio.Sfx.Play(Audio.SfxKind.Splash); WaterCover.Play(app.Overlay.transform, Theme.Hex(_lake ? "#8FCFA6" : "#79D2DA"), true, () => { if (this != null && isActiveAndEnabled) app.Open(Logic.App.AppPage.Map); }); }
        protected override void OnDisable() { CameUp = true; base.OnDisable(); }

        // ------------------------------------------------------------ akış

        private static float Curve(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - 0.08f) / 0.92f), 1.3f);

        protected override void Tick(float dt)
        {
            _t += dt; float turn = 0f, climb = 0f; var going = false;
            if (Playing)
            {
                if (DebugAuto) { var b = _trip.Bot(); turn = b.Turn; climb = b.Climb; going = true; }
                else if (Pointer(out var pos, out var began))
                {
                    var unit = Mathf.Max(1f, Screen.height * 0.17f); if (began || !_held) { _from = pos; _down = 0f; _far = 0f; } _held = true; _down += dt; var v = (pos - _from) / unit; _far = Mathf.Max(_far, v.magnitude); if (v.magnitude > 1.5f) { _from = pos - v.normalized * unit * 1.5f; } turn = Mathf.Clamp(Curve(v.x), -1f, 1f); climb = Mathf.Clamp(Curve(v.y), -1f, 1f); going = _far > 0.12f; if (going) _steered = 1f;
                }
                else if (_held) { _held = false; if (_down < 0.24f && _far < 0.25f) Stroke(); }
                if (_hand != null && _steered > 0f && _t > 1.6f) { Destroy(_hand.gameObject); _hand = null; }
                _ev.Clear(); _trip.Step(dt, turn, climb, going, _ev); foreach (var e in _ev) On(e); var top = _trip.Y > _trip.Depth - 1.7f && _t > 2.2f; if (top != _atTop) { _atTop = top; _actText.text = T(top ? "dive.up" : "dive.stroke"); GoldKit.FitRibbon(_actText); GoldKit.SetIcon(_actIcon, top ? "act_surface" : "act_swim"); Bump.Play(_act.transform, 0.12f); }
                if (_trip.Quiet > 22f && !_helped && !_trip.Opened) { _helped = true; Say.Say(T("dive.help"), 2.6f); }
            }
            _bank = Mathf.Lerp(_bank, -turn * 30f, 1f - Mathf.Exp(-dt * 4f)); if (_photoT > 0f && (_photoT -= dt) <= 0f) { Photo(); } if (_fishT > 0f && (_fishT -= dt) <= 0f) { Audio.Sfx.Play(Audio.SfxKind.Sparkle); Say.Say(T("collection.new", _fish.Name), 4f); } Draw(dt); Camera(1f - Mathf.Exp(-dt * 2.8f), 1f - Mathf.Exp(-dt * 9f));
        }

        private Logic.Data.CollectionEntryDef _fish; private float _fishT;

        /// <summary>İstiridye uyanınca yeni bir balıkla tanışılır: Defter'deki balıklar ve "Bütün balıklar" rozeti yalnız buradan dolar.</summary>
        private void MeetFish()
        {
            _fish = Logic.Meta.CollectionBook.NextFish(App.Data.Collection, App.State.Collection, App.Level); if (_fish == null) return;
            Logic.Meta.CollectionBook.Discover(App.State.Collection, _fish, App.State.Counters); _fishT = 4.6f;
        }

        private void On(DiveEvent e)
        {
            switch (e)
            {
                case DiveEvent.Found:
                    var i = _trip.Last; _gone[i] = 0.001f; _helped = false; Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); _slot[i].color = Color.white; Bump.Play(_slot[i].transform.parent.parent, 0.28f); RealAssets.Play(_pet, "happy", false); _clip = "happy"; _joy = 1.1f; if (_trip.Got < 3) Say.Say(T("dive.find." + SeaFinds.Ids[_trip.Finds[i].Kind]), 3.4f); break;
                case DiveEvent.All: Say.Say(T("dive.all"), 4f); Audio.Sfx.Play(Audio.SfxKind.Chime); break;
                case DiveEvent.Opened: _open = 0.001f; _photoT = 3.1f; MeetFish(); SeaFriends.Meet(App, 3); Earn(-1, 12); Audio.Sfx.Play(Audio.SfxKind.Sparkle); Audio.Haptics.Medium(); Say.Say(T("dive.clam"), 4f); break;
                case DiveEvent.TopReached: Audio.Sfx.Play(Audio.SfxKind.Pop); break;
            }
        }

        private float _joy;

        private void Draw(float dt)
        {
            var p = new Vector3(_trip.X, _trip.Y, _trip.Z); var k = Mathf.Clamp01(_trip.Speed / DiveTrip.Slow); _leanNow = Mathf.Lerp(_leanNow, Mathf.Lerp(22f, 78f, k) - _trip.Pitch, dt <= 0f ? 1f : 1f - Mathf.Exp(-dt * 4.5f)); _splash = Mathf.MoveTowards(_splash, 0f, dt / 1.5f);
            var q = Quaternion.Euler(0f, _trip.Yaw, 0f) * Quaternion.AngleAxis(_bank, Vector3.forward) * Quaternion.Euler(_leanNow, 0f, 0f); _okti.localRotation = q; _okti.localPosition = p + Vector3.up * (0.09f * Mathf.Sin(_t * 1.7f) * (1.2f - k) + 1.3f * _splash * _splash) - q * Vector3.up * 0.85f; _lean.localRotation = Quaternion.Euler(0f, Mathf.Sin(_t * 6.5f) * 8f * k, Mathf.Sin(_t * 3.2f) * 5f * k);
            _joy -= dt; var clip = _joy > 0f ? "happy" : k > 0.45f ? "walk" : "idle"; if (_pet != null && clip != _clip) { _clip = clip; RealAssets.Play(_pet, clip); }
            // nefes baloncukları: ağızdan üçer üçer; girişte bulut gibi
            if ((_airNext -= dt) <= 0f) { _airNext = _splash > 0f ? 0.05f : _trip.Burst > 0f ? 0.10f : 0.42f; Puffs(_splash > 0f ? 0.9f : 0.16f); }
            for (var i = 0; i < _air.Count; i++) { if (_airT[i] > 2.4f) { _air[i].localScale = Vector3.zero; continue; } _airT[i] += dt; var a = _air[i]; var y = a.localPosition; y += new Vector3(Mathf.Sin(_t * 4f + i) * 0.25f, 1.5f + 0.5f * (i % 3), Mathf.Cos(_t * 3f + i) * 0.25f) * dt; a.localPosition = y; a.localScale = y.y > _trip.Depth ? Vector3.zero : Vector3.one * (0.10f + 0.05f * (i % 4)) * Mathf.Clamp01(_airT[i] * 6f) * Mathf.Clamp01((2.4f - _airT[i]) * 3f) * (_splash > 0f ? 2.2f : 1f); }
            for (var i = 0; i < _snow.Count; i++) { var c = Cam.transform.position - Root3.position; const float w = 14f; float X(float s, float at) => at + Mathf.Repeat(s - at + w * 0.5f, w) - w * 0.5f; var o = new Vector3(X(i * 3.71f + _t * 0.10f, c.x), X(i * 5.13f - _t * 0.07f, c.y), X(i * 7.77f, c.z)); _snow[i].localPosition = o; _snow[i].localScale = o.y > _trip.Depth || (o - c).sqrMagnitude < 2f ? Vector3.zero : Vector3.one * (0.035f + 0.015f * (i % 3)); }
            // bulunan eşya: yükselir, döner, küçülür
            for (var i = 0; i < _finds.Count; i++) { if (_gone[i] <= 0f || _finds[i] == null) continue; _gone[i] += dt / 1.25f; var g = _gone[i]; if (g >= 1f) { Destroy(_finds[i].gameObject); _finds[i] = null; continue; } var f = _trip.Finds[i]; _finds[i].localPosition = Vector3.Lerp(new Vector3(f.X, f.Y - 0.42f, f.Z), p + Vector3.up * 1.3f, Mathf.SmoothStep(0f, 1f, g * 1.4f)); _finds[i].Rotate(0f, 420f * dt, 0f, Space.World); _finds[i].localScale = Vector3.one * (g < 0.7f ? 1f + 0.25f * Mathf.Sin(g / 0.7f * Mathf.PI) : Mathf.SmoothStep(1f, 0f, (g - 0.7f) / 0.3f)); }
            // uzun süre bulamayana: sıradaki eşyadan yükselen baloncuk sütunu, dalgıçtan ona uzanan baloncuk izi, eşya ekranda değilse kenarda yönü
            var tg = Playing && (_trip.Quiet > 14f || _trip.Got == 3) ? _trip.Target() : null; var goal = tg.HasValue ? new Vector3(tg.Value.X, tg.Value.Y, tg.Value.Z) : p; var way = goal - p; var len = way.magnitude;
            for (var i = 0; i < _help.Count; i++)
            {
                var b = _help[i]; if (tg == null) { b.localScale = Vector3.zero; continue; }
                if (i < Column) { var u = Mathf.Repeat(_t * 0.22f + i / (float)Column, 1f); b.localPosition = new Vector3(goal.x + Mathf.Sin(i * 2.1f + u * 9f) * 0.35f, goal.y + 0.3f + u * (_trip.Depth - goal.y), goal.z + Mathf.Cos(i * 1.7f + u * 8f) * 0.35f); b.localScale = Vector3.one * (0.28f + 0.09f * (i % 3)) * Mathf.Sin(u * Mathf.PI); continue; }
                var v = Mathf.Repeat(_t * 0.35f + (i - Column) / (float)Trail, 1f); var far = Mathf.Min(len - 0.6f, 7f); b.localPosition = p + way / Mathf.Max(0.01f, len) * Mathf.Lerp(1.3f, far, v) + new Vector3(0f, 0.12f * Mathf.Sin(_t * 3f + i * 1.9f), 0f); b.localScale = far < 1.6f ? Vector3.zero : Vector3.one * (0.13f + 0.04f * (i % 2)) * Mathf.Sin(v * Mathf.PI);
            }
            Point(tg.HasValue, goal);
            // istiridye: yaklaşınca aralanır, açılınca denizanaları ışıkla yükselir
            var near = Mathf.Clamp01(1f - ((p - _clam.localPosition).magnitude - 2.5f) / 5f); if (_open > 0f) _open = Mathf.Min(1f, _open + dt / 1.6f); var lid = Mathf.Lerp(_trip.Got == 3 ? 9f + 4f * Mathf.Sin(_t * 2f) : 4f + 5f * near * (0.5f + 0.5f * Mathf.Sin(_t * 1.3f)), 52f, Mathf.SmoothStep(0f, 1f, _open)); _lid.localRotation = Quaternion.Euler(lid, 0f, 0f);
            if (_open > 0f) { _rise += dt; for (var i = 0; i < _jelly.Count; i++) { var u = Mathf.Max(0f, _rise - 0.7f - i * 0.28f); var a = i * 0.9f + u * 0.35f; var q2 = Mathf.Min(1f, u / 2.5f) * (1.6f + 0.35f * i); _jelly[i].localPosition = _clam.localPosition + new Vector3(Mathf.Cos(a) * q2, 0.7f + Mathf.Min(_trip.Depth - 2.8f, u * 0.55f) + 0.25f * Mathf.Sin(_t * 1.8f + i), Mathf.Sin(a) * q2); _jelly[i].localScale = Vector3.one * 0.62f * Mathf.Clamp01(u * 1.6f) * (1f + 0.10f * Mathf.Sin(_t * 3.4f + i)); } } else _rise = 0f;
        }

        private const int Column = 12, Trail = 9; private RectTransform _mark, _markTip; private RawImage _markPic; private Image _markClam; private float _markIn;
        private void BuildMark()
        {
            _markIn = 0f;
            _mark = Ui.Rect(Hud, "Mark", new Vector2(0.5f, 0.5f), new Vector2(132f, 132f)); _markTip = Ui.Rect(_mark, "Tip", new Vector2(0.5f, 0.5f), new Vector2(46f, 46f)); var ti = _markTip.gameObject.AddComponent<Image>(); ti.color = Theme.Hex("#F2B63A"); ti.raycastTarget = false;
            var disc = Ui.Rect(_mark, "Disc", new Vector2(0.5f, 0.5f), new Vector2(132f, 132f)); GoldKit.RimDisc(disc, GoldKit.CreamTop, GoldKit.CreamBot, 6f); var p = Ui.Rect(disc, "Pic", new Vector2(0.5f, 0.5f), new Vector2(88f, 88f)); _markPic = p.gameObject.AddComponent<RawImage>(); _markPic.texture = _shots; _markPic.color = Shade; _markPic.raycastTarget = false;
            _markClam = Ui.IconImage(disc, "mo_oyster", new Vector2(0.5f, 0.5f), 92f).GetComponent<Image>(); _mark.localScale = Vector3.zero; _mark.gameObject.SetActive(false);
        }

        /// <summary>Aranan şey ekranda değilse kenarda resmi ve yönü; çocuk oraya döner. Dokunma almaz.</summary>
        private void Point(bool on, Vector3 goal)
        {
            if (_mark == null) return; var c = Cam.transform.InverseTransformPoint(Root3.TransformPoint(goal)); var r = Hud.rect; var m = EdgeMark.Of(c.x, c.y, c.z, r.width * 0.5f, r.height * 0.5f, Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 130f, 260f, 130f); on = on && !m.InView;
            _markIn = Mathf.MoveTowards(_markIn, on ? 1f : 0f, Time.unscaledDeltaTime / 0.25f); if (_markIn <= 0f) { if (_mark.gameObject.activeSelf) _mark.gameObject.SetActive(false); return; } if (!_mark.gameObject.activeSelf) _mark.gameObject.SetActive(true); _mark.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, _markIn) * (1f + 0.05f * Mathf.Sin(_t * 4f)); if (!on) return;
            var at = new Vector2(m.X, m.Y); if (at.x > r.width * 0.5f - 330f && at.y < 340f - r.height * 0.5f) at.y = 340f - r.height * 0.5f; _mark.anchoredPosition = at; var a = m.Angle * Mathf.Deg2Rad; _markTip.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 62f; _markTip.localRotation = Quaternion.Euler(0f, 0f, m.Angle + 45f);
            var i = _trip.TargetIndex(); _markPic.enabled = i >= 0; _markClam.enabled = i < 0; if (i >= 0) _markPic.uvRect = new Rect(i / 3f, 0f, 1f / 3f, 1f);
        }

        private float _rise; private int _airI;
        private void Puffs(float spread) { for (var n = 0; n < 3; n++) { _airI = (_airI + 1) % _air.Count; var f = Quaternion.Euler(-_trip.Pitch, _trip.Yaw, 0f) * Vector3.forward; _air[_airI].localPosition = new Vector3(_trip.X, _trip.Y, _trip.Z) + f * 0.55f + Random.insideUnitSphere * spread; _airT[_airI] = 0f; } }

        private void Camera(float turn, float follow)
        {
            _camYaw = Mathf.LerpAngle(_camYaw, _trip.Yaw, turn); _camPitch = Mathf.Lerp(_camPitch, _trip.Pitch * 0.62f, turn); var p = new Vector3(_trip.X, _trip.Y, _trip.Z); var rot = Quaternion.Euler(-_camPitch, _camYaw, 0f); var back = Mathf.Lerp(4.7f, 5.8f, Mathf.InverseLerp(1.9f, 1.33f, Aspect)) + 0.6f * _trip.Burst; var want = p;
            for (var k = 1f; k > 0.3f; k -= 0.1f) { want = p - rot * Vector3.forward * back * k + Vector3.up * 1.15f; if (_trip.Bed(want.x, want.z) + 0.55f < Mathf.Min(want.y, _trip.Depth - 0.6f)) break; }      // kıyı duvarında ve tepecikte yaklaşır
            want.y = Mathf.Clamp(want.y, _trip.Bed(want.x, want.z) + 0.55f, _trip.Depth - 0.35f); _camPos = follow >= 1f ? want : Vector3.Lerp(_camPos, want, follow); var look = p + rot * Vector3.forward * 2.6f + Vector3.up * 0.30f - _camPos; Cam.transform.SetPositionAndRotation(Root3.position + _camPos, Quaternion.LookRotation(look)); Cam.fieldOfView = 54f + 7f * _trip.Burst;
        }

        /// <summary>Ayıklama: find (sıradaki hedefin yanına), top (yüzeye), up (çık), stroke, look YAW PITCH, state.</summary>
        public override string Debug(string arg)
        {
            var g = _trip.Target(); if (arg == "find" && g != null) { var t = g.Value; var d = new Vector2(t.X, t.Z).normalized * 3.6f; if (d.sqrMagnitude < 1f) d = new Vector2(0f, 6.5f); _trip.X = t.X - d.x; _trip.Z = t.Z - d.y; _trip.Y = t.Y + 1.2f; _trip.Yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; _trip.Pitch = -10f; Camera(1f, 1f); return "yanında"; }
            if (arg == "top") { _trip.Y = _trip.Depth - 1f; _trip.Pitch = 0f; return "yüzey"; } if (arg == "up") { Surface(); return "çıkıyor"; } if (arg == "stroke") { Stroke(); return "kulaç"; } if (arg == "state") return $"göl={_lake} ({_trip.X:0.0}, {_trip.Y:0.0}, {_trip.Z:0.0}) yön {_trip.Yaw:0} hız {_trip.Speed:0.0} bulunan {_trip.Got} açıldı {_trip.Opened}"; return base.Debug(arg);
        }

        /// <summary>Kendi yolunda ağır ağır dönen hayvan (kaplumbağa, vatoz).</summary>
        private sealed class Paddle : MonoBehaviour
        {
            private float _r, _y, _w, _t; private Quaternion _own; public void Set(float r, float y, float w) { _r = r; _y = y; _w = w; _t = 1.3f; _own = transform.localRotation; Update(); }
            private void Update() { _t += Time.deltaTime; var a = _t * _w; var q = _r * (1f + 0.22f * Mathf.Sin(a * 2.3f)); transform.localPosition = new Vector3(Mathf.Cos(a) * q, _y + 0.8f * Mathf.Sin(a * 3.1f), Mathf.Sin(a) * q); var yaw = -a * Mathf.Rad2Deg + (_w > 0f ? 0f : 180f); transform.localRotation = Quaternion.Euler(6f * Mathf.Sin(_t * 1.1f), yaw, 10f * Mathf.Sin(_t * 0.9f)) * _own; }
        }
    }
}
