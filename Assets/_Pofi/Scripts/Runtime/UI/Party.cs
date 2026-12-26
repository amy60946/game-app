using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Kutlamaların ortak takımı (23 Aralık 2026, kullanıcının örnek videosu; kare kare çözümlemesi docs/YER_OYUNLARI.md). Kural: önce merak
    /// (kapalı nesne), sonra açılış, sonra ne başarıldığı, en son kazanılanlar; her parça bir öncekinin bitmesine 0,1 sn kala başlar. Nesne tam boyunu
    /// biraz aşıp oturur (ahşap az, Okti çok). Ekranı kaplayan beyaz patlama ve sarsıntı yoktur. Çizimler art/gercekci/arayuz/kutlama.py (Resources/Games/kt_*).
    /// </summary>
    public static class Party
    {
        public static Sprite Art(string name) => Ui.Art("Games/kt_" + name);

        public static Image Put(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset = default)
        {
            var rt = Ui.Rect(parent, name, anchor, size, offset); var im = rt.gameObject.AddComponent<Image>(); im.sprite = Art(name); im.raycastTarget = false; im.preserveAspect = true; im.enabled = im.sprite != null; return im;
        }

        // ------------------------------------------------------------------ zaman ve hareket

        /// <summary><paramref name="t"/> anının [from, from + dur] içindeki payı (0–1).</summary>
        public static float K(float t, float from, float dur) => Mathf.Clamp01((t - from) / dur);
        public static float Out(float k) => 1f - (1f - k) * (1f - k) * (1f - k);
        /// <summary>Büyüyüp hedefi <paramref name="over"/> kadar aşar, küçük bir ikinci sekmeyle oturur. Hareketi azalt açıksa aşmaz.</summary>
        public static float Spring(float k, float over = 0.1f)
        {
            if (Theme.ReduceMotion) over = Mathf.Min(over, 0.03f); if (k >= 1f) return 1f; if (k <= 0f) return 0f;
            if (k < 0.55f) return (1f + over) * Out(k / 0.55f); if (k < 0.8f) return Mathf.SmoothStep(1f + over, 1f - over * 0.28f, (k - 0.55f) / 0.25f); return Mathf.SmoothStep(1f - over * 0.28f, 1f, (k - 0.8f) / 0.2f);
        }
        /// <summary>Vuruş: 0 anında sıkışır, hafif taşar, durulur. Çarpan (1 = durgun).</summary>
        public static float Punch(float t, float amount) => t < 0f ? 1f : 1f - (Theme.ReduceMotion ? 0.2f : 1f) * amount * Mathf.Exp(-9f * t) * Mathf.Cos(t * 24f);

        private static readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
        /// <summary>Aynı kutlama oturumda yinelendikçe kısalır: ilk tam, ikinci %70, sonrakiler %50 sürer.</summary>
        public static float Speed(string kind) { Seen.TryGetValue(kind, out var n); Seen[kind] = n + 1; return n == 0 ? 1f : n == 1 ? 1.43f : 2f; }

        // ------------------------------------------------------------------ kodla çizilen yumuşak ışıklar

        private static Sprite _glow, _streak;
        private static Sprite Make(int w, int h, Func<float, float, float> a)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "party_soft" }; var px = new Color32[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(a((x + 0.5f) / w * 2f - 1f, (y + 0.5f) / h * 2f - 1f))));
            tex.SetPixels32(px); tex.Apply(false, true); return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
        public static Sprite Glow => _glow != null ? _glow : _glow = Make(128, 128, (x, y) => { var k = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)); return k * k * (3f - 2f * k); });
        private static Sprite Streak => _streak != null ? _streak : _streak = Make(64, 4, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(x)), 1.6f));

        public static Image Soft(Transform parent, Color c, Vector2 anchor, float size, Vector2 offset = default)
        {
            var rt = Ui.Rect(parent, "Glow", anchor, new Vector2(size, size), offset); var im = rt.gameObject.AddComponent<Image>(); im.sprite = Glow; im.color = c; im.raycastTarget = false; return im;
        }

        /// <summary>Tek ışık geçişi: nesnenin biçimi içinde soldan sağa kayan yumuşak parlama.</summary>
        public static void Sweep(Image target, float dur = 0.45f)
        {
            if (target == null || target.sprite == null || Theme.ReduceMotion) return;
            var hold = Ui.Fill(target.transform, "Sweep"); var m = hold.gameObject.AddComponent<Image>(); m.sprite = target.sprite; m.type = target.type == Image.Type.Sliced ? Image.Type.Sliced : Image.Type.Simple; m.pixelsPerUnitMultiplier = target.pixelsPerUnitMultiplier; m.preserveAspect = target.preserveAspect; m.raycastTarget = false;
            hold.gameObject.AddComponent<Mask>().showMaskGraphic = false; var w = target.rectTransform.rect.width; var h = target.rectTransform.rect.height;
            var s = Ui.Rect(hold, "Streak", new Vector2(0.5f, 0.5f), new Vector2(Mathf.Min(w * 0.34f, 190f), h * 1.7f)); s.localRotation = Quaternion.Euler(0f, 0f, -22f); var im = s.gameObject.AddComponent<Image>(); im.sprite = Streak; im.raycastTarget = false;
            var r = hold.gameObject.AddComponent<Run>(); r.Dur = dur; r.Step = k => { s.anchoredPosition = new Vector2(Mathf.Lerp(-0.75f, 0.75f, k) * w, 0f); im.color = new Color(1f, 0.98f, 0.88f, 0.62f * Mathf.Sin(k * Mathf.PI)); }; r.Step(0f);
        }

        /// <summary>Kazanç yerine oturunca çevresinde açılan ince halka.</summary>
        public static void Ring(Transform at, Color c, float size, float dur = 0.42f)
        {
            if (at == null) return; var rt = Ui.Rect(at, "Ring", new Vector2(0.5f, 0.5f), new Vector2(size, size)); var im = rt.gameObject.AddComponent<Image>(); im.sprite = GoldKit.Annulus; im.raycastTarget = false;
            var r = rt.gameObject.AddComponent<Run>(); r.Dur = dur; r.Step = k => { rt.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.35f, Out(k)); im.color = new Color(c.r, c.g, c.b, 0.9f * (1f - k)); }; r.Step(0f);
        }

        /// <summary>Süresi dolunca kendini silen küçük hareket.</summary>
        public sealed class Run : MonoBehaviour
        {
            public float Dur = 0.4f; public Action<float> Step; private float _t;
            private void Update() { _t += Mathf.Min(0.05f, Time.unscaledDeltaTime); Step?.Invoke(Mathf.Clamp01(_t / Dur)); if (_t >= Dur) Destroy(gameObject); }
        }

        // ------------------------------------------------------------------ kurdele ve sayı

        /// <summary>Kurdele iki yana açılır, yazısı soldan sağa belirir. <see cref="Set"/> 0–1.</summary>
        public sealed class Unroll
        {
            private readonly RectTransform _band, _clip; private readonly float _w; public readonly Text Label; public RectTransform Band => _band;
            public Unroll(Text label)
            {
                Label = label; _band = (RectTransform)label.transform.parent; _w = _band.sizeDelta.x; var h = _band.sizeDelta.y; var y = label.rectTransform.anchorMin.y;
                _clip = Ui.Rect(_band, "Clip", new Vector2(0.5f, y), new Vector2(_w, h * 1.3f)); _clip.pivot = new Vector2(0f, 0.5f); _clip.anchoredPosition = new Vector2(-_w * 0.5f, 0f); _clip.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(50, 0);
                var rt = label.rectTransform; rt.SetParent(_clip, false); rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.anchoredPosition = new Vector2(_w * 0.5f, 0f); Set(0f);
            }
            public void Set(float k)
            {
                _band.gameObject.SetActive(k > 0f); if (k <= 0f) return; var b = Spring(Mathf.Clamp01(k / 0.62f), 0.05f);
                _band.sizeDelta = new Vector2(Mathf.Max(_w * 0.28f, _w * b), _band.sizeDelta.y); _clip.anchoredPosition = new Vector2(-_w * 0.5f, 0f); _clip.sizeDelta = new Vector2((_w + 60f) * K(k, 0.22f, 0.78f), _clip.sizeDelta.y);
            }
        }

        /// <summary>Eski değer yukarı kayar, yenisi alttan gelip büyüyerek oturur.</summary>
        public static void Roll(Text t, string next)
        {
            if (t == null) return; if (Theme.ReduceMotion) { t.text = next; return; } var rt = t.rectTransform; var at = rt.anchoredPosition; var c = t.color; var swapped = false;
            var r = new GameObject("Roll").AddComponent<Run>(); r.transform.SetParent(rt.parent, false); r.Dur = 0.42f;
            r.Step = k =>
            {
                if (rt == null) return;
                if (k < 0.32f) { var a = k / 0.32f; rt.anchoredPosition = at + new Vector2(0f, 34f * a * a); t.color = new Color(c.r, c.g, c.b, 1f - a); return; }
                if (!swapped) { swapped = true; t.text = next; }
                var b = (k - 0.32f) / 0.68f; rt.anchoredPosition = at + new Vector2(0f, -34f * (1f - Out(Mathf.Clamp01(b * 2f)))); t.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(b * 3f)); rt.localScale = Vector3.one * (k >= 1f ? 1f : 1f + 0.16f * Mathf.Sin(Mathf.Clamp01(b) * Mathf.PI));
            };
        }

        /// <summary>Sayı artarak gelir (boncuk tıkırtısıyla). <paramref name="show"/> her değerde yazıyı kurar.</summary>
        public static void CountUp(Transform host, int to, float dur, Action<int> show)
        {
            if (to <= 1 || Theme.ReduceMotion) { show(to); return; } show(0); var last = 0; var r = new GameObject("Count").AddComponent<Run>(); r.transform.SetParent(host, false); r.Dur = dur;
            r.Step = k => { var v = k >= 1f ? to : Mathf.FloorToInt(to * Out(k)); if (v == last) return; last = v; show(v); Audio.Sfx.Count(k); };
        }
    }

    /// <summary>Konfeti türleri: hepsi adadan. Renkli olanlar açık tonda çizilir, renk burada verilir.</summary>
    public enum Bit { Strip, Leaf, Petal, Shell, Pearl, Bubble, Star }

    /// <summary>
    /// Kutlama parçacıkları (projede parçacık modülü yok). Parçalar hızla saçılır, sonra havada asılı kalıp salınarak süzülür: örnekteki "etrafta
    /// kalan konfeti" hissi. Baloncuk ve inci tanesi yükselir. Tek bileşen hepsini yürütür; aynı anda en çok 150 parça.
    /// </summary>
    public sealed class PartyBits : MonoBehaviour
    {
        private struct P { public RectTransform Rt; public Image Im; public Vector2 At, V; public float Life, Spin, Flip, Sway, Phase, Fall, Size; public Color C; public bool Turns; }
        private P[] _p; private float _t; private static int _alive;
        private static readonly string[] StripC = { "#FF7A59", "#FFC93C", "#2FB7AE", "#FFF1D2", "#6FA8FF", "#F78FB3" }, LeafC = { "#7DBB45", "#F2A63B", "#E8792F", "#F4C64F", "#4F9E4B" }, PetalC = { "#FF9EB8", "#FFD3E2", "#FFB59A", "#FFF0F3" }, ShellC = { "#FFE1CC", "#FFC9B0", "#FFF3E0", "#CFEDE8" };
        public static readonly Bit[] Joy = { Bit.Strip, Bit.Leaf, Bit.Strip, Bit.Shell, Bit.Petal, Bit.Star }, Green = { Bit.Leaf, Bit.Leaf, Bit.Petal, Bit.Strip }, Sea = { Bit.Bubble, Bit.Shell, Bit.Bubble, Bit.Star }, Warm = { Bit.Petal, Bit.Petal, Bit.Bubble };

        private static Sprite Pic(Bit b, int i, out Color c, out Vector2 size)
        {
            c = Color.white; var s = UnityEngine.Random.Range(0.8f, 1.25f);
            switch (b)
            {
                case Bit.Strip: c = Theme.Hex(StripC[i % StripC.Length]); size = new Vector2(30f, 45f) * s; return Party.Art("kon_serit");
                case Bit.Leaf: c = Theme.Hex(LeafC[i % LeafC.Length]); size = new Vector2(21f, 34f) * s; return LeafParty.Leaf;
                case Bit.Petal: c = Theme.Hex(PetalC[i % PetalC.Length]); size = new Vector2(30f, 30f) * s; return Party.Art("kon_tac");
                case Bit.Shell: c = Theme.Hex(ShellC[i % ShellC.Length]); size = new Vector2(34f, 34f) * s; return Party.Art("kon_kabuk");
                case Bit.Pearl: size = new Vector2(24f, 24f) * s; return Ui.Icon("ui_coin");
                case Bit.Bubble: size = new Vector2(34f, 34f) * s; return Party.Art("balon");
                default: size = new Vector2(32f, 32f) * s; return Party.Art("yildiz");
            }
        }

        private static PartyBits Begin(RectTransform root, int n)
        {
            var holder = Ui.Fill(root, "Bits"); var cg = holder.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; var b = holder.gameObject.AddComponent<PartyBits>(); b._p = new P[n]; _alive += n; return b;
        }

        private void Add(int i, Bit kind, Vector2 at, Vector2 v, float life)
        {
            var sp = Pic(kind, UnityEngine.Random.Range(0, 60), out var c, out var size); var r = Ui.Rect(transform, "B", new Vector2(0.5f, 0.5f), size, at); var im = r.gameObject.AddComponent<Image>(); im.sprite = sp; im.color = c; im.raycastTarget = false; im.preserveAspect = true; var up = kind == Bit.Bubble;
            _p[i] = new P { Rt = r, Im = im, At = at, V = v, C = c, Life = life * UnityEngine.Random.Range(0.75f, 1.1f), Spin = up ? 0f : UnityEngine.Random.Range(-150f, 150f), Flip = UnityEngine.Random.Range(2.2f, 5f), Sway = UnityEngine.Random.Range(24f, 64f), Phase = UnityEngine.Random.value * 6.28f, Fall = up ? UnityEngine.Random.Range(60f, 120f) : kind == Bit.Pearl ? -260f : -UnityEngine.Random.Range(60f, 135f), Turns = kind == Bit.Strip || kind == Bit.Leaf || kind == Bit.Petal };
        }

        /// <summary>Bir noktadan <paramref name="v"/> yönünde saçılır (birim: tuval/sn).</summary>
        public static void Burst(RectTransform root, Vector2 screen, Bit[] kinds, int n, Vector2 v, float spread = 420f, float life = 2.6f)
        {
            if (root == null) return; if (Theme.ReduceMotion) n = Mathf.Min(n, 4); n = Mathf.Min(n, 150 - _alive); if (n <= 0) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var at); at -= root.rect.center; var b = Begin(root, n);
            for (var i = 0; i < n; i++) b.Add(i, kinds[UnityEngine.Random.Range(0, kinds.Length)], at, v * UnityEngine.Random.Range(0.45f, 1.15f) + UnityEngine.Random.insideUnitCircle * spread, life);
        }

        /// <summary>Üstten süzülerek yağar (büyük an); baloncuklar alttan yükselir.</summary>
        public static void Rain(RectTransform root, Bit[] kinds, int n, float life)
        {
            if (root == null) return; if (Theme.ReduceMotion) n = Mathf.Min(n, 10); n = Mathf.Min(n, 150 - _alive); if (n <= 0) return; var w = Mathf.Max(600f, root.rect.width); var h = Mathf.Max(400f, root.rect.height); var b = Begin(root, n);
            for (var i = 0; i < n; i++) { var k = kinds[i % kinds.Length]; var up = k == Bit.Bubble; b.Add(i, k, new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f) * w, up ? -h * 0.5f - UnityEngine.Random.Range(0f, 200f) : h * 0.5f + UnityEngine.Random.Range(0f, 260f)), new Vector2(0f, up ? 380f : -UnityEngine.Random.Range(320f, 900f)), life); }
        }

        private void Update()
        {
            var dt = Mathf.Min(0.05f, Time.unscaledDeltaTime); _t += dt; var live = false; var drag = Mathf.Exp(-2.9f * dt);
            for (var i = 0; i < _p.Length; i++)
            {
                ref var p = ref _p[i]; if (p.Rt == null) continue; if (_t >= p.Life) { p.Im.enabled = false; continue; } live = true;
                p.V.x *= drag; p.V.y = p.Fall + (p.V.y - p.Fall) * drag; p.At += p.V * dt; p.At.x += Mathf.Sin(_t * 2.1f + p.Phase) * p.Sway * dt;
                p.Rt.anchoredPosition = p.At; p.Rt.localRotation = Quaternion.Euler(0f, 0f, p.Phase * 57.3f * (p.Spin == 0f ? 0f : 1f) + p.Spin * _t); var pop = Mathf.Clamp01(_t / 0.12f); p.Rt.localScale = new Vector3(pop * (p.Turns ? Mathf.Cos(_t * p.Flip + p.Phase) : 1f), pop, 1f);
                p.Im.color = new Color(p.C.r, p.C.g, p.C.b, Mathf.Clamp01((p.Life - _t) / (p.Life * 0.25f)));
            }
            if (!live) Destroy(gameObject);
        }

        private void OnDestroy() { if (_p != null) _alive -= _p.Length; }
    }
}
