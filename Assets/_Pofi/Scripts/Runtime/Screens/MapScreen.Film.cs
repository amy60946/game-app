using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Story;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Ana hikâyenin film gibi oynanışı (23 Aralık 2026, kullanıcı: "Bu format uygun … 2. ile ilerleriz" = bütün ana sahneler): konuşanlar
    /// adada durur ve oynar, kamera cümleye göre plan değiştirir, anlatılan olay gerçekten olur; yazı alt banttadır.
    /// Sahneleniş veridedir (Resources/Data/film.txt, dili docs/HIKAYE.md "Film"); burası onu sahneye koyar. Planlar oyuncuların boyundan
    /// ve ekranın oranından hesaplanır: model değişince ya da iPad'de sahneler bozulmaz. Yer bulunamazsa sahne eski görünümle oynar.
    /// </summary>
    public sealed partial class MapScreen
    {
        private float _cineFov = 48f;
        private bool _cineCut;
        private float _shake;

        private sealed class CamMove { public string Kind; public float Amount, Seconds, T, Done; public FilmActor Who; public Vector3 At; }

        private sealed class FilmSet
        {
            public FilmScript Script;
            public StoryScene Scene;
            public Vector2 O, Dir, Side;         // başlangıç noktası, sahne ekseni, kamera yönü
            public Vector2 Start; public float StartYaw; public int Shut;      // Shut: önü kapalı kalan oyuncu sayısı (0 olmalı)
            public readonly Dictionary<string, FilmActor> Cast = new Dictionary<string, FilmActor>();
            public FilmActor Okti;
            public Transform Root;
            public FilmFx Fx;
            public FogBank Fog; public float FogLift, FogSpeed;
            public readonly List<GameObject> Hidden = new List<GameObject>();
            public readonly List<CamMove> Moves = new List<CamMove>();
            public readonly List<(Light L, Color C, float I)> Lights = new List<(Light, Color, float)>();
            public Color AmbSky, AmbEq, AmbGround;
            public float Dusk, DuskTo, DuskSpeed = 1f;
            public int CutFrame = -1;
            public bool Tight;                   // yakın plan: zıplama küçük kalır, baş kadrajdan çıkmaz
            public Vector2 Sea, SeaDir;          // en yakın açık deniz kıyısı (cam sea)
            public readonly List<Kept> Keep = new List<Kept>();      // başı (ve ayağı ya da çenesi) plan boyunca kadrajda kalacaklar
            public readonly Dictionary<string, float> Swell = new Dictionary<string, float>();      // bu planda kabaracak oyuncu (Pus): yakın plan en iri hâline göre kurulur, ağzı altyazıya girmez
            public readonly Dictionary<string, Vector2> Ahead = new Dictionary<string, Vector2>();      // bu planda sıçrayacak oyuncular: kadraj baştan yer bırakır
            public float Band = Logic.Story.FilmFrame.Bottom;      // altyazının üst kenarı, yumuşak geçişli
            public bool Wide;                    // baş sığsın diye görüş açıldı: kamera daha fazla yaklaşmaz
        }

        private sealed class Kept { public FilmActor A; public bool Feet; public float Face = -1f, Rise; }

        private FilmSet _set;
        private Coroutine _filmLine;
        private bool _filmHold;
        private static FilmBook _filmBook;

        /// <summary>Sahneleniş metni (bir kez okunur; <c>PofiDebug story filmtext</c> bellekte değiştirir).</summary>
        private static FilmBook Film { get { if (_filmBook == null) { var t = Resources.Load<TextAsset>("Data/film"); _filmBook = FilmBook.Parse(t != null ? t.text : ""); } return _filmBook; } }

        public static string DebugFilmText(string text, StoryBook story)
        {
            var b = FilmBook.Parse(text.Replace("\\n", "\n")); var bad = b.Validate(story);
            foreach (var s in b.Scenes) Film.Scenes[s.Key] = s.Value;
            return bad.Count == 0 ? "tamam: " + string.Join(", ", b.Scenes.Keys) : string.Join(" | ", bad);
        }

        public bool DebugFilm(string id)
        {
            var scene = App.Data.Story?.Scene(id); var script = Film.For(id);
            if (scene == null || script == null || _cine || StoryPlayer.Playing || _world?.Walker == null) return false;
            StartCoroutine(SafeFilm(scene, script, ok => { if (!ok) Debug.Log("[story] film kurulamadı: " + id); }));
            return true;
        }

        /// <summary>Sahneyi baştan sona oynatır; yer ya da model yoksa ada olduğu gibi kalır ve <paramref name="ok"/> false alır.</summary>
        private IEnumerator FilmRun(StoryScene scene, FilmScript script, System.Action<bool> ok)
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null || _overview || w.Hop.Air || _set != null) { ok(false); yield break; }
            _cine = true;   // buradan sonra dokunma ve ada akışı durur
            _cinePos = _camPos; _cineLook = _camLook; _cineFov = App.Stage.Camera.fieldOfView;
            w.Steer(Vector2.zero); w.Stop();
            FilmSet set = null; yield return Guarded.Run(FindSet(script, w, w.Position, x => set = x), Debug.LogException);
            if (set == null || _world == null || _world.Walker != w) { _cine = false; _cineFov = 48f; ok(false); yield break; }
            set.Scene = scene;
            var veil = FilmVeil.Create(App.Overlay.transform);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.28f) { veil.Set(t); yield return null; }
            veil.Set(1f);
            if (_world == null || _world.Walker != w) { _cine = false; _cineFov = 48f; veil.Clear(0.3f); ok(false); yield break; }
            _set = set;
            var dressed = false;
            try { dressed = Dress(set, w); } catch (System.Exception e) { Debug.LogException(e); }   // kurulamazsa ada kilitlenmez, sahne konuşma kutusuyla oynar
            if (!dressed) { Strike(set); veil.Clear(0.3f); ok(false); yield break; }
            var done = false; _filmHold = false;
            StoryPlayer.LineStarted = i => { if (_filmLine != null) StopCoroutine(_filmLine); _filmHold = true; _filmLine = StartCoroutine(Guarded.Run(FilmLine(i), e => { Debug.LogException(e); _filmHold = false; })); };
            StoryPlayer.Hold = () => _filmHold;
            StoryPlayer.Play(App.Overlay.transform, Th, App.Data.Story, scene, StoryPlayer.Mode.Film, Th.Band, App.State.PetName, App.State.PetId, T("story.go"), T("story.skip"), () => { done = true; if (_filmLine != null) { StopCoroutine(_filmLine); _filmLine = null; } _filmHold = false; });
            veil.transform.SetAsLastSibling();
            yield return null; yield return null;
            veil.Clear(0.45f);
            while (!done) yield return null;
            veil = FilmVeil.Create(App.Overlay.transform);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f) { veil.Set(t); yield return null; }
            veil.Set(1f);
            Strike(set); Debug.Log("[story] film bitti " + scene.Id);
            yield return null;
            veil.Clear(0.4f);
            ok(true);
        }

        /// <summary>Sahneyi kaldırır: oyuncular, ışık, gök, Okti'nin yeri. Ekran kapanırken de çağrılır (OnDisable).</summary>
        private void Strike(FilmSet s)
        {
            StoryPlayer.LineStarted = null; StoryPlayer.Hold = null;
            if (_filmLine != null) { StopCoroutine(_filmLine); _filmLine = null; }
            _filmHold = false;
            Shader.SetGlobalVector("_PofiStage", Vector4.zero);
            if (s == null) return;
            if (s.Dusk > 0f || s.DuskTo > 0f) { ApplyDusk(s, 0f); App.Stage.SetSky(Th.Sky); }
            if (s.Okti != null) s.Okti.Release();
            if (s.Root != null) Destroy(s.Root.gameObject);
            foreach (var g in s.Hidden) if (g != null) g.SetActive(true);
            var w = _world != null ? _world.Walker : null;
            if (w != null) { w.EndPerform(); w.Teleport(s.Start.x, s.Start.y, s.StartYaw); }
            if (_set == s) _set = null;
            World.CameraClear.Focus = null; World.CameraClear.Faces.Clear(); _cine = false; _cineFov = 48f; _shake = 0f; _cineCut = true; World.CameraClear.Cuts = 3;
        }

        // ------------------------------------------------------------------ yer

        private static string RegionOf(string id) => id == "board" ? "region_task_board" : id == "cove" ? "region_swim_cove" : id == "grove" ? "region_coconut_grove" : "region_" + id;

        private Vector2 PlaceOf(string id, Vector2 here, out float reach)
        {
            reach = 0f;
            var r = _terrain.Regions.FirstOrDefault(x => x.Id == RegionOf(id));
            if (r != null) { reach = r.Size * 0.5f; return new Vector2(r.X, r.Z); }
            if (id == "hut") { reach = 3f; return new Vector2(_sitePos.x, _sitePos.z); }
            if (id == "camp" && _terrain.Baked != null && _terrain.Baked.Layout.Spots.TryGetValue("camp", out var c) && c.Length >= 2) { reach = 2f; return new Vector2(c[0], c[1]); }
            return here;
        }

        /// <summary>Oyuncuların ve kameranın sığdığı, arkasında istenen yerin göründüğü en açık köşe.</summary>
        private IEnumerator FindSet(FilmScript f, PetWalker w, Vector2 here, System.Action<FilmSet> found)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var anchor = PlaceOf(f.Place, here, out var reach);
            var back = f.Back == "sea" || f.Back == "" ? anchor : PlaceOf(f.Back, here, out _);
            var toward = f.Back != "sea" && (f.Back != "" || f.Place != "here");
            var door = Vector2.zero; if (f.Place == "board" || f.Place == "cave" || f.Place == "shop" || f.Place == "lighthouse" || f.Place == "festival") { var d0 = DoorOf(RegionOf(f.Place)); if (d0.HasValue && (d0.Value - anchor).sqrMagnitude > 0.2f) door = (d0.Value - anchor).normalized; }   // yapının yüzü görünsün
            var spots = new List<Vector2>(); if (f.Place == "here") spots.Add(here);
            for (var r = f.Place == "here" ? 2f : reach + 2.5f; r <= reach + 14f; r += 2.3f) for (var a = 0; a < 16; a++) { var q = a * Mathf.PI / 8f; var p = anchor + new Vector2(Mathf.Cos(q), Mathf.Sin(q)) * r; if (w.CanStand(p.x, p.y)) spots.Add(p); }
            (Vector2 O, Vector2 D, Vector2 S)? best = null; var bestScore = -90f; var hidden = 0; var posts = Posts(anchor, reach + 20f); var rocks = Rocks(anchor, reach + 24f);
            foreach (var o in spots)
            {
                if (clock.ElapsedMilliseconds >= 4) { yield return null; if (_world == null || w == null) { found(null); yield break; } clock.Restart(); }   // arama karelere bölünür, ada takılmaz
                for (var k = 0; k < 24; k++)
                {
                    var a = k * Mathf.PI / 12f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    for (var sg = -1f; sg < 2f; sg += 2f)
                    {
                        var s = new Vector2(-d.y, d.x) * sg; var score = -0.35f * (Vector2.Distance(o, anchor) - reach); if (door != Vector2.zero) score += 7f * Vector2.Dot((o - anchor).normalized, door);
                        if (toward) { var see = back - o; if (see.sqrMagnitude > 4f) score += 9f * Vector2.Dot(-s, see.normalized); }
                        if (score < bestScore - 9f) continue;
                        var h0 = _terrain.Height(o.x, o.y); var lo = 0f; var hi = 0f;
                        var p0 = o + d * f.OktiAlong + s * f.OktiSide; if (!w.CanStand(p0.x, p0.y) || !Dry(p0)) continue;
                        foreach (var c in f.Cast)
                        {
                            if (c.Hidden && c.Kind != null || c.Far) continue; var p = o + d * c.Along + s * c.Side; lo = Mathf.Min(lo, c.Along); hi = Mathf.Max(hi, c.Along);
                            if (!w.CanStand(p.x, p.y) || !Dry(p)) score -= c.Up > 0.5f ? 1f : 6f;
                            score -= Mathf.Abs(_terrain.Height(p.x, p.y) - h0) * 4f;
                        }
                        var mid = o + d * (lo + hi) * 0.5f;
                        for (var z = 1.5f; z <= 7.5f; z += 1.5f) { var q = mid + s * z; var rise = _terrain.Height(q.x, q.y) - h0; score -= rise > 0.7f ? 3f : 0f; score += w.CanStand(q.x, q.y) ? 0.6f : 0f; }
                        foreach (var q in posts) { var r = q - mid; var z = Vector2.Dot(r, s); var x = Vector2.Dot(r, d); if (z > -0.4f && z < 8f && Mathf.Abs(x) < (hi - lo) * 0.5f + 0.9f) score -= 7f; }
                        if (score <= bestScore) continue;
                        if (f.Back == "sea") for (var z = 8f; z <= 32f; z += 4f) { var q = mid - s * z; score += _terrain.Height(q.x, q.y) < -0.05f ? 1.6f : -1f; }
                        else if (!toward) for (var z = 2f; z <= 8f; z += 2f) { var q = mid - s * z; score += w.CanStand(q.x, q.y) ? 0.5f : 0f; }
                        if (score <= bestScore) continue;
                        var eye = mid + s * 6.5f; if (Physics.Linecast(_world.World(mid.x, mid.y) + Vector3.up * 1.2f, _world.World(eye.x, eye.y) + Vector3.up * 2f)) score -= 7f;
                        if (score <= bestScore) continue;
                        // kameradan her oyuncuya (Okti dahil) bakış: arada ağaç, yapı ya da kaya varsa o köşe ancak başka yer yoksa seçilir
                        // (26 Aralık 2026: deniz manzarasının puanı kayayı bastırıyordu, "koyun" sahnesinde oyuncular kayanın arkasında kaldı)
                        var shut = SeenFrom(eye, p0, rocks) ? 0 : 1; foreach (var c in f.Cast) if (c.Kind == null && !SeenFrom(eye, o + d * c.Along + s * c.Side, rocks)) shut++;
                        score -= shut * 14f; if (score <= bestScore) continue;
                        hidden = shut;
                        bestScore = score; best = (o, d, s);
                    }
                }
            }
            if (best == null) { found(null); yield break; }
            found(new FilmSet { Script = f, O = best.Value.O, Dir = best.Value.D, Side = best.Value.S, Start = here, StartYaw = w.Heading, Shut = hidden });
        }

        /// <summary>Yakındaki ince uzun şeyler (direk, fener direği, tabela): yürünür yerde durabilirler ama yüzün önüne gelmemeli.</summary>
        private List<Vector2> Posts(Vector2 at, float r, float low = 1f)
        {
            var list = new List<Vector2>();
            foreach (var m in _world.GetComponentsInChildren<MeshRenderer>())
            {
                var b = m.bounds; if (b.size.y < low || b.size.y > 9f || b.size.x > 1.2f || b.size.z > 1.2f) continue;
                var p = _world.transform.InverseTransformPoint(b.center); var q = new Vector2(p.x, p.z); if ((q - at).sqrMagnitude < r * r && m.GetComponentInParent<PetWalker>() == null && m.GetComponentInParent<Resident3D>() == null) list.Add(q);
            }
            return list;
        }

        /// <summary>Yakındaki kayalar ve dev kütükler: gövdeleri engel haritasındakinden geniştir, kameranın önünü asıl onlar kapatır.</summary>
        private List<Rect> Rocks(Vector2 at, float r)
        {
            var list = new List<Rect>(); var mat = NatureMeshes.Mat;
            foreach (var m in _world.GetComponentsInChildren<MeshRenderer>())
            {
                if (m.sharedMaterial != mat) continue; var b = m.bounds; if (b.size.y < 0.9f || b.size.x > 11f || b.size.z > 11f || b.size.x < 0.7f || b.size.z < 0.7f) continue;
                var p = _world.transform.InverseTransformPoint(b.center); if ((new Vector2(p.x, p.z) - at).sqrMagnitude > r * r || p.y + b.extents.y - _terrain.Height(p.x, p.z) < 0.9f) continue;
                var e = new Vector2(b.extents.x, b.extents.z) * 0.86f; list.Add(new Rect(p.x - e.x, p.z - e.y, e.x * 2f, e.y * 2f));
            }
            return list;
        }

        /// <summary>Kameranın yerinden oyuncu görünüyor mu (arada ağaç, yapı, kaya yok).</summary>
        private bool SeenFrom(Vector2 eye, Vector2 p, List<Rect> rocks)
        {
            var line = p - eye; var len = line.magnitude;
            for (var t = 0f; t < len - 0.6f; t += 0.45f)
            {
                var q = eye + line * (t / len); if (t >= 1f && t < len - 1.1f && Dry(q) && !_terrain.Walkable(q.x, q.y)) return false;
                foreach (var k in rocks) if (k.Contains(q)) return false;
            }
            return true;
        }

        /// <summary>Deneme: sahnelerin köşesini adanın her yanından arar, oyuncunun önü kapalı kalan yerleri yazar ("story sets").</summary>
        public void DebugFilmSets(IEnumerable<string> ids) => StartCoroutine(FilmSets(ids.ToList()));

        private IEnumerator FilmSets(List<string> ids)
        {
            var w = _world.Walker; var from = new List<Vector2>(); for (var x = -96f; x <= 96f; x += 12f) for (var z = -72f; z <= 72f; z += 12f) if (w.CanStand(x, z) && Dry(new Vector2(x, z))) from.Add(new Vector2(x, z));
            var bad = 0; var all = 0;
            foreach (var id in ids)
            {
                var f = Film.For(id); if (f == null) continue; var no = new List<string>(); var n = 0;
                foreach (var h in f.Place == "here" ? from : new List<Vector2> { w.Position }) { FilmSet set = null; yield return FindSet(f, w, h, x => set = x); n++; if (set == null || set.Shut > 0) no.Add($"{h.x:0},{h.y:0}:{(set == null ? "yer yok" : set.Shut.ToString())}"); }
                all += n; bad += no.Count; Debug.Log($"[story] köşe {id} {n - no.Count}/{n} " + string.Join(" ", no.Take(12)));
            }
            Debug.Log($"[story] köşeler bitti {all - bad}/{all}");
        }

        /// <summary>Ayak kuruda mı: Okti yüzebildiği için sığ su da "durulur" sayılır, sahnede kimse suya batmasın.</summary>
        private bool Dry(Vector2 p) => _terrain.Height(p.x, p.y) > Logic.Island.IslandTerrain.SeaLevel + 0.06f;

        /// <summary>Sahneye en yakın, önü açık deniz kıyısı.</summary>
        private bool Shore(FilmSet s)
        {
            if (s.SeaDir != Vector2.zero) return true;
            for (var r = 4f; r < 60f; r += 1.5f)
                for (var k = 0; k < 32; k++)
                {
                    var a = k * Mathf.PI / 16f; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var p = s.O + d * r; if (_terrain.Height(p.x, p.y) > -0.05f) continue;
                    var open = true; for (var z = 3f; z < 44f && open; z += 3f) { var q = p + d * z; open = _terrain.Height(q.x, q.y) < -0.05f; }
                    if (open) { s.Sea = p; s.SeaDir = d; return true; }
                }
            return false;
        }

        private Vector2 Flat(float along, float side) => _set.O + _set.Dir * along + _set.Side * side;
        private float Floor(float x, float z) => Mathf.Max(_terrain.Height(x, z), Logic.Island.IslandTerrain.SeaLevel);
        private Vector3 Spot(float along, float side, float up = 0f) { var p = Flat(along, side); return new Vector3(p.x, Floor(p.x, p.y) + up, p.y); }
        private static float YawOf(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        /// <summary>Oyuncular ve eşyalar yerlerine konur; adadaki asıl adalılar sahne boyunca görünmez.</summary>
        private bool Dress(FilmSet s, PetWalker w)
        {
            s.Root = new GameObject("Film").transform; s.Root.SetParent(_world.transform, false);
            s.Fx = s.Root.gameObject.AddComponent<FilmFx>(); s.Fx.Ground = Floor;
            var dirYaw = YawOf(s.Dir);
            foreach (var c in s.Script.Cast)
            {
                var h = c.Kind == null ? FilmProps.ResidentHeight(c.Id) : FilmProps.Height(c.Kind);
                var m = c.Kind == null ? FilmProps.Resident(c.Id, s.Root, h) : FilmProps.Build(c.Kind, s.Root);
                if (m == null && c.Kind != "mark" && c.Kind != "tower") return false;
                var a = FilmActor.Create(s.Root, c.Id, m, Spot(c.Along, c.Side), h, c.Kind == null ? Cheat(dirYaw + (c.Along > s.Script.OktiAlong ? 180f : 0f), 0.28f) : YawOf(s.Side), Floor);
                a.Yaw = c.Kind == null ? LookYaw(s, a, c.Along > s.Script.OktiAlong ? "180" : "0") : a.Yaw; a.Prop = c.Kind != null; a.Float = c.Up; a.Snap(1f); if (c.Hidden) a.Hide(true);
                if (c.Kind == "tower") Tower(a); if (c.Kind == "plank") a.LieDown(0.75f);
                s.Cast[c.Id] = a;
            }
            var ok = Spot(s.Script.OktiAlong, s.Script.OktiSide); var h0 = PetModels.RealHeight * w.transform.lossyScale.y;
            s.Okti = FilmActor.Okti(s.Root, w, ok, h0, Cheat(dirYaw, 0.28f), (x, z) => _terrain.Height(x, z)); s.Cast["okti"] = s.Okti; if (s.Script.OktiHidden) s.Okti.Hide(true);
            var o3 = _world.transform.TransformPoint(Spot(1.5f, 0f)); Shader.SetGlobalVector("_PofiStage", new Vector4(o3.x, o3.y, o3.z, 10f)); Shader.SetGlobalVector("_PofiStageDir", new Vector4(s.Side.x, s.Side.y, 0f, 0f));
            foreach (var r in new[] { _pus, _kiskac, _mavi, _tosbi, _pitir, _hisir })
                if (r != null && r.gameObject.activeSelf) { r.gameObject.SetActive(false); s.Hidden.Add(r.gameObject); }
            // adanın kendi canlıları (martı, kelebek, yengeç) filmde oyuncuların önünden geçmesin
            foreach (var m in _world.GetComponentsInChildren<MonoBehaviour>())
                if ((m is Delights || m is Butterflies || m is CrabCaravan || m is Tortoises || m is CrabFlee || m is SparkleFloat || m is BouncePad) && m.gameObject.activeSelf) { m.gameObject.SetActive(false); s.Hidden.Add(m.gameObject); }
            foreach (var l in App.Stage.GetComponentsInChildren<Light>()) s.Lights.Add((l, l.color, l.intensity));
            s.AmbSky = RenderSettings.ambientSkyColor; s.AmbEq = RenderSettings.ambientEquatorColor; s.AmbGround = RenderSettings.ambientGroundColor;
            FilmShot(new FilmStep { Verb = "cam", Args = new[] { "wide" } });
            return true;
        }

        /// <summary>Deniz fenerinin ışık odası (adadaki gerçek yapıdan ölçülür).</summary>
        private void Tower(FilmActor a)
        {
            if (!_world.Regions.TryGetValue("region_lighthouse", out var t) || t == null) return;
            var top = t.position.y + 6f; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) top = Mathf.Max(top, r.bounds.max.y);
            var p = _world.transform.InverseTransformPoint(new Vector3(t.position.x, Mathf.Lerp(t.position.y, top, 0.84f), t.position.z)); a.Place(p); a.Float = 0f; a.Height = 0.4f; a.Snap(1f);
        }

        /// <summary>Tiyatro kuralı: karşısındakine bakan oyuncu biraz da seyirciye döner, yüzü görünür kalır.</summary>
        private float Cheat(float yaw, float k) => Mathf.LerpAngle(yaw, YawOf(_set.Side), k);

        // ------------------------------------------------------------------ cümle

        private static IEnumerator Said() { yield return null; while (StoryPlayer.Playing && !StoryPlayer.LineSaid) yield return null; }

        private IEnumerator FilmLine(int i)
        {
            var s = _set;
            if (s != null && i < s.Script.Lines.Count)
                for (var n = 0; n < s.Script.Lines[i].Count; n++)
                {
                    var x = s.Script.Lines[i][n];
                    // plan kesilirken oyuncular yeni yönüne dönmüş olur: kadraj yüze göre hesaplanır
                    if (x.Verb == "cam") Foresee(s, s.Script.Lines[i], n);
                    if (x.Verb == "cam") for (var j = n + 1; j < s.Script.Lines[i].Count && s.Script.Lines[i][j].Verb is var v && v != "wait" && v != "until" && v != "said" && v != "cam"; j++) if (v == "look") Act(s, s.Script.Lines[i][j]);
                    if (x.Verb == "wait") yield return new WaitForSeconds(x.F(0));
                    else if (x.Verb == "said") yield return Said();
                    else if (x.Verb == "until") { yield return null; var k = x.F(0, 1f); while (StoryPlayer.Playing && StoryPlayer.Progress < k) yield return null; }
                    else Act(s, x);
                    if (_set != s) yield break;
                }
            _filmHold = false;
        }

        /// <summary>Kesme sırasında planın devamına bakılır: sıçrayacak ya da alkışlayacak oyuncunun başına baştan yer bırakılır.</summary>
        private static void Foresee(FilmSet s, List<FilmStep> line, int n)
        {
            s.Ahead.Clear(); s.Swell.Clear();
            for (var j = n + 1; j < line.Count && line[j].Verb != "cam"; j++)
            {
                var y = line[j]; if (y.Who == null) continue; if (y.Verb == "puff") s.Swell[y.Who] = Mathf.Max(y.F(0, 1f), s.Swell.TryGetValue(y.Who, out var big) ? big : 0f);
                var jump = y.Verb == "hop" ? y.F(0, 0.35f) : y.Verb == "react" && y.A(0) == "jump" ? 0.45f : 0f; var cheer = y.Verb == "react" && (y.A(0) == "clap" || y.A(0) == "ink_heart") ? 0.28f : 0f;
                if (jump + cheer > 0f) { s.Ahead.TryGetValue(y.Who, out var had); s.Ahead[y.Who] = Vector2.Max(had, new Vector2(jump, cheer)); }      // x sıçrama (yakın planda alçalır), y alkışta başın kalkması
            }
        }

        private void Act(FilmSet s, FilmStep x)
        {
            if (x.Who == null) { Direct(s, x); return; }
            if (!s.Cast.TryGetValue(x.Who, out var a) || a == null) return;
            switch (x.Verb)
            {
                case "hop": a.Hop(x.F(0, 0.35f) * (s.Tight ? 0.35f : 1f)); Audio.Sfx.Play(Audio.SfxKind.Pop); break;
                case "puff": a.Puff = x.F(0, 1f); break;
                case "snap": a.Snap(x.F(0, 1f)); break;
                case "crouch": a.Crouch = x.F(0) > 0f; break;
                case "touch": a.Touch(s.Cast.TryGetValue(x.A(0), out var near) ? near : null); break;
                case "point": a.PointAt(x.A(0) == "back" ? (new Vector3(-s.Side.x, 0f, -s.Side.y) - new Vector3(s.Dir.x, 0f, s.Dir.y) * 1.1f).normalized : x.A(0) != "off" && s.Cast.TryGetValue(x.A(0), out var aim) && aim != null ? (aim.At - a.At).normalized : Vector3.zero); break;
                case "lean": a.Lean = x.F(0); break;
                case "shiver": a.Shiver = x.F(0); break;
                case "float": a.Float = x.F(0); break;
                case "mood": a.Mood(x.A(0)); break;
                case "nod": a.Nod(false); break;
                case "no": a.Nod(true); break;
                case "spin": a.Spin(x.F(0, 1f)); break;
                case "show": a.Hide(false); break;
                case "hide": a.Hide(true); break;
                case "look": a.Yaw = LookYaw(s, a, x.A(0)); a.TurnFrame = Time.frameCount; if (s.CutFrame == Time.frameCount) a.SnapYaw(); break;
                case "at": a.Place(Spot(x.F(0), x.F(1))); break;
                case "go": { var to = Spot(x.F(0), x.F(1)); a.Go(to, x.F(2, Mathf.Max(0.3f, (to - a.At).magnitude / 1.7f))); break; }
                case "arc": a.Go(Spot(x.F(0), x.F(1), x.F(2)), x.F(3), x.F(4)); Audio.Sfx.Play(Audio.SfxKind.Whoosh); break;
                case "ride": if (s.Cast.TryGetValue(x.A(0), out var on)) { a.Float = 0f; a.Ride(on, x.F(1), new Vector3(s.Dir.x, 0f, s.Dir.y) * x.F(2) + new Vector3(s.Side.x, 0f, s.Side.y) * x.F(3), x.F(2) * Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.up, new Vector3(s.Side.x, 0f, s.Side.y)), new Vector3(s.Dir.x, 0f, s.Dir.y)))); } break;
                case "sail": if (Shore(s)) { var lane = new Vector2(-s.SeaDir.y, s.SeaDir.x) * x.F(1); var p0 = s.Sea + s.SeaDir * 24f + lane * 1.5f; var p1 = s.Sea + s.SeaDir * 9f + lane; a.Place(new Vector3(p0.x, Floor(p0.x, p0.y), p0.y)); a.Go(new Vector3(p1.x, Floor(p1.x, p1.y), p1.y), x.F(0)); a.Yaw = YawOf(p1 - p0) + (x.F(1) >= 0f ? 24f : -24f); a.SnapYaw(); } break;
                case "drop": { var p = a.At; a.Go(new Vector3(p.x, Floor(p.x, p.z), p.z), 0.35f, 0.05f); break; }
                case "react": if (_world.Walker != null) { if (x.A(0) == "jump") a.Hop(0.45f); else _world.Walker.React(x.A(0)); } break;
                case "clip": if (_world.Walker != null) _world.Walker.Trick(x.A(0), x.F(1, 1.4f)); break;
            }
        }

        private float LookYaw(FilmSet s, FilmActor a, string at)
        {
            if (at == "cam") return YawOf(s.Side);
            if (at == "back" || at == "away") return YawOf(-s.Side);
            if (s.Cast.TryGetValue(at, out var b) && b != null) { var d = b.Flat - a.Flat; if (d.sqrMagnitude > 0.01f) return Cheat(YawOf(d), Turn(a)); }
            var deg = new FilmStep { Args = new[] { at } }.F(0); return deg == 180f || deg == 0f ? Cheat(YawOf(s.Dir) + deg, Turn(a)) : YawOf(s.Dir) + deg;
        }
        /// <summary>Kameraya dönme payı: Pus'un yüzü yalnız önde, Kıskaç'ın kabuğu yüzünü örter.</summary>
        private static float Turn(FilmActor a) => a.Id == "pus" ? 0.7f : a.Id == "kiskac" ? 0.48f : 0.34f;

        private void Direct(FilmSet s, FilmStep x)
        {
            FilmActor Who(int i) => s.Cast.TryGetValue(x.A(i, "okti"), out var a) ? a : s.Okti;
            Vector3 Head(FilmActor a, float k = 0.6f) => a.At + Vector3.up * (a.Lift + a.Height * k);
            var side3 = new Vector3(s.Side.x, 0f, s.Side.y);
            switch (x.Verb)
            {
                case "cam": FilmShot(x); break;
                case "move": s.Moves.Add(new CamMove { Kind = x.A(0), Who = x.A(0) == "follow" ? Who(1) : null, At = x.A(0) == "follow" ? Who(1).At : Vector3.zero, Amount = x.A(0) == "follow" ? 1f : x.F(1), Seconds = Mathf.Max(0.1f, x.F(2, x.A(0) == "follow" ? 60f : 3f)) }); break;
                case "quake": _shake = Mathf.Max(_shake, x.F(0)); Audio.Haptics.Light(); break;
                case "sfx": if (System.Enum.TryParse<Audio.SfxKind>(x.A(0), true, out var kind)) Audio.Sfx.Play(kind); break;
                case "dusk": s.DuskTo = x.F(0); s.DuskSpeed = 1f / Mathf.Max(0.05f, x.F(1, 1.5f)); if (x.F(1, 1.5f) <= 0f) { s.Dusk = s.DuskTo; ApplyDusk(s, s.Dusk); } break;
                case "fog":
                    if (x.A(0) == "on")
                    {
                        if (s.Fog != null) Destroy(s.Fog.gameObject);
                        s.Fog = FogBank.Spawn(s.Root, Spot(x.F(1), x.F(2)), x.F(3, 2.6f), 41, (a, b) => _terrain.Height(a, b)); s.FogLift = x.F(4); s.FogSpeed = 0f; if (s.Fog != null) s.Fog.SetLift(s.FogLift);
                    }
                    else if (x.A(0) == "lift") { s.FogSpeed = 1f / Mathf.Max(0.2f, x.F(1, 2f)); Audio.Sfx.Play(Audio.SfxKind.Whoosh); }
                    break;
                case "fx":
                {
                    var a = Who(1);
                    switch (x.A(0))
                    {
                        case "puffs": { var d = s.Cast.TryGetValue(x.A(2), out var to) ? to.At - a.At : side3; d.y = 0f; d.Normalize(); s.Fx.Puffs(Head(a, 0.45f) + d * a.Height * 0.45f, d); break; }
                        case "leaves": if (x.A(2) == "out") s.Fx.LeavesOut(Head(a), side3); else s.Fx.LeavesIn(() => Head(a), x.F(3, 2f)); Audio.Sfx.Play(Audio.SfxKind.Rustle); break;
                        case "dust": s.Fx.Dust(a.At + Vector3.up * 0.1f); break;
                        case "petals": s.Fx.Petals(Head(a)); break;
                        case "confetti": s.Fx.Paperbits(Head(a, 1f)); Audio.Sfx.Play(Audio.SfxKind.Sparkle); break;
                        case "ring": Ripple.Spawn(_world.transform.TransformPoint(a.At + Vector3.up * 0.05f), 2.2f, 2, new Color(1f, 1f, 1f, 0.8f)); break;
                        case "rain": s.Fx.Rain(() => Head(a, 0.1f), x.F(2, 3f)); break;
                        case "stars": s.Fx.Stars(() => a.At + Vector3.up * a.Lift, x.F(2, 2.5f), new Color(1f, 0.86f, 0.45f)); break;
                        case "glow": s.Fx.Glow(() => a.Lamp != null ? s.Root.InverseTransformPoint(a.Lamp.position) + Vector3.down * a.Height * 0.12f : Head(a), x.F(3, 2.4f), x.F(2, 2f), new Color(1f, 0.82f, 0.45f)); break;
                        case "beams": s.Fx.Beams(() => a.At + Vector3.up * (a.Lift + 0.1f), x.F(2, 4f), Vector3.Cross(Vector3.up, (_world.transform.InverseTransformPoint(_cinePos) - a.At).normalized).normalized, x.F(3, 1f)); break;
                        case "path": if (x.A(1) == "sea") { if (Shore(s)) { var p = s.Sea + s.SeaDir * 1.5f; var q = s.Sea + s.SeaDir * 42f; s.Fx.Path(new Vector3(p.x, 0f, p.y), new Vector3(q.x, 0f, q.y), x.F(2, 2.5f)); } break; } else { var from = a.At; var to = s.Cast.TryGetValue(x.A(2), out var b) ? b.At : from - side3 * 26f; s.Fx.Path(from, to, x.F(3, 2.5f)); break; }
                    }
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ kamera

        /// <summary>
        /// Plan: oyuncuların boyu ve ekranın oranından kadraj. Alt bant ve yazı görüntünün alt ~%17'sini kapatır; kadraj onun üstüne oturur.
        /// Son sözcük "yumusak" ise kesme yerine kayar.
        /// </summary>
        /// <summary>Oyuncunun yarı eni, boyuna oranla. Pus boyundan geniştir: iPad'de kadrajın kenarında kesik kalıyordu.</summary>
        private static float Girth(FilmActor a) => a.Id == "pus" ? 0.74f : a.Id == "mavi" && a.Lift > 0.3f ? 0.95f : 0.4f;      // uçan Mavi'nin kanatları açık

        private void FilmShot(FilmStep x)
        {
            var s = _set; var cam = App.Stage.Camera; var cut = !x.Args.Contains("yumusak"); var kind = x.A(0);
            var u = new Vector3(s.Dir.x, 0f, s.Dir.y); var v = new Vector3(s.Side.x, 0f, s.Side.y); var up = Vector3.up;
            FilmActor A(int i) => s.Cast.TryGetValue(x.A(i), out var a) && a != null ? a : s.Okti;
            Vector3 pos, look; var fov = 40f; var named = new List<FilmActor>();
            float Far(float half, float f) => half / Mathf.Tan(f * 0.5f * Mathf.Deg2Rad);
            void Group(List<FilmActor> g, float pad, float turn, float rise, out Vector3 p, out Vector3 l)
            {
                float a0 = 1e9f, a1 = -1e9f, y0 = 1e9f, y1 = -1e9f, near = -1e9f; var c = Vector3.zero;
                foreach (var a in g) { var r = a.At - Spot(0f, 0f); var al = Vector3.Dot(r, u); var ph = a.Height * Mathf.Max(1f, a.Puff); a0 = Mathf.Min(a0, al - ph * Girth(a)); a1 = Mathf.Max(a1, al + ph * Girth(a)); near = Mathf.Max(near, Vector3.Dot(r, v)); y0 = Mathf.Min(y0, a.At.y); y1 = Mathf.Max(y1, a.At.y + a.Lift + ph + a.Hat); c += a.At; }
                c /= g.Count; var mid = Spot(0f, 0f) + u * (a0 + a1) * 0.5f; mid.y = y0; y1 -= y0; mid += v * Vector3.Dot(c - mid, v);
                var tall = y1 * 0.5f / 0.72f + pad * 0.35f; var wide = ((a1 - a0) * 0.5f + pad) / Mathf.Max(0.8f, cam.aspect);
                var dist = Far(Mathf.Max(tall, wide), fov) + (near - Vector3.Dot(c - Spot(0f, 0f), v)) * 0.6f;
                var dir = Quaternion.AngleAxis(turn, up) * v; l = mid + up * (y1 * 0.5f - tall * 0.12f); p = mid + dir * dist + up * (y1 * 0.5f + rise);
            }
            s.Tight = false;
            switch (kind)
            {
                case "sea":   // açık deniz: kıyıdan ufka bakış
                {
                    if (!Shore(s)) goto case "land"; fov = 48f; var e = s.Sea + s.SeaDir * 0.6f; var t = s.Sea + s.SeaDir * 20f; pos = new Vector3(e.x, 2.1f, e.y); look = new Vector3(t.x, 1.7f, t.y); break;
                }
                case "two": fov = 36f; named.Add(A(1)); named.Add(A(2)); Group(named, 0.35f, x.F(3, 0f), 0.35f, out pos, out look); break;
                case "close": case "low":
                {
                    fov = kind == "low" ? 42f : 32f; var a = A(1); named.Add(a); s.Tight = true;
                    if (a.Prop) { var hp = (a.Height * a.Puff * 0.9f + 0.14f) * x.F(2, 1f); look = a.HeldAt + up * (a.Float + a.Height * a.Puff * 0.55f - hp * 0.07f); pos = look + v * Far(hp, fov) + up * hp * 0.25f; break; }
                    var f = Quaternion.Euler(0f, a.Yaw, 0f) * Vector3.forward; var d = (f * 0.55f + v * 0.85f).normalized; if (Vector3.Dot(d, v) < 0.3f) d = (d + v).normalized;
                    d = Quaternion.AngleAxis(x.F(2, 0f), up) * d; var h = a.Height * Mathf.Max(a.Puff, s.Swell.TryGetValue(a.Id, out var swell) ? swell : 0f); var round = a.Id == "pus" || kind == "low"; var hero = a.Id == "okti"; var half = h * (round ? 0.68f : hero ? 0.58f : 0.56f) + 0.06f + a.Hat * 0.5f;   // Pus geniş ve yüzü altta: bütünü görünür
                    var mid = a.At + up * (a.Float + h * (round ? 0.53f : 0.64f) + a.Hat * 0.5f); look = mid - up * half * (hero ? 0.1f : 0.16f); pos = mid + d * Far(half, fov) + up * (kind == "low" ? -h * 0.32f : h * 0.12f); break;
                }
                case "over":
                {
                    fov = 40f; var a = A(1); var b = A(2); named.Add(a); named.Add(b); var d = b.At - a.At; d.y = 0f; d.Normalize();
                    pos = a.At - d * (a.Height * 1.15f) + v * (a.Height * 0.72f) + up * (a.Float + a.Height * 1.02f); look = b.At + up * (b.Float + b.Height * 0.42f) + v * 0.1f; break;
                }
                case "up":   // oyuncular önde, yüksekteki şey arkada: alttan bakılır
                {
                    named.AddRange(s.Cast.Values.Where(a => !a.Off && !a.Prop && a.Float < 0.3f)); var t = A(1); var c = Vector3.zero; foreach (var a in named) c += a.At; c /= Mathf.Max(1, named.Count);
                    var d = c - t.At; var away = new Vector2(d.x, d.z).magnitude; d.y = 0f; d.Normalize(); pos = c + d * 5.4f + up * 0.55f;
                    var a0 = Mathf.Atan2(-0.3f, 5.4f) * Mathf.Rad2Deg; var a1 = Mathf.Atan2(t.At.y + 1.4f - pos.y, away + 5.4f) * Mathf.Rad2Deg; fov = Mathf.Clamp((a1 - a0) / 0.74f, 42f, 80f); var el = Mathf.Max(a0 - fov * 0.18f, a1 + fov * 0.08f - fov) + fov * 0.5f;
                    look = pos - d * 6f + up * Mathf.Tan(el * Mathf.Deg2Rad) * 6f; break;
                }
                case "top":   // yüksekteki şeye kendi hizasından yakın plan (fenerin ışık odası)
                {
                    var t = A(1); fov = 40f; pos = t.At + v * x.F(2, 8f) + up * 0.9f; look = t.At - up * 0.35f; named.Add(t); break;
                }
                case "show":   // adadaki gerçek yapı, kapısının olduğu yandan
                {
                    var p0 = PlaceOf(x.A(1), s.O, out _); var b = new Bounds(new Vector3(p0.x, Floor(p0.x, p0.y) + 1.6f, p0.y), new Vector3(4.4f, 3.2f, 4.4f)); var d0 = DoorOf(RegionOf(x.A(1)));
                    if (_world.Regions.TryGetValue(RegionOf(x.A(1)), out var t) && t != null) { var any = false; foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) { if (!r.enabled) continue; var q = new Bounds(_world.transform.InverseTransformPoint(r.bounds.center), r.bounds.size); if (!any) { b = q; any = true; } else b.Encapsulate(q); } }
                    var c = new Vector2(b.center.x, b.center.z); var d2 = d0.HasValue && (d0.Value - c).sqrMagnitude > 0.2f ? (d0.Value - c).normalized : (s.O - c).sqrMagnitude > 0.2f ? (s.O - c).normalized : s.Side; d2 = (Vector2)(Quaternion.Euler(0f, 0f, x.F(3, 14f)) * d2);
                    fov = 40f; var half = Mathf.Max(b.size.y * 0.5f / 0.78f, Mathf.Max(b.size.x, b.size.z) * 0.5f / Mathf.Max(0.8f, cam.aspect)) * x.F(2, 1.08f);
                    look = b.center - up * half * 0.1f; pos = look + new Vector3(d2.x, 0f, d2.y) * (Far(half, fov) + Mathf.Min(b.size.x, b.size.z) * 0.4f) + up * half * 0.35f; break;
                }
                case "vista":   // oyuncuların omzunun üstünden uzağa bakış
                {
                    named.AddRange(s.Cast.Values.Where(a => !a.Off && !a.Prop)); var c = Vector3.zero; foreach (var a in named) c += a.At; c /= Mathf.Max(1, named.Count); var k = x.F(1, 1f);
                    fov = 44f; pos = c + v * 4.4f * k + up * 2.5f * k; look = c - v * 9f + up * x.F(2, 0.2f); break;
                }
                case "high": fov = 42f; named.AddRange(s.Cast.Values.Where(a => !a.Off)); if (named.Count == 0) named.Add(s.Okti); Group(named, 1.4f, x.F(1, 0f), 0f, out pos, out look); pos = look + (pos - look).magnitude * (Quaternion.AngleAxis(x.F(1, 0f), up) * v * 0.72f + up * 0.7f); break;
                case "land": fov = 46f; { var m = Spot(0.5f, 0f); var k = x.F(1, 1f); pos = m + v * 8.5f * k + u * x.F(2, -1.5f) + up * 2.6f * k; look = m - v * 6f + up * 1.5f; } break;
                case "at": fov = x.F(7, 40f); pos = Spot(x.F(1), x.F(2)); pos.y = Spot(0f, 0f).y + x.F(3, 1.2f); look = Spot(x.F(4), x.F(5)); look.y = Spot(0f, 0f).y + x.F(6, 0.8f); break;
                default: fov = 40f; named.AddRange(s.Cast.Values.Where(a => !a.Off && (!a.Prop || a.Height > 0.6f && a.Height < 1.05f || a.Id == "tabela"))); if (named.Count == 0) named.Add(s.Okti); Group(named, 0.75f * x.F(1, 1f), x.F(2, 0f), 0.55f, out pos, out look); break;
            }
            s.Moves.Clear(); s.Keep.Clear(); s.Wide = false;
            if (kind != "sea" && kind != "up" && kind != "top" && kind != "show" && kind != "vista" && kind != "land" && kind != "high" && kind != "at")
                for (var i = 0; i < named.Count; i++) if (!named[i].Prop) { var who = named[i]; s.Ahead.TryGetValue(who.Id, out var ahead); s.Keep.Add(new Kept { A = who, Feet = !s.Tight && !(kind == "over" && i == 0), Face = !s.Tight ? -1f : who.Id == "pus" ? 0.18f : who.Id == "okti" ? 0.58f : 0.45f, Rise = Mathf.Max(ahead.x * (s.Tight ? 0.35f : 1f), ahead.y) }); }
            var top = Mathf.Max(Floor(pos.x, pos.z) + 0.3f, Above(s, pos));
#if POFI_SIM
            if (top > pos.y + 0.05f) Debug.Log($"[film] kamera {top - pos.y:0.00} m yükseldi, yer örtüyordu ({kind})");
#endif
            pos.y = top;
            _cinePos = _world.transform.TransformPoint(pos); _cineLook = _world.transform.TransformPoint(look); _cineFov = fov; World.CameraClear.Focus = _cineLook;
            if (cut) { _cineCut = true; World.CameraClear.Cuts = 3; s.CutFrame = Time.frameCount; foreach (var a in s.Cast.Values) if (a != null && a.TurnFrame == s.CutFrame) a.SnapYaw(); }
            // kadrajın kenarında kesik duran ya da önü kapatan oyuncu bu planda çizilmez (kullanıcı, 23 Aralık: "kesilmemiş")
            var fwd = (look - pos).normalized; var right = Vector3.Cross(up, fwd).normalized; var tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * cam.aspect; var subject = (named.Count > 0 ? named[0].At - pos : look - pos).magnitude;
            float backZ = 0f, backC = 0f, backHalf = 0f; if (s.Tight && named.Count > 0) { var n0 = named[0]; var r0 = n0.At - pos; backZ = Vector3.Dot(r0, fwd); if (backZ > 0.3f) { backC = Vector3.Dot(r0, right) / (backZ * tan); backHalf = n0.Height * n0.Puff * Mathf.Max(0.5f, Girth(n0)) / (backZ * tan); } }
            foreach (var a in s.Cast.Values)
            {
                if (a == null) continue; if (kind == "wide" || kind == "land" || kind == "high" || kind == "sea" || kind == "top" || kind == "vista" || kind == "up" && (a.Prop || a.Float < 0.3f) || named.Contains(a) || named.Exists(n => n.Prop && n.Rider == a)) { a.Solo(false); continue; }
                var r = a.At + up * (a.Float + a.Height * 0.5f) - pos; var z = Vector3.Dot(r, fwd); if (z < 0.3f) { a.Solo(false); continue; }
                var c = Vector3.Dot(r, right) / (z * tan); var half = a.Height * a.Puff * Mathf.Max(0.5f, Girth(a)) / (z * tan);
                var cy = Vector3.Dot(r, Vector3.Cross(fwd, right)) / (z * tan) * cam.aspect; var hy = a.Height * a.Puff * 0.5f / (z * tan) * cam.aspect;
                if (kind == "show") { a.Solo(!a.Prop && Mathf.Abs(c) - half < 1f && cy - hy < -FilmFrame.Bottom && cy + hy > -FilmFrame.Bottom); continue; }      // yapı gösterilirken önünde yalnız başı ya da sırtı görünen oyuncu (iPad, 28 Aralık 2026)
                a.Solo(Mathf.Abs(c) - half < 1f && Mathf.Abs(c) + half > 1f || !a.Prop && Mathf.Abs(c) < 1f && (a.Float > 0.3f || a.Height > 1.9f && a.Id != "okti") && cy - hy < 1f && cy + hy > 1f || !a.Prop && kind != "at" && z < subject * 0.8f && Mathf.Abs(c) < 1f
                    || !a.Prop && Mathf.Abs(c) < 1f && cy + hy > -FilmFrame.Bottom && cy + hy * (a.Id == "pus" ? -0.1f : 0.44f) < -0.5f && Vector3.Dot(Quaternion.Euler(0f, a.Yaw, 0f) * Vector3.forward, fwd) < 0.3f      // yüzü altyazının arkasında kalıp yalnız tepesi görünen (sırtı dönük olan omuz üstü plandır, kalır)
                    || !a.Prop && s.Tight && Mathf.Abs(c) < 1f && cy + hy > 1f      // başkasının yakın planında başı kadraj dışında kalan (28 Aralık 2026: yan yana otururken yalnız gövdesi görünüyordu)
                    || !a.Prop && backHalf > 0f && z > backZ && Mathf.Abs(c - backC) < backHalf + half * 0.3f);      // yakın planda konuşanın arkasında kalıp yalnız şapkası görünen
            }
            foreach (var a in s.Cast.Values) if (a != null && a.Prop && a.Rider != null && !a.Rider.Shown && !named.Contains(a)) a.Solo(true);
            Faces(s);
        }

        /// <summary>Önündeki ağaç solsun: kadrajdaki her oyuncunun yüzü (28 Aralık 2026: kenardaki gövde konuşanın yüzünü kapatıyordu).</summary>
        private void Faces(FilmSet s)
        {
            var l = World.CameraClear.Faces; l.Clear();
            foreach (var a in s.Cast.Values)
            {
                if (a == null || a.Prop || !a.Shown) continue; var f = _world.transform.TransformPoint(a.At + Vector3.up * (a.Float + a.Height * a.Puff * 0.72f));
                if (Vector3.Angle(f - _cinePos, _cineLook - _cinePos) >= _cineFov * 1.05f) continue; l.Add(f);      // kadrajın dışındaki için ağaç kaldırılmaz
                var side = Vector3.Cross(Vector3.up, f - _cinePos).normalized * (a.Height * a.Puff * Girth(a) * 0.8f); l.Add(f - side); l.Add(f + side);      // yüzün yarısını kapatan gövde de solar (29 Aralık 2026, Pus)
            }
        }

        private static readonly Vector4[] Treads = new Vector4[8];
        /// <summary>Oyuncunun bastığı yerdeki ve kamera yönünde önündeki yer bitkisi yatar: eğrelti bacakları örtüyordu (28 Aralık 2026; PofiStage.hlsl).</summary>
        private void Tread(FilmSet s)
        {
            var n = 0; System.Array.Clear(Treads, 0, Treads.Length);
            foreach (var a in s.Cast.Values)
            {
                if (a == null || a.Prop || !a.Shown || a.Lift > 0.3f || n >= Treads.Length) continue;
                var p = _world.transform.TransformPoint(a.At); Treads[n++] = new Vector4(p.x, p.y, p.z, 0.3f + a.Height * a.Puff * Girth(a) * 0.8f);
            }
            Shader.SetGlobalVectorArray("_PofiTread", Treads);
        }

        /// <summary>Film karesi: sis, ışık, konuşan oyuncu ve kamera hareketi (dolly, yay, vinç, izleme).</summary>
        private void FilmTick(float dt)
        {
            var s = _set; if (s == null) return; Faces(s); Tread(s);
            if (s.Fog != null && s.FogSpeed > 0f) { s.FogLift = Mathf.Min(1f, s.FogLift + dt * s.FogSpeed); s.Fog.SetLift(s.FogLift); if (s.FogLift >= 1f) { Destroy(s.Fog.gameObject); s.Fog = null; } }
            if (!Mathf.Approximately(s.Dusk, s.DuskTo)) { s.Dusk = Mathf.MoveTowards(s.Dusk, s.DuskTo, dt * s.DuskSpeed); ApplyDusk(s, s.Dusk); }
            var who = StoryPlayer.Talker; foreach (var kv in s.Cast) if (kv.Value != null) kv.Value.Talking = kv.Key == who;
            foreach (var m in s.Moves)
            {
                if (m.Kind == "follow") { if (m.Who == null) continue; var d = _world.transform.TransformVector(m.Who.At - m.At); m.At = m.Who.At; _cinePos += d; _cineLook += d; continue; }
                if (m.T >= 1f) continue; m.T = Mathf.Min(1f, m.T + dt / m.Seconds); var e = Mathf.SmoothStep(0f, 1f, m.T); var step = (e - m.Done) * m.Amount; m.Done = e;
                var view = _cineLook - _cinePos; var flat = Vector3.Cross(Vector3.up, view).normalized;
                if (m.Kind == "push")
                {
                    var to = _cinePos + view.normalized * step;
                    if (step > 0f && !s.Tight && (s.Wide || !FilmCrops(s, _cinePos) && FilmCrops(s, to))) { m.T = 1f; continue; }      // yaklaşma, uzun arkadaşın başı üst banda değince durur
                    _cinePos = to;
                }
                else if (m.Kind == "rise") _cinePos += Vector3.up * step;
                else if (m.Kind == "slide") { _cinePos += flat * step; _cineLook += flat * step; }
                else if (m.Kind == "orbit") _cinePos = _cineLook + Quaternion.AngleAxis(step, Vector3.up) * -view;
            }
            var at = _world.transform.InverseTransformPoint(_cinePos); var top = Above(s, at); if (at.y < top) _cinePos += Vector3.up * (top - at.y);
        }

        private readonly List<(float, float, float)> _bodies = new List<(float, float, float)>();
        /// <summary>Kameranın yerin üstünde kaldığı ve kadrajdaki oyuncuları yerin örtmediği yükseklik (ada düzleminde).</summary>
        private float Above(FilmSet s, Vector3 pos)
        {
            _bodies.Clear(); foreach (var k in s.Keep) if (k.A != null && k.A.Shown) { var p = k.A.At; _bodies.Add((p.x, p.y + k.A.Float + k.A.Height * k.A.Puff * 0.3f, p.z)); }
            return Logic.Story.FilmFrame.Clear(Floor, pos.x, pos.y, pos.z, _bodies);
        }

        /// <summary>Plan kurulduktan sonra yokuşa yürüyen, yükselen ya da kabaran oyuncunun başı kadrajda kalır (Logic/Story/FilmFrame).</summary>
        private void FilmKeep(FilmSet s, Vector3 pos, ref Vector3 look, ref float fov)
        {
            var band = StoryPlayer.Band; var fresh = Time.frameCount - s.CutFrame <= 1; s.Band = fresh ? band : Mathf.MoveTowards(s.Band, band, Time.deltaTime * 0.35f);
            s.Wide = false; if (s.Keep.Count == 0) return;
            var view = look - pos; if (view.sqrMagnitude < 0.01f) return; var fwd = view.normalized; var right = Vector3.Cross(Vector3.up, fwd); if (right.sqrMagnitude < 0.01f) return;
            right.Normalize(); var up = Vector3.Cross(fwd, right); var tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad); float hi = -9f, lo = 9f; var face = false;
            foreach (var k in s.Keep)
            {
                var a = k.A; if (a == null || !a.Shown) continue;
                k.Rise = Mathf.Max(k.Rise, fresh ? a.HeadUp : Mathf.MoveTowards(k.Rise, a.HeadUp, Time.deltaTime * 2.5f));      // en yüksek an tutulur: kamera her sıçramada inip kalkmaz
                var head = _world.transform.TransformPoint(a.At + Vector3.up * (a.Lift + a.Height * a.Puff + a.Hat + k.Rise)) - pos; var z = Vector3.Dot(head, fwd); if (z < 0.4f || Mathf.Abs(Vector3.Dot(head, right)) > z * tan * App.Stage.Camera.aspect) continue;
                hi = Mathf.Max(hi, FilmFrame.Head(Vector3.Dot(head, up), z, a.Height));
                if (k.Face >= 0f) { var chin = _world.transform.TransformPoint(a.At + Vector3.up * (a.Lift + a.Height * a.Puff * k.Face)) - pos; lo = Mathf.Min(lo, Mathf.Atan2(Vector3.Dot(chin, up), Mathf.Max(0.4f, Vector3.Dot(chin, fwd) - a.Height * a.Puff * 0.15f))); face = true; }
                if (!k.Feet) continue;
                var foot = _world.transform.TransformPoint(a.At + Vector3.up * a.Lift) - pos; lo = Mathf.Min(lo, Mathf.Atan2(Vector3.Dot(foot, up), Mathf.Max(0.4f, Vector3.Dot(foot, fwd))));
            }
            if (hi < -8f || !FilmFrame.Fit(hi, Mathf.Min(lo, hi), tan, out var tilt, out var wide, s.Band, face)) return;
            look = pos + Quaternion.AngleAxis(-tilt * Mathf.Rad2Deg, right) * view; s.Wide = wide > tan * 1.01f; fov = Mathf.Atan(wide) * 2f * Mathf.Rad2Deg;
        }

        /// <summary>Kamera buradayken görünen bir oyuncunun tepesi üst film bandına giriyor mu?</summary>
        private bool FilmCrops(FilmSet s, Vector3 pos)
        {
            var cam = App.Stage.Camera; var fwd = (_cineLook - pos).normalized; var right = Vector3.Cross(Vector3.up, fwd).normalized; var tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var a in s.Cast.Values)
            {
                if (a == null || a.Prop) continue;
                var r = _world.transform.TransformPoint(a.At + Vector3.up * (a.Lift + a.Height * Mathf.Max(1f, a.Puff) + a.Hat)) - pos; var z = Vector3.Dot(r, fwd); if (z < 0.3f) continue;
                if (Mathf.Abs(Vector3.Dot(r, right)) < z * tan * cam.aspect && Vector3.Dot(r, Vector3.Cross(fwd, right)) > z * tan * 0.84f) return true;
            }
            return false;
        }

        /// <summary>Akşam ışığı: 0 gündüz … 1 alacakaranlık (fener ve kristal ışığı görünsün; ekran karanlık olmaz).</summary>
        private void ApplyDusk(FilmSet s, float k)
        {
            foreach (var l in s.Lights) if (l.L != null) { l.L.color = Nature.On ? Nature.DuskSun(l.C, k) : Color.Lerp(l.C, new Color(0.62f, 0.68f, 1f), k); l.L.intensity = l.I * Mathf.Lerp(1f, Nature.On ? 0.5f : 0.42f, k); }
            RenderSettings.ambientSkyColor = Color.Lerp(s.AmbSky, new Color(0.36f, 0.4f, 0.72f), k); RenderSettings.ambientEquatorColor = Color.Lerp(s.AmbEq, new Color(0.46f, 0.38f, 0.58f), k); RenderSettings.ambientGroundColor = Color.Lerp(s.AmbGround, new Color(0.24f, 0.26f, 0.44f), k);
            Nature.Dusk(k); HullFoam.Dusk(k);
            if (k <= 0f) { App.Stage.SetSky(Th.Sky); return; }
            App.Stage.SetSkyTones(Color.Lerp(new Color(0.23f, 0.56f, 0.94f), new Color(0.09f, 0.12f, 0.34f), k), Color.Lerp(new Color(0.43f, 0.74f, 0.99f), new Color(0.27f, 0.25f, 0.55f), k),
                Color.Lerp(new Color(0.76f, 0.92f, 1f), new Color(0.98f, 0.6f, 0.46f), k), Color.Lerp(new Color(0.45f, 0.75f, 0.95f), new Color(0.2f, 0.24f, 0.46f), k), Mathf.Lerp(0.62f, 0.3f, k), 1f - k);
        }

        /// <summary>Kamera kesmesi (yumuşatmasız) ve sarsıntı; her kare hedef kameradan sonra.</summary>
        private void FilmCamera(ref Vector3 pos, float fov)
        {
            if (_shake > 0f)
            {
                _shake = Mathf.Max(0f, _shake - Time.deltaTime / 0.6f);
                pos += new Vector3(Mathf.PerlinNoise(Time.time * 22f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 22f) - 0.5f, 0f) * _shake * 0.35f;
            }
            if (!_cineCut) return;
            _cineCut = false;
            TargetCamera(out _camPos, out _camLook, out _);
            _camVel = _lookVel = Vector3.zero;
            App.Stage.Camera.fieldOfView = fov;
        }
    }
}
