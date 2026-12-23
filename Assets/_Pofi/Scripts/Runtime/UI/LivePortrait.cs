using System.Collections.Generic;
using System.Linq;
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
        private static int _booth;
        private static Material _mat;

        // adalının çerçevesi (art/scripts/resident_portraits.py ile aynı bakış): boya göre bakılan yükseklik, görünen pay, dönüş
        private struct Frame { public float Aim, Keep, Yaw; public Frame(float aim, float keep, float yaw) { Aim = aim; Keep = keep; Yaw = yaw; } }
        private static readonly Dictionary<string, Frame> Frames = new Dictionary<string, Frame>
        {
            { "okti", new Frame(0.56f, 1.02f, 16f) }, { "kiskac", new Frame(0.5f, 1.16f, -20f) }, { "mavi", new Frame(0.62f, 0.98f, -20f) },
            { "pus", new Frame(0.5f, 1.3f, -14f) }, { "tosbi", new Frame(0.62f, 0.94f, -18f) },
            { "pitir", new Frame(0.62f, 0.94f, -26f) }, { "hisir", new Frame(0.62f, 0.94f, -24f) },      // palmiyenin yüzü gövdenin üst yarısında: taç da görünsün
        };

        private Core.GameBootstrap _app;
        private RawImage _img;
        private RenderTexture _rt;
        private Camera _cam;
        private Transform _set, _turn, _model;
        private Vector3 _base = Vector3.one;
        private string _who;
        private float _t, _hop = -1f, _talk, _greet, _yaw;
        private bool _okti;

        /// <summary>Konuşuyor mu: gövde söz ritmiyle kıpırdar.</summary>
        public bool Talking;
        public string Who => _who;

        /// <summary>Bu karakterin canlı portresi var mı (yoksa çağıran resim kullanır).</summary>
        public static bool Has(string who) => who == "okti" || (!string.IsNullOrEmpty(who) && Frames.ContainsKey(who) && RealAssets.HasEnv("res_" + who));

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
            if (_who == who && _model != null) { Greet(); return true; }
            Clear();
            _who = who; _okti = who == "okti";
            _set = new GameObject("PortraitBooth").transform;
            _set.position = new Vector3(40f * (_booth++ % 8), -420f, 900f);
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
            foreach (var r in _set.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var t in _set.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

            var f = Frames.TryGetValue(who, out var fr) ? fr : new Frame(0.5f, 1.1f, 0f);
            _yaw = f.Yaw;
            var cg = new GameObject("PortraitCam"); cg.transform.SetParent(_set, false);
            _cam = cg.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << Layer; _cam.fieldOfView = 24f; _cam.nearClipPlane = 0.3f; _cam.farClipPlane = 14f;
            var d = h * f.Keep * 0.5f / Mathf.Tan(12f * Mathf.Deg2Rad);
            cg.transform.localPosition = new Vector3(0f, h * f.Aim + 0.16f, -d);
            cg.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, h * f.Aim, 0f) - cg.transform.localPosition);
            var data = _cam.GetUniversalAdditionalCameraData();
            data.renderShadows = false; data.renderPostProcessing = false; data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;
            if (_app.Stage != null && _app.Stage.Camera != null) _app.Stage.Camera.cullingMask &= ~(1 << Layer);
            _rt = new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "portrait_" + who };
            _cam.targetTexture = _rt;
            _img.texture = _rt; _img.enabled = true;
            _t = 0f; _talk = 0f;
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
                if (dance && (RealAssets.Play(_model, "dance") || RealAssets.Play(_model, "spin"))) return;
                if (RealAssets.Play(_model, "happy")) return;
            }
            _hop = 0f;
        }

        private void Update()
        {
            if (_model == null) return;
            var dt = Time.unscaledDeltaTime; _t += dt;
            _greet = Mathf.MoveTowards(_greet, 0f, dt / 0.7f);
            _talk = Mathf.MoveTowards(_talk, Talking ? 1f : 0f, dt * 6f);
            var calm = Theme.ReduceMotion ? 0.35f : 1f;
            // konuşma ritmi: iki farklı hızda dalga üst üste, hece gibi düzensiz; susunca yalnız nefes
            var beat = Mathf.Abs(Mathf.Sin(_t * 8.7f)) * 0.6f + Mathf.Abs(Mathf.Sin(_t * 5.3f + 1.1f)) * 0.4f;
            var stretch = (_okti ? 0.022f : 0.05f) * _talk * (beat - 0.4f) * calm + Mathf.Sin(_t * 2.1f) * 0.008f;
            _model.localScale = new Vector3(_base.x * (1f - stretch * 0.6f), _base.y * (1f + stretch), _base.z * (1f - stretch * 0.6f));
            var up = 0f;
            if (_hop >= 0f) { _hop += dt / 0.5f; up = Mathf.Sin(Mathf.Clamp01(_hop) * Mathf.PI) * 0.22f * calm; if (_hop >= 1f) _hop = -1f; }
            if (_who == "pus") up += Mathf.Sin(_t * 1.6f) * 0.05f;
            var nod = Mathf.Sin(_greet * Mathf.PI) * (_okti ? 0f : 9f) + Mathf.Sin(_t * 3.4f) * 2.2f * _talk;
            var sway = (Mathf.Sin(_t * 1.3f) * 2f + Mathf.Sin(_t * 2.9f) * 3f * _talk) * calm;
            _turn.localPosition = new Vector3(0f, up, 0f);
            _turn.localRotation = Quaternion.Euler(-nod * calm, _yaw + Mathf.Sin(_t * 0.9f) * 4f * calm, sway);
        }

        private void Clear()
        {
            _who = null;
            if (_img != null) { _img.enabled = false; _img.texture = null; }
            if (_cam != null) _cam.targetTexture = null;
            if (_model != null)
                foreach (var r in _model.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials) if (m != null && !RealAssets.IsShared(m)) Destroy(m);
            if (_set != null) Destroy(_set.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            _set = _turn = _model = null; _cam = null; _rt = null;
        }

        private void OnEnable() { if (_cam != null) _cam.enabled = true; }
        private void OnDisable() { if (_cam != null) _cam.enabled = false; }
        private void OnDestroy() => Clear();
    }
}
