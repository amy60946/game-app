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
    /// Android'de yalnız (2) ve (3) işler.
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

        /// <summary>Ses motoru baştan kurulur. false: kurulamadı (hat meşgul), sonra yeniden denenir.</summary>
        public static bool Rebuild()
        {
            Haptics.InitAudioSession();      // oturum kapalıyken motor kurulamaz
            var ok = AudioSettings.Reset(AudioSettings.GetConfiguration());
            Haptics.InitAudioSession();
            return ok;
        }

        public static string Describe() => _me == null ? "bekçi yok" : $"saat={AudioSettings.dspTime:0.00} uyandırma={_me._watch.Revived} kurma={_me._watch.Rebuilt} görüşme={(_state & 1) != 0}";

        private static int _state;      // son okunan durum: 1 görüşme / hat meşgul, 2 ses hizmeti baştan başladı
        private bool _lost;

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        private void OnApplicationPause(bool paused) { if (!paused) _watch.Rest(Time.realtimeSinceStartupAsDouble); }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            _state = ReadState(); _lost |= (_state & 2) != 0;
            if (_lost)      // iPhone'un ses hizmeti baştan başladı: eski motor ölü
            {
                if (Rebuild()) { _lost = false; _watch.Rest(Time.realtimeSinceStartupAsDouble); } else _next = Time.unscaledTime + 3f;
                return;
            }
            switch (_watch.Step(Time.realtimeSinceStartupAsDouble, AudioSettings.dspTime, (_state & 1) != 0))
            {
                case SoundAction.Revive: Revive(); break;
                case SoundAction.Rebuild: Rebuild(); break;
                default: if (Music.On) Music.Resume(); break;
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void PofiAudioRevive();
        [DllImport("__Internal")] private static extern int PofiAudioState();
        [DllImport("__Internal")] private static extern void PofiAudioCut();
        private static int ReadState() => PofiAudioState();
        private static void Revive() => PofiAudioRevive();
        /// <summary>Yalnız deneme: görüşme gelmiş gibi sesi keser.</summary>
        public static void Cut() => PofiAudioCut();
#else
        public static void Cut() { }
#if UNITY_ANDROID && !UNITY_EDITOR
        // Android görüşme sırasında oyunun sesini kendisi yönetir; burada yalnız duran motor yeniden kurulur (kulaklık, ses hizmeti yeniden başladı)
        private static int ReadState() => 0;
        private static void Revive() => Music.Resume();
#endif
#endif
    }
}
