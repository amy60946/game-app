using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Film sahnesinin 3B oyuncusu (23 Aralık 2026): adalı, eşya ya da Okti'nin kendisi. Duruş yayla izlenir (kabarma, büzülme,
    /// eğilme, dönme); yürüme, atılma, zıplama ve baş sallama kodla. Yüz ve kanat modelin kendi bileşenindedir (<see cref="IMood"/>).
    /// </summary>
    public sealed class FilmActor : MonoBehaviour
    {
        private Transform _model, _wingL, _wingR;
        private Quaternion _wingL0, _wingR0;
        private Vector3 _pos0, _scale0;
        private float _puff = 1f, _puffV, _lean, _leanV, _yaw, _yawV, _float, _hop = -1f, _hopUp, _t, _roll, _spinLeft, _nod = -1f, _talk, _seed;
        private bool _nodNo, _off, _solo;
        private Renderer[] _rends;
        private PetWalker _okti;
        private IMood _mood;
        private Vector3 _from, _to; private float _move = -1f, _moveDur, _arc;
        private FilmActor _ride; private float _rideUp;

        public string Id;
        public bool Prop, Rooted;
        /// <summary>Hedef duruş: 1 olağan, 1,3 kabarmış, 0,7 büzülmüş.</summary>
        public float Puff = 1f;
        /// <summary>Öne (+) ya da arkaya (−) eğilme, derece.</summary>
        public float Lean;
        public float Yaw, Shiver, Float;
        /// <summary>Yerel konum (ayak hizası).</summary>
        public Vector3 At;
        public float Height { get; set; }
        /// <summary>Başı aşan şapkanın boyu (m): kadraj onu da içine alır.</summary>
        public float Hat { get; private set; }
        public bool Talking;
        public bool Moving => _move >= 0f;
        public bool Off => _off;
        public Vector2 Flat => new Vector2(At.x, At.z);
        /// <summary>Kabarma ve yükselmeyle birlikte gözün baktığı orta nokta (dünya).</summary>
        /// <summary>Arkadaş çömelip oturur (ayakları yerde kalır).</summary>
        public bool Crouch;
        private Transform Body => _okti != null ? _okti.transform : _model;
        public void Touch(FilmActor to) => HandHold.Touch(this, Body, to);
        public void PointAt(Vector3 dir) => HandHold.Point(this, Body, dir);
        public Vector3 Point(float k) => transform.parent.TransformPoint(At + Vector3.up * (Lift + Height * _puff * k));
        public float Lift => _float;
        private Transform _head; private float _headRest;
        /// <summary>Baş, ayakta duruşundan ne kadar yukarıda (sıçrama, alkış, dans): kadraj payı buna göre açılır (28 Aralık 2026).</summary>
        public float HeadUp => _head == null || _okti == null ? Mathf.Max(0f, _lastUp) : Mathf.Clamp(_head.position.y - transform.parent.TransformPoint(At + Vector3.up * _float).y - _headRest, 0f, Height * 0.5f);
        /// <summary>Elindeki fener (Bekçi Nur); yoksa null.</summary>
        public Transform Lamp { get; private set; }
        private Quaternion _slope = Quaternion.identity;
        /// <summary>Yerde yatan uzun parça yokuşa uyar: bir ucu kuma gömülüp öteki ucu havada kalmaz.</summary>
        public void LieDown(float half)
        {
            if (Ground == null) return; var along = Quaternion.Euler(0f, _yaw, 0f) * Vector3.right; var over = Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
            float G(Vector3 d) { var p = At + d; return Ground(p.x, p.z); }
            float a0 = G(-along * half), a1 = G(along * half), b0 = G(-over * 0.25f), b1 = G(over * 0.25f);
            _slope = Quaternion.FromToRotation(Vector3.up, Vector3.Cross(over * 0.5f + Vector3.up * (b1 - b0), along * half * 2f + Vector3.up * (a1 - a0)).normalized);
            At.y = Mathf.Max((a0 + a1) * 0.5f, G(Vector3.zero)) - 0.01f; transform.localPosition = At;
        }
        public Func<float, float, float> Ground;

        public static FilmActor Create(Transform parent, string id, Transform model, Vector3 local, float height, float yaw, Func<float, float, float> ground)
        {
            var root = new GameObject("film_" + id).transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            var a = root.gameObject.AddComponent<FilmActor>();
            a.Id = id; a.At = local; a.Height = height; a.Yaw = a._yaw = yaw; a.Ground = ground; a._seed = UnityEngine.Random.value * 10f;
            if (model != null)
            {
                model.SetParent(root, false);
                a._model = model; a._pos0 = model.localPosition; a._scale0 = model.localScale; a._rends = model.GetComponentsInChildren<Renderer>(true);
                a._mood = model.GetComponentInChildren<IMood>(true);
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) { if (t.name == "wing_l") a._wingL = t; else if (t.name == "wing_r") a._wingR = t; else if (t.name == "lantern") a.Lamp = t; }
                if (a._wingL != null) a._wingL0 = a._wingL.localRotation; if (a._wingR != null) a._wingR0 = a._wingR.localRotation;
            }
            return a;
        }

        /// <summary>Okti'yi yürüten bileşen sahne boyunca buradan sürülür.</summary>
        public static FilmActor Okti(Transform parent, PetWalker w, Vector3 local, float height, float yaw, Func<float, float, float> ground)
        {
            var a = Create(parent, "okti", null, local, height, yaw, ground);
            a._okti = w; a._rends = w.GetComponentsInChildren<Renderer>(true);
            var on = new List<Renderer>(); foreach (var r in a._rends) if (r.enabled) on.Add(r); a._rends = on.ToArray();   // zaten kapalı parçalar (gizli tişört) açılmasın
            a._mood = w.GetComponentInChildren<IMood>(true);
            a.Hat = HatOf(w, on, height);
            foreach (var t in w.GetComponentsInChildren<Transform>(true)) if (t.name == "Head" || t.name.EndsWith(":Head")) { a._head = t; break; }
            var rest = w.GetComponentInChildren<RestPose>(true); if (rest == null) a._head = null;
            if (a._head != null) using (rest.Hold()) a._headRest = a._head.position.y - w.transform.position.y;
            return a;
        }

        /// <summary>Başın üstünde duran takının boyu aştığı pay. Elde tutulan balon ya da sırttaki çanta sayılmaz (yanda ya da aşağıda).</summary>
        private static float HatOf(PetWalker w, List<Renderer> rends, float height)
        {
            var foot = w.transform.position; var top = 0f;
            foreach (var r in rends)
            {
                if (!(r is MeshRenderer) || r.GetComponentInParent<RealCosmetic>() == null) continue;
                var b = r.bounds; var side = new Vector2(b.center.x - foot.x, b.center.z - foot.z).magnitude;
                if (side < height * 0.3f && b.min.y > foot.y + height * 0.5f) top = Mathf.Max(top, b.max.y - foot.y - height);
            }
            return Mathf.Clamp(top, 0f, height * 0.45f);
        }

        /// <summary>Sahnede yok (cümle isteyince).</summary>
        public void Hide(bool off) { _off = off; if (!off) _solo = false; Paint(); }
        /// <summary>Tek kişilik planda ötekiler kadrajın kenarında kesik durmasın diye çizilmez; durmaya devam eder.</summary>
        public void Solo(bool away) { _solo = away; Paint(); }
        private void Paint() { if (_rends != null) foreach (var r in _rends) if (r != null) r.enabled = !_off && !_solo; foreach (var g in GetComponentsInChildren<Light>(true)) g.enabled = !_off; }

        public void Hop(float up = 0.35f) { _hop = 0f; _hopUp = up; }
        public void Nod(bool no) { _nod = 0f; _nodNo = no; }
        public void Spin(float turns) { _spinLeft += turns * 360f; }
        public void Mood(string ad) { if (_mood != null) _mood.Mood(ad); }

        /// <summary>Duruşu hemen al (sahneye girmeden önce).</summary>
        /// <summary>Plan kesmesiyle aynı anda verilen bakış hemen oturur: yeni planın ilk karesinde sırt görünmez.</summary>
        public int TurnFrame = -1;
        public void SnapYaw() { _yaw = Yaw; _yawV = 0f; }
        public void Snap(float puff) { Puff = _puff = puff; _puffV = 0f; _float = Float; _yaw = Yaw; }

        public void Go(Vector3 to, float seconds, float arc = 0f, bool turn = true)
        {
            _ride = null; _from = At; _to = to; _move = 0f; _moveDur = Mathf.Max(0.05f, seconds); _arc = arc;
            var d = to - At; if (turn && !Prop && new Vector2(d.x, d.z).sqrMagnitude > 0.04f) Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        public void Place(Vector3 at) { _ride = null; _move = -1f; At = at; }
        public void Ride(FilmActor on, float up, Vector3 off, float side = 0f) { HeldYaw = float.NaN; _ride = on; _rideUp = up; _rideOff = off; RideSide = side; _move = -1f; if (on != null) { At = RideAt(); if (up > 0.05f) HandHold.Add(on, on._okti != null ? on._okti.transform : on._model, this); } }   // aynı anda kurulan kadraj eşyanın yeni yerini görsün
        private Vector3 RideAt() => _ride.At + Vector3.up * (_ride._float + _ride.Height * _ride._puff * _rideUp + Mathf.Max(0f, _ride._lastUp)) + _rideOff * _ride._puff;
        private Vector3 _rideOff;
        /// <summary>Taşıyanın hangi yanında (+ sağ eli, − sol eli); 0'a yakınsa iki elde.</summary>
        public float RideSide { get; private set; }
        public bool RidesOn(FilmActor a) => _ride == a;
        /// <summary>Taşıyan (yoksa null): taşıyan bu planda çizilmiyorsa eşyası da çizilmez (28 Aralık 2026: mektup havada tek başına kalıyordu).</summary>
        public FilmActor Rider => _ride;
        /// <summary>Eldeki eşya yerine konurken taşıyanın yönü. Aynı anda "dön" ve "kes" denince eşya bir sonraki karede döner: kadraj dönmüş yerini kullanır (28 Aralık 2026: listenin yıldızları ekran dışında kalıyordu).</summary>
        public float HeldYaw = float.NaN;
        public Vector3 HeldAt => _ride == null || float.IsNaN(HeldYaw) ? At : _ride.At + Quaternion.Euler(0f, _ride.Yaw - HeldYaw, 0f) * (At - _ride.At);
        public bool Shown => !_off && !_solo;

        private void LateUpdate()
        {
            var real = Mathf.Min(Time.deltaTime, 0.25f); var dt = Mathf.Min(real, 0.04f);   // yaylar küçük adımla, yürüyüş ve sıçrama gerçek süreyle (bekleme de öyle sayılır)
            _t += dt;
            Spring(ref _puff, ref _puffV, Puff, 190f, 13f, dt);     // hafif taşan yay: kabarma "pof" diye oturur
            Spring(ref _lean, ref _leanV, Lean, 160f, 15f, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, Yaw, ref _yawV, 0.13f, 900f, Mathf.Max(0.001f, dt));
            _float = Mathf.MoveTowards(_float, Float, dt * Mathf.Max(1.2f, Mathf.Abs(Float - _float) * 3f));
            var walk = false; var gait = 0f;
            if (_move >= 0f)
            {
                _move += real / _moveDur; var k = Mathf.Clamp01(_move); var e = _arc > 0f ? k : Mathf.SmoothStep(0f, 1f, k);
                At = Vector3.Lerp(_from, _to, e); if (_arc > 0f) At.y += Mathf.Sin(k * Mathf.PI) * _arc; else if (Ground != null && !Prop) At.y = Ground(At.x, At.z);
                walk = _arc <= 0f; gait = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                if (_move >= 1f) { _move = -1f; _arc = 0f; }
            }
            if (_ride != null) At = RideAt();
            if (_spinLeft != 0f) { var s = Mathf.Sign(_spinLeft) * Mathf.Min(Mathf.Abs(_spinLeft), 540f * real); _spinLeft -= s; _roll += s; } else _roll = 0f;
            var up = _float > 0.02f ? _float + Mathf.Sin(_t * 2.1f + _seed) * 0.05f : _float;
            var squash = 0f; var hop = 0f;
            if (_hop >= 0f)
            {
                _hop += real / 0.5f;
                var k = Mathf.Clamp01(_hop);
                hop = Mathf.Sin(k * Mathf.PI) * _hopUp;
                squash = k < 0.8f ? -0.1f * Mathf.Sin(k / 0.8f * Mathf.PI) : 0.16f * Mathf.Sin((k - 0.8f) / 0.2f * Mathf.PI);
                if (_hop >= 1f) _hop = -1f;
            }
            _lastUp = hop;
            if (walk && _okti == null && !Prop && _float < 0.3f) hop += Mathf.Abs(Mathf.Sin(_t * 13f)) * 0.07f * gait;
            _talk = Mathf.MoveTowards(_talk, Talking ? 1f : 0f, dt * 6f);
            var nodX = 0f; var nodY = 0f;
            if (_nod >= 0f) { _nod += real / 0.8f; var w = Mathf.Sin(_nod * Mathf.PI * 4f) * (1f - _nod); if (_nodNo) nodY = w * 24f; else nodX = Mathf.Abs(w) * 14f; if (_nod >= 1f) _nod = -1f; }
            if (_okti != null)
            {
                var ground = Ground != null ? Ground(At.x, At.z) : At.y;
                _okti.Perform(At.x, At.z, _yaw + nodY + _roll, walk ? (_moveDur > 0f && (_to - _from).magnitude / _moveDur > 2.6f ? "run" : "walk") : Crouch ? "squat" : "idle", At.y - ground + up + hop);
                if (Crouch && !walk) { _okti.PerformHold("squat", 0.86f); _held = true; } else if (_held) { _held = false; _okti.PerformHold("squat", -1f); }
                transform.localPosition = At; return;
            }
            if (_mood != null) { _mood.Talking = Talking; _mood.Fly = _float > 0.3f ? 1f : 0f; }
            var breathe = Prop ? 0f : Mathf.Sin(_t * 2.6f + _seed) * 0.015f + _talk * Mathf.Sin(_t * 15f) * 0.022f;
            transform.localPosition = At + Vector3.up * (up + hop) + new Vector3(Mathf.Sin(_t * 47f), 0f, Mathf.Cos(_t * 41f)) * Shiver * 0.03f;
            var sway = Prop ? 0f : Mathf.Sin(_t * 1.6f + _seed) * 2f + (walk ? Mathf.Sin(_t * 13f) * 6f * gait : 0f);
            transform.localRotation = (_ride == null ? _slope : Quaternion.identity) * Quaternion.Euler(0f, _yaw + nodY + _roll, 0f) * Quaternion.Euler(_lean + nodX + _talk * Mathf.Sin(_t * 7.3f) * 2.5f, 0f, sway);
            var wide = _puff * (1f + squash * 0.6f - breathe * 0.5f);
            transform.localScale = new Vector3(wide, _puff * (1f - squash + breathe), wide);
            if (_model != null) { _model.localPosition = _pos0; _model.localScale = _scale0; }
            if (_mood == null && (_wingL != null || _wingR != null))
            {
                var a = _float > 0.3f ? (Mathf.Sin(_t * (Moving ? 19f : 13f)) * 0.5f + 0.5f) * 62f : 0f;
                if (_wingL != null) _wingL.localRotation = _wingL0 * Quaternion.AngleAxis(a, Resident3D.WingAxis);
                if (_wingR != null) _wingR.localRotation = _wingR0 * Quaternion.AngleAxis(-a, Resident3D.WingAxis);
            }
        }
        private float _lastUp;

        /// <summary>Okti geri verilir: görünürlüğü sahneden önceki gibi, artık buradan sürülmez.</summary>
        private bool _held;
        public void Release() { if (_okti == null) return; if (_held) { _held = false; _okti.PerformHold("squat", -1f); } _off = _solo = false; if (_rends != null) foreach (var r in _rends) if (r != null) r.enabled = true; _okti = null; }
        private void OnDestroy() => Release();

        private static void Spring(ref float x, ref float v, float to, float k, float damp, float dt)
        {
            v += ((to - x) * k - v * damp) * dt;
            x += v * dt;
        }
    }
}
