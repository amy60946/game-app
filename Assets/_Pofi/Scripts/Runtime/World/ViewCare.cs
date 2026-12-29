using Pofi.Logic.App;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Pofi.World
{
    /// <summary>Görüntü kademesini cihaza uygular (<see cref="ViewQuality"/>): çözünürlük payı, kenar yumuşatma, gölge uzaklığı, ince ayrıntı.</summary>
    public static class ViewCare
    {
        private const string Key = "pofi.view";
        private static readonly int PlainId = Shader.PropertyToID("_PofiPlain");
        private static ViewQuality _q;

        public static int Level => _q != null ? _q.Level : ViewQuality.Full;

        /// <summary>Ada açılırken: kademe uygulanır, ölçüm yeniden ısınır.</summary>
        public static void Begin()
        {
            if (_q == null)
            {
                var mb = Application.platform == RuntimePlatform.WebGLPlayer ? (Application.isMobilePlatform ? ViewQuality.PhoneWeb : 0) : SystemInfo.systemMemorySize;
                _q = new ViewQuality(mb, PlayerPrefs.GetInt(Key, -1)); Apply();
#if UNITY_2022_2_OR_NEWER
                QualitySettings.globalTextureMipmapLimit = ViewQuality.TextureDrop(mb);      // arayüz görselleri bu sınırın dışında (PofiArtImporter.Kucultme)
#endif
            }
            _q.Rest();
        }

        /// <summary>Adada her kare. Uygulama arkadayken ve yavaş çekimde ölçülmez.</summary>
        public static void Tick()
        {
            if (_q == null || !Nature.On || !Application.isFocused) return;
            if (!_q.Tick(Time.unscaledDeltaTime)) return;
            Apply(); Core.PrefsStore.TryWrite(() => PlayerPrefs.SetInt(Key, _q.Level));      // dolu tarayıcı deposu ayarın uygulanmasını engellemesin
            Debug.Log("[Pofi] görüntü kademesi " + _q.Level);
        }

        /// <summary>Ayıklama: kademeyi elle ver.</summary>
        public static void Force(int level) { _q = new ViewQuality(0, Mathf.Clamp(level, ViewQuality.Light, ViewQuality.Full)); Apply(); }

        private static void Apply()
        {
            var l = _q.Level; Shader.SetGlobalFloat(PlainId, ViewQuality.Plain(l));
            var urp = UniversalRenderPipeline.asset; if (urp == null) return;
            urp.renderScale = Application.platform == RuntimePlatform.Android ? ViewQuality.AndroidScale(l, Mathf.Min(Screen.width, Screen.height)) : ViewQuality.Scale(l); urp.msaaSampleCount = ViewQuality.Samples(l); urp.shadowDistance = ViewQuality.Shadow(l);
        }
    }
}
