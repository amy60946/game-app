using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Economy;
using Pofi.Logic.Profile;
using Pofi.Logic.Progression;
using Pofi.Logic.Runner;
using Pofi.UI;
using Pofi.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Gezegen Koşusu (Oyun Kulübesi, 25 Ekim 2026; kullanıcı: "piramit değil gezegen konseptiyle başla", "uzay boşluğundaki path'te
    /// koşuyormuş gibi"): Okti uzay boşluğunda süzülen yolda kaçan kuyrukluyıldızın peşinden koşar, kristal toplar, gezegen kartı bulur,
    /// istasyon kapısına ulaşır. Altında ve çevresinde yıldızlar, bulutsu, süzülen asteroitler, uydular, gezegenler. Kurallar ve parkur
    /// <c>Pofi.Logic.Runner</c>'da (deterministik, testli); burada 3B yol, kamera, dokunma ve arayüz.
    /// Dünya kendi kökünde (<see cref="Origin"/>), Stage kamerası kullanılır; yol 10 m'lik parçalar hâlinde önde kurulur, arkada
    /// havuza döner. Modeller art/code3d/runner (uzay Env/rs_*, Mısır rn_*; tema <see cref="RunnerTheme.Current"/>); yoksa basit kutularla.
    /// Kaydır: sağ/sol şerit, yukarı zıpla, aşağı kay; dokun = zıpla. Klavye: oklar / WASD / boşluk.
    /// İlk iki koşuda her engel türünün ilk örneğinde zaman yavaşlar ve el hareketi gösterir.
    /// </summary>
    public sealed class RunnerScreen : ScreenBase
    {
        public static readonly Vector3 Origin = new Vector3(-600f, 0f, 0f);
        public const float LaneW = 2.2f, Tile = 10f, Ahead = 130f, Behind = 16f;
        /// <summary>Çekim/deneme: otomatik koşucu (PofiDebug "run auto").</summary>
        public static bool DebugAuto;
        public static RunnerScreen Current { get; private set; }

        private RunnerCourse _course;
        private RunnerRun _run;
        private Transform _world, _holder, _pet, _lead, _ground, _far;
        private Renderer[] _petRenderers = new Renderer[0];
        private readonly List<RunEvent> _events = new List<RunEvent>();
        private float _petScale = 1f, _camX, _shake, _lastHeight;
        private bool _playing, _wasJumping, _wasSliding, _ending;
        private int _lastLane = 1;
        private float _hop, _stumble, _slide;
        private Animation _anim;
        private float _countdown, _endTimer;
        private int _seed, _spawnObs, _spawnPick, _spawnTile, _spawnDecor, _spawnGround, _spawnRocks;
        private bool _gateSpawned;
        private readonly Dictionary<int, Transform> _pickObjs = new Dictionary<int, Transform>();
        private readonly List<(string Key, Transform T, float Z)> _live = new List<(string, Transform, float)>();
        private readonly Dictionary<string, Stack<Transform>> _pool = new Dictionary<string, Stack<Transform>>();
        private readonly List<(Transform T, float Age)> _pops = new List<(Transform, float)>();
        private readonly List<Material> _owned = new List<Material>();
        private System.Random _decorRng;

        // arayüz
        private Image _bar;
        private Text _gemText, _bigText;
        private readonly List<Image> _hearts = new List<Image>();
        private SpeechBubble _bubble;
        private RectTransform _hand, _hud;
        private Hazard? _teach;           // şu an öğretilen engel türü (zaman yavaş)
        private bool _teachBlock;         // şerit değiştirme öğretiliyor
        private readonly HashSet<string> _taught = new HashSet<string>();
        private bool _tutorial;
        private bool _musicLow;
        private float _slowmo = 1f;
        // hız ve derinlik efektleri (kullanıcı: "hız, derinlik ve ayrıntı en iyi şekilde geçsin")
        private readonly Transform[] _puffs = new Transform[12];
        private readonly float[] _puffAge = new float[12]; private readonly bool[] _puffBig = new bool[12];
        private int _puffNext;
        private float _stepT, _bob, _speedNorm;
        private RectTransform _lines;

        // dokunma
        private readonly Dictionary<int, Vector2> _press = new Dictionary<int, Vector2>();
        private readonly HashSet<int> _swiped = new HashSet<int>();
        private float _lastTouch = -10f;
        private Vector2 _mousePress; private bool _mouseDown, _mouseSwiped;

        private bool _taken; private int _factN; private Pofi.Logic.MiniGames.MiniGameResult _res; private XpResult _xp; private Coroutine _reveal;
        private int Played => App.State.Counters.Total("runner_played");

        protected override void Build()
        {
            Current = this;
            App.Stage.SetPetVisible(false);
            App.Stage.AllowDrag = false;
            Audio.Music.Scene(true); _musicLow = true;
            BuildWorld();
            BuildPet();
            Reset(Environment.TickCount);
            Intro();
        }

        // ------------------------------------------------------------ akış

        private string Title => T("mg.runner.title");

        private void Intro()
        {
            Ui.Clear(Root);
            var root = Modal(840f, out var box, closeOutside: false); root.GetComponent<ModalMark>().Back = () => App.Open(AppPage.Map);   // 4:3 tablette kart müzik düğmesine değmesin
            ModalTitle(box, Title); MusicButton.Place(MusicButton.Corner);
            // GB20-12a (kullanıcı, 2 Kasım 2026: "çok uzun yazı → çok kısa, sesli hikâye"; benchmark WarioWare tek fiil, Subway Surfers
            // yazısız kovalamaca): tek kısa cümle, sesli; kaydırma hareketleri ilk iki koşudaki yavaş öğreticide gösterilir
            var how = T("mg.runner.howto", App.State.PetName);
            var howLab = Ui.Label(box, how, Th.Font(40), Th.Text, new Vector2(0.5f, 0.8f), new Vector2(820f, 110f), FontStyle.Bold);
            VoiceButton.Attach((RectTransform)howLab.transform, new Vector2(30f, 0f)).SetText(how);
            Audio.Voice.Say(how);
            // uzay kıyafeti seçimi (kullanıcı onayı, 26 Ekim 2026): üç takımdan biri koşuda ücretsiz giyilir (envantere girmez);
            // dükkânda da satılır. Seçim hatırlanır.
            Ui.Label(box, T("runner.pick_suit"), Th.Font(30), Th.SubtleText, new Vector2(0.5f, 0.64f), new Vector2(760f, 50f), FontStyle.Bold);
            for (var i = 0; i < Suits.Length; i++)
            {
                var k = i;
                var on = Suits[i][0] == SuitChoice;
                var b = Candy.Round(box, on ? new Color(1f, 0.9f, 0.55f) : Candy.White, Suits[i][0], on ? 170f : 145f, new Vector2(0.5f, 0.45f),
                    new Vector2((i - 1) * 230f, 0f), () => { SuitChoice = Suits[k][0]; Audio.Sfx.Play(Audio.SfxKind.Tap); WearSuit(); Destroy(root.gameObject); Intro(); });
                var cap = Ui.Label(b.transform, App.Data.Item(Suits[i][0])?.Name ?? "", Th.Font(26), Th.Text, new Vector2(0.5f, 0f), new Vector2(210f, 66f), FontStyle.Bold, TextAnchor.UpperCenter, new Vector2(0f, -40f));
                cap.lineSpacing = 0.82f; cap.raycastTarget = false;
            }
            // GB20-12b: düğmeler üst üste binmesin — Başla (yeşil, büyük) sağda, Çık solda, ikisi de kutunun içinde aynı hizada
            Ui.Button(box, Th, T("mg.start"), new Vector2(0.64f, 0.13f), new Vector2(450f, 116f), () => { Destroy(root.gameObject); Play(); },
                true, default, 48, false, GoldKit.RibbonGreenBot);
            Ui.Button(box, Th, T("mg.exit"), new Vector2(0.21f, 0.13f), new Vector2(290f, 96f), () => App.Open(AppPage.Map), false, default, 34, false);
        }

        /// <summary>Uzay takımları: takım, kask/başlık, sırt parçası (art/code3d/space_wear; dükkânda da satılır).</summary>
        private static readonly string[][] Suits =
        {
            new[] { "outfit_astro", "hat_astro_helmet", "back_astro_pack" },
            new[] { "outfit_pilot", "hat_pilot_goggles", "back_pilot_jetpack" },
            new[] { "outfit_star", "hat_star_antenna", "back_star_cape" },
        };
        private const string SuitFlag = "runner_suit:";

        /// <summary>Koşuda giyilen takım (oyun kaydında hatırlanır; ilk kez: astronot).</summary>
        private string SuitChoice
        {
            get
            {
                foreach (var t in App.State.SeenTips) if (t.StartsWith(SuitFlag)) return t.Substring(SuitFlag.Length);
                return Suits[0][0];
            }
            set
            {
                App.State.SeenTips.RemoveWhere(t => t.StartsWith(SuitFlag));
                App.State.SeenTips.Add(SuitFlag + value);
                App.Save();
            }
        }

        /// <summary>Seçili takımı koşudaki yetişkin Okti'ye giydirir (adadaki kıyafetine dokunmaz).</summary>
        private void WearSuit()
        {
            var def = App.Data.Pet(App.State.PetId);
            if (_pet == null || def == null) return;
            var set = Suits.FirstOrDefault(x => x[0] == SuitChoice) ?? Suits[0];
            var items = set.Select(App.Data.Item).Where(i => i != null).ToList();
            CosmeticModels.Apply(_pet, def, items, RunStage);
            _petRenderers = _holder.GetComponentsInChildren<Renderer>();
        }

        private void Play()
        {
            Ui.Clear(Root);
            BuildHud();
            _tutorial = Played < 2;
            _taught.Clear();
            _countdown = 3.2f;
            _playing = true; _ending = false;
            App.GameStarted();
            RealAssets.Play(_pet, "idle", false);
        }

        /// <summary>Yeni parkur: dünya ve sayaçlar baştan.</summary>
        private void Reset(int seed)
        {
            _seed = seed; _press.Clear(); _swiped.Clear(); _mouseDown = _mouseSwiped = false;      // önceki koşuda basılı kalan parmak yeni koşuda hareket üretmesin
            _course = new RunnerCourse(App.Session.AgeBand, seed);
            _run = new RunnerRun(_course);
            foreach (var l in _live) Put(l.Key, l.T);
            _live.Clear(); _pickObjs.Clear();
            foreach (var p in _pops) if (p.T != null) { p.T.localScale = Vector3.one; Put(p.T.name, p.T); }
            _pops.Clear();
            _spawnObs = 0; _spawnPick = 0; _spawnTile = -2; _spawnDecor = -2; _spawnGround = -1; _spawnRocks = -3; _gateSpawned = false;
            // krater köprüsü: parkurun ~%48'inde, 40 m'lik arazi sınırına oturur
            _craterFrom = Mathf.Round(_course.Config.Goal * 0.48f / GroundTile) * GroundTile;
            _craterTo = _craterFrom + CraterLen;
            if (_field != null) { _field.Clear(_course.Config.Goal); _field.CraterFrom = _craterFrom; _field.CraterTo = _craterTo; }
            for (var i = 0; i < _puffs.Length; i++) if (_puffs[i] != null) _puffs[i].gameObject.SetActive(false);
            _decorRng = new System.Random(seed ^ 0x5f3759);
            _camX = 0f; _wasJumping = false; _wasSliding = false; _lastLane = 1; _hop = 0f; _stumble = 0f; _slide = 0f; _teach = null; _teachBlock = false;
            Stream();
            for (var i = 0; i < 4 && _field != null; i++) _field.Tick(_run.Z);   // açılışta önü dolu olsun
            PlacePet(0f);
            Cam(0f, true);
        }

        private void Update()
        {
            if (_run == null) return;
            var dt = Mathf.Min(Time.deltaTime, 0.05f);
            UpdatePops(dt);
            if (_lead != null) Lead(dt);
            if (!_playing) { Cam(dt, false); return; }

            if (_countdown > 0f)
            {
                var before = Mathf.CeilToInt(_countdown - 0.2f);
                _countdown -= dt;
                var now = Mathf.CeilToInt(_countdown - 0.2f);
                if (_bigText != null)
                {
                    _bigText.text = now >= 1 ? now.ToString() : T("runner.go");
                    if (now != before) { Bump.Play(_bigText.transform, 0.35f); Audio.Sfx.Play(now >= 1 ? Audio.SfxKind.Tap : Audio.SfxKind.Whoosh); }
                }
                if (_countdown <= 0f)
                {
                    if (_bigText != null) _bigText.text = "";
                    RealAssets.Play(_pet, "run", false);
                    if (Played == 0) _bubble.Say(T("runner.first"), 3f);
                }
                Cam(dt, false);
                return;
            }

            if (_ending)
            {
                _endTimer -= dt;
                // varışta Okti kapıdan geçip yavaşlar; çıkışta yerinde durur
                if (_run.Finished) { _holder.localPosition += Vector3.forward * Mathf.Max(0f, _endTimer) * 3f * dt; }
                Cam(dt, false);
                if (_endTimer <= 0f) { _ending = false; _playing = false; Results(); }
                return;
            }

            var act = DebugAuto ? Bot() : ReadInput();
            var simDt = dt;
            Teach(ref act, ref simDt);
            _events.Clear();
            _run.Step(simDt, act, _events);
            foreach (var e in _events) OnEvent(e);
            Stream();
            if (_field != null) _field.Tick(_run.Z);
            PlacePet(dt);
            Cam(dt, false);
            UpdateHud();
            if (_run.Over && !_ending) EndRun();
        }

        private void OnEvent(RunEvent e)
        {
            switch (e)
            {
                case RunEvent.Gem:
                    Audio.Sfx.Play(Audio.SfxKind.Coin);
                    Bump.Play(_gemText.transform.parent, 0.18f);
                    break;
                case RunEvent.Card:
                    Audio.Sfx.Play(Audio.SfxKind.Chime);
                    _bubble.Say(T("runner.card"), 2.2f);
                    break;
                case RunEvent.Hit:
                    Audio.Sfx.Play(Audio.SfxKind.Pop);
                    Audio.Haptics.Light();
                    _shake = 0.35f; _stumble = 0.45f;
                    _bubble.Say(T("runner.oops"), 1.4f);
                    break;
            }
            // toplanan nesne: büyüyüp söner
            if (e == RunEvent.Gem || e == RunEvent.Card)
                foreach (var i in _run.Taken)
                    if (_pickObjs.TryGetValue(i, out var t) && t != null)
                    {
                        _pickObjs.Remove(i);
                        RemoveLive(t);
                        _pops.Add((t, 0f));
                    }
        }

        private void EndRun()
        {
            _ending = true;
            // Kazanılanlar koşunun bittiği AN kayda geçer: kutlamayı beklemeden adaya dönen de alır
            _factN = RunnerTheme.FactIndex(Played, RunnerTheme.FactCount(RunnerTheme.Current)); _res = _run.Result();
            App.SaveTogether(() =>
            {
                _xp = App.GrantXp(_res.SuggestedXp, XpSource.MiniGame);
                App.RecordActivity("runner_played");
                if (_run.Finished) App.RecordActivity("runner_finished");
                App.RecordActivity("minigames_played");   // Okti'nin günlüğü (H5)
                App.State.Counters.SetMax("runner_best_m", Mathf.RoundToInt(_run.Z));
            });
            foreach (var r in _petRenderers) if (r != null) r.enabled = true;   // son çarpmada yanıp sönerken kalmasın
            _endTimer = _run.Finished ? 1.8f : 1.9f;
            HideTeach();
            if (_run.Finished)
            {
                Audio.Sfx.Play(Audio.SfxKind.Success);
                RealAssets.Play(_pet, "happy", false);
                Confetti.Burst(App.Overlay.transform, 70, 2.4f);
            }
            else
            {
                RealAssets.Play(_pet, "idle", false);
                _bubble.Say(T("runner.out_bubble"), 2f);
            }
        }

        private void Results()
        {
            var res = _res; var xp = _xp; var factN = _factN;
            var theme = RunnerTheme.Current;

            var root = Modal(900f, out var box, closeOutside: false); root.GetComponent<ModalMark>().Back = () => App.Open(AppPage.Map);
            ModalTitle(box, T(_run.Finished ? "runner.finish_title" : "runner.out_title"));
            // toplanan + puan + XP
            var row = Ui.Rect(box, "Row", new Vector2(0.5f, 0.8f), new Vector2(860f, 110f));
            Ui.IconImage(row, _kit.GemIcon, new Vector2(0.12f, 0.5f), 96f);
            Ui.Label(row, "× " + _run.Gems, Th.Font(56), Th.Text, new Vector2(0.27f, 0.5f), new Vector2(200f, 100f), FontStyle.Bold);
            Ui.Label(row, T("mg.score", res.Score), Th.Font(48), Th.Text, new Vector2(0.55f, 0.5f), new Vector2(300f, 100f), FontStyle.Bold);
            Ui.Label(row, T("xp.gain", xp.Grant.Granted), Th.Font(56), Th.Primary, new Vector2(0.85f, 0.5f), new Vector2(260f, 100f), FontStyle.Bold);
            if (xp.Grant.CapReached || xp.Grant.Granted < xp.Grant.Requested)
                Ui.Label(box, T("mg.cap"), Th.Font(32), Th.SubtleText, new Vector2(0.5f, 0.69f), new Vector2(860f, 60f));
            else if (!_run.Finished)
                Ui.Label(box, T("runner.out_text"), Th.Font(34), Th.SubtleText, new Vector2(0.5f, 0.69f), new Vector2(860f, 60f));
            // bilgi kartı (kart bulunduysa "Kartta yazan")
            var card = Ui.Rect(box, "Fact", new Vector2(0.5f, 0.47f), new Vector2(840f, 240f));
            Page.Note(card, Page.Plain);
            if (_run.CardFound) Ui.IconImage(card, _kit.CardIcon, new Vector2(0.09f, 0.5f), 120f);
            var fx = _run.CardFound ? 0.56f : 0.5f;
            var fw = _run.CardFound ? 660f : 780f;
            Ui.Label(card, T(_run.CardFound ? "runner.fact_card" : "runner.fact_title"), Th.Font(34), GoldKit.CreamInk, new Vector2(fx, 0.8f), new Vector2(fw, 50f), FontStyle.Bold);
            var factText = T("runner." + theme + ".fact" + factN);
            var factLab = Ui.Label(card, factText, Th.Font(36), GoldKit.CreamInk, new Vector2(fx, 0.4f), new Vector2(fw, 150f));
            _factToSay = factText;
            VoiceButton.Attach(card, new Vector2(-10f, -6f)).SetText(factText);
            Ui.Button(box, Th, T("mg.again"), new Vector2(0.64f, 0.12f), new Vector2(450f, 116f), () =>
            {
                if (_taken) return; _taken = true;      // aynı karede ikinci parmak
                if (_reveal != null) { StopCoroutine(_reveal); _reveal = null; }      // kart açılışı silinen karta dokunmasın
                Audio.Voice.StopIf(_factToSay); Destroy(root.gameObject);
                App.RecordActivity("runner_retry");
                Reset(Environment.TickCount);
                Play();
            }, true, default, 48, false, GoldKit.RibbonGreenBot);
            Ui.Button(box, Th, T("mg.exit"), new Vector2(0.21f, 0.12f), new Vector2(290f, 96f), () => App.Open(AppPage.Map), false, default, 34, false);
            _taken = false; _reveal = StartCoroutine(CardReveal(card, _run.CardFound));
        }

        private string _factToSay;

        /// <summary>
        /// GB20-12d gösterişli kart açılışı (kullanıcı: "kart koleksiyonu güzel, sonda daha gösterişli"; benchmark Pokémon TCG Pocket ışık
        /// sızması, Hearthstone kart çevirme — şans/nadirlik yok, kart hep belli): kart ters gelir, yaylanarak iner, çevrilirken beyaz
        /// parlama + dönen ışınlar + yıldız kıvılcımları, başlık büyüyüp oturur, bilgi sesli okunur. Herhangi bir yere dokunmak beklemez.
        /// </summary>
        private System.Collections.IEnumerator CardReveal(RectTransform card, bool found)
        {
            var parent = card.parent;
            var rays = Ui.Rect(parent, "CardRays", card.anchorMin, new Vector2(1100f, 1100f), card.anchoredPosition);
            rays.SetSiblingIndex(card.GetSiblingIndex());
            var ri = rays.gameObject.AddComponent<RawImage>(); ri.texture = LevelUpCelebration.RaysTex(); ri.raycastTarget = false; ri.color = new Color(1f, 0.85f, 0.4f, 0f);
            var back = Ui.Fill(card, "Back");
            Page.Plaque(back);
            Ui.IconImage(back, found ? _kit.CardIcon : "ui_star", new Vector2(0.5f, 0.5f), 150f);
            var flash = Ui.Fill(card, "Flash");
            var fi = flash.gameObject.AddComponent<Image>(); fi.color = new Color(1f, 1f, 1f, 0f); fi.raycastTarget = false;
            card.localScale = new Vector3(1f, 1f, 1f) * 0.6f;
            // 1) yaylanarak iner (0,35 sn)
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                var k = 1f - (1f - t) * (1f - t);
                card.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k) * (1f + Mathf.Sin(t * Mathf.PI) * 0.06f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.35f);
            // 2) çevrilme: genişlik 1 → 0, yüz değişir, 0 → 1,08 → 1
            Audio.Sfx.Play(Audio.SfxKind.Chime);
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.14f) { card.localScale = new Vector3(1f - t, 1f, 1f); yield return null; }
            back.gameObject.SetActive(false);
            fi.color = new Color(1f, 1f, 1f, 0.85f);
            var sp = RectTransformUtility.WorldToScreenPoint(null, card.position);
            StarSparkles.Around(App.Overlay.transform, new Vector2(sp.x / Mathf.Max(1f, Screen.width), sp.y / Mathf.Max(1f, Screen.height)), new Vector2(0.22f, 0.16f), 14, 31, 1.6f);
            Audio.Haptics.Medium();
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
            {
                card.localScale = new Vector3(Mathf.Lerp(0f, 1.08f, t), Mathf.Lerp(1f, 1.08f, t), 1f);
                yield return null;
            }
            // 3) parlama söner, ışınlar döner, kart yerine oturur; bilgi okunur
            if (!string.IsNullOrEmpty(_factToSay)) Audio.Voice.Say(_factToSay);
            for (var t = 0f; t < 2.6f; t += Time.unscaledDeltaTime)
            {
                if (card == null) yield break;
                fi.color = new Color(1f, 1f, 1f, Mathf.Max(0f, 0.85f - t * 2.8f));
                card.localScale = Vector3.one * (t < 0.25f ? Mathf.Lerp(1.08f, 1f, t / 0.25f) : 1f);
                ri.color = new Color(1f, 0.85f, 0.4f, Mathf.Clamp01(t / 0.3f) * 0.38f * Mathf.Clamp01((2.6f - t) / 0.8f));
                rays.localRotation = Quaternion.Euler(0f, 0f, -t * 25f);
                yield return null;
            }
            if (rays != null) Destroy(rays.gameObject);
        }

        // ------------------------------------------------------------ dokunma

        private RunAction ReadInput()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) return RunAction.Left;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) return RunAction.Right;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) return RunAction.Jump;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) return RunAction.Slide;
            var thresh = Mathf.Max(24f, Screen.height * 0.045f);
            var act = RunAction.None;
            if (Input.touchCount > 0)
            {
                _lastTouch = Time.unscaledTime;
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    switch (t.phase)
                    {
                        case TouchPhase.Began:
                            if (OverUi(t.fingerId)) break;
                            _press[t.fingerId] = t.position; _swiped.Remove(t.fingerId);
                            break;
                        case TouchPhase.Moved:
                        case TouchPhase.Stationary:
                            if (_press.TryGetValue(t.fingerId, out var p0) && !_swiped.Contains(t.fingerId) && (t.position - p0).magnitude > thresh)
                            { act = Dir(t.position - p0); _swiped.Add(t.fingerId); }
                            break;
                        case TouchPhase.Canceled:      // sistem kesti (bildirim, hareket): zıplama sayılmaz
                            _press.Remove(t.fingerId); _swiped.Remove(t.fingerId);
                            break;
                        default:
                            if (_press.TryGetValue(t.fingerId, out var p1) && !_swiped.Contains(t.fingerId))
                                act = (t.position - p1).magnitude > thresh ? Dir(t.position - p1) : RunAction.Jump;
                            _press.Remove(t.fingerId); _swiped.Remove(t.fingerId);
                            break;
                    }
                }
                return act;
            }
            if (Time.unscaledTime - _lastTouch < 0.6f) return RunAction.None;   // dokunmanın taklit fare olayları
            if (Input.GetMouseButtonDown(0) && !OverUi(-1)) { _mouseDown = true; _mouseSwiped = false; _mousePress = Input.mousePosition; }
            if (_mouseDown)
            {
                var d = (Vector2)Input.mousePosition - _mousePress;
                if (!_mouseSwiped && d.magnitude > thresh) { _mouseSwiped = true; act = Dir(d); }
                if (Input.GetMouseButtonUp(0)) { if (!_mouseSwiped) act = RunAction.Jump; _mouseDown = false; }
            }
            return act;
        }

        private static bool OverUi(int pointer) =>
            EventSystem.current != null && (pointer >= 0 ? EventSystem.current.IsPointerOverGameObject(pointer) : EventSystem.current.IsPointerOverGameObject());

        private static RunAction Dir(Vector2 d) =>
            Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x < 0f ? RunAction.Left : RunAction.Right) : (d.y > 0f ? RunAction.Jump : RunAction.Slide);

        /// <summary>Otomatik koşucu (çekimler): sıradaki engel sırasına göre şerit seçer, zamanında zıplar/kayar.</summary>
        private RunAction Bot()
        {
            var next = NextRow(out var row);
            if (row == null) return RunAction.None;
            var d = next - _run.Z;
            var full = row.FirstOrDefault(o => o.Lane == -1);
            if (row.Count == 1 && full.Lane == -1)
            {
                if (full.Kind == Hazard.Low && !_run.Jumping && d < _run.Speed * 0.25f + 0.6f) return RunAction.Jump;
                if (full.Kind == Hazard.High && !_run.Sliding && d < _run.Speed * 0.35f + 0.6f) return RunAction.Slide;
                return RunAction.None;
            }
            var blocked = new HashSet<int>(row.Select(o => o.Lane));
            if (!blocked.Contains(_run.TargetLane)) return RunAction.None;
            var best = Enumerable.Range(0, RunnerCourse.Lanes).Where(l => !blocked.Contains(l)).OrderBy(l => Math.Abs(l - _run.TargetLane)).First();
            return best < _run.TargetLane ? RunAction.Left : RunAction.Right;
        }

        private readonly List<Obstacle> _row = new List<Obstacle>(); private readonly List<int> _gone = new List<int>();
        private float NextRow(out List<Obstacle> row)
        {
            row = null; var z = float.MaxValue; _row.Clear();
            foreach (var o in _course.Obstacles)
            {
                if (row == null) { if (o.Z + RunnerRun.Depth <= _run.Z) continue; z = o.Z; row = _row; }
                if (Mathf.Abs(o.Z - z) < 0.1f) _row.Add(o); else if (o.Z > z + 0.1f) break;
            }
            return z;
        }

        // ------------------------------------------------------------ öğretici

        /// <summary>
        /// İlk iki koşu: her engel türünün ilk örneğine ~1 sn kala zaman yavaşlar, engelin önünde durur ve el doğru kaydırmayı
        /// gösterir; doğru hareket gelince zaman normale döner (durma mesafesi hareketin yetişeceği kadar: şerit 0,32 sn, zıplama 0,16 sn).
        /// </summary>
        private void Teach(ref RunAction act, ref float simDt)
        {
            _slowmo = 1f;
            if (!_tutorial || DebugAuto) return;
            var z = NextRow(out var row);
            if (row == null) { HideTeach(); return; }
            var d = z - _run.Z;
            var full = row.Count == 1 && row[0].Lane == -1;
            var key = full ? row[0].Kind.ToString() : "Block";
            bool Needed() => full ? (row[0].Kind == Hazard.Low ? !_run.Jumping : !_run.Sliding) : row.Any(o => o.Lane == _run.TargetLane);
            if (_teach == null && !_teachBlock)
            {
                // zıplama ve kayma 0,75 sn sürer: el daha erken çıkarsa doğru hareketi hemen yapan çocuk engelden önce yere iniyordu
                if (_taught.Contains(key) || !Needed() || d > (full ? RunnerRun.Depth + _run.Speed * 0.4f : _run.Speed * 1.05f)) return;
                _taught.Add(key);
                if (full) _teach = row[0].Kind; else _teachBlock = true;
                ShowTeach(full ? row[0].Kind : Hazard.Block, row);
            }
            // öğretirken hareket hemen işlenir (zaman donmuşken de şerit/zıplama/kayma başlasın)
            if (act != RunAction.None) { Apply(act); act = RunAction.None; }
            if (!Needed() || d < 0.4f) { HideTeach(); return; }
            var stop = RunnerRun.Depth + _run.Speed * (full ? 0.18f : 0.32f);
            _slowmo = d < stop ? 0f : 0.2f;
            simDt *= _slowmo;
        }

        /// <summary>Öğretici donmuşken hareketi hemen işle (Step dt = 0 iken de şerit/zıplama/kayma başlasın).</summary>
        private void Apply(RunAction act) => _run.Step(0.0001f, act);

        private void ShowTeach(Hazard kind, List<Obstacle> row)
        {
            string key; Vector2 dir;
            switch (kind)
            {
                case Hazard.Low: key = "runner.teach_jump"; dir = Vector2.up; break;
                case Hazard.High: key = "runner.teach_slide"; dir = Vector2.down; break;
                default:
                    key = "runner.teach_lane";
                    var free = Enumerable.Range(0, RunnerCourse.Lanes).Where(l => row.All(o => o.Lane != l)).OrderBy(l => Math.Abs(l - _run.TargetLane)).First();
                    dir = free < _run.TargetLane ? Vector2.left : Vector2.right;
                    break;
            }
            _bubble.Say(T(key), 4f);
            if (_hand != null) Destroy(_hand.gameObject);
            _hand = Ui.IconImage(_hud, "ui_hand", new Vector2(0.5f, 0.42f), 150f);
            if (_hand != null) { var sw = _hand.gameObject.AddComponent<SwipeHint>(); sw.Dir = dir; }
        }

        private void HideTeach()
        {
            _teach = null; _teachBlock = false;
            if (_hand != null) { Destroy(_hand.gameObject); _hand = null; }
        }

        // ------------------------------------------------------------ arayüz

        private void BuildHud()
        {
            _hud = Ui.Fill(Root, "Hud");
            // sol üst: toplanan sayısı + canlar
            _gemText = GoldKit.CurrencyPill(_hud, _kit.GemIcon, new Vector2(0f, 1f), new Vector2(150f * GoldKit.K * 0.5f + 40f, -70f));
            _gemText.text = "0";
            _hearts.Clear();
            for (var i = 0; i < _course.Config.Hearts; i++)
            {
                var h = Ui.IconImage(_hud, "ui_heart", new Vector2(0f, 1f), 62f, new Vector2(64f + i * 66f, -150f));
                if (h != null) _hearts.Add(h.GetComponent<Image>());
            }
            // üst orta: yol çubuğu → kapı
            // Moyo Oyun 2 (iPad 4:3'te müzik düğmesi çubuğun üstündeydi): müzik kapat düğmesinin hemen soluna alındı; çubuk soldaki
            // sayaç ile sağdaki düğmeler arasına sığacak genişlikte ve o aralıkta ortalanır (genişlik ekrana göre, tek cihaza göre değil)
            var wayL = 40f + 150f * GoldKit.K + 28f;                                   // sayaç hapının sağı
            var wayR = Width + MusicButton.NextToClose - 46f - 24f - 64f;             // müzik düğmesinin solu − yol sonu simgesinin taşması
            var wayW = Mathf.Max(260f, Mathf.Min(Mathf.Min(760f, Width * 0.42f), wayR - wayL));
            var wayX = Mathf.Clamp(Width * 0.5f, wayL + wayW * 0.5f, Mathf.Max(wayL + wayW * 0.5f, wayR - wayW * 0.5f)) - Width * 0.5f;
            var barRt = Ui.Rect(_hud, "Way", new Vector2(0.5f, 1f), new Vector2(wayW, 44f), new Vector2(wayX, -64f));
            var inner = GoldKit.RimCapsule(barRt, Theme.Hex("#5B3A1A"), Theme.Hex("#3C250F"));
            _bar = Ui.Bar(inner, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0f, 0f, 0f, 0f), Theme.Hex("#FFC83D"), 18f);
            Ui.Stretch(_bar.transform.parent as RectTransform);
            // yolun sonu: Dünya simgesi (yoksa kupa)
            if (!(_kit.Space && Ui.IconImage(barRt, "ui_earth", new Vector2(1f, 0.5f), 84f, new Vector2(20f, 2f)) != null))
                Ui.IconImage(barRt, "ui_trophy", new Vector2(1f, 0.5f), 78f, new Vector2(18f, 4f));
            BuildSpeedLines();
            CloseButton(_hud, () => App.Open(AppPage.Map));
            MusicButton.Place(MusicButton.NextToClose);
            _bigText = Ui.Label(_hud, "", Th.Font(200), Color.white, new Vector2(0.5f, 0.58f), new Vector2(900f, 260f), FontStyle.Bold);
            var o = _bigText.gameObject.AddComponent<Outline>(); o.effectColor = GoldKit.RibbonBlueInk; o.effectDistance = new Vector2(5f, -5f);
            _bubble = Bubble();
            UpdateHud();
        }

        private void UpdateHud()
        {
            if (_bar != null) Ui.SetBar(_bar, _run.Progress);
            if (_gemText != null) _gemText.text = _run.Gems.ToString();
            for (var i = 0; i < _hearts.Count; i++)
                if (_hearts[i] != null) _hearts[i].color = i < _run.Hearts ? Color.white : new Color(0.35f, 0.35f, 0.4f, 0.55f);
        }

        // ------------------------------------------------------------ dünya

        /// <summary>
        /// Dünya kiti (RunnerTheme.Current): Env/ model adları + simgeler. Uzay (kullanıcı kararları 25 Ekim 2026): Ay yüzeyinde düz yürüyüş
        /// yolu + ortada krater köprüsü, ufukta koştukça büyüyen Dünya, kaçan kuyrukluyıldız, kristal, gezegen kartı, istasyon kapısı
        /// (art/code3d/runner, rs_*). Mısır: rn_* (sonraki dünya).
        /// Model yoksa aynı ölçüde basit kutularla çizilir.
        /// </summary>
        private sealed class Kit
        {
            public string Floor, Wall, Block, Block2, Low, High, Gem, Card, Lead, Gate, GemIcon, CardIcon;
            public bool Space;
        }

        private static readonly Kit SpaceKit = new Kit
        {
            Floor = "rs_floor", Wall = "rs_wall", Block = "rs_block", Block2 = "rs_block2", Low = "rs_low", High = "rs_high",
            Gem = "rs_crystal", Card = "rs_card", Lead = "rs_comet", Gate = "rs_gate", GemIcon = "ui_crystal", CardIcon = "ui_card", Space = true,
        };

        private static readonly Kit EgyptKit = new Kit
        {
            Floor = "rn_floor", Wall = "rn_wall", Block = "rn_block", Block2 = "rn_block2", Low = "rn_low", High = "rn_high",
            Gem = "rn_scarab", Card = "rn_scroll", Lead = "rn_scarab", Gate = "rn_gate", GemIcon = "ui_scarab", CardIcon = "ui_scroll",
        };

        private static Kit _kit => RunnerTheme.Current == RunnerTheme.Egypt ? EgyptKit : SpaceKit;
        private string WallLeft => _kit.Wall + "_l";

        private Transform _sky;   // gök cisimleri + yıldızlar: kamerayla birlikte ilerler (hiç yaklaşmaz)
        private Transform _earth; private Vector3 _earthScale;
        private MoonField _field;   // Ay zemininin yakın ayrıntısı (çakıl, kaya, küçük krater, toz, iz, kristal kırıntısı)
        private Color _ambSky, _ambEq, _ambGround;
        private readonly List<(Light L, Quaternion Rot, Color Col, float Int)> _lights = new List<(Light, Quaternion, Color, float)>();

        // Ay arazisi: 40 m'lik parçalar (a/b sırayla), parkurun ~%48'inde 80 m'lik krater köprüsü (yol düz kalır, altı krater)
        public const float GroundTile = 40f, CraterLen = 80f;
        private float _craterFrom = -1f, _craterTo = -1f;
        private bool InCrater(float z, float pad = 0f) => z > _craterFrom - pad && z < _craterTo + pad;

        private bool _real;      // gerçek uzay (26 Aralık 2026): siyah gök, Ay toprağı, resimden Dünya

        private void BuildWorld()
        {
            if (_kit.Space) { Nature.Begin(App.Stage); _real = Nature.On; }
            _world = new GameObject("RunnerWorld").transform;
            _world.position = Origin;
            _far = new GameObject("Far").transform;     // uzak sırtlar: çok yavaş yaklaşır (derinlik)
            _far.SetParent(_world, false);
            _sky = new GameObject("Sky").transform;     // Dünya, gezegen, yıldızlar
            _sky.SetParent(_world, false);
            // taban düzlemi: arazi parçalarının dışında (|x| > 70) ufka kadar Ay zemini / kum; ortası açık (krater görünsün)
            _ground = new GameObject("Ground").transform;
            _ground.SetParent(_world, false);
            var baseMat = Mat(Theme.Hex(_kit.Space ? "#8C86AD" : "#E9C887"), 0.06f);
            if (_real) { var ay = Shader.Find("Pofi/Moon"); if (ay != null) { baseMat = new Material(ay); baseMat.SetColor("_BaseColor", new Color(0.47f, 0.455f, 0.43f)); _owned.Add(baseMat); } }
            for (var s = -1; s <= 1; s += 2)
            {
                var pl = GameObject.CreatePrimitive(PrimitiveType.Plane).transform;
                Destroy(pl.GetComponent<Collider>());
                pl.SetParent(_ground, false);
                pl.localScale = new Vector3(_kit.Space ? 30f : 35f, 1f, 70f);
                pl.localPosition = new Vector3(_kit.Space ? s * 219f : s * 175f, _kit.Space ? -0.4f : -0.03f, 0f);
                var pr = pl.GetComponent<Renderer>(); pr.sharedMaterial = baseMat; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (!_kit.Space)
            {
                var mid = GameObject.CreatePrimitive(PrimitiveType.Plane).transform;   // Mısır: ortası da kum
                Destroy(mid.GetComponent<Collider>());
                mid.SetParent(_ground, false); mid.localScale = new Vector3(20f, 1f, 70f); mid.localPosition = new Vector3(0f, -0.03f, 0f);
                var mr = mid.GetComponent<Renderer>(); mr.sharedMaterial = baseMat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (_kit.Space)
            {
                BuildMoonSky();
                _field = new GameObject("MoonField").AddComponent<MoonField>();
                _field.transform.SetParent(_world, false);
                _field.Init(1e9f);
            }
            else BuildDesertFar();
            // kaçan rehber (kuyrukluyıldız / altın skarabe)
            _lead = MakeLead();
            _lead.SetParent(_world, false);
        }

        private void FarProp(Transform parent, string name, Vector3 pos, float yaw, Func<Transform> fallback)
        {
            var t = RealAssets.EnvScaled(name, parent, 1f, yaw) ?? fallback();
            t.SetParent(parent, false);
            t.localPosition = pos;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>
        /// Ay gecesi gibi koyu, yıldızlı gök (ufukta mor-lacivert, bulut yok) + derinlik katmanları: yakında arazi ve süsler (akış),
        /// ortada krater kenarları, uzakta açık-mavimsi sırtlar (çok yavaş yaklaşır), gökte koştukça büyüyen Dünya ve küçük halkalı
        /// gezegen. Işık: alçak güneş (≈24°, soldan) → uzun gölgeler (lamba direklerinin gölgesi yolu ritimle keser: hız hissi);
        /// Dünya yönünden serin mavi kenar ışığı. Ortam ışığı serin; hepsi çıkışta geri alınır.
        /// </summary>
        private void BuildMoonSky()
        {
            _ambSky = RenderSettings.ambientSkyColor; _ambEq = RenderSettings.ambientEquatorColor; _ambGround = RenderSettings.ambientGroundColor;
            if (!_real) App.Stage.SetSkyTones(Theme.Hex("#06081C"), Theme.Hex("#141842"), Theme.Hex("#3E3576"), Theme.Hex("#2A2552"), 0f, 0f);
            Nature.Space(new Vector3(0.147f, 0.09f, 0.985f));
            RenderSettings.ambientSkyColor = Theme.Hex("#8E95CC");
            RenderSettings.ambientEquatorColor = Theme.Hex("#ABA0CC");
            RenderSettings.ambientGroundColor = Theme.Hex("#726B94");
            foreach (var l in App.Stage.GetComponentsInChildren<Light>())
            {
                _lights.Add((l, l.transform.rotation, l.color, l.intensity));
                if (l.name == "Sun") { l.transform.rotation = Quaternion.Euler(24f, 68f, 0f); l.color = new Color(1f, 0.96f, 0.9f); l.intensity = _real ? 1.3f : 1.4f; }
                else if (l.name == "Rim") { l.transform.rotation = Quaternion.Euler(14f, 200f, 0f); l.color = new Color(0.55f, 0.72f, 1f); l.intensity = _real ? 0f : 0.6f; }
            }
            var rng = new System.Random(7);
            // yıldızlar: ufkun üstünde, önde ve iki yanda
            for (var i = 0; !_real && i < 160; i++)
            {
                var az = ((float)rng.NextDouble() * 2f - 1f) * 100f * Mathf.Deg2Rad;
                var el = Mathf.Lerp(3f, 70f, Mathf.Pow((float)rng.NextDouble(), 0.85f)) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                var warm = rng.NextDouble() < 0.25;
                var star = GainFx.Glow(_sky, warm ? new Color(1f, 0.92f, 0.7f) : new Color(0.85f, 0.92f, 1f), 0.9f, false);
                star.localPosition = dir * 700f;
                star.localScale = Vector3.one * Mathf.Lerp(3.5f, 11f, (float)rng.NextDouble() * (float)rng.NextDouble());
            }
            // soluk bulutsu: gök tek renk kalmasın
            string[] neb = { "#7A4FD8", "#3A8FD0", "#C25AA8" };
            for (var i = 0; !_real && i < 3; i++)
            {
                var n = GainFx.Glow(_sky, Theme.Hex(neb[i]), 0.14f, false);
                n.localPosition = new Vector3(Mathf.Lerp(-420f, 420f, i / 2f), Mathf.Lerp(150f, 260f, (float)rng.NextDouble()), 760f);
                n.localScale = Vector3.one * Mathf.Lerp(260f, 380f, (float)rng.NextDouble());
            }
            // Dünya (sağ önde, ufkun biraz üstünde; koştukça büyür) ve küçük halkalı gezegen (sol üst)
            _earth = _real ? RealEarth() : null;
            if (_earth == null)
            {
                FarProp(_sky, "rs_earth", new Vector3(95f, 36f, 640f), -20f, () => Planet(20f, "#3E8EE0", "#5BC27A", false));
                _earth = _sky.GetChild(_sky.childCount - 1);
                _earth.localScale *= 2f;
            }
            _earthScale = _earth.localScale;
            if (!_real) FarProp(_sky, "rs_planet", new Vector3(-280f, 160f, 660f), 25f, () => Planet(14f, "#F2B36B", "#E88A5A", true));
            // uzak sırtlar (krater duvarları / dağlar): açık-mavimsi, yavaş yaklaşır
            for (var i = 0; i < 6; i++)
            {
                var side = i % 2 == 0 ? -1f : 1f;
                var x = side * Mathf.Lerp(70f, 240f, (float)rng.NextDouble());
                FarProp(_far, "rs_ridge", new Vector3(x, -1.5f, Mathf.Lerp(230f, 480f, (float)rng.NextDouble())), (float)rng.NextDouble() * 40f - 20f,
                    () => Hill(Mathf.Lerp(140f, 220f, (float)rng.NextDouble()), Mathf.Lerp(22f, 38f, (float)rng.NextDouble()), "#8F8DC4"));
            }
        }

        /// <summary>Resimden Dünya: ışığı koşudaki güneşin yönünden (Resources/Nature/dunya; art/gercekci/pisir/ay.py). Kenarındaki ince hava ve gece yarısı resmin içinde.</summary>
        private Transform RealEarth()
        {
            var sh = Shader.Find("Pofi/Globe"); var tex = Resources.Load<Texture2D>("Nature/dunya"); if (sh == null || tex == null) return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); go.name = "Earth"; Destroy(go.GetComponent<Collider>());
            var m = new Material(sh); m.SetTexture("_BaseMap", tex); _owned.Add(m);
            var mr = go.GetComponent<Renderer>(); mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.transform.SetParent(_sky, false); go.transform.localPosition = new Vector3(104f, 70f, 640f); go.transform.localScale = Vector3.one * (96f / 0.905f);
            return go.transform;
        }

        private void BuildDesertFar()
        {
            FarProp(_far, "rn_pyramid", new Vector3(-95f, -0.2f, 230f), 20f, () => Pyramid(60f, 40f));
            FarProp(_far, "rn_pyramid", new Vector3(140f, -0.2f, 330f), -15f, () => Pyramid(70f, 46f));
            FarProp(_far, "rn_pyramid", new Vector3(-230f, -0.2f, 420f), 40f, () => Pyramid(50f, 32f));
            FarProp(_far, "rn_dune", new Vector3(60f, -0.3f, 160f), 0f, () => Hill(30f, 4f));
            FarProp(_far, "rn_dune", new Vector3(-70f, -0.3f, 190f), 70f, () => Hill(30f, 4f));
        }

        /// <summary>Koşuda Okti her zaman yetişkin evresiyle (kullanıcı, 25 Ekim 2026); adadaki evresi değişmez.</summary>
        private const GrowthStage RunStage = GrowthStage.Yetiskin;
        /// <summary>
        /// Karakter 1,75 m (adadaki 1,17 büyütmesi yok): ayakta kirişe çarpar (1,15 m). Kayarken çömelip topukları üstünde geriye yatar;
        /// başın tepesi ≈ 1,05 m'ye iner (24 Aralık 2026, beş karakterin çömelme klibinin dibi boyun %78–82'si).
        /// </summary>
        private const float RunScale = 1f;
        // zıplama klibinde havada geçen bölüm karakterin kendi dosyasından (PetFace.Track.Jump); çömelme 1,0 sn'de en dipte
        private float _jumpFrom = 0.4f, _jumpTo = 0.8f; private const float SquatFrom = 0.45f, SquatLow = 1f, SlideLean = 58f;

        private void BuildPet()
        {
            var def = App.Data.Pet(App.State.PetId);
            _holder = new GameObject("RunnerPet").transform;
            _holder.SetParent(_world, false);
            _petScale = RunScale;
            if (def != null)
            {
                _pet = PetModels.Build(def, _holder, RunStage);
                var track = PetFace.Track(RealAssets.StageModel(def.Id, RunStage));
                if (track?.Jump != null && track.Jump.Length > 1 && track.Jump[1] > track.Jump[0]) { _jumpFrom = track.Jump[0]; _jumpTo = track.Jump[1]; }
                WearSuit();   // koşuda seçili uzay takımı
            }
            _holder.localScale = Vector3.one * _petScale;
            _holder.localRotation = Quaternion.Euler(0f, 180f, 0f);   // model kameraya (−Z) bakar; koşu +Z
            _petRenderers = _holder.GetComponentsInChildren<Renderer>();
            _anim = _pet != null ? _pet.GetComponentInChildren<Animation>() : null;
            if (_anim != null)
            {
                if (_anim.GetClip("jump") != null) _anim["jump"].wrapMode = WrapMode.ClampForever;
                if (_anim.GetClip("squat") != null) _anim["squat"].wrapMode = WrapMode.ClampForever;
            }
        }

        /// <summary>Klibi verilen andan, verilen hızla oynat (yoksa false).</summary>
        private bool PlayFrom(string clip, float from, float speed, float fade = 0.08f)
        {
            if (_anim == null || _anim.GetClip(clip) == null) return false;
            _anim.CrossFade(clip, fade);
            _anim[clip].time = from;
            _anim[clip].speed = speed;
            return true;
        }

        private void RunClip(float fade = 0.14f)
        {
            if (_anim != null && _anim.GetClip("run") != null) _anim.CrossFade("run", fade);
        }

        /// <summary>
        /// Okti'nin bedeni eylemi gösterir (kullanıcı: "koşma, sağa sola geçme, zıplama ve eğilme el, ayak ve bedende gözle görülsün"):
        /// koşu klibi tam salınımla ve hıza göre; zıplamada yetişkin zıplama klibinin havalanma–iniş bölümü; kaymada çömelme klibi
        /// dibe iner ve orada durur, gövde öne eğilir; şerit değiştirirken gidilen yöne döner, yatar ve küçük bir sıçrama yapar;
        /// çarpınca geriye sendeler.
        /// </summary>
        private void PlacePet(float dt)
        {
            var x = (_run.LaneX - 1f) * LaneW;
            // şerit değişimi başladı: küçük yan sıçrama
            if (_run.TargetLane != _lastLane) { _hop = 0.24f; _lastLane = _run.TargetLane; }
            if (_hop > 0f) _hop = Mathf.Max(0f, _hop - dt);
            var hopY = _hop > 0f ? Mathf.Sin((1f - _hop / 0.24f) * Mathf.PI) * 0.22f : 0f;
            if (_stumble > 0f) _stumble = Mathf.Max(0f, _stumble - dt);
            var lean = (_run.TargetLane - _run.LaneX) * 26f;
            // kayma: çömelir, geriye yatıp topukları üstünde kayar (baş kirişin altına iner)
            _slide = Mathf.MoveTowards(_slide, _run.Sliding ? 1f : 0f, dt * 7f);
            var pitch = _slide > 0f ? Mathf.SmoothStep(-4f, SlideLean, _slide) : _stumble > 0f ? Mathf.Sin(_stumble / 0.45f * Mathf.PI) * 14f : -4f;   // koşarken hafif öne eğik
            _holder.localPosition = new Vector3(x, _run.Height + (_run.Jumping ? 0f : hopY) , _run.Z + 0.45f * _slide);
            _holder.localRotation = Quaternion.Euler(pitch, 180f + lean, lean * 0.6f);   // gittiği yöne döner ve yatar
            var sq = _run.Jumping ? new Vector3(0.97f, 1.04f, 0.97f) : _run.Sliding ? new Vector3(1.03f, 0.94f, 1.03f) : Vector3.one;
            _holder.localScale = Vector3.Lerp(_holder.localScale, sq * _petScale, dt <= 0f ? 1f : Mathf.Min(1f, dt * 14f));
            // klipler: zıplama / çömelme / koşu
            if (!_run.Over)
            {
                if (_run.Jumping && !_wasJumping && !PlayFrom("jump", _jumpFrom, (_jumpTo - _jumpFrom) / RunnerRun.JumpTime)) RunClip();
                if (_run.Sliding && !_wasSliding) PlayFrom("squat", SquatFrom, 2.6f);
                if ((!_run.Jumping && _wasJumping && !_run.Sliding) || (!_run.Sliding && _wasSliding && !_run.Jumping)) RunClip();
            }
            if (_anim != null && _run.Sliding && _anim.GetClip("squat") != null && _anim["squat"].time >= SquatLow) _anim["squat"].speed = 0f;   // dipte dur
            if (!_run.Jumping && _wasJumping && !_run.Over) for (var i = 0; i < 4; i++) Puff(new Vector3((i - 1.5f) * 0.3f, 0.05f, -0.2f), 1.6f);   // iniş tozu
            _wasJumping = _run.Jumping; _wasSliding = _run.Sliding;
            if (_anim != null && _anim.GetClip("run") != null) _anim["run"].speed = Mathf.Clamp(_run.Speed / 8.5f, 0.85f, 1.6f) * Mathf.Max(0.15f, _slowmo);
            // çarpınca dokunulmazlık süresince yanıp söner
            var vis = !_run.Invuln || Mathf.Repeat(Time.time * 10f, 1f) > 0.35f;
            foreach (var r in _petRenderers) if (r != null) r.enabled = vis;
            if (_ground != null) _ground.localPosition = new Vector3(0f, -0.03f, _run.Z + 120f);
            if (_far != null) _far.localPosition = new Vector3(0f, 0f, _run.Z * 0.93f);
            if (_sky != null) _sky.localPosition = new Vector3(0f, 0f, _run.Z);
            // Dünya'ya ulaşma hissi: koştukça büyür ve biraz alçalır (varışta kapının arkasında ekranın büyük kısmını kaplar)
            if (_earth != null)
            {
                var pr = Mathf.Pow(_run.Progress, 1.25f);
                _earth.localScale = _earthScale * Mathf.Lerp(1f, 2.6f, pr);
                _earth.localPosition = _real ? new Vector3(Mathf.Lerp(104f, 40f, pr), Mathf.Lerp(70f, 62f, pr), 640f) : new Vector3(Mathf.Lerp(95f, 40f, pr), Mathf.Lerp(36f, 30f, pr), 640f);
            }
            Dust(dt);
            _lastHeight = _run.Height;
        }

        /// <summary>Ay tozu: koşarken her adımda ayağın dibinden küçük bir toz bulutu kalkar, büyüyüp söner (dünyada kalır: geride akar).</summary>
        private void Dust(float dt)
        {
            for (var i = 0; i < _puffs.Length; i++)
            {
                var pf = _puffs[i];
                if (pf == null || !pf.gameObject.activeSelf) continue;
                _puffAge[i] += dt;
                var a = _puffAge[i] / 0.55f;
                if (a >= 1f) { pf.gameObject.SetActive(false); continue; }
                var k = _puffBig[i] ? 1.6f : 1f;
                pf.localScale = Vector3.one * k * (0.3f + 0.9f * a) * (1f - a * a);
                pf.localPosition += Vector3.up * dt * 0.5f;
            }
            if (!_kit.Space || !_playing || _run.Over || _run.Jumping || _slowmo < 0.5f) return;
            var anim = _anim != null && _anim.GetClip("run") != null ? _anim["run"].speed : 1f;
            _stepT += dt * anim;
            if (_stepT < 0.31f) return;   // yetişkin koşu klibi 0,62 sn: iki adım
            _stepT = 0f;
            Puff(new Vector3((_puffNext % 2 == 0 ? -0.22f : 0.22f), 0.04f, -0.15f), 1f);
        }

        private void Puff(Vector3 offset, float size)
        {
            if (!_kit.Space) return;
            var i = _puffNext++ % _puffs.Length;
            if (_puffs[i] == null)
            {
                _puffs[i] = GainFx.Glow(_world, _real ? new Color(0.80f, 0.77f, 0.72f) : new Color(0.86f, 0.83f, 0.96f), _real ? 0.34f : 0.55f, false);
            }
            var pf = _puffs[i];
            _puffBig[i] = size > 1.2f;
            pf.gameObject.SetActive(true);
            pf.localPosition = _holder.localPosition + new Vector3(offset.x, offset.y - _run.Height, offset.z);
            pf.localScale = Vector3.one * 0.3f;
            _puffAge[i] = 0f;
        }

        /// <summary>Hız çizgileri: en yüksek hızın son çeyreğinde ekran kenarlarında hafif beyaz çizgiler (merkezden dışa akar).</summary>
        private void BuildSpeedLines()
        {
            _lines = Ui.Fill(_hud, "SpeedLines");
            _lines.SetAsFirstSibling();
            var rng = new System.Random(3);
            for (var i = 0; i < 14; i++)
            {
                var rt = Ui.Rect(_lines, "l", new Vector2(0.5f, 0.55f), new Vector2(150f, 5f));
                var img = rt.gameObject.AddComponent<Image>(); img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, 0f);
                var ln = rt.gameObject.AddComponent<SpeedLine>();
                // yalnız iki yanda (üst gösterge ve alttaki Okti'nin üstüne gelmez)
                var sd = i % 2 == 0 ? -1f : 1f;
                ln.Angle = (sd > 0 ? 0f : 180f) + (float)(rng.NextDouble() * 2 - 1) * 32f;
                ln.Phase = (float)rng.NextDouble();
            }
        }

        private void Cam(float dt, bool snap)
        {
            var px = (_run.LaneX - 1f) * LaneW;
            _camX = snap ? px * 0.6f : Mathf.Lerp(_camX, px * 0.6f, Mathf.Min(1f, dt * 5f));
            var aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            // hız hissi: hız arttıkça görüş biraz genişler (+7°), koşu adımıyla kamera çok hafif sallanır
            _speedNorm = Mathf.Clamp01((_run.Speed - _course.Config.StartSpeed) / Mathf.Max(0.1f, _course.Config.MaxSpeed - _course.Config.StartSpeed));
            var fov = (aspect < 1.5f ? 62f : 54f) + 7f * _speedNorm;   // iPad (4:3): üç şerit sığsın
            if (_playing && !_run.Over && _countdown <= 0f) _bob += dt * _run.Speed * 1.15f;
            // kamera yakın (25 Ekim, çekim denetimi: 6,9 m'de yetişkin Okti ekran boyunun %14'üydü, hareketleri seçilmiyordu → ~%20)
            var y = 2.75f + _lastHeight * 0.35f + Mathf.Sin(_bob) * 0.035f;
            var pos = Origin + new Vector3(_camX, y, _run.Z - 5.3f);
            var look = Origin + new Vector3(_camX * 0.75f, 1.25f + _lastHeight * 0.25f, _run.Z + 7f);
            if (_shake > 0f)
            {
                _shake = Mathf.Max(0f, _shake - dt);
                pos += new Vector3(Mathf.Sin(Time.time * 61f), Mathf.Sin(Time.time * 47f), 0f) * _shake * 0.25f;
            }
            var cam = App.Stage.Camera;
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
            cam.fieldOfView = snap ? fov : Mathf.Lerp(cam.fieldOfView, fov, Mathf.Min(1f, dt * 3f));
            SpeedLine.Strength = _playing && !_run.Over && _countdown <= 0f ? Mathf.Clamp01((_speedNorm - 0.7f) / 0.3f) * 0.22f : 0f;
        }

        /// <summary>Kaçan rehber (kuyrukluyıldız): Okti'nin ~11 m önünde, hafif salınarak uçar; varışta kapıdan geçip gider.</summary>
        private void Lead(float dt)
        {
            var t = Time.time;
            var z = _run.Z + 9f;
            if (_run.Finished) z = Mathf.Max(_lead.localPosition.z + dt * 14f, z);
            _lead.localPosition = new Vector3(Mathf.Sin(t * 1.3f) * 1.4f, 2.7f + Mathf.Sin(t * 3.1f) * 0.25f, z);
            // kuyruk geriye (oyuncuya) bakar: model önü +Y/Blender → koşu yönü; hafif yalpalar
            _lead.localRotation = Quaternion.Euler(-6f, Mathf.Cos(t * 1.3f) * 14f, Mathf.Sin(t * 2.2f) * 8f);
        }

        /// <summary>Önde eksik olanları kur, arkada kalanları havuza döndür.</summary>
        private void Stream()
        {
            var z = _run.Z;
            var k = _kit;
            // yol + yan korkuluklar (10 m'lik parçalar)
            while (_spawnTile * Tile < z + Ahead && _spawnTile * Tile < _course.Config.Goal + 60f)
            {
                var tz = _spawnTile * Tile + Tile / 2f;
                Live(k.Floor, () => Floor(), new Vector3(0f, 0f, tz), 0f, tz + Tile / 2f);
                Live(k.Wall, () => Wall(), new Vector3(0f, 0f, tz), 0f, tz + Tile / 2f);
                var left = Live(WallLeft, () => Wall(), new Vector3(0f, 0f, tz), 0f, tz + Tile / 2f);
                left.localScale = new Vector3(-Mathf.Abs(left.localScale.x), left.localScale.y, left.localScale.z);
                _spawnTile++;
            }
            // Ay arazisi (40 m'lik parçalar) + krater köprüsü
            if (k.Space)
            {
                while (_spawnGround * GroundTile < z + Ahead + 60f && _spawnGround * GroundTile < _course.Config.Goal + 80f)
                {
                    var g0 = _spawnGround * GroundTile;
                    if (g0 >= _craterFrom && g0 < _craterTo)
                    {
                        if (Mathf.Abs(g0 - _craterFrom) < 0.1f)
                            GroundCollider(Live("rs_crater_bridge", () => CraterBridge(), new Vector3(0f, 0f, _craterFrom + CraterLen / 2f), 0f, _craterTo + 30f));
                    }
                    else GroundCollider(Live(_spawnGround % 2 == 0 ? "rs_ground_a" : "rs_ground_b", () => GroundPiece(), new Vector3(0f, 0f, g0 + GroundTile / 2f), 0f, g0 + GroundTile + 30f));
                    _spawnGround++;
                }
                // yolun dibinden akan çakıllar (en güçlü hız ipucu: yakından hızla geçen küçük nesneler)
                while (_spawnRocks * 3f < z + 70f && _spawnRocks * 3f < _course.Config.Goal + 40f)
                {
                    var rz = _spawnRocks * 3f + (float)_decorRng.NextDouble() * 2f;
                    _spawnRocks++;
                    if (InCrater(rz, 2f)) continue;
                    var sd = _decorRng.NextDouble() < 0.5 ? -1f : 1f;
                    var pb = Live("rs_pebble", () => _real ? RealAssets.EnvScaled("rs_rocks", _world, 1f) ?? Rocks() : Rocks(), new Vector3(sd * (5.5f + (float)_decorRng.NextDouble() * 4f), 0f, rz), (float)_decorRng.NextDouble() * 360f, rz + 3f);
                    pb.localScale = Vector3.one * Mathf.Lerp(0.14f, 0.38f, (float)_decorRng.NextDouble());
                }
            }
            // yol kenarı süsleri (korkuluğun dışında)
            while (_spawnDecor * Tile * 2f < z + Ahead && _spawnDecor * Tile * 2f < _course.Config.Goal + 60f)
            {
                var dz = _spawnDecor * Tile * 2f + (float)_decorRng.NextDouble() * 8f;
                for (var side = -1; side <= 1; side += 2)
                {
                    var r = _decorRng.NextDouble();
                    var x = side * (8f + (float)_decorRng.NextDouble() * 7f);
                    var face = side > 0 ? 90f : -90f;   // yola dönük: model önü (Blender −Y) kökün −Z'si; sağda +90° → −x
                    if (k.Space) MoonDecor(side, dz, r);
                    else
                    {
                        if (r < 0.45) Live("rn_palm", () => Palm(), new Vector3(x, 0f, dz), (float)_decorRng.NextDouble() * 360f, dz + 4f);
                        else if (r < 0.65) Live("rn_obelisk", () => Obelisk(), new Vector3(side * 6.6f, 0f, dz), side * 90f, dz + 2f);
                        else if (r < 0.72) Live("rn_sphinx", () => Sphinx(), new Vector3(side * 10.5f, 0f, dz), face, dz + 4f);
                    }
                }
                _spawnDecor++;
            }
            // engeller
            var obs = _course.Obstacles;
            while (_spawnObs < obs.Count && obs[_spawnObs].Z < z + Ahead)
            {
                var o = obs[_spawnObs++];
                switch (o.Kind)
                {
                    case Hazard.Block:
                        Live(o.Variant == 0 ? k.Block : k.Block2, () => Block(o.Variant), new Vector3((o.Lane - 1) * LaneW, 0f, o.Z), 0f, o.Z + 2f);
                        break;
                    case Hazard.Low: Live(k.Low, () => Low(), new Vector3(0f, 0f, o.Z), 0f, o.Z + 2f); break;
                    default: Live(k.High, () => High(), new Vector3(0f, 0f, o.Z), 0f, o.Z + 2f); break;
                }
            }
            // toplanacaklar + bilgi kartı
            var picks = _course.Pickups;
            while (_spawnPick < picks.Count && picks[_spawnPick].Z < z + Ahead)
            {
                var i = _spawnPick++;
                if (_run.Taken.Contains(i)) continue;
                var p = picks[i];
                var t = p.Card ? Live(k.Card, () => CardModel(), Vector3.zero, 0f, p.Z + 1f) : Live(k.Gem, () => GemModel(), Vector3.zero, 0f, p.Z + 1f);
                t.localPosition = new Vector3((p.Lane - 1) * LaneW, p.Height, p.Z);
                if (t.GetComponent<SpinAxis>() == null) t.gameObject.AddComponent<SpinAxis>().Speed = 160f;
                _pickObjs[i] = t;
            }
            // varış kapısı
            if (!_gateSpawned && _course.Config.Goal < z + Ahead + 40f)
            {
                _gateSpawned = true;
                Live(k.Gate, () => Gate(), new Vector3(0f, 0f, _course.Config.Goal + 1.5f), 0f, _course.Config.Goal + 40f);
            }
            // geride kalanlar havuza
            for (var j = _live.Count - 1; j >= 0; j--)
            {
                if (_live[j].Z > z - Behind) continue;
                Put(_live[j].Key, _live[j].T);
                _live.RemoveAt(j);
            }
            _gone.Clear(); foreach (var kv in _pickObjs) if (kv.Value == null || !kv.Value.gameObject.activeSelf) _gone.Add(kv.Key);
            foreach (var id in _gone) _pickObjs.Remove(id);
        }

        /// <summary>
        /// Ay üssünün yol kenarı (20 m'de bir, iki yanda): kubbe ev, roket rampası, uydu çanağı, Ay arabası, kargo, flama, kaya ve kristal
        /// öbekleri. Yakın olanlar (6–11 m) hızı, uzaktakiler (13–24 m) derinliği verir; krater köprüsünde kenar boş (aşağısı görünsün).
        /// </summary>
        private void MoonDecor(float side, float dz, double r)
        {
            if (InCrater(dz, 8f)) return;
            var rnd = _decorRng;
            float F(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            var face = side > 0 ? 90f : -90f;   // yola dönük: model önü (Blender −Y) kökün −Z'si; sağda +90° → −x
            Transform t;
            if (r < 0.15) Live("rs_dome", () => Dome(), new Vector3(side * F(13f, 17f), 0f, dz), face + F(-25f, 25f), dz + 8f);
            else if (r < 0.24) Live("rs_rocket", () => Rocket(), new Vector3(side * F(18f, 24f), 0f, dz), F(0f, 360f), dz + 6f);
            else if (r < 0.37) Live("rs_dish", () => Dish(), new Vector3(side * F(8.5f, 11f), 0f, dz), face + 30f * side, dz + 4f);
            else if (r < 0.48) Live("rs_rover", () => Rover(), new Vector3(side * F(7f, 10f), 0f, dz), F(-20f, 20f) + (rnd.NextDouble() < 0.5 ? 0f : 180f), dz + 3f);
            else if (r < 0.58) Live("rs_cargo", () => Cargo(), new Vector3(side * F(6.2f, 7.2f), 0f, dz), face + F(-15f, 15f), dz + 3f);
            else if (r < 0.66) Live("rs_pennant", () => Pennant(), new Vector3(side * 5.7f, 0f, dz), face, dz + 2f);
            else if (r < 0.84)
            {
                t = Live("rs_rocks", () => Rocks(), new Vector3(side * F(6.5f, 16f), 0f, dz), F(0f, 360f), dz + 4f);
                t.localScale = Vector3.one * F(0.6f, 1.7f);
            }
            else Live("rs_crystals", () => Crystals(), new Vector3(side * F(7f, 14f), 0f, dz), F(0f, 360f), dz + 3f);
        }

        /// <summary>Ay arazisi parçasına çarpıştırıcı (bir kez): ayrıntı katmanı taşları gerçek zemin yüksekliğine oturtur.</summary>
        private static void GroundCollider(Transform t)
        {
            if (t == null || t.GetComponentInChildren<MeshCollider>() != null) return;
            foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                mf.gameObject.layer = MoonField.GroundLayer;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }

        private Transform Live(string key, Func<Transform> fallback, Vector3 pos, float yaw, float until)
        {
            Transform t = null;
            if (_pool.TryGetValue(key, out var st) && st.Count > 0) { t = st.Pop(); t.gameObject.SetActive(true); }
            else
            {
                var asset = key == WallLeft ? _kit.Wall : key == "rs_pebble" ? "rs_rocks" : key;
                t = RealAssets.EnvScaled(asset, _world, 1f) ?? fallback();
                t.name = key;
                t.SetParent(_world, false);
            }
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            _live.Add((key, t, until));
            return t;
        }

        private void RemoveLive(Transform t)
        {
            for (var j = _live.Count - 1; j >= 0; j--) if (_live[j].T == t) { _live.RemoveAt(j); return; }
        }

        private void Put(string key, Transform t)
        {
            if (t == null) return;
            t.gameObject.SetActive(false);
            t.localScale = key == WallLeft ? t.localScale : new Vector3(Mathf.Abs(t.localScale.x), t.localScale.y, t.localScale.z);
            if (!_pool.TryGetValue(key, out var st)) _pool[key] = st = new Stack<Transform>();
            st.Push(t);
        }

        private void UpdatePops(float dt)
        {
            for (var i = _pops.Count - 1; i >= 0; i--)
            {
                var (t, age) = _pops[i];
                age += dt;
                if (t == null) { _pops.RemoveAt(i); continue; }
                if (age > 0.28f)
                {
                    t.localScale = Vector3.one;
                    Put(t.name, t);
                    _pops.RemoveAt(i);
                    continue;
                }
                t.localScale = Vector3.one * (1f + age * 4f);
                t.localPosition += Vector3.up * dt * 3f;
                _pops[i] = (t, age);
            }
        }

        // ------------------------------------------------------------ yedek modeller (Env/rs_* · rn_* yoksa; aynı ölçüler)

        private Material Mat(Color c, float smooth = 0.2f)
        {
            var m = PetModels.NewMaterial(c, smooth);
            _owned.Add(m);
            return m;
        }

        private readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        private Material M(string hex, float smooth = 0.25f)
        {
            if (_mats.TryGetValue(hex, out var m) && m != null) return m;
            return _mats[hex] = Mat(Theme.Hex(hex), smooth);
        }

        // tema renkleri: uzay (panel leylak-gri, koyu lacivert, camgöbeği şerit, mercan, sarı) · Mısır (kum taşı, lapis, altın)
        private Material Main => M(_kit.Space ? "#C9C3D9" : "#E2B978");
        private Material Dark => M(_kit.Space ? "#5D5A86" : "#C39257");
        private Material Accent => M(_kit.Space ? "#3CCBE0" : "#2F5FD0", 0.6f);
        private Material Gold => M("#FFC531", 0.85f);
        private Material Coral => M("#F07A5F", 0.4f);
        private Material Leaf => M("#4E9A3E");

        private Transform Root3(string name) { var t = new GameObject(name).transform; t.SetParent(_world, false); return t; }

        private static Transform Box(Transform parent, Material m, Vector3 pos, Vector3 size, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g.transform;
        }

        private Transform Floor()
        {
            var t = Root3("floor");
            Box(t, Main, new Vector3(0f, _kit.Space ? -0.3f : -0.15f, 0f), new Vector3(7.4f, _kit.Space ? 0.6f : 0.3f, Tile));
            for (var l = 0; l < 2; l++) Box(t, Accent, new Vector3((l - 0.5f) * LaneW, 0.005f, 0f), new Vector3(0.1f, 0.01f, Tile * 0.92f));
            if (_kit.Space)
            {
                // boşlukta süzülen köprü: kenar pervazı + kenar lambaları + altta kiriş ve itici
                for (var e = -1; e <= 1; e += 2)
                {
                    Box(t, Dark, new Vector3(e * 3.55f, 0.04f, 0f), new Vector3(0.3f, 0.08f, Tile));
                    for (var q = 0; q < 3; q++) Box(t, Gold, new Vector3(e * 3.62f, -0.25f, (q - 1) * 3.3f), new Vector3(0.18f, 0.18f, 0.18f), PrimitiveType.Sphere);
                }
                Box(t, Dark, new Vector3(0f, -0.95f, 0f), new Vector3(1.2f, 0.7f, Tile));
                Box(t, Coral, new Vector3(0f, -1.45f, 0f), new Vector3(0.8f, 0.5f, 0.8f), PrimitiveType.Cylinder);
            }
            return t;
        }

        private Transform Wall()
        {
            var t = Root3("wall");
            if (_kit.Space)
            {
                // güverteye bağlı alçak korkuluk (aşağı inen bir şey yok)
                for (var q = -2; q <= 2; q++) Box(t, Dark, new Vector3(3.9f, 0.5f, q * 2.2f), new Vector3(0.12f, 1f, 0.12f));
                Box(t, Main, new Vector3(3.9f, 1.05f, 0f), new Vector3(0.14f, 0.1f, Tile));
                Box(t, Accent, new Vector3(3.9f, 0.6f, 0f), new Vector3(0.08f, 0.06f, Tile));
                Box(t, Dark, new Vector3(3.9f, 0.75f, 0f), new Vector3(0.2f, 1.5f, 0.2f), PrimitiveType.Cylinder);
                Box(t, Gold, new Vector3(3.9f, 1.55f, 0f), new Vector3(0.32f, 0.32f, 0.32f), PrimitiveType.Sphere);
                return t;
            }
            Box(t, Dark, new Vector3(4.45f, 1.1f, 0f), new Vector3(1.5f, 2.2f, Tile));
            Box(t, Accent, new Vector3(3.68f, 1.75f, 0f), new Vector3(0.04f, 0.25f, Tile));
            return t;
        }

        private Transform Block(int variant)
        {
            var t = Root3("block");
            if (_kit.Space && variant == 0)
            {
                Box(t, Dark, new Vector3(0f, 0.8f, 0f), new Vector3(1.9f, 1.6f, 1.2f), PrimitiveType.Sphere);
                Box(t, M("#A77BFF", 0.8f), new Vector3(0.35f, 1.45f, -0.2f), new Vector3(0.35f, 0.7f, 0.35f)).localRotation = Quaternion.Euler(0f, 45f, 20f);
                Box(t, Accent, new Vector3(-0.4f, 1.3f, -0.35f), new Vector3(0.28f, 0.5f, 0.28f)).localRotation = Quaternion.Euler(0f, 45f, -25f);
                return t;
            }
            Box(t, Main, new Vector3(0f, 0.45f, 0f), new Vector3(1.9f, 0.9f, 1.2f));
            Box(t, _kit.Space ? Coral : Dark, new Vector3(0f, 1.25f, 0f), new Vector3(1.5f, 0.7f, 1f));
            Box(t, Accent, new Vector3(0f, 0.6f, -0.61f), new Vector3(1.2f, 0.2f, 0.02f));
            return t;
        }

        private Transform Low()
        {
            var t = Root3("low");
            var c = Box(t, _kit.Space ? Coral : Dark, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 3.5f, 0.5f), PrimitiveType.Cylinder);
            c.localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (var f = -2; f <= 2; f++) Box(t, Dark, new Vector3(f * 1.5f, 0.1f, 0f), new Vector3(0.25f, 0.2f, 0.6f));
            Box(t, Gold, new Vector3(0f, 0.3f, -0.27f), new Vector3(0.5f, 0.3f, 0.02f));
            return t;
        }

        private Transform High()
        {
            var t = Root3("high");
            for (var s = -1; s <= 1; s += 2) Box(t, Main, new Vector3(s * 3.5f, 0.88f, 0f), new Vector3(0.6f, 1.75f, 0.6f));
            Box(t, Dark, new Vector3(0f, 1.45f, 0f), new Vector3(7.8f, 0.6f, 0.6f));
            Box(t, _kit.Space ? Accent : Gold, new Vector3(0f, 1.45f, -0.31f), new Vector3(0.5f, 0.5f, 0.02f), PrimitiveType.Sphere);
            for (var s = -1; s <= 1; s += 2) Box(t, Gold, new Vector3(s * 2.5f, 1.82f, 0f), new Vector3(0.18f, 0.18f, 0.18f), PrimitiveType.Sphere);
            return t;
        }

        private Transform Gate()
        {
            var t = Root3("gate");
            if (_kit.Space)
            {
                for (var s = -1; s <= 1; s += 2) Box(t, Dark, new Vector3(s * 4.4f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 1.4f));
                for (var i = 0; i < 20; i++)   // halka: 20 parça
                {
                    var a = i / 20f * Mathf.PI * 2f;
                    var seg = Box(t, i % 2 == 0 ? Coral : Accent, new Vector3(Mathf.Cos(a) * 4.4f, 4.6f + Mathf.Sin(a) * 4.4f, 0f), new Vector3(1.5f, 0.7f, 0.9f));
                    seg.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                }
                GainFx.Glow(t, new Color(0.6f, 0.9f, 1f), 0.5f, false).localScale = Vector3.one * 7f;
                t.GetChild(t.childCount - 1).localPosition = new Vector3(0f, 4.6f, 0.4f);
                return t;
            }
            for (var s = -1; s <= 1; s += 2) Box(t, Main, new Vector3(s * 4.6f, 3.25f, 0f), new Vector3(2.4f, 6.5f, 1.6f));
            Box(t, Dark, new Vector3(0f, 5.8f, 0f), new Vector3(7f, 1.2f, 1.2f));
            Box(t, Gold, new Vector3(0f, 5.8f, -0.62f), new Vector3(1.4f, 1.4f, 0.05f), PrimitiveType.Sphere);
            return t;
        }

        private Transform GemModel()
        {
            var t = Root3("gem");
            var g = new GameObject("Gem").transform;
            g.SetParent(t, false);
            g.gameObject.AddComponent<MeshFilter>().sharedMesh = GainFx.GemMesh;
            var mr = g.gameObject.AddComponent<MeshRenderer>();
            var m = M(_kit.Space ? "#A77BFF" : "#FFC531", 0.9f); m.SetFloat("_Rim", 2.2f);
            mr.sharedMaterial = m; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.localPosition = Vector3.up * 0.25f;
            g.localScale = Vector3.one * 1.1f;
            return t;
        }

        private Transform CardModel()
        {
            var t = Root3("card");
            Box(t, Coral, new Vector3(0f, 0.32f, 0f), new Vector3(0.5f, 0.62f, 0.06f));
            Box(t, M("#2C2F7C"), new Vector3(0f, 0.32f, -0.035f), new Vector3(0.4f, 0.5f, 0.01f));
            Box(t, M("#F2B36B"), new Vector3(0f, 0.34f, -0.045f), new Vector3(0.2f, 0.2f, 0.02f), PrimitiveType.Sphere);
            GainFx.Glow(t, new Color(1f, 0.9f, 0.6f), 0.7f, false).localScale = Vector3.one * 1.4f;
            return t;
        }

        private Transform MakeLead()
        {
            var t = RealAssets.EnvScaled(_kit.Lead, _world, _kit.Space ? 1.9f : 2.2f);
            if (t == null)
            {
                t = Root3("lead");
                if (_kit.Space)
                {
                    Box(t, M("#FFE27A", 0.9f), Vector3.zero, Vector3.one * 1.1f, PrimitiveType.Sphere);
                    for (var i = 1; i <= 4; i++)   // kuyruk geriye (oyuncuya) doğru küçülür
                        Box(t, M(i % 2 == 0 ? "#FFF3C2" : "#FFD15A", 0.9f), new Vector3(0f, 0.06f * i, -0.6f * i), Vector3.one * (0.95f - i * 0.17f), PrimitiveType.Sphere);
                }
                else
                {
                    Box(t, Gold, new Vector3(0f, 0.18f, 0f), new Vector3(0.42f, 0.24f, 0.52f), PrimitiveType.Sphere);
                    t.localScale = Vector3.one * 2.2f;
                }
            }
            if (_real)
            {
                // kuyruklu yıldız: çekirdeği saran buz buharı ve güneşten uzağa savrulan toz kuyruğu
                GainFx.Glow(t, new Color(0.72f, 0.89f, 1f), 0.62f, false).localScale = Vector3.one * 2.7f;
                for (var i = 0; i < 10; i++)
                {
                    var k = (i + 1) / 10f; var g = GainFx.Glow(t, Color.Lerp(new Color(0.78f, 0.91f, 1f), new Color(1f, 0.88f, 0.70f), k), 0.40f * Mathf.Pow(1f - k, 1.1f) + 0.03f, false);
                    g.localPosition = new Vector3(k * 3.3f, k * k * 1.5f + k * 0.25f, k * 0.8f); g.localScale = Vector3.one * Mathf.Lerp(1.5f, 2.5f, k);
                }
            }
            else GainFx.Glow(t, _kit.Space ? new Color(1f, 0.92f, 0.55f) : new Color(1f, 0.85f, 0.3f), 0.85f, false).localScale = Vector3.one * (_kit.Space ? 2.6f : 1.1f);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // Ay süsleri (yedek; orijin yerde)
        private Transform GroundPiece()
        {
            var t = Root3("ground");
            var pl = GameObject.CreatePrimitive(PrimitiveType.Plane).transform;
            Destroy(pl.GetComponent<Collider>());
            pl.SetParent(t, false); pl.localScale = new Vector3(14f, 1f, GroundTile / 10f); pl.localPosition = new Vector3(0f, -0.08f, 0f);
            pl.GetComponent<Renderer>().sharedMaterial = M("#ABA4C4", 0.05f);
            var rng = new System.Random(t.GetInstanceID());
            for (var i = 0; i < 7; i++)   // krater lekeleri + kenar tümsekleri
            {
                var sd = i % 2 == 0 ? -1f : 1f;
                var x = sd * Mathf.Lerp(9f, 60f, (float)rng.NextDouble()); var zz = Mathf.Lerp(-18f, 18f, (float)rng.NextDouble());
                var r = Mathf.Lerp(3f, 11f, (float)rng.NextDouble());
                Box(t, M("#C2BCD8"), new Vector3(x, -0.25f, zz), new Vector3(r * 2f, 0.9f, r * 2f), PrimitiveType.Sphere);
                Box(t, M("#7D779E"), new Vector3(x, -0.05f, zz), new Vector3(r * 1.5f, 0.1f, r * 1.5f), PrimitiveType.Cylinder);
            }
            for (var sd = -1; sd <= 1; sd += 2)   // dış kenarda alçak tepe (yan ufuk)
                Box(t, M("#9C95BA"), new Vector3(sd * 64f, -1f, 0f), new Vector3(30f, 9f, GroundTile * 1.1f), PrimitiveType.Sphere);
            return t;
        }

        private Transform CraterBridge()
        {
            var t = Root3("crater");
            Box(t, M("#5E5886"), new Vector3(0f, -11f, 0f), new Vector3(150f, 22f, CraterLen * 0.95f), PrimitiveType.Sphere);
            Box(t, M("#4B4570"), new Vector3(0f, -19f, 0f), new Vector3(70f, 0.5f, 40f), PrimitiveType.Cylinder);
            for (var q = -3; q <= 3; q++) Box(t, Dark, new Vector3(0f, -10.5f, q * 10f), new Vector3(1.6f, 19.5f, 1.6f));
            for (var c = 0; c < 6; c++) Box(t, M("#A77BFF", 0.8f), new Vector3((c - 2.5f) * 9f, -18f, (c % 3 - 1) * 12f), new Vector3(1.2f, 3f, 1.2f)).localRotation = Quaternion.Euler(0f, 45f, (c - 3) * 8f);
            return t;
        }

        private Transform Dome()
        {
            var t = Root3("dome");
            Box(t, Main, Vector3.zero, new Vector3(8f, 6f, 8f), PrimitiveType.Sphere);
            Box(t, M("#FFD98A"), new Vector3(-1.8f, 1.6f, -3.45f), new Vector3(0.9f, 0.9f, 0.3f), PrimitiveType.Sphere);
            Box(t, Accent, new Vector3(1.2f, 1.1f, -3.7f), new Vector3(1.4f, 2.2f, 1.2f));
            Box(t, Gold, new Vector3(0f, 3.4f, 0f), new Vector3(0.2f, 1.6f, 0.2f), PrimitiveType.Cylinder);
            return t;
        }

        private Transform Rocket()
        {
            var t = Root3("rocket");
            Box(t, Dark, new Vector3(0f, 0.3f, 0f), new Vector3(4f, 0.6f, 4f), PrimitiveType.Cylinder);
            Box(t, M("#F4F1FA"), new Vector3(0f, 4.2f, 0f), new Vector3(1.6f, 3.3f, 1.6f), PrimitiveType.Cylinder);
            Box(t, Coral, new Vector3(0f, 8f, 0f), new Vector3(1.6f, 2.2f, 1.6f), PrimitiveType.Sphere);
            for (var f = 0; f < 3; f++)
            {
                var a = f * 120f * Mathf.Deg2Rad;
                Box(t, Coral, new Vector3(Mathf.Cos(a) * 0.9f, 1.6f, Mathf.Sin(a) * 0.9f), new Vector3(0.15f, 1.6f, 0.9f)).localRotation = Quaternion.Euler(0f, -f * 120f, 0f);
            }
            Box(t, Accent, new Vector3(0f, 5.2f, -0.78f), new Vector3(0.6f, 0.6f, 0.1f), PrimitiveType.Sphere);
            return t;
        }

        private Transform Dish()
        {
            var t = Root3("dish");
            Box(t, Dark, new Vector3(0f, 1.2f, 0f), new Vector3(0.25f, 1.2f, 0.25f), PrimitiveType.Cylinder);
            Box(t, Main, new Vector3(0f, 2.8f, 0f), new Vector3(3f, 0.5f, 3f), PrimitiveType.Sphere).localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Box(t, Gold, new Vector3(0f, 3.3f, -0.6f), new Vector3(0.25f, 0.25f, 0.25f), PrimitiveType.Sphere);
            return t;
        }

        private Transform Rover()
        {
            var t = Root3("rover");
            Box(t, M("#F4F1FA"), new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 0.6f, 2.6f));
            Box(t, Accent, new Vector3(0f, 1.35f, -0.3f), new Vector3(1.2f, 0.4f, 1f));
            for (var w = 0; w < 6; w++) Box(t, Dark, new Vector3(w % 2 == 0 ? -0.9f : 0.9f, 0.4f, (w / 2 - 1) * 0.95f), new Vector3(0.7f, 0.15f, 0.7f), PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0f, 0f, 90f);
            Box(t, Gold, new Vector3(0.5f, 1.9f, 0.8f), new Vector3(0.06f, 0.8f, 0.06f), PrimitiveType.Cylinder);
            return t;
        }

        private Transform Cargo()
        {
            var t = Root3("cargo");
            Box(t, Main, new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.1f, 1.1f));
            Box(t, Coral, new Vector3(0.2f, 1.45f, 0f), new Vector3(1f, 0.7f, 0.9f));
            Box(t, M("#FFD15A"), new Vector3(-1.1f, 0.5f, 0.2f), new Vector3(0.7f, 0.5f, 0.7f), PrimitiveType.Cylinder);
            return t;
        }

        private Transform Pennant()
        {
            var t = Root3("pennant");
            Box(t, Dark, new Vector3(0f, 1.5f, 0f), new Vector3(0.08f, 1.5f, 0.08f), PrimitiveType.Cylinder);
            Box(t, Coral, new Vector3(0f, 2.6f, -0.45f), new Vector3(0.04f, 0.6f, 0.9f));
            return t;
        }

        private Transform Rocks()
        {
            var t = Root3("rocks");
            Box(t, M("#8F88AE"), new Vector3(0f, 0.35f, 0f), new Vector3(1.4f, 0.9f, 1.1f), PrimitiveType.Sphere);
            Box(t, M("#A9A2C4"), new Vector3(0.8f, 0.2f, 0.4f), new Vector3(0.8f, 0.5f, 0.7f), PrimitiveType.Sphere);
            Box(t, M("#7D779E"), new Vector3(-0.6f, 0.15f, -0.5f), new Vector3(0.6f, 0.35f, 0.5f), PrimitiveType.Sphere);
            return t;
        }

        private Transform Crystals()
        {
            var t = Root3("crystals");
            Box(t, M("#A77BFF", 0.8f), new Vector3(0f, 0.6f, 0f), new Vector3(0.4f, 1.2f, 0.4f)).localRotation = Quaternion.Euler(8f, 45f, 6f);
            Box(t, Accent, new Vector3(0.45f, 0.4f, 0.2f), new Vector3(0.3f, 0.8f, 0.3f)).localRotation = Quaternion.Euler(-10f, 30f, -18f);
            Box(t, M("#A77BFF", 0.8f), new Vector3(-0.4f, 0.35f, -0.1f), new Vector3(0.25f, 0.7f, 0.25f)).localRotation = Quaternion.Euler(12f, 10f, 20f);
            return t;
        }

        private Transform Planet(float r, string body, string band, bool ring)
        {
            var t = Root3("planet");
            Box(t, M(body, 0.3f), Vector3.zero, Vector3.one * r * 2f, PrimitiveType.Sphere);
            Box(t, M(band, 0.3f), new Vector3(0f, r * 0.15f, 0f), new Vector3(r * 2.02f, r * 0.35f, r * 2.02f), PrimitiveType.Sphere);
            if (ring)
            {
                var rg = Box(t, M("#E9D9B8", 0.3f), Vector3.zero, new Vector3(r * 4.2f, 0.4f, r * 4.2f), PrimitiveType.Cylinder);
                rg.localRotation = Quaternion.Euler(18f, 0f, 14f);
            }
            return t;
        }

        private Transform Hill(float w, float h, string hex = null)
        {
            var t = Root3("hill");
            Box(t, hex != null ? M(hex) : Main, Vector3.zero, new Vector3(w, h, w * 0.6f), PrimitiveType.Sphere);
            return t;
        }

        // Mısır süsleri (sonraki dünya)
        private Transform Palm()
        {
            var t = RealAssets.EnvFootprint("palm", _world, 4f) ?? Root3("palm");
            if (t.childCount == 0)
            {
                Box(t, Dark, new Vector3(0f, 2.5f, 0f), new Vector3(0.35f, 2.5f, 0.35f), PrimitiveType.Cylinder);
                Box(t, Leaf, new Vector3(0f, 5.2f, 0f), new Vector3(3f, 0.8f, 3f), PrimitiveType.Sphere);
            }
            return t;
        }

        private Transform Obelisk()
        {
            var t = Root3("obelisk");
            Box(t, Main, new Vector3(0f, 3.2f, 0f), new Vector3(0.9f, 6.4f, 0.9f));
            Box(t, Gold, new Vector3(0f, 6.7f, 0f), new Vector3(0.7f, 0.6f, 0.7f));
            return t;
        }

        private Transform Sphinx()
        {
            var t = Root3("sphinx");
            Box(t, Main, new Vector3(0f, 0.9f, 0f), new Vector3(2f, 1.8f, 5f));
            Box(t, Main, new Vector3(0f, 2.4f, -2f), new Vector3(1.4f, 1.6f, 1.4f));
            Box(t, Accent, new Vector3(0f, 2.6f, -1.9f), new Vector3(1.7f, 1.2f, 1.2f));
            return t;
        }

        private Transform Pyramid(float bas, float height)
        {
            var t = Root3("pyramid");
            for (var i = 0; i < 6; i++)
            {
                var k = 1f - i / 6f;
                Box(t, i % 2 == 0 ? Main : Dark, new Vector3(0f, height * (i + 0.5f) / 6f, 0f), new Vector3(bas * k, height / 6f, bas * k));
            }
            Box(t, Gold, new Vector3(0f, height, 0f), new Vector3(bas * 0.1f, height * 0.08f, bas * 0.1f));
            return t;
        }

        // ------------------------------------------------------------ temizlik / ayıklama

        /// <summary>PofiDebug "run": start (tanıtımı atla) · auto 1|0 · left|right|jump|slide · skip M (ileri sar) · result (varışa) · state.</summary>
        public string Debug(string arg)
        {
            switch (arg)
            {
                case "start":
                    var m = Root.Find("Modal"); if (m != null) Destroy(m.gameObject);
                    Play(); _countdown = 0.01f; return "başladı";
                case "auto 1": DebugAuto = true; return "otomatik";
                case "auto 0": DebugAuto = false; return "elle";
                case "left": _run.Step(0.001f, RunAction.Left); return "sol";
                case "right": _run.Step(0.001f, RunAction.Right); return "sağ";
                case "jump": _run.Step(0.001f, RunAction.Jump); return "zıpla";
                case "slide": _run.Step(0.001f, RunAction.Slide); return "kay";
                case "result": _run.DebugAdvance(99999f); _run.Step(0.5f, RunAction.None); return "varışa";
                default:
                    if (arg.StartsWith("skip ") && float.TryParse(arg.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var meters))
                    { _run.DebugAdvance(meters); return "ileri " + meters; }
                    return $"z {_run.Z:0.0}/{_course.Config.Goal:0} hız {_run.Speed:0.0} şerit {_run.LaneX:0.00} can {_run.Hearts} toplanan {_run.Gems}/{_course.GemTotal} " +
                           $"kart {_run.CardFound} bitti {_run.Finished} çıktı {_run.Out} canlı {_live.Count} havuz {_pool.Sum(kv => kv.Value.Count)}";
            }
        }

        // sahnenin ortak ayarları burada geri alınır: Route() yeni ekranı aynı karede kurar, OnDestroy ondan sonra çalışır
        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (App != null && App.Stage != null)
            {
                if (_kit.Space)
                {
                    // uzay göğü ve serin ışık geri alınır (ada / ev gündüz)
                    Nature.End(App.Stage); App.Stage.SetSky(App.Theme.Sky);
                    RenderSettings.ambientSkyColor = _ambSky; RenderSettings.ambientEquatorColor = _ambEq; RenderSettings.ambientGroundColor = _ambGround;
                    foreach (var l in _lights) if (l.L != null) { l.L.transform.rotation = l.Rot; l.L.color = l.Col; l.L.intensity = l.Int; }
                    SpeedLine.Strength = 0f;
                }
                App.Stage.AllowDrag = true;
            }
            if (_world != null) { PetModels.Release(_pet); Destroy(_world.gameObject); _world = null; }
            if (_musicLow) { _musicLow = false; Audio.Music.Scene(false); }
        }

        private void OnDestroy() { foreach (var m in _owned) if (m != null) Destroy(m); }
    }

    /// <summary>Hız çizgisi: ekran merkezinden dışa doğru akar; görünürlük <see cref="Strength"/> ile (0 = gizli).</summary>
    public sealed class SpeedLine : MonoBehaviour
    {
        public static float Strength;
        public float Angle, Phase;
        private Image _img;
        private void Start() => _img = GetComponent<Image>();
        private void Update()
        {
            if (_img == null) return;
            Phase = Mathf.Repeat(Phase + Time.deltaTime * 2.4f, 1f);
            var rt = (RectTransform)transform;
            var a = Angle * Mathf.Deg2Rad;
            var r = Mathf.Lerp(420f, 1100f, Phase);
            rt.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            rt.localRotation = Quaternion.Euler(0f, 0f, Angle);
            rt.sizeDelta = new Vector2(Mathf.Lerp(60f, 220f, Phase), 5f);
            _img.color = new Color(1f, 1f, 1f, Strength * Mathf.Sin(Phase * Mathf.PI));
        }
    }

    /// <summary>Öğretici el: verilen yöne kayar, başa döner (kaydırma hareketini gösterir).</summary>
    public sealed class SwipeHint : MonoBehaviour
    {
        public Vector2 Dir = Vector2.up;
        private Vector2 _start;
        private float _t;
        private void Start() => _start = ((RectTransform)transform).anchoredPosition;
        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            var k = Mathf.Repeat(_t, 1.1f) / 1.1f;
            var move = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 1.4f));
            ((RectTransform)transform).anchoredPosition = _start + Dir * 220f * move;
            var g = GetComponent<Image>();
            if (g != null) g.color = new Color(1f, 1f, 1f, k < 0.85f ? 1f : (1f - k) / 0.15f);
        }
    }
}
