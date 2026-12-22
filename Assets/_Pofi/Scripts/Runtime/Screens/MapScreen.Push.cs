using Pofi.Logic.App;
using Pofi.UI;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Çocuğa anlık bildirim daveti (K7 B; Logic.App.ChildPush, GameBootstrap.PushOfferDue). Ebeveyn Moyo'da açtıysa ve ilk macera
    /// onaylandıysa adada sakin bir anda küçük kart: "Ebeveynine göster". "Ebeveynim burada" → ebeveyn kapısı → kısa açıklama →
    /// "İzin ver" (iOS sorusu) / "İstemiyorum". Kart ısrar etmez (en çok 3 kez, aralarında en az 20 saat).
    /// </summary>
    public sealed partial class MapScreen
    {
        private float _pushT = 8f;
        private bool _pushCardOpen;

        private static string _pathKey;        // çocuk + gün: başka çocuk ya da yeni gün yolu baştan başlatır
        private static bool[] _pathSeen;
        private float _pathT = 2f;

        /// <summary>Günün yolu: yeni durak bitince, sakin anda bir kez gösterilir (oyun açılışında o ana dek bitenler sessizce sayılır).</summary>
        private void UpdateDayPath(float dt)
        {
            if ((_pathT -= dt) > 0f) return;
            _pathT = 1f;
            if (App.State == null) return;
            var now = Logic.Meta.DayPath.Done(App.State.Counters, App.LocalNow);
            var key = App.State.ChildId + "|" + Logic.Economy.XpSystem.DayNumber(App.LocalNow);
            if (_pathKey != key)
            {
                var fresh = _pathKey == null;    // uygulama yeni açıldı: bitmiş durakları yeniden kutlama
                _pathKey = key; _pathSeen = fresh ? now : new bool[Logic.Meta.DayPath.Stops];
            }
            var stop = Logic.Meta.DayPath.Fresh(_pathSeen, now);
            if (DayPathStrip.Showing) return;
            if (_coach != null || _tray != null || _cine || _overview || _storyBusy || _play != null || StoryPlayer.Playing || LevelUpCelebration.Showing) return;
            if (Guide.Active(App.State, App.Level)) { _pathSeen = now; return; }   // rehber sürerken ikinci bir yol gösterilmez
            if (stop >= 0) { _pathSeen = now; ShowDayPath(now, stop); return; }
            // takım gün kapanırken envantere girdi (GameBootstrap.RecordActivity); burada yalnız sandık gösterilir
            if (string.IsNullOrEmpty(App.State.PathGift)) return;
            var gift = App.Data.Item(App.State.PathGift);
            if (gift == null) { App.State.PathGift = null; App.Save(); return; }
            if (_giftOpen) return;
            _giftOpen = true;
            var app = App; var st = App.State;      // sandık açılırken ekran değişse de aynı kayıt temizlenir
            ChestMoment.Play(App, Ui.Icon(gift.Id), gift.Name, () =>
                { if (app != null && app.State == st) { st.PathGift = null; app.Save(); } if (this == null) return; _giftOpen = false; Toast.Post(App.Overlay.transform, Th, T("daypath.set", gift.Name)); });
        }

        private bool _giftOpen;
        private void ShowDayPath(bool[] done, int stop) => DayPathStrip.Show(App, done, stop, Ui.Portrait(App.State.PetId));

        private void UpdatePushOffer(float dt)
        {
            UpdateDayPath(dt);
            if ((_pushT -= dt) > 0f) return;
            _pushT = 5f;
            if (_pushCardOpen || !_built || !App.PushOfferDue) return;
            if (_coach != null || _tray != null || _cine || _overview || _storyBusy || StoryPlayer.Playing || LevelUpCelebration.Showing) return;
            if (Guide.Active(App.State, App.Level)) return;   // rehber sürerken araya girmez
            ShowPushInvite();
        }

        private void ShowPushInvite()
        {
            ChildPush.MarkShown(App.State.Push, App.UtcNow);
            App.Save();
            _pushCardOpen = true;
            if (_world.Walker != null) _world.Walker.Steer(Vector2.zero);
            RectTransform root = null;
            var say = T("push.invite_text");
            void Close() { _pushCardOpen = false; Audio.Voice.StopIf(say); if (root != null) Destroy(root.gameObject); }
            root = Modal(540f, out var box, true, Close);
            ModalTitle(box, T("push.invite_title"));
            ModalClose(box, Close);
            Ui.Label(box, say, Th.Font(36), Th.Text, new Vector2(0.5f, 0.6f), new Vector2(840f, 200f), FontStyle.Bold);
            Ui.Button(box, Th, T("push.invite_go"), new Vector2(0.33f, 0.17f), new Vector2(460f, 116f), () =>
            {
                Close();
                ParentGate(ChildPushExplain, msg => _toast.Say(msg));
            }, true, default, 38, false, Candy.Green);
            Ui.Button(box, Th, T("push.invite_later"), new Vector2(0.78f, 0.17f), new Vector2(260f, 116f), Close, false, default, 36, false);
            Audio.Voice.Say(say);
        }
    }
}
