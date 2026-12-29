using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Island;
using Pofi.Logic.Pet;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Gezilebilir ada (M5, 14 Ekim 2026 kararı: dokun-yürü + kuşbakışı).
    /// Yürü: yere dokun → pet oraya yürür; binaya dokun → kapısına yürür ve girer; parıltıya dokun → gidip toplar.
    /// Parmakla yana sürüklemek kamerayı petin çevresinde döndürür. Kuşbakışı: tüm ada, kaydırılır; dokunulan yere
    /// pet hemen gider (hızlı geçiş). Kilitli bölge gri ve "Seviye N'de açılır!" der; yeni açılanda "Yeni!".
    /// </summary>
    public sealed partial class MapScreen : ScreenBase
    {
        private int _sparkDay;
        private static IslandTerrain _terrain;   // oturum boyunca bir kez kurulur

        private MapWorld _world;
        private List<RegionView> _views;
        private readonly Dictionary<string, RectTransform> _labels = new Dictionary<string, RectTransform>();
        private bool _overview;
        private Vector2 _pan;                       // kuşbakışı kaydırma (x, z)
        private float _camYaw;                      // yürüme kamerasının pet çevresindeki açısı
        private float _runBlend;                    // 0 yürüme/durma … 1 koşma (kamera uzaklığı, görüş açısı)
        private Vector3 _camVel, _lookVel;
        private Vector3 _camPos, _camLook;
        // dokunma: her parmak ayrı izlenir. GB20-16 (kullanıcı, 2 Kasım 2026): ekranın her yeri joystick (ilk parmak),
        // ikinci parmak yalnız dokunur; sağ yarıdaki elle kamera döndürme kalktı, kamera kendiliğinden döner (TargetCamera)
        private enum Role { Stick, Tap, Pan, Pet, Look }
        private sealed class Finger { public Vector2 Press, Last; public bool Moved, Petted; public Role Role; public float Stroke; }
        private readonly Dictionary<int, Finger> _fingers = new Dictionary<int, Finger>();
        private int _stickFinger = int.MinValue;
        private readonly HashSet<int> _alive = new HashSet<int>();
        private readonly List<int> _stale = new List<int>();
        private Vector2 _press;                    // joystick merkezi (ekran pikseli)
        private bool _moved;                       // joystick sürüklendi mi
        private float _lastTouch = -10f;           // dokunma sonrası taklit fare olaylarını yok saymak için
        private float _userPitch = CamPitch;            // açık arazide bakış yüksekliği (derece); 24 Ekim 2026 kamera B: 20 → 24 (GB20: elle ayar kalktı)
        private float _lookHold;                   // sahne/ışınlanma sonrası otomatik takibin beklediği süre
        private float _stickYaw;                   // joystick yönü dokunuş başındaki kamera yönüne kilitli (dönen kamera yönü bozmasın)
        private float _village;                    // 0 açık arazi … 1 yapı yanı (bakış açısı yükselir, ev kadrajı kaplamaz)
        private SpeechBubble _toast;
        private RectTransform _labelLayer;
        private Text _modeText;
        private List<Sparkle> _sparkles = new List<Sparkle>();
        private int Day => Logic.Economy.XpSystem.DayNumber(App.LocalNow);

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            App.Stage.AllowDrag = false;
            if (_terrain == null) _terrain = new IslandTerrain(App.Map.Regions, App.Map.Terrain, App.Island);
            _views = App.Map.View(App.Level, App.State.VisitedRegions, App.Data.SunBook, App.State.SunStones);
            World.PropCuller.Radius = 95f; QualitySettings.lodBias = 1f;
            Nature.Begin(App.Stage); World.ViewCare.Begin();
            _world = MapWorld.Create(_views, _terrain);
            SeasonLook.Apply(_world, App.LocalNow);   // H6: gerçek takvimle mevsim

            // Pet: bir pencereden dönülüyorsa kaldığı yerde; yoksa en son girilen bölgenin kapısında (yoksa evin önünde) belirir
            var start = _terrain.Regions.FirstOrDefault(r => r.Id == App.State.LastRegion) ?? _terrain.Regions.FirstOrDefault(r => r.Id == "region_home");
            var (sx, sz) = start != null ? _terrain.Door(start) : (_terrain.PlazaX, _terrain.PlazaZ);
            float heading = 0f, camYaw = 0f;
            if (App.MapSpot is Core.MapSpot spot && !float.IsNaN(spot.X) && !float.IsNaN(spot.Z))
            {
                sx = spot.X; sz = spot.Z; heading = spot.Heading; camYaw = spot.CamYaw;
            }
            var def = App.Data.Pet(App.State.PetId);
            var items = App.State.Inventory.Equipped.Values.Select(App.Data.Item).Where(i => i != null).ToList();
            if (def != null) { _world.PlacePet(def, App.Growth, items, sx, sz); _world.Walker.Teleport(sx, sz, heading); _camYaw = camYaw; if (DiveScreen.CameUp) _world.Walker.Emerge(); }
            DiveScreen.CameUp = false;

            if (App.Levels.IsUnlocked(Sparkles.UnlockId, App.Level))
            {
                _sparkDay = Day; _sparkles = Sparkles.Open(App.State.Sparkles, Day, Sparkles.ForDay(Day, App.State.ChildId, App.Level,
                    App.Data.Collection, _terrain));
                foreach (var sp in _sparkles) _sparkleObjs[sp.Index] = _world.AddSparkle(sp.Index, sp.X, sp.Z, !App.State.Collection.Contains(sp.EntryId));
            }

            // O3 günün küçük sürprizleri: bugün alınmamış olanlar adada belirir
            var todays = Logic.Story.DailySurprises.ForDay(App.Data.Story.Surprises, Day, App.State.ChildId, App.Level);
            _surprises = Logic.Story.SurprisePlaces.Place(todays, Day, App.State.ChildId, _terrain);
            AddIsletSurprise(todays);
            BouncePad.PlaceAll(_world);
            WindColumn.PlaceAll(_world);
            _rings = SkyRings.Create(_world);
            BuildFinds();
            CrabCaravan.Place(_world); Tortoises.Place(_world);
            if (_world.Walker != null) { BindWalker(); }
            var taken = App.State.Story.SurpriseDay == Day ? App.State.Story.SurprisesTaken : null;
            for (var i = 0; i < _surprises.Count; i++)
            {
                var sp = _surprises[i];
                if (taken != null && taken.Contains(sp.Def.Id)) continue;
                SurpriseView.Create(_world.transform, i, sp.Def.Kind, new Vector3(sp.X, _terrain.Height(sp.X, sp.Z), sp.Z)); _world.Plants?.KeepClear(sp.X, sp.Z, 1.6f);   // otların arasında kaybolmasın
            }

            // H2 posta kutusu: Evim'in kapısının yanında; okunmamış mesajda bayrak kalkık
            var home = _terrain.Regions.FirstOrDefault(r => r.Id == "region_home");
            if (home != null)
            {
                var (hx, hz) = _terrain.Door(home);
                var d = new Vector2(hx - home.X, hz - home.Z); d = d.sqrMagnitude > 0.01f ? d.normalized : Vector2.up;
                var side = new Vector2(-d.y, d.x) * 2.6f;
                var mx = hx + side.x; var mz = hz + side.y;
                _mailbox = Mailbox.Create(_world.transform, new Vector3(mx, _terrain.Height(mx, mz), mz), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
                _mailbox.Unread = App.MailUnread > 0 || App.PendingGifts.Count > 0;   // ebeveyn mesajı ya da hediye paketi
                _terrain.BlockLate(mx, mz, 0.5f);      // direğin içinden geçilmez
            }

            BuildResidents();   // K: Kıskaç, Mavi, Pus (3B)
            BuildWonders();     // kumsaldaki kova, tapınakta yaprak dansı, Pus'un yağmuru (23 Aralık 2026)
            BuildVoyage();      // keşif teknesi (22 Aralık 2026)
            _world.gameObject.AddComponent<World.SeaLife>().Init(_world, id => App.State.Counters.Total("friend_" + id) > 0,
                () => _overview || _cine || StoryPlayer.Playing);   // tanışılan deniz dostları açıkta görünür
            _labelLayer = Ui.Fill(Root, "Labels"); _rootGroup = Root.gameObject.GetComponent<CanvasGroup>(); if (_rootGroup == null) _rootGroup = Root.gameObject.AddComponent<CanvasGroup>(); _rootGroup.alpha = 0f;   // ilk karede yer adları daha yerine konmadı: köşede üst üste görünüyordu (28 Aralık 2026)
            BuildRequests();   // H4: adalı istekleri (kapıda baloncuk)
            foreach (var v in _views) _labels[v.Region.Id] = Label(v);
            BuildPlaceLabels();
            BuildHereMarker();
            BuildMapPin();       // GB18-8: kuşbakışında sıradaki işin yeri
            BuildStoneBeacon();  // GB18-5: sıradaki sisin üstünde taş rozeti / ekran kenarında yön
            BuildBoardBalloon();
            BuildGather();   // kütük/çalı/taş + kulübe yeri, nesne üstü baloncuklar
            BuildCampfire(); // kamp ateşinin coşkusu kayıttan (GB18)

            BuildHud();
            _toast = Bubble();

            SnapCamera();
            if (Onboarding.Pending(App.State, Onboarding.Walk) || Onboarding.Pending(App.State, Onboarding.Look)) _toast.Say(T("map.hint_walk"));      // yürümeyi bilen çocuğa her girişte söylenmez (el o sırada başka yeri gösteriyordu)
            if (_mailbox != null) RefreshMailFlag();   // baloncuk kurulduktan sonra: sahte arka uç eşzamanlı döner
            if (Guide.HutFogLost(App.State, App.Level)) App.RecordActivity(Guide.HutFogCleared);   // sis kalkarken oyun kapanmıştı
            CatchUpMavi();   // GB17: Mavi'nin sahnesi artık olayla; rehberi kapalı eski oyuncuda sayılır
            StartCoroutine(StoryCheck());
            _built = true;   // Ö4: sırası gelen hikâye sahnesi
            StartQuestGo();  // GB20-5: görev penceresinde dokunulan oyun görevi
        }

        private SkyRings _rings;
        private void ToggleMode()
        {
            _overview = !_overview;
            if (_overview && _world.Walker != null) { _stickFinger = int.MinValue; _fingers.Clear(); EndStick(); _world.Walker.Steer(Vector2.zero); _world.Walker.Stop(); }   // harita açıkken yürümez, varınca sayfa açılmaz
            if (_overview) WideView(true);   // dönüşte kamera yere yaklaşınca daralır (UpdateCamera)
            if (_overview)
            {
                TipDone(Onboarding.Overview); TipDone(Onboarding.MapFar);
                if (_coach != null && _coach.Id.StartsWith("guide_")) { _coach.Done(); _coach = null; }   // harita açıkken ada eli yerine im eli
            }
            else TipDone(null);
            if (_modeText != null) { _modeText.text = T(_overview ? "map.walk" : "map.overview"); GoldKit.FitRibbon(_modeText); }
            // GB20-8 (kullanıcı, 2 Kasım 2026: "haritadan nasıl çıkılacağı belli değil"): harita açıkken aynı düğme ayakkabı + "Yürü";
            // yürürken harita simgesi (benchmark: durum simgeyle gösterilir, yazı tek başına değil — UK GDS aç/kapa düğmesi kılavuzu)
            if (_mapIcon != null)
            {
                GoldKit.SetIcon(_mapIcon, _overview ? "act_walk" : "ui_map");
                var ex = _mapIcon.GetComponent<Extrude>();
                if (ex != null) { ex.Color = Theme.Hex(_overview ? "#9A2E25" : "#7A4A12"); _mapIcon.SetVerticesDirty(); }
                Bump.Play(_mapIcon.transform, 0.25f);
            }
            RefreshTracker();
            if (_world.Walker != null) _world.Walker.Steer(Vector2.zero);
            if (_overview) _pan = _terrain.Baked != null ? new Vector2(0f, -18f) : new Vector2(0f, _terrain.Def.Cz - 6f);   // kuşbakışı: adanın ortası
            // ilk açılışlarda el ayakkabıyı gösterir, ses "Ayakkabıya dokun: yürümeye dön!" der (GB20-17: yazı değil el + ses);
            // haritadan bir kez yürüyerek dönen çocuğa bir daha gösterilmez. Rehberin harita imi eli (MapPin) önceliklidir.
            const string exitSeen = "map_exit";
            if (_overview && !App.State.SeenTips.Contains(exitSeen) && _coach == null
                && (!Onboarding.Pending(App.State, Onboarding.MapPin) || PinTarget(out _) == null))
                _coach = Coach.Show(Root, exitSeen, T("map.exit_tip"), Logic.App.TipGesture.Tap, () => UiScreen(_mapBtn), null, 4);
            if (!_overview && !App.State.SeenTips.Contains(exitSeen)) { App.State.SeenTips.Add(exitSeen); App.Save(); }
        }

        // onaylı v6 haritasındaki alt yer adları (bölge değil, yalnız kuşbakışında; koyu yeşil hap): spots anahtarı ya da sabit nokta
        private static readonly (string Key, float X, float Z)[] Places =
        {
            ("temple", 0f, -6f), ("spire", 0f, 0f), ("canyon", 0f, 0f), ("lake", 0f, 0f), ("bluebell", 0f, 0f),
            ("forest", 0f, 0f), ("camp", 0f, 0f), ("@ski_piste", -46f, 47f), ("@sea_stack", 76f, -52f),
        };
        private readonly List<(RectTransform Rt, Vector3 At)> _places = new List<(RectTransform, Vector3)>();

        private void BuildPlaceLabels()
        {
            var lay = _terrain.Baked?.Layout;
            if (lay == null) return;
            foreach (var (key, x, z) in Places)
            {
                float px, pz;
                if (key[0] == '@') { px = x; pz = z; }
                else if (lay.Spots.TryGetValue(key, out var s) && s.Length >= 2) { px = s[0] + x; pz = s[1] + z; }
                else continue;
                var id = key.TrimStart('@');
                var rt = Ui.Rect(_labelLayer, "place_" + id, Vector2.zero, new Vector2(260f, 52f));
                rt.pivot = new Vector2(0.5f, 0f);
                Candy.Tag(rt, T("place." + id), new Color(0.13f, 0.27f, 0.24f, 0.86f), 24, 52f);
                _places.Add((rt, _world.World(px, pz) + Vector3.up * 3f));
            }
        }

        // ------------------------------------------------------------------ "Buradasın" (kullanıcı, 24 Ekim 2026)
        // Kuşbakışında Okti'nin yeri: altın çerçeveli yüz rozeti + aşağı bakan uç + kırmızı kurdele, ayağının altında genişleyen altın halka.
        private RectTransform _here, _hereBob, _hereRing;

        private RectTransform _hereTag;
        private void BuildHereMarker()
        {
            _hereRing = Ui.Rect(_labelLayer, "HereRing", Vector2.zero, new Vector2(170f, 64f));
            var ri = _hereRing.gameObject.AddComponent<Image>(); ri.sprite = GoldKit.Annulus; ri.color = new Color(1f, 0.82f, 0.3f, 0.9f); ri.raycastTarget = false;
            _here = Ui.Rect(_labelLayer, "Here", Vector2.zero, new Vector2(124f, 124f));
            _here.pivot = new Vector2(0.5f, 0f);
            _hereBob = Ui.Fill(_here, "Bob");
            var tip = Ui.Rect(_hereBob, "Tip", new Vector2(0.5f, 0f), new Vector2(40f, 40f), new Vector2(0f, 6f));
            tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ti = tip.gameObject.AddComponent<Image>(); ti.color = Theme.Hex("#E9A62A"); ti.raycastTarget = false;   // aşağı bakan altın uç
            var face = Ui.Rect(_hereBob, "Face", new Vector2(0.5f, 0f), new Vector2(124f, 124f), new Vector2(0f, 82f));
            var inner = GoldKit.RimDisc(face, Theme.Hex("#9EE0FF"), Theme.Hex("#3E92F2"), 6f);
            var pic = Ui.Portrait(App.State.PetId);
            if (pic != null)
            {
                inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pi = Ui.Rect(inner, "Pic", new Vector2(0.5f, 0.5f), new Vector2(116f, 116f), new Vector2(0f, -3f)).gameObject.AddComponent<Image>();
                pi.sprite = pic; pi.preserveAspect = true; pi.raycastTarget = false;
            }
            _hereTag = (RectTransform)GoldKit.Ribbon(_hereBob, T("map.here"), GoldKit.Tone.Red, 54f, 32, new Vector2(0.5f, 0f), new Vector2(0f, 156f)).transform.parent;
            _here.gameObject.SetActive(false); _hereRing.gameObject.SetActive(false);
        }

        // Pano balonu (Ev Görevleri B'nin iyi yanı): ailenden yapılacak görev varken adadaki panonun üstünde süzülen krem balon,
        // içinde pano simgesi ve sayı; dokununca Görevler penceresi. Görev kalmayınca kaybolur.
        private RectTransform _boardBalloon;
        private Text _boardNum;
        private int _boardCount;

        private void BuildBoardBalloon()
        {
            if (!_world.Regions.ContainsKey("region_task_board")) return;
            _boardBalloon = Ui.Rect(_labelLayer, "BoardBalloon", Vector2.zero, new Vector2(150f, 150f));
            _boardBalloon.pivot = new Vector2(0.5f, 0f);
            var bob = Ui.Fill(_boardBalloon, "Bob");
            bob.gameObject.AddComponent<Hover3D>().Amp = 10f;
            var tail = Ui.Rect(bob, "Tail", new Vector2(0.5f, 0f), new Vector2(34f, 34f), new Vector2(0f, 4f));
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ti = tail.gameObject.AddComponent<Image>(); ti.color = Theme.Hex("#F2B63A"); ti.raycastTarget = false;
            var disc = Ui.Rect(bob, "Disc", new Vector2(0.5f, 0f), new Vector2(130f, 130f), new Vector2(0f, 84f));
            GoldKit.RimDisc(disc, Theme.Hex("#FFFDF2"), Theme.Hex("#FBE6B0"), 6f);
            Ui.IconImage(disc, "ui_board", new Vector2(0.5f, 0.5f), 92f);
            _boardNum = GoldKit.Gem(disc, 52f);
            var hit = _boardBalloon.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
            var b = _boardBalloon.gameObject.AddComponent<Button>(); b.targetGraphic = hit; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Audio.Sfx.Play(Audio.SfxKind.Tap); QuestPanel(); });
            _boardBalloon.gameObject.AddComponent<PressBounce>();
            _boardBalloon.gameObject.SetActive(false);
        }

        private void UpdateBoardBalloon(Camera cam, UiFrame ui, Vector3 petPos)
        {
            if (_boardBalloon == null || !_world.Regions.TryGetValue("region_task_board", out var t)) return;
            var lh = _world.LabelHeights.TryGetValue("region_task_board", out var hh) ? hh : 2.5f;
            // yakında panonun yanında, tahtanın boyunda (kullanıcı GB17-6: çok yukarıdaydı, ancak uzaktan görünüyordu); haritada üstünde
            var at = _overview ? t.position + Vector3.up * (lh + 1.2f)
                : t.position + Vector3.up * Mathf.Min(lh * 0.55f, 1.8f) + cam.transform.right * 2.2f;
            var sp = cam.WorldToScreenPoint(at);
            var on = _boardCount > 0 && !_cine && sp.z > 0f && (_overview || Vector3.Distance(t.position, petPos) < 45f);
            if (on && !_overview && (ui.X(sp.x) < 50f || ui.X(sp.x) > Root.rect.width - 50f)) on = false;      // kenarda yarısı kesik durmasın
            if (_boardBalloon.gameObject.activeSelf != on) { _boardBalloon.gameObject.SetActive(on); if (on) Bump.Play(_boardBalloon, 0.3f); }
            if (!on) return;
            _boardBalloon.anchoredPosition = new Vector2(ui.X(sp.x), _overview ? ui.Y(sp.y) : Mathf.Min(ui.Y(sp.y), Root.rect.height - LabelRoom(ui.X(sp.x), 75f) - 160f));
            _boardNum.text = _boardCount.ToString();
        }

        private void UpdateHereMarker(Camera cam, UiFrame ui)
        {
            if (_here == null) return;
            var w = _world.Walker;
            var on = _overview && w != null;
            if (on)
            {
                var foot = cam.WorldToScreenPoint(w.transform.position);
                var head = cam.WorldToScreenPoint(w.transform.position + Vector3.up * 2.2f * w.transform.lossyScale.y);
                on = foot.z > 0f;
                _here.anchoredPosition = new Vector2(ui.X(head.x), ui.Y(head.y) + 10f);
                _hereRing.anchoredPosition = new Vector2(ui.X(foot.x), ui.Y(foot.y));
                var ha = _here.anchoredPosition; _hereTag.anchoredPosition = new Vector2(0f, HudClear.Free(ha.x, ha.y + 183f, 110f, 34f, _hudRects) ? 156f : -96f);      // üstte sayaç varsa yazı Okti'nin altına geçer
                var t = Mathf.Repeat(Time.unscaledTime, 1.4f) / 1.4f;   // halka dışa doğru açılıp söner
                _hereRing.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.5f, t);
                _hereRing.GetComponent<Image>().color = new Color(1f, 0.82f, 0.3f, 0.9f * (1f - t));
                _hereBob.anchoredPosition = new Vector2(0f, Theme.ReduceMotion ? 0f : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) * 14f);
            }
            if (_here.gameObject.activeSelf != on) { _here.gameObject.SetActive(on); _hereRing.gameObject.SetActive(on); if (on) Bump.Play(_here, 0.3f); }
        }

        private readonly List<(RectTransform rt, float z, bool on)> _tags = new List<(RectTransform, float, bool)>();
        private static readonly System.Comparison<(RectTransform rt, float z, bool on)> TagNear = (a, b) => a.z.CompareTo(b.z);

        /// <summary>Adadaki yazının üst sınırı (ekranın üstünden pay): gösterge şeridinin, sağ kenarda Posta simgesinin altına iner; simgenin arkasında kalmaz.</summary>
        private float LabelRoom(float x, float half)
        {
            if (_mailWrap == null || !_mailWrap.gameObject.activeSelf) return 282f;
            var left = Root.rect.width - 190f - half;
            return Mathf.Lerp(282f, 257f * G + 72f, Mathf.InverseLerp(left - 120f, left, x));
        }

        private readonly Dictionary<string, Vector2> _tagOff = new Dictionary<string, Vector2>();

        /// <summary>Yer adının üst kenarı (adın ortasından): üstündeki "Oyna!" ve "Yeni!" ile birlikte.</summary>
        private static float TagTop(RectTransform tag) { var play = tag.Find("Play") != null; return tag.Find("New") != null ? (play ? 185f : 83f) : play ? 130f : 32f; }

        /// <summary>
        /// Yer adı, üstündeki düğmelerle birlikte göstergelerin yanına kayar (28 Aralık 2026: "Acıktım" etiketi yeşil "Oyna!"yı örtüyordu).
        /// false: yakında boş yer yok, ad o an gizlenir.
        /// </summary>
        private bool ClearTag(string id, RectTransform rt, ref Vector2 tag)
        {
            HudRects(); var up = TagTop(rt); float hw = Mathf.Max(rt.sizeDelta.x * 0.5f, up > 100f ? 126f : 0f) + 6f, hh = (up + 32f) * 0.5f + 4f;
            // yere arkadan yaklaşırken ad ve "Oyna!" arkadaşın yüzüne binmez, başının üstüne çıkar (28 Aralık 2026); sınırda gidip gelmesin diye çıkmış ad biraz geç iner
            var pet = PetBox(); var had = _tagOff.TryGetValue(id, out var before) && before.y > 40f ? 24f : -14f;
            var lift = pet.X1 > pet.X0 && tag.x + hw + had > pet.X0 && tag.x - hw - had < pet.X1 && tag.y < pet.Y1 && tag.y + 32f + up > pet.Y0 ? pet.Y1 + 6f - tag.y : 0f;
            float x = tag.x, y = tag.y + 32f + lift + (up - 32f) * 0.5f, x0 = x, y0 = y;      // adın dayanağı alt kenarıdır (kutu 32 birim aşağıda sayılınca ad "Acıktım"ın, "Yeni!" sayacın altında kalıyordu)
            if (!HudClear.Push(ref x, ref y, hw, hh, _hudRects, Root.rect.width, Root.rect.height) || Mathf.Abs(x - x0) + Mathf.Abs(y - y0) > 280f) { _tagOff.Remove(id); return false; }
            var to = new Vector2(x - x0, y - y0 + lift); var off = _tagOff.TryGetValue(id, out var was) ? Vector2.Lerp(was, to, 1f - Mathf.Exp(-9f * Time.deltaTime)) : to;
            _tagOff[id] = off; tag += off; return true;
        }

        private static bool TagsMeet(RectTransform a, RectTransform b)
        {
            var d = a.anchoredPosition - b.anchoredPosition;
            return Mathf.Abs(d.x) < (a.sizeDelta.x + b.sizeDelta.x) * 0.5f - 12f && Mathf.Abs(d.y) < 60f;
        }

        /// <summary>Ad, panonun balonunun arkasında mı kalıyor? Öyleyse yazının yarısı okunmaz; balon panoyu zaten gösterir (27 Aralık 2026).</summary>
        private bool UnderBoard(RectTransform tag)
        {
            if (_boardBalloon == null || !_boardBalloon.gameObject.activeSelf) return false;
            var d = tag.anchoredPosition - _boardBalloon.anchoredPosition;      // ikisinin de dayanağı alt ortası
            return Mathf.Abs(d.x) < tag.sizeDelta.x * 0.5f + 60f && d.y > -56f && d.y < 146f;
        }

        private RectTransform Label(RegionView v)
        {
            var rt = Ui.Rect(_labelLayer, v.Region.Id, new Vector2(0f, 0f), new Vector2(300f, 64f));
            rt.pivot = new Vector2(0.5f, 0f);
            // yer adı: yarı saydam şeker etiket (açık: deniz mavisi, kilitli: gri), oyun yazı tarzı
            var text = v.Unlocked ? v.Region.Name
                : v.Spot != null && v.StonesLeft > 0 ? v.Region.Name + " · " + T("map.stones_short", v.StonesLeft)   // Güneş Taşı ile açılır (sis önce kalkar)
                : v.OnHold ? v.Region.Name + " · " + T("map.soon_short")                          // oyunu beklemede (GameHold)
                : v.Region.Name + " · Sv " + v.UnlockLevel;
            GoldKit.PaperTag(rt, text, 64f, 30, !v.Unlocked);      // yırtık kâğıt etiket, kapalı yer soluk (25 Aralık 2026)
            var hasPlay = v.Unlocked && IsPlayPlace(v.Region);
            if (hasPlay)
            {
                // oyun yerinin üstünde "Oyna!" çağrısı
                var play = Ui.Rect(rt, "Play", new Vector2(0.5f, 1f), new Vector2(220f, 84f), new Vector2(0f, 56f));
                GoldKit.RimCapsule(play, Theme.Hex("#58B63E"), Theme.Hex("#2B7D2A"));
                GoldKit.Caption(play, T("hud.play"), 84f, 44, new Vector2(0.5f, 0.5f), Vector2.zero);
                Hover.On(play, 7f, 0.07f);
                // düğme gibi görünüyor, düğme gibi de çalışır: dokununca arkadaş kapıya yürür ve girer (28 Aralık 2026; eskiden arkadaki nesneye dokunulmuş sayılıyordu)
                var hit = Ui.Fill(play, "Hit").gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0.004f); hit.raycastTarget = true;
                var pb = play.gameObject.AddComponent<Button>(); pb.targetGraphic = hit; pb.transition = Selectable.Transition.None;
                pb.onClick.AddListener(() =>
                {
                    if (_overview) { _toast.Say(T("map.overview_walk", v.Region.Name)); return; }
                    if (_cine || _world.Walker == null) return;
                    Audio.Sfx.Play(Audio.SfxKind.Tap); var (dx, dz) = _terrain.Door(v.Region); GoTo(dx, dz, () => EnterRegion(v));
                });
            }
            if (v.IsNew)
            {
                // "Oyna!" baloncuğu varsa onun üstünde (üst üste binip ikisi de okunmuyordu)
                var badge = Ui.Rect(rt, "New", new Vector2(0.5f, 1f), new Vector2(120f, 50f), new Vector2(0f, hasPlay ? 128f : 26f));
                GoldKit.RimCapsule(badge, Theme.Hex("#E2463C"), Theme.Hex("#A51D1C"), 3f);
                GoldKit.Caption(badge, T("map.new"), 50f, Th.Font(26), new Vector2(0.5f, 0.5f), Vector2.zero);
                Hover.On(badge, 5f, 0.08f);
            }
            return rt;
        }

        // ------------------------------------------------------------------ kamera

        private readonly Logic.Island.FollowCam _follow = new Logic.Island.FollowCam();
        private float _backBlend, _stickStart;
        private Vector3 _aheadDir;

        private float _glideBlend;

        private void TargetCamera(out Vector3 pos, out Vector3 look, out float fov)
        {
            if (_cine)
            {
                pos = _cinePos; look = _cineLook; fov = _cineFov; if (_set != null) FilmKeep(_set, pos, ref look, ref fov);
                return;
            }
            if (_overview || _world.Walker == null)
            {
                var c = _overview ? _pan : new Vector2(_terrain.PlazaX, _terrain.PlazaZ + 6f);
                look = MapWorld.Origin + new Vector3(c.x, 0f, c.y + 4f);
                var big = _terrain.Baked != null ? 2.1f : 1f;   // v6 ada 2,5 kat büyük: kuşbakışı daha yüksekten
                pos = look + new Vector3(0f, 44f, -34f) * big;
                fov = 40f;
                return;
            }
            // Profesyonel üçüncü şahıs kamera (yay-kol): petin arkasından ~20° yükseklikte, pet kadrajın alt üçte birinde,
            // gidilen yöne biraz önden bakar; koşarken hafif uzaklaşır; yön ölü bölge ile yavaşça izlenir (çocukta baş dönmesi yok);
            // bina/zemin araya girerse kamera öne kayar.
            var w = _world.Walker;
            var p = w.transform.position;
            var scale = w.transform.lossyScale.y;
            var hgt = PetModels.RealHeight * scale;
            var running = w.Moving || w.Steering;
            _lookHold = Mathf.Max(0f, _lookHold - Time.deltaTime);
            var dt = Time.deltaTime;
            // GB21-2 "hep arkadan" (Logic/Island/FollowCam; eski GB20 paralel kamerası kameraya doğru yürürken dönmüyordu, çocuk
            // gittiği yeri göremiyordu): yürürken kamera Okti'nin arkasına döner; kameraya doğru yürürken önce görüş açılır.
            var byStick = _stickFinger != int.MinValue && w.Steering;
            _follow.SpeedScale = App.State?.Settings != null && App.State.Settings.SlowCamera ? 0.5f : 1f;
            if (w.FacingChild) _lookReturn = false;
            w.HoldTurn = _lookReturn || _lookHold > 0f || CountRole(Role.Look) > 0;
            if (_lookHold <= 0f && _lookReturn && !running && CountRole(Role.Look) == 0)
            {
                // elle baktıktan sonra (Okti dururken) kamera yavaşça arkasına döner
                _camYaw = Mathf.MoveTowardsAngle(_camYaw, w.Heading, LookReturnSpeed * _follow.SpeedScale * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(_camYaw, w.Heading)) < 2f) _lookReturn = false;
            }
            else if (_lookHold <= 0f && CountRole(Role.Look) == 0) { _lookReturn = false; _camYaw = _follow.Step(_camYaw, w.Heading, running, byStick, byStick ? Time.unscaledTime - _stickStart : 99f, dt); }
            if (CountRole(Role.Look) > 0) _lookHold = LookReturnAfter;
            _backBlend = Mathf.MoveTowards(_backBlend, running && _follow.Back ? 1f : 0f, dt / 0.3f);
            _runBlend = Mathf.MoveTowards(_runBlend, running ? 1f : 0f, Time.deltaTime * 1.5f);
            _wallYaw = Mathf.MoveTowards(_wallYaw, w.Swimming || w.Gliding || w.Performing ? 0f : WallSide(p + Vector3.up * (hgt * 0.9f), 5.2f * Mathf.Max(0.85f, scale)), Logic.Island.WallCam.Speed * dt);
            var fwd = Quaternion.Euler(0f, _camYaw + _wallYaw, 0f) * Vector3.forward;
            _glideBlend = Mathf.MoveTowards(_glideBlend, w.Gliding ? 1f : 0f, dt / (w.Gliding ? 0.7f : 0.45f));
            var gb = Mathf.SmoothStep(0f, 1f, _glideBlend);      // süzülürken görüş açılır, ada ayakların altında kalır
            // durunca yakınlaşır (Okti çocuğa döner), dalarken suya iner
            _closeBlend = Mathf.MoveTowards(_closeBlend, !running && w.IdleFor > 3.2f && !w.Swimming && !w.Performing ? 1f : 0f, dt / (running ? 0.8f : 2.2f));
            _diveBlend = Mathf.MoveTowards(_diveBlend, w.Under ? 1f : 0f, dt / 0.45f);
            var cb = Mathf.SmoothStep(0f, 1f, _closeBlend);
            var dist = (1f - 0.17f * cb - 0.12f * _diveBlend) * (1f + 0.35f * gb) * Mathf.Lerp(4.3f, 4.6f, _runBlend) * Mathf.Max(0.85f, scale) * CamDistMul * (1f + 0.15f * _backBlend);   // kameraya doğru yürürken %15 geri
            var pivot = p + Vector3.up * (hgt * 0.9f);
            // önden bakış YÜRÜME yönünde (GB21-2; eskiden kamera yönündeydi, kameraya doğru yürürken bakış noktası Okti'nin arkasında
            // kalıyordu): yürürken 1,5 m, koşarken 2,5 m; dururken kameranın önü
            var head = Quaternion.Euler(0f, w.Heading, 0f) * Vector3.forward;
            var aheadDir = Vector3.Slerp(fwd, head, running ? 1f : 0f);
            _aheadDir = Vector3.Slerp(_aheadDir.sqrMagnitude < 0.01f ? fwd : _aheadDir, aheadDir, 1f - Mathf.Exp(-4f * dt));
            var ahead = running ? Mathf.Lerp(1.5f, 2.5f, Mathf.Clamp01(w.SpeedRatio)) : 1.3f;
            look = p + Vector3.up * (hgt * 0.55f) + _aheadDir * ahead;   // pet ekranın alt-ortasında, gidilen yer görünür
            // GB20-4 (kullanıcı: "evin yanında ev kamerayı dolduruyor, Mavi kocaman"): yapı yanında bakış 24° → 33° yükselir
            // (köy kamerası); araya giren yapı/ağaç CameraClear ile solar, kamera öne çekilmez. Yalnız arazi (tepe) kapatırsa
            // önce açı yükselir (32°, 40°, 50°), sonra en çok %30 yaklaşır. Adalılar, posta kutusu, parıltı engel sayılmaz
            // (Mavi'nin dokunma kapsülü petin yanında süzülürken kamerayı 2,8 m'ye çekiyordu).
            _userPitch = Mathf.Max(CamPitch, CamMinPitch);
            _village = Mathf.MoveTowards(_village, NearBuilding(w.Position), dt * 0.8f);
            var basePitch = Mathf.Lerp(_userPitch, Mathf.Max(_userPitch, CamVillagePitch), Mathf.SmoothStep(0f, 1f, _village));
            basePitch = Mathf.Lerp(basePitch, Mathf.Max(basePitch, 30f), Mathf.SmoothStep(0f, 1f, _backBlend));   // kameraya doğru: yukarıdan bak
            basePitch = Mathf.Lerp(basePitch, CamGlidePitch, gb);
            basePitch = Mathf.Lerp(basePitch, 9f, Mathf.Max(_diveBlend, 0.4f * cb));
            float targetPitch = basePitch;
            var found = false;
            foreach (var p0 in BoomPitches)
            {
                var pitch = Mathf.Max(p0, basePitch);
                if (CameraBlocked(pivot, Boom(pitch, fwd), dist, out _)) continue;
                targetPitch = pitch; found = true; break;
            }
            _camPitch = Mathf.Lerp(_camPitch, found ? targetPitch : 42f, 1f - Mathf.Exp(-3f * dt));
            fwd = Quaternion.Euler(0f, _camYaw + _wallYaw, 0f) * Vector3.forward;
            var dir = Boom(_camPitch, fwd);
            if (CameraBlocked(pivot, dir, dist, out var hitDist)) dist = Mathf.Max(dist * 0.7f, hitDist - 0.3f);
            pos = pivot + dir * dist;
            float fx = pos.x - MapWorld.Origin.x, fz = pos.z - MapWorld.Origin.z;      // kamera ne yere ne suya girer
            var floor = _world.transform.TransformPoint(new Vector3(0f, Mathf.Max(_terrain.Height(fx, fz) + 0.8f, _terrain.WaterLevel(fx, fz) + 0.55f), 0f)).y;
            if (pos.y < floor) pos.y = floor;
            var sight = pos - pivot; var far = sight.magnitude;      // yar dibinde: arkadaş kayanın ardında kalıyorsa kamera kayanın önüne geçer (28 Aralık 2026)
            if (far > 1.7f && SightBlocked(pivot, sight / far, far, out var wall)) pos = pivot + sight / far * Mathf.Max(1.6f, wall - 0.3f);
            fov = Mathf.Lerp(52f, 54f, _runBlend) + CamFovAdd + 6f * gb;   // durunca görüş daralmasın (kullanıcı geri bildirimi)
            if (CamLookUp != 0f) look += Vector3.up * CamLookUp;
            // yokuş: tırmanırken bakış yola ve tepeye kalkar, inerken aşağıdaki manzaraya iner (yumuşak; adım adım sallanmaz)
            var ax = p.x - MapWorld.Origin.x + _aheadDir.x * 5f; var az = p.z - MapWorld.Origin.z + _aheadDir.z * 5f;
            var rise = gb > 0f ? 0f : Mathf.Clamp((_terrain.Height(ax, az) - (p.y - _world.transform.position.y)) * 0.32f, -0.9f, 1.3f);
            if (rise > 0f && !_terrain.LineWalkable(p.x - MapWorld.Origin.x, p.z - MapWorld.Origin.z, ax, az)) rise = 0f;     // önü yar: çıkılacak yol yok, bakış göğe kalkmaz (28 Aralık 2026)
            _rise = Mathf.Lerp(_rise, rise, 1f - Mathf.Exp(-2.2f * dt));
            look += Vector3.up * _rise;
            // yar dibinde kamera yaklaşınca arkadaş ekranın altından taşıyordu (yalnız başı görünüyordu): ayakları hep karede kalır
            if (!_overview) look.y = p.y + Logic.Island.FollowCam.KeepFeet(pos.y - p.y, FlatLength(pos - p), look.y - p.y, FlatLength(look - pos), fov);
        }
        private static float FlatLength(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        /// <summary>
        /// Kamera (madde 14; kullanıcı 24 Ekim 2026 "önerini uygula" = B: 1,35× uzak, 24° bakış, görüş +4°, bakış noktası +0,4 m —
        /// Okti büyük kalır, ağaçların tepesi ve önündeki yol görünür). Ayıklama "cam" ile denenir.
        /// </summary>
        public static float CamDistMul = 1.22f, CamMinPitch, CamFovAdd = 3f, CamLookUp = 0.4f;

        /// <summary>
        /// 22 Aralık 2026 (kullanıcı: referans oyunda "oyunun içindeymiş gibi"): kamera yere indi. Ölçü (referans kareleri): eğim 10–17°,
        /// ufuk üstten %30, kahraman ekranın %21–25'i ve üstten %64'te. Eski 24° tepeden bakıyor, gökyüzü ve ağaç tepesi görünmüyordu.
        /// Yapı yanında 33 → 21°, süzülürken 31 → 15° (ufuk ve ada birlikte görünür).
        /// </summary>
        public static float CamPitch = 14f, CamVillagePitch = 21f, CamGlidePitch = 15f;
        private float _rise, _closeBlend, _diveBlend;

        private static readonly float[] BoomPitches = { 10f, 20f, 30f, 42f };
        private float _camPitch = CamPitch;

        /// <summary>Okti bir yapının yanında mı (1: kenarına 3 m, 0: 12 m ve öte)?</summary>
        private float NearBuilding(Vector2 at)
        {
            var best = 0f;
            foreach (var r in _terrain.Regions)
            {
                if (r.Id == "region_swim_cove") continue;   // koy havuzu yapı değil
                var d = Vector2.Distance(at, new Vector2(r.X, r.Z)) - r.Size * 0.5f;
                var f = 1f - Mathf.Clamp01((d - 3f) / 9f);
                if (f > best) best = f;
            }
            return best;
        }

        private static Vector3 Boom(float pitchDeg, Vector3 fwd)
        {
            var e = pitchDeg * Mathf.Deg2Rad;
            return -fwd * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e);
        }

        /// <summary>Pivot → kamera yönünde görüşü kapatan arazi var mı? Yalnız zemin sayılır: yapılar ve ağaçlar CameraClear ile
        /// solar; pet, adalılar, posta kutusu, parıltı, toplama noktaları sayılmaz.</summary>
        private static readonly RaycastHit[] _camHits = new RaycastHit[48];
        private static bool CameraBlocked(Vector3 pivot, Vector3 dir, float dist, out float hitDist)
        {
            hitDist = dist;
            var n = Physics.SphereCastNonAlloc(pivot, 0.35f, dir, _camHits, dist, ~0, QueryTriggerInteraction.Ignore);   // her karede: bellek ayırmaz
            var blocked = false;
            for (var i = 0; i < n; i++)
            {
                var h = _camHits[i];
                if (h.collider.gameObject.name != "ground") continue;
                if (h.distance <= 0f) continue;                                   // pivot zaten içindeyse (kapı önü) sayma
                if (h.distance < hitDist) hitDist = h.distance;
                blocked = true;
            }
            return blocked;
        }

        private float _wallYaw, _wallFar; private Vector3 _wallFrom; private System.Func<float, float> _wallRoom;

        /// <summary>Sırtı kayaya dayalı arkadaşta kamera kayanın içine girmez, açık yana kayar (<see cref="Logic.Island.WallCam"/>).</summary>
        private float WallSide(Vector3 from, float far)
        {
            _wallFrom = from; _wallFar = far;
            _wallRoom ??= turn => { SightBlocked(_wallFrom, Boom(_camPitch, Quaternion.Euler(0f, _camYaw + turn, 0f) * Vector3.forward), _wallFar, out var room); return room; };
            return Logic.Island.WallCam.Side(_wallRoom, _wallYaw);
        }

        private static bool SightBlocked(Vector3 from, Vector3 dir, float dist, out float hitDist)
        {
            hitDist = dist; var n = Physics.RaycastNonAlloc(from, dir, _camHits, dist, ~0, QueryTriggerInteraction.Ignore); var blocked = false;
            for (var i = 0; i < n; i++) if (_camHits[i].collider.gameObject.name == "ground" && _camHits[i].distance < hitDist) { hitDist = _camHits[i].distance; blocked = true; }
            return blocked;
        }

        private void SnapCamera()
        {
            TargetCamera(out _camPos, out _camLook, out var fov);
            App.Stage.Camera.fieldOfView = fov;
            ApplyCamera(fov);
        }

        private void ApplyCamera(float fov)
        {
            var cam = App.Stage.Camera;
            cam.transform.SetPositionAndRotation(_camPos, Quaternion.LookRotation(_camLook - _camPos));
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov - World.HitStop.Zoom, 0.15f);
        }

        // Build yarıda kalırsa (veri hatası) sonraki karelerde kurulmamış alanlara dokunulmasın: WebGL'de boş başvuru oyunu kilitler
        private bool _built;

        private CanvasGroup _rootGroup;

        private void Update()
        {
            if (!_built) return;
            World.ViewCare.Tick();
            // hikâye sahnesi ve sis kalkışı sırasında adanın arayüzü (göstergeler, yer adları, baloncuklar, ipucu) çekilir; bitince geri gelir
            if (_rootGroup == null) { _rootGroup = Root.gameObject.GetComponent<CanvasGroup>(); if (_rootGroup == null) _rootGroup = Root.gameObject.AddComponent<CanvasGroup>(); }
            var hide = StoryPlayer.Playing || _cine;
            _rootGroup.alpha = Mathf.MoveTowards(_rootGroup.alpha, hide ? 0f : 1f, Time.unscaledDeltaTime * 5f);
            _rootGroup.blocksRaycasts = !hide;
            if (!hide) HandleInput(); else if (_fingers.Count > 0) DropFingers();      // sahne başlarken basılı joystick Okti'yi yürütmeye devam etmesin
            // dokunma başka ekran açtıysa (ör. pete dokun → Dolap) bu karede kamerayı geri çekme: dolapta pet görünmüyordu
            if (!gameObject.activeInHierarchy) return;
            if (_set != null)
            {
                // hikâye filmi: Okti başka yere götürülmüş olabilir; toplama, akış, keşif ve göstergeler sahne bitene kadar bakmaz
                if (_path != null) _path.Vanish(); FilmTick(Time.deltaTime); UpdateHaze(1f);
                TargetCamera(out var fp, out var fl, out var ff); FilmCamera(ref fp, ff);
                _camPos = Vector3.SmoothDamp(_camPos, fp, ref _camVel, 0.16f); _camLook = Vector3.SmoothDamp(_camLook, fl, ref _lookVel, 0.12f);
                ApplyCamera(ff); return;
            }
            UpdateGather();
            UpdateFlow(Time.deltaTime);   // GB17 sıralı akış: Kıskaç, ceviz teslimi, Mavi'nin gelişi
            UpdateDressBubble();
            UpdateRequests();
            UpdateHud();
            UpdateHaze(_overview ? 0f : 1f);
            UpdateFinds(Time.deltaTime);
            UpdatePickGlow(Time.deltaTime);
            TargetCamera(out var pos, out var look, out var fov);
            FilmCamera(ref pos, fov);
            var lag = _overview ? 0.25f : 0.18f;
            _camPos = Vector3.SmoothDamp(_camPos, pos, ref _camVel, lag);
            _camLook = Vector3.SmoothDamp(_camLook, look, ref _lookVel, lag * 0.7f);
            if (_wide && !_overview && (_camPos - pos).sqrMagnitude < 12f * 12f) WideView(false);
            ApplyCamera(fov);

            var cam = App.Stage.Camera;
            var ui = new UiFrame(Root);
            var petPos = _world.Walker != null ? _world.Walker.transform.position : _camLook;
            _tags.Clear(); MapRects();
            foreach (var kv in _labels)
            {
                var t = _world.Regions[kv.Key];
                var near = _overview || Vector3.Distance(t.position, petPos) < 26f;
                var lh = _world.LabelHeights.TryGetValue(kv.Key, out var hh) ? hh : 1.5f;
                if (!_overview) lh = Mathf.Min(lh, 3.4f);   // yakın kamerada etiket kadrajda kalsın (kapı üstü)
                var sp = cam.WorldToScreenPoint(t.position + Vector3.up * lh);
                // üst şeritteki göstergelerin altında kalmaz: ad (ve üstündeki "Oyna!", "Yeni!") şeridin altına iner
                var room = LabelRoom(ui.X(sp.x), kv.Value.sizeDelta.x * 0.5f) + (kv.Value.Find("New") != null ? 154f : kv.Value.Find("Play") != null ? 100f : 0f);
                var tag = new Vector2(ui.X(sp.x), _overview ? ui.Y(sp.y) : Mathf.Min(ui.Y(sp.y), Root.rect.height - room)); var fits = !_overview || OnMap(ref tag, kv.Value.sizeDelta.x, 64f + (kv.Value.Find("New") != null ? 154f : kv.Value.Find("Play") != null ? 100f : 0f));
                if (!_overview)      // kenarda yarısı kesik durmaz: yeri görünüyorsa içeri kayar, görünmüyorsa kalkar
                {
                    var wide = Root.rect.width; var half = Mathf.Min(kv.Value.sizeDelta.x * 0.5f + 16f, wide * 0.5f); fits = tag.x > 0f && tag.x < wide; tag.x = Mathf.Clamp(tag.x, half, wide - half);
                }
                if (!_overview && fits && near && sp.z > 0f) fits = ClearTag(kv.Key, kv.Value, ref tag); else _tagOff.Remove(kv.Key);
                kv.Value.anchoredPosition = tag;
                _tags.Add((kv.Value, sp.z, near && sp.z > 0f && fits));
            }
            // iki yerin adı üst üste binerse yakındaki kalır (dükkânın adı arkadaki festivalinkiyle karışıyordu; 26 Aralık 2026)
            // yakından uzağa: ad yalnız GÖRÜNEN bir adla çakışırsa kalkar (gizlenen ad başkasını gizlemez)
            if (!_overview) _tags.Sort(TagNear);
            for (var i = 0; i < _tags.Count; i++)
            {
                var (rt, z, on) = _tags[i]; var show = on;
                if (show && !_overview && UnderBoard(rt)) { show = false; _tags[i] = (rt, z, false); }
                if (show && !_overview)
                    for (var j = 0; j < i; j++)
                        if (_tags[j].on && TagsMeet(rt, _tags[j].rt)) { show = false; _tags[i] = (rt, z, false); break; }
                if (rt.gameObject.activeSelf != show) rt.gameObject.SetActive(show);
            }
            foreach (var (rt, at) in _places)
            {
                var sp = cam.WorldToScreenPoint(at);
                var tag = new Vector2(ui.X(sp.x), ui.Y(sp.y)); var on = _overview && sp.z > 0f && OnMap(ref tag, rt.sizeDelta.x, rt.sizeDelta.y);
                if (rt.gameObject.activeSelf != on) rt.gameObject.SetActive(on);
                rt.anchoredPosition = tag;
            }
            UpdateHereMarker(cam, ui);
            UpdateMapPin(cam, ui);
            if (_mailbox != null)
            {
                var sp = cam.WorldToScreenPoint(_mailbox.transform.position + Vector3.up * 2.2f); var over = false;
                if (sp.z > 0f && _mailWrap != null && _mailWrap.gameObject.activeInHierarchy) { var r = TouchRoom.On(_mailWrap); var room = r.width * (_mailbox.Covered ? 1.3f : 1.05f); over = Mathf.Abs(sp.x - r.center.x) < room && Mathf.Abs(sp.y - r.center.y) < room; }
                _mailbox.Covered = over;
            }
            UpdateStoneBeacon(cam, ui, Time.deltaTime);
            UpdateBoardBalloon(cam, ui, petPos);
            UpdateMaviNews();
            UpdatePushOffer(Time.deltaTime);   // çocuğa bildirim daveti (K7 B)
            UpdateFriendArrival(Time.deltaTime);   // onaylı maceralarla gelen arkadaş (24 Aralık 2026)
            if (_world.Gate != null && _world.Gate.Approached == null) _world.Gate.Approached = OnGateNear;
            if (!_spotHooked) { _spotHooked = true; var me = this; Spotlight.Suppress = () => me != null && me._world != null && me._world.Walker != null && (me._world.Walker.Moving || me._world.Walker.Steering || me._cine || StoryPlayer.Playing || ChestMoment.AnyMoment); }
        }

        // ------------------------------------------------------------------ dokunma

