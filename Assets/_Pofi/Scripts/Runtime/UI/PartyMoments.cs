using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Lomboz: ahşap kasnaklı, halat çevreli gemi penceresi. Altı kapağı ortadan kenarlara çekilince içindeki deniz camı ışır, Okti (çocuğun
    /// giydirdiği hâliyle, canlı) alttan fırlayıp pencereden taşar. Seviye atlama ve büyüme kutlamasının ana nesnesi.
    /// </summary>
    public sealed class Porthole
    {
        public readonly RectTransform Root; public readonly Image Frame, Front, Glow; public readonly LivePortrait Pet;
        private readonly RectTransform[] _lid = new RectTransform[6]; private readonly RectTransform _host; private readonly float _s;

        public Porthole(RectTransform parent, Core.GameBootstrap app, string glass, Vector2 anchor, Vector2 offset, float size)
        {
            _s = size; Root = Ui.Rect(parent, "Porthole", anchor, new Vector2(size, size), offset);
            Glow = Party.Soft(Root, new Color(1f, 0.9f, 0.6f, 0f), new Vector2(0.5f, 0.5f), size * 1.7f);
            var disk = Party.Put(Root, glass, new Vector2(0.5f, 0.5f), Vector2.one * size * 0.652f); disk.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            for (var i = 0; i < 6; i++) _lid[i] = Party.Put(disk.transform, "kapak" + i, new Vector2(0.5f, 0.5f), Vector2.one * size).rectTransform;
            Frame = Party.Put(Root, "cerceve", new Vector2(0.5f, 0.5f), Vector2.one * size);
            // Okti kasnağın üst yarısının önünde, alt yarısının arkasında: gövdesi pencereden çıkıyor gibi durur
            var clip = Ui.Rect(Root, "Clip", new Vector2(0.5f, 0.5f), new Vector2(size * 1.3f, size * 1.3f), new Vector2(0f, -size * 0.33f)); clip.pivot = new Vector2(0.5f, 0f); clip.gameObject.AddComponent<RectMask2D>();
            _host = Ui.Rect(clip, "Okti", new Vector2(0.5f, 0f), new Vector2(size * 0.80f, size * 0.80f)); Pet = LivePortrait.Create(_host, app); Pet.Show("okti");
            Front = Party.Put(Root, "cerceve", new Vector2(0.5f, 0.5f), Vector2.one * size); Front.type = Image.Type.Filled; Front.fillMethod = Image.FillMethod.Vertical; Front.fillOrigin = 0; Front.fillAmount = 0.47f;
            Open(0f); Rise(0f);
        }

        /// <summary>Kapaklar: 0 kapalı, 1 kasnağın içine çekilmiş. Her biri öncekinden biraz sonra başlar.</summary>
        public void Open(float k)
        {
            for (var i = 0; i < 6; i++)
            {
                var a = (90f - 60f * i) * Mathf.Deg2Rad; var e = Mathf.Clamp01(k * 1.5f - i * 0.1f); e = e * e * (3f - 2f * e);
                _lid[i].anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (_s * 0.36f * e); _lid[i].localScale = Vector3.one * (1f - 0.12f * e); _lid[i].gameObject.SetActive(e < 1f);
            }
        }

        /// <summary>Okti: 0 pencerenin altında, 1 yerinde; arada hedefini aşar.</summary>
        public void Rise(float k)
        {
            _host.gameObject.SetActive(k > 0f); var y = Mathf.LerpUnclamped(-_s * 0.62f, _s * 0.42f, Party.Spring(k, 0.13f)); _host.anchoredPosition = new Vector2(0f, y);
            var st = Theme.ReduceMotion ? 0f : Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 0.10f; _host.localScale = new Vector3(1f - st * 0.7f, 1f + st, 1f);
        }

        /// <summary>Işık geçişi kasnağın bütününde (ön yarı ayrı çizildiği için ikisinde birden).</summary>
        public void Sweep() { Party.Sweep(Frame); }
    }

    /// <summary>
    /// Kısa kutlamaların sırası: aynı anda biri oynar; seviye kutlaması, istiridye, sandık, hikâye ya da film sürerken bekler. Dokunmayı hiç almaz,
    /// oyun arkada sürer. Ödül bu sahnelerden önce kayda geçmiştir: sahne yalnız gösterir.
    /// </summary>
    public sealed class PartyQueue : MonoBehaviour
    {
        private static PartyQueue _me; private readonly Queue<Action<RectTransform>> _wait = new Queue<Action<RectTransform>>(); private GameObject _now; private float _gap; private Screens.MapScreen _map;

        /// <summary>Oturum kapanınca: ekrandaki ve sıradaki bütün kutlamalar kalkar (kayıt zaten yapılmıştır).</summary>
        public static void CancelAll(Transform overlay)
        {
            if (_me != null) Destroy(_me.gameObject); _me = null; if (overlay == null) return;
            foreach (var name in new[] { "LevelUp", "GrowUp", "ChestMoment", "OysterMoment" })
                for (var i = overlay.childCount - 1; i >= 0; i--) if (overlay.GetChild(i).name == name) Destroy(overlay.GetChild(i).gameObject);
        }

        public static void Add(Transform overlay, Action<RectTransform> play)
        {
            if (overlay == null) return; if (_me == null) { var r = Ui.Fill(overlay, "PartyQueue"); var cg = r.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; _me = r.gameObject.AddComponent<PartyQueue>(); }
            if (_me._wait.Count < 4) _me._wait.Enqueue(play);
        }

        private void Update()
        {
            if (_now != null) { _gap = 0.35f; return; } if (_gap > 0f) { _gap -= Time.unscaledDeltaTime; return; }
            if (_wait.Count == 0 || ChestMoment.AnyMoment || StoryPlayer.Playing || FilmPlayer.Playing) return; if (_map == null) _map = FindAnyObjectByType<Screens.MapScreen>(); if (_map != null && _map.InScene) return;
            var r = Ui.Fill(transform, "Party"); _now = r.gameObject; transform.SetAsLastSibling(); _wait.Dequeue()(r);
        }
    }

    /// <summary>Yeni yer açıldı: pirinç pusulanın kapağı kalkar, iğne dönüp yeni yeri bulur, yer ortasından yükselir, altındaki tabelada adı belirir.</summary>
    public sealed class PlaceMoment : MonoBehaviour
    {
        private RectTransform _root, _all, _body, _lid, _needle, _pic; private Party.Unroll _name; private float _t, _speed = 1f, _was, _read; private const float Size = 330f;

        private static readonly Dictionary<string, string> Icons = new Dictionary<string, string>
        {
            { "region_home", "ui_home" }, { "region_shop", "ui_shop" }, { "region_task_board", "ui_board" }, { "region_coconut_grove", "ui_coconut" }, { "region_swim_cove", "act_swim" }, { "region_surf_beach", "ui_boat" }, { "region_game_hut", "yer_kapi" },
            { "region_ski_hill", "act_glide" }, { "region_garden", "ui_garden" }, { "region_pier", "oc_sea" }, { "region_cave", "yer_magara" }, { "region_festival", "yer_davul" }, { "region_mountain", "yer_dag" }, { "region_lighthouse", "yer_fener" },
            { "minigame_coconut", "ui_coconut" }, { "minigame_runner", "yer_kapi" }, { "home_decor", "home_lamp" }, { "shop_clothes", "ui_wardrobe" }, { "shop_hats", "ui_wardrobe" }, { "shop_glasses", "ui_wardrobe" }, { "real_rewards", "ui_gift" },
        };
        /// <summary>Açılan yerin ya da özelliğin simgesi; yoksa null.</summary>
        public static Sprite IconFor(string id) => id != null && Icons.TryGetValue(id, out var n) ? Ui.Icon(n) : null;

        public static void Show(Transform overlay, string regionId, string name) => PartyQueue.Add(overlay, r => r.gameObject.AddComponent<PlaceMoment>().Build(r, regionId, name));

        private void Build(RectTransform root, string id, string name)
        {
            _root = root; _speed = Party.Speed("place"); _all = Ui.Rect(root, "Compass", new Vector2(0.5f, 1f), new Vector2(Size, Size), new Vector2(0f, 260f));
            _body = Party.Put(_all, "pusula", new Vector2(0.5f, 0.5f), Vector2.one * Size).rectTransform; _needle = Party.Put(_all, "ibre", new Vector2(0.5f, 0.49f), new Vector2(Size * 0.19f, Size * 0.76f)).rectTransform;
            var ic = IconFor(id) ?? Ui.Icon("ui_map"); _pic = Ui.Rect(_all, "Place", new Vector2(0.5f, 0.5f), Vector2.one * Size * 0.62f); var im = _pic.gameObject.AddComponent<Image>(); im.sprite = ic; im.preserveAspect = true; im.raycastTarget = false; _pic.localScale = Vector3.zero;
            _lid = Party.Put(_all, "pusula_kapak", new Vector2(0.5f, 0.5f), Vector2.one * Size).rectTransform; _lid.pivot = new Vector2(0.5f, 1f); _lid.anchoredPosition = new Vector2(0f, Size * 0.5f);
            _name = new Party.Unroll(Candy.Ribbon(_all, name, new Vector2(0.5f, 0f), new Vector2(0f, -34f), 104f, 46)); Audio.Sfx.Play(Audio.SfxKind.Whoosh);
        }

        private bool At(float s) => _was < s && _t >= s;
        private void Update()
        {
            if (_root == null) return; _was = _t; var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); _t += dt * _speed; if (_t >= 2.4f) _read += dt; if (_read < 1.7f) _t = Mathf.Min(_t, 3.9f); var t = _t; var outK = Party.K(t, 3.9f, 0.4f);      // ad en az 1,7 sn okunur (hızlansa da)
            _all.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(260f, -250f, Party.Spring(Party.K(t, 0f, 0.5f), 0.06f)) + 560f * outK * outK);
            var open = Party.K(t, 0.5f, 0.32f); _lid.localScale = new Vector3(1f, Mathf.Cos(open * open * (3f - 2f * open) * Mathf.PI * 0.5f), 1f); _lid.gameObject.SetActive(open < 1f);
            // iğne iki tur döner, 8° aşıp yeni yerin yönünde durur
            var s = Party.K(t, 0.6f, 1.05f); var turn = -760f * Party.Out(s); var wob = 0f; if (t > 1.65f) wob = 8f * Mathf.Exp(-5f * (t - 1.65f)) * Mathf.Cos((t - 1.65f) * 14f); if (Theme.ReduceMotion) { turn = -40f * Party.Out(s); wob = 0f; } _needle.localRotation = Quaternion.Euler(0f, 0f, turn + wob);
            var p = Party.K(t, 1.6f, 0.5f); _pic.localScale = Vector3.one * Party.Spring(p, 0.16f); _pic.anchoredPosition = new Vector2(0f, Mathf.Lerp(-40f, 0f, Party.Out(p))); _name.Set(Party.K(t, 1.95f, 0.45f));
            if (At(0.52f)) Audio.Sfx.Knock(0); for (var i = 0; i < 4; i++) if (At(0.7f + i * 0.2f)) Audio.Sfx.Count(i / 4f);
            if (At(1.62f)) { Audio.Sfx.Harp(0); Party.Ring(_all, new Color(1f, 0.85f, 0.45f), Size * 1.05f, 0.5f); PartyBits.Burst(_root, RectTransformUtility.WorldToScreenPoint(null, _all.position), PartyBits.Green, 16, new Vector2(0f, 260f), 620f, 2.2f); Audio.Haptics.Medium(); }
            if (At(1.74f)) Audio.Sfx.Harp(2); if (At(1.86f)) Audio.Sfx.Harp(4); if (At(2.02f)) Audio.Sfx.Harp(7); if (At(2.5f)) Party.Sweep(_body.GetComponent<Image>()); if (outK >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Rozet: ağaç diliminden madalyon halatla iner ve salınır, üstüne deniz yıldızı damga gibi basılır, tabelada adı açılır, halat yukarı çeker.</summary>
    public sealed class BadgeMoment : MonoBehaviour
    {
        private RectTransform _root, _swing, _disc, _star; private Party.Unroll _name; private float _t, _was, _speed, _read; private const float Size = 270f, Rope = 420f;

        public static void Show(Transform overlay, string name) => PartyQueue.Add(overlay, r => r.gameObject.AddComponent<BadgeMoment>().Build(r, name));

        private void Build(RectTransform root, string name)
        {
            _root = root; _speed = Party.Speed("badge"); _swing = Ui.Rect(root, "Swing", new Vector2(0.5f, 1f), new Vector2(10f, 10f), new Vector2(0f, 460f));
            for (var i = 0; i < 2; i++) Party.Put(_swing, "ip", new Vector2(0.5f, 0.5f), new Vector2(58f, 232f), new Vector2(0f, Rope - 100f - i * 226f)).preserveAspect = true;
            _disc = Party.Put(_swing, "rozet", new Vector2(0.5f, 0.5f), Vector2.one * Size, new Vector2(0f, -Size * 0.44f)).rectTransform; _star = Party.Put(_disc, "yildiz", new Vector2(0.5f, 0.46f), Vector2.one * Size * 0.44f).rectTransform; _star.localScale = Vector3.zero;
            _name = new Party.Unroll(Candy.Ribbon(_swing, name, new Vector2(0.5f, 0.5f), new Vector2(0f, -Size * 0.98f), 96f, 42)); Audio.Sfx.Play(Audio.SfxKind.Whoosh);
        }

        private bool At(float s) => _was < s && _t >= s;
        private void Update()
        {
            if (_root == null) return; _was = _t; var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); _t += dt * _speed; if (_t >= 1.52f) _read += dt; if (_read < 1.7f) _t = Mathf.Min(_t, 3.3f); var t = _t; var outK = Party.K(t, 3.3f, 0.42f);
            _swing.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(460f, -110f, Party.Spring(Party.K(t, 0f, 0.5f), 0.05f)) + 600f * outK * outK);
            _swing.localRotation = Quaternion.Euler(0f, 0f, Theme.ReduceMotion ? 0f : 7f * Mathf.Exp(-1.3f * t) * Mathf.Sin(t * 5.2f)); var hit = t - 0.92f;
            var st = Party.K(t, 0.68f, 0.24f); _star.localScale = Vector3.one * (st <= 0f ? 0f : Mathf.Lerp(2.5f, 1f, st * st)) * (hit > 0f ? Party.Punch(hit, -0.12f) : 1f); _star.GetComponent<Image>().color = new Color(1f, 1f, 1f, Mathf.Clamp01(st * 3f)); _star.localRotation = Quaternion.Euler(0f, 0f, -70f * (1f - st)); _disc.localScale = Vector3.one * Party.Punch(hit, 0.09f); _name.Set(Party.K(t, 1.1f, 0.42f));
            if (At(0.4f)) Audio.Sfx.Knock(1); if (At(0.92f)) { Audio.Sfx.Stamp(); Party.Ring(_star, new Color(1f, 0.82f, 0.4f), Size * 0.8f); PartyBits.Burst(_root, RectTransformUtility.WorldToScreenPoint(null, _star.position), PartyBits.Joy, 14, new Vector2(0f, 220f), 560f, 2f); }
            if (At(1.08f)) Audio.Sfx.Harp(1); if (At(1.2f)) Audio.Sfx.Harp(3); if (At(1.34f)) Audio.Sfx.Harp(6); if (At(1.9f)) Party.Sweep(_disc.GetComponent<Image>()); if (outK >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Oyun bitti: sonuç penceresinin yanında halata asılı gemi çanı iki kez çalar; sonra dokununca yine çalar (çocuk çanı sever).</summary>
    public sealed class ShipBell : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler
    {
        private RectTransform _me, _tongue; private float _t, _ang, _vel, _last; private bool _rang;

        public static void Hang(RectTransform root, float x)
        {
            var rt = Ui.Rect(root, "ShipBell", new Vector2(0.5f, 1f), new Vector2(20f, 20f), new Vector2(x, 420f)); Party.Put(rt, "ip", new Vector2(0.5f, 0.5f), new Vector2(50f, 200f), new Vector2(0f, 60f)); var b = rt.gameObject.AddComponent<ShipBell>(); b._me = rt;
            b._tongue = Party.Put(rt, "tokmak", new Vector2(0.5f, 0.5f), new Vector2(74f, 111f), new Vector2(0f, -214f)).rectTransform; b._tongue.pivot = new Vector2(0.5f, 1f); b._tongue.anchoredPosition = new Vector2(0f, -150f);
            Party.Put(rt, "can", new Vector2(0.5f, 0.5f), new Vector2(220f, 220f), new Vector2(0f, -130f)).raycastTarget = true;
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { if (_t > 0.9f) _vel += _ang > 0f ? -150f : 150f; }

        private void Update()
        {
            var dt = Mathf.Min(0.04f, Time.unscaledDeltaTime); _t += dt; _me.anchoredPosition = new Vector2(_me.anchoredPosition.x, Mathf.LerpUnclamped(420f, -70f, Party.Spring(Party.K(_t, 0.1f, 0.55f), 0.07f)));
            if (!_rang && _t > 0.5f) { _rang = true; _vel = Theme.ReduceMotion ? 40f : 150f; }
            _vel += (-46f * _ang - 1.25f * _vel) * dt; var was = _ang; _ang += _vel * dt; _me.localRotation = Quaternion.Euler(0f, 0f, _ang); _tongue.localRotation = Quaternion.Euler(0f, 0f, -_ang * 1.5f);
            // çan en uca varınca tokmak değer; salınım küçülünce susar
            if (Mathf.Abs(_ang) > 6f && Mathf.Sign(_vel) != Mathf.Sign(_ang) && Mathf.Sign(_last) == Mathf.Sign(_ang)) Audio.Sfx.ShipBell(Mathf.Abs(_ang) > 13f ? 0 : 1); _last = _vel;
        }
    }
}
