using Pofi.Logic.Audio;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Pofi.Audio
{
    /// <summary>
    /// Sesin bekçisi (26 Aralık 2026): telefon görüşmesi, Siri, alarm, kulaklık takma/çıkarma ya da ses hizmetinin yeniden başlamasından sonra
    /// oyunun sesi kendiliğinden geri gelir. Üç kat: (1) iPhone'un "kesinti bitti" haberi (PofiNative.mm), (2) ses saatini izleyen
    /// <see cref="SoundWatch"/>, (3) son çare olarak ses motorunun baştan kurulması (kodla üretilen klipler yeniden doldurulur).
    /// </summary>
    public sealed class AudioGuard : MonoBehaviour
    {
        private static AudioGuard _me;
        private readonly SoundWatch _watch = new SoundWatch();
        private float _next;

        public static void Begin()
        {
            if (_me != null) return;
            var go = new GameObject("AudioGuard"); DontDestroyOnLoad(go); _me = go.AddComponent<AudioGuard>();
            AudioSettings.OnAudioConfigurationChanged += OnChanged;
        }

        private void OnDestroy() { if (_me != this) return; _me = null; AudioSettings.OnAudioConfigurationChanged -= OnChanged; }

        /// <summary>Ses motoru yeniden kuruldu: kodla üretilen klipler boşalır, hepsi yeniden üretilir ve müzik kaldığı düzeyde sürer.</summary>
        private static void OnChanged(bool deviceChanged)
        {
            Debug.Log("[Pofi] ses motoru yeniden kuruldu" + (deviceChanged ? " (aygıt değişti)" : ""));
            Sfx.Rebuild(); Voice.Rebuild(); Music.Rebuild();
        }

        public static void Rebuild()
        {
            if (!AudioSettings.Reset(AudioSettings.GetConfiguration())) return;
            Haptics.InitAudioSession();
        }

        public static string Describe() => _me == null ? "bekçi yok" : $"saat={AudioSettings.dspTime:0.00} uyandırma={_me._watch.Revived} kurma={_me._watch.Rebuilt} görüşme={InCall}";

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PofiAudioRevive();
        [DllImport("__Internal")] private static extern int PofiAudioState();
        [DllImport("__Internal")] private static extern void PofiAudioCut();
        private static bool InCall => (PofiAudioState() & 1) != 0;
        /// <summary>Yalnız deneme: görüşme gelmiş gibi sesi keser.</summary>
        public static void Cut() => PofiAudioCut();

        private void OnApplicationPause(bool paused) { if (!paused) _watch.Rest(Time.realtimeSinceStartupAsDouble); }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            var state = PofiAudioState();
            if ((state & 2) != 0) { Rebuild(); return; }      // iPhone'un ses hizmeti baştan başladı: eski motor ölü
            switch (_watch.Step(Time.realtimeSinceStartupAsDouble, AudioSettings.dspTime, (state & 1) != 0))
            {
                case SoundAction.Revive: PofiAudioRevive(); break;
                case SoundAction.Rebuild: Rebuild(); break;
                default: if (Music.On) Music.Resume(); break;
            }
        }
#else
        private static bool InCall => false;
        public static void Cut() { }
#endif
    }
}
