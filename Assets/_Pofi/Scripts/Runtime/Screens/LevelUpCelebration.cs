using System.Collections.Generic;
using System.Linq;
using Pofi.Core;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Data;
using Pofi.Logic.Progression;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Seviye atlama (23 Aralık 2026, kullanıcının örnek videosundaki kurgu; nesneler ve hareket adanın): kapalı lomboz büyüyerek gelir, bir an durur,
    /// altı ahşap kapağı açılır, Okti içinden fırlar, deniz yıldızı kasnağa konar, kurdele açılır ve eski seviye yenisine döner, kazanılanlar rafta sırayla
    /// belirir, en son "Harika!" gelir ve kasnaktan tek bir ışık geçer. Okti çocuğun giydirdiği hâliyle canlıdır. Beklemek istemeyen çocuk dokunur:
    /// sahne hızlanır, hiçbir şey atlanmaz. Basınca seviye hediyesi (<see cref="LevelGifts"/>, eşya) Evim düğmesine uçar. İnci ya da Güneş Taşı verilmez;
    /// açılan yer ödül değil haberdir, adada okla gösterilir. Kayıt sahneden önce yapılmıştır.
    /// </summary>
    public sealed class LevelUpCelebration : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler
    {
        private GameBootstrap _app;
        private LevelUp _up;
        private List<ItemDef> _gifts;
        private RectTransform _root, _content, _rays, _star, _reward, _go;
        private RawImage _ray;
        private Image _veil;
        private Porthole _port;
        private Party.Unroll _title;
        private readonly List<(RectTransform Cell, Color Ring)> _shelf = new List<(RectTransform, Color)>();
        private CanvasGroup _panel;
        private float _t, _was, _speed, _rush = 1f, _life, _rolled;
        private bool _shownGo, _closing;
        private static readonly List<LevelUpCelebration> Open = new List<LevelUpCelebration>();
        private const float Size = 560f, TShelf = 2.35f;

        /// <summary>Kutlama ekranda mı? (rehber ipuçları ve "sıradaki" haberleri beklesin: üst üste binmesin)</summary>
        public static bool Showing => Open.Count > 0;
        public const string TipId = "levelup_ok";
        private static LevelUpCelebration Top => Open[Open.Count - 1];
        public static bool Ready => Showing && Top._shownGo && !Top._closing;

        public static void TryCloseFromBack()
        {
            if (Ready) Top.Close();
        }

        public static void Show(GameBootstrap app, LevelUp up)
        {
            World.HitStop.Do();   // A4: büyük an
            var gifts = up.Gifts;      // XP ile aynı kayıtta verildi (GameBootstrap.GrantXp); burada yalnız gösterilir
            if (gifts == null) { gifts = LevelGifts.Claim(app.State, app.Data, up); app.Save(); }
            var root = Ui.Fill(app.Overlay.transform, "LevelUp");
            var c = root.gameObject.AddComponent<LevelUpCelebration>();
            c._app = app; c._up = up; c._gifts = gifts; c._root = root;
            Open.Add(c);
            c.Build();
        }

        private void Build()
        {
            _speed = Party.Speed("level"); var loc = _app.Loc;
            _veil = _root.gameObject.AddComponent<Image>(); _veil.color = new Color(0.02f, 0.10f, 0.20f, 0f);   // dokunmayı tutar
            _content = Ui.FitLayer(_root, "Celebration", 1500f);
            _rays = Ui.Rect(_content, "Rays", new Vector2(0.5f, 0.66f), new Vector2(1500f, 1500f));
            _ray = _rays.gameObject.AddComponent<RawImage>(); _ray.texture = RaysTex(); _ray.color = Color.clear; _ray.raycastTarget = false;
            // büyüme seviyelerinde gün batımı camı, onun katlarında gece camı: her seviye aynı görünmez
            _port = new Porthole(_content, _app, _up.NewStage != null ? "cam_gun" : _up.To % 5 == 0 ? "cam_gece" : "cam_deniz", new Vector2(0.5f, 0.66f), Vector2.zero, Size);
            _star = Party.Put(_port.Root, "yildiz", new Vector2(0.5f, 0.5f), new Vector2(190f, 190f)).rectTransform; _star.gameObject.SetActive(false);
            _title = new Party.Unroll(Candy.Ribbon(_content, loc.Get("levelup.title", Mathf.Max(1, _up.To - 1)), new Vector2(0.5f, 0.66f), new Vector2(0f, -Size * 0.45f), 142f, 62));
            BuildShelf(loc);
            _root.gameObject.AddComponent<ConfettiHand>();   // boş yere dokun / savur: konfeti
            _port.Root.localScale = Vector3.zero;
        }

        /// <summary>Kazanılanlar rafı: seviye hediyesi, açılan yerler ve özellikler (en çok dört göz).</summary>
        private void BuildShelf(Localization loc)
        {
            var items = new List<(Sprite Pic, string Text, Color Ring)>(); foreach (var gift in _gifts.Take(3)) items.Add((Ui.Icon(gift.Id) ?? Ui.Icon("ui_gift"), gift.Name, new Color(1f, 0.78f, 0.3f)));
            var place = _up.Unlocked.Any(id => id.StartsWith("region_"));      // yer açıldıysa içindeki oyunu ayrıca yazmaz
            foreach (var id in _up.Unlocked.Where(id => !id.StartsWith("growth_") && !(place && id.StartsWith("minigame_")) && loc.Has("unlock." + id)).OrderBy(id => PlaceMoment.IconFor(id) == null).Take(4 - items.Count)) items.Add((PlaceMoment.IconFor(id) ?? Ui.Icon("ui_star"), loc.Get("unlock." + id), new Color(0.35f, 0.85f, 0.8f)));
            if (items.Count == 0) return;
            const float cw = 250f; var w = items.Count * cw + 70f; var rt = Ui.Rect(_content, "Shelf", new Vector2(0.5f, 0f), new Vector2(w, 236f), new Vector2(0f, 292f));
            var bg = rt.gameObject.AddComponent<Image>(); bg.raycastTarget = false; if (Skin.Card != null) { Skin.Apply(bg, Skin.Card, 170f); bg.color = Color.white; } else { bg.sprite = Ui.Rounded; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 0.96f, 0.86f); }
            _panel = rt.gameObject.AddComponent<CanvasGroup>(); _panel.alpha = 0f; _panel.blocksRaycasts = false;
            for (var i = 0; i < items.Count; i++)
            {
                var it = items[i]; var cell = Ui.Rect(rt, "Cell", new Vector2(0.5f, 0.5f), new Vector2(cw, 210f), new Vector2((i - (items.Count - 1) * 0.5f) * cw, 0f));
                var pic = Ui.Rect(cell, "Pic", new Vector2(0.5f, 0.62f), new Vector2(124f, 124f)); var im = pic.gameObject.AddComponent<Image>(); im.sprite = it.Pic; im.preserveAspect = true; im.raycastTarget = false;
                var tx = Ui.Label(cell, it.Text, 27, Page.InkSoft, new Vector2(0.5f, 0.17f), new Vector2(cw - 18f, 58f), FontStyle.Bold); tx.raycastTarget = false; tx.resizeTextForBestFit = true; tx.resizeTextMinSize = 18; tx.resizeTextMaxSize = 27;
                if (i == 0 && _gifts.Count > 0) _reward = pic;
                cell.localScale = Vector3.zero; _shelf.Add((cell, it.Ring));
            }
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (!_shownGo && _life > 0.25f) _rush = 3.2f; }

        private bool At(float s) => _was < s && _t >= s;

        private void Update()
        {
            var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); _life += dt;
            _was = _t; _t += dt * (_shownGo ? 1f : Mathf.Min(3.6f, _speed * _rush)); if (_t >= 2.1f) _rolled += dt; var t = _t; if (_closing) return;
            _veil.color = new Color(0.02f, 0.10f, 0.20f, Mathf.Clamp01(t / 0.25f) * 0.56f);
            _rays.localRotation = Quaternion.Euler(0f, 0f, Theme.ReduceMotion ? 0f : -_life * 7f); var lit = Party.K(t, 0.5f, 0.6f);
            _ray.color = new Color(1f, 0.93f, 0.72f, 0.30f * lit); _rays.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, Party.Out(lit)); _port.Glow.color = new Color(1f, 0.9f, 0.62f, 0.55f * Party.K(t, 0.1f, 0.4f) * (1f - 0.35f * Party.K(t, 1.2f, 0.6f)));

            // 1 · kapalı lomboz büyüyerek gelir, açılmadan önce bir nefes büzülür
            var breath = 1f - 0.035f * Mathf.Sin(Party.K(t, 0.42f, 0.16f) * Mathf.PI); var land = t - 1.72f; var float1 = Theme.ReduceMotion ? 0f : Mathf.Sin(_life * 1.7f) * 5f * Party.K(t, 3f, 0.6f);
            _port.Root.localScale = Vector3.one * (Party.Spring(Party.K(t, 0f, 0.46f), 0.07f) * breath * (1f + 0.045f * Mathf.Sin(Party.K(t, 0.58f, 0.34f) * Mathf.PI)) * Party.Punch(land, 0.06f)); _port.Root.localRotation = Quaternion.Euler(0f, 0f, -9f * (1f - Party.Out(Party.K(t, 0f, 0.46f)))); _port.Root.anchoredPosition = new Vector2(0f, float1);
            // 2 · kapaklar, sonra Okti
            _port.Open(Party.K(t, 0.58f, 0.42f)); _port.Rise(Party.K(t, 0.88f, 0.62f));
            // 3 · deniz yıldızı sağ üstten gelip kasnağa konar
            var s = Party.K(t, 1.46f, 0.26f); _star.gameObject.SetActive(s > 0f); var seat = new Vector2(Size * 0.345f, Size * 0.27f); _star.anchoredPosition = seat + new Vector2(330f, 300f) * (1f - s * (2f - s)); _star.localScale = Vector3.one * (Mathf.Lerp(1.9f, 1f, s * s) * Party.Punch(land, -0.14f)); _star.localRotation = Quaternion.Euler(0f, 0f, 14f + 170f * (1f - s));
            // 4 · kurdele, eski seviye → yeni seviye
            _title.Set(Party.K(t, 1.78f, 0.36f));

            if (At(0.02f)) Audio.Sfx.Knock(2); if (At(0.52f)) Audio.Sfx.Swell(); if (At(0.60f)) Audio.Sfx.Knock(0); if (At(0.76f)) Audio.Sfx.Knock(0);
            if (At(0.96f)) { Audio.Sfx.Harp(0); Audio.Haptics.Light(); } if (At(1.04f)) Audio.Sfx.Harp(2); if (At(1.12f)) Audio.Sfx.Harp(3); if (At(1.20f)) { Audio.Sfx.Harp(5); _port.Pet.Cheer(); }
            if (At(1.24f)) { var at = Screen(_port.Root); PartyBits.Burst(_root, at, PartyBits.Joy, 20, new Vector2(-900f, 620f), 520f, 4.2f); PartyBits.Burst(_root, at, PartyBits.Joy, 20, new Vector2(900f, 620f), 520f, 4.2f); }
            if (At(1.72f)) { Audio.Sfx.Stamp(); Party.Ring(_star, new Color(1f, 0.85f, 0.5f), 230f); }
            if (At(2.10f)) { Party.Roll(_title.Label, _app.Loc.Get("levelup.title", _up.To)); Audio.Sfx.Harp(7); } if (At(2.24f)) Audio.Sfx.Chord();

            // 5 · raf ve kazanılanlar
            if (_panel != null) { var k = Party.K(t, TShelf, 0.22f); _panel.alpha = k; _panel.transform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Party.Out(k)); }
            for (var i = 0; i < _shelf.Count; i++)
            {
                var c = _shelf[i]; var from = TShelf + 0.12f + i * 0.17f; c.Cell.localScale = Vector3.one * Party.Spring(Party.K(t, from, 0.36f), 0.14f);
                if (!At(from + 0.12f)) continue; Party.Ring(c.Cell.GetChild(0), c.Ring, 170f); Audio.Sfx.Harp(i + 3);
            }
            // 6 · düğme, ışık geçişi
            var end = TShelf + 0.3f + _shelf.Count * 0.17f; if (!_shownGo && t > end && _rolled > 0.6f) ShowGo();      // yeni seviye yazısı yerine oturmadan düğme gelmez
            if (At(end + 0.7f)) _port.Sweep();
            if (_shownGo && !Theme.ReduceMotion && Mathf.FloorToInt((_life - dt) / 1.9f) != Mathf.FloorToInt(_life / 1.9f)) { var at = Screen(_port.Root) + UnityEngine.Random.insideUnitCircle.normalized * (UnityEngine.Screen.height * 0.25f); PartyBits.Burst(_root, at, PartyBits.Joy, 2, new Vector2(0f, 160f), 160f, 3.2f); }
        }

        private static Vector2 Screen(Transform t) => RectTransformUtility.WorldToScreenPoint(null, t.position);

        private void ShowGo()
        {
            _shownGo = true;
            var b = Candy.Pill(_content, Candy.Green, _app.Loc.Get("levelup.ok"), new Vector2(0.5f, 0f), new Vector2(420f, 124f), new Vector2(0f, 92f), Close, null, 54);
            _go = (RectTransform)b.transform;
            _go.gameObject.AddComponent<PopIn>();
            // ilk seviyelerde el "Harika!"ya dokunur (akış haritası yorumu, 25 Ekim 2026: "basması gerektiğini anlasın")
            if (_up.To <= Logic.App.Guide.MaxLevel + 1 || Logic.App.Guide.Active(_app.State, _up.To))
            {
                var go = _go;
                Coach.Show(_root, TipId, _app.Loc.Get("guide.levelup_ok"), Logic.App.TipGesture.Tap,
                    () => RectTransformUtility.WorldToScreenPoint(null, go.position), null, 99).HandOnly();
            }
        }

        private void OnDestroy() => Open.Remove(this);

        private void Close()
        {
            if (_closing) return;
            _closing = true;
            Open.Remove(this);   // yok olma kare sonunda: hemen ardından kurulan ada kutlamayı hâlâ açık sanmasın
            if (_app.State == null) { Destroy(gameObject); return; }      // oturum kutlama sürerken kapandı
            Progress.MarkCelebrated(_app.State, _up);
            _app.Save();
            var gift = _gifts.FirstOrDefault();
            if (gift != null && _reward != null)
            {
                // eşya Evim düğmesine uçar (adada); başka ekranda düğme yoksa yerinde parlayıp söner
                var map = FindAnyObjectByType<MapScreen>();
                if (map != null) RewardFlight.Register("home_gift", map.HomeTarget());
                RewardFlight.Fly(_app.Overlay.transform, "home_gift", gift.Id, 1, Screen(_reward));
                Toast.Post(_app.Overlay.transform, _app.Theme, _app.Loc.Get(_gifts.Count > 1 ? "levelup.home_n" : "levelup.home", gift.Name, _gifts.Count));
            }
            Destroy(gameObject);
            if (_up.NewStage != null)
            {
                // büyüme (Sv 5 ergen, Sv 10 yetişkin): adadaysa dönüşüm sahnesi + konfeti + bilgi; başka sayfada sayfa yenilenir, kart gelir
                var stage = _up.NewStage.Value;
                var island = _app.Page == AppPage.Map ? FindAnyObjectByType<MapScreen>() : null;
                if (island == null || !island.PlayGrowUp(stage, null))
                {
                    if (_app.Page == AppPage.Home || _app.Page == AppPage.Map) _app.Route();   // büyüyen peti yeniden çiz
                    if (_app.Stage != null) _app.Stage.Hop();
                    GrowUpCard.Show(_app, stage, null);
                }
            }
        }

        private static Texture2D _rayTex;

        /// <summary>Yarı saydam ışın demeti: 14 yumuşak kenarlı dilim, merkezden dışa söner.</summary>
        internal static Texture2D RaysTex()
        {
            if (_rayTex != null) return _rayTex;
            const int n = 256;
            _rayTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "level_rays" };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var u = (x + 0.5f) / n * 2f - 1f; var v = (y + 0.5f) / n * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v);
                    var a = Mathf.Atan2(v, u) / (Mathf.PI * 2f) * 14f;
                    var wedge = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(a, 1f) - 0.5f) * 4f);
                    var fade = Mathf.Clamp01(1f - r) * Mathf.Clamp01((r - 0.12f) * 6f);
                    px[y * n + x] = new Color(1f, 1f, 1f, wedge * fade);
                }
            _rayTex.SetPixels32(px); _rayTex.Apply();
            return _rayTex;
        }
    }
}
