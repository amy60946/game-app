using System;
using System.Collections.Generic;
using Pofi.Core;
using Pofi.Logic.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Büyüme kutlaması (kullanıcı, 24 Ekim 2026: "o level atlayınca karakter dans etsin, konfetiler patlasın, belki bilgi ver"):
    /// her oyuncu çocuk Okti ile başlar; Sv 5'te ergen, Sv 10'da yetişkin olur (levels.json growth). Bu kart, sahnedeki
    /// dönüşümden sonra gelir: konfeti yağar, kırmızı kurdele "Okti büyüdü!", altında bu evrenin yenilikleri, tek yeşil düğme.
    /// Adada dönüşüm sahnesi MapScreen.GrowUp'ta (dönen eski Okti → ışık → dans eden yeni Okti).
    /// </summary>
    public sealed class GrowUpCard : MonoBehaviour
    {
        private static GrowUpCard _open;
        private Action _done;
        private float _t;
        private RectTransform _go, _root, _stage, _pet, _card;
        private readonly Image[] _bub = new Image[3];
        private LivePortrait _live;
        private Party.Unroll _title;

        public static GrowUpCard Show(GameBootstrap app, GrowthStage stage, Action done)
        {
            if (_open != null) _open.Close();      // tek kart: iki büyüme üst üste gelirse eskisi altta kalıp sonraki sayfayı örtmesin
            var root = Ui.Fill(app.Overlay.transform, "GrowUp");
            var c = root.gameObject.AddComponent<GrowUpCard>();
            c._done = done; _open = c;
            var veil = root.gameObject.AddComponent<Image>(); veil.color = new Color(0.02f, 0.06f, 0.12f, 0.18f);   // dokunmayı tutar
            var loc = app.Loc; c._root = root;
            // üç deniz camı baloncuğu üst üste genişler, sonuncusu yeni boydaki Okti'yi sarar ve patlar
            c._stage = Ui.Rect(root, "Stage", new Vector2(0.5f, 0.5f), new Vector2(560f, 560f), new Vector2(0f, 150f)); Party.Soft(c._stage, new Color(1f, 0.92f, 0.7f, 0.5f), new Vector2(0.5f, 0.5f), 900f);
            var host = Ui.Rect(c._stage, "Okti", new Vector2(0.5f, 0.5f), new Vector2(470f, 470f)); c._pet = host; c._live = LivePortrait.Create(host, app); c._live.Show("okti"); host.localScale = Vector3.zero;
            for (var i = 0; i < 3; i++) { c._bub[i] = Party.Put(c._stage, "balon", new Vector2(0.5f, 0.5f), new Vector2(600f, 600f)); c._bub[i].rectTransform.localScale = Vector3.zero; }
            var title = GoldKit.Ribbon(root, loc.Get("grow.title", app.State.PetName), GoldKit.Tone.Red, 120f, 62, new Vector2(0.5f, 1f), new Vector2(0f, -110f));
            c._title = new Party.Unroll(title);
            // bilgi kartı: krem, altın kenar; evrenin adı + yeni hareketler + kıyafet notu
            var card = Ui.Rect(root, "Info", new Vector2(0.5f, 0f), new Vector2(1060f, 250f), new Vector2(0f, 345f));
            RectTransform inner;
            if (Skin.Card != null) { var bg = card.gameObject.AddComponent<Image>(); bg.raycastTarget = false; Skin.Apply(bg, Skin.Card, 170f); bg.color = Color.white; inner = Ui.Fill(card, "In"); }   // seviye kartıyla aynı çerçeve
            else inner = GoldKit.RimCapsule(card, Theme.Hex("#FFF7E0"), Theme.Hex("#F4DEA8"), 7f);
            var key = stage == GrowthStage.Yetiskin ? "grow.yetiskin" : "grow.genc";
            var friend = app.State.PetId != "pet_13";   // "genç bir ahtapot" yalnız Okti'ye
            var t1 = Ui.Label(inner, loc.Get(friend ? key.Replace("grow.", "grow.friend_") : key, app.State.PetName), 44, Theme.Hex("#6B3F0E"), new Vector2(0.5f, 0.74f), new Vector2(960f, 64f), FontStyle.Bold);
            t1.raycastTarget = false;
            var t2 = Ui.Label(inner, loc.Get(key + "_moves"), 32, Theme.Hex("#8A5A22"), new Vector2(0.5f, 0.44f), new Vector2(960f, 50f), FontStyle.Bold);
            t2.raycastTarget = false;
            var t3 = Ui.Label(inner, loc.Get("grow.clothes"), 28, Theme.Hex("#8A5A22"), new Vector2(0.5f, 0.2f), new Vector2(960f, 46f), FontStyle.Normal);
            t3.raycastTarget = false;
            c._card = card; card.localScale = Vector3.zero;
            c._go = (RectTransform)Candy.Pill(root, Candy.Green, loc.Get("levelup.ok"), new Vector2(0.5f, 0f), new Vector2(420f, 130f), new Vector2(0f, 120f), c.Close, null, 54).transform;
            c._go.gameObject.SetActive(false);
            return c;
        }

        private void Update()
        {
            var was = _t; _t += Mathf.Min(0.05f, Time.unscaledDeltaTime); bool At(float s) => was < s && _t >= s;
            for (var i = 0; i < 3; i++)
            {
                var from = 0.1f + i * 0.34f; var last = i == 2; var k = Party.K(_t, from, 0.6f); var pop = Party.K(_t, last ? 1.55f : from + 0.6f, last ? 0.14f : 0.35f);
                _bub[i].rectTransform.localScale = Vector3.one * (Mathf.Lerp(0.15f, 0.72f + 0.14f * i, Party.Out(k)) * (1f + 0.14f * pop)); _bub[i].color = new Color(1f, 1f, 1f, k * (1f - pop)); if (At(from)) Audio.Sfx.Harp(i * 2);
            }
            _pet.localScale = Vector3.one * (Mathf.Lerp(0f, 0.72f, Party.Out(Party.K(_t, 0.75f, 0.5f))) + 0.28f * Party.Spring(Party.K(_t, 1.55f, 0.5f), 0.5f));
            if (At(1.55f)) { _live.Cheer(true); Audio.Sfx.Pearl(); Audio.Sfx.Harp(7); Audio.Haptics.Medium(); PartyBits.Burst(_root, RectTransformUtility.WorldToScreenPoint(null, _stage.position), PartyBits.Sea, 24, new Vector2(0f, 360f), 900f, 3.4f); PartyBits.Rain(_root, PartyBits.Joy, 46, 5f); }
            _title.Set(Party.K(_t, 1.8f, 0.4f)); if (At(1.95f)) Audio.Sfx.Chord(); _card.localScale = Vector3.one * Party.Spring(Party.K(_t, 2.25f, 0.4f), 0.05f); if (At(2.27f)) Audio.Sfx.Knock(1);
            if (_go != null && !_go.gameObject.activeSelf && _t > 2.9f) { _go.gameObject.SetActive(true); _go.gameObject.AddComponent<PopIn>(); }
        }

        private static int _alive;
        /// <summary>Büyüme kartı ekranda: kısa kutlamalar ve ertelenmiş seviye bekler.</summary>
        public static bool Showing => _alive > 0;
        private void OnEnable() => _alive++;
        private void OnDisable() => _alive--;

        private void Close()
        {
            Destroy(gameObject);
            var d = _done; _done = null;
            d?.Invoke();
        }
    }

    /// <summary>Büyük an yağmuru: ada konfetisi üstten süzülür (<see cref="PartyBits"/>).</summary>
    public static class Confetti
    {
        public static void Burst(Transform parent, int count, float life) => PartyBits.Rain((RectTransform)parent, PartyBits.Joy, Mathf.RoundToInt(count * 0.7f), life + 1f);
    }
}
