using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Data;
using Pofi.Logic.Island;
using Pofi.Logic.Pet;
using Pofi.Logic.Core;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Adanın sahne üstü arayüzü (14 Ekim 2026 kararı): sol üst pet rozeti + 4 gösterge halkası, sağ üst coin / kuşbakışı /
    /// görev kısayolu, sol kenar Besle–Yıka (her yerde; yiyecek yoksa dükkâna koşar), sol alt yüzen joystick,
    /// sağ alt bağlamsal eylem tuşu (Zıpla / Gir / Oyna / Topla). Panel ve alt menü yok.
    /// </summary>
    public sealed partial class MapScreen
    {
        private static readonly StatKind[] HudKinds = { StatKind.Fullness, StatKind.Cleanliness, StatKind.Happiness, StatKind.Home };
        private static readonly string[] HudIcons = { "food_apple", "clean_soap", "ui_heart", "ui_broom" };

        private readonly Image[] _gauges = new Image[4];
        private Text _coinText, _stoneText, _actionText;
        private RectTransform _action, _stickBase, _stickKnob, _tray, _leftBar;
        private System.Action _actionDo;
        private Image _actionIcon;
        private string _actionKey;
        private float _hudTick, _statTick;
        private readonly Dictionary<int, Transform> _sparkleObjs = new Dictionary<int, Transform>();
        private Coach _coach;
        private float _islandTime;
        private RectTransform _levelBadge, _tasksBtn, _mapBtn;
        private Image _mapIcon;
        private Text _questCount;
        private RectTransform _feedBtn, _washBtn;
        private int _lastCoins = -1, _lastStones = -1;
        private float _questT;
        private RectTransform _trophy;

        private const float G = GoldKit.K;   // Altın Atölye taslağı (1280×720) → tuval birimi
        private Text _nextTip;
        private RectTransform _detail, _xpBar, _curRow;
        private CanvasGroup _detailG, _nextG;
        private float _nextShow = 1f;
        private readonly List<CanvasGroup> _hudLabels = new List<CanvasGroup>();
        private readonly List<RectTransform> _hudShrink = new List<RectTransform>();
        private RectTransform _homeBadge;
        private float _homeBump = 2f;
        private Text _homeNum;

        /// <summary>Bugün yapılmayı bekleyen ev görevi (ebeveynin verdiği, "Yaptım" denmemiş).</summary>
        private int HomeTasksOpen()
        {
            var local = App.LocalNow; var today = DemoParent.Day(local);
            return App.State.Tasks.ForDisplay(local).Count(t => t.Date == today && t.Status == Logic.Tasks.ChildTaskStatus.Assigned && !t.IsMissed(local));
        }

        /// <summary>
        /// Taş / inci sayaçlarının yeri (tasarım turu 24 Ekim 2026; Moyo Oyun 2, 30 Kasım 2026): sol üst profil ayrıntısıyla sağ üst
        /// Görev düğmesi arasında, HER ekranda üst kenarda. İkisi yan yana sığıyorsa yan yana (telefon), sığmıyorsa alt alta (iPad;
        /// eskiden profil satırının altına, ekranın ortasına doğru iniyordu). Kural <see cref="HudLayout.Currency"/>. Tuval
        /// genişliği kurulumdan sonra değişirse (ilk karede henüz ölçülmemiş olabilir) yeniden yerleşir.
        /// </summary>
        private void PlaceCurrencies()
        {
            if (_curRow == null || _stoneText == null || _coinText == null) return;
            var w = Width;
            _curW = w;
            var left = (20f + 116f + 12f + 340f) * G + 16f;          // profil ayrıntısının sağ kenarı (GoldProfile)
            var right = w - (22f + 100f + 22f + 84f) * G - 16f;      // Görev düğmesinin sol kenarı
            var p = HudLayout.Currency(w, left, right, 340f * G, (150f + 22f) * G);
            var stone = (RectTransform)_stoneText.transform.parent;
            var coin = (RectTransform)_coinText.transform.parent;
            if (p.Mode == HudLayout.CurrencyMode.Stack)
            {
                // simge hapın solundan 8 birim taşar: sütun o kadar sağa
                _curRow.anchoredPosition = new Vector2(p.X + 8f * G, -(10f + 24f) * G);
                stone.anchoredPosition = Vector2.zero;
                coin.anchoredPosition = new Vector2(0f, -(48f + 8f) * G);
                return;
            }
            stone.anchoredPosition = new Vector2(-91f * G, 0f);
            coin.anchoredPosition = new Vector2(91f * G, 0f);
            _curRow.anchoredPosition = p.Mode == HudLayout.CurrencyMode.Row
                ? new Vector2(p.X, -(24f + 24f) * G)
                : new Vector2(0f, -(12f + 116f + 18f + 24f) * G);   // profil halkasının altı (çok dar pencere)
        }
        private float _curW = -1f;

        private void BuildHud()
        {
            var hud = Ui.Fill(Root, "Hud");
            _hudGroup = hud.gameObject.AddComponent<CanvasGroup>();   // sinematik anlarda (H1) arayüz çekilir
            _hudLabels.Clear(); _hudShrink.Clear();
            // Altın Atölye + çerçevesiz 3B simgeler + yürürken gizlen (E + G, kullanıcı onayı 22 Ekim; işleniş 1 "kalın simge", 24 Ekim 2026).
            // Sol üst: yüz madalyonu, çevresinde 4 ihtiyaç yayı, köşede yıldız seviye; yanında kırmızı kurdele ad + kupa, altın XP çubuğu,
            // ihtiyaç değerleri. Madalyona dokununca menü (Defter, Ayarlar, Müzik, Sesli okuma).
            BuildProfile(hud);

            // üst orta: Güneş Taşı ve coin (altın kenarlı mavi hap, soldan taşan 3B simge; coin'de parıltı)
            _curRow = Ui.Rect(hud, "Currencies", new Vector2(0.5f, 1f), new Vector2(340f * G, 48f * G));
            _stoneText = CurrencyPill(_curRow, "ui_sunstone", -91f * G);   // Güneş Taşı (harcanabilir: Moyo ile aynı sayı; Logic SunStoneBook.Counter)
            _coinText = CurrencyPill(_curRow, "ui_coin", 91f * G);
            PlaceCurrencies();
            GoldKit.Sparkle(_coinText.transform.parent, new Vector2(0f, 1f), new Vector2(-10f * G, -2f * G), 16f * G, 0f);
            GoldKit.Sparkle(_coinText.transform.parent, new Vector2(0f, 0f), new Vector2(38f * G, 6f * G), 11f * G, 0.8f);
            RewardFlight.Register("coin", (RectTransform)_coinText.transform.parent);    // O1: kazanılan coin buraya uçar
            RewardFlight.Register("sunstone", (RectTransform)_stoneText.transform.parent);
            LongPressInfo.Add(_stoneText.transform.parent.gameObject, T("info.stones"));   // E4
            LongPressInfo.Add(_coinText.transform.parent.gameObject, T("info.coins"));
            // 1 Aralık listesi, Moyo Oyun 6: Güneş Taşı sayacına dokununca Gerçek ödüller (uzun basış yine bilgi verir)
            var stonePill = _stoneText.transform.parent.gameObject;
            var stoneBtn = stonePill.AddComponent<Button>(); stoneBtn.transition = Selectable.Transition.None;
            stoneBtn.targetGraphic = stonePill.GetComponent<Graphic>();
            stoneBtn.onClick.AddListener(StoneTapped);
            stonePill.AddComponent<PressBounce>();

            // sağ üst: Harita (kuşbakışı / yürü) ve solunda Görev; çerçeve yok, simgenin kendisi düğme (kullanıcı, 24 Ekim 2026)
            // G (23 Ekim 2026): Ayarlar ve müzik avatar menüsünde; Ev Görevleri adadaki panodan ve Görev penceresinin sekmesinden açılır.
            MusicButton.SetVisible(false);
            var map = Shrinkable(hud, new Vector2(1f, 1f), new Vector2(-(22f + 50f) * G, -(8f + 50f) * G), 100f * G);
            var (mapBtn, mapIcon, mapLab) = GoldKit.Icon3D(map, "ui_map", 100f * G, new Vector2(0.5f, 0.5f), Vector2.zero, Theme.Hex("#7A4A12"), ToggleMode, T("map.overview"), GoldKit.Tone.Red, 0.9f);
            _modeText = mapLab;
            _mapIcon = mapIcon;
            _mapBtn = (RectTransform)mapBtn.transform;
            Label(mapLab);
            LongPressInfo.Add(mapBtn.gameObject, T("info.map"));
            // 1 Aralık listesi, Moyo Oyun 5: Harita'nın altında postacı Mavi — yalnız okunmamış mektup ya da açılmamış hediye varken;
            // dokununca Posta. Kırmızı sayı okunmamış sayısı.
            _mailWrap = Shrinkable(hud, new Vector2(1f, 1f), new Vector2(-(22f + 50f) * G, -(8f + 100f + 40f + 46f) * G), 92f * G);
            var (mailBtn, _, mailLab) = GoldKit.Icon3D(_mailWrap, "ui_mail", 92f * G, new Vector2(0.5f, 0.5f), Vector2.zero, Theme.Hex("#1F5FB8"), OpenMail, T("menu.mail"), GoldKit.Tone.Blue, 0.6f);
            Label(mailLab);
            _mailCount = GoldKit.Gem(mailBtn.transform);
            LongPressInfo.Add(mailBtn.gameObject, T("info.mail"));
            _mailWrap.gameObject.SetActive(false);
            var tasksW = Shrinkable(hud, new Vector2(1f, 1f), new Vector2(-(22f + 100f + 22f + 42f) * G, -(8f + 46f) * G), 84f * G);
            var (tasks, _, tasksLab) = GoldKit.Icon3D(tasksW, "ui_star", 84f * G, new Vector2(0.5f, 0.5f), Vector2.zero, Theme.Hex("#C26A08"), GoTasks, T("hud.tasks"), GoldKit.Tone.Blue, 0.3f);
            _tasksBtn = (RectTransform)tasks.transform;
            Label(tasksLab);
            _questCount = GoldKit.Gem(tasks.transform);   // bugün açık oyun içi görev sayısı
            // ailenden macera varken kırmızı sayı yerine pano rozeti + macera sayısı (Ev Görevleri C+D, 24 Ekim 2026).
            // Moyo Oyun 4 (kullanıcı 30 Kasım 2026: "daha göze gelir bir renk"): altın yıldızın üstünde altın rozet seçilmiyordu →
            // beyaz kenarlı mercan kırmızısı, biraz daha iri, beyaz sayı; bekleyen macera varken birkaç saniyede bir zıplar.
            var hb = 0.92f * G;
            _homeBadge = Ui.Rect(tasks.transform, "HomeBadge", new Vector2(1f, 1f), new Vector2(80f * hb, 42f * hb), new Vector2(-20f * G, -13f * G));      // ekranın üst kenarında kesilmesin, haritaya binmesin
            GoldKit.RimCapsule(_homeBadge, Theme.Hex("#E2463C"), Theme.Hex("#A51D1C"), 3f * hb);      // kırmızı cam, pirinç kenar (25 Aralık 2026)
            Ui.IconImage(_homeBadge, "ui_board", new Vector2(0f, 0.5f), 32f * hb, new Vector2(20f * hb, 0f));
            _homeNum = Ui.Label(_homeBadge, "", Mathf.RoundToInt(23f * hb), Color.white, new Vector2(1f, 0.5f), new Vector2(36f * hb, 42f * hb), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(-22f * hb, 1f));
            SoftShade.On(_homeNum, 0.7f);
            _homeNum.raycastTarget = false;
            _homeBadge.gameObject.SetActive(false);
            LongPressInfo.Add(tasks.gameObject, T("info.tasks"));
            var next = App.Map.NextToUnlock(App.Level, App.State.VisitedRegions, App.Data.SunBook, App.State.SunStones);
            if (next != null)
            {
                // krem kurdele (taslak .e-tip): sıradaki yer; yürürken aşağı kayıp söner
                _nextTip = GoldKit.PaperTag(hud, T("map.next", next.Region.Name, next.UnlockLevel), 44f * G, Mathf.RoundToInt(20f * G), new Vector2(0.5f, 0f), new Vector2(0f, 46f));
                _nextG = _nextTip.transform.parent.gameObject.AddComponent<CanvasGroup>(); _nextG.blocksRaycasts = false;
            }

            // Besle/Yıka düğmeleri yok (G1 + G2, 23 Ekim 2026): bakım Okti'ye dokununca açılan baloncuklardan ve ihtiyaç baloncuğundan.
            // Tepsi bu katmanda açılır.
            _leftBar = Ui.Rect(hud, "Care", Vector2.zero, new Vector2(420f, 260f), new Vector2(196f, 172f));

            // sağ alt: bağlamsal eylem (çerçevesiz 3B simge + yeşil kurdele)
            // simgesi o anki eyleme göre değişir (balta, el, kazma, çekiç, zıpla, kapı, oyna); altında kısa yazı
            var (act, actIcon, actLab) = GoldKit.Icon3D(hud, "act_jump", 132f * G, new Vector2(1f, 0f), new Vector2(-(44f + 66f) * G, (44f + 66f) * G),
                Theme.Hex("#4E2E14"), () => _actionDo?.Invoke(), T("hud.jump"), GoldKit.Tone.Green, 0.2f, "act_base");
            _action = (RectTransform)act.transform;
            _actionText = actLab;
            _actionIcon = actIcon;
            // Moyo Oyun 4 A: "Taşı koy"da adaya koyabileceğin taş sayısı (üst sayaçtan ayrı: o, ödüllere harcanabilir taşı gösterir)
            _placeCount = GoldKit.Gem(act.transform, 44f * G);
            _placeCount.transform.parent.gameObject.SetActive(false);
            BuildBag(hud);    // Ç: sağdaki malzeme paneli yerine sol kenarda çanta
            BuildHutChip(hud);
            BuildNeed(hud);   // İ1 + İ4

            // sol alt: joystick (GB20-16, kullanıcı 2 Kasım 2026; benchmark Brawl Stars/CoD Mobile karma joystick): dinlenirken köşede
            // yarı saydam görünür (çocuk nereden yürüneceğini bilir); ekranın herhangi bir yerinde sürükleyince parmağın altına gelir
            _stickBase = Ui.Rect(hud, "Stick", Vector2.zero, new Vector2(250f, 250f));
            var sb = _stickBase.gameObject.AddComponent<Image>(); sb.raycastTarget = false; var rope = Skin.Plain("gk_stick") ?? Skin.Plain("round");      // halat ve pirinç halka, içinde kum (25 Aralık 2026)
            if (rope != null) { sb.sprite = rope; sb.preserveAspect = true; sb.color = new Color(1f, 1f, 1f, 0.82f); } else { sb.sprite = Ui.Rounded; sb.type = Image.Type.Sliced; sb.pixelsPerUnitMultiplier = 0.48f; sb.color = new Color(1f, 1f, 1f, 0.25f); }
            _stickKnob = Ui.Rect(_stickBase, "Knob", new Vector2(0.5f, 0.5f), new Vector2(120f, 120f));
            var kb = _stickKnob.gameObject.AddComponent<Image>(); kb.raycastTarget = false; var knob = Skin.Plain("gk_pebble") ?? Skin.Plain("act_base"); if (knob != null) { kb.sprite = knob; kb.preserveAspect = true; } else { kb.sprite = Ui.Rounded; kb.type = Image.Type.Sliced; kb.color = new Color(1f, 1f, 1f, 0.9f); }
            _stickKnob.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0f, -6f);
            _stickGroup = _stickBase.gameObject.AddComponent<CanvasGroup>();
            _stickGroup.alpha = StickRestAlpha; _stickGroup.blocksRaycasts = false; _stickGroup.interactable = false;
            _stickBase.anchoredPosition = StickRest;

            App.XpGained += OnXp;
            App.Synced += OnSyncedFx;
            App.BadgeEarned += OnBadge;
            RefreshHud();
            CollectSmartHide(hud);
        }

        // ------------------------------------------------------------------ Altın Atölye parçaları

        /// <summary>Sol üst profil (UI/GoldProfile; Evim de aynısını kullanır).</summary>
        private void BuildProfile(RectTransform hud)
        {
            _prof = GoldProfile.Build(hud, App.State.PetId, HudIcons, ToggleAvatarMenu);
            _levelBadge = _prof.Ring;
            for (var i = 0; i < 4; i++) { _gauges[i] = _prof.Arcs[i]; _gaugeGlow[i] = _prof.Glows[i]; }
            _detail = _prof.Detail; _detailG = _prof.DetailGroup; _xpBar = _prof.XpBar;
            _trophy = _prof.Trophy;
            RewardFlight.Register("xp", _xpBar);   // XP küreleri buraya uçar (kullanıcı, 24 Ekim 2026)
        }

        private GoldProfile _prof;

        private static Text CurrencyPill(RectTransform row, string icon, float x) => GoldKit.CurrencyPill(row, icon, new Vector2(0.5f, 0.5f), new Vector2(x, 0f));

        /// <summary>Yürürken küçülecek düğmenin taşıyıcısı (düğmenin kendi ölçeğini basma tepkisi yönetir).</summary>
        private RectTransform Shrinkable(RectTransform hud, Vector2 anchor, Vector2 offset, float size)
        {
            var w = Ui.Rect(hud, "Wrap", anchor, new Vector2(size, size), offset);
            _hudShrink.Add(w);
            return w;
        }

        // Kulübe çipi (taslak .x-chip): kulübe yapılana kadar sağ üstte küçük krem hap; yay dolar, "Kulübe 3/13". Dokununca Okti
        // şantiyeye yürür. Şantiyenin yanındaki gereksinim kartı (E3) açıkken gizlenir.
        private RectTransform _hutChip;
        private Image _hutRing;
        private Text _hutText;

        private void BuildHutChip(RectTransform hud)
        {
            if (_site == null || App.State.Gather.HutBuilt) return;
            _hutChip = Ui.Rect(hud, "HutChip", new Vector2(1f, 1f), new Vector2(200f * G, 48f * G));
            _hutChip.pivot = new Vector2(1f, 1f); _hutChip.anchoredPosition = new Vector2(-22f * G, -146f * G);
            GoldKit.RimCapsule(_hutChip, Theme.Hex("#FFF7E0"), Theme.Hex("#F4DEA8"), 3f * G);
            var ring = Ui.Rect(_hutChip, "Ring", new Vector2(0f, 0.5f), new Vector2(28f * G, 28f * G), new Vector2((8f + 14f) * G, 0f));
            var track = ring.gameObject.AddComponent<Image>(); track.sprite = GoldKit.Annulus; track.color = Theme.Hex("#E3CB92"); track.raycastTarget = false;
            var fr = Ui.Fill(ring, "Fill");
            _hutRing = fr.gameObject.AddComponent<Image>(); _hutRing.sprite = GoldKit.Annulus; _hutRing.color = Theme.Hex("#F2A81C"); _hutRing.raycastTarget = false;
            _hutRing.type = Image.Type.Filled; _hutRing.fillMethod = Image.FillMethod.Radial360; _hutRing.fillOrigin = (int)Image.Origin360.Top;
            Ui.IconImage(_hutChip, "tool_hammer", new Vector2(0f, 0.5f), 32f * G, new Vector2((8f + 28f + 8f + 16f) * G, 0f));
            _hutText = Ui.Label(_hutChip, "", Mathf.RoundToInt(18f * G), Theme.Hex("#6B3F0E"), new Vector2(1f, 0.5f), new Vector2(110f * G, 44f * G), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(-(16f + 55f) * G, 0f));
            _hutText.raycastTarget = false;
            var hit = _hutChip.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
            var b = _hutChip.gameObject.AddComponent<Button>(); b.targetGraphic = hit; b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Audio.Sfx.Play(Audio.SfxKind.Tap); if (_world.Walker != null) _world.Walker.WalkTo(_sitePos.x, _sitePos.z); });
            _hutChip.gameObject.AddComponent<PressBounce>();
            LongPressInfo.Add(_hutChip.gameObject, T("gather.hut_short"));
            RefreshTracker();
        }

        /// <summary>Düğme kurdelesi yürürken söner.</summary>
        private void Label(Text t)
        {
            if (t == null) return;
            var g = t.transform.parent.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false;
            _hudLabels.Add(g);
        }

        // ------------------------------------------------------------------ G akıllı gizlenme (onaylı, 22–23 Ekim 2026)
        // Yürürken (taslak "Yürürken"): ad/XP ayrıntısı, kurdeleler ve sıradaki yer söner; Görev, Harita, Çanta küçülür, paralar biraz küçülür.
        // Madalyon, yaylar, eylem tuşu ve joystick hep kalır. Durunca geri gelir.
        private float _hideT, _moveFor, _stillFor;
        private Vector2 _lastPetPos;

        private void CollectSmartHide(RectTransform hud) { }

        private void UpdateSmartHide(float dt)
        {
            if (_world.Walker == null) return;
            var p = _world.Walker.Position;
            var speed = (p - _lastPetPos).magnitude / Mathf.Max(0.0001f, dt);
            _lastPetPos = p;
            var moving = !_overview && !_cine && speed > 0.6f;
            if (moving) { _moveFor += dt; _stillFor = 0f; } else { _stillFor += dt; _moveFor = 0f; }
            var hide = _moveFor > 0.35f || (_hideT > 0f && _stillFor < 0.6f);   // kısa duraklamada geri zıplamasın
            _hideT = Mathf.MoveTowards(_hideT, hide ? 1f : 0f, dt / (hide ? 0.3f : 0.4f));
            var e = _hideT * _hideT * (3f - 2f * _hideT);
            if (_detailG != null) { _detailG.alpha = 1f - e; _detail.localScale = new Vector3(1f - 0.1f * e, 1f - 0.1f * e, 1f); }
            foreach (var g in _hudLabels) if (g != null) g.alpha = 1f - e;
            foreach (var w in _hudShrink) if (w != null) { var k = 1f - 0.22f * e; w.localScale = new Vector3(k, k, 1f); }
            if (_curRow != null) { var k = 1f - 0.14f * e; _curRow.localScale = new Vector3(k, k, 1f); }
            if (_nextG != null)
            {
                // "Sıradaki: …" kurdelesi alt şeritte; rehber paneli, seviye kutlaması ya da hikâye varken görünmez (akış haritası yorumu,
                // 25 Ekim 2026: kulübeden sonra seviye + Harika + Ev Görevleri bilgisi üst üste biniyordu — önce biri, sonra diğeri)
                var busy = _coach != null || LevelUpCelebration.Showing || StoryPlayer.Playing || _cine || Guide.Active(App.State, App.Level);
                _nextShow = Mathf.MoveTowards(_nextShow, busy ? 0f : 1f, Time.deltaTime * 4f);
                _nextG.alpha = (1f - e) * _nextShow;
                ((RectTransform)_nextG.transform).anchoredPosition = new Vector2(0f, 46f - 18f * G * e);
            }
        }

        private void HudDestroy()
        {
            if (App != null) { App.XpGained -= OnXp; App.Synced -= OnSyncedFx; App.BadgeEarned -= OnBadge; }
        }

        /// <summary>Rozet kazanınca (M4): pet sevinir, kupa yaylanır ve sayısı artar; rozetin XP'si ayrıca yıldız olarak akar.</summary>
        private void OnBadge(int n)
        {
            if (this == null) return;
            RefreshHud();
            if (_trophy != null) Bump.Play(_trophy, 0.4f);
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            if (_world != null && _world.Walker != null && !_overview) _world.Walker.Cheer();
        }

        /// <summary>Bir sonraki XP kazanımının dünyada doğduğu yer (parıltı, kulübe…); yoksa parçalar petin üstünde doğar.</summary>
        private Vector3? _xpFrom;

        private float PetHeight => _world != null && _world.Walker != null ? PetModels.RealHeight * _world.Walker.transform.lossyScale.y : 1f;

        /// <summary>3B kazanım efekti (S4): parçalar pete akar; bitince gösterge yaylanır.</summary>
        private void GainFx3D(GainFx.Kind kind, int amount, Vector3? from)
        {
            var w = _world != null ? _world.Walker : null;
            if (w == null || _overview || amount <= 0) return;
            System.Action done = () =>
            {
                if (this == null) return;
                if (kind == GainFx.Kind.Xp && _levelBadge != null) Bump.Play(_levelBadge, 0.25f);
                if (kind == GainFx.Kind.Stone && _stoneText != null) Bump.Play(_stoneText.transform.parent, 0.3f);
            };
            if (from.HasValue) GainFx.Play(kind, amount, from.Value, w.transform, PetHeight, done);
            else GainFx.AroundPet(kind, amount, w.transform, PetHeight, done);
        }

        /// <summary>Günlük sandık (S2): adada petin önünde 3B sandık açılır, ödül pete akar.</summary>
        protected override void PlayChest(Sprite prize, System.Action done)
        {
            var w = _world != null ? _world.Walker : null;
            ChestMoment.Play(App, prize, null, () =>
            {
                if (this == null) return;
                if (w != null) w.Cheer();
                done?.Invoke();
            });
        }

        /// <summary>Senkronda gelen Güneş Taşı (ebeveyn onayı): altın kristaller gökten pete iner.</summary>
        private void OnSyncedFx(Logic.State.SyncReport r)
        {
            if (this == null || r == null) return;
            if (r.RealTaskRewards.Count > 0) TriggerStory();   // Yarım İşler: onaylanan macera bir adalının işini ilerletir
            if (r.SunStonesEarned > 0) GainFx3D(GainFx.Kind.Stone, r.SunStonesEarned, null);
        }

        /// <summary>XP kazanınca rozetin yanında "+N ★" süzülür; ilk seferde XP ipucu.</summary>
        private void OnXp(int n)
        {
            if (this == null || _levelBadge == null) return;
            var f = Ui.Rect(_levelBadge.parent, "XpGain", new Vector2(0f, 1f), new Vector2(240f, 90f), new Vector2((148f + 250f + 70f) * G, -(12f + 58f) * G));
            Ui.IconImage(f, "ui_star", new Vector2(0f, 0.5f), 80f, new Vector2(40f, 0f));
            Candy.Caption(f, T("xp.star", n), 56, new Vector2(0.5f, 0.5f), new Vector2(160f, 90f), new Vector2(40f, 0f));
            f.gameObject.AddComponent<FloatUp>();
            // XP küreleri (kullanıcı, 24 Ekim 2026; Hay Day / Township tarzı): kazanıldığı yerden saçılıp XP çubuğuna uçar,
            // çubuk geldikçe dolar. Kaynak yoksa Okti'nin üstünden çıkar.
            var from = _xpFrom; _xpFrom = null;
            Vector2 sp;
            var w = _world != null ? _world.Walker : null;
            if (from.HasValue) sp = App.Stage.Camera.WorldToScreenPoint(from.Value);
            else if (w != null && !_overview) sp = App.Stage.Camera.WorldToScreenPoint(w.transform.position + Vector3.up * PetHeight * 0.9f);
            else sp = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            RewardFlight.Fly(App.Overlay.transform, "xp", "ui_star", n, sp);
            RefreshHud();
            if (Onboarding.Pending(App.State, Onboarding.Xp))
            {
                TipDone(null);
                Tip(Onboarding.Xp, TipGesture.Tap, () => UiScreen(_levelBadge));
                if (_coach != null && _coach.Id == Onboarding.Xp) _xpTipT = 6f;      // ilk gün gösterilmeyen ipucu görülmüş sayılmaz
            }
        }

        private float _xpTipT;

        private void RefreshHud()
        {
            var st = App.State;
            for (var i = 0; i < 4; i++)
            {
                _prof.SetNeed(i, st.Stats[HudKinds[i]]);   // besleyince/yıkayınca yay zıplar
            }
            // uçuştaki ödül sayaçtan düşülür: parçalar geldikçe sayı tek tek artar (O1)
            var coins = Mathf.Max(0, st.Wallet.Available - RewardFlight.Pending("coin")); var stones = Mathf.Max(0, Logic.Island.SunStoneBook.Counter(st.SunStones, st.Rewards?.KnownSpendable) - RewardFlight.Pending("sunstone"));   // Moyo Oyun 4 A: Moyo ve Gerçek ödüllerle aynı sayı
            if (_lastCoins >= 0 && coins != _lastCoins) Bump.Play(_coinText.transform.parent);
            if (_lastStones >= 0 && stones != _lastStones) Bump.Play(_stoneText.transform.parent, 0.3f);
            _lastCoins = coins; _lastStones = stones;
            _prof.SetName(st.PetName, Logic.Meta.Badges.Count(App.Data.Badges, st.Badges));
            _coinText.text = coins.ToString();
            if (!Mathf.Approximately(Width, _curW)) PlaceCurrencies();   // Moyo Oyun 2: tuval genişliği sonradan ölçüldüyse / değiştiyse
            _stoneText.text = stones.ToString();
            // XP: uçuştaki küreler henüz sayılmaz (geldikçe çubuk dolar)
            _prof.SetXp(App.Levels, Mathf.Max(0, st.Xp.TotalXp - RewardFlight.Pending("xp")), App.Level, T("hud.xp_max"), st.Xp.TotalXp);
            RefreshBag();
            var unread = App.MailUnread + App.PendingGifts.Count;   // Moyo Oyun 5: martı yalnız okunmamış varken
            if (_mailbox != null) _mailbox.Unread = unread > 0;      // eşitlemede gelen mektup: kutunun bayrağı ve zarfı hemen
            if (_mailWrap != null)
            {
                var show = unread > 0 && !_overview;
                if (_hutChip != null) _hutChip.anchoredPosition = new Vector2(show ? -136f * G : -22f * G, -146f * G);      // postacının üstüne binmesin: yana çekilir
                if (_mailWrap.gameObject.activeSelf != show) { _mailWrap.gameObject.SetActive(show); if (show) Bump.Play(_mailWrap, 0.3f); }
                if (show) SetCount(_mailCount, unread);
            }
            if (Time.unscaledTime >= _questT)   // saniyede bir (gösterge yarım saniyede bir yenilenir: kare süresi düşülünce rozet 30 sn'de bir güncelleniyordu)
            {
                _questT = Time.unscaledTime + 0.9f;
                var home = HomeTasksOpen();
                _homeBadge.gameObject.SetActive(home > 0);
                _homeNum.text = home.ToString();
                if (home > 0) _questCount.transform.parent.gameObject.SetActive(false);
                else SetCount(_questCount, OpenQuests());
                _boardCount = home;
                if (home > 0 && (_homeBump -= 1f) <= 0f) { Bump.Play(_homeBadge, 0.3f); _homeBump = 5f; }   // Moyo Oyun 4: rozet kendini belli eder
                // K1 A: ödülü alınmayı bekleyen görev varken Görev düğmesi ara ara zıplar
                if (Logic.Meta.DailyQuests.Ready(st.DailyQuests, App.Data, st.Counters).Count > 0 && (_readyBump -= 1f) <= 0f) { Bump.Play(_tasksBtn, 0.25f); _readyBump = 4f; }
            }
        }

        private float _readyBump;
        private RectTransform _mailWrap;
        private Text _mailCount;

        /// <summary>Haritanın altındaki postacı Mavi (Moyo Oyun 5): Posta.</summary>
        private void OpenMail()
        {
            Audio.Sfx.Play(Audio.SfxKind.Tap);
            App.Open(AppPage.Mail);
        }

        /// <summary>
        /// Güneş Taşı sayacı (Moyo Oyun 6): Gerçek ödüller açıksa dükkân o sekmeyle açılır; değilse hangi seviyede açılacağı söylenir.
        /// Ödül sekmesinin kendi kapıları (aile üyeliği, deneme) değişmedi: sekme her zamanki gibi karar verir.
        /// </summary>
        private void StoneTapped()
        {
            Audio.Sfx.Play(Audio.SfxKind.Tap);
            if (!App.Levels.IsUnlocked(FeatureTours.RewardsUnlock, App.Level))
            {
                _toast.Say(T("rewards.locked", TurkishSuffix.Locative(App.Levels.UnlockLevel(FeatureTours.RewardsUnlock))));
                return;
            }
            ShopScreen.ShowRewards();
            App.Open(AppPage.Shop);
        }

        private static void SetCount(Text t, int n)
        {
            t.text = n.ToString();
            t.transform.parent.gameObject.SetActive(n > 0);
        }

        private int Count(string category) =>
            App.State.Inventory.Counts.Where(kv => App.Data.Item(kv.Key)?.Category == category).Sum(kv => kv.Value);

        private void UpdateHud()
        {
            _statTick += Time.deltaTime;
            if (_statTick >= 1f) { _statTick = 0f; App.State.Stats.Tick(App.UtcNow, App.Decay); }
            _hudTick += Time.deltaTime;
            if (_hudTick >= 0.5f) { _hudTick = 0f; RefreshHud(); }

            var walking = !_overview && _world.Walker != null;
            UpdateSmartHide(Time.deltaTime);
            UpdateStick(Time.deltaTime);
            UpdateQuestWhere(Time.deltaTime);
            RefreshTour(Time.deltaTime);
            UpdatePathGuide(Time.deltaTime);
            UpdateNeed(Time.deltaTime);
            UpdateHomeBtn(Time.deltaTime);
            _action.gameObject.SetActive(walking);
            if (!walking) { CloseTray(); return; }
            UpdateAction();
            _islandTime += Time.deltaTime;
            UpdateTips();
        }

        // ------------------------------------------------------------------ tanıtım ipuçları (docs/ONBOARDING.md)

        private string PetGen => Logic.Core.TurkishSuffix.Genitive(App.State.PetName);
        private string PetDat => Logic.Core.TurkishSuffix.Dative(App.State.PetName);

        // Tanıtım sırası (kullanıcı isteği, 15 Ekim 2026): hepsi arka arkaya değil, biri tamamlanınca kısa ara, sonra sıradaki;
        // panelde "adım/toplam" görünür. Bağlamsal olanlar (kapı, oyun yeri, parıltı) uygun anda araya girer.
        private static readonly string[] TipSeq =
            { Onboarding.Walk, Onboarding.Look, Onboarding.Jump, Onboarding.Wardrobe, Onboarding.Feed, Onboarding.Tasks, Onboarding.Overview };
        private float _tipGap = 1.5f;

        private static Sprite[] CareProps => new[] { Ui.Icon("food_apple"), Ui.Icon("clean_soap"), Ui.Icon("hoodie_soft") };

        private void Tip(string id, TipGesture g, System.Func<Vector2> from, System.Func<Vector2> to = null, string arg = null, Sprite prop = null, string key = null, Sprite[] props = null)
        {
            if (_coach != null || !Onboarding.Pending(App.State, id)) return;
            if (!FirstDay.AllowsTip(FirstDayNow, id)) return;   // ilk gün: yalnız ilk gün ipuçları (Ö5)
            // tek sayaç (akış haritası yorumu, 25 Ekim 2026: "1/7'den 5/7'ye atlıyor, sonra 1/18"): yürü 1, etrafa bak 2, rehber 3'ten
            var step = id == Onboarding.Walk ? Guide.Label(0) : id == Onboarding.Look ? Guide.Label(1) : null;
            _coach = Coach.Show(Root, id, T(key ?? Onboarding.Get(id).CaptionKey, arg ?? App.State.PetName), g, from, to, props != null ? 6 : 3, step, prop, null, null, props);
            // Karartma (D3 → K5 B → GB21-8): her tanıtım ipucunda hedefin çevresi aydınlık; ilk yürüme ve Okti'ye ilk dokunma sabit (K5 B),
            // diğerleri çocuk dokunurken/yürürken kalkar, hedef ekran dışındaysa görünmez
            var pet = id == Onboarding.Wardrobe || id == Onboarding.Feed;
            var sticky = id == Onboarding.Walk || (pet && !App.State.SeenTips.Contains(SpotPetFlag));
            Spotlight.For(_coach, from, id == Onboarding.Walk ? 150f : pet ? 170f : 130f, sticky);
        }

        /// <summary>K5 B: Okti'ye ilk dokunuş karartmalı gösterildi ve yapıldı (bir daha karartma yok).</summary>
        private const string SpotPetFlag = "spot_pet";

        /// <summary>İpucu tamamlandı (id null: yalnız ekrandakini kapat).</summary>
        private void TipDone(string id)
        {
            if (id != null && Onboarding.Pending(App.State, id)) { Onboarding.Done(App.State, id); App.Save(); }
            if (_coach != null && (id == null || _coach.Id == id)) { _coach.Done(); _coach = null; _tipGap = 0f; }
        }

        private FirstDayStep FirstDayNow => FirstDay.Current(App.State, App.LocalNow, App.UtcNow);

        /// <summary>Haritadaki bölgenin ekran noktası (yapının biraz üstü).</summary>
        private Vector2 RegionScreen(string id)
        {
            var r = App.Map.Find(id);
            if (r == null) return PetScreen();
            return TipScreen(_world.World(r.X, r.Z) + Vector3.up * 3f);
        }

        /// <summary>
        /// İpucu elinin gösterdiği adadaki nokta. Hedef kameranın arkasındaysa ekran dışı döner: el görünmez, yerdeki oklar yol gösterir
        /// (26 Aralık 2026: arkadaki kapının ayna görüntüsü ekrana düşüyor, el denizin ortasını gösteriyordu).
        /// </summary>
        private Vector2 TipScreen(Vector3 world)
        {
            var sp = App.Stage.Camera.WorldToScreenPoint(world);
            return sp.z <= 0.05f || HiddenFar(world) ? new Vector2(-9999f, -9999f) : (Vector2)sp;
        }

        /// <summary>Uzak hedef (28 Aralık 2026): el, kayanın ya da evin arkasındaki ateşi gösterip çocuğu yanlış yere yolluyordu. Uzakta yalnız yerdeki oklar konuşur.</summary>
        private bool HiddenFar(Vector3 world)
        {
            if (_overview || _world == null || _world.Walker == null) return false;
            var d = world - _world.Walker.transform.position; d.y = 0f; return d.sqrMagnitude > TipFar * TipFar;
        }
        private const float TipFar = 15f;

        private static Vector2 UiScreen(RectTransform rt) => RectTransformUtility.WorldToScreenPoint(null, rt.position);
        private Vector2 StickScreen() => Ui.ScreenOf(_stickBase);
        private int _tapSpot = -1, _tapSpotAt = -1; private float _tapSpotNext;
        /// <summary>Dokun-yürü ipucunun yeri: arkadaşın çaprazında, görünen ve yürünen boş zemin (<see cref="TapSpot"/>); yoksa ekran dışı.</summary>
        private Vector2 AheadScreen()
        {
            if (_tapSpotAt < 0 || Time.unscaledTime >= _tapSpotNext)
            {
                _tapSpotAt = Time.frameCount; _tapSpotNext = Time.unscaledTime + 0.25f;
                var pet = PetScreenRect(); _tapSpot = TapSpot.Pick(_tapSpot, i => TapFits(i, pet));
            }
            return _tapSpot < 0 ? new Vector2(-9999f, -9999f) : TipScreen(TapWorld(_tapSpot));
        }

        private Vector3 TapWorld(int i)
        {
            var (a, d) = TapSpot.Tries[i];
            var at = _world.Walker.transform.position + Quaternion.Euler(0f, _camYaw + _wallYaw + a, 0f) * Vector3.forward * d;
            var loc = _world.Local(at); return _world.World(loc.x, loc.y);
        }

        private bool TapFits(int i, Rect pet)
        {
            var at = TapWorld(i); var loc = _world.Local(at); var from = _world.Walker.Position;
            if (!_terrain.OnFoot(loc.x, loc.y) || !_terrain.LineWalkable(from.x, from.y, loc.x, loc.y)) return false;
            var sp = TipScreen(at); float w = Screen.width, h = Screen.height;
            if (!TapSpot.Clear(sp.x / w, sp.y / h, pet.xMin / w, pet.xMax / w, pet.yMin / h, pet.yMax / h, 0.07f * h / w, 0.07f)) return false;
            // çocuğun parmağı da orada zemini bulmalı: önünde ağaç, kaya ya da yapı varsa başka yer
            return Physics.Raycast(App.Stage.Camera.ScreenPointToRay(sp), out var hit, 200f) && hit.collider.gameObject.name == "ground" && (hit.point - at).sqrMagnitude < 1.5f * 1.5f;
        }
        private Vector2 PetScreen() => TipScreen(_world.Walker.transform.position + Vector3.up * 1.0f);

        private static readonly HashSet<string> _toursTold = new HashSet<string>();   // oturumda bir kez

        // ---- Sonradan açılan özelliklerin tanıtımı (Logic.App.FeatureTours): 4. seviye Gerçek ödüller ve süsleme (Moyo Oyun 8, 12),
        // 6. seviye köprü ve bahçe (1 Aralık listesi, Moyo Oyun 1, 2), sonra açılan öteki yerler. Yarım saniyede bir hesaplanır.
        private string _tourNow, _tourRegion;
        private float _tourT;
        private const string PlaceTour = "place:";

        private void RefreshTour(float dt)
        {
            if ((_tourT -= dt) > 0f) return;
            _tourT = 0.5f;
            _tourNow = null; _tourRegion = null;
            if (!Hints.On(App.State)) return;   // K6 A: ipuçları kapalıysa el ve oklar yok
            var w = Tours;
            _tourNow = FeatureTours.MapTour(App.State, w);
            if (_tourNow != null) { _tourRegion = FeatureTours.TourRegion(_tourNow, App.State, w); if (_tourRegion == null) _tourNow = null; return; }
            var place = FeatureTours.NewPlace(App.Map.View(App.Level, App.State.VisitedRegions, App.Data.SunBook, App.State.SunStones), App.Level);
            if (place != null && _views.Any(v => v.Region.Id == place && v.Unlocked)) { _tourNow = PlaceTour + place; _tourRegion = place; }
        }

        /// <summary>Adada bekleyen tanıtım (ipuçları açıksa): Logic.App.FeatureTours ya da "place:&lt;bölge&gt;".</summary>
        private string MapTour => _tourNow;

        /// <summary>Tanıtımın gideceği kapı (dükkân, Evim, köprü, bahçe ya da yeni yer).</summary>
        private Vector2? TourDoor(string tour) => tour != null && _tourRegion != null ? DoorOf(_tourRegion) : null;

        /// <summary>Tanıtımın adadaki cümlesi ve el etiketi; aynı tanıtımın her adımı oturumda bir kez söylenir (anahtar).</summary>
        private (string told, string text, string label) TourLine(string tour)
        {
            switch (tour)
            {
                case FeatureTours.Rewards: return (tour, T("rewards.new_map"), null);
                case FeatureTours.Decor: return (tour, T("decor.new_map"), null);
                case FeatureTours.Bridge: return (tour, T("bridge.tour_map"), null);
                case FeatureTours.Garden:
                    var g = FeatureTours.GardenNow(App.State, Tours);
                    var key = g == FeatureTours.GardenStep.BuySeed ? "garden.tour_shop" : g == FeatureTours.GardenStep.Plant ? "garden.tour_go"
                        : g == FeatureTours.GardenStep.Water ? "garden.tour_water_map" : "garden.tour_harvest_map";
                    return (tour + ":" + g, T(key), FeatureTours.GardenLabel(g, false));
                default:
                    var name = App.Map.Find(_tourRegion)?.Name ?? "";
                    return (tour, T("place.tour_map", name), null);
            }
        }

        /// <summary>Okti tanıtımın hedefine vardı: köprüde Tosbi konuşur (rehber biter); öteki tanıtımlar içeri girince biter.</summary>
        private void TourArrived(string tour)
        {
            if (tour != FeatureTours.Bridge) return;
            FeatureTours.Mark(App.State, FeatureTours.BridgeDone);
            App.Save();
            _tourT = 0f;
            if (_tosbi == null) SpawnStoryResidents();
            if (_tosbi != null) _tosbi.React();
            var st = App.State.SunStones; var book = App.Data.SunBook;
            var bridge = book.Find(FeatureTours.BridgeSpot);
            if (bridge == null) return;
            var next = book.Next(st);
            string text;
            var canPlace = false;
            if (next != null && next.Id != bridge.Id) text = T("bridge.tour_first", SpotName(next));
            else if (SunStoneBook.Available(st) > 0) { text = T("bridge.tour_place"); canPlace = true; }
            else text = T("bridge.tour_need", Mathf.Max(1, bridge.Cost - SunStoneBook.PlacedIn(st, bridge.Id)));
            if (_coach != null) { _coach.Done(); _coach = null; }
            _toast.Say(text);
            var door = DoorOf(FeatureTours.BridgeRegion);
            if (!canPlace || !door.HasValue) return;
            // taş var: Okti köprünün başına yürür ("Taşı koy" orada açılır), el eylem düğmesine
            _bridgeHint = text;
            GoTo(door.Value.x, door.Value.y, () => { _bridgeHintT = 3f; });
        }

        private string _bridgeHint;
        private float _bridgeHintT, _staleTipT;

        /// <summary>Köprünün başına varınca (3 sn içinde eylem düğmesi "Taşı koy" olursa) el düğmeyi gösterir.</summary>
        private bool BridgePlaceTip()
        {
            if (_bridgeHintT <= 0f) return false;
            _bridgeHintT -= Time.deltaTime;
            if (_actionKey != "hud.place" || _bridgeHint == null) return false;
            _bridgeHintT = 0f;
            _coach = Coach.Show(Root, "bridge_place", _bridgeHint, TipGesture.Tap, () => UiScreen(_action), null, 4, null, null, _bridgeHint);
            Spotlight.For(_coach, () => UiScreen(_action), 120f);
            return true;
        }

        private void UpdateTips()
        {
            if (_xpTipT > 0f) { _xpTipT -= Time.deltaTime; if (_xpTipT <= 0f) TipDone(Onboarding.Xp); }
            if (Onboarding.OutgrowMoveTips(App.State, App.Level)) App.Save();   // Moyo Oyun 14: 2. seviyeden sonra yürüme ipucu yok
            var going = _questGoT > 0f;   // çocuk bir göreve "Git" dedi: rehberin eli başka yeri göstermez
            var guide = going ? null : Guide.Current(App.State, App.Level);
            var gBasics = !Onboarding.Pending(App.State, Onboarding.Walk) && !Onboarding.Pending(App.State, Onboarding.Look);
            var stage = gBasics && guide != null && !_overview ? GuideStageFor(guide) : null;
            // adım ya da adımın alt aşaması değişti (Okti'ye dokun → elmaya dokun → eylem tuşu …): el hemen yeni hedefe geçer
            if (_coach != null && _coach.Id.StartsWith("guide_") && (stage == null || _coach.Id != "guide_" + stage.Key)) { _coach.Done(); _coach = null; _tipGap = 2.5f; }
            // düğmesi kalkan ipucu da kalkar (26 Aralık 2026): kapıdan uzaklaşınca "Sağ alttaki kapıya bas" yazısı Zıpla düğmesini gösteriyordu.
            // Bitmiş sayılmaz, kapıya yeniden gelince çıkar.
            var needs = _coach == null ? null : _coach.Id == Onboarding.Enter ? "hud.enter" : _coach.Id == Onboarding.Play ? "hud.play" : _coach.Id == "bridge_place" ? "hud.place" : null;
            _staleTipT = needs != null && _actionKey != needs ? _staleTipT + Time.deltaTime : 0f;
            if (_staleTipT > 0.5f) { _coach.Done(); _coach = null; _staleTipT = _tipGap = 0f; }
            if (_coach != null || _tray != null || PopOpen) return;
            if (StoryPlayer.Playing || _cine || LevelUpCelebration.Showing) { _tipGap = 0f; return; }   // hikâye, hediye kartı ya da seviye kutlaması sürerken yeni ipucu açılmaz (üst üste binmesin)
            if (BridgePlaceTip()) return;   // 1 Aralık listesi, Moyo Oyun 1: köprüde el "Taşı koy"a
            _tipGap += Time.deltaTime;
            if (_tipGap < 2.5f) return;                                     // ipuçları arasında kısa nefes
            if (PushBetweenTips()) return;                                  // bildirim sorusu hiç sorulmadıysa ipucundan önce, tek başına
            var st = App.State;
            var basicsDone = !Onboarding.Pending(st, Onboarding.Walk) && !Onboarding.Pending(st, Onboarding.Look);
            if (basicsDone && guide == null)   // rehber varken bağlamsal ipuçları (kapı, oyun yeri, parıltı) araya girmez: el rehberin hedefinde kalır
            {
                if (_actionKey == "hud.enter") { Tip(Onboarding.Enter, TipGesture.Tap, () => UiScreen(_action)); if (_coach != null) return; }
                if (_actionKey == "hud.play") { Tip(Onboarding.Play, TipGesture.Tap, () => UiScreen(_action)); if (_coach != null) return; }
                foreach (var kv in _sparkleObjs)
                {
                    if (!Onboarding.Pending(st, Onboarding.Sparkle)) break;
                    if (kv.Value == null) continue;
                    if (Vector3.Distance(kv.Value.position, _world.Walker.transform.position) < 14f)
                    {
                        var tr = kv.Value;
                        Tip(Onboarding.Sparkle, TipGesture.Tap, () => tr != null ? TipScreen(tr.position) : PetScreen());
                        if (_coach != null) return;
                        break;      // ilk gün bu ipucu gösterilmez: sıradaki ipuçları beklemesin
                    }
                }
            }
            if (going) return;   // yol ve hedefin üstündeki im yeter; tanıtımlar görevden sonra
            // hedef uzakta ve çocuk durdu: ilk kez el Harita'yı gösterir (GB18-8, haritada sarı im)
            if (MapFarTip(basicsDone)) return;
            // rehberli zincir: sıradaki adım, işaret eli hedefini gösterir; ilk gün pano/taş ipuçlarının yerine geçer
            if (basicsDone && guide != null && !_overview) { if (stage != null) GuideTip(stage); return; }
            // Sonradan açılan özelliklerin tanıtımı (GB17-13; Moyo Oyun 8 ve 12, 30 Kasım 2026; 1 Aralık listesi 1 ve 2): Gerçek ödüller
            // (dükkân), ev süsleme (Evim), köprü (Tosbi), bahçe (dükkân → bahçe), sonra açılan yerler. Her adımda oturumda bir kez el yeri
            // gösterir; yerdeki oklar (UpdatePathGuide → TourDoor) oraya yürünebilir yoldan gider.
            var tour = basicsDone && guide == null && !_overview ? MapTour : null;
            if (tour != null)
            {
                var (told, text, label) = TourLine(tour);
                if (!_toursTold.Contains(told))
                {
                    _toursTold.Add(told);
                    var region = _tourRegion;
                    _coach = Coach.Show(Root, "tour_" + told, text, TipGesture.Tap, () => RegionScreen(region), null, 3, label, null, text);
                    return;
                }
            }
            // ilk gün (Ö5): yürü → besle → Ev Görevleri panosu (görev işaretle / taşı yerleştir orada)
            var day = FirstDayNow;
            if (day == FirstDayStep.Board) { Tip(Onboarding.Board, TipGesture.Tap, () => RegionScreen("region_task_board")); return; }
            if (day == FirstDayStep.Mark) { Tip(Onboarding.Mark, TipGesture.Tap, () => RegionScreen("region_task_board"), null, null, null, "tip.board"); return; }
            if (day == FirstDayStep.Stone) { Tip(Onboarding.Stone, TipGesture.Tap, StoneTipScreen, null, null, null, "tip.stone_spot"); return; }
            var next = TipSeq.FirstOrDefault(id => Onboarding.Pending(st, id) && FirstDay.AllowsTip(day, id));
            switch (next)
            {
                case Onboarding.Walk:      // GB20-16: el köşedeki joystickten yukarı kayar ("Parmağını kaydır: Okti yürüsün!")
                    Tip(next, TipGesture.Slide, StickScreen, () => StickScreen() + new Vector2(0f, Screen.height * 0.2f));
                    break;
                case Onboarding.Look:      // GB20-16: eskiden "sağda kaydır: etrafa bak"; kamera artık kendiliğinden döner → dokun-yürü öğretilir
                    Tip(next, TipGesture.Tap, AheadScreen);
                    break;
                case Onboarding.Jump:
                    if (_actionKey == "hud.jump") Tip(next, TipGesture.Tap, () => UiScreen(_action));
                    break;
                case Onboarding.Wardrobe:  // Okti'ye dokun → menü (kullanıcı, 24 Ekim 2026): el dokunur, Besle/Yıka/Giydir baloncukları açılır
                    Tip(next, TipGesture.Tap, PetScreen, null, PetDat, null, "tip.pet_menu", CareProps);
                    break;
                case Onboarding.Feed:      // önce Okti'ye dokun (G2), elmaya dokun; tepsi açılınca sürükleme ipucu gelir
                    Tip(next, TipGesture.Tap, PetScreen, null, PetDat, null, "tip.feed_open", new[] { Ui.Icon("food_apple") });
                    break;
                case Onboarding.Tasks:
                    Tip(next, TipGesture.Tap, () => UiScreen(_tasksBtn));
                    break;
                case Onboarding.Overview:
                    Tip(next, TipGesture.Tap, () => UiScreen(_mapBtn));
                    break;
            }
        }

        /// <summary>
        /// Rehber adımının o anki aşaması (akış haritası yorumları, 25 Ekim 2026: "el sırayla Okti'yi, sonra elmayı, sonra eylem
        /// tuşunu göstersin"): adım aynı kalsa da el durumuna göre hedef değiştirir. Key değişince el hemen yeni hedefe geçer.
        /// </summary>
        private sealed class GuideStage
        {
            public string Key, Say;
            public TipGesture Gesture = TipGesture.Tap;
            public System.Func<Vector2> From, To;
            public Sprite Carry;
            public int Loops = 8;
            public bool Reward = true;
        }

        private GuideStage GuideStageFor(GuideStep g)
        {
            var arg = g.Id == "feed" || g.Id == "wash" || g.Id == "play" ? PetDat : g.Id == "wear" ? PetGen : App.State.PetName;
            // hedefin yanındaysa: el sağ alttaki eylem tuşunu gösterir (Gir, Kes, Topla, Yap, Taşı koy, ateş)
            if (ActionServes(g))
                return new GuideStage { Key = g.Id + ":act", Say = T("guide.press", T(_actionKey).TrimEnd('!')), From = () => UiScreen(_action), Loops = 99 };
            switch (g.Id)
            {
                case "feed": case "wash": case "wear": case "play":
                {
                    if (_play != null) return new GuideStage { Key = g.Id + ":ball", Say = T("care.ok.play"), From = PetScreen, Loops = 1, Reward = false };
                    if (CareMenuOpen && _careBubbles.Count > 3)   // Okti'ye dokunuldu: menü açık, el ilgili baloncuğu gösterir (menü bu adımda kendiliğinden kapanmaz)
                    {
                        var bi = g.Id == "feed" ? 0 : g.Id == "wash" ? 1 : g.Id == "wear" ? 2 : 3;
                        var rt = (RectTransform)_careBubbles[bi].B.transform;
                        return new GuideStage { Key = g.Id + ":pick", Say = T(bi == 0 ? "guide.pick_feed" : bi == 1 ? "guide.pick_wash" : bi == 2 ? "guide.pick_wear" : "guide.pick_play"), From = () => UiScreen(rt), Loops = 99 };
                    }
                    // K2 B: oyun adada da oynanır (Okti'ye dokun → Oyna); evdeyken evin kalbi (HomeScreen.GuideCoach)
                    return new GuideStage { Key = g.Id + ":pet", Say = T(g.Id == "play" ? "guide.play_pet" : g.TextKey, arg), From = PetScreen, Loops = 99 };
                }
                case "mavi":   // Kıskaç "adayı biraz dolaş" dedi: el joystickten yürümeyi gösterir; Mavi birazdan kadrajın içinden uçarak gelir
                    return new GuideStage { Key = "mavi:walk", Say = T(g.TextKey), Gesture = TipGesture.Slide, Loops = 3, Reward = false,
                        From = StickScreen, To = () => StickScreen() + new Vector2(0f, Screen.height * 0.2f) };
                case "clear": case "stone":
                {
                    // el taşı sayaçtan alıp sisin zeminine taşır, gider gelir (elma → Okti gibi); sis kadrajda değilse kenardaki rozet
                    var c = g.Id == "clear" ? new Vector2(_sitePos.x, _sitePos.z) : SpotPos(App.Data.SunBook.Next(App.State.SunStones));
                    if (c.HasValue && OnScreen(GroundScreen(c.Value, 0.2f)))
                    {
                        var at = c.Value;
                        return new GuideStage { Key = g.Id + ":drag", Say = T(g.TextKey, arg), Gesture = TipGesture.Drag, Loops = 99,
                            From = () => UiScreen((RectTransform)_stoneText.transform.parent), To = () => GroundScreen(at, 0.2f), Carry = Ui.Icon("ui_sunstone") };
                    }
                    return new GuideStage { Key = g.Id + ":edge", Say = T(g.TextKey, arg), From = StoneTipScreen };
                }
                default:
                    return new GuideStage { Key = g.Id, Say = T(g.TextKey, arg), From = GuideTarget(g) };
            }
        }

        /// <summary>Rehber adımı paneli (alt şerit): "5/20", kısa cümle ve ödül; el aşamanın hedefini gösterir.</summary>
        private void GuideTip(GuideStage st)
        {
            var g = Guide.Current(App.State, App.Level);
            var cap = st.Reward && g != null ? st.Say + "  " + T("guide.reward", g.Xp) : st.Say;
            _coach = Coach.Show(Root, "guide_" + st.Key, cap, st.Gesture, st.From, st.To, st.Loops, Guide.Label(App.State), null, st.Say, st.Carry);
            _tipGap = -1.5f;   // el döngüsü bitince kısa nefes, sonra yeniden
            // Karartma (K5 B + GB21-8): rehberin her adımında hedef aydınlık (Okti'ye ilk dokunma sabit; diğerleri çocuk dokunurken ya da
            // Okti yürürken kalkar, hedef ekran dışındaysa görünmez). Sürüklemede kaynak + hedef iki delik; kaydırma (yürü) adımında yok.
            if (st.Gesture == TipGesture.Drag && st.To != null) Spotlight.ForDrag(_coach, st.From, st.To, 140f);
            else if (st.Gesture == TipGesture.Tap && !st.Key.EndsWith(":ball"))
                Spotlight.For(_coach, st.From, st.Key.EndsWith(":pet") ? 170f : 135f, st.Key.EndsWith(":pet") && !App.State.SeenTips.Contains(SpotPetFlag));
        }

        /// <summary>Okti'ye dokununca açılan Besle/Yıka/Giydir menüsü açık mı?</summary>
        private bool CareMenuOpen => _careBubbles.Count > 2 && _careBubbles[0].B != null && _careBubbles[0].B.gameObject.activeSelf;

        /// <summary>Rehberin bakım adımı sürerken menü kendiliğinden kapanmaz (ilk kullanım).</summary>
        private bool GuideHoldsCare
        {
            get
            {
                var g = Guide.Current(App.State, App.Level);
                return g != null && (g.Id == "feed" || g.Id == "wash" || g.Id == "wear" || g.Id == "play");
            }
        }

        /// <summary>Şu anki eylem tuşu bu rehber adımının işini mi yapıyor (çocuk hedefin yanında)?</summary>
        private bool ActionServes(GuideStep g)
        {
            if (_action == null || !_action.gameObject.activeInHierarchy || string.IsNullOrEmpty(_actionKey)) return false;
            switch (g.Id)
            {
                case "home": case "tidy": return _actionKey == "hud.enter" && _actionRegion == "region_home";
                case "shop": return _actionKey == "hud.enter" && _actionRegion == "region_shop";
                case "board": case "gift": return _actionKey == "hud.enter" && _actionRegion == "region_task_board";
                case "coconut": return _gTarget >= 0 && _gNodes[_gTarget].Kind == GatherKind.Coconut && _actionKey == "hud.collect";
                case "gather": return _gTarget >= 0 && _gNodes[_gTarget].Kind != GatherKind.Coconut && _actionKey != "hud.jump";
                case "hut": return _actionKey == "hud.build";
                case "clear": case "stone": return _actionKey == "hud.place";
                case "fire": return _actionKey == "hud.stoke";
                default: return false;
            }
        }

        /// <summary>Adadaki noktanın ekran konumu (zeminden <paramref name="up"/> m yukarıda).</summary>
        private Vector2 GroundScreen(Vector2 xz, float up)
        {
            var w = _world.World(xz.x, xz.y) + Vector3.up * up;
            var sp = App.Stage.Camera.WorldToScreenPoint(w);
            return sp.z <= 0f ? new Vector2(-9999f, -9999f) : (Vector2)sp;
        }

        private static bool OnScreen(Vector2 sp) =>
            sp.x > Screen.width * 0.06f && sp.x < Screen.width * 0.94f && sp.y > Screen.height * 0.12f && sp.y < Screen.height * 0.88f;

        /// <summary>Mavi'nin geleceği gökyüzü (ekranın sağ üstü): el oraya bir kez dokunur.</summary>
        private Vector2 MaviSky() => _mavi != null ? TipScreen(_mavi.transform.position + Vector3.up)
            : new Vector2(Screen.width * 0.72f, Screen.height * 0.72f);

        private System.Func<Vector2> GuideTarget(GuideStep g)
        {
            switch (g.Id)
            {
                case "feed": case "wash": return PetScreen;   // Okti'ye dokun → Besle / Yıka baloncukları (G2)
                case "home": case "tidy": return () => DoorScreen("region_home");   // kapı (bölge ortasının üstü panoya denk geliyordu)
                case "play": return PetScreen;   // K2 B: Okti'ye dokun → Oyna
                case "wear": return PetScreen;
                case "board": return () => DoorScreen("region_task_board");
                case "stone": case "clear": return StoneTipScreen;   // sis kadrajda değilse kenardaki taş rozeti (GB18-5)
                case "gift": return () => DoorScreen("region_task_board");   // hoş geldin görevi panoda
                case "kiskac": case "deliver": return KiskacScreen;
                case "coconut": return () => GuideWorld(g) is Vector2 c ? TipScreen(_world.World(c.x, c.y) + Vector3.up * 0.8f) : RegionScreen("region_coconut_grove");
                case "gather": return NearestGatherScreen;
                case "hut": return () => TipScreen(_world.World(_sitePos.x, _sitePos.z) + Vector3.up * 1.5f);
                case "fire": return FireGuideScreen;
                case "shop": return () => DoorScreen("region_shop");
                case "quests": return () => UiScreen(_tasksBtn);   // K1 A: biten görevin ödülü Görev penceresinde
                default: return PetScreen;
            }
        }

        /// <summary>Bölgenin kapısının ekran noktası (kapının biraz üstü); kapı yoksa bölge.</summary>
        private Vector2 DoorScreen(string regionId)
        {
            var d = DoorOf(regionId);
            if (!d.HasValue) return RegionScreen(regionId);
            var sp = GroundScreen(d.Value, 1.4f);
            return sp.x < -9000f ? RegionScreen(regionId) : sp;
        }

        private Vector2 KiskacScreen() =>
            _kiskac != null ? TipScreen(_kiskac.transform.position + Vector3.up * 1.6f) : RegionScreen("region_shop");

        /// <summary>
        /// Rehberin toplama hedefi (GB17): kulübe için hâlâ eksik malzemenin en yakın noktası; ceviz adımında en yakın yerdeki ceviz
        /// (60 m'den uzaksa bahçe). Toplanmış (beklemedeki) noktalar sayılmaz.
        /// </summary>
        private GatherNode NearestNode(System.Func<GatherNode, bool> want, float maxDist = float.MaxValue)
        {
            var p = _world.Walker.Position; GatherNode best = null; var bd = maxDist;
            foreach (var n in _gNodes)
            {
                if (!want(n) || !_gSpots.TryGetValue(n.Index, out var sp) || !sp.gameObject.activeSelf) continue;
                var d = Vector2.Distance(p, new Vector2(n.X, n.Z));
                if (d < bd) { bd = d; best = n; }
            }
            return best;
        }

        private bool NeededForHut(GatherNode n) =>
            n.Kind != GatherKind.Coconut && Gathering.Lacking(App.State.Gather, Gathering.Rule(n.Kind).Material);

        // ------------------------------------------------------------------ N1 + N3 yol gösterme (23 Ekim 2026, onaylı)
        private World.PathGuide _path;
        private float _idleFor;
        private string _pathStep;

        /// <summary>Rehber adımının adadaki hedefi (yürünecek yer); pete dokunulan adımlarda (besle, yıka, giydir) yok.</summary>
        private Vector2? GuideWorld(GuideStep g)
        {
            switch (g.Id)
            {
                case "home": case "tidy": return DoorOf("region_home");
                case "board": case "gift": return DoorOf("region_task_board");
                case "stone": return SpotDoor(App.Data.SunBook.Next(App.State.SunStones)) ?? DoorOf("region_task_board");
                case "clear": return new Vector2(_sitePos.x, _sitePos.z);   // GB19: kulübe yerindeki sis
                case "gather":
                {
                    var best = NearestNode(NeededForHut) ?? NearestNode(n => n.Kind != GatherKind.Coconut);
                    return best != null ? new Vector2(best.X, best.Z) : (Vector2?)null;
                }
                case "coconut":
                {
                    var nut = NearestNode(n => n.Kind == GatherKind.Coconut, 60f);
                    return nut != null ? new Vector2(nut.X, nut.Z) : DoorOf("region_coconut_grove");
                }
                case "kiskac": case "deliver": return _kiskac != null ? KiskacPos : DoorOf("region_shop");
                case "hut": return new Vector2(_sitePos.x, _sitePos.z);
                case "fire": return FireGuideWorld();
                case "shop": return DoorOf("region_shop");
                default: return null;
            }
        }

        private Vector2? DoorOf(string regionId)
        {
            var r = _terrain.Regions.FirstOrDefault(x => x.Id == regionId);
            if (r == null) return null;
            var (x, z) = _terrain.Door(r);
            return new Vector2(x, z);
        }

        /// <summary>Rehberli adımda oklar hemen açılır (rehber dışı imde 8 sn hareketsizlikte); yürürken kalır, hedefe varınca ya da adım değişince söner.</summary>
        private void UpdatePathGuide(float dt)
        {
            if (_world.Walker == null) return;
            if (_path == null) _path = World.PathGuide.Create(_world);
            var touching = Input.touchCount > 0 || Input.GetMouseButton(0);
            var moving = _world.Walker.Moving || _moveFor > 0f;
            _idleFor = touching || moving ? 0f : _idleFor + dt;
            var basicsDone = !Onboarding.Pending(App.State, Onboarding.Walk) && !Onboarding.Pending(App.State, Onboarding.Look);
            // GB20: hikâye sahnesi sırada ya da oynarken, seviye kutlaması açıkken yeni adımın okları çıkmaz (önce konuşma, sonra yol)
            var calm = !_storyBusy && !StoryPlayer.Playing && App.Overlay.transform.Find("LevelUp") == null;
            var hints = Hints.On(App.State);   // K6 A: ipuçları kapalıysa rehber okları ve kendiliğinden yol gösterme yok (çocuğun istediği "Git" ve im kalır)
            // görev satırındaki "Git" çocuğun kendi seçimi: rehber adımından önce gelir (26 Aralık 2026: 3. seviyede "Adada bir sürpriz bul"un okları
            // rehberin yerine götürüyordu, orada sürpriz yoktu)
            if (_questGoT > 0f && App.State.Counters.TodayCount(_questGoCounter) > _questGoFrom) _questGoT = 0f;
            var questGo = _questGoT > 0f && !_overview && !_cine;
            if (questGo) _questGoT -= dt;
            var guide = !questGo && hints && basicsDone && calm && !_overview && !_cine ? Guide.Current(App.State, App.Level) : null;
            var target = questGo ? _questGoAt : guide != null ? GuideWorld(guide) : null;
            if (target == null && basicsDone && !_overview && !_cine) target = PinChase();   // haritadaki ime dokunuldu (taş, pano)
            var tourGo = false;
            if (target == null && basicsDone && calm && !_overview && !_cine && Guide.Current(App.State, App.Level) == null)
            {
                target = TourDoor(MapTour);   // Moyo Oyun 8 / 12, 1 Aralık listesi 1 / 2: dükkâna, Evim'e, köprüye, bahçeye ya da yeni yere oklar hemen
                tourGo = target != null;
            }
            var stepId = questGo ? "git:" + _questGoCounter : guide?.Id ?? (tourGo ? MapTour + ":" + _tourRegion : null);   // tanıtımın hedefi değişince (dükkân → bahçe) oklar yeniden
            if (stepId != _pathStep) { _pathStep = stepId; _path.Hide(); }
            var pos = _world.Walker.Position;
            var arrived = target != null && Vector2.Distance(pos, target.Value) < 4f;
            if (target == null) _path.Hide();
            else if (arrived && questGo) { _pinGo = false; _questGoT = Mathf.Min(_questGoT, QuestGoStay); _path.Show(target.Value); }   // vardı: hedefin üstündeki im bir süre daha kalır, çocuk neye bakacağını görsün
            else if (arrived) { _path.Hide(); _pinGo = false; if (tourGo) TourArrived(MapTour); }   // vardı
            else if (_path.Active) _path.Show(target.Value);                   // hedef kayabilir (en yakın kütük)
            else if (guide != null || (hints && _idleFor > 8f) || _pinGo || questGo || tourGo) { _path.Show(target.Value); if (guide != null) _pinGo = false; }   // rehber adımında hemen (akış haritası yorumu, 25 Ekim 2026: "bekleme, oklar hemen görünsün")
            _path.Tick(pos, App.Stage.Camera, dt);
            UpdateMaviGuide(_path.Active && target != null, target ?? Vector2.zero, arrived);   // N2: Mavi önden uçar
        }

        // ------------------------------------------------------------------ GB20-5 görev "Git"i + 5a "görevlerin burada"
        private const float QuestGoStay = 15f;
        private Vector2 _questGoAt;
        private string _questGoCounter;
        private int _questGoFrom;      // görevin sayacı artınca oklar ve im kalkar
        private float _questGoT, _questWhereT;

        /// <summary>Görev penceresinde dokunulan oyun görevi: bakım görevinde el Okti'yi ve eşyayı gösterir; bölge görevinde
        /// yerde oklar hemen yolu çizer, Mavi önden uçar (en çok 90 sn ya da varınca biter).</summary>
        private void StartQuestGo()
        {
            var counter = App.QuestGo;
            App.QuestGo = null;
            if (string.IsNullOrEmpty(counter) || _world.Walker == null) return;
            App.State.Counters.Roll(App.LocalNow);   // gece yarısından sonra dünün sayısıyla karşılaştırma
            _questGoCounter = counter; _questGoFrom = App.State.Counters.TodayCount(counter); _questGoT = 0f; _pinGo = false;
            var (kind, arg) = Logic.Meta.QuestGo.For(counter, App.Map.Regions);
            if (kind == Logic.Meta.QuestGo.Kind.Pet)
            {
                if (_coach != null) { _coach.Done(); _coach = null; }
                _coach = Coach.Show(Root, "quest_go", T(arg == "food" ? "guide.feed" : arg == "ball" ? "guide.play_pet" : "guide.wash", PetDat), TipGesture.Tap, PetScreen, null, 4,
                    null, null, null, null, new[] { Ui.Icon(arg == "food" ? "food_apple" : arg == "ball" ? "act_play" : "clean_soap") });
            }
            else if (kind == Logic.Meta.QuestGo.Kind.Place)
            {
                var me = _world.Walker.Position; Vector2? at = null;
                if (arg == "sand") at = _sandAt.HasValue ? BesideSand() : null; else if (arg == "leaves") { if (_leaves != null) at = _leaves.Centre; }
                else if (arg == "voyage") { if (_boat != null) at = new Vector2(_boat.parent.localPosition.x, _boat.parent.localPosition.z); }
                else { var s = NearSurprise(me, float.MaxValue); if (s != null) at = _world.Local(s.transform.position); }
                if (at == null) { _toast.Say(T(arg == "voyage" ? "voyage.not_yet" : "surprise.none")); return; }
                _questGoAt = at.Value; _questGoT = 90f;
                Audio.Sfx.Play(Audio.SfxKind.Chime);
            }
            else if (kind == Logic.Meta.QuestGo.Kind.Region)
            {
                var r = App.Map.Find(arg);
                if (r == null) return;
                var (dx, dz) = _terrain.Door(r);
                _questGoAt = new Vector2(dx, dz);
                _questGoT = 90f;
                Audio.Sfx.Play(Audio.SfxKind.Chime);
            }
            if (_questGoT > 0f && _coach != null) { _coach.Done(); _coach = null; _tipGap = 0f; }   // yola çıkarken ekranda kalan başka ipucu kalkar
        }

        /// <summary>
        /// Test: "questgo sayaç" görev satırına dokunmuş gibi; "questgo var" hedefe yürünen yoldan yaklaşıp durur; "questgo" durumu yazar
        /// (hedef, uzaklık, eylem düğmesi, im). Hedefin yanında eylem düğmesi "Zıpla" kalıyorsa orada yapılacak bir şey yok demektir.
        /// </summary>
        public string DebugQuestGo(string arg)
        {
            var w = _world.Walker; if (w == null) return "yürüyen yok";
            if (arg == "var")
            {
                if (_questGoT <= 0f) return "açık hedef yok";
                var path = _terrain.FindPath(w.Position.x, w.Position.y, _questGoAt.x, _questGoAt.y);
                if (path == null || path.Count == 0) return "yol yok " + _questGoAt;
                var stop = path[path.Count - 1];
                foreach (var q in path) if (Vector2.Distance(new Vector2(q.x, q.z), _questGoAt) < 2.4f) { stop = q; break; }
                w.Teleport(stop.x, stop.z, Mathf.Atan2(_questGoAt.x - stop.x, _questGoAt.y - stop.z) * Mathf.Rad2Deg);
            }
            else if (!string.IsNullOrEmpty(arg)) { App.QuestGo = arg; StartQuestGo(); }
            return $"{_questGoCounter} hedef {(_questGoT > 0f ? _questGoAt.ToString("0") : "-")} uzak {Vector2.Distance(w.Position, _questGoAt):0.0} düğme {_actionKey} im {_path != null && _path.Active} ipucu {(_coach != null ? _coach.Id : "-")} sayaç {App.State.Counters.TodayCount(_questGoCounter ?? "")}";
        }

        /// <summary>İlk biten oyun görevinden sonra (adada, sakin anda) el bir kez Görev düğmesini gösterir: "Görevlerin burada".
        /// Rehber eli varsa 6 sn için öne geçer, sonra rehber kaldığı yerden sürer.</summary>
        private void UpdateQuestWhere(float dt)
        {
            if (_coach != null && _coach.Id == "quest_where" && _coach.Shown && (_questWhereT += dt) > 6.5f) { _coach.Done(); _coach = null; _tipGap = 1.5f; return; }
            if (!App.QuestWherePending || _overview || _cine || StoryPlayer.Playing || LevelUpCelebration.Showing || _tray != null || PopOpen) return;
            if (_coach != null && !_coach.Id.StartsWith("guide_")) return;
            App.QuestWherePending = false;
            App.State.SeenTips.Add(Core.GameBootstrap.QuestWhereFlag); App.Save();
            if (_coach != null) { _coach.Done(); _coach = null; }
            _questWhereT = 0f;
            _coach = Coach.Show(Root, "quest_where", T("quest.where"), TipGesture.Tap, () => UiScreen(_tasksBtn), null, 3);
            Bump.Play(_tasksBtn, 0.3f);
        }

        /// <summary>Kulübe için eksik malzemenin en yakın noktası (ekran); yoksa pet.</summary>
        private Vector2 NearestGatherScreen()
        {
            var best = NearestNode(NeededForHut) ?? NearestNode(n => n.Kind != GatherKind.Coconut);
            if (best == null) return PetScreen();
            return TipScreen(_world.World(best.X, best.Z) + Vector3.up * 1.2f);
        }

        // ------------------------------------------------------------------ bağlamsal eylem

        private string _actionRegion;   // eylem tuşu Gir/Oyna ise hangi bölge (rehber eli için)

        private void UpdateAction()
        {
            UpdateDive();
            var p = _world.Walker.Position;
            _actionRegion = null;
            string key = "hud.jump", icon = "act_jump";
            System.Action act = () => _world.Walker.Jump();
            if (_world.Walker.Gliding) key = "hud.glide_down";      // süzülürken tuş yalnız "İn"
            else if (GatherAction(out var gk, out var gicon, out var gact)) { key = gk; icon = gicon; act = gact; }

            // yakında parıltı → Topla (ada aksiyonu yoksa)
            foreach (var kv in _sparkleObjs)
            {
                if (key != "hud.jump") break;
                if (kv.Value == null) continue;
                var sp = _world.Local(kv.Value.position);
                var dist = Vector2.Distance(sp, p);
                var fl = kv.Value.GetComponent<SparkleFloat>();
                if (fl != null) fl.Near = 1f - (dist - 1.2f) / 3f;
                if (dist < 1.2f)
                {
                    // üstünden geçince kendiliğinden açılır (kullanıcı, 22 Ekim 2026)
                    var auto = kv.Value.gameObject;
                    Collect(auto, auto.name);
                    break;
                }
                if (dist < 2.6f)
                {
                    var go = kv.Value.gameObject;
                    key = "hud.collect"; icon = "tool_hand"; act = () => Collect(go, go.name);
                    break;
                }
            }
            if (key == "hud.jump" && SurpriseAction(p, out var look)) { key = "hud.look"; icon = "tool_hand"; act = look; }      // günün sürprizi (26 Aralık 2026)
            if (key == "hud.jump" && VoyageAction(p, out var sail)) { key = "hud.voyage"; icon = "ui_boat"; act = sail; }      // kıyıdaki keşif teknesi (26 Aralık 2026)
            if (key == "hud.jump" && _world.Walker.Swimming) { key = "hud.dive"; icon = "act_dive"; act = Dive; }      // suda tuş "Dalış" (23 Aralık 2026)
            if (key == "hud.jump" && SiteFogAction(p, out var hact)) { key = "hud.place"; icon = "ui_sunstone"; act = hact; }   // GB19 kulübe sisi
            if (key == "hud.jump" && SpotAction(p, out var sact)) { key = "hud.place"; icon = "ui_sunstone"; act = sact; }
            // koyacak taşı yoksa tuş ne yapacağını söyler: "Taş kazan" Maceralar'ı açar (28 Aralık 2026; "Taşı koy" açık görünüyor, basınca olmuyordu)
            if (key == "hud.place" && SunStoneBook.Available(App.State.SunStones) <= 0) { key = "hud.earn"; act = () => App.Open(AppPage.Tasks); }
            if (key == "hud.jump" && SandAction(p, out var sand)) { key = "hud.sand"; icon = "tool_bucket"; act = sand; }      // kumsaldaki kova
            if (key == "hud.jump" && BellAction(p, out var bell)) { key = "hud.bell"; icon = "act_bell"; act = bell; }        // tapınak çanı
            if (key == "hud.jump" && CampfireAction(p, out var fact)) { key = "hud.stoke"; icon = "mat_wood"; act = fact; }   // kamp ateşini harla (GB18)
            if (key == "hud.jump")
            {
                // kapı önünde ya da yapının herhangi bir kenarına yakın → Gir / Oyna (kullanıcı, 19 Ekim 2026: illa kapıya
                // gitmesin; bahçe, oyun kulübesi, dükkân, sörf plajı gibi yerlerin her yanından açılır)
                RegionView best = null; var bd = 3.4f;
                foreach (var v in _views)
                {
                    if (!v.Unlocked) continue;
                    var (dx, dz) = _terrain.Door(v.Region);
                    var d = Vector2.Distance(p, new Vector2(dx, dz));
                    var edge = Vector2.Distance(p, new Vector2(v.Region.X, v.Region.Z)) - v.Region.Size * 0.55f;   // tabana uzaklık
                    d = Mathf.Min(d, Mathf.Max(0f, edge) + 1.2f);   // kenarda ≈ 1,2 (kapı 3,4'ün içinde)
                    if (d < bd) { bd = d; best = v; }
                }
                if (best != null)
                {
                    var v = best;
                    _actionRegion = v.Region.Id;
                    key = IsPlayPlace(v.Region) ? "hud.play" : "hud.enter";
                    icon = key == "hud.play" ? "act_play" : "act_enter";
                    act = () => EnterRegion(v);
                }
            }
            var k2 = key;
            _actionDo = () => { TipDone(k2 == "hud.jump" ? Onboarding.Jump : k2 == "hud.play" ? Onboarding.Play : k2 == "hud.enter" ? Onboarding.Enter : null); act(); };
            if (_actionKey != key)
            {
                _actionKey = key; _actionText.text = T(key); GoldKit.FitRibbon(_actionText);
                GoldKit.SetIcon(_actionIcon, icon);
                _action.localScale = Vector3.one * 1.12f;   // değişince küçük "pop"
            }
            _action.localScale = Vector3.Lerp(_action.localScale, Vector3.one, Time.deltaTime * 8f);
            if (_placeCount != null) SetCount(_placeCount, key == "hud.place" ? SunStoneBook.Available(App.State.SunStones) : 0);
        }

        private Text _placeCount;

        /// <summary>
        /// Güneş Taşı onarım noktası (sisli kilitli bölge) yakınında mı (kullanıcı, 20 Ekim 2026: taş panoda değil, adada ilgili yere
        /// götürülerek konur)? Eylem: taş varsa ve sıradaki noktaysa yerleştir; yoksa nedenini söyle.
        /// </summary>
        private bool SpotAction(Vector2 p, out System.Action act)
        {
            act = null;
            foreach (var v in _views)
            {
                if (v.Unlocked || v.Spot == null || v.StonesLeft <= 0) continue;   // onarılmış ama oyunu beklemede olan yer
                var edge = Vector2.Distance(p, new Vector2(v.Region.X, v.Region.Z)) - v.Region.Size * 0.55f;
                if (edge > 2.6f) continue;
                var spot = v.Spot;
                act = () => PlaceStone(spot);
                return true;
            }
            return false;
        }

        private void PlaceStone(SunSpotDef spot)
        {
            var st = App.State.SunStones;
            var r = App.Data.SunBook.PlaceOne(st, spot.Id);
            switch (r)
            {
                case PlaceResult.NoStones:
                    _toast.Say(T("map.locked_stones", SpotName(spot), spot.Cost - SunStoneBook.PlacedIn(st, spot.Id)));
                    Audio.Sfx.Play(Audio.SfxKind.Fail);
                    return;
                case PlaceResult.NotNext:
                    _toast.Say(T("stones.not_next", App.Data.SunBook.Next(st)?.Name ?? ""));
                    Audio.Sfx.Play(Audio.SfxKind.Fail);
                    return;
                case PlaceResult.AlreadyRepaired:
                    return;
            }
            if (Onboarding.Pending(App.State, Onboarding.Stone)) Onboarding.Done(App.State, Onboarding.Stone);
            Audio.Sfx.Play(Audio.SfxKind.Success);
            Audio.Haptics.Medium();
            _world.Walker?.Jump();
            var sp = PetScreen();
            StarSparkles.Around(Root, new Vector2(sp.x / Mathf.Max(1f, Screen.width), sp.y / Mathf.Max(1f, Screen.height)), new Vector2(0.14f, 0.2f), 10, 11);
            App.Save();
            var hutFog = spot.Id == SunStoneBook.HutSpot;   // GB19: hediye taş — rehberin "taşı koy" adımı ayrı sayılır
            if (!hutFog) App.RecordActivity("stone_placed");
            if (r == PlaceResult.Repaired && hutFog)
            {
                StartCoroutine(FogLift(spot.Region, _sitePos.x, _sitePos.z, SiteFogRadius * 1.3f, () =>
                {
                    App.RecordActivity(Guide.HutFogCleared);
                    Toast.Post(App.Overlay.transform, Th, spot.Say);
                    App.Route();
                }));
                return;
            }
            if (r == PlaceResult.Repaired)
            {
                // H1: sis kalkış sahnesi (≈4 sn), sonra bölge açılır (ada yeniden kurulur)
                var view = _views.FirstOrDefault(x => x.Spot != null && x.Spot.Id == spot.Id);
                StartCoroutine(FogLift(view, () =>
                {
                    if (view != null) PlaceMoment.Show(App.Overlay.transform, view.Region.Id, view.Region.Name);      // pusula yeni yeri gösterir
                    Toast.Post(App.Overlay.transform, Th, string.IsNullOrEmpty(spot.Say) ? T("stones.all_done") : spot.Say);
                    App.Route();
                }));
            }
            else _toast.Say(T("stones.placed_more", spot.Cost - SunStoneBook.PlacedIn(st, spot.Id)));
        }

        /// <summary>Mini oyun bölgesi mi (üstünde "Oyna!" çağrısı gösterilir)?</summary>
        private static bool IsPlayPlace(RegionDef r)
        {
            return IslandMap.KindOf(r.Target, out _) == RegionTargetKind.MiniGame;
        }

        // ------------------------------------------------------------------ bakım

        private void OnFeed() => OpenTray(ItemCategory.Food, CareAction.Feed, Onboarding.Feed, "hud.no_food");
        private void OnWash() => OpenTray(ItemCategory.Cleaning, CareAction.Wash, Onboarding.Wash, "hud.no_soap");

        /// <summary>Tepsi: eldeki yiyecek/sabunlar; basılı tutup pete sürükleyince kullanılır (el becerisi, madde 7).</summary>
        private void OpenTray(string category, CareAction action, string tip, string emptyKey)
        {
            if (_tray != null) { CloseTray(); return; }
            var items = App.State.Inventory.Counts.Where(kv => kv.Value > 0).Select(kv => App.Data.Item(kv.Key))
                .Where(it => it != null && it.Category == category).ToList();
            if (items.Count == 0) { RunToShop(T(emptyKey)); return; }
            _tray = Ui.Rect(_leftBar.parent, "Tray", new Vector2(0f, 0.5f), new Vector2(items.Count * 150f + 30f, 170f), Vector2.zero);
            _tray.pivot = new Vector2(0f, 0.5f);
            _tray.anchoredPosition = new Vector2(250f, action == CareAction.Feed ? 30f : -150f);
            RectTransform first = null;
            string firstId = null;
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i];
                // beyaz daire yok (24 Ekim 2026): çerçevesiz simge + gösterge çerçevesi + elmas sayı
                var b = Ui.Rect(_tray, "Item " + it.Id, new Vector2(0f, 0.5f), new Vector2(130f, 130f), new Vector2(80f + i * 150f, 0f));
                var hit = b.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
                var pic = Ui.Rect(b, "Pic", new Vector2(0.5f, 0.5f), new Vector2(118f, 118f)).gameObject.AddComponent<Image>();
                pic.sprite = Ui.Icon(it.Id); pic.preserveAspect = true; pic.raycastTarget = false;
                GoldKit.Frame3D(pic);
                pic.gameObject.AddComponent<Hover3D>().Delay = i * 0.4f;
                GoldKit.Gem(b, 44f).text = App.State.Inventory.CountOf(it.Id).ToString();
                b.gameObject.AddComponent<PressBounce>();
                var d = b.gameObject.AddComponent<DragItem>();
                d.IconId = it.Id; d.Layer = Root;
                d.Dropped = pos => { if (!OverPet(pos)) return false; Care(action, it); return true; };
                d.Tapped = () => { _toast.Say(T("tip." + tip, PetGen)); TipDone(null); ShowDragTip(tip, (RectTransform)b.transform, true, it.Id); };
                LongPressInfo.Add(b.gameObject, it.Name);
                if (first == null) { first = (RectTransform)b.transform; firstId = it.Id; }
            }
            ShowDragTip(tip, first, GuideHoldsCare, firstId);   // rehberde menüden gelindi: el elmayı/sabunu Okti'ye taşır
        }

        private void ShowDragTip(string tip, RectTransform from, bool force, string itemId)
        {
            if (from == null || (!force && !Onboarding.Pending(App.State, tip))) return;
            if (_coach != null) { _coach.Done(); _coach = null; }           // "Besle'ye dokun" adımı → sürükleme adımı
            // el eşyayı (elma, sabun) tepsiden alıp Okti'nin üstüne götürür, bırakır; yapılana kadar gidip gelir (kullanıcı, 24 Ekim 2026)
            var icon = itemId != null ? Ui.Icon(itemId) : null;
            _coach = Coach.Show(Root, tip, T(Onboarding.Get(tip).CaptionKey, PetGen), TipGesture.Drag, () => from != null ? UiScreen(from) : PetScreen(), PetScreen, 99,
                Guide.Active(App.State, App.Level) ? Guide.Label(App.State) : null, null, null, icon);
            // K5 B: ilk sürükle-besle karartmalı; eşya ve Okti aydınlık kalır, beslenince kalkar (besleme ipucu bir kez)
            Spotlight.ForDrag(_coach, () => from != null ? UiScreen(from) : PetScreen(), PetScreen, 150f,
                tip == Onboarding.Feed && Onboarding.Pending(App.State, Onboarding.Feed));   // ilk sürükle-besle sabit (K5 B)
        }

        /// <summary>Bırakılan nokta petin üstünde mi (ekranda petin çevresi ya da çarpışma kutusu)?</summary>
        private bool OverPet(Vector2 screen)
        {
            if (_world.Walker == null) return false;
            var cam = App.Stage.Camera;
            foreach (var h in Physics.RaycastAll(cam.ScreenPointToRay(screen), 200f)) if (h.collider.gameObject.name == "pet") return true;
            return Vector2.Distance(screen, PetScreen()) < Screen.height * 0.16f;
        }

        private void Care(CareAction a, ItemDef item)
        {
            CloseTray();
            var st = App.State;
            var r = a == CareAction.Feed ? PetCare.Feed(st.Stats, st.Inventory, item) : PetCare.Wash(st.Stats, st.Inventory, item);
            if (r == CareResult.Ok)
            {
                TipDone(a == CareAction.Feed ? Onboarding.Feed : Onboarding.Wash);
                _world.Walker?.Jump();
                if (a == CareAction.Feed) CareFx.Food(Root, Ui.Icon(item.Id), PetScreen);   // 3 ısırıkta biter
                else CareFx.Bubbles(Root, PetScreen);                                      // sabun baloncukları
                var gi = a == CareAction.Feed ? 0 : 1;                                     // gösterge yayına küçük uçuş (GB17-2)
                GoldProfile.FlyCare(App.Overlay.transform, gi, HudIcons[gi], PetScreen());
                App.Save();
                App.RecordActivity(a == CareAction.Feed ? "pet_fed" : "pet_washed");
            }
            _toast.Say(CareFeedback.Message(App.Loc, a, r, st.PetName, QuestWaiting(a)));
            RefreshHud();
        }

        /// <summary>Bu bakım eylemini sayan bugünkü görev bitmedi mi (GB20)?</summary>
        private bool QuestWaiting(CareAction a) => Logic.Meta.DailyQuests.Waiting(App.State.DailyQuests, App.Data, App.State.Counters,
            a == CareAction.Feed ? "pet_fed" : a == CareAction.Wash ? "pet_washed" : a == CareAction.Play ? "pet_played" : "home_tidied");

        private void CloseTray()
        {
            if (_tray == null) return;
            if (_coach != null && (_coach.Id == Onboarding.Feed || _coach.Id == Onboarding.Wash)) { _coach.Done(); _coach = null; }
            Destroy(_tray.gameObject);
            _tray = null;
        }

        /// <summary>Malzeme bitti: pet dükkâna koşar ve dükkân açılır (kısa yol).</summary>
        private void RunToShop(string say)
        {
            _toast.Say(say);
            var shop = _views.FirstOrDefault(v => v.Region.Id == "region_shop");
            if (shop == null) return;
            var (dx, dz) = _terrain.Door(shop.Region);
            GoTo(dx, dz, () => EnterRegion(shop));
        }

        // Görev: oyun içi seviye görevleri (yıldız). Ebeveyn görevleri adadaki "Ev Görevleri" panosunda.
        private void GoTasks() { TipDone(Onboarding.Tasks); QuestPanel(); }

        // ------------------------------------------------------------------ joystick

        private CanvasGroup _stickGroup;
        private bool _stickHeld;
        private static readonly Vector2 StickRest = new Vector2(215f, 225f);   // sol alt köşe (taban 250 px, kenar payı ≈ 90)
        private const float StickRestAlpha = 0.58f, StickHeldAlpha = 0.85f;

        private Vector2 _stickLast;   // joystick parmağının son yeri (ekran pikseli)
        private float StickRadius => Screen.height * 0.11f;

        private void HandleStick(Vector2 screen)
        {
            var radius = StickRadius;
            _stickLast = screen;
            var delta = screen - _press;
            if (!_moved && delta.magnitude > Screen.height * 0.02f)
            {
                _moved = true;
                _stickHeld = true;
                CloseTray();
                var ui = new UiFrame(Root);
                _stickBase.anchoredPosition = new Vector2(ui.X(_press.x), ui.Y(_press.y));
            }
            if (!_moved) return;
            TipDone(Onboarding.Walk);
            // Moyo Oyun 6: taban parmağı izler (parmak ekranın ortasına kaysa da taban dibinde; küçük ters hareket yönü değiştirir)
            var fb = StickAnchor.Follow(_press.x, _press.y, screen.x, screen.y, radius);
            _press = new Vector2(fb.x, fb.y);
            delta = screen - _press;
            var dir = Vector2.ClampMagnitude(delta / radius, 1f);
            _stickKnob.anchoredPosition = dir * 70f;
            // yön dokunuş başındaki kamera yönüne göre (kamera arkaya dönerken Okti'nin yolu kaymaz, dönme döngüsü olmaz)
            var w = Quaternion.Euler(0f, _stickYaw, 0f) * new Vector3(dir.x, 0f, dir.y);
            _world.Walker.Steer(new Vector2(w.x, w.z));
        }

        private void EndStick()
        {
            if (_world.Walker != null) _world.Walker.Steer(Vector2.zero);
            _stickHeld = false;
            _stickKnob.anchoredPosition = Vector2.zero;
        }

        /// <summary>Bırakılan joystick köşedeki yerine süzülür ve soluklaşır; kuşbakışında ve hikâyede gizlenir.</summary>
        private void UpdateStick(float dt)
        {
            if (_stickBase == null) return;
            var show = !_overview && !_cine && _world.Walker != null;
            if (_stickBase.gameObject.activeSelf != show) _stickBase.gameObject.SetActive(show);
            if (!show) return;
            if (_stickHeld && _moved && _stickFinger != int.MinValue)
            {
                // Moyo Oyun 6: kamera Okti'nin arkasına yerleşince tutulan yön "yukarı = ileri" olur (Logic.Island.StickAnchor);
                // taban parmağın altına süzülür, Okti'nin yolu değişmez
                float bx = _press.x, by = _press.y;
                if (StickAnchor.Realign(_camYaw + _wallYaw, _world.Walker.Heading, ref _stickYaw, ref bx, ref by, _stickLast.x, _stickLast.y, StickRadius, StickRadius * 0.5f))
                {
                    _press = new Vector2(bx, by);
                    HandleStick(_stickLast);
                }
                var ui = new UiFrame(Root);
                _stickBase.anchoredPosition = Vector2.Lerp(_stickBase.anchoredPosition, ui.At(_press), 1f - Mathf.Exp(-16f * dt));
            }
            if (!_stickHeld) _stickBase.anchoredPosition = Vector2.Lerp(_stickBase.anchoredPosition, StickRest, 1f - Mathf.Exp(-10f * dt));
            _stickGroup.alpha = Mathf.MoveTowards(_stickGroup.alpha, _stickHeld ? StickHeldAlpha : StickRestAlpha, dt * 4f);
        }
    }
}
