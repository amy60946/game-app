using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Çocuğa anlık bildirim için iOS köprüsü (K7 B; Plugins/iOS/PofiNative.mm PofiPush*). Yalnız iOS uygulamasında; tarayıcı /
    /// bilgisayar / düzenleyicide <see cref="Native"/> false (akış hiç başlamaz). Yerel taraf iki iş yapar: (1) istenirse iOS'un
    /// "Bildirimlere izin ver?" sorusunu açar, (2) izin varsa cihaz anahtarını (APNs) alır. Anahtar onaltılık metin olarak döner;
    /// sunucuya kaydı çağıran yapar (register_push_token). Yanıt gelmezse (ağ yok) <see cref="Timeout"/> sonra "failed".
    /// </summary>
    public sealed class PushBridge : MonoBehaviour
    {
        private const string Receiver = "PofiPush";
        private const float Timeout = 20f;
        private static PushBridge _inst;
        private Action<string, string> _done;   // (anahtar, neden: "denied" | "failed" | "off" | "unavailable")
        private Coroutine _wait;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int PofiPushAvailable();
        [DllImport("__Internal")] private static extern void PofiPushRequest(string receiver, int ask);
        [DllImport("__Internal")] private static extern string PofiPushTakeTap();
        public static bool Native { get { try { return PofiPushAvailable() == 1; } catch { return false; } } }
        /// <summary>Son dokunulan bildirimin türü ("task_reminder" …); yoksa null. Okuyunca sıfırlanır.</summary>
        public static string TakeTap() { try { return PofiPushTakeTap(); } catch { return null; } }
#else
        public static bool Native => false;
        public static string TakeTap() => null;
#endif

        /// <summary>
        /// <paramref name="ask"/> true: izin henüz sorulmadıysa iOS sorusu açılır (yalnız veli kabul ettikten sonra çağrılır).
        /// false: soru açılmaz; izin zaten verilmişse anahtar alınır, verilmemişse "off". Sonuç ana iş parçacığında.
        /// </summary>
        public static void Request(bool ask, Action<string, string> done)
        {
            if (!Native) { done?.Invoke(null, "unavailable"); return; }
            if (_inst == null)
            {
                var go = new GameObject(Receiver);
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<PushBridge>();
            }
            _inst.Begin(ask, done);
        }

        private void Begin(bool ask, Action<string, string> done)
        {
            Finish(null, "failed");   // önceki istek yanıtsız kaldıysa kapat
            _done = done;
            _wait = StartCoroutine(WaitTimeout(ask ? 120f : Timeout));   // izin sorusu ekrandayken veli düşünebilir
#if UNITY_IOS && !UNITY_EDITOR
            PofiPushRequest(Receiver, ask ? 1 : 0);
#endif
        }

        private IEnumerator WaitTimeout(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            _wait = null;
            Finish(null, "failed");
        }

        private void Finish(string token, string reason)
        {
            if (_wait != null) { StopCoroutine(_wait); _wait = null; }
            var d = _done; _done = null;
            d?.Invoke(token, reason);
        }

        // yerel taraftan (UnitySendMessage)
        public void OnPushToken(string hex) => Finish(string.IsNullOrEmpty(hex) ? null : hex.ToLowerInvariant(), string.IsNullOrEmpty(hex) ? "failed" : null);
        public void OnPushFail(string reason) => Finish(null, string.IsNullOrEmpty(reason) ? "failed" : reason);
    }
}
