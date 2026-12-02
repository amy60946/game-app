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

        private void UpdatePushOffer(float dt)
        {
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
