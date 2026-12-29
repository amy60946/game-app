using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Büyük ada (v6) süsleri 24 m'lik hücrelere ayrılır; kameradan uzak hücreler kapatılır (iPhone üçgen/çizim bütçesi).
    /// Kuşbakışında yarıçap büyür (bütün ada görünür, uzaktan bakıldığı için ayrıntı az fark edilir).
    /// </summary>
    public sealed class PropCuller : MonoBehaviour
    {
        public const float CellSize = 24f;
        /// <summary>Görünür yarıçap (m). MapScreen kuşbakışında büyütür.</summary>
        public static float Radius = 95f;
        private readonly Dictionary<long, Transform> _cells = new Dictionary<long, Transform>();
        private readonly Dictionary<Transform, FarCell> _far = new Dictionary<Transform, FarCell>();
        private readonly Queue<FarCell> _bake = new Queue<FarCell>();
        private float _t;

        private void OnDestroy() { foreach (var f in _far.Values) f.Dispose(); }

        public Transform Cell(Transform parent, float x, float z)
        {
            var ci = Mathf.FloorToInt(x / CellSize); var cj = Mathf.FloorToInt(z / CellSize);
            var key = ((long)ci << 32) ^ (uint)cj;
            if (_cells.TryGetValue(key, out var c)) return c;
            c = new GameObject("cell_" + ci + "_" + cj).transform;
            c.SetParent(parent, false);
            c.localPosition = new Vector3((ci + 0.5f) * CellSize, 0f, (cj + 0.5f) * CellSize);
            _cells[key] = c; _far[c] = new FarCell(c);
            return c;
        }

        private void Update()
        {
            if (_bake.Count > 0) _bake.Dequeue().Bake();      // karede bir hücre: açılışta takılma olmasın
            _t -= Time.unscaledDeltaTime;
            if (_t > 0f) return;
            _t = 0.25f;
            var cam = Camera.main;
            if (cam == null) return;
            var p = transform.InverseTransformPoint(cam.transform.position);
            var f = transform.InverseTransformDirection(cam.transform.forward);
            var look = new Vector2(p.x + f.x * 30f, p.z + f.z * 30f);   // önü (bakılan yer) merkez: arkadaki hücreler daha erken kapanır
            var r2 = Radius * Radius; var tan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            foreach (var c in _cells.Values)
            {
                var lp = c.localPosition;
                var on = (new Vector2(lp.x, lp.z) - look).sqrMagnitude < r2;
                if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
                if (on && _far[c].Tick(p, tan, QualitySettings.lodBias) && _bake.Count < 64 && !_bake.Contains(_far[c])) _bake.Enqueue(_far[c]);
            }
        }
    }

    /// <summary>
    /// Kamera önünü açık tutar (geri bildirim 11, 22 Ekim 2026: patikada ağaçlar görüşü kapatıyordu): kamerayla pet arasındaki
    /// çizgiye giren ağaç/iri kaya titreşimli soldurmayla (Pofi/Toon _Fade) yumuşakça kaybolur, çizgiden çıkınca geri gelir.
    /// Soldurma yalnız o anda değişen nesnelerde MaterialPropertyBlock ile; tam görünürken blok kaldırılır (SRP toplu çizimi bozulmaz).
    /// </summary>
    public sealed class CameraClear : MonoBehaviour
    {
        private sealed class Entry { public Renderer[] R; public Vector2 C, Foot; public float Rad, Y0, Y1, Fade = 1f, Target = 1f, Min; public bool Rooted, Tinted, Film; public Vector4[] Parts; }
        private const float Cell = 8f;
        private readonly Dictionary<long, List<Entry>> _grid = new Dictionary<long, List<Entry>>();
        private readonly List<Entry> _active = new List<Entry>();
        private MapWorld _world;
        private MaterialPropertyBlock _mpb;
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        /// <summary>Solan ağaçların ayak noktası (x, z) ve görünürlüğü: kökleri de onlarla solar (World/TreeRoots tek ağdır, kendi başına gizlenemez).</summary>
        private static readonly int RootsId = Shader.PropertyToID("_PofiRootFade");
        private readonly Vector4[] _roots = new Vector4[16];
        private int _rootCount;

        /// <summary>Film kesmesi: kamera yer değiştirince soldurma beklemez (yarı solmuş yaprak karakterin üstünde noktalı görünüyordu). Kalan kare sayısı.</summary>
        public static int Cuts;
        /// <summary>Filmde bakılan nokta (dünya): soldurma Okti'ye değil buraya göre; yapılar saydamlaşmaz (fener konuşulurken görünmez oluyordu). Null = oyun.</summary>
        public static Vector3? Focus;
        /// <summary>Filmde kadrajdaki oyuncuların yüzleri (dünya): kamerayla aralarına giren ağaç da solar.</summary>
        public static readonly List<Vector3> Faces = new List<Vector3>();

        private void OnDestroy() { PushRoots(0); Focus = null; Faces.Clear(); }

        private void PushRoots(int count)
        {
            if (count == 0 && _rootCount == 0) return;
            for (var i = count; i < _roots.Length; i++) _roots[i] = new Vector4(1e6f, 1e6f, 1f, 0f);
            _rootCount = count;
            Shader.SetGlobalVectorArray(RootsId, _roots);
        }

        public void Init(MapWorld world) { _world = world; _mpb = new MaterialPropertyBlock(); }

        /// <summary>Kamera önüne girince solacak nesne. <paramref name="min"/>: en az görünürlük (ağaç 0 = tam kaybolur;
        /// yapı 0,3 = yarı saydam kalır, GB20-4: kamera eve girmek yerine ev solar, Diablo/Roblox Invisicam yöntemi).
        /// <paramref name="film"/>: yalnız filmde solar (alçak kaya: oyunda kamera üstünden bakar, filmde göz hizasındaki kameranın önünü kapatır).</summary>
        public void Add(Transform t, float min = 0f, bool rooted = false, bool film = false)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            var e = new Entry { R = rs, Rooted = rooted, Film = film, Foot = new Vector2(t.position.x, t.position.z), C = new Vector2(b.center.x, b.center.z), Rad = Mathf.Max(b.extents.x, b.extents.z) * 0.8f, Y0 = b.min.y, Y1 = b.max.y, Min = min };
            var key = Key(Mathf.FloorToInt(e.C.x / Cell), Mathf.FloorToInt(e.C.y / Cell));
            if (!_grid.TryGetValue(key, out var l)) _grid[key] = l = new List<Entry>();
            l.Add(e);
        }

        /// <summary>Avlusuna girilen geniş yapı (tapınak): tek ağdır ama önü kapatan yalnız yüksek parçalarıdır (köşk, salonlar).
        /// Parça = merkez x, z (dünya), yarıçap, yükseklik. 26 Aralık 2026: tapınağın arkasındaki yolda köşkün çatısı ekranı kaplıyordu.</summary>
        public void AddParts(Transform t, float min, params Vector4[] parts)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
            var e = new Entry { R = rs, Foot = new Vector2(t.position.x, t.position.z), Y0 = t.position.y, Min = min, Parts = parts };
            foreach (var p in parts)
            {
                var key = Key(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));
                if (!_grid.TryGetValue(key, out var l)) _grid[key] = l = new List<Entry>();
                if (!l.Contains(e)) l.Add(e);
            }
        }

        private static long Key(int i, int j) => ((long)i << 32) ^ (uint)j;

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || _world == null || _world.Walker == null) return;
            var a = cam.transform.position;
            var b = Focus ?? _world.Walker.transform.position + Vector3.up * 0.9f;
            // çizgi yakınındaki hücreler: hedefe yeni giren nesneler aday
            var mn = Vector2.Min(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) - Vector2.one * 6f;
            var mx = Vector2.Max(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) + Vector2.one * 6f;
            foreach (var f in Faces) { mn = Vector2.Min(mn, new Vector2(f.x, f.z) - Vector2.one * 3f); mx = Vector2.Max(mx, new Vector2(f.x, f.z) + Vector2.one * 3f); }
            foreach (var e in _active) e.Target = 1f;
            var near = (a - b).sqrMagnitude < 30f * 30f;                       // kuşbakışında (uzak kamera) soldurma yok
            if (near)
            for (var i = Mathf.FloorToInt(mn.x / Cell); i <= Mathf.FloorToInt(mx.x / Cell); i++)
            for (var j = Mathf.FloorToInt(mn.y / Cell); j <= Mathf.FloorToInt(mx.y / Cell); j++)
            {
                if (!_grid.TryGetValue(Key(i, j), out var l)) continue;
                foreach (var e in l)
                {
                    if (e.R[0] == null || !e.R[0].gameObject.activeInHierarchy) continue;   // yeniden kurulan bölgenin eski parçası
                    if (e.Film && !Focus.HasValue || Focus.HasValue && e.Min > 0f || !Blocks(e, a, b) && !HidesFace(e, a)) continue;
                    e.Target = e.Min > 0f && Inside(e, a) ? 0f : e.Min;   // ağaç tam kaybolur (0,15 bırakınca yaprak kartları noktalı karo gibi kalıyordu); kamera yapının içindeyse yapı da (28 Aralık 2026)
                    if (!_active.Contains(e)) { e.Tinted = e.R[0].HasPropertyBlock(); _active.Add(e); }      // kilitli yapının sönük rengi de bu blokta durur
                }
            }
            var k = 1f - Mathf.Exp(-9f * Time.deltaTime);
            var roots = 0;
            for (var n = _active.Count - 1; n >= 0; n--)
            {
                var e = _active[n];
                e.Fade = Cuts > 0 || Mathf.Abs(e.Fade - e.Target) < 0.01f ? e.Target : Mathf.Lerp(e.Fade, e.Target, k);
                if (e.Fade >= 0.999f)
                {
                    foreach (var r in e.R) if (r != null) { if (e.Tinted) Put(r, 1f); else r.SetPropertyBlock(null); }
                    _active.RemoveAt(n);
                    continue;
                }
                foreach (var r in e.R) if (r != null) Put(r, e.Fade);
                if (e.Rooted && roots < _roots.Length) _roots[roots++] = new Vector4(e.Foot.x, e.Foot.y, e.Fade, 1f);
            }
            PushRoots(roots);
            if (Cuts > 0) Cuts--;
        }

        /// <summary>Kamera yapının içinde ya da duvarına üç adımdan yakın: yarı saydam duvar ekranın yarısını noktalarla kaplar, tam kalkar.</summary>
        private static bool Inside(Entry e, Vector3 a) => e.Parts == null && a.y > e.Y0 && a.y < e.Y1 + 1f && new Vector2(a.x - e.C.x, a.z - e.C.y).sqrMagnitude < (e.Rad + 3f) * (e.Rad + 3f);

        private void Put(Renderer r, float fade) { r.GetPropertyBlock(_mpb); _mpb.SetFloat(FadeId, fade); r.SetPropertyBlock(_mpb); }

        private static bool HidesFace(Entry e, Vector3 a) { foreach (var f in Faces) if (Blocks(e, a, f)) return true; return false; }

        /// <summary>Kamera–pet doğru parçası nesnenin dikey silindirinden (taban–tepe, yarıçap) geçiyor mu? Parçanın silindir
        /// içindeki bütün aralığı denenir (GB19 çekimi: tacı petin üstüne taşan ağaçta en yakın nokta pet hizasında kalıyor,
        /// kameraya yakın kısım tacı kesse de solmuyordu). Petin hemen yanı (son %8) sayılmaz: yanındaki çalı yerinde kalır.</summary>
        private static bool Blocks(Entry e, Vector3 a, Vector3 b)
        {
            // göz hizasındaki küçük şey (fener, bayrak): gövdenin ortasına giden çizgiye değmese de yüzün yarısını kapatır
            if (e.Parts == null && e.Rad < 0.6f) return Blocks(e.C, e.Rad + 0.3f, e.Y0 - 0.2f, e.Y1 + 0.2f, e.Min, a, b) || Blocks(e.C, e.Rad + 0.3f, e.Y0 - 0.2f, e.Y1 + 0.2f, e.Min, a, b + Vector3.up * 0.5f);
            if (e.Parts == null) return Blocks(e.C, e.Rad, e.Y0, e.Y1, e.Min, a, b);
            foreach (var p in e.Parts) if (Blocks(new Vector2(p.x, p.y), p.z, e.Y0, e.Y0 + p.w, e.Min, a, b)) return true;
            return false;
        }

        private static bool Blocks(Vector2 c, float rad, float y0, float y1, float min, Vector3 a, Vector3 b)
        {
            var a2 = new Vector2(a.x, a.z);
            var ab = new Vector2(b.x - a.x, b.z - a.z); var l2 = ab.sqrMagnitude;
            // kamera ağacın dallarının içindeyse (göz hizası kamerada sık olur) ekranı kaplayan kesik dallar da kalkar
            if (min <= 0f && a.y > y0 && a.y < y1 && (a2 - c).magnitude < rad * 1.25f + 0.3f) return true;
            if (l2 < 1e-4f) return false;
            var r = rad + 0.35f;
            var f = a2 - c;
            var bq = Vector2.Dot(f, ab); var cq = f.sqrMagnitude - r * r;
            var disc = bq * bq - l2 * cq;
            if (disc < 0f) return false;
            var s = Mathf.Sqrt(disc);
            var t0 = Mathf.Max(0f, (-bq - s) / l2); var t1 = Mathf.Min(0.92f, (-bq + s) / l2);
            if (t0 > t1) return false;
            var yHi = Mathf.Lerp(a.y, b.y, t0); var yLo = Mathf.Lerp(a.y, b.y, t1);
            if (yHi < yLo) { var q = yHi; yHi = yLo; yLo = q; }
            return yHi > y0 + 0.2f && yLo < y1;
        }
    }

    /// <summary>Kıyı yengeci (madde 10, kullanıcı): pet yaklaşınca yan yan denize koşar ve kaybolur; pet uzaklaşınca bir süre sonra yerine döner.</summary>
    public sealed class CrabFlee : MonoBehaviour
    {
        private MapWorld _world;
        private Vector3 _home;
        private Vector2 _dir;
        private float _hidden, _scuttle, _wanderT = 3f;
        private Vector3 _wanderTo;
        private bool _wandering;
        private enum State { Idle, Flee, Gone }
        private State _state;

        public void Init(MapWorld world) { _world = world; _home = transform.localPosition; CrabLegs.Attach(transform); }

        /// <summary>Kaçarken bacaklar (CrabLegs) hızlanır, gözler yatar, kıskaçlar havaya kalkar.</summary>
        public bool Fleeing => _state == State.Flee;

        /// <summary>Dokununca (O4): dokunulan yerden uzağa, denize doğru kaçar.</summary>
        public void Scare(Vector2 from)
        {
            if (_state != State.Idle || _world == null) return;
            var parent = transform.parent;
            var wpos = parent != null ? parent.localPosition + transform.localPosition : transform.localPosition;
            var me = new Vector2(wpos.x, wpos.z);
            var away = me - from; if (away.sqrMagnitude < 0.01f) away = Random.insideUnitCircle;
            var e = 1.5f;
            var grad = new Vector2(_world.Terrain.Height(me.x + e, me.y) - _world.Terrain.Height(me.x - e, me.y),
                                   _world.Terrain.Height(me.x, me.y + e) - _world.Terrain.Height(me.x, me.y - e));
            _dir = (away.normalized - grad.normalized).normalized;
            if (_dir.sqrMagnitude < 0.01f) _dir = away.normalized;
            _state = State.Flee;
            GetComponent<CrabLegs>()?.Snap();
            Audio.Sfx.Play(Audio.SfxKind.Pop);
        }

        private void Update()
        {
            if (_world == null || _world.Walker == null) return;
            var parent = transform.parent;
            var wpos = parent != null ? parent.localPosition + transform.localPosition : transform.localPosition;
            var me = new Vector2(wpos.x, wpos.z);
            var pet = _world.Walker.Position;
            var dist = Vector2.Distance(me, pet);
            switch (_state)
            {
                case State.Idle:
                    // ara sıra yerinde kıpırdar; 4–9 sn'de bir evinin çevresinde birkaç adım yan yürür (bacaklar CrabLegs ile adım atar)
                    _scuttle += Time.deltaTime;
                    transform.localRotation = Quaternion.Euler(0f, transform.localEulerAngles.y + Mathf.Sin(_scuttle * 3f) * 0.3f, 0f);
                    if (!_wandering && (_wanderT -= Time.deltaTime) <= 0f)
                    {
                        var sideDir = transform.localRotation * Vector3.right;
                        _wanderTo = _home + sideDir * (Random.value < 0.5f ? -1f : 1f) * Random.Range(0.25f, 0.6f);
                        _wanderTo.y = _home.y;
                        _wandering = true;
                    }
                    if (_wandering)
                    {
                        var lp0 = transform.localPosition;
                        var to = new Vector3(_wanderTo.x, lp0.y, _wanderTo.z);
                        var nxt = Vector3.MoveTowards(lp0, to, 0.7f * Time.deltaTime);
                        var py0 = parent != null ? parent.localPosition : Vector3.zero;
                        nxt.y = _world.Terrain.Height(nxt.x + py0.x, nxt.z + py0.z) + 0.04f - py0.y;
                        transform.localPosition = nxt;
                        if ((new Vector2(nxt.x - to.x, nxt.z - to.z)).sqrMagnitude < 0.0004f) { _wandering = false; _wanderT = Random.Range(4f, 9f); }
                    }
                    if (dist < 3.5f)
                    {
                        // denize doğru: araziyi alçalan yöne, petten uzağa
                        var away = (me - pet).normalized;
                        var e = 1.5f;
                        var grad = new Vector2(_world.Terrain.Height(me.x + e, me.y) - _world.Terrain.Height(me.x - e, me.y),
                                               _world.Terrain.Height(me.x, me.y + e) - _world.Terrain.Height(me.x, me.y - e));
                        _dir = (away - grad.normalized * 1.5f).normalized;
                        if (_dir.sqrMagnitude < 0.01f) _dir = away;
                        _state = State.Flee;
                    }
                    break;
                case State.Flee:
                    var step = _dir * 2.4f * Time.deltaTime;
                    me += step;
                    var h = _world.Terrain.Height(me.x, me.y);
                    transform.localPosition += new Vector3(step.x, 0f, step.y);
                    var lp = transform.localPosition;
                    var py = parent != null ? parent.localPosition.y : 0f;
                    transform.localPosition = new Vector3(lp.x, h + 0.04f - py, lp.z);
                    // yengeç yan yürür: gövde yönü hareket yönüne dik
                    var yaw = Mathf.Atan2(_dir.x, _dir.y) * Mathf.Rad2Deg + 90f;
                    transform.localRotation = Quaternion.Euler(0f, yaw, Mathf.Sin(Time.time * 40f) * 4f);
                    if (h < -0.05f || Vector2.Distance(me, pet) > 14f)
                    {
                        _state = State.Gone; _hidden = 0f;
                        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
                    }
                    break;
                case State.Gone:
                    _hidden += Time.deltaTime;
                    if (_hidden > 25f && dist > 12f)
                    {
                        transform.localPosition = _home;
                        _wandering = false; _wanderT = Random.Range(3f, 7f);
                        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
                        _state = State.Idle;
                    }
                    break;
            }
        }
    }

    /// <summary>
    /// Yengeç v2'nin canlı parçaları (26 Ekim 2026, kullanıcı: "hareket eden yengeçler daha gerçekçi"; art/code3d/crab_v2.py):
    /// modelde ayrı nesne olan 8 bacak (leg_a0..3, leg_b0..3), 2 kıskaç (claw_a/b), oynar parmaklar (finger_a/b, burada kıskaca bağlanır)
    /// ve göz sapları (eye_a/b) eklem yerlerinden döndürülür. Yürürken dörtlü adım (çapraz bacak grupları sırayla kalkar), dururken
    /// ara sıra bacak tıklatma, kıskaç sallama/açıp kapama, göz seğirmesi; kaçarken gözler yatar, kıskaçlar havaya kalkar.
    /// Eksenler kök yengeçe göre bir kez hesaplanır (Blender → FBX → Unity eksen çevirisinden bağımsız).
    /// </summary>
    public sealed class CrabLegs : MonoBehaviour
    {
        private struct Limb { public Transform T; public Quaternion Rest; public Vector3 Up, Lift; public float Phase; public int Kind; }
        private Limb[] _limbs;
        private Vector3 _last;
        private float _speed, _gait, _t, _show, _snap;
        private CrabFlee _flee;

        public static void Attach(Transform root)
        {
            if (root == null || root.GetComponent<CrabLegs>() != null) return;
            root.gameObject.AddComponent<CrabLegs>();
        }

        /// <summary>Dokunulunca / ürkünce kıskaçlar şak diye açılıp kapanır.</summary>
        public void Snap() => _snap = 1f;

        private void Start()
        {
            _flee = GetComponent<CrabFlee>();
            Transform body = null;
            var all = GetComponentsInChildren<Transform>(true);
            foreach (var t in all) if (t.name == "body") body = t;
            if (body == null) { enabled = false; return; }   // eski tek parça model: oynatacak parça yok
            foreach (var t in all)
                if (t.name.StartsWith("finger_"))
                    foreach (var c in all) if (c.name == "claw_" + t.name.Substring(7)) { t.SetParent(c, true); break; }
            var list = new List<Limb>();
            foreach (var t in all)
            {
                var n = t.name;
                var kind = n.StartsWith("leg_") ? 0 : n.StartsWith("claw_") ? 1 : n.StartsWith("finger_") ? 2 : n.StartsWith("eye_") ? 3 : -1;
                if (kind < 0) continue;
                var p = t.parent;
                var up = p.InverseTransformDirection(transform.up).normalized;
                var origin = kind == 2 ? Vector3.zero : p.InverseTransformPoint(body.position);   // parmak: kıskacın orijininden menteşeye
                var outward = Vector3.ProjectOnPlane(t.localPosition - origin, up);
                if (outward.sqrMagnitude < 1e-8f) outward = Vector3.Cross(up, Vector3.right);
                outward.Normalize();
                var lift = Vector3.Cross(up, outward).normalized;
                // pozitif açı uzvu kaldırsın (yönü eksen çevirisinden bağımsız sına)
                if (Vector3.Dot(Quaternion.AngleAxis(10f, lift) * outward, up) < 0f) lift = -lift;
                var side = n.Length > 0 && n[n.Length - (kind == 0 ? 2 : 1)] == 'a' ? 0 : 1;
                var idx = kind == 0 ? n[n.Length - 1] - '0' : 0;
                var phase = kind == 0 ? ((idx + side) % 2) * Mathf.PI : side * 1.7f;
                list.Add(new Limb { T = t, Rest = t.localRotation, Up = up, Lift = lift, Phase = phase + (kind == 0 ? idx * 0.15f : 0f), Kind = kind });
            }
            _limbs = list.ToArray();
            _last = transform.position;
            _t = Random.value * 10f;
        }

        private void Update()
        {
            if (_limbs == null) return;
            var dt = Time.deltaTime;
            if (dt <= 0f) return;
            _t += dt;
            var pos = transform.position;
            var v = (pos - _last).magnitude / dt / Mathf.Max(0.01f, transform.lossyScale.y);   // yengeç boyuna göre (yavru da aynı adımla)
            _last = pos;
            _speed = Mathf.Lerp(_speed, Mathf.Min(v, 30f), 1f - Mathf.Exp(-8f * dt));
            var moving = _speed > 0.4f;
            var flee = (_flee != null && _flee.Fleeing) || _speed > 6f;
            _gait += dt * (moving ? Mathf.Clamp(6f + _speed * 0.9f, 6f, 22f) : 0f);
            _show = Mathf.Max(0f, _show - dt);
            if (!moving && _show <= 0f && Random.value < dt * 0.12f) _show = 1.6f;   // ara sıra kıskaçlarını kaldırıp sallar
            _snap = Mathf.Max(0f, _snap - dt * 3f);
            foreach (var l in _limbs)
            {
                float lift = 0f, swing = 0f;
                switch (l.Kind)
                {
                    case 0:   // bacak
                        if (moving) { var g = _gait + l.Phase; lift = Mathf.Max(0f, Mathf.Sin(g)) * 26f; swing = Mathf.Cos(g) * 14f; }
                        else lift = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(_t * 2.1f + l.Phase * 3.1f)), 12f) * 9f;   // tık tık
                        break;
                    case 1:   // kıskaç
                        lift = flee ? 24f : _show > 0f ? Mathf.Sin(Mathf.Clamp01(_show / 1.6f) * Mathf.PI) * 30f + Mathf.Sin(_t * 9f + l.Phase) * 5f
                                                       : (Mathf.Sin(_t * 0.8f + l.Phase) * 0.5f + 0.5f) * 8f;
                        swing = Mathf.Sin(_t * 0.6f + l.Phase) * 5f;
                        break;
                    case 2:   // oynar parmak: açıp kapar
                        var open = Mathf.Sin(_t * 1.6f + l.Phase) > 0.55f || _show > 0f ? 20f : 3f;
                        lift = Mathf.Max(open, _snap * 28f);
                        break;
                    case 3:   // göz sapı: seğirir, kaçarken yatar
                        lift = flee ? -38f : Mathf.Sin(_t * 2.7f + l.Phase) * 3f + (Mathf.Sin(_t * 0.37f + l.Phase) > 0.97f ? -20f : 0f);
                        swing = Mathf.Sin(_t * 1.3f + l.Phase) * 6f;
                        break;
                }
                l.T.localRotation = Quaternion.AngleAxis(lift, l.Lift) * Quaternion.AngleAxis(swing, l.Up) * l.Rest;
            }
        }
    }

}
