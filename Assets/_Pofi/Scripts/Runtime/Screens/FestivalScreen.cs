using System.Collections.Generic;
using Pofi.Logic.Island;
using Pofi.Logic.Places;
using Pofi.Logic.Economy;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Ada Orkestrası (festival alanı, 23 Aralık 2026; eski "fenerlere dokun" ekranının yerine). Akşam üstü festival sokağı: kâğıt fenerler sokak boyunca davullara
    /// doğru süzülür, çocuk tam davula değdiği anda vurur; yakaladığı fener sokağın üstündeki ipe asılıp yanar, kaçan gökyüzüne süzülür. Sonra kendi ritmini
    /// uydurur, ada halkı onu sahnede çalıp dans eder. Kurallar: Pofi.Logic.Places.DrumParade.
    /// </summary>
    public sealed class FestivalScreen : OutdoorGame
    {
        protected override string Id => "festival";
        protected override void IntroArt(RectTransform box) => GestureDemo.Show(box, GestureDemo.Move.Beat, null, (Ui.Icon("gd_lantern0"), Color.white), (Ui.Icon("gd_lantern1"), Color.white), (Ui.Icon("gd_lantern2"), Color.white));
        protected override Vector3 Origin => new Vector3(-1500f, 0f, 900f);

        private sealed class Lamp3 { public DrumNote N; public Transform T; public float K; public Vector3 From, To; public bool Up; public float Phase; }
        private sealed class Friend { public Transform T; public Vector3 At; public float Yaw, Hop, In, Phase; public int Lane; public bool Fly; }

        private DrumParade _g; private readonly List<DrumEvent> _ev = new List<DrumEvent>(); private readonly List<Transform> _drums = new List<Transform>(), _rings = new List<Transform>(); private readonly List<float> _hit = new List<float>(); private readonly List<Lamp3> _lamps = new List<Lamp3>(); private readonly List<Friend> _friends = new List<Friend>(); private readonly List<Vector3> _slots = new List<Vector3>();
        private Transform _okti, _pet, _sun; private RectTransform _strip; private readonly List<Image> _dots = new List<Image>(); private HandHint _hand; private int _slot, _shownPart = -1, _made, _xp = 15; private float _beat, _end, _jump; private bool _photo, _rewarded;
        private const float Gap = 1.62f, Speed = 5.2f;
        private float LaneX(int i) => (i - (_g.Lanes - 1) * 0.5f) * Gap;

        protected override void BuildWorld()
        {
            App.Stage.SetSkyTones(Theme.Hex("#4C6FC4"), Theme.Hex("#F0A8A0"), Theme.Hex("#FFD49A"), Theme.Hex("#F3BFA2"), 0.8f, 1f); Ambient("#B9B2DC", "#D3A694", "#6D6A72");
            Lamp("Sun", 24f, 152f, new Color(1f, 0.80f, 0.56f), 1.15f); Lamp("Rim", 40f, -25f, new Color(0.74f, 0.80f, 1f), 0.72f); Haze("#F3C1A4", 0.55f, 30f, 70f); RealSky(152f, 0.8f, 24f, 1.15f); Audio.Music.Hush = true;
        }

        protected override void OnDisable() { Audio.Music.Hush = false; base.OnDisable(); }

        protected override void Restart()
        {
            NewSet("Festival"); _eights = 0; Rnd = new System.Random(DaySeed); _g = new DrumParade(Band, DaySeed); _drums.Clear(); _rings.Clear(); _hit.Clear(); _lamps.Clear(); _friends.Clear(); _slots.Clear(); _slot = _made = 0; _shownPart = -1; _beat = _end = _jump = 0f; _photo = _rewarded = false;
            // sokak: ortası toprak patika, yanları çimen; arkada tepe ve orman
            float H(float x, float z) => 0.03f * Mathf.Sin(x * 1.3f + z * 0.7f) + Mathf.Max(0f, Mathf.Abs(x) - 8f) * 0.17f + Mathf.Max(0f, z - 34f) * 0.10f;
            Land("Street", H, (x, z, y) => { var n = Mathf.PerlinNoise(x * 0.35f + 7f, z * 0.35f); var ince = Nature.On ? (Mathf.PerlinNoise(x * 1.9f, z * 1.9f + 4f) - 0.5f) * 0.9f : 0f; var road = Mathf.InverseLerp(Nature.On ? 3.6f : 3.9f, Nature.On ? 3.0f : 2.7f, Mathf.Abs(x + 0.35f * Mathf.Sin(z * 0.24f)) + (n - 0.5f) * 1.4f + ince); var c = Color.Lerp(Color.Lerp(Grass, GrassDark, n), Earth, road); c.a = Nature.On ? road : road > 0.5f ? 0f : 1f; return c; }, -34f, 34f, -10f, 62f, 0.8f, Nature.On ? 512 : 256).GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Kova", Nature.On ? 1f : 0f);      // gerçek görünümde sokak basılmış kumdur: saydamlık kumun payı, _Kova rengin koyuluğunu kuma geçirir
            var l = new List<Plant>(); for (var i = 0; i < 260; i++) { var s = i % 2 == 0 ? -1f : 1f; var x = s * R(3.9f, 15f); var z = R(-4f, 34f); var k = i % 6 == 0 ? PlantKind.Lupin : i % 6 == 1 ? PlantKind.Daisy : i % 6 == 2 ? PlantKind.Fern : i % 6 == 3 ? PlantKind.Clover : PlantKind.Shrub; l.Add(new Plant { Kind = k, X = x, Z = z, Yaw = R(0f, 360f), Scale = R(0.7f, 1.2f), Tone = R(0f, 1f) }); } Plants(l, H);
            foreach (var kind in new[] { "t_round", "t_pine0", "t_pine1" }) { var f = new List<(Vector3, float, float)>(); for (var i = 0; i < 12; i++) { var s = i % 2 == 0 ? -1f : 1f; var x = s * R(13f, 27f); var z = R(4f, 48f); f.Add((new Vector3(x, H(x, z) - 0.1f, z), R(5f, 8.5f), R(0f, 360f))); } Forest(kind, f); }
            Clouds.Spawn(Set, new Vector3(0f, 22f, 40f), 105f, 11, -6f, 14f, 11f, 63, 12f, 168f);

            for (var i = 0; i < 6; i++) { var s = i % 2 == 0 ? -1f : 1f; var st = FestivalProps.Stall(Set, i % 3); st.localPosition = new Vector3(s * 5.9f, 0f, 6.5f + i * 3.1f); st.localRotation = Quaternion.Euler(0f, s < 0f ? 98f : -98f, 0f); st.localScale = Vector3.one * 1.12f; }
            var arch = FestivalProps.Arch(Set); arch.localPosition = new Vector3(0f, 0f, 29f); arch.localRotation = Quaternion.Euler(0f, 180f, 0f); arch.localScale = Vector3.one * 1.75f; _sun = arch;
            // direkler ve sokağın üstünde sallanan flamalar: yanan fenerler bu iplere asılır
            for (var i = 0; i < 4; i++)
            {
                var z = 3.4f + i * 6.4f; var a = new Vector3(-4.6f, 4.9f, z); var b = new Vector3(4.6f, 4.9f, z + 1.4f); foreach (var p in new[] { a, b }) FestivalProps.Pole(Set, 5f).localPosition = new Vector3(p.x, 0f, p.z); FestivalProps.Garland(Set, a, b, 0.75f, 17);
                for (var q = 0; q < 9; q++) { var k = (q + 0.5f) / 9f; _slots.Add(Vector3.Lerp(a, b, k) + Vector3.down * (0.75f * 4f * k * (1f - k) + 0.42f)); }
            }

            for (var i = 0; i < _g.Lanes; i++)
            {
                var x = LaneX(i); var d = FestivalProps.Drum(Set, i); d.localPosition = new Vector3(x, 0f, 0.12f * Mathf.Abs(i - (_g.Lanes - 1) * 0.5f)); d.localScale = Vector3.one * 1.12f; _drums.Add(d); _hit.Add(0f); var lane = i;
                var r = Craft.Put(Set, "beat_ring" + i, c => c.With(FestivalProps.Lane[lane], Craft.Shine, 1f, 0.75f).Push(Vector3.zero, Quaternion.Euler(90f, 0f, 0f)).Ring(0.62f, 0.028f, 48, 7).Pop(), null, false); r.localPosition = d.localPosition + Vector3.up * (FestivalProps.DrumTop * 1.12f + 0.05f); r.gameObject.SetActive(false); _rings.Add(r);
            }
            _okti = Okti(Set, out _pet); _okti.localPosition = new Vector3(LaneX(0) - 1.75f, 0f, 0.9f); _okti.localRotation = Quaternion.Euler(0f, 148f, 0f); if (_pet != null) RealAssets.Play(_pet, "idle", false);
            var right = LaneX(_g.Lanes - 1); void Who(string n, float h, Vector3 at, float yaw, int lane, bool fly = false) { var t = RealAssets.Env("res_" + n, Set, h); if (t == null) return; t.localPosition = at; { var rig = t.GetComponentInChildren<ResidentRig>(); if (rig != null) { rig.Fly = fly ? 1f : 0f; rig.Mood("sevinc"); } } _friends.Add(new Friend { T = t, At = at, Yaw = yaw, Lane = lane, Fly = fly, Phase = _friends.Count * 1.3f }); }
            Who("kiskac", 1.25f, new Vector3(right + 1.75f, 0f, 1.2f), 205f, 0); Who("mavi", 1.0f, new Vector3(right + 3.9f, 1.75f, 3.4f), 212f, 1, true); Who("tosbi", 1.35f, new Vector3(LaneX(0) - 0.9f, 0f, 3.4f), 165f, 2); Who("pitir", 1.7f, new Vector3(right + 3.4f, 0f, 5.2f), 205f, 1); Who("hisir", 1.6f, new Vector3(LaneX(0) - 3.0f, 0f, 6.4f), 155f, 0);
            Fill(); Draw(0f); PlaceCamera();
        }

        private void Fill() { foreach (var n in _g.Notes) { var t = FestivalProps.Lantern(Set, n.Lane, 0.42f); t.localScale = Vector3.one * 1.18f; t.gameObject.SetActive(false); _lamps.Add(new Lamp3 { N = n, T = t, Phase = R(0f, 6.28f) }); } }

        protected override void BuildHud()
        {
            Say.Say(T("fest.go"), 3.6f); _dots.Clear(); _strip = Ui.Rect(Hud, "Strip", new Vector2(0.5f, 1f), new Vector2(DrumParade.OwnBeats * 2 * 54f + 40f, 74f), new Vector2(0f, -74f)); GoldKit.RimCapsule(_strip, Theme.Hex("#FFF6E2"), Theme.Hex("#F3DDB0"));
            for (var i = 0; i < DrumParade.OwnBeats * 2; i++) { var d = Ui.Rect(_strip, "Dot" + i, new Vector2(0f, 0.5f), new Vector2(40f, 40f), new Vector2(47f + i * 54f, 0f)).gameObject.AddComponent<Image>(); d.sprite = CareFx.Dot; d.raycastTarget = false; _dots.Add(d); }
            _strip.gameObject.SetActive(false); if (Played < 2) _hand = Hand(() => { var n = _g.Next(); var p = Anchor(_drums[n != null ? n.Lane : 0].localPosition + Vector3.up * 1.0f); return (p, p); });
        }

        protected override void Tick(float dt)
        {
            if (Playing && _g.Part != DrumPart.Done)
            {
                _ev.Clear(); if (DebugAuto) { var l = _g.Bot(_ev); if (l >= 0) Struck(l, true); } else foreach (var pos in Downs()) { var l = Lane(pos); if (l >= 0) Struck(l, _g.Tap(l, _ev)); }
                _g.Step(dt, _ev); foreach (var e in _ev) On(e);
                if (_hand != null && (_g.Lit >= 3 || _g.Part != DrumPart.First)) { Destroy(_hand.gameObject); _hand = null; }
            }
            else if (Playing) Finale(dt);
            Draw(dt); PlaceCamera();
        }

        // iki elle hızlı vuruş: bu karede inen bütün parmaklar
        private readonly List<Vector2> _downs = new List<Vector2>();
        private List<Vector2> Downs()
        {
            _downs.Clear(); if (Input.touchCount > 0) { for (var i = 0; i < Input.touchCount; i++) { var t = Input.GetTouch(i); if (t.phase == TouchPhase.Began && !OverUi(t.fingerId)) _downs.Add(t.position); } }
            else if (Input.GetMouseButtonDown(0) && !OverUi(-1)) _downs.Add(Input.mousePosition); return _downs;
        }

        /// <summary>Dokunulan davul: ekranda en yakın davulun sütunu (küçük parmak ıskalamasın diye geniş).</summary>
        private int Lane(Vector2 pos)
        {
            var best = -1; var near = float.MaxValue; for (var i = 0; i < _drums.Count; i++) { var p = Cam.WorldToScreenPoint(_drums[i].position + Vector3.up * 0.9f); var d = Mathf.Abs(p.x - pos.x); if (d < near) { near = d; best = i; } }
            var w = Mathf.Abs(Cam.WorldToScreenPoint(_drums[1].position).x - Cam.WorldToScreenPoint(_drums[0].position).x); return near < w * 0.75f && pos.y < Screen.height * 0.72f ? best : -1;
        }

        private void Struck(int lane, bool good)
        {
            _hit[lane] = 1f; Audio.Sfx.Drum(lane, good ? 1f : 0.55f); if (good && _g.Part != DrumPart.Done) Audio.Sfx.Note(_g.LastTone, false); _jump = Mathf.Max(_jump, good ? 1f : 0.4f);
            if (_g.Part == DrumPart.Own) { Burst(lane, 4); Strip(); }
        }

        private void Burst(int lane, int n) { var at = Root3.position + _drums[lane].localPosition + Vector3.up * 1.15f; for (var i = 0; i < n; i++) Puff.Pop(at + new Vector3(R(-0.45f, 0.45f), R(0f, 0.35f), R(-0.3f, 0.3f)), R(0.08f, 0.17f), Color.Lerp(Theme.Hex(FestivalProps.Lane[lane]), Color.white, R(0.15f, 0.6f))); }

        private void On(DrumEvent e)
        {
            switch (e)
            {
                case DrumEvent.Beat: _beat = 1f; if (_g.Part != DrumPart.Done) Audio.Sfx.Drum(4); break;
                case DrumEvent.Hit:
                    foreach (var p in _lamps) if (p.N.State == DrumNoteState.Hit && p.To == default) { p.From = p.T.localPosition; p.To = _slots[_slot++ % _slots.Count]; p.K = 0f; Burst(p.N.Lane, 7); foreach (var f in _friends) if (f.Lane == p.N.Lane) f.Hop = 1f; }
                    if (_g.Lit / 8 > _eights) { _eights = _g.Lit / 8; Audio.Haptics.Medium(); Bring(); } break;      // iki parmak aynı karede vurunca 8. nota atlanmasın
                case DrumEvent.Float: foreach (var p in _lamps) if (p.N.State == DrumNoteState.Floated && !p.Up && p.To == default) { p.Up = true; p.From = p.T.localPosition; p.K = 0f; } break;
                case DrumEvent.PartDone: Bring(); Bring(); if (_g.Part == DrumPart.Second) { Say.Say(T("fest.second"), 2.6f); Fill(); } if (_pet != null) RealAssets.Play(_pet, "happy"); Audio.Sfx.Play(Audio.SfxKind.Success); break;
                case DrumEvent.YourRhythm: Say.Say(T("fest.own"), 3.6f); _strip.gameObject.SetActive(true); Strip(); break;
                case DrumEvent.Echo: Say.Say(T("fest.echo"), 3.2f); while (_made < _friends.Count) Bring(); if (_pet != null) RealAssets.Play(_pet, "dance"); break;
                case DrumEvent.Own: { var n = _g.Echoes.Dequeue(); _hit[n.Lane] = 1f; Audio.Sfx.Drum(n.Lane, 0.9f); Audio.Sfx.Note(n.Tone, false); Burst(n.Lane, 3); foreach (var f in _friends) if (f.Lane == n.Lane || Random.value < 0.4f) f.Hop = 1f; break; }
                case DrumEvent.Done: Reward(); Say.Say(T("fest.finale"), 2.8f); Audio.Sfx.Play(Audio.SfxKind.Success); Audio.Haptics.Medium(); break;
            }
        }

        /// <summary>Ödül son bölüm bittiği AN: gösteriyi beklemeden çıkan da alır. Günün festival ödülü günde bir kez.</summary>
        private void Reward()
        {
            if (_rewarded) return; _rewarded = true; App.SaveTogether(() => { App.RecordActivity("festival_lit"); _xp = 15 + (IslandEvents.ClaimFestival(App.State.Events, XpSystem.DayNumber(App.LocalNow)) ? IslandEvents.FestivalXp : 0); Earn(-1, _xp); });   // günün ilki 40, sonrakiler 15
        }

        private int _eights; private float[] _near = new float[0];
        private void Bring() { if (_made < _friends.Count) { _friends[_made].In = Mathf.Max(0.01f, _friends[_made].In); _made++; } }

        /// <summary>Kendi ritmi: 16 yarım vuruşluk şerit; vurulan yer davulun renginde dolar, o anki yer büyür (çocuğun ilk notası).</summary>
        private void Strip()
        {
            for (var i = 0; i < _dots.Count; i++) { var lane = -1; foreach (var m in _g.Mine) if (Mathf.RoundToInt(m.Beat * 2f) == i) lane = m.Lane; var now = _g.Beat >= 0f && (int)(_g.Beat * 2f) == i; _dots[i].color = lane >= 0 ? Theme.Hex(FestivalProps.Lane[lane]) : i % 2 == 0 ? new Color(0.45f, 0.33f, 0.22f, 0.42f) : new Color(0.45f, 0.33f, 0.22f, 0.20f); _dots[i].rectTransform.localScale = Vector3.one * (now ? 1.45f : lane >= 0 ? 1.12f : i % 2 == 0 ? 0.7f : 0.5f); }
        }

        private void Finale(float dt)
        {
            var was = _end; _end += dt; if (was < 0.5f && _end >= 0.5f) { _strip.gameObject.SetActive(false); Confetti.Burst(App.Overlay.transform, 70, 3f); if (_pet != null) RealAssets.Play(_pet, "happy", false); }
            if (_end < 4.5f && Random.value < dt * 7f) { var t = FestivalProps.Lantern(Set, Rnd.Next(4), 0.5f); t.localPosition = new Vector3(R(-7f, 7f), R(0.6f, 2f), R(4f, 20f)); _lamps.Add(new Lamp3 { N = new DrumNote { State = DrumNoteState.Floated }, T = t, Up = true, From = t.localPosition, Phase = R(0f, 6f) }); }
            if (!_photo && _end > 2.2f) { _photo = true; Photo(); }
            if (_end > 4.6f) Results(T("fest.done"), -1, new (string, string)[0], _xp, T("whale.fact_title"), T("fest.fact." + (1 + Played % 4)), "decor_lanterns");
        }

        private void Draw(float dt)
        {
            var t = Time.time; _beat = Mathf.MoveTowards(_beat, 0f, dt * 3.2f); _jump = Mathf.MoveTowards(_jump, 0f, dt * 3.4f); var pulse = _beat * _beat; if ((_g.Part == DrumPart.Own || _g.Part == DrumPart.Echo) && _strip != null && _strip.gameObject.activeSelf) Strip();
            for (var i = 0; i < _drums.Count; i++) { _hit[i] = Mathf.MoveTowards(_hit[i], 0f, dt * 4.5f); var k = _hit[i]; _drums[i].localScale = new Vector3(1.12f * (1f + 0.07f * k), 1.12f * (1f - 0.13f * Mathf.Sin(k * Mathf.PI)), 1.12f * (1f + 0.07f * k)); }
            if (_near.Length != _drums.Count) _near = new float[_drums.Count];
            var near = _near; for (var i = 0; i < near.Length; i++) near[i] = 99f;
            for (var i = _lamps.Count - 1; i >= 0; i--)
            {
                var p = _lamps[i]; if (p.Up)          // kaçan fener gökyüzüne süzülür
                {
                    p.K += dt; p.T.gameObject.SetActive(true); p.T.localPosition = p.From + new Vector3(Mathf.Sin(p.K * 0.9f + p.Phase) * 0.5f, p.K * 1.5f + p.K * p.K * 0.12f, p.K * 0.7f); p.T.localRotation = Quaternion.Euler(0f, p.K * 25f, Mathf.Sin(p.K * 1.4f) * 6f); if (p.K > 9f) { Destroy(p.T.gameObject); _lamps.RemoveAt(i); } continue;
                }
                if (p.To != default)                  // yakalanan fener yukarıdaki ipe asılır
                {
                    p.K = Mathf.MoveTowards(p.K, 1f, dt * 1.35f); var e = 1f - Mathf.Pow(1f - p.K, 3f); p.T.localPosition = Vector3.Lerp(p.From, p.To, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 1.3f); p.T.localScale = Vector3.one * (Mathf.Lerp(1.5f, 1.15f, e) + 0.07f * pulse * p.K); p.T.localRotation = Quaternion.Euler(0f, 360f * e, Mathf.Sin(t * 1.4f + p.Phase) * 6f * p.K); continue;
                }
                var b = p.N.Beat - _g.Beat; var show = b < 5.2f && (_g.Part == DrumPart.First || _g.Part == DrumPart.Second); if (p.T.gameObject.activeSelf != show) p.T.gameObject.SetActive(show); if (!show) continue; near[p.N.Lane] = Mathf.Min(near[p.N.Lane], b < -0.35f ? 99f : b);
                var z = Mathf.Max(b, -0.2f) * Speed; p.T.localPosition = _drums[p.N.Lane].localPosition + new Vector3(0.08f * Mathf.Sin(t * 1.7f + p.Phase) * Mathf.Clamp01(b), 1.42f + 0.30f * Mathf.Clamp01(b) + 0.10f * Mathf.Sin(t * 2.2f + p.Phase) * Mathf.Clamp01(b), z); p.T.localScale = Vector3.one * (1.18f * Mathf.Clamp01((5.2f - b) * 2.5f)); p.T.localRotation = Quaternion.Euler(0f, t * 20f + p.Phase * 57f, Mathf.Sin(t * 1.9f + p.Phase) * 5f);
            }
            for (var i = 0; i < _rings.Count; i++) { var on = near[i] < 1.6f && Playing; if (_rings[i].gameObject.activeSelf != on) _rings[i].gameObject.SetActive(on); if (on) { var k = Mathf.Clamp01(near[i] / 1.6f); _rings[i].localScale = new Vector3(1f + 1.05f * k, 1f, 1f + 1.05f * k); } }

            var part = _g.Part == DrumPart.Echo || _g.Part == DrumPart.Done; if (_okti != null) { var o = _okti.localPosition; o.y = 0.28f * Mathf.Sin(_jump * Mathf.PI) + (part ? 0.10f * pulse : 0.03f * pulse); _okti.localPosition = o; _okti.localRotation = Quaternion.Euler(0f, 148f + 10f * Mathf.Sin(_g.Beat * Mathf.PI * 0.5f), 4f * Mathf.Sin(_g.Beat * Mathf.PI)); }
            foreach (var f in _friends)
            {
                if (f.In <= 0f) { if (f.T.gameObject.activeSelf) f.T.gameObject.SetActive(false); continue; } if (!f.T.gameObject.activeSelf) f.T.gameObject.SetActive(true); f.In = Mathf.MoveTowards(f.In, 1f, dt * 1.1f); f.Hop = Mathf.MoveTowards(f.Hop, 0f, dt * 2.8f); var e = 1f - Mathf.Pow(1f - f.In, 3f); var side = Mathf.Sign(f.At.x) * (1f - e) * 5f; var hop = Mathf.Sin(f.Hop * Mathf.PI) * 0.42f + Mathf.Abs(Mathf.Sin(f.In * Mathf.PI * 3f)) * 0.3f * (1f - f.In);
                f.T.localPosition = f.At + new Vector3(side + (part ? 0.14f * Mathf.Sin(_g.Beat * Mathf.PI + f.Phase) : 0f), hop + 0.07f * pulse + (f.Fly ? 0.12f * Mathf.Sin(t * 2.3f) : 0f), 0f); var sq = 1f + 0.05f * pulse; f.T.localRotation = Quaternion.Euler(0f, f.Yaw + (part ? 22f * Mathf.Sin(_g.Beat * Mathf.PI * 0.5f + f.Phase) : 6f * Mathf.Sin(t * 0.8f + f.Phase)), 6f * Mathf.Sin(_g.Beat * Mathf.PI + f.Phase) * (part ? 1f : 0.5f));
            }
        }

        private void PlaceCamera()
        {
            var wide = Mathf.InverseLerp(1.9f, 1.33f, Aspect); var e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_end - 0.2f) / 2.4f)); var t = Time.time; var eye = Vector3.Lerp(new Vector3(0.25f + Mathf.Sin(t * 0.2f) * 0.12f, 3.45f, -5.3f - wide * 2.3f), new Vector3(-0.6f, 2.35f, -6.6f - wide * 2.6f), e); var to = Vector3.Lerp(new Vector3(0f, 1.55f, 3.2f), new Vector3(0f, 2.6f, 4f), e);
            Cam.transform.SetPositionAndRotation(Root3.position + eye, Quaternion.LookRotation(to - eye)); Cam.fieldOfView = 47f;
        }

        public override string Debug(string arg)
        {
            if (arg == "finish") { for (var i = 0; i < 9000 && _g.Part != DrumPart.Done; i++) { _ev.Clear(); _g.Bot(_ev); _g.Step(0.05f, _ev); } while (_made < _friends.Count) Bring(); if (Playing) On(DrumEvent.Done); return "bitti"; }
            if (arg == "own") { for (var i = 0; i < 9000 && _g.Part != DrumPart.Own; i++) { _ev.Clear(); var l = _g.Bot(_ev); _g.Step(0.05f, _ev); foreach (var x in _ev) if (x != DrumEvent.Beat) On(x); } return "kendi ritmi"; }
            if (arg == "state") return _g.Part + " vuruş " + _g.Beat.ToString("0.0") + " yanan " + _g.Lit; return base.Debug(arg);
        }
    }
}
