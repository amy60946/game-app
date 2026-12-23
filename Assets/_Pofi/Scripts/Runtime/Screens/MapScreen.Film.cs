using System.Collections;
using System.Collections.Generic;
using Pofi.UI;
using Pofi.World;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Sinematik hikâye ÖRNEĞİ (23 Aralık 2026, kullanıcı: "çocuklara vay dedirtecek, çizgi film izletecek şekilde mi, değerlendir"):
    /// konuşanlar sahnede yan yana durur, kamera cümleye göre plan değiştirir, anlatılan olay gerçekten olur; yazı alt banttadır.
    /// Yalnız <c>PofiDebug story film ch3_sheep</c> ile oynar; kullanıcı seçene kadar oyunun akışına bağlanmaz.
    /// </summary>
    public sealed partial class MapScreen
    {
        private float _cineFov = 48f;
        private bool _cineCut;
        private float _shake;

        /// <summary>Sahnenin yerleşimi: Okti, karşısında Pus, arkada Kıskaç; kamera hep aynı yanda (yön karışmaz).</summary>
        private sealed class FilmSet
        {
            public Vector2 Okti, Pus, Kiskac, Dir, Side;
            public float OktiYaw, OktiBack, OktiH;
            public FilmActor P, K;
            public readonly List<GameObject> Props = new List<GameObject>();
        }

        private FilmSet _set;
        private Coroutine _filmLine;
        private bool _filmHold;

        public bool DebugFilm(string id)
        {
            var scene = App.Data.Story?.Scene(id);
            if (scene == null || id != "ch3_sheep" || _cine || StoryPlayer.Playing || _world?.Walker == null) return false;
            var w = _world.Walker;
            _set = BuildSet(w);
            if (_set == null) return false;   // yer yoksa çocuğun yürüyüşüne dokunulmaz
            var yaw0 = w.Heading; w.Steer(Vector2.zero); w.Stop();
            _cine = true;
            _filmHold = false;
            var hidden = new List<GameObject>();
            foreach (var r in new[] { _pus, _kiskac, _mavi }) if (r != null && r.gameObject.activeSelf) { r.gameObject.SetActive(false); hidden.Add(r.gameObject); }
            StoryPlayer.LineStarted = i => { if (_filmLine != null) StopCoroutine(_filmLine); _filmHold = true; _filmLine = StartCoroutine(SheepLine(i)); };
            StoryPlayer.Hold = () => _filmHold;
            StoryPlayer.Play(App.Overlay.transform, Th, App.Data.Story, scene, StoryPlayer.Mode.Film, Th.Band, App.State.PetName, App.State.PetId, T("story.go"), T("story.skip"), () =>
            {
                StoryPlayer.LineStarted = null; StoryPlayer.Hold = null;
                if (this == null) return;
                if (_filmLine != null) StopCoroutine(_filmLine);
                foreach (var g in _set.Props) if (g != null) Destroy(g);
                foreach (var g in hidden) if (g != null) g.SetActive(true);
                if (_world != null && _world.Walker != null) { _world.Walker.EndPerform(); _world.Walker.Teleport(_set.Okti.x, _set.Okti.y, yaw0); }   // hapşırıkta gerilemişti: başladığı yere
                _set = null; _cine = false; _cineFov = 48f; _shake = 0f; _cineCut = true;
            });
            return true;
        }

        /// <summary>Okti'nin çevresinde oyuncuların ve kameranın sığdığı en açık yön (engelli yönler elenir).</summary>
        private FilmSet BuildSet(PetWalker w)
        {
            var o = w.Position; FilmSet best = null; var bestScore = float.MinValue;
            for (var i = 0; i < 24; i++)
            {
                var a = i / 24f * Mathf.PI * 2f;
                var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                foreach (var hand in new[] { 1f, -1f })
                {
                    var s = new Vector2(d.y, -d.x) * hand;
                    var p = o + d * 2.9f; var k = p + d * 1.75f - s * 0.35f;
                    if (!w.CanStand(p.x, p.y) || !w.CanStand(k.x, k.y)) continue;
                    var mid = (o + p) * 0.5f; var score = 0f;
                    for (var c = 1f; c <= 7f; c += 1f) { var q = mid + s * c; score += w.CanStand(q.x, q.y) ? 1f : -3f; }
                    for (var c = 2f; c <= 8f; c += 2f) { var q = mid - s * c; score += w.CanStand(q.x, q.y) ? 0.5f : 0f; }   // arka açık: derinlik
                    score -= Mathf.Abs(_terrain.Height(p.x, p.y) - _terrain.Height(o.x, o.y)) * 4f;
                    var from = _world.World(mid.x, mid.y) + Vector3.up * 1.2f; var to = _world.World(mid.x + s.x * 7f, mid.y + s.y * 7f) + Vector3.up * 2.2f;
                    if (Physics.Linecast(from, to)) score -= 6f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = new FilmSet { Okti = o, Pus = p, Kiskac = k, Dir = d, Side = s };
                }
            }
            if (best == null) return null;
            best.OktiH = PetModels.RealHeight * w.transform.lossyScale.y;
            best.OktiYaw = Mathf.Atan2(best.Dir.x, best.Dir.y) * Mathf.Rad2Deg;
            best.P = FilmActor.Create(_world.transform, "res_pus", Local3(best.Pus), 1.05f, best.OktiYaw + 180f);
            best.K = FilmActor.Create(_world.transform, "res_kiskac", Local3(best.Kiskac + best.Dir * 4.5f - best.Side * 0.6f), 1.05f, best.OktiYaw + 180f);
            if (best.P == null || best.K == null) { if (best.P != null) Destroy(best.P.gameObject); if (best.K != null) Destroy(best.K.gameObject); return null; }
            best.Props.Add(best.P.gameObject); best.Props.Add(best.K.gameObject);
            return best;
        }

        private Vector3 Local3(Vector2 p) => new Vector3(p.x, _terrain.Height(p.x, p.y), p.y);

        // ---- planlar: at = kameranın yeri, look = baktığı yer (Okti→Pus ekseni, yan, yükseklik)
        private void Shot(float along, float side, float up, float lookAlong, float lookSide, float lookUp, float fov, bool cut = true)
        {
            var at = _set.Okti + _set.Dir * along + _set.Side * side; var to = _set.Okti + _set.Dir * lookAlong + _set.Side * lookSide;
            var pos = _world.World(at.x, at.y) + Vector3.up * up;
            _cinePos = pos; _cineLook = _world.World(to.x, to.y) + Vector3.up * lookUp; _cineFov = fov;
            if (cut) { _cineCut = true; World.CameraClear.Cuts = 3; }
        }

        private float YawTo(Vector2 from, Vector2 to) { var d = to - from; return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; }

        private void LateUpdate()
        {
            if (_set == null || _world == null || _world.Walker == null) return;
            var at = _set.Okti - _set.Dir * _set.OktiBack;
            _world.Walker.Perform(at.x, at.y, _set.OktiYaw, "idle", 0f);
        }

        /// <summary>Cümlenin sonuna kadar bekler (yazı bitti, okuma sustu).</summary>
        private static IEnumerator Said() { yield return null; while (StoryPlayer.Playing && !StoryPlayer.LineSaid) yield return null; }

        private IEnumerator SheepLine(int i)
        {
            var s = _set; var p = s.P; var k = s.K; var h = s.OktiH;
            var toOkti = s.OktiYaw + 180f; var toCam = YawTo(s.Pus, s.Pus + s.Side);
            switch (i)
            {
                case 0:   // sis kalkar: geniş plandan yavaşça yaklaşılır, sis incelince içinden pofuduk biri çıkar
                {
                    var fog = FogBank.Spawn(_world.transform, Local3(s.Pus), 2.6f, 41, (x, z) => _terrain.Height(x, z));
                    if (fog != null) s.Props.Add(fog.gameObject);
                    p.Snap(0.55f); p.Yaw = toCam; p.Float = 0.12f;
                    Shot(-2.3f, 1.15f, h * 0.98f, 2.9f, 0f, 0.75f, 42f);   // Okti'nin omzundan sise bakılır, sonra yana süzülür
                    yield return new WaitForSeconds(0.9f);
                    Audio.Sfx.Play(Audio.SfxKind.Rustle);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
                    {
                        var e = Mathf.SmoothStep(0f, 1f, t);
                        if (fog != null) fog.SetLift(0.3f + 0.7f * e);
                        var turn = e * 72f * Mathf.Deg2Rad;   // Pus'un çevresinde yay çizer
                        var far = Mathf.Lerp(5.3f, 4.5f, e);
                        Shot(2.9f - Mathf.Cos(turn) * far, 1.15f * (1f - e) + Mathf.Sin(turn) * far, Mathf.Lerp(h * 0.98f, 1.3f, e), Mathf.Lerp(2.9f, 2.4f, e), 0f, 0.72f, Mathf.Lerp(42f, 36f, e), false);
                        if (e > 0.62f && p.Puff < 1f) { p.Puff = 1f; p.Hop(0.3f); Audio.Sfx.Play(Audio.SfxKind.Pop); }
                        yield return null;
                    }
                    if (fog != null) Destroy(fog.gameObject);
                    yield return new WaitForSeconds(0.4f);
                    break;
                }
                case 1:   // Okti el sallar: kamera Pus'un omzundan
                    p.Yaw = toOkti;
                    p.Show(false);
                    Shot(3.0f, 1.35f, 1.1f, 0f, 0.1f, h * 0.62f, 34f);
                    _world.Walker.React(Logic.Story.OktiReactions.Wave);
                    yield return Said();
                    break;
                case 2:   // Pus yakalandı: büzülür, sağa sola bakar, sonra göğsünü kabartıp "Mee!"
                    p.Show(true);
                    Shot(0.45f, 1.15f, 1.0f, 2.9f, 0f, 0.62f, 36f);
                    p.Puff = 0.8f; p.Lean = -8f; Audio.Sfx.Play(Audio.SfxKind.Pop);
                    yield return new WaitForSeconds(0.45f);
                    p.Yaw = toOkti + 55f; yield return new WaitForSeconds(0.5f);
                    p.Yaw = toOkti - 55f; yield return new WaitForSeconds(0.5f);
                    p.Yaw = toOkti;
                    for (var t = 0f; t < 1.6f && !StoryPlayer.LineSaid; t += Time.deltaTime) yield return null;
                    yield return new WaitForSeconds(0.25f);
                    p.Puff = 1.2f; p.Lean = -4f; p.Hop(0.4f); Audio.Sfx.Play(Audio.SfxKind.Chime);
                    yield return new WaitForSeconds(0.7f);
                    yield return Said();
                    p.Puff = 1f; p.Lean = 0f; p.Yaw = Mathf.LerpAngle(toOkti, toCam, 0.75f);   // sonraki geniş planda yandan ince görünmesin
                    yield return new WaitForSeconds(0.5f);   // kısa sessizlik: şaka otursun
                    break;
                case 3:   // Kıskaç arkadan tıpış tıpış girer, araya sokulur
                {
                    Shot(2.9f, 4.9f, 1.25f, 2.75f, 0f, 0.68f, 40f);
                    var a = new Vector2(k.At.x, k.At.z);
                    k.Yaw = YawTo(a, s.Kiskac);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
                    {
                        k.At = Local3(Vector2.Lerp(a, s.Kiskac, 1f - (1f - t) * (1f - t)));
                        k.Lean = Mathf.Sin(t * 26f) * 7f;
                        yield return null;
                    }
                    k.Lean = 0f; k.Yaw = YawTo(s.Kiskac, s.Pus); k.Hop(0.3f); Audio.Sfx.Play(Audio.SfxKind.Pop);
                    p.Yaw = Mathf.LerpAngle(YawTo(s.Pus, s.Kiskac), toCam, 0.6f);
                    yield return new WaitForSeconds(0.45f);
                    k.Yaw = Mathf.LerpAngle(YawTo(s.Kiskac, s.Pus), toCam, 0.6f);   // inanan Kıskaç'ın kendi planı
                    p.Show(false);
                    Shot(3.75f, 2.15f, 0.95f, 4.6f, -0.35f, 0.62f, 36f);
                    k.Hop(0.35f);
                    yield return new WaitForSeconds(0.7f);
                    k.Hop(0.25f);
                    yield return Said();
                    break;
                }
                case 4:   // gökkuşağına yakın plan; Pus onu saklamak için döner
                    p.Show(true); p.Yaw = Mathf.LerpAngle(toOkti, toCam, 0.35f);
                    Shot(2.0f, 3.1f, 1.45f, 3.0f, 0f, 0.8f, 34f);
                    yield return new WaitForSeconds(0.7f);
                    p.Yaw = YawTo(s.Pus, s.Pus + s.Side - s.Dir * 0.3f); p.Puff = 0.86f; p.Lean = -7f; Audio.Sfx.Play(Audio.SfxKind.Pop);   // gökkuşağını arkasına saklar
                    yield return new WaitForSeconds(0.8f);
                    p.Yaw = toOkti - 25f; Audio.Sfx.Play(Audio.SfxKind.Pop);   // öbür yana döner, gökkuşağı yine görünür
                    yield return Said();
                    p.Puff = 1f; p.Lean = 0f;
                    break;
                default:  // "Hapşu!": derin nefes, kabarma, patlama; herkes savrulur
                {
                    Shot(0.95f, 1.7f, 0.95f, 2.9f, 0f, 0.68f, 38f);
                    p.Yaw = toOkti;
                    yield return new WaitForSeconds(0.9f);
                    p.Puff = 0.78f; p.Shiver = 0.4f;
                    yield return new WaitForSeconds(0.35f);
                    p.Puff = 1.35f; p.Lean = -14f; p.Shiver = 0.6f;
                    yield return Said();
                    p.Puff = 1.85f; p.Lean = -24f; p.Shiver = 1f;
                    p.Yaw = Mathf.LerpAngle(toOkti, toCam, 0.3f);
                    Shot(2.1f, 5.4f, 1.35f, 2.0f, 0f, 0.85f, 42f);
                    yield return new WaitForSeconds(0.75f);
                    p.Puff = 0.55f; p.Lean = 26f; p.Shiver = 0f;
                    Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Medium(); HitStop.Do();
                    var c = _world.World(s.Pus.x, s.Pus.y);
                    Ripple.Spawn(c + Vector3.up * 0.06f, 1.5f, 2, new Color(1f, 1f, 1f));
                    StartCoroutine(SneezePuffs(s));
                    var puff = FogBank.Spawn(_world.transform, Local3(s.Pus - s.Dir * 1.5f), 1.7f, 77, (x, z) => _terrain.Height(x, z));
                    if (puff != null) s.Props.Add(puff.gameObject);
                    k.Hop(0.7f); k.Lean = -22f;
                    _world.Walker.React(Logic.Story.OktiReactions.Clap);
                    _shake = 1f;
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
                    {
                        s.OktiBack = Mathf.Lerp(0f, 0.75f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f));
                        if (puff != null) puff.SetLift(Mathf.Clamp01(0.25f + t * 1.2f));
                        if (t > 0.45f) { p.Puff = 0.8f; p.Yaw = Mathf.LerpAngle(toOkti, toCam, 0.6f); p.Lean = 0f; k.Lean = 0f; }
                        yield return null;
                    }
                    if (puff != null) Destroy(puff.gameObject);
                    p.Hop(0.25f); Audio.Sfx.Play(Audio.SfxKind.Chime);
                    yield return new WaitForSeconds(0.9f);
                    break;
                }
            }
            _filmHold = false;
        }

        private static Material _puffMat;

        /// <summary>Hapşırık: pamuk gibi beyaz topaklar Okti'ye doğru saçılır, zıplar, küçülüp kaybolur.</summary>
        private IEnumerator SneezePuffs(FilmSet s)
        {
            if (_puffMat == null) { _puffMat = new Material(Look.ToonShader) { name = "FilmPuff" }; }
            const int N = 26;
            var balls = new Transform[N]; var pos = new Vector3[N]; var vel = new Vector3[N]; var size = new float[N];
            for (var i = 0; i < N; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(g.GetComponent<Collider>()); s.Props.Add(g);
                g.transform.SetParent(_world.transform, false); g.GetComponent<MeshRenderer>().sharedMaterial = _puffMat;
                var fan = Random.Range(-0.75f, 0.75f); var dir = -s.Dir + s.Side * fan; var go = Random.Range(2.2f, 5.6f);
                pos[i] = Local3(s.Pus - s.Dir * 0.55f) + Vector3.up * Random.Range(0.35f, 0.6f);
                vel[i] = new Vector3(dir.x * go, Random.Range(1.2f, 4.2f), dir.y * go); size[i] = Random.Range(0.1f, 0.34f);
                balls[i] = g.transform; g.transform.localPosition = pos[i]; g.transform.localScale = Vector3.zero;
            }
            for (var t = 0f; t < 1f; t += Time.deltaTime / 1.7f)
            {
                var dt = Mathf.Min(Time.deltaTime, 0.04f);
                for (var i = 0; i < N; i++)
                {
                    if (balls[i] == null) yield break;
                    vel[i].y -= 7f * dt; vel[i] *= 1f - 0.9f * dt; pos[i] += vel[i] * dt;
                    var floor = _terrain.Height(pos[i].x, pos[i].z) + size[i] * 0.5f;
                    if (pos[i].y < floor) { pos[i].y = floor; vel[i].y = Mathf.Abs(vel[i].y) * 0.45f; }
                    balls[i].localPosition = pos[i];
                    balls[i].localScale = Vector3.one * size[i] * Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1f - t) * 3f);
                }
                yield return null;
            }
            foreach (var b in balls) if (b != null) Destroy(b.gameObject);
        }

        /// <summary>Kamera kesmesi (yumuşatmasız) ve hapşırık sarsıntısı; her kare hedef kameradan sonra.</summary>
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
