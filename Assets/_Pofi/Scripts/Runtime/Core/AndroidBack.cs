using Pofi.Logic.App;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Android geri tuşu (Unity'de Escape): ekrandaki geri düğmesinin kuralıyla (AppFlow.BackTarget) Evim'e ya da adaya döner;
    /// açık bir kutu (onay, ebeveyn kapısı) varsa dokunmaz, kutu kendi düğmesiyle kapanır; adada uygulamayı arka plana alır
    /// (kapatmaz). iOS ve web'de bir şey yapmaz.
    /// </summary>
    public sealed class AndroidBack : MonoBehaviour
    {
        private GameBootstrap _app;

        public void Init(GameBootstrap app) => _app = app;

#if UNITY_ANDROID && !UNITY_EDITOR
        private void Update()
        {
            if (_app == null || !Input.GetKeyDown(KeyCode.Escape) || _app.HasModal) return;
            var target = AppFlow.BackTarget(_app.Page);
            if (target.HasValue) { _app.Open(target.Value); return; }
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
