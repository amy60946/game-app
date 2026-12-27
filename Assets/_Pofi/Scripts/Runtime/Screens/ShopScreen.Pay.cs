using System.Collections;
using Pofi.Logic.App;
using Pofi.Logic.Profile;
using Pofi.Logic.Shop;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Kıskaç'ın tepsisi (23 Aralık 2026): çocuk fiyatı 1'lik, 5'lik, 10'luk incilerle kendisi denkleştirir (sayma, toplama, para üstü). İnciye dokun ya da
    /// tepsiye sürükle; tepsideki inciye dokununca geri alınır. 13 yaş ve üstünde (C) doğrudan alınır. Kurallar: <see cref="PearlTray"/>.
    /// </summary>
    public sealed partial class ShopScreen
    {
        private World.ShopSet _set; private PearlTray _tray; private ShopView _paying; private RectTransform _trayRt; private bool _paid;
        private const string PayTip = "pearl_tray";

        private void StartPay(ShopView v)
        {
            if (_tray != null) return;   // inci tepsisi zaten açık
            if (Th.Band == AgeBand.C || v.Item.Price <= 0) { Purchase(v); return; }
            _tray = new PearlTray(v.Total, App.State.Wallet.Available); _paying = v; _paid = false; if (_coach != null) { _coach.Done(); _coach = null; }
            _set?.Nod(); DrawPay(-1); if (App.State.SeenTips.Add(PayTip)) { App.Save(); var say = T("shop.pay_tip"); _bubble.Say(say); Audio.Voice.Say(say); }
        }

        private void CancelPay()
        {
            if (_tray == null || _paid) return; _tray = null; _paying = null; Fill(); if (_guideVisit && Guide.Is(App.State, App.Level, "shop")) GuideFirstWear(); else if (_tab == Logic.Data.ItemCategory.Seed && SeedTourOn) SeedTour();
        }

        private void DrawPay(int bump)
        {
            Ui.Clear(_shelf); _shelfWidth = Ui.CanvasWidth(_shelf); const float w = 980f, h = 400f; var fit = Ui.FitScale(w * 0.5f, _shelfWidth * 0.42f - 40f); var card = Ui.Rect(_shelf, "Pay", new Vector2(0.58f, 0f), new Vector2(w, h), new Vector2(0f, 46f + h * 0.5f * fit)); card.localScale = new Vector3(fit, fit, 1f); InfoBar.Paper(card.gameObject.AddComponent<Image>());
            // fiyat: ürün simgesi ve istenen inci
            var goods = Ui.Rect(card, "Goods", new Vector2(0f, 1f), new Vector2(118f, 118f), new Vector2(112f, -96f)); Ui.IconImage(goods, _paying.Item.Id, new Vector2(0.5f, 0.5f), 118f); if (_paying.Qty > 1) Candy.Count(goods, 56f).text = "×" + _paying.Qty; Candy.Badge(card, "ui_coin", _tray.Price.ToString(), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(112f, -190f), 62f, 160f);
            var left = Ui.Label(card, _tray.Enough ? (_tray.Change > 0 ? T("shop.pay_change", _tray.Change) : T("shop.pay_done")) : T("shop.pay_left", _tray.Left), 34, InfoBar.Ink, new Vector2(0f, 0f), new Vector2(210f, 100f), FontStyle.Bold); left.rectTransform.anchoredPosition = new Vector2(112f, 88f); left.resizeTextForBestFit = true; left.resizeTextMinSize = 22; left.resizeTextMaxSize = 34;
            // tepsi: oyulmuş ahşap
            _trayRt = Ui.Rect(card, "Tray", new Vector2(0f, 1f), new Vector2(690f, 186f), new Vector2(574f, -118f)); Ui.Panel(Ui.Rect(_trayRt, "Rim", new Vector2(0.5f, 0.5f), new Vector2(690f, 186f), new Vector2(0f, -4f)), new Color(0.45f, 0.27f, 0.12f), 84f).raycastTarget = false; Ui.Panel(Ui.Rect(_trayRt, "Wood", new Vector2(0.5f, 0.5f), new Vector2(684f, 180f)), new Color(0.76f, 0.53f, 0.29f), 82f).raycastTarget = false; Ui.Panel(Ui.Rect(_trayRt, "Well", new Vector2(0.5f, 0.5f), new Vector2(646f, 144f), new Vector2(0f, -2f)), new Color(0.55f, 0.35f, 0.17f), 66f).raycastTarget = false; Ui.Panel(Ui.Rect(_trayRt, "Felt", new Vector2(0.5f, 0.5f), new Vector2(636f, 134f), new Vector2(0f, -5f)), new Color(0.35f, 0.62f, 0.64f), 62f).raycastTarget = false;
            var on = _tray.On; var step = Mathf.Min(104f, 590f / Mathf.Max(1, on.Count)); for (var i = 0; i < on.Count; i++) { var c = on[i]; var p = Pearl(_trayRt, c, new Vector2(0.5f, 0.5f), new Vector2((i - (on.Count - 1) * 0.5f) * step, -3f), false); if (i == bump) Bump.Play(p, 0.5f); if (_tray.Enough) continue; var b = p.gameObject.AddComponent<Button>(); b.targetGraphic = p.GetComponentInChildren<Image>(); b.onClick.AddListener(() => { if (_paid || _tray == null || !_tray.Remove(c)) return; Audio.Sfx.Play(Audio.SfxKind.Tap); DrawPay(-1); }); }
            // inciler: dokun ya da sürükle
            var n = _tray.Coins.Length; var hint = App.State.Counters.Totals.TryGetValue("item_bought", out var bought) && bought >= 3 ? -1 : _tray.Hint; for (var i = 0; i < n; i++)
            {
                var c = _tray.Coins[i]; var p = Pearl(card, c, new Vector2(0f, 0f), new Vector2(574f + (i - (n - 1) * 0.5f) * 150f, 96f), true); if (!_tray.CanAdd(c)) { foreach (var g in p.GetComponentsInChildren<Graphic>()) g.color *= new Color(1f, 1f, 1f, 0.38f); continue; }
                var d = p.gameObject.AddComponent<DragItem>(); d.IconId = "ui_coin"; d.Layer = Root; d.Tapped = () => Put(c); d.Dropped = pos => { if (_trayRt == null || !RectTransformUtility.RectangleContainsScreenPoint(_trayRt, pos, null)) return false; Put(c); return true; }; p.gameObject.AddComponent<PressBounce>(); if (c == hint) p.gameObject.AddComponent<Pulse>();
            }
            if (!_tray.Enough) ModalClose(card, CancelPay);
        }

        /// <summary>Üstünde sayısı yazan inci: büyük sayı büyük inci.</summary>
        private static RectTransform Pearl(RectTransform parent, int value, Vector2 anchor, Vector2 at, bool shelf)
        {
            var size = value >= 25 ? 128f : value >= 10 ? 116f : value >= 5 ? 104f : 88f; var rt = Ui.Rect(parent, "Pearl" + value, anchor, new Vector2(size, size), at); var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f); var ic = Ui.IconImage(rt, "ui_coin", new Vector2(0.5f, 0.5f), size); foreach (var g in ic != null ? ic.GetComponentsInChildren<Graphic>() : new Graphic[0]) g.raycastTarget = false; var t = Candy.Caption(rt, value.ToString(), Mathf.RoundToInt(size * 0.50f), new Vector2(0.5f, 0.5f), new Vector2(size * 1.4f, size), new Vector2(0f, 2f), new Color(0.42f, 0.27f, 0.45f)); t.raycastTarget = false; return rt;
        }

        private void Put(int coin)
        {
            if (_paid || _tray == null || !_tray.Add(coin)) return; Audio.Sfx.Note(Mathf.Min(4, _tray.On.Count - 1), false); Audio.Haptics.Light(); DrawPay(_tray.On.Count - 1); if (_tray.Enough) StartCoroutine(Settle());
        }

        private IEnumerator Settle()
        {
            _paid = true; _set?.Nod(); if (_tray.Change > 0) { var say = T("shop.pay_change_say", _tray.Change); _bubble.Say(say); Audio.Voice.Say(say); } else Audio.Sfx.Play(Audio.SfxKind.Success); yield return new WaitForSeconds(_tray.Change > 0 ? 1.2f : 0.75f); var v = _paying; _tray = null; _paying = null; _paid = false; Purchase(v);
        }
    }
}
