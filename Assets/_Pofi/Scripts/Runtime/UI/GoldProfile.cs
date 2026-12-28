using System;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Sol üst profil (Altın Atölye, kullanıcı onayı 22 Ekim; işleniş 1, 24 Ekim 2026): altın çerçeveli yüz madalyonu, çevresinde
    /// 4 ihtiyaç yayı (üst açlık, sağ temizlik, alt mutluluk, sol ev), köşede yıldız seviye; yanında kırmızı kurdele ad + kupa,
    /// altın kenarlı XP çubuğu ("in / gereken", parlama) ve ihtiyaç değerleri. Ada ve Evim aynı parçayı kullanır.
    /// Ayrıntı bloğu (<see cref="Detail"/>) yürürken sönebilsin diye ayrı tutulur.
    /// </summary>
    public sealed class GoldProfile
    {
        private const float G = GoldKit.K;
        public const float ArcSpan = 76f / 360f;   // her ihtiyaç bir çeyrekte 76°lik yay (taslak: 7°–83°)
        public static readonly Color[] NeedCols = { Theme.Hex("#FF8A3D"), Theme.Hex("#3FA9F5"), Theme.Hex("#FF4F8B"), Theme.Hex("#7ED957") };

        public RectTransform Ring, Detail, XpBar, Trophy;
        public CanvasGroup DetailGroup;
        public readonly Image[] Arcs = new Image[4], Glows = new Image[4];
        public readonly Text[] Values = new Text[4];
        public Text Level, Name, TrophyCount, XpText;
        public Image XpFill;

        /// <param name="needIcons">4 ihtiyacın simgeleri (yaylarla aynı sıra).</param>
        public static GoldProfile Build(RectTransform parent, string petId, string[] needIcons, Action onTap)
        {
            var p = new GoldProfile();
            var ring = Ui.Rect(parent, "Profile", new Vector2(0f, 1f), new Vector2(116f * G, 116f * G), new Vector2((20f + 58f) * G, -(12f + 58f) * G));
            p.Ring = ring;
            for (var i = 0; i < 4; i++)
            {
                var q = Ui.Fill(ring, "Need" + i);
                q.localRotation = Quaternion.Euler(0f, 0f, -(i * 90f - 38f));
                var glow = Ui.Rect(q, "Glow", new Vector2(0.5f, 0.5f), new Vector2(116f * G * 1.2f, 116f * G * 1.2f));
                p.Glows[i] = Arc(glow, new Color(1f, 0.62f, 0.2f, 0f), ArcSpan + 0.02f);
                glow.localRotation = Quaternion.Euler(0f, 0f, 3.6f);
                p.Arcs[i] = Arc(Ui.Fill(q, "Fill"), NeedCols[i], 0f);
                // yayın ortası (yerel 38°): bakım uçuşunun hedefi (GB17-2: Besle/Yıka/Oyna/Topla → ilgili gösterge)
                var pin = Ui.Rect(q, "Pin", new Vector2(0.5f, 0.5f), new Vector2(8f, 8f));
                var r = 116f * G * 0.46f;
                pin.anchoredPosition = new Vector2(Mathf.Sin(38f * Mathf.Deg2Rad), Mathf.Cos(38f * Mathf.Deg2Rad)) * r;
                RewardFlight.Register("need" + i, pin, q);
            }
            var face = Ui.Rect(ring, "Face", new Vector2(0.5f, 0.5f), new Vector2(94f * G, 94f * G));
            var inner = GoldKit.RimDisc(face, Theme.Hex("#9EE0FF"), Theme.Hex("#3E92F2"));
            var sky = Skin.Plain("gk_sky"); if (sky != null) { var bi = inner.GetComponent<Image>(); bi.sprite = sky; bi.color = Color.white; }      // arkada bulanık deniz ve gök
            var pic = Ui.Portrait(petId);
            if (pic != null)
            {
                inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pr = Ui.Rect(inner, "Pic", new Vector2(0.5f, 0.5f), new Vector2(86f * G, 86f * G), new Vector2(0f, -2f * G));
                var pi = pr.gameObject.AddComponent<Image>(); pi.sprite = pic; pi.preserveAspect = true; pi.raycastTarget = false;
            }
            var star = Ui.Rect(ring, "Star", new Vector2(1f, 0f), new Vector2(52f * G, 52f * G), new Vector2(-20f * G, 22f * G));
            var si = star.gameObject.AddComponent<Image>(); si.sprite = GoldKit.Star; si.raycastTarget = false;
            var ss = star.gameObject.AddComponent<Shadow>(); ss.effectColor = Theme.Hex("#9A5A00"); ss.effectDistance = new Vector2(0f, -2f * G);
            GoldKit.Frame3D(si, 0.7f);
            p.Level = Ui.Label(star, "", Mathf.RoundToInt(24f * G), Theme.Hex("#FFF8E4"), new Vector2(0.5f, 0.5f), new Vector2(52f * G, 52f * G), FontStyle.Bold, TextAnchor.MiddleCenter, new Vector2(0f, -3f * G));
            p.Level.raycastTarget = false; for (var i = 0; i < 2; i++) { var ol = p.Level.gameObject.AddComponent<Outline>(); ol.effectColor = Theme.Hex("#5A2E05"); ol.effectDistance = new Vector2(1.3f, -1.3f) * (G * (1f + i * 0.6f)); }      // altın yıldızın üstünde koyu sayı seçilmiyordu
            if (onTap != null)
            {
                var hit = ring.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f);
                var btn = ring.gameObject.AddComponent<Button>(); btn.targetGraphic = hit; btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => onTap());
            }

            // ayrıntı: ad kurdelesi + kupa, XP çubuğu, ihtiyaç değerleri
            var det = Ui.Rect(parent, "ProfileDetail", new Vector2(0f, 1f), new Vector2(340f * G, 112f * G), Vector2.zero);
            det.pivot = new Vector2(0f, 0.5f);
            det.anchoredPosition = new Vector2((20f + 116f + 12f) * G, -(12f + 58f) * G);
            p.Detail = det;
            p.DetailGroup = det.gameObject.AddComponent<CanvasGroup>();
            p.Name = GoldKit.Caption(det, "", 38f * G, Mathf.RoundToInt(24f * G), new Vector2(0f, 1f), Vector2.zero);
            var rib = (RectTransform)p.Name.transform.parent;
            rib.pivot = new Vector2(0f, 1f); rib.anchoredPosition = Vector2.zero; Sign(rib, 38f * G);
            p.Trophy = Ui.Rect(rib, "Trophy", new Vector2(1f, 0.5f), new Vector2(56f * G, 30f * G), new Vector2(-(26f + 28f) * G * 0.5f - 8f, 0f));
            var ti = Ui.IconImage(p.Trophy, "ui_trophy", new Vector2(0f, 0.5f), 26f * G, new Vector2(13f * G, 0f));
            if (ti != null) ti.GetComponent<Image>().raycastTarget = false;
            p.TrophyCount = Ui.Label(p.Trophy, "", Mathf.RoundToInt(18f * G), Color.white, new Vector2(1f, 0.5f), new Vector2(28f * G, 30f * G), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(-12f * G, 0f));
            SoftShade.On(p.TrophyCount, 0.7f);
            p.TrophyCount.raycastTarget = false;

            p.XpBar = Ui.Rect(det, "Xp", new Vector2(0f, 1f), new Vector2(250f * G, 28f * G));
            p.XpBar.pivot = new Vector2(0f, 1f); p.XpBar.anchoredPosition = new Vector2(0f, -(38f + 6f) * G);
            // pirinç başlıklı cam boru (25 Aralık 2026): boş boru altta, dolu boru aynı ölçüde üstte, soldan doluluk kadar görünür
            var tube = Skin.Plain("gk_bar"); var full = Skin.Plain("gk_bar_fill");
            if (tube != null && full != null)
            {
                var ti0 = Ui.Fill(p.XpBar, "Tube").gameObject.AddComponent<Image>(); ti0.sprite = tube; ti0.raycastTarget = false; GoldKit.Frame3D(ti0, 0.6f);
                p.XpFill = Ui.Fill(p.XpBar, "Fill").gameObject.AddComponent<Image>(); p.XpFill.sprite = full; p.XpFill.raycastTarget = false;
                p.XpFill.type = Image.Type.Filled; p.XpFill.fillMethod = Image.FillMethod.Horizontal; p.XpFill.fillOrigin = (int)Image.OriginHorizontal.Left; p.XpFill.fillAmount = 0f;
            }
            else
            {
                var xin = GoldKit.RimCapsule(p.XpBar, Theme.Hex("#4A2E18"), Theme.Hex("#2E1B0D"));
                xin.gameObject.AddComponent<RectMask2D>();
                var fillRt = Ui.Fill(xin, "Fill");
                fillRt.offsetMin = new Vector2(2f * G, 2f * G); fillRt.offsetMax = new Vector2(-2f * G, -2f * G);
                var fill = Ui.Fill(fillRt, "Bar");
                fill.pivot = new Vector2(0f, 0.5f);
                p.XpFill = fill.gameObject.AddComponent<Image>(); p.XpFill.raycastTarget = false;
                p.XpFill.sprite = GoldKit.Capsule(Theme.Hex("#C4F77A"), Theme.Hex("#46C23C")); p.XpFill.type = Image.Type.Sliced;
                p.XpFill.pixelsPerUnitMultiplier = 96f / Mathf.Max(1f, 28f * G - 4f * G - 4f * G);
                var shine = Ui.Rect(xin, "Shine", new Vector2(0f, 0.5f), new Vector2(40f * G, 28f * G));   // parlama süpürmesi (taslak .shine)
                var shi = shine.gameObject.AddComponent<Image>(); shi.sprite = GoldKit.Capsule(new Color(1f, 1f, 1f, 0.5f), new Color(1f, 1f, 1f, 0.15f)); shi.raycastTarget = false;
                shine.gameObject.AddComponent<ShineSweep>();
            }
            p.XpText = Ui.Label(p.XpBar, "", Mathf.RoundToInt(17.5f * G), Color.white, new Vector2(0.5f, 0.5f), new Vector2(250f * G, 28f * G), FontStyle.Bold);
            SoftShade.On(p.XpText, 0.7f).Alpha = 0.3f;
            p.XpText.raycastTarget = false;

            // 4 ihtiyaç değeri (24 Ekim 2026, kullanıcı: "biraz daha büyüt, okunmuyor"): simge 24 → 34, yazı 15 → 22 (taslak px)
            for (var i = 0; i < 4; i++)
            {
                var cell = Ui.Rect(det, "Need" + i, new Vector2(0f, 1f), new Vector2(80f * G, 34f * G));
                cell.pivot = new Vector2(0f, 1f); cell.anchoredPosition = new Vector2(i * 84f * G, -(38f + 6f + 28f + 5f) * G);
                // sayının arkasında koyu ahşap zemin: kar, kum ve açık kayada beyaz sayı kayboluyordu (28 Aralık 2026)
                var back = Ui.Rect(cell, "Back", new Vector2(0f, 0.5f), new Vector2(60f * G, 27f * G), new Vector2(46f * G, 0f)); var bi = back.gameObject.AddComponent<Image>();
                bi.sprite = GoldKit.Capsule(new Color(0.25f, 0.15f, 0.08f, 0.62f), new Color(0.17f, 0.10f, 0.05f, 0.62f)); bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 96f / (27f * G); bi.raycastTarget = false;
                var ic = Ui.IconImage(cell, needIcons[i], new Vector2(0f, 0.5f), 34f * G, new Vector2(17f * G, 0f));
                if (ic != null) GoldKit.Frame3D(ic.GetComponent<Image>(), 0.5f);
                p.Values[i] = Ui.Label(cell, "", Mathf.RoundToInt(22f * G), Color.white, new Vector2(0f, 0.5f), new Vector2(46f * G, 34f * G), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2((36f + 23f) * G, 0f));
                SoftShade.On(p.Values[i], 0.8f);
                p.Values[i].raycastTarget = false;
            }
            return p;
        }

        /// <summary>Ad tabelası: ekranın üstünden iki halatla sarkan eski tahta. Tahta kutuyla aynı boyda, halatlar yukarı uzar; yalnız yana uzar.</summary>
        private static void Sign(RectTransform box, float height)
        {
            var sp = Skin.LoadSidesOf("gk_sign", 135f / 919f); if (sp == null) return;
            var r = Ui.Fill(box, "Sign"); var h = height * 427f / 200f;      // resmin 427 px boyunun 200'ü tahta, üstü halat (oran: resim cihazda küçülmüş gelir; ad tahtanın üstüne taşıyordu)
            r.offsetMax = new Vector2(0f, h - height); r.SetAsFirstSibling();
            var im = r.gameObject.AddComponent<Image>(); im.sprite = sp; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = sp.rect.height / h; im.raycastTarget = false;
            GoldKit.Frame3D(im, 0.7f);
        }

        private static Image Arc(RectTransform rt, Color c, float fill)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GoldKit.Annulus; img.color = c; img.raycastTarget = false;
            img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Radial360; img.fillOrigin = (int)Image.Origin360.Top; img.fillClockwise = true;
            img.fillAmount = fill;
            return img;
        }

        /// <summary>
        /// Bakım uçuşu (kullanıcı GB17-2): Besle/Yıka/Oyna/Topla yapılınca küçük simgeler basılan yerden ilgili göstergenin yayına
        /// uçar (XP küreleri gibi), varınca yay zıplar. <paramref name="need"/>: 0 açlık, 1 temizlik, 2 mutluluk, 3 ev.
        /// </summary>
        public static void FlyCare(Transform overlay, int need, string icon, Vector2 fromScreen) =>
            RewardFlight.Fly(overlay, "need" + need, icon, 4, fromScreen, 58f, Audio.SfxKind.Sparkle, false);

        /// <summary>İhtiyaç değeri (0–100): yay dolar, değer yazılır; artınca yay zıplar.</summary>
        public void SetNeed(int i, float value)
        {
            var f = Mathf.Clamp(value, 0f, 100f) / 100f * ArcSpan;
            if (f > Arcs[i].fillAmount + 0.02f * ArcSpan) Bump.Play(Arcs[i].transform.parent, 0.12f);
            Arcs[i].fillAmount = f;
            Values[i].text = Mathf.RoundToInt(value).ToString();
        }

        /// <summary>Ad kurdelesi: ad + (rozet varsa) kupa ve sayısı; değişince kurdele yazıya uyar.</summary>
        public void SetName(string name, int badges)
        {
            var nb = badges.ToString();
            if (Name.text == name && TrophyCount.text == nb) return;
            Name.text = name;
            TrophyCount.text = nb;
            Trophy.gameObject.SetActive(badges > 0);
            var rib = (RectTransform)Name.transform.parent;
            var pad = 22f * G;
            var extra = badges > 0 ? 62f * G : 0f;
            rib.sizeDelta = new Vector2(Name.preferredWidth + pad * 2f + extra, rib.sizeDelta.y);
            ((RectTransform)Name.transform).anchoredPosition = new Vector2(-extra * 0.5f, 0.04f * rib.sizeDelta.y);
        }

        /// <summary>XP çubuğu ve "in / gereken" (son seviyede <paramref name="maxText"/>).</summary>
        public void SetXp(Logic.Progression.LevelTable levels, int totalXp, int level, string maxText)
        {
            Level.text = level.ToString();
            var lv = levels.LevelFor(totalXp);
            var part = levels.ProgressInLevel(totalXp);
            if (XpFill.type == Image.Type.Filled) XpFill.fillAmount = part <= 0.001f ? 0f : Mathf.Lerp(0.09f, 0.94f, part); else Ui.SetBar(XpFill, part);      // borunun iki ucu pirinç başlık
            if (lv >= levels.MaxLevel) { XpText.text = maxText; return; }
            var start = levels.TotalXpFor(lv);
            XpText.text = (totalXp - start) + " / " + (levels.TotalXpFor(lv + 1) - start);
        }
    }
}
