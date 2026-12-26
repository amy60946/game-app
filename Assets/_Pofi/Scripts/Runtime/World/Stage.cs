using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Data;
using Pofi.Logic.Progression;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pofi.World
{
    /// <summary>
    /// 3B sahne: kamera, ışıklar, kum adacığı ve ortadaki pet. Pet parmakla sağa sola çevrilir (360°),
    /// boşta hafifçe nefes alır, sevinince zıplar. Ekranlar sahneyi bu sınıf üzerinden kullanır.
    /// </summary>
    public sealed class Stage : MonoBehaviour
    {
        public Camera Camera { get; private set; }
        public Transform Pet { get; private set; }
        public bool AllowDrag = true;

        /// <summary>Eşya kimliği → tanım (giyilenleri çizmek için). Uygulama kökü atar.</summary>
        public Func<string, ItemDef> ItemLookup;
        private PetSpeciesDef _petDef;

        /// <summary>Hızlı yatay kaydırma (karusel için): −1 sola, +1 sağa.</summary>
        public Action<int> Swiped;
        /// <summary>Kısa dokunuş (sürükleme/kaydırma değil): ekran konumu. Tanışma ekranında Okti'ye dokununca dans eder.</summary>
        public Action<Vector2> Tapped;

        private Transform _holder;
        private float _yaw, _yawVelocity, _hop, _breath, _baseScale = 1f, _appear = 1f;
        private bool _dragging;
        private Vector3 _pressPos, _lastPos;
        private float _pressTime;
        private Material _islandMat, _waterMat;

        /// <summary>Evim zemini modelinin genişliği (m): art/scripts/home_floor.py 2 × A × R_OUT = 2 × 3,3 × 1,12.</summary>
        private const float FloorWidth = 7.392f;

        public static Stage Create(Color sky)
        {
            var go = new GameObject("Stage");
            var s = go.AddComponent<Stage>();
            s.Build(sky);
            return s;
        }

        private void Build(Color sky)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            Camera = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();   // sahnedeki tek dinleyici: yoksa Unity hiçbir sesi çalmaz (iPhone'da ses yoktu)
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = sky;
            Camera.fieldOfView = 34f;
            Look.Init(Camera);   // görsel stil (yeni/eski) + renk ayarı; malzemeler kurulmadan önce
            // Gökyüzü: kodla çizilen geçiş + güneş + bulut tülü (Pofi/Sky); yoksa düz renk
            var skySh = Shader.Find("Pofi/Sky");
            if (skySh != null)
            {
                _skyMat = new Material(skySh);
                var pano = Resources.Load<Texture2D>("Art/sky_clouds");
                if (pano != null)
                {
                    pano.wrapModeU = TextureWrapMode.Repeat; pano.wrapModeV = TextureWrapMode.Clamp;
                    _skyMat.SetTexture("_PanoMap", pano); _skyMat.SetFloat("_Pano", 1f);
                }
                RenderSettings.skybox = _skyMat;
                Camera.clearFlags = CameraClearFlags.Skybox;
            }
            SetCamera(new Vector3(0f, 1.25f, -6.2f), 7f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
            _sun = sun; _sunColor = sun.color;
            var rim = new GameObject("Rim").AddComponent<Light>();
            rim.transform.SetParent(transform, false);
            rim.type = LightType.Directional;
            rim.color = new Color(0.5f, 0.9f, 1f);
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;
            rim.transform.rotation = Quaternion.Euler(20f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.78f, 1f);
            RenderSettings.ambientEquatorColor = new Color(1f, 0.85f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.95f, 0.8f, 0.55f);

            _waterMat = PetModels.NewMaterial(new Color(0.25f, 0.75f, 0.95f), 0.9f);
            _islandMat = PetModels.NewMaterial(new Color(1f, 0.86f, 0.6f), 0.15f);
            var water = Cylinder("Water", new Vector3(0f, -0.12f, 0f), new Vector3(40f, 0.02f, 40f), _waterMat);
            water.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Evim zemini (24 Ekim 2026, kullanıcı): kodla boyanmış kum — tepecik, rüzgâr çizgisi, kabuk, çakıl, petin altında hasır,
            // kenarda ıslak kum ve köpük (art/scripts/home_floor.py). Üst yüzü eski silindirle aynı elips ve yükseklikte (y 0,01);
            // Blender (x, y) → Unity (x, z) için 180°. Dosya yoksa eski düz kum silindiri.
            var floor = RealAssets.EnvFootprint("floor_home", transform, FloorWidth, 180f);
            if (floor != null)
            {
                floor.name = "Island";
                floor.localPosition = new Vector3(0f, 0f, 0.9f);
                foreach (var r in floor.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _island = floor.gameObject;
            }
            else
            {
                var island = Cylinder("Island", new Vector3(0f, -0.05f, 0.9f), new Vector3(6.6f, 0.06f, 6.2f), _islandMat);   // ev eşyaları için geniş
                island.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _island = island;
            }
            _water = water;   // kumsal görseli açıkken (giriş, tanışma) düz deniz ve kum gizlenir

            // Gerçek çevre varlıkları varsa (Meshy): arkada ada parçası ve palmiyeler
            var env = new GameObject("Scenery").transform;
            _scenery = env;
            env.SetParent(transform, false);
            var chunk = RealAssets.Env("island_chunk", env, 1.5f);
            if (chunk != null)
            {
                chunk.localPosition = new Vector3(2.6f, -0.5f, 7.5f);
                chunk.localRotation = Quaternion.Euler(0f, 30f, 0f);
                var c2 = RealAssets.Env("island_chunk", env, 1.2f);
                if (c2 != null) { c2.localPosition = new Vector3(-3.0f, -0.6f, 9f); c2.localRotation = Quaternion.Euler(0f, -50f, 0f); }
                var p1 = RealAssets.Env("palm", env, 2.6f);
                if (p1 != null) { p1.localPosition = new Vector3(-1.45f, -0.05f, 2.4f); p1.localRotation = Quaternion.Euler(0f, 60f, 0f); }
                var p2 = RealAssets.Env("palm", env, 2.1f);
                if (p2 != null) { p2.localPosition = new Vector3(1.5f, -0.05f, 3.2f); p2.localRotation = Quaternion.Euler(0f, -140f, 0f); }
            }
            // Petin çevresinde alçak süsler ve arkada ev (gerçek modeller varsa)
            void Prop(string name, float footprint, Vector3 pos, float yaw)
            {
                var t = RealAssets.EnvFootprint(name, env, footprint, yaw);
                if (t != null) t.localPosition = pos;
            }
            Prop("b_home", 2.6f, new Vector3(-3.6f, -0.08f, 6.2f), 215f);
            Prop("p_flowers", 0.8f, new Vector3(-2.9f, -0.05f, 0.5f), 190f);
            Prop("p_rock", 0.8f, new Vector3(2.95f, -0.05f, 1.4f), 160f);
            Prop("p_lantern", 0.5f, new Vector3(2.5f, -0.05f, 3.1f), 200f);
            // ön kenarda hafif 3B süsler (24 Ekim 2026; art/scripts/home_floor.py FRONT_PROPS ile aynı): deniz yıldızı, iki çakıl
            Prop("p_starfish", 0.36f, new Vector3(-1.55f, 0f, -1.15f), 25f);
            Prop("r_pebble", 0.22f, new Vector3(1.3f, 0f, -1.2f), 40f);
            Prop("r_pebble", 0.15f, new Vector3(1.5f, 0f, -1.02f), 160f);

            _puffs = Clouds.Spawn(transform, Vector3.zero, 60f, 6, 9f, 17f, 6f, 3, 35f, 145f);   // adacığın arkasında pofuduk bulutlar

            _holder = new GameObject("PetHolder").transform;
            _holder.SetParent(transform, false);
        }

        private GameObject Cylinder(string n, Vector3 p, Vector3 s, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = n;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = p;
            go.transform.localScale = s;
            go.GetComponent<Renderer>().sharedMaterial = m;
            Destroy(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Kamerayı konuma koyar ve petin göğüs hizasına baktırır.</summary>
        public void SetCamera(Vector3 position, float pitch, float fov = 34f)
        {
            _glide = 1f;
            Camera.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, 0f, 0f));
            Camera.fieldOfView = fov;
        }

        private Material _skyMat;

        /// <summary>Gökyüzü tonu: gündüz varsayılan geçiş; koyu renk verilirse (gece) geçiş o renge göre koyulaşır.</summary>
        public void SetSky(Color sky)
        {
            Camera.backgroundColor = sky;
            if (_skyMat == null) return;
            if (sky.grayscale > 0.45f)
            {
                // gündüz: stilize açık mavi (Pofi/Sky varsayılanları)
                _skyMat.SetColor("_Zenith", new Color(0.23f, 0.56f, 0.94f));
                _skyMat.SetColor("_Mid", new Color(0.43f, 0.74f, 0.99f));
                _skyMat.SetColor("_Horizon", new Color(0.76f, 0.92f, 1f));
                _skyMat.SetColor("_Ground", new Color(0.45f, 0.75f, 0.95f));
                _skyMat.SetColor("_CloudLit", new Color(1f, 0.99f, 0.96f));
                _skyMat.SetColor("_CloudShade", new Color(0.66f, 0.75f, 0.89f));   // doğal kümülüs tabanı (sky v4)
                _skyMat.SetFloat("_Clouds", 0.62f);
                _skyMat.SetFloat("_Sun", 1f);
            }
            else
            {
                // gece: verilen koyu tona göre; bulutlar soluk mavi, güneş yok
                _skyMat.SetColor("_Zenith", sky * 0.55f);
                _skyMat.SetColor("_Mid", sky * 0.8f);
                _skyMat.SetColor("_Horizon", Color.Lerp(sky, Color.white, 0.25f));
                _skyMat.SetColor("_Ground", sky * 0.8f);
                _skyMat.SetColor("_CloudLit", Color.Lerp(sky, Color.white, 0.45f));
                _skyMat.SetColor("_CloudShade", Color.Lerp(sky, Color.white, 0.2f));
                _skyMat.SetFloat("_Clouds", 0.4f);
                _skyMat.SetFloat("_Sun", 0f);
            }
        }

        /// <summary>
        /// Özel gökyüzü tonları (koşu dünyaları, ör. uzay: lacivert tepe, leylak ufuk, bulutsuz). Gündüze dönmek için <see cref="SetSky"/>.
        /// </summary>
        public void SetSkyTones(Color zenith, Color mid, Color horizon, Color ground, float clouds, float sun)
        {
            Camera.backgroundColor = mid;
            if (_skyMat == null) return;
            _skyMat.SetColor("_Zenith", zenith);
            _skyMat.SetColor("_Mid", mid);
            _skyMat.SetColor("_Horizon", horizon);
            _skyMat.SetColor("_Ground", ground);
            _skyMat.SetFloat("_Clouds", clouds);
            _skyMat.SetFloat("_Sun", sun);
        }

        private Light _sun;
        private Color _sunColor;
        private Material _dayMat;

        /// <summary>Gerçek gökyüzü ve güneş rengi (World/Nature); kapanınca boyalı gökyüzü geri gelir.</summary>
        public void Daylight(bool on, Color sun)
        {
            if (_puffs != null) _puffs.gameObject.SetActive(!on);      // gerçek gökyüzünde bulut resmin içinde
            if (on && _dayMat == null) { var sh = Shader.Find("Pofi/Daylight"); if (sh != null) _dayMat = new Material(sh); }
            if (_sun != null) _sun.color = on ? sun : _sunColor;
            var sky = on && _dayMat != null ? _dayMat : _skyMat;
            if (sky != null) RenderSettings.skybox = sky;
        }

        private GrowthStage _petStage = GrowthStage.Genc;

        public void ShowPet(PetSpeciesDef def, GrowthStage stage, IEnumerable<string> equipped = null, bool resetYaw = true)
        {
            _petStage = stage;
            ClearPet();
            _petDef = def;
            Pet = PetModels.Build(def, _holder, stage);
            _life = Pet.gameObject.AddComponent<PetLife>();
            _life.Sleeping = _sleeping;
            SetCosmetics(equipped);
            _baseScale = PetModels.StageScale(stage);
            _appear = 0f;
            if (resetYaw) { _yaw = -18f; _yawVelocity = 0f; _face = null; }
        }

        /// <summary>Giyilenleri yeniler (pet yeniden kurulmaz, dönüş korunur).</summary>
        public void SetCosmetics(IEnumerable<string> equipped)
        {
            if (Pet == null || _petDef == null) return;
            var items = equipped == null || ItemLookup == null ? null : equipped.Select(ItemLookup).Where(i => i != null).ToList();
            CosmeticModels.Apply(Pet, _petDef, items, _petStage);
        }

        private Transform _scenery, _backdrop, _puffs;

        /// <summary>Petin arkasına büyük bir yapı koyar (ör. dükkân tezgâhı); adacık süsleri gizlenir. null: kaldırır.</summary>
        /// <summary>Arka plan yapısının kökü (yoksa null): dükkânda Kıskaç tezgâhın yanına konur.</summary>
        public Transform Backdrop => _backdrop;

        public void SetBackdrop(string asset, float footprint = 5f, float z = 3.2f)
        {
            if (_backdrop != null) { Destroy(_backdrop.gameObject); _backdrop = null; }
            if (_scenery != null) _scenery.gameObject.SetActive(string.IsNullOrEmpty(asset));
            if (string.IsNullOrEmpty(asset)) return;
            _backdrop = new GameObject("Backdrop").transform;
            _backdrop.SetParent(transform, false);
            var m = RealAssets.EnvFootprint(asset, _backdrop, footprint, 180f);
            if (m != null) m.localPosition = new Vector3(0f, -0.1f, z);
        }

        private Transform _room;
        public Transform Room => _room;

        /// <summary>Okti'nin evinin içi (<see cref="HomeSet"/>): Evim, Evi süsle ve dolap ekranlarında. Kum adacığı, deniz ve süsler gizlenir.</summary>
        public void SetRoom(bool on, int paint = 0)
        {
            if (!on) { if (_room != null) { Destroy(_room.gameObject); _room = null; Unlit(); } }
            else if (_room == null) { Lit(s => Nature.Room(s, HomeSet.Back)); _room = HomeSet.Build(transform, paint); }
            else HomeSet.Paint(_room, paint);
            if (_scenery != null) _scenery.gameObject.SetActive(!on && _picture == null && _backdrop == null);
            if (_water != null) _water.SetActive(!on && _picture == null);
            if (_island != null) _island.SetActive(!on && _picture == null);
        }

        /// <summary>Bu sahnenin açtığı gerçek ışık. Ada kendi ışığını kendisi açıp kapatır (MapScreen): burada yalnız sahnenin açtığı kapanır.</summary>
        private bool _lit;
        private void Lit(Action<Stage> light) { light(this); ViewCare.Begin(); _lit = Nature.On; }
        private void Unlit() { if (!_lit) return; _lit = false; Nature.End(this); }

        private Transform _set;
        /// <summary>Ekrana özel üç boyutlu sahne (bahçe, dükkânın içi, koy). Kum adacığı, deniz ve süsler gizlenir; null: kaldırır.</summary>
        /// <param name="light">Sahnenin gerçek ışığı (<see cref="Nature.Begin"/> ya da <see cref="Nature.Room"/>); sahne kalkınca kapanır.</param>
        public Transform SetScene(Func<Transform, Transform> build, Action<Stage> light = null)
        {
            if (_set != null) { Destroy(_set.gameObject); _set = null; Unlit(); }
            if (build != null) { if (light != null) Lit(light); _set = build(transform); }
            var on = _set != null || _room != null; if (_scenery != null) _scenery.gameObject.SetActive(!on && _picture == null && _backdrop == null); if (_water != null) _water.SetActive(!on && _picture == null); if (_island != null) _island.SetActive(!on && _picture == null);
            return _set;
        }

        private Vector3 _camFrom, _camTo; private float _pitchFrom, _pitchTo, _fovFrom, _fovTo, _glide = 1f, _glideSec = 0.6f;
        /// <summary>Kamera yumuşakça yeni yerine süzülür (evde toplama ve süsleme).</summary>
        public void Glide(Vector3 to, float pitch, float fov, float sec = 0.6f)
        {
            _camFrom = Camera.transform.position; _camTo = to; _pitchFrom = Mathf.DeltaAngle(0f, Camera.transform.eulerAngles.x); _pitchTo = pitch; _fovFrom = Camera.fieldOfView; _fovTo = fov; _glide = 0f; _glideSec = Mathf.Max(0.01f, sec);
        }

        private Transform _picture, _contact;
        private GameObject _water, _island;
        private float _pictureAspect = 16f / 9f;

        /// <summary>
        /// Kumsal görselindeki (Art/pick_stage, art/scripts/beach_stage.py) deniz parıltıları (u, v; v alttan): oyunda yanıp söner.
        /// Palmiye gövdesine yakın olanlar alınmadı.
        /// </summary>
        private static readonly Vector2[] BeachGlintSpots =
        {
            new Vector2(0.934f, 0.394f), new Vector2(0.284f, 0.371f), new Vector2(0.638f, 0.435f), new Vector2(0.750f, 0.383f),
            new Vector2(0.604f, 0.374f), new Vector2(0.173f, 0.428f), new Vector2(0.838f, 0.354f), new Vector2(0.503f, 0.435f),
            new Vector2(0.360f, 0.405f), new Vector2(0.450f, 0.390f), new Vector2(0.220f, 0.385f),
        };

        /// <summary>
        /// Giriş ve tanışma ekranlarının kumsalı (24 Ekim 2026, kullanıcı: kum ve deniz daha zengin): boyalı kumsal görseli
        /// (kum tepecikleri, rüzgâr çizgileri, ıslak kum şeridi, köpük izi) + denizde canlı parıltılar + petin ayağında yumuşak gölge.
        /// Tek görsel: 3B ada sahnesinden (bulut, palmiye, ev) hafif. false: kaldırır (<see cref="Core.GameBootstrap.Route"/> her ekranda).
        /// </summary>
        public void SetBeach(bool on)
        {
            SetPicture(on ? Resources.Load<Texture2D>("Art/pick_stage") : null);
            if (on && _picture != null) BeachGlints.Add(_picture, _pictureAspect, BeachGlintSpots);
        }

        /// <summary>
        /// Petin arkasına tam ekran 3B çizim görseli (pet seçme: kumsal sahnesi; 23 Ekim 2026). Kameraya bağlı uzak bir yüzey,
        /// ekranı her oranda doldurur; adacık süsleri, düz deniz ve kum diski gizlenir (görselin kumunu/denizini örtüyordu),
        /// petin ayağına yumuşak temas gölgesi konur (gölgeyi alacak zemin yok). null: kaldırır.
        /// </summary>
        public void SetPicture(Texture2D tex)
        {
            if (_picture != null) { Destroy(_picture.gameObject); _picture = null; }
            if (_scenery != null) _scenery.gameObject.SetActive(tex == null && _backdrop == null);
            if (_water != null) _water.SetActive(tex == null);
            if (_island != null) _island.SetActive(tex == null);
            if (_contact == null && tex != null) _contact = ContactShadow.Create(transform);
            if (_contact != null) _contact.gameObject.SetActive(tex != null);
            if (tex == null || Camera == null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Picture";
            _picture = q.transform;
            _picture.SetParent(Camera.transform, false);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = InkHeart.SpriteMat(tex);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            _pictureAspect = tex.width / (float)Mathf.Max(1, tex.height);
            FitPicture();
        }

        private void FitPicture()
        {
            if (_picture == null || Camera == null) return;
            const float d = 40f;
            var h = 2f * d * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var w = h * Camera.aspect;
            float sw, sh;
            if (Camera.aspect > _pictureAspect) { sw = w; sh = w / _pictureAspect; } else { sh = h; sw = h * _pictureAspect; }
            _picture.localPosition = new Vector3(0f, 0f, d);
            _picture.localRotation = Quaternion.identity;
            _picture.localScale = new Vector3(sw * 1.02f, sh * 1.02f, 1f);
        }

        public void SetPetVisible(bool visible)
        {
            _holder.gameObject.SetActive(visible);
            if (_props != null) _props.gameObject.SetActive(visible);
            if (_contact != null) _contact.gameObject.SetActive(visible && _picture != null);
        }

        private Transform _props;

        /// <summary>Yerleşmiş ev eşyalarının kökü (toplama sırasında ön sıralar çekilir).</summary>
        public Transform HomeItems => _props;

        /// <summary>Ev eşyalarını adacığa yerleştirir (boş liste: temizler).</summary>
        public void SetHomeItems(IEnumerable<Logic.State.Placement> placements, bool expanded)
        {
            if (_props == null)
            {
                _props = new GameObject("Home").transform;
                _props.SetParent(transform, false);
            }
            HomeProps.Apply(_props, placements ?? Enumerable.Empty<Logic.State.Placement>(), expanded);
        }

        public void ClearPet()
        {
            if (Pet == null) return;
            PetModels.Release(Pet);
            Destroy(Pet.gameObject);
            Pet = null;
        }

        private PetLife _life;
        private bool _sleeping;

        /// <summary>Gece: pet uyur (gözler kapalı, yavaş nefes).</summary>
        public void SetSleeping(bool sleeping)
        {
            _sleeping = sleeping;
            if (_life != null) _life.Sleeping = sleeping;
            RealAssets.Play(Pet, sleeping ? "sleep" : "idle", false);
        }

        public void Hop()
        {
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            // gerçek modelde sevinç; evrede ek hareket varsa arada bir onlardan biri (dans, dönerek zıplama…)
            var fun = new[] { "dance", "dance2" };
            var pick = fun[UnityEngine.Random.Range(0, fun.Length)];
            if (UnityEngine.Random.value < 0.4f && RealAssets.Play(Pet, pick)) return;
            if (RealAssets.Play(Pet, "happy")) return;
            if (!UI.Theme.ReduceMotion) _hop = 1f;
        }

        /// <summary>Dans: evrenin dosyasında ne varsa (ergen/yetişkin hip-hop, YMCA; çocukta dönerek zıplama dansı), yoksa sevinç.</summary>
        public void Dance()
        {
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            var dances = new[] { "dance", "dance2" };
            var start = UnityEngine.Random.Range(0, dances.Length);
            for (var i = 0; i < dances.Length; i++) if (RealAssets.Play(Pet, dances[(start + i) % dances.Length])) return;
            if (RealAssets.Play(Pet, "happy")) return;
            if (!UI.Theme.ReduceMotion) _hop = 1f;
        }

        /// <summary>Top oyunu (K2 B): petin ayak noktası ve boyu; vuruşta sevinç.</summary>
        public Transform PetAnchor => _holder;
        public float PetHeight => 1.75f * _baseScale;

        /// <summary>Petin ayaktan en üst noktaya boyu: başının üstündeki takı da sayılır (elde tutulan ve sırttaki sayılmaz).</summary>
        public float PetTop
        {
            get
            {
                var top = PetModels.RealHeight; if (Pet == null) return top * _baseScale;
                var keep = _holder.localScale; _holder.localScale = Vector3.one;   // giriş büyümesi ölçüyü bozmasın
                var toPet = _holder.worldToLocalMatrix;
                foreach (var r in Pet.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.enabled || r.GetComponentInParent<RealCosmetic>() == null) continue;
                    var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                    var b = f.sharedMesh.bounds; var m = toPet * r.transform.localToWorldMatrix; var mid = m.MultiplyPoint3x4(b.center);
                    if (new Vector2(mid.x, mid.z).magnitude > PetModels.RealHeight * 0.3f) continue;
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (var i = 0; i < 8; i++) { var y = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
                    if (lo > PetModels.RealHeight * 0.5f) top = Mathf.Max(top, hi);
                }
                _holder.localScale = keep;
                return Mathf.Min(top, PetModels.RealHeight * 1.45f) * _baseScale;
            }
        }

        // "Oyna" oyunları (22 Aralık 2026): Okti'nin yeri ve yönü oyundan gelir
        private bool _performing;
        private Vector3 _performAt;
        private float _performYaw, _performSquash;
        public Vector3 PlayOrigin => transform.position;
        /// <param name="yaw">Dünya yönü (derece); sahnede pet kameraya bakarken 180.</param>
        public void Perform(Vector3 at, float yaw, float squash) { _performing = true; _performAt = at; _performYaw = yaw; _performSquash = squash; }
        public void EndPerform() { _performing = false; _yaw = 0f; _yawVelocity = 0f; }

        public void Bat()
        {
            if (RealAssets.Play(Pet, "happy")) return;
            if (!UI.Theme.ReduceMotion) _hop = 1f;
        }

        /// <summary>
        /// Okşama (K2 B): <see cref="StrokePet"/> açıksa basış pette başlarsa pet dönmez; parmak 1 sn pet üstünde gezinince
        /// <see cref="Petted"/> çağrılır (sürdükçe her saniye).
        /// </summary>
        public bool StrokePet;
        public Action Petted;
        private bool _stroke;
        private float _strokeT;

        /// <summary>Ekran noktası pete mi denk geliyor (ayaktan başın biraz üstüne, gövde genişliğinde)?</summary>
        public bool PetHit(Vector2 screen)
        {
            if (Pet == null || Camera == null) return false;
            var feet = (Vector2)Camera.WorldToScreenPoint(_holder.position);
            var head = PetHeadScreenPoint();
            var h = Mathf.Max(40f, head.y - feet.y);
            return screen.y > feet.y - h * 0.1f && screen.y < head.y + h * 0.15f && Mathf.Abs(screen.x - feet.x) < h * 0.55f;
        }

        private float? _face;
        /// <summary>Pet verilen açıya yumuşakça döner (0: yüzü kameraya, 150: sırtı görünür). Çocuk elle çevirince bırakır.</summary>
        public void Face(float yaw) => _face = yaw;

        /// <summary>Petin kafa üstünün ekran konumu (konuşma balonu için).</summary>
        public Vector2 PetHeadScreenPoint()
        {
            var top = _holder.position + Vector3.up * (1.75f * _baseScale);
            return (Vector2)Camera.WorldToScreenPoint(top);
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            if (_picture != null) FitPicture();   // ekran döndü / kamera görüş açısı değişti
            if (_glide < 1f)
            {
                _glide = Mathf.Min(1f, _glide + dt / _glideSec); var g = Mathf.SmoothStep(0f, 1f, _glide);
                Camera.transform.SetPositionAndRotation(Vector3.Lerp(_camFrom, _camTo, g), Quaternion.Euler(Mathf.Lerp(_pitchFrom, _pitchTo, g), 0f, 0f)); Camera.fieldOfView = Mathf.Lerp(_fovFrom, _fovTo, g);
            }
            HandleDrag(dt);

            if (_dragging) _face = null; else if (_face.HasValue) { _yaw = Mathf.LerpAngle(_yaw, _face.Value, 1f - Mathf.Exp(-6f * dt)); _yawVelocity = 0f; if (Mathf.Abs(Mathf.DeltaAngle(_yaw, _face.Value)) < 0.5f) _face = null; }
            if (!_dragging)
            {
                _yaw += _yawVelocity * dt;
                _yawVelocity = Mathf.Lerp(_yawVelocity, 0f, 1f - Mathf.Exp(-3f * dt));
            }

            _appear = Mathf.Min(1f, _appear + dt * 3.5f);
            var pop = 1f + Mathf.Sin(_appear * Mathf.PI) * 0.12f * (1f - _appear * 0.3f);
            _breath += dt * (_sleeping ? 0.9f : 2.2f);
            var breath = UI.Theme.ReduceMotion ? 1f : 1f + Mathf.Sin(_breath) * (_sleeping ? 0.03f : 0.015f);
            _hop = Mathf.Max(0f, _hop - dt * 1.6f);
            var hopY = Mathf.Sin(_hop * Mathf.PI) * 0.35f * _hop;

            _holder.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            _holder.localPosition = new Vector3(0f, hopY, 0f);
            var s = _baseScale * Mathf.SmoothStep(0.2f, 1f, _appear) * pop;
            _holder.localScale = new Vector3(s / breath, s * breath, s / breath);
            if (_performing)
            {
                _holder.position = _performAt;
                _holder.localRotation = Quaternion.Euler(0f, _performYaw - 180f, 0f);
                _holder.localScale = new Vector3(s * (1f - _performSquash * 0.6f), s * (1f + _performSquash), s * (1f - _performSquash * 0.6f));
            }
            if (_contact != null && _contact.gameObject.activeSelf)
            {
                var k = s * (1f - Mathf.Clamp01(hopY / 0.35f) * 0.3f);   // zıplayınca gölge küçülür
                _contact.localScale = new Vector3(1.3f * k, 0.95f * k, 1f);
            }
        }

        private void HandleDrag(float dt)
        {
            if (!AllowDrag) { _dragging = false; return; }
            if (Input.GetMouseButtonDown(0) && !OverUi())
            {
                _dragging = true;
                _pressPos = _lastPos = Input.mousePosition;
                _pressTime = Time.unscaledTime;
                _yawVelocity = 0f;
                _stroke = StrokePet && Petted != null && PetHit(Input.mousePosition);
                _strokeT = 0f;
            }
            if (_dragging && _stroke && Input.GetMouseButton(0))
            {
                var moved = ((Vector2)Input.mousePosition - (Vector2)_lastPos).magnitude > 0.5f;
                if (moved && PetHit(Input.mousePosition)) _strokeT += dt;
                if (_strokeT >= 1f) { _strokeT = 0f; Petted?.Invoke(); }
                _lastPos = Input.mousePosition;
            }
            else if (_dragging && Input.GetMouseButton(0))
            {
                var dx = Input.mousePosition.x - _lastPos.x;
                var deg = -dx / Mathf.Max(1f, Screen.width) * 360f;
                _yaw += deg;
                if (dt > 0f) _yawVelocity = Mathf.Lerp(_yawVelocity, deg / dt, 0.5f);
                _lastPos = Input.mousePosition;
            }
            if (_dragging && Input.GetMouseButtonUp(0))
            {
                _dragging = false;
                var total = Input.mousePosition.x - _pressPos.x;
                var quick = Time.unscaledTime - _pressTime < 0.35f;
                if (quick && Mathf.Abs(total) > Screen.width * 0.22f && Swiped != null)
                {
                    _yawVelocity = 0f;
                    Swiped(total < 0 ? -1 : 1);
                }
                else if (quick && ((Vector2)Input.mousePosition - (Vector2)_pressPos).magnitude < Screen.height * 0.03f && Tapped != null)
                    Tapped(Input.mousePosition);
            }
        }

        private static bool OverUi()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (Input.touchCount > 0) return es.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            return es.IsPointerOverGameObject();
        }

        private void OnDestroy()
        {
            ClearPet();
            if (_islandMat != null) Destroy(_islandMat);
            if (_waterMat != null) Destroy(_waterMat);
        }
    }
}
