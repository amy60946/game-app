using UnityEngine;
#if (UNITY_WEBGL || UNITY_IOS) && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Pofi.Audio
{
    /// <summary>
    /// Aksiyonlarda telefonun kısa, hafif titreşimi (kullanıcı isteği 15 Ekim 2026). WebGL: Plugins/WebGL/PofiHaptics.jslib
    /// (Android: vibrate; iPhone: iOS 18+ sistem dokunsal hissi). Çok sık tetiklenmez (60 ms aralık).
    /// iOS (TestFlight) derlemesi: Plugins/iOS/PofiNative.mm (UIImpactFeedbackGenerator).
    /// Android derlemesi: Plugins/Android/PofiNative.androidlib (performHapticFeedback; izin istemez).
    /// </summary>
    public static class Haptics
    {
        public static bool Enabled = true;
        /// <summary>Test için: kaç titreşim istendi.</summary>
        public static int Count { get; private set; }
        private static float _last = -1f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PofiHaptic(int ms);
#elif UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PofiHapticIOS(int strength);
        [DllImport("__Internal")] private static extern void PofiAudioPlayback();
        /// <summary>
        /// iOS: ses oturumunu "playback" yap (sessiz düğmesine rağmen ses duyulsun). Açılışta ve uygulamaya her dönüşte.
        /// Unity kendi oturumunu (ambient) açılışta ve öne gelince yeniden kurar; bu yüzden her dönüşte yeniden ayarlanır.
        /// AudioSettings.Reset kullanılmaz: kodla kurulan klipleri (müzik, efektler) siler. TestFlight'taki sessizliğin asıl
        /// nedeni sahnede AudioListener olmamasıydı (World.Stage, 19 Ekim 2026).
        /// </summary>
        public static void InitAudioSession()
        {
            try { PofiAudioPlayback(); } catch { return; }
            Music.Resume();
        }
#elif UNITY_ANDROID && !UNITY_EDITOR
        private static UnityEngine.AndroidJavaClass _android;
        private static void PofiHapticAndroid(int ms)
        {
            try
            {
                if (_android == null) _android = new UnityEngine.AndroidJavaClass("com.gameapp.pofi.PofiNative");
                using (var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity"))
                    _android.CallStatic("haptic", activity, ms >= 20);
            }
            catch { Enabled = false; }   // yerel parça yoksa sessizce kapanır
        }
#endif
#if !(UNITY_IOS && !UNITY_EDITOR)
        public static void InitAudioSession() { }
#endif

        public static void Light() => Pulse(10);
        public static void Medium() => Pulse(22);

        private static void Pulse(int ms)
        {
            if (!Enabled || Time.unscaledTime - _last < 0.06f) return;
            _last = Time.unscaledTime;
            Count++;
#if UNITY_WEBGL && !UNITY_EDITOR
            PofiHaptic(ms);
#elif UNITY_IOS && !UNITY_EDITOR
            PofiHapticIOS(ms);
#elif UNITY_ANDROID && !UNITY_EDITOR
            PofiHapticAndroid(ms);
#endif
        }
    }
}
