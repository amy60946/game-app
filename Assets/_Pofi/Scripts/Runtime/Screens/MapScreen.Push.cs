using Pofi.Logic.App;
using Pofi.UI;
using UnityEngine;

namespace Pofi.Screens
{
    /// <summary>
    /// Çocuğa bildirim sorusu adada (ScreenBase.ChildPushAsk, GameBootstrap.PushOfferDue). İlk girişte soru arkadaş seçiminden
    /// sonra çıkar (PetSelectScreen); burası sonradan soranlar için: "Şimdi değil" diyen çocuk, eski kayıt, yeniden kurulum. Sakin
    /// bir anda çıkar, ısrar etmez: en çok iki kez, ikincisi ilk "Yaptım"dan sonra (asıl yeri TasksScreen.AskPush).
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
                var fresh = _pathKey == null || !_pathKey.StartsWith(App.State.ChildId + "|");    // uygulama yeni açıldı ya da başka çocuk: bitmiş durakları yeniden kutlama
                _pathKey = key; _pathSeen = fresh ? now : new bool[Logic.Meta.DayPath.Stops];
            }
            var stop = Logic.Meta.DayPath.Fresh(_pathSeen, now);
            if (DayPathStrip.Showing) return;
            if (_coach != null || _tray != null || PopOpen || _cine || _overview || _storyBusy || MomentOpen || StoryPlayer.Playing || LevelUpCelebration.Showing) return;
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

        /// <summary>Oyun, sandık, büyüme ya da günün yolu ekranda: kendiliğinden açılan kart bekler.</summary>
        private bool MomentOpen => _play != null || _giftOpen || ChestMoment.AnyMoment || GrowUpCard.Showing || DayPathStrip.Showing;
        private void ShowDayPath(bool[] done, int stop) => DayPathStrip.Show(App, done, stop, Ui.Portrait(App.State.PetId));

        private void UpdatePushOffer(float dt)
        {
            UpdateDayPath(dt);
            if ((_pushT -= dt) > 0f) return;
            _pushT = 5f;
            if (_pushCardOpen || !_built || !App.PushOfferDue) return;
            if (_coach != null || _tray != null || PopOpen || _cine || _overview || _storyBusy || MomentOpen || StoryPlayer.Playing || LevelUpCelebration.Showing) return;
            if (Guide.Active(App.State, App.Level)) return;   // rehber sürerken araya girmez
            ShowPushInvite();
        }

        /// <summary>
        /// Soru sırası gelmişse (eski kayıt, yeniden kurulum, ilk girişte ağ yoktu, "Yaptım"dan sonra pencere hemen kapandı) rehberin bitmesi
        /// beklenmez: rehberi yarım bırakan oyuncuya hiç çıkmıyordu. İki ipucu arasındaki boşlukta sorulur, sıradaki ipucu pencere kapanınca gelir.
        /// </summary>
        private bool PushBetweenTips()
        {
            if (_pushCardOpen) return true;
            if (!_built || !App.PushOfferDue || _overview || PopOpen || _storyBusy || MomentOpen || StageView.Hidden) return false;
            ShowPushInvite();
            return true;
        }

        /// <summary>Ayıklama (`PofiDebug pushcard`): soru önizlemede de görünsün; web'de cihaz izni istenmez.</summary>
        public void DebugPushCard() { if (_built && !_pushCardOpen) ShowPushInvite(); }

        private void ShowPushInvite(bool chosen = false)
        {
            _pushCardOpen = true;
            if (_world.Walker != null) _world.Walker.Steer(Vector2.zero);
            ChildPushAsk(() => { if (this != null) { _pushCardOpen = false; _tipGap = 0f; } }, chosen);
        }

        /// <summary>
        /// Profil menüsü › Haberler (26 Aralık 2026, Oguz: izni çocuk verir, çarpma sorusu çıkmaz): "Şimdi değil" diyen çocuk izni istediği zaman
        /// buradan verir. Kendiliğinden sorulan iki sorunun sayısına girmez.
        /// </summary>
        private void AskNews() { if (_built && !_pushCardOpen) ShowPushInvite(true); }
    }
}
