using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Sayfaların ortak görünüşü (23 Aralık 2026, kullanıcı: "eski tasarım diliyle kalan bütün ayrıntılar"): Görevler, Defter, Ayarlar ve
    /// Posta artık düz mavi fonda değil, Okti'nin ahşap çalışma masasının üstünde duran kâğıtlar, levhalar ve numune kutuları.
    /// Görseller art/ui_ada (masa.py, parcalar.py); dosya yoksa eski renkli panel çizilir.
    /// </summary>
    public static class Page
    {
        public static readonly Color Ink = Theme.Hex("#4A2C0A"), InkSoft = Theme.Hex("#8A5A22"), Cream = Theme.Hex("#FFF3D6");
        /// <summary>Kâğıt tonları: sade, onaylı (yeşil), bekleyen (mavi), bulunmamış (soluk).</summary>
        public static readonly Color Plain = Color.white, Done = new Color(0.90f, 1f, 0.84f), Waiting = new Color(0.86f, 0.94f, 1.05f), Faded = new Color(0.93f, 0.90f, 0.86f, 0.80f);

        /// <summary>Masa fonu: ekranı kaplar, oranı bozulmadan kırpılır; bütün öğelerin arkasında.</summary>
        public static void Desk(RectTransform root)
        {
            var art = Ui.Art("Art/page_desk");
            var clip = Ui.Fill(root, "Desk"); clip.SetAsFirstSibling(); clip.gameObject.AddComponent<RectMask2D>(); Bleed.Fit(clip);
            var rt = Ui.Rect(clip, "Wood", new Vector2(0.5f, 0.5f), Vector2.zero); var img = rt.gameObject.AddComponent<Image>(); img.raycastTarget = false;
            if (art == null) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; img.color = Theme.Hex("#A8794A"); return; }
            img.sprite = art; var fit = rt.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = art.rect.width / art.rect.height;
        }

        /// <summary>Büyük kâğıt: bambu çerçeve, düğümlü köşeler (sayfanın gövdesi).</summary>
        public static Image Sheet(RectTransform rt)
        {
            var img = rt.gameObject.AddComponent<Image>(); InfoBar.Paper(img); img.raycastTarget = false; Lift(img, 16f, 0.34f); return img;
        }

        /// <summary>Kâğıt fiş: ahşap köşebentli küçük kart. <paramref name="tint"/> kâğıdın tonu.</summary>
        public static Image Note(RectTransform rt, Color tint)
        {
            var img = rt.gameObject.AddComponent<Image>(); var sp = Skin.Load9("card", 84f);
            img.type = Image.Type.Sliced; img.raycastTarget = false; img.color = tint;
            if (sp != null) { img.sprite = sp; img.pixelsPerUnitMultiplier = 2.3f; rt.gameObject.AddComponent<NoteFrame>(); } else { img.sprite = Ui.Rounded; img.pixelsPerUnitMultiplier = 2f; }
            Lift(img, 7f, 0.24f); return img;
        }

        /// <summary>Koyu ahşap levha: bölüm başlığı (krem yazıyla).</summary>
        public static Image Plaque(RectTransform rt)
        {
            var img = rt.gameObject.AddComponent<Image>(); var sp = Skin.Load9("gk_nameplate", 46f);
            img.type = Image.Type.Sliced; img.raycastTarget = false;
            if (sp != null) { img.sprite = sp; img.pixelsPerUnitMultiplier = 1.15f; } else { img.sprite = Ui.Rounded; img.color = Theme.Hex("#6B4120"); img.pixelsPerUnitMultiplier = 2f; }
            Lift(img, 6f, 0.30f); return img;
        }

        /// <summary>Düğme dizisinin arkasındaki dikey tahta: yan yatırılmış tek kalas, damarı boyuna.</summary>
        public static Image Rail(RectTransform rt)
        {
            var w = Ui.Rect(rt, "Wood", new Vector2(0.5f, 0.5f), new Vector2(rt.sizeDelta.y, rt.sizeDelta.x), Vector2.zero); w.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var img = w.gameObject.AddComponent<Image>(); var sp = Skin.Load9("plank", 60f); img.type = Image.Type.Sliced; img.raycastTarget = false;
            if (sp != null) { img.sprite = sp; img.pixelsPerUnitMultiplier = 1.5f; img.color = new Color(0.90f, 0.86f, 0.83f); } else { img.sprite = Ui.Rounded; img.color = Theme.Hex("#A9703B"); }
            var s = w.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0.16f, 0.08f, 0.02f, 0.34f); s.effectDistance = new Vector2(-8f, 0f);   // çocuk 90° dönük: yerelde sola = ekranda aşağı
            return img;
        }

        /// <summary>Liste içinde bölüm başlığı: yazısı kadar geniş levha, solda.</summary>
        public static void Head(Transform list, string name, string text, Theme th, bool on = true)
        {
            var row = Ui.Row(list, name, 78f); var rt = Ui.Rect(row, "Plaque", new Vector2(0f, 0.5f), new Vector2(400f, 66f)); rt.pivot = new Vector2(0f, 0.5f);
            var img = Plaque(rt); if (!on) img.color = new Color(1f, 1f, 1f, 0.62f);
            var t = Ui.Label(rt, text, th.Font(34), on ? Cream : new Color(1f, 0.95f, 0.84f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(1160f, 60f), FontStyle.Bold); t.raycastTarget = false;
            rt.sizeDelta = new Vector2(Mathf.Min(1220f, t.preferredWidth + 108f), 66f); t.rectTransform.sizeDelta = new Vector2(rt.sizeDelta.x - 84f, 60f);
        }

        /// <summary>Numune kutusu: koleksiyon gözü. Bulunmayan soluk kalır.</summary>
        public static Image Case(RectTransform cell, bool have)
        {
            var img = cell.gameObject.AddComponent<Image>(); var sp = Skin.Plain("slot_case"); img.raycastTarget = false;
            if (sp != null) { img.sprite = sp; img.color = have ? Color.white : new Color(0.90f, 0.86f, 0.80f, 0.88f); }
            else { img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.color = have ? Cream : new Color(1f, 0.95f, 0.85f, 0.55f); }
            return img;
        }

        /// <summary>Bulunmayan eşyanın gölgesi: kâğıda çizilmiş sepya siluet.</summary>
        public static readonly Color Shade = new Color(0.33f, 0.21f, 0.10f, 0.52f);

        private static void Lift(Image img, float d, float a) { var s = img.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0.16f, 0.08f, 0.02f, a); s.effectDistance = new Vector2(0f, -d); }
    }

    /// <summary>
    /// Alçak fişte (haftanın hedefi gibi) çerçevenin köşe payı küçülür. Orta dilim birkaç piksele inince resmin en bulanık
    /// hâlinden okunuyor, yandaki çıtanın ortası kopuk görünüyordu (28 Aralık 2026).
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class NoteFrame : UnityEngine.EventSystems.UIBehaviour
    {
        protected override void OnEnable() { base.OnEnable(); Fit(); }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); Fit(); }

        private void Fit()
        {
            var h = Mathf.Min(((RectTransform)transform).rect.height, ((RectTransform)transform).rect.width); if (h < 20f || !TryGetComponent<Image>(out var img)) return;
            var m = Mathf.Clamp(Mathf.Max(2.3f, 168f / (h * 0.70f)), 2.3f, 4f);      // köşeler 84 birim: yüksekliğin en az %30'u ortaya kalır
            if (Mathf.Abs(img.pixelsPerUnitMultiplier - m) > 0.01f) img.pixelsPerUnitMultiplier = m;
        }
    }
}
