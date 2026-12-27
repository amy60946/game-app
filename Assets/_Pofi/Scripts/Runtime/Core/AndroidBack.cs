using Pofi.Logic.App;
using Pofi.Screens;
using Pofi.UI;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Android geri tuşu (Unity'de Escape); karar AppFlow.Back (testli): açık kutu (onay, ebeveyn kapısı), film ya da hikâye
    /// varken dokunmaz; seviye kutlaması açıksa "Harika!" düğmesi görününce onu kapatır; giriş ve pet seçiminde, adada
    /// uygulamayı arka plana alır (kapatmaz); öteki sayfalarda ekrandaki geri düğmesinin kuralıyla Evim'e ya da adaya döner.
    /// iOS ve web'de bir şey yapmaz.
    /// </summary>
    public sealed class AndroidBack : MonoBehaviour
    {
        private GameBootstrap _app;

        public void Init(GameBootstrap app) => _app = app;

#if UNITY_ANDROID && !UNITY_EDITOR
        private void Update()
        {
            if (_app == null || !Input.GetKeyDown(KeyCode.Escape)) return;

            if (!FilmPlayer.Playing && !StoryPlayer.Playing && !LevelUpCelebration.Showing && ModalMark.GoBack()) return;      // açık pencere: çarpısı ya da "Adaya dön"ü (27 Aralık 2026: geri tuşu hiçbir şey yapmıyordu)

            // Pet seçiminde ayrı bir geri adımı yok, onay kutusu modal.
            var action = AppFlow.Back(_app.CurrentScreen, _app.Page, _app.HasModal,
                LevelUpCelebration.Showing, LevelUpCelebration.Ready, canStepBack: false,
                out var target, storyPlaying: FilmPlayer.Playing || StoryPlayer.Playing);
            switch (action)
            {
                case BackAction.CloseOverlay: LevelUpCelebration.TryCloseFromBack(); return;
                case BackAction.OpenPage: _app.Open(target); return;
                case BackAction.Background: break;
                default: return;
            }

            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    activity.Call<bool>("moveTaskToBack", true);
            }
            catch { /* olmazsa hiçbir şey yapma */ }
        }
#endif
    }
}
