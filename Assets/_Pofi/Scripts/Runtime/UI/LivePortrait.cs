using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Konuşan karakterin canlı 3B portresi (23 Aralık 2026, kullanıcı: "ekranın altında çıkıp konuşan avatar görselleri daha güçlü
    /// tasarımda olsun"). Durağan resim yerine karakterin kendisi: oyundaki modeli küçük bir "stüdyoda" ayrı kamerayla saydam dokuya
    /// çizilir. Okti çocuğun giydirdiği haliyle görünür. Konuşurken gövde sesle birlikte kıpırdar, söze başlarken selam verir,
    /// sevinince zıplar. Stüdyo adadan çok uzakta ve kendi katmanındadır; ekrandan kalkınca model, kamera ve doku silinir.
    /// </summary>
    public sealed class LivePortrait : MonoBehaviour
    {
        private const int Layer = 29;
        private const int Pixels = 640;
        private static Material _mat;

        // Okti'nin çerçevesi elle (iskeletli ağın sınırı kaba): boya göre bakılan yükseklik, görünen pay, dönüş. Taşan kol WidenForBones ile açılır.
        private const float OktiAim = 0.56f, OktiKeep = 1.02f, OktiYaw = 16f, Fov = 24f, Hop = 0.16f;

        // adalı: kameraya dönüş + gösterilen bölümün altı (0: bütün gövde). Çerçevenin kendisi modelin ölçüsünden (Logic/App/PortraitFit).
        private struct Pose { public float Yaw, From; public Pose(float yaw, float from) { Yaw = yaw; From = from; } }
        private static readonly Dictionary<string, Pose> Poses = new Dictionary<string, Pose>
        {
            { "kiskac", new Pose(-16f, 0f) }, { "mavi", new Pose(-24f, 0f) }, { "pus", new Pose(-10f, 0f) }, { "tosbi", new Pose(-22f, 0f) },
            { "pitir", new Pose(-22f, 0.34f) }, { "hisir", new Pose(-20f, 0.34f) },      // palmiyenin yüzü gövdenin üst yarısında: taç da görünsün
            { "nur", new Pose(-18f, 0.2f) },
        };

        private Core.GameBootstrap _app;
        private RawImage _img;
        private RenderTexture _rt;
        private Camera _cam;
        private Transform _set, _turn, _model;
        private Vector3 _base = Vector3.one;
        private string _who, _look;
        private float _t, _hop = -1f, _talk, _greet, _yaw;
        private bool _okti, _cropped;
        private float _height, _dist;
        private Material _own;
        private Transform[] _bones; private MeshRenderer[] _hard;
        private ResidentRig _rig;

        /// <summary>Konuşuyor mu: gövde söz ritmiyle kıpırdar.</summary>
        public bool Talking;
        public string Who => _who;

        /// <summary>Bu karakterin canlı portresi var mı (yoksa çağıran resim kullanır).</summary>
        public static bool Has(string who) => who == "okti" || (!string.IsNullOrEmpty(who) && Poses.ContainsKey(who) && RealAssets.HasEnv("res_" + who));

        public static LivePortrait Create(RectTransform host, Core.GameBootstrap app)
        {
            var p = host.gameObject.AddComponent<LivePortrait>();
            p._app = app;
            p._img = host.gameObject.AddComponent<RawImage>();
            p._img.raycastTarget = false;
            if (_mat == null)
            {
                var sh = Shader.Find("Pofi/UIPortrait") ?? Resources.Load<Shader>("Shaders/PofiUIPortrait");
                if (sh != null) _mat = new Material(sh);
            }
            if (_mat != null) p._img.material = _mat;
            p._img.enabled = false;
            return p;
        }

        /// <summary>Karakteri göster (aynıysa yalnız selam). false: canlı portre yok.</summary>
        public bool Show(string who)
        {
            if (_app == null || _app.State == null || !Has(who)) { Clear(); return false; }
            // arkadaşın kendisi değiştiyse (kıyafet, büyüme, başka arkadaş ya da başka çocuk) portre yeniden kurulur
            var look = who == "okti" ? _app.State.ChildId + "|" + _app.State.PetId + "|" + _app.Growth + "|" + string.Join(",", _app.State.Inventory.Equipped.OrderBy(e => e.Key).Select(e => e.Key + ":" + e.Value)) : "";
            if (_who == who && _look == look && _model != null) { Greet(); return true; }
            Clear();
            _who = who; _look = look; _okti = who == "okti";
            _set = new GameObject("PortraitBooth").transform;
            _slot = Booth(); _set.position = new Vector3(40f * _slot, -420f, 900f);
            _turn = new GameObject("Turn").transform; _turn.SetParent(_set, false);
            float h;
            if (_okti)
            {
                var def = _app.Data.Pet(_app.State.PetId);
                if (def == null) { Clear(); return false; }
                _model = PetModels.Build(def, _turn, _app.Growth);
                CosmeticModels.Apply(_model, def, _app.State.Inventory.Equipped.Values.Select(_app.Data.Item).Where(i => i != null).ToList(), _app.Growth);
                h = 1.75f;
            }
            else
            {
                h = 1.7f;
                _model = RealAssets.Env("res_" + who, _turn, h);
                if (_model == null) { Clear(); return false; }
                _model.localRotation = Quaternion.Euler(0f, 180f, 0f) * _model.localRotation;     // adalılar +Z'ye bakar, kamera −Z'de
            }
            _base = _model.localScale;
            if (!_okti)
            {
                // portrede ton eşlemesi yok: beyaz tüy ve bulut patlamasın, kıvrımı görünsün
                var tint = new MaterialPropertyBlock(); tint.SetColor("_BaseColor", new Color(0.905f, 0.905f, 0.905f, 1f));
                foreach (var r in _model.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(tint);
            }
            foreach (var r in _set.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var t in _set.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

            _yaw = _okti ? OktiYaw : Poses[who].Yaw;
            var cg = new GameObject("PortraitCam"); cg.transform.SetParent(_set, false);
            _cam = cg.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << Layer; _cam.fieldOfView = Fov; _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 14f;
            _height = h; _cropped = true;
            if (_okti) Aim(0f, h * OktiAim, h * OktiKeep * 0.5f / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad));
            else
            {
                // iskeletli adalının ölçüsü bütün hareketleriyle ölçülmüştür; eski modelde salınım payı eklenir
                var shape = _model.GetComponent<ResidentRig>() != null ? Shape(who) : null;
                var fit = shape != null
                    ? PortraitFit.Solve(ResidentShape.Facing(shape, h), new PortraitFit.Motion { Yaw = _yaw, YawSwing = 3, Pitch = 5 }, Fov, Poses[who].From, who == "pus" ? 0.85 : 0.5)
                    : PortraitFit.Solve(Boxes(), new PortraitFit.Motion { Yaw = _yaw, YawSwing = 4, Roll = 5, Hop = Hop + 0.05, Dip = who == "pus" ? 0.05 : 0, Pitch = 11.5, Stretch = 0.04 }, Fov, Poses[who].From, who == "pus" ? 0.85 : 0.5);
                _cropped = fit.Cropped;
                Aim((float)fit.X, (float)fit.Y, (float)fit.Distance);
            }
            if (_img.material != null && _mat != null)
            {
                if (_own == null) { _own = new Material(_mat); _img.material = _own; }
                _own.SetFloat("_Fade", _cropped ? _mat.GetFloat("_Fade") : 0f);       // bütün gövdede ayaklar solmaz
            }
            var data = _cam.GetUniversalAdditionalCameraData();
            _rig = _model.GetComponent<ResidentRig>();
            if (_rig != null) { _rig.Portrait = true; _rig.LookAt = _cam.transform; }
            data.renderShadows = false; data.renderPostProcessing = false; data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;
            if (_app.Stage != null && _app.Stage.Camera != null) _app.Stage.Camera.cullingMask &= ~(1 << Layer);
            _rt = new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "portrait_" + who };
            _cam.targetTexture = _rt;
            _img.texture = _rt; _img.enabled = true;
            _t = 0f; _talk = 0f;
            _hard = _okti ? _model.GetComponentsInChildren<MeshRenderer>(true) : null;      // şapka, gözlük, elindeki
            _bones = _okti ? _model.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(r => r.bones).Where(b => b != null).Distinct().ToArray() : null;
            Greet();
            return true;
        }

        /// <summary>Söze başlama selamı: Okti el sallar, adalı eğilip doğrulur.</summary>
        public void Greet()
        {
            _greet = 1f;
            if (_okti && _model != null) RealAssets.Play(_model, "wave");
        }

        /// <summary>Sevinç: Okti'nin sevinç hareketi ya da dansı, adalıda zıplama.</summary>
        public void Cheer(bool dance = false)
        {
            if (_model == null) return;
            if (_okti)
            {
                if (dance && (RealAssets.Play(_model, "dance") || RealAssets.Play(_model, "dance2"))) return;
                if (RealAssets.Play(_model, "happy")) return;
            }
            if (_rig != null) _rig.React(); else _hop = 0f;
        }

        /// <summary>Yüz ifadesi (adalılar): normal, sevinc, saskin, uzgun, korku, kararli, uykulu.</summary>
        public void Mood(string mood) { if (_rig != null) _rig.Mood(mood); }

        private void Update()
        {
            if (_model == null) return;
            var dt = Time.unscaledDeltaTime; _t += dt;
            _greet = Mathf.MoveTowards(_greet, 0f, dt / 0.7f);
            _talk = Mathf.MoveTowards(_talk, Talking ? 1f : 0f, dt * 6f);
            var calm = Theme.ReduceMotion ? 0.35f : 1f;
            if (_rig != null)
            {
                // ağız, göz, kaş ve gövde iskeletten; portre yalnız hafifçe salınır
                _rig.Talking = Talking;
                _turn.localPosition = Vector3.zero;
                _turn.localRotation = Quaternion.Euler(-Mathf.Sin(_greet * Mathf.PI) * 5f * calm, _yaw + Mathf.Sin(_t * 0.7f) * 3f * calm, 0f);
                return;
            }
            // konuşma ritmi: iki farklı hızda dalga üst üste, hece gibi düzensiz; susunca yalnız nefes
            var beat = Mathf.Abs(Mathf.Sin(_t * 8.7f)) * 0.6f + Mathf.Abs(Mathf.Sin(_t * 5.3f + 1.1f)) * 0.4f;
            var stretch = (_okti ? 0.022f : 0.05f) * _talk * (beat - 0.4f) * calm + Mathf.Sin(_t * 2.1f) * 0.008f;
            _model.localScale = new Vector3(_base.x * (1f - stretch * 0.6f), _base.y * (1f + stretch), _base.z * (1f - stretch * 0.6f));
            var up = 0f;
            if (_hop >= 0f) { _hop += dt / 0.5f; up = Mathf.Sin(Mathf.Clamp01(_hop) * Mathf.PI) * Hop * calm; if (_hop >= 1f) _hop = -1f; }
            if (_who == "pus") up += Mathf.Sin(_t * 1.6f) * 0.05f;
            var nod = Mathf.Sin(_greet * Mathf.PI) * (_okti ? 0f : 9f) + Mathf.Sin(_t * 3.4f) * 2.2f * _talk;
            var sway = (Mathf.Sin(_t * 1.3f) * 2f + Mathf.Sin(_t * 2.9f) * 3f * _talk) * calm;
            _turn.localPosition = new Vector3(0f, up, 0f);
            _turn.localRotation = Quaternion.Euler(-nod * calm, _yaw + Mathf.Sin(_t * 0.9f) * 4f * calm, sway);
        }

        private void Aim(float x, float y, float dist)
        {
            _dist = dist;
            _cam.transform.localPosition = new Vector3(x, y, -dist);
            _cam.transform.localRotation = Quaternion.identity;
        }

        private static Dictionary<string, List<PortraitFit.Box>> _shapes;
        private static List<PortraitFit.Box> Shape(string who)
        {
            if (_shapes == null) { var t = Resources.Load<TextAsset>("Data/res_sekil"); _shapes = ResidentShape.Parse(t != null ? t.text : null); }
            return _shapes.TryGetValue(who, out var l) ? l : null;
        }

        /// <summary>Modelin parçaları, dönme noktasına göre (dönmeden önceki duruş).</summary>
        private List<PortraitFit.Box> Boxes()
        {
            var list = new List<PortraitFit.Box>();
            foreach (var r in _turn.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled) continue;
                var b = r.localBounds; var m = _turn.worldToLocalMatrix * r.localToWorldMatrix;
                var c = m.MultiplyPoint3x4(b.center);
                Vector3 x = m.MultiplyVector(new Vector3(b.extents.x, 0f, 0f)), y = m.MultiplyVector(new Vector3(0f, b.extents.y, 0f)), z = m.MultiplyVector(new Vector3(0f, 0f, b.extents.z));
                list.Add(new PortraitFit.Box(c.x, c.y, c.z, Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x), Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)));
            }
            return list;
        }

        /// <summary>
        /// Okti el sallarken, zıplarken ya da şapkası uzunken taşacaksa kamera açılır; konuşma bitene kadar geri yaklaşmaz. Kesilecek
        /// kadar taşan aynı karede yakalanır, kalan pay yumuşakça açılır.
        /// </summary>
        private void WidenForBones()
        {
            if (_bones == null || _cam == null) return;
            var pad = _height * 0.075f; var need = _dist; var must = _dist;
            foreach (var b in _bones) if (b != null) { var p = b.position; need = Mathf.Max(need, Room(p, pad, (float)PortraitFit.Side)); must = Mathf.Max(must, Room(p, pad * 0.7f, 0.075f)); }
            if (_hard != null)
                foreach (var r in _hard)
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    var b = r.localBounds; var m = r.localToWorldMatrix;
                    for (var i = 0; i < 8; i++)
                    {
                        var p = m.MultiplyPoint3x4(b.center + new Vector3((i & 1) == 0 ? -b.extents.x : b.extents.x, (i & 2) == 0 ? -b.extents.y : b.extents.y, (i & 4) == 0 ? -b.extents.z : b.extents.z));
                        need = Mathf.Max(need, Room(p, 0f, (float)PortraitFit.Side)); must = Mathf.Max(must, Room(p, 0f, 0.075f));
                    }
                }
            need = Mathf.Min(need, _height * 4f); must = Mathf.Min(must, need);
            if (need <= _dist + 0.001f) return;
            // alt kenar yerinde kalsın: açıldıkça yukarı bakar
            var cam = _cam.transform; var next = Mathf.Max(must, Mathf.Lerp(_dist, need, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime)));
            Aim(cam.localPosition.x, cam.localPosition.y + (next - _dist) * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), next);
        }

        /// <summary>Bu noktanın yandan ve üstten kesilmemesi için gereken kamera uzaklığı (alt kenar sabit).</summary>
        private float Room(Vector3 world, float pad, float side)
        {
            var tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad); var p = _cam.transform.InverseTransformPoint(world); var dz = p.z - _dist;
            if (p.y < -_dist * tan) return 0f;                              // alt kenar zaten bilerek kesik
            const float top = 0.96f; var up = p.y + _dist * tan + pad;     // alt kenardan yükseklik
            return Mathf.Max((Mathf.Abs(p.x) + pad) / (tan * (1f - 2f * side)) - dz, (up - top * tan * dz) / (tan * (1f + top)));
        }

        private void LateUpdate() => WidenForBones();

        // aynı anda birkaç portre açık olabilir (konuşma + kart): her biri kendi kabininde, yoksa birinin karakteri ötekinin içinde çıkar
        private static readonly HashSet<int> Used = new HashSet<int>();
        private int _slot;
        private static int Booth()
        {
            var k = 0; while (!Used.Add(k)) k++;
            return k;
        }

        private void Clear()
        {
            _who = null;
            if (_img != null) { _img.enabled = false; _img.texture = null; }
            if (_cam != null) _cam.targetTexture = null;
            PetModels.Release(_model);
            if (_set != null) { Destroy(_set.gameObject); Used.Remove(_slot); }
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _set = _turn = _model = null; _cam = null; _rt = null; _bones = null; _rig = null;
        }

        private void OnEnable() { if (_cam != null) _cam.enabled = true; }
        private void OnDisable() { if (_cam != null) _cam.enabled = false; }
        private void OnDestroy() { Clear(); if (_own != null) Destroy(_own); }
    }
}
