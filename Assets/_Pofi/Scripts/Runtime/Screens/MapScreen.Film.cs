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
            var w = _world.Walker; w.Steer(Vector2.zero); w.Stop();
            _set = BuildSet(w);
            if (_set == null) return false;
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
                if (_world != null && _world.Walker != null) _world.Walker.EndPerform();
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
                    var p = o + d * 2.9f; var k = p + d * 0.5f - s * 1.9f;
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
            best.K = FilmActor.Create(_world.transform, "res_kiskac", Local3(best.Kiskac - best.Side * 5f + best.Dir * 1.5f), 1.05f, best.OktiYaw + 180f);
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
            if (cut) _cineCut = true;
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
                    Shot(1.5f, 7.2f, 2.5f, 1.8f, 0f, 0.9f, 40f);
                    yield return new WaitForSeconds(0.9f);
                    Audio.Sfx.Play(Audio.SfxKind.Rustle);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 2.4f)
                    {
                        var e = Mathf.SmoothStep(0f, 1f, t);
                        if (fog != null) fog.SetLift(e);
                        Shot(Mathf.Lerp(1.5f, 2.2f, e), Mathf.Lerp(7.2f, 4.4f, e), Mathf.Lerp(2.5f, 1.3f, e), Mathf.Lerp(1.8f, 2.6f, e), 0f, 0.7f, Mathf.Lerp(40f, 34f, e), false);
                        if (e > 0.62f && p.Puff < 1f) { p.Puff = 1f; p.Hop(0.3f); Audio.Sfx.Play(Audio.SfxKind.Pop); }
                        yield return null;
                    }
                    if (fog != null) Destroy(fog.gameObject);
                    yield return new WaitForSeconds(0.4f);
                    break;
                }
                case 1:   // Okti el sallar: kamera Pus'un omzundan
                    p.Yaw = toOkti;
                    Shot(4.3f, 1.25f, 1.15f, 0f, 0.1f, h * 0.62f, 34f);
                    _world.Walker.React(Logic.Story.OktiReactions.Wave);
                    yield return Said();
                    break;
                case 2:   // Pus yakalandı: büzülür, sağa sola bakar, sonra göğsünü kabartıp "Mee!"
                    Shot(0.7f, 1.1f, 0.95f, 2.9f, 0f, 0.62f, 32f);
                    p.Puff = 0.8f; p.Lean = -8f; Audio.Sfx.Play(Audio.SfxKind.Pop);
                    yield return new WaitForSeconds(0.45f);
                    p.Yaw = toOkti + 55f; yield return new WaitForSeconds(0.5f);
                    p.Yaw = toOkti - 55f; yield return new WaitForSeconds(0.5f);
                    p.Yaw = toOkti;
                    yield return Said();
                    p.Puff = 1.14f; p.Lean = 0f; p.Hop(0.4f); Audio.Sfx.Play(Audio.SfxKind.Chime);
                    yield return new WaitForSeconds(0.7f);
                    p.Puff = 1f;
                    break;
                case 3:   // Kıskaç arkadan tıpış tıpış girer, araya sokulur
                {
                    Shot(1.7f, 3.9f, 1.2f, 2.6f, -0.9f, 0.6f, 38f);
                    var a = new Vector2(k.At.x, k.At.z);
                    k.Yaw = YawTo(a, s.Kiskac);
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
                    {
                        k.At = Local3(Vector2.Lerp(a, s.Kiskac, 1f - (1f - t) * (1f - t)));
                        k.Lean = Mathf.Sin(t * 26f) * 7f;
                        yield return null;
                    }
                    k.Lean = 0f; k.Yaw = YawTo(s.Kiskac, s.Pus); k.Hop(0.3f); Audio.Sfx.Play(Audio.SfxKind.Pop);
                    p.Yaw = YawTo(s.Pus, s.Kiskac);
                    yield return Said();
                    break;
                }
                case 4:   // gökkuşağına yakın plan; Pus onu saklamak için döner
                    Shot(1.6f, 2.0f, 1.35f, 2.9f, 0f, 0.85f, 30f);
                    yield return new WaitForSeconds(0.7f);
                    p.Yaw = toOkti + 80f; p.Puff = 0.9f;
                    yield return Said();
                    p.Yaw = toOkti; p.Puff = 1f;
                    break;
                default:  // "Hapşu!": derin nefes, kabarma, patlama; herkes savrulur
                {
                    Shot(0.9f, 1.5f, 0.9f, 2.9f, 0f, 0.65f, 34f);
                    p.Yaw = toOkti;
                    yield return new WaitForSeconds(0.9f);
                    p.Puff = 1.2f; p.Lean = -14f; p.Shiver = 0.6f;
                    yield return Said();
                    p.Puff = 1.5f; p.Lean = -24f; p.Shiver = 1f;
                    Shot(1.5f, 5.6f, 1.6f, 1.5f, 0f, 0.8f, 40f);
                    yield return new WaitForSeconds(0.55f);
                    p.Puff = 0.72f; p.Lean = 26f; p.Shiver = 0f;
                    Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Medium(); HitStop.Do();
                    var c = _world.World(s.Pus.x, s.Pus.y);
                    Ripple.Spawn(c + Vector3.up * 0.06f, 3.2f, 3, new Color(1f, 1f, 1f));
                    var puff = FogBank.Spawn(_world.transform, Local3(s.Pus - s.Dir * 0.9f), 1.7f, 77, (x, z) => _terrain.Height(x, z));
                    if (puff != null) s.Props.Add(puff.gameObject);
                    k.Hop(0.7f); k.Lean = -22f;
                    _world.Walker.React(Logic.Story.OktiReactions.Clap);
                    _shake = 1f;
                    for (var t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
                    {
                        s.OktiBack = Mathf.Lerp(0f, 0.75f, 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f));
                        if (puff != null) puff.SetLift(Mathf.Clamp01(0.15f + t));
                        if (t > 0.35f) { p.Puff = 1f; p.Lean = 0f; k.Lean = 0f; }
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