#if POFI_SIM
        /// <summary>Deneme parmağı (<c>parmak</c> komutu): ada dokunuşu arayüz olaylarından değil buradan okur.</summary>
        public static Vector2? SimPos;
#endif

        private void HandleInput()
        {
            _alive.Clear();
#if POFI_SIM
            if (SimPos is { } sim) { const int simId = 77; if (_fingers.ContainsKey(simId)) FingerMove(simId, sim); else FingerDown(simId, sim, false); _alive.Add(simId); }
#endif
            if (Input.touchCount > 0)
            {
                _lastTouch = Time.unscaledTime;
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began) FingerDown(t.fingerId, t.position, OverUi(t.fingerId));
                    else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) FingerMove(t.fingerId, t.position);
                    else { FingerUp(t.fingerId, t.position, t.phase == TouchPhase.Canceled); continue; }
                    _alive.Add(t.fingerId);
                }
            }
            else if (Time.unscaledTime - _lastTouch >= 0.5f)       // dokunmatikte tarayıcının taklit fare olaylarını yok say
            {
                const int mouse = -1;
                if (Input.GetMouseButtonDown(0)) FingerDown(mouse, Input.mousePosition, OverUi(mouse));
                else if (Input.GetMouseButton(0)) FingerMove(mouse, Input.mousePosition);
                // çok hızlı tıklamada basma ve bırakma aynı karede gelebiliyor: bırakmayı da işle (yoksa dokunma kayboluyordu)
                if (Input.GetMouseButtonUp(0)) FingerUp(mouse, Input.mousePosition, false);
                if (Input.GetMouseButton(0)) _alive.Add(mouse);
            }
            // iPhone Safari parmak kalkınca "bitti" olayını bazen kaybediyor: ekranda olmayan parmakları bırak
            // (yoksa joystick takılı kalıp pet haritanın sonuna kadar yürüyordu)
            if (_fingers.Count > 0)   // sayılar eşitken de bakılır: kaybolan parmağın yerine yenisi gelmiş olabilir
            {
                _stale.Clear();
                foreach (var id in _fingers.Keys) if (!_alive.Contains(id)) _stale.Add(id);
                foreach (var id in _stale) if (_fingers.TryGetValue(id, out var gone)) FingerUp(id, gone.Last, true);
            }
            if (_stickFinger == int.MinValue && _world.Walker != null && _world.Walker.Steering) EndStick();
        }

        /// <summary>Basılı parmaklar bırakılmış sayılır (dokunma sayılmaz).</summary>
        private void DropFingers() { _fingers.Clear(); _stickFinger = int.MinValue; EndStick(); }

        private void FingerDown(int id, Vector2 pos, bool overUi)
        {
            if (_fingers.ContainsKey(id)) FingerUp(id, pos, true);      // bırakma olayı kaybolmuş, aynı numarayla yeni dokunuş gelmiş
            if (overUi) return;
            var role = _overview ? Role.Pan
                : _world.Walker != null && _stickFinger == int.MinValue ? Role.Stick : Role.Tap;
            // K2 B: basış Okti'nin üstünde başlarsa önce okşama (parmak Okti'den uzaklaşınca joystick olur)
            if (role == Role.Stick && !_cine && OnPetBody(pos)) role = Role.Pet;
            // GB21-2 (Ayarlar › İki parmakla etrafa bak): ikinci parmak kamerayı çevirir; joystick henüz yürütmediyse iki parmak birlikte bakar
            if (role == Role.Tap && !_cine && !_overview && LookOn)
            {
                role = Role.Look;
                if (_stickFinger != int.MinValue && !_moved && _fingers.TryGetValue(_stickFinger, out var sf))
                {
                    sf.Role = Role.Look; sf.Moved = true; _stickFinger = int.MinValue; EndStick();   // bırakınca dokunma sayılmaz
                }
            }
            _fingers[id] = new Finger { Press = pos, Last = pos, Role = role };
            if (role == Role.Stick) { _stickFinger = id; _press = pos; _moved = false; _stickYaw = _camYaw + _wallYaw; _stickStart = Time.unscaledTime; }
        }

        private void FingerMove(int id, Vector2 pos)
        {
            if (!_fingers.TryGetValue(id, out var f)) return;
            var d = pos - f.Last;
            if (!f.Moved && (pos - f.Press).magnitude > Screen.height * 0.025f) f.Moved = true;
            switch (f.Role)
            {
                case Role.Stick:
                    HandleStick(pos);
                    break;
                case Role.Pet:
                    if (OnPetBody(pos))
                    {
                        if (d.magnitude > 0.5f) f.Stroke += Time.deltaTime;
                        if (f.Stroke >= 1f) { f.Stroke = 0f; f.Petted = true; Stroked(); }
                    }
                    else if ((pos - f.Press).magnitude > Screen.height * 0.06f && _stickFinger == int.MinValue)
                    {
                        // Okti'den kaydı: bu parmak joystick olur (yürü)
                        f.Role = Role.Stick; _stickFinger = id; _press = f.Press; _moved = false; _stickYaw = _camYaw + _wallYaw; _stickStart = Time.unscaledTime;
                        HandleStick(pos);
                    }
                    break;
                case Role.Look:
                    // iki parmak birlikteyse ikisinin ortalaması (her parmak yarı pay), tek bakış parmağıysa tam
                    var share = CountRole(Role.Look) > 1 ? 0.5f : 1f;
                    _camYaw += d.x / Mathf.Max(1f, Screen.width) * LookDegPerScreen * share;
                    _lookHold = LookReturnAfter; _lookReturn = true; f.Moved = true;
                    break;
                case Role.Pan:
                    if (!f.Moved) break;
                    var kp = (_terrain.Baked != null ? 130f : 60f) / Mathf.Max(1f, Screen.width);
                    _pan -= d * kp;
                    _pan = Vector2.Max(new Vector2(_terrain.MinX + 8f, _terrain.MinZ + 6f), Vector2.Min(new Vector2(_terrain.MaxX - 8f, _terrain.MaxZ - 16f), _pan));
                    break;
            }
            f.Last = pos;
        }

        private void FingerUp(int id, Vector2 pos, bool canceled)
        {
            if (!_fingers.TryGetValue(id, out var f)) return;
            _fingers.Remove(id);
            var tapped = !f.Moved && !canceled && !f.Petted;
            if (f.Role == Role.Stick)
            {
                _stickFinger = int.MinValue;
                tapped = !_moved && !canceled;
                EndStick();
            }
            if (tapped) Tap(pos);
        }

        private static bool OverUi(int fingerId)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return false;
            return fingerId >= 0 ? es.IsPointerOverGameObject(fingerId) : es.IsPointerOverGameObject();
        }

        private void Tap(Vector3 screen)
        {
            var ray = App.Stage.Camera.ScreenPointToRay(screen);
            // Harita (kuşbakışı) yalnız bakmak için (kullanıcı, 24 Ekim 2026: "dokunduğum yere karakter kendiliğinden gidiyor,
            // bunu kaldır; bir yere gitmek için yürüyecek"): dokunulan yerin adı söylenir, Okti yürümez.
            if (_overview) { TapOverview(ray); return; }
            if (OnBoat(screen, ray)) { TapVoyage(_boat.parent.gameObject); return; }      // kıyıdaki keşif teknesi: arkadaşın yanından görünen yerine dokunuldu
            // GB21-6: Okti'nin görünen alanına dokunuş her zaman Okti'ye (çarpışma kutusu ıskalasa da menü açılır, Okti yürümez)
            if (OnPetBody(screen))
            {
                _world.Walker.React(Logic.Story.OktiReactions.Next(App.State.Story));
                ShowDressBubble();
                return;
            }
            // pet ve parıltı öncelikli: bina dokunma kutuları geniş, pet kapı önündeyken ışını önce onlar yakalıyordu
            var hits = Physics.RaycastAll(ray, 400f);
            if (hits.Length == 0) { if (!_overview) TapWater(ray); return; }
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            var hit = hits[0];
            foreach (var h in hits) if (h.collider.gameObject.name == "pet") { hit = h; break; }
            if (hit.collider.gameObject.name != "pet")
                foreach (var h in hits) if (h.collider.gameObject.name.StartsWith("sparkle_")) { hit = h; break; }
            if (hit.collider.gameObject.name != "pet" && !hit.collider.gameObject.name.StartsWith("sparkle_"))
                foreach (var h in hits) if (h.collider.gameObject.name.StartsWith("surprise_")) { hit = h; break; }
            var go = hit.collider.gameObject;
            if (go.name == "pet" && !_overview)
            {
                // A1: her dokunuşta sıradaki küçük tepki; giydirme pete dokununca açılan baloncuktan (3,5 sn kalır)
                _world.Walker.React(Logic.Story.OktiReactions.Next(App.State.Story));
                ShowDressBubble();
                return;
            }
            if (go.name.StartsWith("resident_")) { TapResident(go); return; }   // K: 3B adalılar
            if (go.name == "gather_site") { TapSite(); return; }
            if (go.name.StartsWith("gather_") && int.TryParse(go.name.Substring("gather_".Length), out var gi)) { TapNode(gi); return; }
            if (go.name == "voyage") { TapVoyage(go); return; }
            if (go.name == "mailbox") { TapMailbox(); return; }
            if (go.name.StartsWith("surprise_"))
            {
                var spot = _world.Local(go.transform.position);
                GoTo(spot.x, spot.y, () =>
                {
                    if (go == null || _world.Walker == null) return;
                    // yol yoksa (adacık) uzaktan alınmaz: yüzerek gidilir
                    if (Vector2.Distance(_world.Walker.Position, spot) > 4.5f) _toast.Say(T("swim.far")); else CollectSurprise(go);
                });
                return;
            }
            if (go.name.StartsWith("sparkle_"))
            {
                var spot = _world.Local(go.transform.position);
                GoTo(spot.x, spot.y, () => { if (go != null) Collect(go, go.name); });
                return;
            }
            var v = _views.FirstOrDefault(x => x.Region.Id == go.name);
            if (v != null)
            {
                if (!v.Unlocked) _toast.Say(LockedText(v));
                var (dx, dz) = _terrain.Door(v.Region);
                GoTo(dx, dz, v.Unlocked ? () => EnterRegion(v) : (System.Action)null);
                return;
            }
            if (go.name == "ground")
            {
                var p = _world.Local(hit.point);
                if (!_overview && _terrain.Height(p.x, p.y) < -0.05f) { TapWater(ray); return; }   // denizin dibi: suya dokunuldu
                if (!_overview) PokeNear(ray, hit.distance, p);
                // dokun-yürü: yürüme ipucu ekrandaysa onu, değilse "bir yere dokun" ipucunu (Look) tamamlar
                TipDone(Onboarding.Pending(App.State, Onboarding.Walk) && _coach != null && _coach.Id == Onboarding.Walk ? Onboarding.Walk : Onboarding.Look);
                GoTo(p.x, p.y, null);
            }
        }

        private void TapOverview(Ray ray)
        {
            var hits = Physics.RaycastAll(ray, 400f);
            foreach (var h in hits)
            {
                var v = _views.FirstOrDefault(x => x.Region.Id == h.collider.gameObject.name);
                if (v == null) continue;
                _toast.Say(v.Unlocked ? T("map.overview_walk", v.Region.Name) : LockedText(v));
                return;
            }
        }

        private string LockedText(RegionView v) =>
            v.Spot != null && v.StonesLeft > 0 ? T("map.locked_stones", v.Region.Name, v.StonesLeft)
            : v.OnHold ? T("map.soon", v.Region.Name) : T("map.locked", v.Region.Name, Logic.Core.TurkishSuffix.Locative(v.UnlockLevel));

        // ------------------------------------------------------------------ H4 adalı istekleri (23 Ekim 2026)
        // Günde en çok bir yeni istek, aynı anda en çok iki; süre dolmaz. İstek, adalının yerinin (dükkân, ev, bahçe, iskele) kapısında
        // adalının simgesiyle süzülen baloncuk olarak durur. 3B adalı modelleri onaydan sonra aynı yere gelir.
        private static readonly Dictionary<string, string> ResidentIcons = new Dictionary<string, string>
            { { "kiskac", "res_crab" }, { "mavi", "res_seagull" }, { "tosbi", "res_turtle" }, { "pitir", "decor_palm" }, { "hisir", "decor_palm" } };
        private readonly List<(string Id, Button B, Vector3 At)> _reqBubbles = new List<(string, Button, Vector3)>();
        private readonly Dictionary<string, (Transform T, float H)> _reqAnchor = new Dictionary<string, (Transform, float)>();   // adalının başı (GB18-1)

        private bool _wide;

        /// <summary>Kuşbakışı: bütün ada kurulu, çalı ve kayalar uzakta da çizilir. Dönüş boyunca açık kalır ki nesneler toplu kaybolup belirmesin.</summary>
        private void WideView(bool on)
        {
            _wide = on; World.PropCuller.Radius = on ? 400f : 95f; QualitySettings.lodBias = on ? 1.6f : 1f;      // haritada ağaçlar uzak hâliyle: daha sakin görünür, yük de az
            World.ForestLight.Show(!on); if (_rings != null) _rings.gameObject.SetActive(!on);
        }

        /// <summary>Adalının yeri açık mı (kilitli yerdekinin isteği görünmez).</summary>
        private bool CanMeet(string who) =>
            who != null && Logic.Story.Residents.Home.TryGetValue(who, out var home) && _views.Any(x => x.Region.Id == home && x.Unlocked);

        private void BuildRequests()
        {
            var book = App.Data.Story;
            if (book == null || book.Requests.Count == 0) return;
            Logic.Story.ResidentRequests.Refresh(App.State.Story, book.Requests, Day, App.Level, App.State.ChildId, CanMeet);
            App.Save();
            foreach (var d in Logic.Story.ResidentRequests.Visible(App.State.Story, book.Requests, Logic.App.Guide.CoconutRequest, CanMeet))
            {
                if (d.Who == null || !Logic.Story.Residents.Home.TryGetValue(d.Who, out var regionId)) continue;
                var v = _views.FirstOrDefault(x => x.Region.Id == regionId);
                if (v == null || !v.Unlocked) continue;
                var (dx, dz) = _terrain.Door(v.Region);
                var icon = ResidentIcons.TryGetValue(d.Who, out var ic) ? ic : "ui_gift";
                var id = d.Id;
                var b = Candy.Round(_labelLayer, Candy.White, icon, 120f, Vector2.zero, Vector2.zero, () => GoTo(dx, dz, () => RequestCard(id)));
                var face = StoryPlayer.ResidentPortrait(d.Who);   // 3B modelden portre (Kıskaç, Mavi, Pus); yoksa simge kalır
                var faceImg = face != null ? b.transform.Find("Icon " + icon)?.GetComponent<Image>() : null;
                if (faceImg != null) faceImg.sprite = face;
                Hover.On(b, 7f);
                var gem = Ui.Rect(b.transform, "Need", new Vector2(1f, 1f), new Vector2(52f, 52f), new Vector2(-6f, -6f));
                Ui.Panel(gem, Theme.Hex("#FFD23F"), 26f).raycastTarget = false;
                Ui.Label(gem, "!", Th.Font(40), Theme.Hex("#7A4A12"), new Vector2(0.5f, 0.5f), new Vector2(52f, 52f), FontStyle.Bold);
                _reqBubbles.Add((id, b, _world.World(dx, dz) + Vector3.up * 3.2f));
                // 3B adalı adadaysa baloncuk kapıda değil onun başının üstünde durur, onunla birlikte zıplar (GB18-1)
                var res = ResidentOf(d.Who);
                if (res != null) _reqAnchor[id] = (res.transform, ResidentHead(d.Who));
            }
        }

        /// <summary>Adalının baş üstü yüksekliği (m; baloncuk payıyla).</summary>
        private static float ResidentHead(string who) =>
            who == "pitir" ? 3.2f : who == "hisir" ? 2.8f : who == "tosbi" ? 2.0f : who == "mavi" ? 1.9f : 2.0f;

        private void UpdateRequests()
        {
            if (_reqBubbles.Count == 0) return;
            var cam = App.Stage.Camera;
            var ui = new UiFrame(Root);
            var pet = _world.Walker != null ? _world.Walker.transform.position : Vector3.zero;
            foreach (var (rid, b, at0) in _reqBubbles)
            {
                if (b == null) continue;
                var at = _reqAnchor.TryGetValue(rid, out var an) && an.T != null ? an.T.position + Vector3.up * an.H : at0;
                var sp = cam.WorldToScreenPoint(at);
                var show = !_overview && !_cine && sp.z > 0f && Vector3.Distance(at, pet) < 40f;
                var p = new Vector2(ui.X(sp.x), ui.Y(sp.y));
                if (show && p.x > -70f && p.x < Root.rect.width + 70f && p.y > -70f && p.y < Root.rect.height + 70f) show = ClearOfHud(ref p, 80f);      // baloncuk + ünlemi
                if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
                if (show) ((RectTransform)b.transform).anchoredPosition = p;
            }
        }

        private readonly List<HudRect> _hudRects = new List<HudRect>();
        private float _hudRectsAt = -1f;
        private static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Adaya bağlı baloncuk göstergelerin altına girmez, yanına kayar (<see cref="HudClear"/>); yer yoksa false.</summary>
        private bool ClearOfHud(ref Vector2 p, float half)
        {
            HudRects(); float x = p.x, y = p.y; var ok = HudClear.Push(ref x, ref y, half, _hudRects, Root.rect.width, Root.rect.height); p = new Vector2(x, y); return ok;
        }

        private readonly List<HudRect> _mapRects = new List<HudRect>();

        /// <summary>Haritada göstergeler ve imler: yer adları bunların altında kalmaz (27 Aralık 2026: "Mağara", "Tapınak", "Çam Ormanı" göstergenin, "Maceralar" pano iminin arkasındaydı).</summary>
        private void MapRects()
        {
            _mapRects.Clear(); if (!_overview) return;
            HudRects(); _mapRects.AddRange(_hudRects);
            void Mark(RectTransform r, float half, float y0, float y1) { if (r != null && r.gameObject.activeSelf) { var a = r.anchoredPosition; _mapRects.Add(new HudRect(a.x - half, a.y + y0, a.x + half, a.y + y1)); } }
            Mark(_here, 62f, 0f, 210f); Mark(_pin, 66f, 0f, 230f); Mark(_edge, 62f, -62f, 62f); Mark(_boardBalloon, 66f, -10f, 150f);
        }

        /// <summary>Haritadaki ad göstergenin ya da imin yanına kayar; yeri belli olmayacak kadar uzağa kayacaksa o an görünmez (harita sürüklenince gelir).</summary>
        private bool OnMap(ref Vector2 p, float width, float height)
        {
            float hw = width * 0.5f, hh = height * 0.5f, x = p.x, y = p.y + hh, w = Root.rect.width, h = Root.rect.height;
            if (x + hw < 0f || x - hw > w || y + hh < 0f || y - hh > h) return true;
            x = HudClear.Keep(x, hw, w);      // kenardaki yerin adı kesilmez, kamera adasının altına girmez
            if (HudClear.Free(x, y, hw, hh, _mapRects)) { p.x = x; return true; }
            if (!HudClear.Push(ref x, ref y, hw, hh, _mapRects, w, h)) return false;
            var to = new Vector2(x, y - hh); if ((to - p).sqrMagnitude > 150f * 150f) return false;
            p = to; return true;
        }

        /// <summary>Arayüz parçasının tuvaldeki yeri (sol alt köşeden).</summary>
        private HudRect RectOn(RectTransform r)
        {
            r.GetWorldCorners(Corners); var a = Root.InverseTransformPoint(Corners[0]); var b = Root.InverseTransformPoint(Corners[2]); var o = Root.rect.min;
            return new HudRect(Mathf.Min(a.x, b.x) - o.x, Mathf.Min(a.y, b.y) - o.y, Mathf.Max(a.x, b.x) - o.x, Mathf.Max(a.y, b.y) - o.y);
        }

        private static readonly Vector2 DotShift = new Vector2(-10f, -22f);
        private HudRect _petBox; private int _petBoxAt = -1;

        /// <summary>Arkadaşın tuvalde kapladığı yer (karede bir kez; kuyruk ve açık kol payı düşülür).</summary>
        private HudRect PetBox()
        {
            if (_petBoxAt == Time.frameCount) return _petBox;
            _petBoxAt = Time.frameCount; var r = PetScreenRect(); if (r.width <= 0f) return _petBox = default;
            var ui = new UiFrame(Root); var cut = r.width * 0.16f; return _petBox = new HudRect(ui.X(r.xMin + cut), ui.Y(r.yMin), ui.X(r.xMax - cut), ui.Y(r.yMax - r.height * 0.07f));
        }

        /// <summary>Yer adının üstündeki düğmelerle birlikte kapladığı yer.</summary>
        private HudRect TagBox(RectTransform tag)
        {
            var r = RectOn(tag); var up = TagTop(tag) - 32f; if (up <= 0f) return r;
            var mid = (r.X0 + r.X1) * 0.5f; return new HudRect(Mathf.Min(r.X0, mid - 110f), r.Y0, Mathf.Max(r.X1, mid + 110f), r.Y1 + up);
        }

        private void HudRects()
        {
            if (Time.unscaledTime - _hudRectsAt > 0.25f || _hudRectsAt < 0f)
            {
                _hudRectsAt = Time.unscaledTime; _hudRects.Clear();
                void Add(RectTransform r)
                {
                    if (r == null || !r.gameObject.activeInHierarchy) return;
                    _hudRects.Add(RectOn(r));
                }
                if (_prof != null) { Add(_prof.Ring); Add(_prof.XpBar); if (_hideT < 0.5f) Add(_prof.Detail); }
                Add(_curRow); Add(_hutChip); Add(_needChip); foreach (var w in _hudShrink) if (w != null && w.gameObject.activeInHierarchy) { var b = RectOn(w); _hudRects.Add(new HudRect(b.X0, b.Y0 - 48f, b.X1, b.Y1)); }      // altındaki yazısıyla birlikte ("Görev" yazısı yer adının üstüne biniyordu)
            }
        }

        private void RequestCard(string id)
        {
            var book = App.Data.Story;
            var d = book.Requests.FirstOrDefault(r => r.Id == id);
            if (d == null || App.State.Story.Requests.All(o => o.Id != id)) return;
            var root = Modal(620f, out var box);
            var who = Logic.Story.StoryHero.Text(book.NameOf(d.Who), App.State.PetName);
            var face = StoryPlayer.ResidentPortrait(d.Who);   // 3B modelden portre; yoksa eski simge
            if (face != null)
            {
                var fr = Ui.Rect(box, "Face " + d.Who, new Vector2(0.14f, 0.78f), new Vector2(170f, 170f));
                var fi = fr.gameObject.AddComponent<Image>();
                fi.sprite = face; fi.preserveAspect = true; fi.raycastTarget = false;
            }
            Candy.Caption(box, who, 54, new Vector2(0.55f, 0.84f), new Vector2(600f, 80f), Vector2.zero, Candy.Deep(Candy.Orange));
            var said = Ui.Label(box, d.Text, Th.Font(42), Th.Text, new Vector2(0.55f, 0.64f), new Vector2(660f, 140f), FontStyle.Bold, TextAnchor.MiddleLeft);
            VoiceButton.Attach(said.rectTransform, new Vector2(30f, 30f)).SetText(d.Text);   // adalının isteği sesli okunur
            Audio.Voice.Say(d.Text);
            var have = Logic.Story.Residents.Have(App.State, d.Need);
            var needIcon = Logic.Story.Residents.IsMaterial(d.Need) ? MatIcon(d.Need) : d.Need;
            Ui.IconImage(box, needIcon, new Vector2(0.36f, 0.38f), 120f);
            Ui.Label(box, Mathf.Min(have, d.Count) + "/" + d.Count, Th.Font(56), have >= d.Count ? Theme.Hex("#23914A") : Theme.Hex("#C9731E"),
                new Vector2(0.56f, 0.38f), new Vector2(220f, 90f), FontStyle.Bold);
            var ok = have >= d.Count;
            var btn = Ui.Button(box, Th, ok ? T("resident.give") : T("resident.later"), new Vector2(0.5f, 0.12f), new Vector2(380f, 110f), () =>
            {
                Audio.Voice.StopIf(d.Text);
                Destroy(root.gameObject);
                if (!ok) return;
                var done = Logic.Story.Residents.Fulfill(App.State, App.Data, id);
                if (done == null) return;
                OnRequestDone(id);   // GB17: Kıskaç'ın cevizleri akışı ilerletir
                RebuildRequests();   // sırada bekleyen istek hemen görünsün
                RefreshTracker();   // verilen odun/dal/taş sayaçtan ve şantiye yığınından düşsün
                Audio.Sfx.Play(Audio.SfxKind.Success);
                _world.Walker?.Cheer();
                var reward = string.IsNullOrEmpty(done.RewardItem) ? null : App.Data.Item(done.RewardItem);
                _toast.Say(reward != null ? T("resident.thanks_item", who, reward.Name) : T("resident.thanks", who), 4.5f, d.Who);
                if (_world.Walker != null) Whirl.Play(_world.Walker.transform, 1.6f);
                App.RecordActivity("resident_helped");
                App.Save();
                if (done.Xp > 0) App.GrantXp(done.Xp, Logic.Economy.XpSource.Achievement);
            }, ok, default, 44, false);
            _ = btn;
        }

        // ------------------------------------------------------------------ Ö4 hikâye sahneleri (23 Ekim 2026)

        /// <summary>
        /// Sırası gelen sahneyi oynatır (seviye, onarım noktası, olay). Bölüm açılışı sinema (S1), diğerleri ada üstü (S2) sunuşla;
        /// hikâye kapalıysa yalnız tek satırlık özet. Başka bir kutlama ekrandayken bekler. Ardışık en çok iki sahne.
        /// </summary>
        private bool _storyAgain;
        private System.Collections.IEnumerator StoryCheck()
        {
            _storyBusy = true;
            do { _storyAgain = false; yield return Guarded.Run(StoryCheckRun(), e => { Debug.LogException(e); SceneOff(); }); } while (_storyAgain);
            _storyBusy = false;
        }

        private System.Collections.IEnumerator StoryCheckRun()
        {
            yield return new WaitForSeconds(1.2f);
            var book = App.Data.Story; var st = App.State.Story;
            if (book == null || st == null || book.Scenes.Count == 0) yield break;
            var spots = new HashSet<string>(App.Data.SunBook.Spots.Where(s => App.Data.SunBook.IsRepaired(App.State.SunStones, s.Id)).Select(s => s.Id));
            var existing = App.Level > 1 || App.State.Xp.TotalXp > 0;
            if (Logic.Story.StoryDirector.Init(st, book, existing, App.Level, spots, StoryCount, Day)) { App.Save(); _toast.Say(T("story.renewed"), 5f); SpawnStoryResidents(); yield return new WaitForSeconds(4f); }
            var quiet = 0;
            for (var n = 0; n < 2; n++)
            {
                while (_cine || (_world.Walker != null && _world.Walker.Hop.Air) || StoryPlayer.Playing || OysterMoment.Showing || GrowUpCard.Showing || App.Overlay.transform.Find("LevelUp") != null) yield return new WaitForSeconds(0.5f);
                var scene = Logic.Story.StoryDirector.Next(book, st, App.Level, spots, StoryCount, Day);
                if (scene == null) yield break;
                var finished = !scene.Side && !book.ChapterDone(st, scene.Chapter);
                Logic.Story.StoryDirector.MarkSeen(st, book, scene, StoryCount, Day);
                finished &= book.ChapterDone(st, scene.Chapter);
                App.Save();
                if (!App.State.Settings.StoryOn)
                {
                    // hikâye kapalı: sırası gelmiş bütün sahneler tek satırlık özetle geçer (yoksa ada bir sonraki tetiğe kadar geride kalır)
                    _toast.Say(Logic.Story.StoryHero.Text(scene.Summary, App.State.PetName)); SpawnStoryResidents(); StartRain(); if (++quiet >= 12) yield break;
                    n = -1; yield return new WaitForSeconds(4.5f); continue;
                }
                var done = false;
                if (_world.Walker != null) { _world.Walker.Steer(Vector2.zero); _world.Walker.Stop(); }   // yoldaki varış işi (kapı, posta) sahnenin ortasında açılmasın
                // bölüm açılışı (seviye, giriş ya da olayla gelen "_open") sinema; diğerleri adada konuşma
                var cinema = scene.Trigger == Logic.Story.StoryDirector.Level || scene.Trigger == Logic.Story.StoryDirector.Intro || scene.Id.EndsWith("_open") || scene.Id == Logic.Story.StoryScenes.Rain;
                var mode = cinema ? StoryPlayer.Mode.Cinema : StoryPlayer.Mode.Island;
                var script = scene.Side ? null : Film.For(scene.Id);   // ana hikâye film gibi oynar; yer bulunamazsa eski görünüm
                if (script != null) yield return SafeFilm(scene, script, ok => done = ok);
                if (!done)
                StoryPlayer.Play(App.Overlay.transform, Th, book, scene, mode, Th.Band, App.State.PetName, App.State.PetId, T("story.go"), T("story.skip"), () => done = true);
                while (!done) yield return null;
                SpawnStoryResidents(); StartRain();   // Moyo Oyun 1 (1 Aralık): Tosbi sahneden hemen sonra köprünün yanında
                if (finished) yield return OktiList.ShowAndWait(App.Overlay.transform, Th, book, st, scene.Chapter, T("story.list"), T("story.listed.say"));   // Okti'nin listesinde bir iş daha bitti
                yield return new WaitForSeconds(0.6f);
            }
        }

        /// <summary>Hikâyenin olay sayaçları: oyun kaydı + beceri yıldızları + koydaki dostların tamamı.</summary>
        private int StoryCount(string name) => name == "friends_all" ? (SeaFriends.MetCount(App) >= SeaFriends.Ids.Length ? 1 : 0) : Logic.Story.StoryDirector.Count(App.State, name);

        // ------------------------------------------------------------------ H1 sis kalkış sahnesi (23 Ekim 2026)
        private bool _cine;
        private Vector3 _cinePos, _cineLook;
        private CanvasGroup _hudGroup;

        /// <summary>
        /// Güneş Taşı bölgeyi açınca: arayüz çekilir, sinema bantları iner, kamera bölgeye döner; sis dağılıp yükselir, ışık patlar,
        /// gri bölge renklenir, Okti sevinir. Sonra <paramref name="done"/> (bölge açılır). Toplam ≈4 sn; girdi kapalı.
        /// </summary>
        private System.Collections.IEnumerator FogLift(RegionView v, System.Action done)
        {
            if (v == null) { done?.Invoke(); return Empty(); }
            return FogLift(v.Region.Id, v.Region.X, v.Region.Z, v.Region.Size, done);
        }

        private System.Collections.IEnumerator FogLift(string fogKey, float cx, float cz, float size, System.Action done) => SafeScene(d => FogLiftScene(fogKey, cx, cz, size, d), done);

        private static System.Collections.IEnumerator Empty() { yield break; }

        /// <summary>
        /// Sis kalkış sahnesi (GB19: bölge ya da kulübe yeri gibi bölge olmayan nokta). <paramref name="fogKey"/>: MapWorld.Fog anahtarı
        /// (bölge kimliği ya da sun_spots "region"); aynı anahtarda bölge modeli varsa gri renk açılır.
        /// </summary>
        private System.Collections.IEnumerator FogLiftScene(string fogKey, float cx, float cz, float size, System.Action done)
        {
            if (_world.Walker == null) { done?.Invoke(); yield break; }
            _cine = true;
            if (_hudGroup != null) _hudGroup.blocksRaycasts = false;   // görünmez düğmeler basılmasın
            _world.Walker.Steer(Vector2.zero); _world.Walker.Stop();
            var bars = new[] { Bar(true), Bar(false) };
            var c = _world.World(cx, cz);
            var pet = _world.Walker.transform.position;
            var dir = c - pet; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            _cinePos = pet - dir * 7f + Vector3.up * 5.5f + Vector3.Cross(Vector3.up, dir) * 2.5f;
            _cineLook = c + Vector3.up * 1.6f;
            _world.Walker.Face(cx, cz);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                if (_hudGroup != null) _hudGroup.alpha = 1f - t;
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 96f, t));
                yield return null;
            }
            if (_hudGroup != null) _hudGroup.alpha = 0f;
            // zengin kalkış (akış haritası yorumu, 25 Ekim 2026: "daha detaylı ve zengin"): Okti taşı havaya kaldırır, taş parlayan bir
            // kuyrukla yay çizip sisin ortasına iner; yere çakılınca ışık sütunu yükselir, zeminde altın halkalar yayılır, sisin
            // içinde sırayla parıltılar patlar; sis dönerek yükselip söner, bölge renklenir, sonunda konfeti
            _world.Walker.Cheer();
            yield return new WaitForSeconds(0.35f);
            var orb = GainFx.Glow(_world.transform, GainFx.StoneColor, 1.4f, false);
            var from = pet + Vector3.up * 1.6f;
            var trail = new List<Transform>();
            Audio.Sfx.Play(Audio.SfxKind.Pop);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                var e = t * t * (3f - 2f * t);
                var pos = Vector3.Lerp(from, c + Vector3.up * 0.4f, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * (2.5f + size * 0.25f);
                orb.position = pos;
                orb.localScale = Vector3.one * (0.7f + Mathf.Sin(t * 30f) * 0.08f);
                if (trail.Count < 14 && t * 14f > trail.Count)
                {
                    var tr = GainFx.Glow(_world.transform, GainFx.StoneColor, 0.6f, false);
                    tr.position = pos; tr.localScale = Vector3.one * 0.45f;
                    trail.Add(tr);
                }
                foreach (var tr in trail) if (tr != null) tr.localScale *= 0.93f;
                yield return null;
            }
            foreach (var tr in trail) if (tr != null) Destroy(tr.gameObject);
            Destroy(orb.gameObject);
            // ışık patlaması + sis dağılır
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            Audio.Haptics.Medium();
            World.HitStop.Do();
            var glow = GainFx.Glow(_world.transform, GainFx.StoneColor, 1.2f, false);
            glow.position = c + Vector3.up * 1.2f;
            var pillar = GainFx.Glow(_world.transform, new Color(1f, 0.92f, 0.6f), 1.6f, false);   // ışık sütunu
            pillar.position = c + Vector3.up * 3f;
            Ripple.Spawn(c + Vector3.up * 0.05f, size * 0.55f, 3, new Color(1f, 0.85f, 0.4f));
            var sp = App.Stage.Camera.WorldToScreenPoint(c + Vector3.up * 1.5f);
            StarSparkles.Around(Root, new Vector2(sp.x / Mathf.Max(1f, Screen.width), sp.y / Mathf.Max(1f, Screen.height)), new Vector2(0.2f, 0.26f), 14, 23);
            var bursts = 0;
            var rnd = new System.Random(fogKey.GetHashCode());
            _world.Fog.TryGetValue(fogKey, out var fog);
            var bank = fog != null ? fog.GetComponent<FogBank>() : null;   // GB18 yer sisi: yükselip söner
            var clouds = new List<(Transform T, Vector3 P, Vector3 S)>();
            if (fog != null && bank == null) foreach (Transform cl in fog) clouds.Add((cl, cl.localPosition, cl.localScale));
            var region = _world.Regions.TryGetValue(fogKey, out var rt) ? rt : null;
            var cheered = false;
            var mpb = new MaterialPropertyBlock();
            var rends = region != null ? region.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            for (var t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
            {
                var e = t * t * (3f - 2f * t);
                glow.localScale = Vector3.one * Mathf.Lerp(0.5f, size * 1.6f, e);
                pillar.localScale = new Vector3(Mathf.Lerp(1.6f, 0.2f, e), Mathf.Lerp(3f, 9f, e), Mathf.Lerp(1.6f, 0.2f, e));
                if (bank != null) bank.SetLift(e);
                // sisin içinde sırayla parıltı patlamaları (5 kez)
                if (bursts < 5 && t > bursts * 0.16f)
                {
                    bursts++;
                    var a = (float)rnd.NextDouble() * Mathf.PI * 2f; var r = (0.3f + (float)rnd.NextDouble() * 0.6f) * size * 0.5f;
                    var bp = c + new Vector3(Mathf.Cos(a) * r, 0.8f + (float)rnd.NextDouble() * 1.5f, Mathf.Sin(a) * r);
                    var bs = App.Stage.Camera.WorldToScreenPoint(bp);
                    if (bs.z > 0f) StarSparkles.Around(Root, new Vector2(bs.x / Mathf.Max(1f, Screen.width), bs.y / Mathf.Max(1f, Screen.height)), new Vector2(0.06f, 0.08f), 6, 31 + bursts, 1.2f);
                    Audio.Sfx.Play(Audio.SfxKind.Pop);
                }
                // kamera yavaşça sise yaklaşır
                _cinePos = Vector3.Lerp(_cinePos, c + (_cinePos - c).normalized * Mathf.Max(6f, (_cinePos - c).magnitude * 0.997f), 0.5f);
                foreach (var (cl, p0, s0) in clouds)
                {
                    if (cl == null) continue;
                    var outw = p0 - fog.InverseTransformPoint(c); outw.y = 0f;
                    cl.localPosition = p0 + outw.normalized * e * size * 0.8f + Vector3.up * e * 4f;
                    cl.localScale = s0 * Mathf.Lerp(1f, 0.05f, e);
                }
                // gri bölge renklenir
                mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.62f, 0.64f, 0.72f), Color.white, e));
                foreach (var r in rends) if (r != null) r.SetPropertyBlock(mpb);
                if (t > 0.35f && !cheered) { cheered = true; _world.Walker.Cheer(); Audio.Sfx.Play(Audio.SfxKind.Success); }
                yield return null;
            }
            if (fog != null) Destroy(fog.gameObject);
            Confetti.Burst(App.Overlay.transform, 70, 2.6f);
            Audio.Sfx.Play(Audio.SfxKind.Success);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { glow.localScale *= 0.92f; pillar.localScale *= 0.9f; yield return null; }
            Destroy(glow.gameObject); Destroy(pillar.gameObject);
            yield return new WaitForSeconds(0.5f);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(96f, 0f, t));
                yield return null;
            }
            foreach (var b in bars) Destroy(b.gameObject);
            if (_hudGroup != null) { _hudGroup.alpha = 1f; _hudGroup.blocksRaycasts = true; }
            _cine = false;
            done?.Invoke();
        }

        // ------------------------------------------------------------------ büyüme sahnesi (kullanıcı, 24 Ekim 2026)
        // Çocuk → ergen (Sv 5) → yetişkin (Sv 10). Arayüz çekilir, bantlar iner, kamera Okti'nin önüne geçer; eski Okti döner,
        // altın ışık büyür, beyaz parlama anında yeni evrenin modeli gelir ve dans eder; konfeti + bilgi kartı (GrowUpCard).
        /// <summary>Adadaysa büyüme sahnesini oynatır; değilse false (çağıran sayfayı yeniler).</summary>
        /// <summary>Sis kalkışı ya da büyüme sahnesi sürüyor: kısa kutlamalar bekler.</summary>
        public bool InScene => _cine;

        public bool PlayGrowUp(Logic.Progression.GrowthStage stage, System.Action done)
        {
            if (!_built || _world == null || _world.Walker == null || !gameObject.activeInHierarchy) return false;
            StartCoroutine(SafeScene(d => GrowUp(stage, d), done));
            return true;
        }

        private System.Collections.IEnumerator GrowUp(Logic.Progression.GrowthStage stage, System.Action done)
        {
            while (StoryPlayer.Playing || _cine || _overview) yield return null;   // hikâye konuşması ya da sis sahnesi bitsin
            if (_world == null || _world.Walker == null) { done?.Invoke(); yield break; }
            _cine = true;
            if (_hudGroup != null) _hudGroup.blocksRaycasts = false;
            HideCare();
            var w = _world.Walker;
            w.Steer(Vector2.zero); w.Stop();
            var bars = new[] { Bar(true), Bar(false) };
            var p = w.transform.position;
            var hgt = PetModels.RealHeight * w.transform.lossyScale.y;
            var fwd = Quaternion.Euler(0f, _camYaw, 0f) * Vector3.forward;
            _cinePos = p - fwd * Mathf.Max(4.6f, hgt * 2.6f) + Vector3.up * (hgt * 1.0f);
            _cineLook = p + Vector3.up * (hgt * 0.55f);
            var camAt = _world.Local(_cinePos);
            w.Face(camAt.x, camAt.y);
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                if (_hudGroup != null) _hudGroup.alpha = 1f - t;
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, 96f, t));
                yield return null;
            }
            if (_hudGroup != null) _hudGroup.alpha = 0f;
            // eski Okti döner, altında altın ışık büyür
            if (!w.Show("dance2")) w.Cheer();
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            var glow = GainFx.Glow(_world.transform, GainFx.StoneColor, 1f, false); _growGlow = glow;
            glow.position = p + Vector3.up * hgt * 0.5f;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 1.3f) { glow.localScale = Vector3.one * Mathf.Lerp(0.3f, hgt * 2.2f, t * t); yield return null; }
            // beyaz parlama; en parlak anda yeni evrenin modeli
            var flash = Ui.Fill(App.Overlay.transform, "GrowFlash"); OwnedBy.Set(flash, this);
            var fi = flash.gameObject.AddComponent<Image>(); fi.color = new Color(1f, 0.98f, 0.9f, 0f); fi.raycastTarget = true;
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { fi.color = new Color(1f, 0.98f, 0.9f, t * 0.95f); yield return null; }
            var pos = w.Hop.Air ? w.SafeSpot : w.Position; var yaw = w.Heading;
            var def = App.Data.Pet(App.State.PetId);
            var items = App.State.Inventory.Equipped.Values.Select(App.Data.Item).Where(i => i != null).ToList();
            Destroy(w.gameObject);
            if (def != null) { _world.PlacePet(def, stage, items, pos.x, pos.y); _world.Walker.Teleport(pos.x, pos.y, yaw); BindWalker(); _world.Walker.Blocked = Blocked; }
            Audio.Sfx.Play(Audio.SfxKind.Success);
            Audio.Haptics.Medium();
            World.HitStop.Do();
            yield return null;
            if (_world.Walker != null) _world.Walker.Celebrate();
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { fi.color = new Color(1f, 0.98f, 0.9f, (1f - t) * 0.95f); glow.localScale *= 0.96f; yield return null; }
            Destroy(flash.gameObject); Destroy(glow.gameObject);
            // konfeti + bilgi kartı; kapanana kadar Okti dans etmeye devam eder
            var closed = false;
            GrowUpCard.Show(App, stage, () => closed = true);
            // kartın ortasında arkadaşın kendisi var: arkasında ikinci bir kopyası görünmesin (27 Aralık 2026)
            for (var t = 0f; t < 0.6f && !closed; t += Time.deltaTime) yield return null;
            var hidden = _growHidden; hidden.Clear();
            if (_world.Walker != null) foreach (var r in _world.Walker.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            while (!closed) yield return null;
            foreach (var r in hidden) if (r != null) r.enabled = true;
            hidden.Clear();
            if (_world.Walker != null) _world.Walker.Celebrate();
            for (var t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                foreach (var b in bars) b.sizeDelta = new Vector2(0f, Mathf.Lerp(96f, 0f, t));
                if (_hudGroup != null) _hudGroup.alpha = t;
                yield return null;
            }
            foreach (var b in bars) Destroy(b.gameObject);
            if (_hudGroup != null) { _hudGroup.alpha = 1f; _hudGroup.blocksRaycasts = true; }
            _cine = false;
            done?.Invoke();
        }

        private RectTransform Bar(bool top)
        {
            var b = Ui.Rect(Root, top ? "BarTop" : "BarBottom", new Vector2(0.5f, top ? 1f : 0f), Vector2.zero);
            b.anchorMin = new Vector2(0f, top ? 1f : 0f); b.anchorMax = new Vector2(1f, top ? 1f : 0f);
            b.pivot = new Vector2(0.5f, top ? 1f : 0f); b.anchoredPosition = Vector2.zero; b.sizeDelta = Vector2.zero;
            var img = b.gameObject.AddComponent<Image>(); img.color = Color.black; img.raycastTarget = true; Bleed.Edge(img, top);
            b.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;   // ada arayüzü çekilirken bantlar görünür kalır
            return b;
        }

        // ------------------------------------------------------------------ dokunuş tepkileri (A1, O4; 23 Ekim 2026)
        // ------------------------------------------------------------------ G2 Okti'ye dokun + G1 ihtiyaç baloncuğu (23 Ekim 2026, onaylı)
        // Besle/Yıka düğmeleri kalktı. Okti'ye dokununca çevresinde üç baloncuk açılır (Besle, Yıka, Giydir); Okti acıkınca ya da
        // kirlenince başının üstünde tek düşünce baloncuğu belirir, dokununca yiyecek/sabun tepsisi açılır (yoksa dükkâna koşar).
        private readonly List<(Button B, Vector2 Off)> _careBubbles = new List<(Button, Vector2)>();
        private float _careFor;
        private Button _needBubble;
        private Vector2 _needOff;
        private readonly List<HudRect> _needRects = new List<HudRect>();
        private Image _needIcon;
        private Logic.Pet.StatKind? _need;
        private float _needCheck;
        private const float NeedBelow = 35f;   // gösterge bunun altına inince baloncuk (üzgün eşiğinden biraz önce, cezasız)

        private void ShowDressBubble()
        {
            if (_careBubbles.Count == 0)
            {
                // K2 B (3 Kasım 2026): dördüncü baloncuk "Oyna" (plaj topu); dördü başın çevresinde yay çizer
                Add("care_feed", T("hud.feed"), "#7A1E14", new Vector2(-250f, 20f), () => { HideCare(); OnFeed(); });   // besleme ipucu beslenince biter (sürükleme eli gösterilsin)
                Add("care_wash", T("hud.wash"), "#A04C6A", new Vector2(-88f, 125f), () => { HideCare(); OnWash(); });
                Add("care_dress", T("hud.dress"), "#27467E", new Vector2(88f, 125f), () =>
                {
                    HideCare();
                    TipDone(Onboarding.Wardrobe);
                    App.Stage.SetPetVisible(true);
                    App.Open(AppPage.Wardrobe);
                });
                Add("care_play", T("hud.play_ball"), "#9E1B3C", new Vector2(250f, 20f), () => { HideCare(); OnPlayBall(); });
            }
            _careFor = 4f;
            TipDone(Onboarding.Wardrobe);   // "Okti'ye dokun" öğrenildi
            if (App.State.SeenTips.Add(SpotPetFlag)) App.Save();   // K5 B: ilk dokunuş karartması bir daha yok
            if (_coach != null && _coach.Id.EndsWith(":pet")) { _coach.Done(); _coach = null; _tipGap = 1.5f; }   // karartma hemen kalkar
            var i = 0;
            foreach (var (b, _) in _careBubbles) { b.gameObject.SetActive(true); Bump.Play(b.transform, 0.25f + i++ * 0.05f); }
            UpdateCareBubbles();

            // 24 Ekim 2026 (kullanıcı: "beyaz yuvarlaklar hâlâ duruyor, gölgeli çerçeve yap"): beyaz daire yok; çerçevesiz 3B simge
            // + seçili gösterge çerçevesi (GoldKit.Icon3D), yeşil kurdele etiket — HUD düğmeleriyle aynı dil
            void Add(string icon, string label, string extrude, Vector2 off, System.Action act)
            {
                var (b, _, _) = GoldKit.Icon3D(_gLayer, icon, 138f, Vector2.zero, Vector2.zero, Theme.Hex(extrude), () => act(), label, GoldKit.Tone.Green, _careBubbles.Count * 0.4f, "act_base");
                _careBubbles.Add((b, off));
            }
        }

        // ------------------------------------------------------------------ K2 B: top oyunu + okşama (3 Kasım 2026)
        private PlaySession _play;

        /// <summary>
        /// Okti menüsündeki "Oyna" (22 Aralık 2026): top, baloncuk ya da saklambaç. Kamera Okti'nin karşısına geçer, gösterge çekilir;
        /// bitince mevcut ritim işler (20 sn içinde ikincisi soluklanma der).
        /// </summary>
        private void OnPlayBall() => StartPlay(Guide.Current(App.State, App.Level)?.Id == "play" ? PlayToy.Ball : (PlayToy?)null);

        private void StartPlay(PlayToy? toy, bool moved = false)
        {
            var w = _world.Walker;
            if (_play != null || _cine || _overview || w == null || StoryPlayer.Playing) return;
            if (w.Hop.Air) { if (!_playWait) { _playWait = true; w.Steer(Vector2.zero); StartCoroutine(PlayWhenLanded(toy, moved)); } return; }      // önce insin
            if (!App.PlayRhythm.Ready(App.UtcNow))
            {
                _toast.Say(CareFeedback.Message(App.Loc, CareAction.Play, CareResult.Resting, App.State.PetName));
                return;
            }
            var at = w.Position;
            if (!_terrain.Walkable(at.x, at.y))
            {
                // suda: önce kıyıya çıkar, oyun orada başlar
                var swim = _terrain.PathAshore(at.x, at.y);
                var s = swim.Count > 0 ? swim[swim.Count - 1] : _terrain.NearestWalkable(at.x, at.y, 30f);
                if (!float.IsNaN(s.x)) w.WalkTo(s.x, s.z, () => { if (this != null && _play == null) StartPlay(toy); });
                return;
            }
            EndStick(); w.Steer(Vector2.zero); w.Stop();
            if (!moved && IslandActor.OpenSpot(_world, _camYaw, out var open))
            {
                // dar yerde (kıyı, çalı arası, yapı dibi) önce yakındaki açıklığa yürür
                if (w.WalkTo(open.x, open.y, () => { if (this != null && _play == null) StartPlay(toy, true); })) return;
            }
            _cine = true;
            var fwd = Quaternion.Euler(0f, _camYaw, 0f) * Vector3.forward;
            var actor = new IslandActor(_world, _camYaw);
            var h = w.Height; var p = w.transform.position;
            _cineLook = p + Vector3.up * h * 0.95f + fwd * 0.4f;
            _cinePos = p - fwd * Mathf.Max(5f, h * 3.4f) + Vector3.up * h * 1.55f;
            var floor = _world.World(_cinePos.x - MapWorld.Origin.x, _cinePos.z - MapWorld.Origin.z).y + 0.9f;
            if (_cinePos.y < floor) _cinePos.y = floor;
            _play = PlaySession.Begin(App, actor, toy, played =>
            {
                if (this == null || App == null) return;   // ekran kapandıysa (WebGL boş başvuruyu yakalamaz)
                _play = null; _cine = false;
                if (!played) return;
                var r = App.FinishBallGame();
                if (r == CareResult.Ok) GoldProfile.FlyCare(App.Overlay.transform, 2, HudIcons[2], PetScreen());
                _toast.Say(CareFeedback.Message(App.Loc, CareAction.Play, r, App.State.PetName, QuestWaiting(CareAction.Play)));
                RefreshHud();
            });
        }

        /// <summary>Test: "toy ball|bubble|hide" başlatır; "act", "state", "close" açık oyuna gider.</summary>
        public string DebugToy(string arg)
        {
            if (PlaySession.Current != null) return PlaySession.Current.Debug(arg);
            StartPlay(arg == "bubble" ? PlayToy.Bubble : arg == "hide" ? PlayToy.Hide : arg == "ball" ? PlayToy.Ball : (PlayToy?)null);
            return PlaySession.Current != null ? "başladı" : "başlamadı";
        }

        /// <summary>Parmak Okti'nin üstünde 1 sn gezindi: sevme (kalp + sevinç; küçük mutluluk en sık 6 sn'de bir).</summary>
        private void Stroked()
        {
            if (_world.Walker == null) return;
            _world.Walker.Petted();
            App.PetStroke();
            if (Onboarding.Pending(App.State, PetStrokeTip)) { Onboarding.Done(App.State, PetStrokeTip); App.Save(); }
            if (_strokeSaid < Time.unscaledTime) { _toast.Say(T("care.petted")); _strokeSaid = Time.unscaledTime + 12f; }
            RefreshHud();
        }

        private float _strokeSaid;

        /// <summary>
        /// Ekran noktası Okti'nin üstünde mi? GB21-6 (kullanıcı: "Okti'ye basınca joystick aktif oluyor"): çarpışma kutusu gövdeden
        /// küçüktü (baş ve kollar dışarıda); artık görünen modelin ekrandaki dikdörtgeni (%8 pay) ya da çarpışma kutusu.
        /// </summary>
        private bool OnPetBody(Vector2 screen)
        {
            if (_world.Walker == null) return false;
            var r = PetScreenRect();
            if (r.width > 1f && r.Contains(screen)) return true;
            foreach (var h in Physics.RaycastAll(App.Stage.Camera.ScreenPointToRay(screen), 200f)) if (h.collider.gameObject.name == "pet") return true;
            return false;
        }

        private Renderer[] _petRends;
        private Transform _petRendsOf;

        /// <summary>Okti'nin görünen modelinin ekran dikdörtgeni (top, kalp gibi geçici efektler hariç); yoksa boş.</summary>
        private Rect PetScreenRect()
        {
            var w = _world.Walker;
            if (w == null) return Rect.zero;
            if (_petRends == null || _petRendsOf != w.transform || System.Array.Exists(_petRends, x => x == null))
            {
                _petRendsOf = w.transform;
                _petRends = System.Array.FindAll(w.GetComponentsInChildren<Renderer>(), x => x is SkinnedMeshRenderer || (x is MeshRenderer && x.GetComponent<FaceCamera>() == null && !x.name.StartsWith("beach")));
            }
            var has = false; var b = new Bounds();
            foreach (var x in _petRends)
            {
                if (x == null || !x.enabled || !x.gameObject.activeInHierarchy) continue;
                if (!has) { b = x.bounds; has = true; } else b.Encapsulate(x.bounds);
            }
            if (!has) return Rect.zero;
            var cam = App.Stage.Camera;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (var i = 0; i < 8; i++)
            {
                var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = cam.WorldToScreenPoint(c);
                if (p.z <= 0f) return Rect.zero;
                x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
            }
            var padX = (x1 - x0) * 0.08f; var padY = (y1 - y0) * 0.08f;
            return Rect.MinMaxRect(x0 - padX, y0 - padY, x1 + padX, y1 + padY);
        }
        /// <summary>İlk okşama işareti (Nasıl oynanır'da anlatılır; ayrı ipucu çıkmaz).</summary>
        private const string PetStrokeTip = "pet_stroke";

        private void HideCare()
        {
            _careFor = 0f;
            foreach (var (b, _) in _careBubbles) if (b != null) b.gameObject.SetActive(false);
        }

        private Vector3 PetHeadWorld => _world.Walker.transform.position + Vector3.up * 2.6f * _world.Walker.transform.localScale.y;

        private void UpdateDressBubble() => UpdateCareBubbles();

        private void UpdateCareBubbles()
        {
            UpdateNeedBubble();
            if (_careBubbles.Count == 0 || !_careBubbles[0].B.gameObject.activeSelf) return;
            if (GuideHoldsCare) _careFor = Mathf.Max(_careFor, 0.5f);   // rehberin bakım adımında menü kendiliğinden kapanmaz (ilk kullanım)
            if ((_careFor -= Time.deltaTime) <= 0f || _overview || _cine || _world.Walker == null || _world.Walker.Moving) { HideCare(); return; }
            var sp = App.Stage.Camera.WorldToScreenPoint(PetHeadWorld);
            if (sp.z <= 0f) return;
            var ui = new UiFrame(Root);
            var low = Mathf.Min(ui.Y(sp.y), Root.rect.height - 125f - 330f);      // yamaçta Okti yukarıdayken baloncuklar üst göstergelerin altına girmesin
            foreach (var (b, off) in _careBubbles) ((RectTransform)b.transform).anchoredPosition = new Vector2(Mathf.Clamp(ui.X(sp.x), 330f, Root.rect.width - 330f), low) + off;
        }

        /// <summary>G1: en düşük bakım göstergesi (tokluk, temizlik) eşiğin altındaysa başının üstünde düşünce baloncuğu.</summary>
        private void UpdateNeedBubble()
        {
            if (_world.Walker == null) return;
            if ((_needCheck -= Time.deltaTime) <= 0f)
            {
                _needCheck = 1f;
                var st = App.State.Stats;
                Logic.Pet.StatKind? need = null;
                if (st[Logic.Pet.StatKind.Fullness] < NeedBelow) need = Logic.Pet.StatKind.Fullness;
                else if (st[Logic.Pet.StatKind.Cleanliness] < NeedBelow) need = Logic.Pet.StatKind.Cleanliness;
                if (need != _need)
                {
                    _need = need;
                    if (need != null)
                    {
                        if (_needBubble == null)
                        {
                            _needBubble = Candy.Round(_gLayer, Candy.White, "food_apple", 112f, Vector2.zero, Vector2.zero, () =>
                            {
                                if (_need == Logic.Pet.StatKind.Cleanliness) OnWash(); else OnFeed();
                            });
                            Hover.On(_needBubble, 5f);
                            _needBubble.gameObject.AddComponent<PressBounce>();
                            // düşünce kuyruğu: başa doğru iki küçük nokta
                            for (var i = 0; i < 2; i++)
                            {
                                var dot = Ui.Rect(_needBubble.transform, "Dot", new Vector2(0.2f, 0f), new Vector2(i == 0 ? 30f : 18f, i == 0 ? 30f : 18f), new Vector2(-14f - i * 22f, -12f - i * 26f));
                                Ui.Panel(dot, new Color(1f, 0.97f, 0.88f), 15f).raycastTarget = false;
                            }
                            _needIcon = _needBubble.transform.Find("Icon food_apple")?.GetComponent<Image>();
                        }
                        if (_needIcon != null) _needIcon.sprite = Ui.Icon(need == Logic.Pet.StatKind.Cleanliness ? "clean_soap" : "food_apple");
                        Bump.Play(_needBubble.transform, 0.3f);
                    }
                }
            }
            var show = _need != null && !_overview && !_cine && _tray == null && (_careBubbles.Count == 0 || !_careBubbles[0].B.gameObject.activeSelf);
            if (_needBubble == null) return;
            var fresh = !_needBubble.gameObject.activeSelf; if (fresh == show) _needBubble.gameObject.SetActive(show);
            if (!show) return;
            var w = _world.Walker.transform; var sp = App.Stage.Camera.WorldToScreenPoint(w.position + Vector3.up * (PetModels.RealHeight * w.localScale.y + 0.1f));
            if (sp.z <= 0f) return;
            // düşünce baloncuğu başın hemen üstünde durur; sayaçların ve yer adının üstüne binmez, yanına kayar (iPad, 28 Aralık 2026: Güneş Taşı sayacının arkasında kalıyordu)
            var ui = new UiFrame(Root); var at = new Vector2(ui.X(sp.x) + 104f, ui.Y(sp.y) + 96f); var to = at;
            HudRects(); _needRects.Clear(); _needRects.AddRange(_hudRects); foreach (var (rt, _, on) in _tags) if (on && rt != null && rt.gameObject.activeInHierarchy) _needRects.Add(TagBox(rt));
            // panonun, isteğin ve toplanacak şeyin baloncuğunun üstüne de binmez (28 Aralık 2026)
            void Also(Component b) { if (b != null && b.gameObject.activeInHierarchy) _needRects.Add(RectOn((RectTransform)b.transform)); }
            Also(_boardBalloon); foreach (var q in _reqBubbles) Also(q.B); foreach (var g in _gBubbles.Values) Also(g);
            // yukarıda yer yoksa baloncuk aşağı iner ama noktaları arkadaşın yüzüne düşmez, yanına geçer (28 Aralık 2026)
            var face = PetBox(); if (face.X1 > face.X0) _needRects.Add(new HudRect(face.X0, Mathf.Lerp(face.Y0, face.Y1, 0.45f), face.X1, face.Y1 - 6f));
            // kutuya düşünce noktaları da girer (sol altta): noktalar "Oyna!" yazısının üstüne düşüyordu (28 Aralık 2026)
            to += DotShift; var clear = HudClear.Push(ref to.x, ref to.y, 70f, 82f, _needRects, Root.rect.width, Root.rect.height); to -= DotShift;
            if (clear) _needOff = fresh ? to - at : Vector2.Lerp(_needOff, to - at, 1f - Mathf.Exp(-9f * Time.deltaTime));
            ((RectTransform)_needBubble.transform).anchoredPosition = at + _needOff;
        }

        /// <summary>Dokunma ışınına en yakın süs (ağaç, palmiye, çalı, deniz yıldızı) dürtülür; yakındaki yengeçler kaçar.</summary>
        private void PokeNear(Ray ray, float groundDist, Vector2 at)
        {
            Wobble best = null; var bestT = float.MaxValue;
            foreach (var (pos, rad, w) in _world.Reactive)
            {
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                var c = _world.World(pos.x, pos.y) + Vector3.up * rad;   // gövde ortası kabaca
                var t = Vector3.Dot(c - ray.origin, ray.direction);
                if (t <= 0f || t > groundDist + rad * 2f) continue;
                var d = Vector3.Distance(ray.origin + ray.direction * t, c);
                if (d < rad * 1.1f && t < bestT) { bestT = t; best = w; }
            }
            if (best != null) best.Poke(ray.origin);
            foreach (var (pos, crab) in _world.Crabs)
                if (crab != null && Vector2.Distance(pos, at) < 2.2f) crab.Scare(at);
        }

        /// <summary>Suya dokununca halka (yürünmez).</summary>
        private void TapWater(Ray ray)
        {
            var plane = new Plane(Vector3.up, _world.transform.position);   // deniz yüzeyi: yerel y = 0
            if (!plane.Raycast(ray, out var d) || d > 220f) return;
            Ripple.Spawn(ray.GetPoint(d));
        }

        /// <summary>Yürü modunda yürür; kuşbakışında hemen oraya geçer (hızlı geçiş) ve yürü moduna döner.</summary>
        private void GoTo(float x, float z, System.Action arrived)
        {
            var walker = _world.Walker;
            if (walker == null) { arrived?.Invoke(); return; }
            if (_overview)
            {
                var w = _terrain.NearestWalkable(x, z);
                if (float.IsNaN(w.x)) return;
                walker.Teleport(w.x, w.z, _camYaw);
                ToggleMode();
                SnapCamera();
                arrived?.Invoke();
                return;
            }
            if (walker.WalkTo(x, z, arrived)) return;
            // yol yok: zaten yanındaysa iş yapılır, uzaktaysa (adacık, açık deniz) kapı uzaktan açılmaz
            if (Vector2.Distance(walker.Position, new Vector2(x, z)) < 4.5f) arrived?.Invoke();
            else if (arrived != null) _toast.Say(T("swim.far"));
        }

        /// <summary>Bölgeye gir (ör. hata ayıklama: "region region_shop").</summary>
        public void EnterById(string id)
        {
            var v = _views.FirstOrDefault(x => x.Region.Id == id);
            if (v != null && v.Unlocked) EnterRegion(v);
        }

        private void EnterRegion(RegionView v)
        {
            // H3: bölgede bekçinin günlük sayfası (bölümü açıldıysa) — Defter'de birleşir
            var page = Logic.Story.LorePages.OnRegion(App.Data.Story, App.State.Story, App.Data.Story.ChapterFor(App.State.Story), v.Region.Id);
            if (page != null) Toast.Post(App.Overlay.transform, Th, T("lore.found", page.Number));
            App.State.VisitedRegions.Add(v.Region.Id);
            App.State.LastRegion = v.Region.Id;
            App.Save();
            // K4 A: Oyun Kulübesi'nde kapı yüzeyi dalgalanır, kısa yıldız tüneli (ilk 1,5 sn, sonra 0,8 sn), sonra koşu
            if (v.Region.Id == "region_game_hut" && _world.Gate != null)
            {
                if (_tunnel) return;
                _tunnel = true;
                var first = !App.State.SeenTips.Contains(GateFlag);
                if (first) { App.State.SeenTips.Add(GateFlag); App.Save(); }
                _world.Gate.Ripple();
                var region = v.Region;
                StarTunnel.Play(App.Overlay.transform, first ? 1.5f : 0.8f, () =>
                {
                    if (this == null || App == null) return;
                    _tunnel = false;
                    App.Enter(region, msg => { if (this != null) _toast.Say(msg); });
                });
                return;
            }
            App.Enter(v.Region, msg => _toast.Say(msg));
        }

        private bool _tunnel, _spotHooked, _lookReturn;
        /// <summary>İki parmakla bakma: ekran genişliği kadar kaydırma = 180°; bırakınca 2 sn sonra 90°/sn ile arkaya (alt ajan benchmark'ı).</summary>
        private const float LookDegPerScreen = 180f, LookReturnAfter = 2f, LookReturnSpeed = 90f;
        private bool LookOn => App.State?.Settings != null && App.State.Settings.CameraLook;

        private int CountRole(Role r) { var n = 0; foreach (var kv in _fingers) if (kv.Value.Role == r) n++; return n; }
        private const string GateFlag = "stargate_entered", GateToldFlag = "stargate_told";

        /// <summary>Okti Yıldız Kapısı'na ilk kez yaklaştı: Mavi tek cümle söyler (bir kez).</summary>
        private bool OnGateNear()
        {
            if (App.State.SeenTips.Contains(GateToldFlag)) return true;
            if (MaviTelling || !MaviNews(T("mavi.stargate"))) return false;
            App.State.SeenTips.Add(GateToldFlag); App.Save(); return true;
        }

        private void Collect(GameObject go, string id)
        {
            // yürürken üstünden geçince kendiliğinden toplandıysa adı değişmiştir: varış haberi ikinci kez toplamaz
            if (!id.StartsWith("sparkle_") || !int.TryParse(id.Substring("sparkle_".Length), out var idx)) return;
            var sp = _sparkles.FirstOrDefault(s => s.Index == idx);
            if (sp == null) return;
            if (_sparkDay == Day) Sparkles.Take(App.State.Sparkles, Day, sp);      // ada gece yarısından önce açıldıysa dünün parıltısı bugünün hakkını yemez
            TipDone(Onboarding.Sparkle);
            // açılma (M5): kristal dönüp patlar, pet zafer hareketi yapar, pırıltı sesi; XP parçaları kristalden pete akar
            _sparkleObjs.Remove(idx);
            go.name = "opened_sparkle";
            _xpFrom = go.transform.position;
            var fl = go.GetComponent<SparkleFloat>();
            if (fl != null) fl.Open(); else Destroy(go);
            if (_world.Walker != null) { _world.Walker.Face(go.transform.position.x - _world.transform.position.x, go.transform.position.z - _world.transform.position.z); _world.Walker.Cheer(); }
            Audio.Sfx.Play(Audio.SfxKind.Sparkle);
            var entry = App.Data.Collection.FirstOrDefault(e => e.Id == sp.EntryId);
            if (entry == null) return;
            var isNew = Logic.Meta.CollectionBook.Discover(App.State.Collection, entry, App.State.Counters);
            var page = Logic.Story.LorePages.OnSparkle(App.Data.Story, App.State.Story, App.Data.Story.ChapterFor(App.State.Story), Day);
            if (page != null) Toast.Post(App.Overlay.transform, Th, T("lore.found", page.Number));
            _toast.Say(isNew ? T("map.sparkle_new", entry.Name) : T("map.sparkle_again", entry.Name));
            App.Save();
            App.GrantXp(isNew ? 10 : 3, Logic.Economy.XpSource.Achievement);
        }

        private List<Logic.Story.SurpriseSpot> _surprises = new List<Logic.Story.SurpriseSpot>();
        private Mailbox _mailbox;

        private async void RefreshMailFlag()
        {
            await App.RefreshMail();
            await App.RefreshGifts();
            if (this == null || _mailbox == null) return;
            _mailbox.Unread = App.MailUnread > 0 || App.PendingGifts.Count > 0;   // ebeveyn mesajı ya da hediye paketi
            // yeni mektubun haberini Mavi getirir (GameBootstrap.RefreshMail → MailBox.Tell, her mektup bir kez); okunmamış durdukça
            // Harita'nın altında martı ve kutunun üstünde zarf görünür (Moyo Oyun 5). Eski "oturumda bir kez" baloncuğu bunlarla kalktı.
        }

        /// <summary>Sürpriz bulundu (O3): ödül günde bir kez (küçük XP), kısa söz; puan ya da seri yok.</summary>
        /// <summary>Açık denizdeki adacıkta her gün bir sürpriz daha (22 Aralık 2026): yüzerek gidilir.</summary>
        private void AddIsletSurprise(IEnumerable<Logic.Story.SurpriseDef> todays)
        {
            var at = _terrain.NearestWalkable(Islet.x, Islet.y, 5f);
            if (float.IsNaN(at.x) || _surprises.Any(s => Vector2.Distance(new Vector2(s.X, s.Z), new Vector2(at.x, at.z)) < 9f)) return;
            var today = new HashSet<string>(todays.Select(d => d.Id));
            var rest = App.Data.Story.Surprises.Where(d => d.MinLevel <= App.Level && !today.Contains(d.Id)).ToList();
            if (rest.Count == 0) return;
            _surprises.Add(new Logic.Story.SurpriseSpot { Def = rest[Day % rest.Count], X = at.x, Z = at.z });
        }

        /// <summary>İlk kez suya giriş: yüzdüğünü ve gerçek denizde büyük gerektiğini bir kez söyler.</summary>
        private void OnEnteredWater()
        {
            if (!App.State.SeenTips.Add("swim_first")) return;
            App.Save();
            _toast.Say(T("swim.first"));
        }

        /// <summary>"Dalış" (23 Aralık 2026): Okti sudan yay çizip dalar, su ekranı kaplar, altında serbest yüzme açılır; göl ve deniz ayrıdır. Dönüşte aynı yerden çıkar.</summary>
        private void Dive()
        {
            var w = _world.Walker; if (WaterCover.Busy || w == null || !w.Swimming || w.Hop.Air) return; var lake = _terrain.InLake(w.Position.x, w.Position.y); w.Jump(); _diveT = 1.35f; _diveLake = lake;
        }

        private float _diveT; private bool _diveLake;
        private void UpdateDive()
        {
            if (_diveT <= 0f) return; _diveT -= Time.deltaTime; if (_diveT > 0f && !_world.Walker.Under) return; _diveT = 0f; if (!_world.Walker.Swimming && !_world.Walker.Under) return;
            var id = _diveLake ? "dive_lake" : "dive"; var app = App; WaterCover.Play(app.Overlay.transform, Theme.Hex(_diveLake ? "#2C7A5E" : "#1F7F93"), false, () => { if (this != null && isActiveAndEnabled) app.OpenMiniGame(id); });      // arada başka sayfa açıldıysa dalınmaz
        }

        public string DebugWind(string arg)
        {
            var w = _world.Walker; var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (arg == "caravan")
            {
                var c = _world.GetComponentInChildren<CrabCaravan>(true);
                if (c == null) return "yok";
                var at = _terrain.NearestWalkable(c.Head.x, c.Head.y + 4.5f);
                DebugTeleport(at.x, at.z, 180f);
                return c.Describe();
            }
            if (int.TryParse(arg, out var i))
            {
                var all = _terrain.WindSpots(3); if (i < 0 || i >= all.Count) return "yok";
                var s = all[i]; var from = _terrain.NearestWalkable(s.x - s.dx * 3.5f, s.z - s.dz * 3.5f);
                DebugTeleport(from.x, from.z, Mathf.Atan2(s.dx, s.dz) * Mathf.Rad2Deg);
            }
            var car = _world.GetComponentInChildren<CrabCaravan>(true);
            return string.Format(ci, "x={0:0.0} z={1:0.0} y={2:0.0} üst={3:0.0} hava={4} süzülme={5} inilir={6} kervan={7}", w.Position.x, w.Position.y, w.Hop.Y,
                w.Hop.Above, w.Hop.Air, w.Gliding, _terrain.Landable(w.Position.x, w.Position.y), car != null ? car.Describe() : "yok");
        }

        private void BindWalker() { RebindWonders(); foreach (var r in _world.GetComponentsInChildren<Resident3D>(true)) r.BindPet(_world.Walker.transform); _world.Walker.EnteredWater = OnEnteredWater; _world.Walker.GlideStarted = OnGlideStarted; _world.Walker.Viewer = App.Stage.Camera != null ? App.Stage.Camera.transform : null; }

        private System.Collections.IEnumerator PlayWhenLanded(PlayToy? toy, bool moved)
        {
            for (var t = 0f; t < 12f && _world.Walker != null && _world.Walker.Hop.Air; t += Time.deltaTime) yield return null;
            _playWait = false;
            if (_world.Walker != null && !_world.Walker.Hop.Air) StartPlay(toy, moved);
        }
        private bool _playWait;

        private void OnGlideStarted()
        {
            if (App == null || StoryPlayer.Playing || !App.State.SeenTips.Add("glide_first")) return;
            App.Save();
            _toast.Say(T("glide.first"));
        }

        private static readonly Vector2 Islet = new Vector2(23.5f, -79f);

        /// <summary>Henüz bulunmamış en yakın sürpriz; adacıktaki yüzmeyi gerektirir, kıyıda başkası varken seçilmez.</summary>
        private SurpriseView NearSurprise(Vector2 me, float reach)
        {
            SurpriseView best = null; var bd = float.MaxValue;
            foreach (var s in _world.GetComponentsInChildren<SurpriseView>())
            {
                if (s.Taken) continue;
                var p = _world.Local(s.transform.position); var d = Vector2.Distance(me, p);
                if (d > reach) continue;
                if (Vector2.Distance(p, Islet) < 9f && Vector2.Distance(me, Islet) > 14f) d += 1000f;
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }

        /// <summary>
        /// Eylem düğmesi: yakındaki sürprize "Bak" (26 Aralık 2026: yalnız üstüne dokununca açılıyordu, yanına giden çocuğa bir şey olmuyordu).
        /// Üstüne basınca kendiliğinden bulunur, parıltı gibi.
        /// </summary>
        private bool SurpriseAction(Vector2 p, out System.Action act)
        {
            act = null;
            var s = NearSurprise(p, 3.4f);
            if (s == null) return false;
            var go = s.gameObject;
            if (Vector2.Distance(p, _world.Local(go.transform.position)) < 1.2f) { CollectSurprise(go); return false; }
            act = () => { if (go != null) CollectSurprise(go); };
            return true;
        }

        private void CollectSurprise(GameObject go)
        {
            if (!int.TryParse(go.name.Substring("surprise_".Length), out var idx) || idx < 0 || idx >= _surprises.Count) return;
            var def = _surprises[idx].Def;
            var view = go.GetComponent<SurpriseView>();
            if (view != null) view.React();
            if (_world.Walker != null) { _world.Walker.Face(go.transform.position.x - _world.transform.position.x, go.transform.position.z - _world.transform.position.z); _world.Walker.Cheer(); }
            if (!Logic.Story.DailySurprises.Take(App.State.Story, Day, def.Id)) return;
            _toast.Say(def.Say);
            _xpFrom = go.transform.position + Vector3.up * 0.6f;
            App.RecordActivity("surprise_found");
            App.Save();
            App.GrantXp(def.Xp, Logic.Economy.XpSource.Achievement);
        }

        /// <summary>Test: listedeki i. sürprizin yanına ışınlan (kamera ona baksın). Bugün adada yoksa ya da alındıysa yakına yeniden konur; bugünün yerleri döner.</summary>
        public string DebugSurprise(int i)
        {
            var all = App.Data.Story.Surprises;
            if (i >= 0 && i < all.Count && _world.Walker != null)
            {
                var k = _surprises.FindIndex(q => q.Def.Id == all[i].Id);
                if (k < 0)
                {
                    var me = _world.Walker.transform.localPosition; var at = _terrain.NearestWalkable(me.x + 6f, me.z + 6f); if (float.IsNaN(at.x)) return "yer yok";
                    k = _surprises.Count; _surprises.Add(new Logic.Story.SurpriseSpot { Def = all[i], X = at.x, Z = at.z });
                }
                var s = _surprises[k];
                if (_world.transform.Find("surprise_" + k) == null)
                {
                    App.State.Story.SurprisesTaken?.Remove(s.Def.Id);
                    SurpriseView.Create(_world.transform, k, s.Def.Kind, new Vector3(s.X, _terrain.Height(s.X, s.Z), s.Z));
                }
                var w = _terrain.NearestWalkable(s.X - 3f, s.Z - 3f);
                for (var q = 0; q < 16; q++)        // önü açık bir yer: kayanın öbür yanına konan oyuncu düz yürüyünce sürprize varamaz
                {
                    var a = (225f + q * 22.5f) * Mathf.Deg2Rad; var o = (x: s.X + Mathf.Sin(a) * 4f, z: s.Z + Mathf.Cos(a) * 4f);
                    if (_terrain.Walkable(o.x, o.z) && _terrain.LineWalkable(o.x, o.z, s.X, s.Z)) { w = o; break; }
                }
                if (!float.IsNaN(w.x)) { _world.Walker.Teleport(w.x, w.z, 45f); _camYaw = Mathf.Atan2(s.X - w.x, s.Z - w.z) * Mathf.Rad2Deg; }
            }
            return string.Join(", ", _surprises.Select((s, k) => k + ":" + s.Def.Kind + "@" + s.X.ToString("0") + "," + s.Z.ToString("0")));
        }

        /// <summary>Test: pete dokunmuş gibi (A1 tepki + giydir baloncuğu).</summary>
        public string DebugPetTap()
        {
            if (_world.Walker == null) return "pet yok";
            var r = Logic.Story.OktiReactions.Next(App.State.Story);
            _world.Walker.React(r);
            ShowDressBubble();
            return r;
        }

        private void TapMailbox()
        {
            var spot = _mailbox.transform.localPosition + _mailbox.transform.localRotation * Vector3.forward * 1.3f;      // kutunun önü: direğin içine yürüyordu (29 Aralık 2026)
            GoTo(spot.x, spot.z, () => { Audio.Sfx.Play(Audio.SfxKind.Pop); App.Open(AppPage.Mail); });
        }

        /// <summary>Test: posta kutusunun önüne ışınlan (tap: kutuya dokunulmuş gibi yürü ve aç).</summary>
        public void DebugMailbox(bool tap = false)
        {
            if (_mailbox == null || _world.Walker == null) return;
            var p = _world.Local(_mailbox.transform.position);
            var w = _terrain.NearestWalkable(p.x + 2.5f, p.y + 2.5f);
            if (float.IsNaN(w.x)) return;
            _world.Walker.Teleport(w.x, w.z, 0f);
            _camYaw = Mathf.Atan2(p.x - w.x, p.y - w.z) * Mathf.Rad2Deg; if (tap) TapMailbox();
        }

        /// <summary>Hata ayıklama/test: kamera modunu değiştir, ada üzerinde bir noktaya yürü.</summary>
        public void DebugToggle() => ToggleMode();
        public void DebugWalk(float x, float z) => GoTo(x, z, null);
        /// <summary>Test görüntüsü: peti (x, z) noktasına koy, kamerayı <paramref name="yaw"/> yönüne çevir.</summary>
        public void DebugTeleport(float x, float z, float yaw)
        {
            if (_world.Walker == null) return;
            _world.Walker.Teleport(x, z, yaw);
            _camYaw = yaw;
        }
        public string DebugPetScreen()
        {
            if (_world.Walker == null) return "yok";
            var sp = App.Stage.Camera.WorldToScreenPoint(_world.Walker.transform.position + Vector3.up * 0.7f);
            return $"{sp.x:0} {sp.y:0} {Screen.width} {Screen.height}";
        }

        /// <summary>Ekrandan çıkarken (pencere açıldı, bölgeye girildi) petin yerini hatırla.</summary>
        private static readonly int HazeId = Shader.PropertyToID("_PofiHaze"), HazeRangeId = Shader.PropertyToID("_PofiHazeRange");
        private float _haze;

        /// <summary>Uzak hava: yürürken açık, kuşbakışı haritada kapalı (harita soluk görünmesin).</summary>
        private void UpdateHaze(float k)
        {
            _haze = Mathf.MoveTowards(_haze, k, Time.deltaTime / 0.8f);
            var c = new Color(0.62f, 0.80f, 0.95f).linear;
            Shader.SetGlobalVector(HazeId, new Vector4(c.r, c.g, c.b, 0.46f * _haze));
            Shader.SetGlobalVector(HazeRangeId, new Vector4(24f, 1f / 70f, 0f, 0f));
        }

        private void OnDisable()
        {
            // ortak sahnenin ayarları burada geri verilir: OnDestroy yeni ekran kurulduktan SONRA çalışır ve onun ayarını ezer
            Spotlight.Suppress = () => false; if (App != null && App.Stage != null) App.Stage.AllowDrag = true;
            _haze = 0f; Shader.SetGlobalVector(HazeId, Vector4.zero); World.PropCuller.Radius = 95f; QualitySettings.lodBias = 1f;      // haritadan çıkılırsa da
            Toast.Cheered -= OnCheered; HudDestroy();      // yeni ekranın verdiği XP eski haritada uçuş başlatmasın
            if (App != null && _coach != null && _coach.Id == "quest_where" && _questWhereT < 2.5f) App.QuestWherePending = true;      // el görülmeden adadan çıkıldı: dönünce yeniden
            StoryPlayer.Speaker -= OnSpeaker;
            StoryPlayer.Stop();   // sahne yalnız adada oynar
            if (_set != null) Strike(_set);   // film sırasında kapanırsa ışık, gök ve Okti'nin yeri geri gelir
            if (_play != null) _play.Finish(false);
            if (_friendGuest != null) { Audio.Voice.Stop(); PetModels.Release(_friendGuest); _friendGuest = null; }
            Nature.End(App != null ? App.Stage : null);
            if (App == null || _world == null || _world.Walker == null) return;
            var p = _world.Walker.Hop.Air ? _world.Walker.SafeSpot : _world.Walker.Position;      // havada kapanırsa son sağlam yer
            App.MapSpot = new Core.MapSpot(p.x, p.y, _world.Walker.Heading, _camYaw);
            _world.Walker.Stop();      // yoldaki varış işi (kapı, posta) açılan sayfanın üstüne başka sayfa açmasın: dünya kare sonunda yok olur
        }

        private void OnDestroy()
        {
            HudDestroy();
            if (_pickMat != null) Destroy(_pickMat);
            if (_world != null) Destroy(_world.gameObject);
        }
    }

    /// <summary>Hafif büyüyüp küçülen dikkat çekici (ör. "Yeni!" etiketi).</summary>
    public sealed class Pulse : MonoBehaviour
    {
        private void Update()
        {
            var s = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f;
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
