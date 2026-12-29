using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Core;
using Pofi.Logic.App;
using Pofi.Logic.Economy;
using Pofi.Logic.Profile;
using Pofi.Logic.Progression;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// 3B yer oyunlarının ortak tabanı (22 Aralık 2026; Fener Nöbeti, Kristal Işığı, Mercan Koyu). Gezegen Koşusu'nun kalıbı: dünya kendi
    /// kökünde, Stage kamerası kullanılır; giriş kartı (tek sesli cümle), üst gösterge, yıldızlı sonuç + bilgi kartı, çıkışta gök/ışık geri
    /// alınır. Oyun kuralları Pofi.Logic'te; alt sınıf yalnız dünyayı kurar ve her karede adımı çizer.
    /// </summary>
    public abstract class GameScreen3D : ScreenBase
    {
        public static GameScreen3D Current { get; private set; }
        /// <summary>Çekimler ve denetim: oyunu otomatik oyuncu oynar.</summary>
        public static bool DebugAuto;

        /// <summary>Metin ve sayaç öneki: "beam" → mg.beam.title, beam_played …</summary>
        protected abstract string Id { get; }
        protected abstract Vector3 Origin { get; }
        protected abstract void BuildWorld();
        protected abstract void Restart();
        protected abstract void Tick(float dt);

        protected Transform Root3;
        protected RectTransform Hud;
        protected SpeechBubble Say;
        protected bool Playing;
        protected Camera Cam => App.Stage.Camera;
        protected int Played => App.State.Counters.Total(Id + "_played");
        protected AgeBand Band => App.Session.AgeBand;
        protected float Aspect => Mathf.Max(0.5f, (float)Screen.width / Mathf.Max(1, Screen.height));

        private readonly List<UnityEngine.Object> _owned = new List<UnityEngine.Object>(), _run = new List<UnityEngine.Object>(); private bool _perRun;
        private readonly List<(Light L, Quaternion Rot, Color Col, float Int)> _lights = new List<(Light, Quaternion, Color, float)>();
        private Color _ambSky, _ambEq, _ambGround;
        private bool _musicLow;
        private float _lastTouch = -9f;
        private int _finger = -1; private bool _late;      // yeni basan parmağın ilk karesi henüz verilmedi
        private bool _mouse, _restored;
        private readonly Dictionary<Color, Material> _fallbacks = new Dictionary<Color, Material>();
        private Coroutine _reveal;
        private XpResult _earned;

        protected override void Build()
        {
            Current = this;
            App.Stage.SetPetVisible(false);
            App.Stage.AllowDrag = false;
            Audio.Music.Scene(true); _musicLow = true;
            _ambSky = RenderSettings.ambientSkyColor; _ambEq = RenderSettings.ambientEquatorColor; _ambGround = RenderSettings.ambientGroundColor;
            foreach (var l in App.Stage.GetComponentsInChildren<Light>()) _lights.Add((l, l.transform.rotation, l.color, l.intensity));
            Root3 = new GameObject(Id + "World").transform;
            Root3.position = Origin;
            BuildWorld();
            Restart();
            Intro();
        }

        /// <summary>Ortak sahne (ışık, gök, sürükleme, müzik) ekran kapandığı anda geri verilir: OnDestroy kare sonunda, yeni ekran kurulduktan
        /// SONRA çalışır ve yeni ekranın ayarını ezerdi.</summary>
        protected virtual void OnDisable()
        {
            if (_restored) return;
            _restored = true; Playing = false;
            if (App != null && App.Stage != null)
            {
                Nature.End(App.Stage); App.Stage.SetSky(App.Theme.Sky);
                RenderSettings.ambientSkyColor = _ambSky; RenderSettings.ambientEquatorColor = _ambEq; RenderSettings.ambientGroundColor = _ambGround;
                foreach (var l in _lights) if (l.L != null) { l.L.transform.rotation = l.Rot; l.L.color = l.Col; l.L.intensity = l.Int; }
                App.Stage.AllowDrag = true;
            }
            if (_musicLow) { _musicLow = false; Audio.Music.Scene(false); }
        }

        protected virtual void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Root3 != null) { PetModels.Release(Root3); Destroy(Root3.gameObject); }
            foreach (var o in _owned) if (o != null) Destroy(o);
            foreach (var o in _run) if (o != null) Destroy(o);
        }

        private void Update()
        {
            if (Root3 == null) return;
            Tick(Mathf.Min(Time.deltaTime, 0.05f));
        }

        // ------------------------------------------------------------ dünya yardımcıları

        protected void Ambient(string sky, string equator, string ground)
        {
            RenderSettings.ambientSkyColor = Theme.Hex(sky); RenderSettings.ambientEquatorColor = Theme.Hex(equator); RenderSettings.ambientGroundColor = Theme.Hex(ground);
        }

        protected void Lamp(string name, float pitch, float yaw, Color c, float intensity)
        {
            foreach (var l in _lights)
                if (l.L != null && l.L.name == name) { l.L.transform.rotation = Quaternion.Euler(pitch, yaw, 0f); l.L.color = c; l.L.intensity = intensity; }
        }

        protected T Own<T>(T o) where T : UnityEngine.Object { (_perRun ? _run : _owned).Add(o); return o; }

        /// <summary>Dünyasını her turda yeniden kuran oyun: önceki turun ağ, doku ve malzemeleri hemen bırakılır ("Tekrar" belleği büyütmez).
        /// Hemen: saklanan başvurular aynı karede boş görünsün, yenisi üretilsin.</summary>
        protected void FreeRun() { foreach (var o in _run) if (o != null) DestroyImmediate(o); _run.Clear(); _perRun = true; }

        protected Material Mat(Color c, float smooth = 0.2f) => Own(PetModels.NewMaterial(c, smooth));

        /// <summary>Kendi gölgelendiricimiz; bulunamazsa düz renk malzeme (ekran boş kalmasın).</summary>
        protected Material ShaderMat(string shader, Color fallback)
        {
            var sh = Shader.Find(shader); NoiseMap.Ensure();
            return Own(sh != null ? new Material(sh) : PetModels.NewMaterial(fallback, 0.2f));
        }

        /// <summary>Kodla üretilmiş model (art/code3d/places); yoksa aynı yerde basit bir şekil.</summary>
        protected Transform Model(string name, Transform parent, Vector3 pos, float scale = 1f, float yaw = 0f, bool shadow = true, Color? fallback = null, float fallbackSize = 1f)
        {
            var t = RealAssets.EnvScaled(name, parent, scale, yaw);
            if (t == null)
            {
                t = new GameObject(name).transform; t.SetParent(parent, false);
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; Destroy(b.GetComponent<Collider>());
                b.SetParent(t, false); b.localScale = Vector3.one * fallbackSize * scale; b.localPosition = new Vector3(0f, fallbackSize * scale * 0.5f, 0f);
                var fc = fallback ?? new Color(0.7f, 0.7f, 0.8f);
                if (!_fallbacks.TryGetValue(fc, out var fm) || fm == null) _fallbacks[fc] = fm = Mat(fc);
                b.GetComponent<Renderer>().sharedMaterial = fm;
            }
            t.localPosition = pos;
            if (!shadow) foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return t;
        }

        protected Transform Shape(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        /// <summary>İnce yüzeyi (bez, kâğıt, şemsiye) arkadan da görünür yapar. Arka yüzün köşeleri ayrıdır: köşeler paylaşılırsa iki yüzün normalleri birbirini götürür ve yüzey simsiyah çizilir.</summary>
        protected static Mesh BothSides(Mesh m)
        {
            var v = m.vertices; var uv = m.uv; var t = m.triangles; var n = v.Length; var vv = new Vector3[n * 2]; v.CopyTo(vv, 0); v.CopyTo(vv, n); var tt = new int[t.Length * 2]; t.CopyTo(tt, 0);
            for (var i = 0; i < t.Length; i += 3) { tt[t.Length + i] = t[i] + n; tt[t.Length + i + 1] = t[i + 2] + n; tt[t.Length + i + 2] = t[i + 1] + n; }
            m.vertices = vv; if (uv.Length == n) { var uu = new Vector2[n * 2]; uv.CopyTo(uu, 0); uv.CopyTo(uu, n); m.uv = uu; } m.triangles = tt; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        /// <summary>Zemin düzlemi (iki üçgen; ayrıntı gölgelendiricide).</summary>
        protected Mesh Quad(float x0, float z0, float x1, float z1)
        {
            var m = new Mesh { name = "quad", vertices = new[] { new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }, normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up } };
            return Own(m);
        }

        /// <summary>Kesik koni kabuğu, +Z boyunca 0→1 (uv.y = boy): ışın ve ışık sütunu.</summary>
        protected Mesh Cone(float r0, float r1, int seg = 20)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            const int rows = 6;
            for (var i = 0; i <= rows; i++)
                for (var j = 0; j <= seg; j++)
                {
                    var t = i / (float)rows; var a = j / (float)seg * Mathf.PI * 2f; var r = Mathf.Lerp(r0, r1, t); var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(d * r + Vector3.forward * t); n.Add(d); uv.Add(new Vector2(j / (float)seg, t));
                }
            for (var i = 0; i < rows; i++)
                for (var j = 0; j < seg; j++)
                {
                    var a = i * (seg + 1) + j; var b = a + seg + 1;
                    tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh { name = "cone" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            return Own(m);
        }

        /// <summary>Yıldızlar tek ağda (bir çizim çağrısı): yarım küre içinde küçük, merkeze dönük ışık dörtgenleri.</summary>
        protected Transform Stars(Transform parent, int count, int seed, float radius, float spreadDeg)
        {
            var rng = new System.Random(seed); var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (var i = 0; i < count; i++)
            {
                var az = ((float)rng.NextDouble() * 2f - 1f) * spreadDeg * Mathf.Deg2Rad;
                var el = Mathf.Lerp(1.5f, 55f, Mathf.Pow((float)rng.NextDouble(), 1.3f)) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                var s = Mathf.Lerp(0.0022f, 0.0085f, (float)(rng.NextDouble() * rng.NextDouble())) * radius;
                var rt = Vector3.Cross(Vector3.up, d).normalized * s; var up = Vector3.Cross(d, rt).normalized * s;
                var b = v.Count; v.AddRange(new[] { d * radius - rt - up, d * radius - rt + up, d * radius + rt + up, d * radius + rt - up });
                uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }); tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            var m = Own(new Mesh { name = "stars" }); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            var mat = ShaderMat("Pofi/Glow", Color.white); mat.SetColor("_Color", new Color(0.9f, 0.94f, 1f)); mat.SetFloat("_Intensity", 1.1f); mat.SetFloat("_Ring", 0f);
            return Shape("Stars", parent, m, mat, Vector3.zero);
        }

        /// <summary>Okti'nin adadaki evresiyle; tutucunun önü +Z'dir (model kameraya, −Z'ye bakar biçimde gelir; içerideki dayanak onu çevirir).</summary>
        protected Transform Okti(Transform parent, out Transform pet, params string[] wear)
        {
            var holder = new GameObject("Okti").transform; holder.SetParent(parent, false);
            pet = null;
            var def = App.Data.Pet(App.State.PetId);
            if (def == null) return holder;
            var stage = App.Growth;
            var front = new GameObject("Front").transform; front.SetParent(holder, false); front.localRotation = Quaternion.Euler(0f, 180f, 0f);
            pet = PetModels.Build(def, front, stage);
            var items = App.State.Inventory.Equipped.Values.Select(App.Data.Item).Where(i => i != null && !wear.Contains(i.Id)).ToList();
            foreach (var w in wear) { var it = App.Data.Item(w); if (it != null) { items.RemoveAll(x => x.Slot == it.Slot); items.Add(it); } }
            CosmeticModels.Apply(pet, def, items, stage);
            return holder;
        }

        /// <summary>Paylaşılan malzemeyi bozmadan nesne rengi/solgunluğu (her karede çöp üretmez).</summary>
        protected sealed class Look
        {
            private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Pale = Shader.PropertyToID("_Pale");
            private readonly Renderer[] _r; private readonly MaterialPropertyBlock _b = new MaterialPropertyBlock();
            public Look(Transform t) { _r = t.GetComponentsInChildren<Renderer>(true).Where(x => x is MeshRenderer || x is SkinnedMeshRenderer).ToArray(); }
            public void Set(Color c, float pale = 0f)
            {
                _b.SetColor(BaseColor, c); _b.SetFloat(Pale, pale);
                foreach (var r in _r) if (r != null) r.SetPropertyBlock(_b);
            }
        }

        // ------------------------------------------------------------ dokunma

        /// <summary>Ekranı tutan tek parmak / fare (düğmelerin üstünde başlayan basış sayılmaz).</summary>
        protected bool Pointer(out Vector2 pos, out bool began)
        {
            began = false; pos = default;
            if (Input.touchCount > 0)
            {
                _lastTouch = Time.unscaledTime;
                // Parmak değişimi aynı karede olabilir (biri kalkarken öteki basar): bu kare "bırakıldı" sayılır, yeni parmak sonraki karede başlar
                var up = false;
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.fingerId == _finger && (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)) { _finger = -1; _late = false; up = true; }
                }
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if ((_finger < 0 || _finger == t.fingerId) && t.phase == TouchPhase.Began && !OverUi(t.fingerId)) { _finger = t.fingerId; _late = true; }
                    if (up || t.fingerId != _finger) continue;
                    began = _late; _late = false; pos = t.position; return true;
                }
                return false;
            }
            _finger = -1;
            if (Time.unscaledTime - _lastTouch < 0.6f) return false;      // dokunmanın taklit fare olayları
            if (Input.GetMouseButtonDown(0) && !OverUi(-1)) { _mouse = true; began = true; }
            if (!Input.GetMouseButton(0)) _mouse = false;
            pos = Input.mousePosition;
            return _mouse;
        }

        protected static bool OverUi(int pointer) =>
            EventSystem.current != null && (pointer >= 0 ? EventSystem.current.IsPointerOverGameObject(pointer) : EventSystem.current.IsPointerOverGameObject());

        /// <summary>Ekran noktasının oyun kökündeki yatay düzleme (y yüksekliği) düştüğü yer.</summary>
        protected bool OnPlane(Vector2 screen, float y, out Vector3 local)
        {
            var ray = Cam.ScreenPointToRay(screen); local = default;
            var dy = ray.direction.y; if (Mathf.Abs(dy) < 0.0001f) return false;
            var k = (Root3.position.y + y - ray.origin.y) / dy; if (k <= 0f) return false;
            local = ray.origin + ray.direction * k - Root3.position;
            return true;
        }

        /// <summary>Dünya noktasının tuval çapası (0..1): el ipucu ve uçan simgeler için.</summary>
        protected Vector2 Anchor(Vector3 local)
        {
            var s = Cam.WorldToScreenPoint(Root3.position + local);
            return new Vector2(s.x / Mathf.Max(1f, Screen.width), s.y / Mathf.Max(1f, Screen.height));
        }

        // ------------------------------------------------------------ giriş, gösterge, sonuç

        protected virtual string HowTo => T("mg." + Id + ".howto", App.State.PetName);
        protected virtual string StartText => T("mg.start");
        /// <summary>Giriş kartının ortası (yükseklik payı 0,3–0,7): resim, sayı ya da koleksiyon.</summary>
        protected virtual void IntroArt(RectTransform box) { }

        /// <summary>Yıldızsız sonucun ortasındaki hatıra resmi (0,5 · 0,83 yöresinde).</summary>
        protected virtual RectTransform Memory(RectTransform box) => Ui.IconImage(box, "ui_heart", new Vector2(0.5f, 0.83f), 132f) as RectTransform;

        /// <summary>Giriş kartı; doğrudan başlayan ekran (serbest dalış) bunu değiştirir.</summary>
        protected virtual void Intro()
        {
            Playing = false;
            Ui.Clear(Root);
            var root = Modal(780f, out var box, closeOutside: false); root.GetComponent<ModalMark>().Back = Leave;
            ModalTitle(box, T("mg." + Id + ".title"));
            var how = HowTo;
            var lab = Ui.Label(box, how, Th.Font(40), Th.Text, new Vector2(0.5f, 0.78f), new Vector2(790f, 205f), FontStyle.Bold); Ui.FitDown(lab, 26);      // iri yazıda (iPad) kurdeleye ve resme taşıyordu
            MusicButton.Place(MusicButton.Corner);
            VoiceButton.Attach((RectTransform)lab.transform, new Vector2(46f, -37f)).SetText(how);
            Audio.Voice.Say(how);
            IntroArt(box);
            Ui.Button(box, Th, StartText, new Vector2(0.5f, 0.14f), new Vector2(430f, 112f), () => { Destroy(root.gameObject); Begin(); }, true, new Vector2(155f, 0f), 48, false, GoldKit.RibbonGreenBot);
            Ui.Button(box, Th, T("mg.exit"), new Vector2(0.5f, 0.14f), new Vector2(280f, 88f), Leave, false, new Vector2(-220f, 0f), 34, false);
        }

        protected void Leave() => App.Open(AppPage.Map);

        protected virtual void Begin()
        {
            if (_reveal != null) { StopCoroutine(_reveal); _reveal = null; }
            _earned = null;
            Ui.Clear(Root);
            Hud = Ui.Fill(Root, "Hud");
            CloseButton(Hud, Leave);
            MusicButton.Place(MusicButton.NextToClose);
            Say = Bubble();
            BuildHud();
            Playing = true;
            App.GameStarted();
        }

        protected virtual void BuildHud() { }

        /// <summary>Sol üstte simge + sayı hapı; birden çoksa yan yana.</summary>
        protected Text Pill(string icon, int index = 0) =>
            GoldKit.CurrencyPill(Hud, icon, new Vector2(0f, 1f), new Vector2(150f * GoldKit.K * 0.5f + 40f + index * (150f * GoldKit.K + 22f), -70f));

        /// <summary>Ödül oyunun bittiği AN verilir (kutlama sürerken çıkan çocuk emeğini yitirmez); sonuç penceresi yalnız gösterir. Tur başına bir kez.</summary>
        protected XpResult Earn(int stars, int xpWanted)
        {
            if (_earned != null) return _earned;
            App.SaveTogether(() =>
            {
                _earned = App.GrantXp(xpWanted, XpSource.MiniGame);
                App.RecordActivity(Id + "_played");
                App.RecordActivity("minigames_played");
                if (stars >= 0) App.State.Counters.SetMax(Id + "_best", stars);      // yıldızsız oyunlar (23 Aralık 2026) yalnız oynandığını kaydeder
            });
            return _earned;
        }

        /// <summary>
        /// Sonuç: üç yıldız sırayla patlar, toplananlar, XP ve bilgi kartı (çevrilerek açılır, sesli). Kaybetme sözü yok.
        /// </summary>
        protected void Results(string title, int stars, IReadOnlyList<(string Icon, string Text)> row, int xpWanted, string factTitle, string fact, string factIcon, string nextText = null)
        {
            Playing = false;
            var xp = Earn(stars, xpWanted);

            Ui.Clear(Root);
            var root = Modal(900f, out var box, closeOutside: false); root.GetComponent<ModalMark>().Back = Leave;
            ModalTitle(box, title);
            var pops = new List<RectTransform>(); var low = false;      // resim varsa satır onun altına iner
            if (stars < 0)
            {
                // yıldızsız sonuç: oyunun kendi hatırası (resim) ortada açılır; ölçü değil, anı
                var mem = Memory(box); if (mem != null) { low = mem.name == "Photo"; mem.localScale = Vector3.zero; pops.Add(mem); }
            }
            else for (var i = 0; i < 3; i++)
            {
                var st = Ui.IconImage(box, "ui_star", new Vector2(0.5f, 0.83f), i == 1 ? 132f : 108f, new Vector2((i - 1) * 140f, i == 1 ? 8f : -8f), i < stars ? Color.white : new Color(0.55f, 0.5f, 0.45f, 0.35f));
                if (st != null && i < stars) { st.localScale = Vector3.zero; pops.Add(st); }
            }
            var line = Ui.Rect(box, "Row", new Vector2(0.5f, low ? 0.635f : 0.675f), new Vector2(860f, 84f));
            var n = row.Count + 1; var cells = new List<RectTransform>();
            for (var i = 0; i < row.Count; i++)
            {
                var cell = Ui.Rect(line, "Cell", new Vector2((i + 0.5f) / n, 0.5f), new Vector2(260f, 84f)); cell.localScale = Vector3.zero; cells.Add(cell);
                Ui.IconImage(cell, row[i].Icon, new Vector2(0.5f, 0.5f), 76f, new Vector2(-62f, 0f));
                Ui.Label(cell, row[i].Text, Th.Font(42), Th.Text, new Vector2(0.5f, 0.5f), new Vector2(150f, 80f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(58f, 0f));
            }
            var gain = Ui.Label(line, T("xp.gain", 0), Th.Font(50), Th.Primary, new Vector2((n - 0.5f) / n, 0.5f), new Vector2(260f, 84f), FontStyle.Bold); gain.rectTransform.localScale = Vector3.zero;
            // kutlama (23 Aralık 2026): solda halatla inen gemi çanı çalar, sağda Okti sevinir; dar ekranda ikisi de kenara sığacak boydadır
            var side = (((RectTransform)Root).rect.width - 960f) * 0.5f; LivePortrait pet = null;
            if (side > 150f)
            {
                ShipBell.Hang(root, -480f - Mathf.Clamp(side * 0.5f, 100f, 210f)); var ps = Mathf.Min(side * 0.96f, 430f);
                var host = Ui.Rect(root, "Okti", new Vector2(0.5f, 0f), new Vector2(ps, ps), new Vector2(480f + Mathf.Min(side * 0.5f, 260f), ps * 0.5f)); pet = LivePortrait.Create(host, App); pet.Show("okti");
            }
            if (xp.Grant.CapReached || xp.Grant.Granted < xp.Grant.Requested)
                Ui.Label(box, T("mg.cap"), Th.Font(28), Th.SubtleText, new Vector2(0.5f, low ? 0.562f : 0.6f), new Vector2(860f, 44f));
            var card = Ui.Rect(box, "Fact", new Vector2(0.5f, 0.41f), new Vector2(840f, 230f));
            Page.Note(card, Page.Plain);
            var icon = !string.IsNullOrEmpty(factIcon) && Ui.IconImage(card, factIcon, new Vector2(0.11f, 0.5f), 150f) != null;
            var fx = icon ? 0.58f : 0.5f; var fw = icon ? 630f : 780f;
            Ui.Label(card, factTitle, Th.Font(34), GoldKit.CreamInk, new Vector2(fx, 0.8f), new Vector2(fw, 50f), FontStyle.Bold);
            var ft = Ui.Label(card, fact, Th.Font(34), GoldKit.CreamInk, new Vector2(fx, 0.38f), new Vector2(fw, 140f));
            ft.resizeTextForBestFit = true; ft.resizeTextMinSize = 20; ft.resizeTextMaxSize = ft.fontSize; ft.verticalOverflow = VerticalWrapMode.Truncate;   // üç satırlık bilgi başlığın üstüne binmesin
            VoiceButton.Attach(card, new Vector2(-10f, -6f)).SetText(fact);
            Ui.Button(box, Th, nextText ?? T("mg.again"), new Vector2(0.5f, 0.12f), new Vector2(430f, 112f), () => { Destroy(root.gameObject); Restart(); Begin(); }, true, new Vector2(155f, 0f), 44, false, GoldKit.RibbonGreenBot);
            Ui.Button(box, Th, T("mg.exit"), new Vector2(0.5f, 0.12f), new Vector2(280f, 88f), Leave, false, new Vector2(-220f, 0f), 34, false);
            _reveal = StartCoroutine(Reveal(pops, cells, gain, xp.Grant.Granted, pet, card, fact));
        }

        private System.Collections.IEnumerator Reveal(List<RectTransform> stars, List<RectTransform> cells, Text gain, int xp, LivePortrait pet, RectTransform card, string fact)
        {
            var cover = Ui.Fill(card, "Back");
            Page.Plaque(cover);
            Ui.IconImage(cover, "ui_star", new Vector2(0.5f, 0.5f), 130f);
            yield return new WaitForSecondsRealtime(0.25f); var note = 0;
            foreach (var s in stars)
            {
                if (s == null) yield break;
                Audio.Sfx.Harp(note); note += 2; Audio.Haptics.Light(); Party.Ring(s, new Color(1f, 0.82f, 0.4f), 170f);
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.32f)
                {
                    if (s == null) yield break;
                    s.localScale = Vector3.one * (t < 0.6f ? Mathf.SmoothStep(0f, 1.28f, t / 0.6f) : Mathf.SmoothStep(1.28f, 1f, (t - 0.6f) / 0.4f));
                    s.localRotation = Quaternion.Euler(0f, 0f, (1f - t) * 70f);
                    yield return null;
                }
                if (s == null) yield break;
                s.localScale = Vector3.one; s.localRotation = Quaternion.identity;
            }
            // toplananlar sırayla, sonra XP sayarak gelir; Okti sevinir, birkaç yaprak ve kabuk uçuşur
            if (pet != null) pet.Cheer(); if (card != null) PartyBits.Burst(Root, new Vector2(Screen.width * 0.5f, Screen.height * 0.8f), PartyBits.Joy, 18, new Vector2(0f, 260f), 760f, 3f);
            for (var i = 0; i <= cells.Count; i++)
            {
                var c = i < cells.Count ? cells[i] : gain != null ? gain.rectTransform : null; if (c == null) yield break; Audio.Sfx.Knock(i % 3);
                if (i == cells.Count) { Party.Ring(c, new Color(0.45f, 0.75f, 1f), 180f); Party.CountUp(c, xp, 0.6f, v => { if (gain != null) gain.text = T("xp.gain", v); }); }
                for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.24f) { if (c == null) yield break; c.localScale = Vector3.one * Party.Spring(t, 0.14f); yield return null; }
                if (c == null) yield break; c.localScale = Vector3.one;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            if (card == null) yield break;
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.16f) { if (card == null) yield break; card.localScale = new Vector3(1f - t, 1f, 1f); yield return null; }
            if (card == null || cover == null) yield break;
            cover.gameObject.SetActive(false);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.24f) { if (card == null) yield break; card.localScale = new Vector3(Mathf.Lerp(0f, 1f, t), 1f, 1f); yield return null; }
            if (card == null) yield break;
            card.localScale = Vector3.one;
            Audio.Voice.Say(fact);
        }

        /// <summary>El ipucu: iki tuval çapası arasında gider gelir (ilk oyunlarda, çocuk başlayınca kalkar).</summary>
        protected sealed class HandHint : MonoBehaviour
        {
            public Func<(Vector2 From, Vector2 To)> Path;
            private RectTransform _rt; private Image _img;
            private void Awake() { _rt = (RectTransform)transform; _img = GetComponentInChildren<Image>(); }
            private void Update()
            {
                if (Path == null) return;
                var p = Path(); var t = Mathf.Repeat(Time.unscaledTime / 1.9f, 1f); var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.35f));
                _rt.anchorMin = _rt.anchorMax = Vector2.Lerp(p.From, p.To, k); _rt.anchoredPosition = new Vector2(34f, -44f);
                if (_img != null) _img.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(t * 8f, (1f - t) * 6f)));
            }
        }

        protected HandHint Hand(Func<(Vector2, Vector2)> path)
        {
            var rt = Ui.IconImage(Hud, "ui_hand", new Vector2(0.5f, 0.5f), 130f);
            if (rt == null) return null;
            foreach (var g in rt.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            var h = rt.gameObject.AddComponent<HandHint>(); h.Path = path;
            return h;
        }

        /// <summary>Ayıklama (PofiDebug game …): start, auto 0|1, state, finish.</summary>
        public virtual string Debug(string arg)
        {
            if (arg == "start") { Begin(); return "başladı"; }
            if (arg == "retry") { Restart(); Begin(); return "yeniden"; }
            if (arg.StartsWith("auto")) { DebugAuto = !arg.EndsWith("0"); return "auto " + DebugAuto; }
            return Id + " playing=" + Playing;
        }
    }

    /// <summary>Deniz dostları: Fener Nöbeti ve Mercan Koyu'nda tanışılır; tanışılan dost cihazdaki sayaçta kalır (sunucuya gitmez).</summary>
    public static class SeaFriends
    {
        public static readonly string[] Ids = { "whale", "dolphin", "turtle", "jelly", "ray", "seahorse", "fish", "fish_b" };
        public static bool Met(GameBootstrap app, int i) => app.State.Counters.Total("friend_" + Ids[i]) > 0;
        public static void Meet(GameBootstrap app, int i) { app.State.Counters.SetMax("friend_" + Ids[i], 1); }
        public static int MetCount(GameBootstrap app) => Ids.Count(id => app.State.Counters.Total("friend_" + id) > 0);
        public static string Icon(int i) => "sea_" + Ids[i];
        public static string Model(int i) => "sf_" + Ids[i];
        /// <summary>Önce tanışılmamış dostlar (tohumla karışık), sonra ötekiler.</summary>
        public static List<int> Order(GameBootstrap app, int seed)
        {
            var rng = new System.Random(seed);
            return Enumerable.Range(0, Ids.Length).OrderBy(i => Met(app, i) ? 1 : 0).ThenBy(_ => rng.Next()).ToList();
        }
    }

    /// <summary>Tek ağlı deniz canlısının yüzüşü: gövde sağa sola kıvrılır, yavaşça iner çıkar.</summary>
    public sealed class SwimBob : MonoBehaviour
    {
        public float Yaw = 9f, Roll = 6f, Rise = 0.12f, Rate = 2.4f, Phase;
        private Quaternion _rot; private Vector3 _pos; private bool _ready;
        private void Update()
        {
            if (!_ready) { _rot = transform.localRotation; _pos = transform.localPosition; _ready = true; }
            var t = Time.time * Rate + Phase;
            transform.localRotation = _rot * Quaternion.Euler(Mathf.Sin(t * 0.7f) * Roll * 0.5f, Mathf.Sin(t) * Yaw, Mathf.Sin(t + 0.8f) * Roll);
            transform.localPosition = _pos + Vector3.up * Mathf.Sin(t * 0.55f) * Rise;
        }
    }
}
