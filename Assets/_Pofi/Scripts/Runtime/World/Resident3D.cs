using System;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// 3B adalı (K, 23 Ekim 2026, kullanıcı: Kıskaç a, Mavi c, Pus c): Meshy görselden 3B modeli (Resources/Env/res_*), iskeletsiz;
    /// hareketler kodla. Kıskaç yan yan sallanır, Mavi başını çevirip seker, Pus havada süzülür ve yumuşakça esner.
    /// Okti yaklaşınca ona döner (A1 dili); dokununca zıplayıp sallanır. Mavi rehberli adımda hedefe önden uçar (N2), sonra yerine döner.
    /// Dokunma için "resident_&lt;ad&gt;" collider.
    /// </summary>
    public sealed class Resident3D : MonoBehaviour
    {
        public string Who;
        private Transform _model;
        private ResidentRig _rig;
        private readonly Logic.Island.Companion _along = new Logic.Island.Companion { Side = -1f };
        private bool _alongOn, _stay;
        private Vector3 _petLast; private bool _petKnown, _inStory; private string _line; private Func<float, float, float> _groundOf; private float _petSpeed, _guideStill, _speakFor;
        /// <summary>Yol arkadaşının basabileceği yer ve Okti'nin yerden kesik olduğu an (MapScreen verir).</summary>
        public Func<float, float, bool> Walkable;
        public Func<bool> PetOffGround;
        /// <summary>Şu an konuşan adalı (hikâye sahnesi).</summary>
        public static string Speaking;
        public ResidentRig Rig => _rig;
        private Vector3 _home, _modelBase, _modelScale;
        private float _homeYaw, _yaw, _t, _hop = -1f, _seed;
        private Func<float, float, float> _ground;
        private Transform _pet;
        private bool _flyer;

        // N2: önden uçma; Hover: Okti'nin başının yanında kanat çırparak süzülür (akış haritası yorumu, 25 Ekim 2026)
        private enum Fly { Home, Guide, Land, Back, Hover }
        private Fly _fly = Fly.Home;
        private Vector3 _target;
        private float _landFor;

        public bool Guiding => _fly == Fly.Guide;
        public bool Busy => _fly != Fly.Home || _follow != null;

        // kanatlar (res_mavi: wing_l / wing_r alt nesneleri; yoksa yalnız gövde yalpası)
        private Transform _wingL, _wingR;
        private Quaternion _wingL0, _wingR0;
        private float _flap;   // 0 dinlenme … 1 tam çırpma (yumuşak geçiş)

        // Hover: Okti'nin başının yanında (kameraya göre sağ üst), süre dolunca eve döner
        private float _hoverFor, _petTop = 1.4f;
        private Camera _cam;

        // Follow (Kıskaç): Okti'nin yanında yürür (rehberde panoya birlikte gidilir)
        private Transform _follow;
        private float _walkPhase;

        public static Resident3D Create(Transform parent, string who, string model, Vector3 local, float height, float yaw,
            Func<float, float, float> ground, Transform pet, bool flyer = false)
        {
            var root = new GameObject("resident_" + who).transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            var m = RealAssets.Env(model, root, height);
            if (m == null) { Destroy(root.gameObject); return null; }
            var r = root.gameObject.AddComponent<Resident3D>();
            r.Who = who; r._model = m; r._modelBase = m.localPosition; r._modelScale = m.localScale; r._home = local;
            r._homeYaw = r._yaw = yaw; r._ground = ground; r._pet = pet; r._flyer = flyer;
            r._seed = (who.GetHashCode() & 255) / 40f;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            r._rig = m.GetComponent<ResidentRig>();
            if (r._rig != null) { if (pet != null) { r._rig.LookAt = pet; r._rig.LookUp = 1f; } }
            else { r._wingL = Deep(m, "wing_l"); r._wingR = Deep(m, "wing_r"); }
            if (r._wingL != null) r._wingL0 = r._wingL.localRotation;
            if (r._wingR != null) r._wingR0 = r._wingR.localRotation;
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, height * 0.5f, 0f); col.height = height * 1.2f; col.radius = height * 0.55f;
            foreach (var mr in m.GetComponentsInChildren<Renderer>()) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return r;
        }

        /// <summary>Okti büyüyünce yürüyen model yeniden kurulur: takip ve bakış yenisine bağlanır.</summary>
        public void BindPet(Transform pet)
        {
            if (pet == null || pet == _pet) return;
            _pet = pet; _petKnown = false;
            if (!ReferenceEquals(_follow, null)) _follow = pet;
            if (_rig != null) { _rig.LookAt = pet; _rig.LookUp = 1f; }
        }

        /// <summary>Dokununca: küçük zıplama + sallanma.</summary>
        public void React()
        {
            if (_rig != null) _rig.React(); else _hop = 0f;
            Audio.Sfx.Play(Audio.SfxKind.Chime);
        }

        /// <summary>Sahnede söz ona geçti: ağzı sesle oynar (eski modelde zıplar).</summary>
        /// <param name="line">Tek cümlelik selamda söylenen metin: ağız yalnız o cümle okunurken oynar. Hikâyede verilmez.</param>
        public void Speak(string line = null)
        {
            Speaking = Who; _speakFor = 2.2f; _line = line; _inStory = line == null && UI.StoryPlayer.Playing;
            if (_rig == null) React();
        }

        public void Mood(string mood) { if (_rig != null) _rig.Mood(mood); }

        /// <summary>N2: Okti'nin önünde, hedefe doğru uç (her kare çağrılabilir; hedef değişirse izler).</summary>
        public void Guide(Vector3 petLocal, Vector3 targetLocal)
        {
            if (!_flyer) return;
            _target = targetLocal;
            var d = new Vector3(targetLocal.x - petLocal.x, 0f, targetLocal.z - petLocal.z);
            var len = d.magnitude;
            // Okti'den en çok 6 m önde, hedefe yaklaşınca hedefin üstünde
            var ahead = len < 0.01f ? targetLocal : petLocal + d / len * Mathf.Min(6f, len);
            _guideAt = ahead;
            if (_fly == Fly.Home || _fly == Fly.Back || (_fly == Fly.Hover && _rig != null && !_stay)) { _fly = Fly.Guide; _guideStill = 0f; }
        }

        /// <summary>Yol arkadaşıyken yol gösterme: Okti'nin yanından ayrılmadan hedefin yanından, biraz önden gider (null: bitti).</summary>
        public void LeadTo(Vector2? target) => _leadTo = target;
        private Vector2? _leadTo; private Vector2 _lead;

        private Vector3 _guideAt;
        private float? _homeYawOverride;

        /// <summary>N2 bitti (vardı ya da adım değişti): hedefe kon, biraz bekle, eve dön.</summary>
        public void EndGuide(bool arrived)
        {
            if (_fly != Fly.Guide) return;
            if (arrived) { _fly = Fly.Land; _landFor = 2.2f; }
            else _fly = Fly.Back;
        }

        /// <summary>Yanında kalsın (konuşma bitene kadar); <paramref name="landed"/>: haber için konduysa orada da beklesin.</summary>
        public void Linger(float seconds, bool landed)
        {
            if (landed && _fly == Fly.Land) _landFor = Mathf.Max(_landFor, seconds);
            if (_fly == Fly.Hover) _hoverFor = Mathf.Max(_hoverFor, seconds);
        }

        /// <summary>
        /// Okti'nin başının yanında, kameraya göre sağ üstte kanat çırparak süzül (<paramref name="seconds"/> sn; her çağrı uzatır).
        /// <paramref name="petTop"/>: Okti'nin boyu (m). Uçan adalı değilse yok sayılır.
        /// </summary>
        /// <paramref name="stay"/>: oklar yol gösterirken de Okti'nin yanından ayrılmaz.
        public void Hover(float seconds, float petTop, Camera cam, bool stay = true)
        {
            if (!_flyer || _pet == null) return;
            if (_rig != null && !stay && (_fly == Fly.Guide || _fly == Fly.Land)) return;
            _stay = stay;
            _petTop = petTop; _cam = cam;
            _hoverFor = Mathf.Max(_hoverFor, seconds);
            _fly = Fly.Hover;
        }

        /// <summary>Gökyüzünden gelsin: önce bu noktaya (yerel) konur, sonra uçarak yaklaşır (kadrajın içinden görünerek gelir).</summary>
        public void Appear(Vector3 local) { transform.localPosition = local; }

        /// <summary>Okti'nin yanında yürü (null: eve dön).</summary>
        public void Follow(Transform pet)
        {
            _goHome = pet == null && (_goHome || !ReferenceEquals(_follow, null));      // dururken bırakılınca da döner (yalnız yürürken dönüyordu)
            _follow = pet;
        }

        /// <summary>Okti bu yöne (derece) bakarken verilen yanda dursun: öbür yanda konuk var.</summary>
        public void KeepTo(Vector2 side, float petYaw)
        {
            var a = petYaw * Mathf.Deg2Rad;
            _along.Side = side.x * Mathf.Cos(a) - side.y * Mathf.Sin(a);
            var g = -side.normalized; _along.Guest = (g.x, g.y);
        }

        /// <summary>Konuk gitti: Mavi yine iki yanda da durabilir.</summary>
        public void GuestLeft() => _along.Guest = (0f, 0f);

        /// <summary>Uzaktaysa Okti'nin yanına "pof" diye gelir (yerel konum).</summary>
        public void Teleport(Vector3 local) { transform.localPosition = local; _hop = 0f; }

        private void Update()
        {
            var dt = Time.deltaTime;
            _t += dt;
            // dünya içi konum (uçan ise)
            if (_flyer) UpdateFly(dt);
            else UpdateFollow(dt);
            var p = transform.localPosition;
            // Okti'ye dönme (yakınsa), yoksa evdeki yöne
            if (_rig != null && _alongOn) { _yaw = _along.Yaw; transform.localRotation = Quaternion.Euler(0f, _yaw, 0f); Animate(dt); return; }
            var wantYaw = _homeYaw;
            if ((_fly == Fly.Guide && _guideStill < 1f) || _fly == Fly.Back)
            {
                var v = (_fly == Fly.Guide ? _guideAt : _home) - p;
                if (new Vector2(v.x, v.z).sqrMagnitude > 0.04f) wantYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            }
            else if (_fly == Fly.Hover && _homeYawOverride.HasValue) wantYaw = _homeYawOverride.Value;
            else if (_walkTo.HasValue)
            {
                var v = _walkTo.Value - p;
                if (new Vector2(v.x, v.z).sqrMagnitude > 0.04f) wantYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            }
            else if (_pet != null && !Rooted)   // palmiyeler kökünden döner gibi olmasın
            {
                var lp = transform.parent.InverseTransformPoint(_pet.position) - p;
                var dist = new Vector2(lp.x, lp.z).magnitude;
                if (dist < 7f && dist > 0.3f) wantYaw = Mathf.Atan2(lp.x, lp.z) * Mathf.Rad2Deg;
            }
            _yaw = Mathf.MoveTowardsAngle(_yaw, wantYaw, dt * 160f);
            transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            if (_rig != null) { Animate(dt); return; }
            // kendi canlılığı
            var hopY = 0f; var wiggle = 0f;
            if (_hop >= 0f)
            {
                _hop += dt / 0.55f;
                var k = Mathf.Clamp01(_hop);
                hopY = Mathf.Sin(k * Mathf.PI) * 0.32f;
                wiggle = Mathf.Sin(k * Mathf.PI * 4f) * (1f - k) * 10f;
                if (_hop >= 1f) _hop = -1f;
            }
            var t = _t + _seed;
            var off = Vector3.zero; var rot = Quaternion.identity; var sc = Vector3.one;
            switch (Who)
            {
                case "kiskac":   // yan yan sallanır, arada kıskaç selamı gibi eğilir; yürürken tıpış tıpış zıplar
                    if (_walkTo.HasValue)
                    {
                        off.y = Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.08f;
                        rot = Quaternion.Euler(0f, 0f, Mathf.Sin(_walkPhase) * 7f + wiggle);
                        break;
                    }
                    off.x = Mathf.Sin(t * 1.4f) * 0.05f;
                    rot = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.4f) * 4f + wiggle);
                    break;
                case "mavi":     // başını çevirir gibi gövde dönüşü, minik sekme; uçarken kanat çırpar, havada süzülürken iner kalkar
                    if (_fly == Fly.Hover) { off.y = Mathf.Sin(t * 3.1f) * 0.12f; rot = Quaternion.Euler(4f, 0f, Mathf.Sin(t * 1.7f) * 6f + wiggle); }
                    else if (_fly == Fly.Guide || _fly == Fly.Back) rot = Quaternion.Euler(10f, 0f, Mathf.Sin(t * 14f) * 6f);
                    else
                    {
                        off.y = Mathf.Max(0f, Mathf.Sin(t * 2.2f)) * 0.025f;
                        rot = Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 14f, wiggle);
                    }
                    break;
                case "tosbi":    // yaşlı kaplumbağa: ağır ağır başını sallar, alçak zıplar
                    hopY *= 0.45f;
                    rot = Quaternion.Euler(Mathf.Sin(t * 0.8f) * 3f, Mathf.Sin(t * 0.35f) * 6f, wiggle * 0.6f);
                    break;
                case "pitir":    // geveze palmiye: rüzgârda canlı sallanır; dokununca titrer (zıplamaz)
                    hopY = 0f;
                    rot = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 1.5f, 0f, Mathf.Sin(t * 0.9f) * 3.5f + wiggle * 1.4f);
                    break;
                case "hisir":    // utangaç palmiye: yavaş, küçük salınım, arada hafifçe yana bakar
                    hopY = 0f;
                    rot = Quaternion.Euler(0f, Mathf.Sin(t * 0.4f) * 5f, Mathf.Sin(t * 0.7f) * 2f + wiggle);
                    break;
                default:         // Pus: süzülür, nefes alır gibi esner
                    off.y = Mathf.Sin(t * 0.9f) * 0.18f;
                    var s = Mathf.Sin(t * 1.8f) * 0.035f;
                    sc = new Vector3(1f + s, 1f - s, 1f + s);
                    rot = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.6f) * 3f + wiggle);
                    break;
            }
            _model.localPosition = _modelBase + off + Vector3.up * hopY;
            _model.localRotation = rot;
            _model.localScale = Vector3.Scale(_modelScale, sc);
            Flap(dt);
        }

        /// <summary>İskeletli adalı: yürüyüş, uçuş, yüz ResidentRig'de; burada yalnız kim konuşuyor, uçuyor mu ve Pus'un süzülmesi.</summary>
        private void Animate(float dt)
        {
            _speakFor -= dt;
            var voice = _line != null ? Audio.Voice.IsSpeaking(_line) : Audio.Voice.Speaking;
            if (Speaking == Who && (_inStory ? !UI.StoryPlayer.Playing : _speakFor <= 0f && !voice)) Speaking = null;      // sahne ya da söz bitti: sonraki sesler başkasının
            _rig.Talking = Speaking == Who && (voice || _speakFor > 0f);
            _rig.Drive = _alongOn ? _along : null;
            var p = transform.localPosition;
            _rig.Fly = _flyer && _fly != Fly.Home && p.y > Ground(p.x, p.z) + 0.12f ? 1f : 0f;
            var bob = Who == "pus" ? Mathf.Sin((_t + _seed) * 0.9f) * 0.18f : 0f;
            _model.localPosition = _modelBase + Vector3.up * bob;
        }

        /// <summary>
        /// Mavi yol arkadaşı (Oguz, 23 Aralık 2026): Okti yürürken yanında yürür, Okti hızlanınca ya da havalanınca kanat çırpıp yetişir,
        /// durunca yanına konar. Kurallar Logic/Island/Companion.
        /// </summary>
        private void UpdateAlong(float dt)
        {
            var pp = transform.parent.InverseTransformPoint(_pet.position); var cur = transform.localPosition;
            _lead = _leadTo.HasValue && (_leadTo.Value - new Vector2(pp.x, pp.z)).magnitude > 2.5f ? (_leadTo.Value - new Vector2(pp.x, pp.z)).normalized : Vector2.zero;
            if (!_alongOn)
            {
                _alongOn = true; _groundOf ??= Ground;
                _along.Place(cur.x, cur.y, cur.z, _yaw, cur.y > Ground(cur.x, cur.z) + 0.15f);
            }
            var f = transform.parent.InverseTransformDirection(_pet.forward);
            // Okti çok uzağa ışınlandıysa (tekne, harita) arkasından, gökten gelir
            if (new Vector2(pp.x - cur.x, pp.z - cur.z).magnitude > 40f) { var b = pp - new Vector3(f.x, 0f, f.z).normalized * 9f; _along.Place(b.x, pp.y + 4f, b.z, _yaw, true); }
            _along.Tick(dt, new Logic.Island.Companion.Leader { X = pp.x, Y = Mathf.Max(0f, pp.y), Z = pp.z, Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Speed = _petSpeed, LeadX = _lead.x, LeadZ = _lead.y, OffGround = PetOffGround != null && PetOffGround() }, _groundOf, Walkable);
            transform.localPosition = new Vector3(_along.X, _along.Y, _along.Z);
        }

        /// <summary>Kanat çırpma: uçarken hızlı (≈3 kez/sn), süzülürken daha yavaş ve geniş; yerde arada bir küçük kanat silkme.</summary>
        private void Flap(float dt)
        {
            if (_wingL == null && _wingR == null) return;
            var flying = _fly == Fly.Guide || _fly == Fly.Back || _fly == Fly.Hover || (_fly == Fly.Land && transform.localPosition.y > Ground(transform.localPosition.x, transform.localPosition.z) + 0.3f);
            _flap = Mathf.MoveTowards(_flap, flying ? 1f : 0f, dt * 3f);
            var speed = _fly == Fly.Hover ? 13f : 19f;
            var a = _flap * (Mathf.Sin(_t * speed) * 0.5f + 0.5f) * 62f;
            if (!flying && _flap < 0.01f) a = Mathf.Max(0f, Mathf.Sin(_t * 9f)) * (Mathf.Repeat(_t + _seed, 6f) < 0.7f ? 14f : 0f);   // yerde kanat silkme
            if (_wingL != null) _wingL.localRotation = _wingL0 * Quaternion.AngleAxis(a * WingSign, WingAxis);
            if (_wingR != null) _wingR.localRotation = _wingR0 * Quaternion.AngleAxis(-a * WingSign, WingAxis);
        }

        /// <summary>Kanadı dışarı/yukarı açan yerel eksen ve yön (res_mavi kanat dönme noktası omuzda).</summary>
        public static Vector3 WingAxis = Vector3.up;   // art/meshy/scripts/split_wings.py: dönme noktası omuzda, yerel Y çevresinde sol +, sağ − açar
        public static float WingSign = 1f;

        private static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (var i = 0; i < t.childCount; i++) { var r = Deep(t.GetChild(i), name); if (r != null) return r; }
            return null;
        }

        private Vector3? _walkTo;
        private bool _goHome;

        /// <summary>Kıskaç Okti'nin yanında yürür (Follow); bırakılınca evine yürür, varınca durur.</summary>
        private void UpdateFollow(float dt)
        {
            Vector3? goal = null;
            var cur = transform.localPosition;
            if (_follow != null)
            {
                var pp = transform.parent.InverseTransformPoint(_follow.position);
                var fwd = transform.parent.InverseTransformDirection(_follow.forward); fwd.y = 0f;
                fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
                var side = new Vector3(fwd.z, 0f, -fwd.x);                    // Okti'nin sağı
                var want = pp + side * 1.5f - fwd * 0.4f;
                if (new Vector2(want.x - cur.x, want.z - cur.z).magnitude > 0.6f) goal = want;
            }
            else if (_goHome || _walkTo.HasValue) { if (new Vector2(_home.x - cur.x, _home.z - cur.z).magnitude > 0.3f) goal = _home; else _goHome = false; }
            _walkTo = goal;
            if (!goal.HasValue) return;
            var g = goal.Value;
            var d = new Vector2(g.x - cur.x, g.z - cur.z);
            var sp = Mathf.Clamp(d.magnitude * 2.2f, 1.2f, 4.6f);
            var step = Vector2.ClampMagnitude(d, sp * dt);
            var nx = cur.x + step.x; var nz = cur.z + step.y;
            transform.localPosition = new Vector3(nx, _ground != null ? _ground(nx, nz) : cur.y, nz);
            _walkPhase += dt * sp * 4.5f;
        }


        /// <summary>Okti'nin yatay hızı (yumuşatılmış); ışınlanma sayılmaz.</summary>
        private void WatchPet(float dt)
        {
            if (_rig == null || _pet == null || dt <= 0f) return;
            var pp = transform.parent.InverseTransformPoint(_pet.position);
            if (!_petKnown) { _petKnown = true; _petLast = pp; _petSpeed = 0f; }
            var d = pp - _petLast; _petLast = pp; var v = new Vector2(d.x, d.z).magnitude / dt;
            if (v < 25f) _petSpeed += (v - _petSpeed) * (1f - Mathf.Exp(-12f * dt));
        }

        private void UpdateFly(float dt)
        {
            WatchPet(dt);
            if (_rig != null && _fly == Fly.Hover && _pet != null && (_hoverFor -= dt) > 0f) { UpdateAlong(dt); return; }
            if (_alongOn) { _alongOn = false; if (_fly == Fly.Hover) _fly = Fly.Back; }
            var cur = transform.localPosition;
            switch (_fly)
            {
                case Fly.Guide:
                {
                    var g = _guideAt; g.y = Ground(g.x, g.z) + 2.6f;
                    if (_rig != null)
                    {
                        // vardığı yerde Okti beklerken konar ve ona bakar; Okti yürüyünce yeniden kalkar
                        var near = new Vector2(g.x - cur.x, g.z - cur.z).magnitude;
                        _guideStill = _petSpeed > 0.4f || near > 1.6f ? 0f : near < 0.6f && _petSpeed < 0.15f ? _guideStill + dt : _guideStill;
                        g.y = Ground(g.x, g.z) + 1.9f;
                        if (_guideStill > 1f && (Walkable == null || Walkable(cur.x, cur.z))) { g = cur; g.y = Ground(cur.x, cur.z); }
                    }
                    transform.localPosition = Vector3.MoveTowards(cur, g, dt * 7f);
                    break;
                }
                case Fly.Hover:
                {
                    if (_pet == null || (_hoverFor -= dt) <= 0f) { _fly = Fly.Back; break; }
                    var pp = transform.parent.InverseTransformPoint(_pet.position);
                    var right = _cam != null ? transform.parent.InverseTransformDirection(_cam.transform.right) : Vector3.right;
                    right.y = 0f; right = right.sqrMagnitude > 0.01f ? right.normalized : Vector3.right;
                    var back = _cam != null ? transform.parent.InverseTransformDirection(-_cam.transform.forward) : Vector3.back;
                    back.y = 0f; back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back;
                    var g = pp + right * 1.0f - back * 0.15f + Vector3.up * (_petTop + 0.35f);   // GB20-4: Okti'nin yanında, kameraya yaklaşmaz (kocaman görünüyordu)
                    transform.localPosition = Vector3.Lerp(cur, g, 1f - Mathf.Exp(-4f * dt));
                    // Okti'nin baktığı yöne bakar (birlikte gidiyorlar)
                    var f = transform.parent.InverseTransformDirection(_pet.forward);
                    if (new Vector2(f.x, f.z).sqrMagnitude > 0.01f) _homeYawOverride = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                    break;
                }
                case Fly.Land:
                {
                    var g = _target; g.y = Ground(g.x, g.z) + 0.05f;
                    transform.localPosition = Vector3.MoveTowards(cur, g, dt * 5f);
                    if (Vector3.Distance(transform.localPosition, g) < 0.05f && (_landFor -= dt) <= 0f) _fly = Fly.Back;
                    break;
                }
                case Fly.Back:
                {
                    // eve yüksekten dön, son metrede alçal
                    var h = _home;
                    var flat = new Vector2(h.x - cur.x, h.z - cur.z).magnitude;
                    var g = flat > 1.2f ? new Vector3(h.x, Ground(h.x, h.z) + 2.6f, h.z) : h;
                    transform.localPosition = Vector3.MoveTowards(cur, g, dt * 7f);
                    if (Vector3.Distance(transform.localPosition, h) < 0.05f) { transform.localPosition = h; _fly = Fly.Home; }
                    break;
                }
            }
        }

        /// <summary>Yere kök salmış adalı (konuşan palmiyeler Pıtır, Hışır): Okti'ye dönmez, zıplamaz, sallanır.</summary>
        private bool Rooted => Who == "pitir" || Who == "hisir";

        private float Ground(float x, float z) => _ground != null ? Mathf.Max(0f, _ground(x, z)) : 0f;
    }
}
