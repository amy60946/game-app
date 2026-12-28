using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Çocuğa anlık bildirim için iOS köprüsü (K7 B; Plugins/iOS/PofiNative.mm PofiPush*) ve Android karşılığı (Plugins/Android PofiPush.java). Yalnız iOS ve Android uygulamasında; tarayıcı /
    /// bilgisayar / düzenleyicide <see cref="Native"/> false (akış hiç başlamaz). Yerel taraf iki iş yapar: (1) istenirse iOS'un
    /// "Bildirimlere izin ver?" sorusunu açar, (2) izin varsa cihaz anahtarını (APNs) alır. Anahtar onaltılık metin olarak döner;
    /// sunucuya kaydı çağıran yapar (register_push_token). Yanıt gelmezse (ağ yok) <see cref="Timeout"/> sonra "failed".
    /// </summary>
    public sealed class PushBridge : MonoBehaviour
    {
        private const string Receiver = "PofiPush";
        private const float Timeout = 20f;
        private static PushBridge _inst;
        private Action<string, string> _done;   // (anahtar, neden: "denied" | "failed" | "off" | "unasked" | "nokey" | "unavailable")
        private Coroutine _wait;
        private bool _key;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int PofiPushAvailable();
        [DllImport("__Internal")] private static extern void PofiPushRequest(string receiver, int ask, int key);
        [DllImport("__Internal")] private static extern string PofiPushTakeTap();
        public static bool Native { get { try { return PofiPushAvailable() == 1; } catch { return false; } } }
        public static bool Taps => Native;
        /// <summary>Son dokunulan bildirimin türü ("task_reminder" …); yoksa null. Okuyunca sıfırlanır.</summary>
        public static string TakeTap() { try { return PofiPushTakeTap(); } catch { return null; } }
#elif UNITY_ANDROID && !UNITY_EDITOR
        // Android (docs/android/README.md, ortak akislar.md 29): Firebase Cloud Messaging (Plugins/Android PofiPush.java). Firebase ayarı
        // derlemede yoksa (secret ANDROID_GOOGLE_SERVICES_JSON) ya da Play hizmetleri yoksa false: akış hiç başlamaz.
        private static bool? _android;
        public static bool Native
        {
            get
            {
                if (_android == null)
                {
                    try { using (var c = Java()) using (var a = AndroidActivity.Current()) _android = c.CallStatic<bool>("available", a); }
                    catch { _android = false; }
                }
                return _android.Value;
            }
        }
        public static bool Taps => true;      // dokunuş oyunun açılış bilgisinden okunur: bildirim servisi hazır olmasa da
        public static string TakeTap()
        {
            try { using (var c = Java()) using (var a = AndroidActivity.Current()) return c.CallStatic<string>("takeTap", a); }
            catch { return null; }
        }
        private static AndroidJavaClass Java() => new AndroidJavaClass("com.gameapp.pofi.PofiPush");
        private const string NotifyPermission = "android.permission.POST_NOTIFICATIONS";
        private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _main = new System.Collections.Concurrent.ConcurrentQueue<Action>();
        private void Update() { while (Foreground.Ready && _main.TryDequeue(out var a)) a(); }
        private sealed class AndroidToken : AndroidJavaProxy
        {
            private readonly PushBridge _owner;
            public AndroidToken(PushBridge owner) : base("com.gameapp.pofi.PofiPush$Callback") { _owner = owner; }
            // Java imzası: void onToken(String token, String reason). FCM anahtarı büyük/küçük harf duyarlı: olduğu gibi kalır.
            public void onToken(string token, string reason) => _owner._main.Enqueue(() => _owner.Finish(token, token == null ? "nokey" : null));
        }

        private void BeginAndroid(bool ask)
        {
            try
            {
                using (var c = Java())
                using (var a = AndroidActivity.Current())
                {
                    if (c.CallStatic<bool>("needsPermission", a))
                    {
                        if (!ask) { Finish(null, "unasked"); return; }   // Android "sorulmadı" ile "reddedildi"yi ayırmaz; yeniden istenince "denied" döner
                        var cb = new UnityEngine.Android.PermissionCallbacks();
                        cb.PermissionGranted += _ => _main.Enqueue(Token);
                        cb.PermissionDenied += _ => _main.Enqueue(() => Finish(null, "denied"));
                        UnityEngine.Android.Permission.RequestUserPermission(NotifyPermission, cb);
                        return;
                    }
                    if (!c.CallStatic<bool>("enabled", a)) { Finish(null, ask ? "denied" : "off"); return; }
                }
                Token();
            }
            catch { Finish(null, "failed"); }
        }

        private void Token()
        {
            if (!_key) { Finish("", null); return; }      // yalnız izin soruldu: Firebase'den anahtar istenmez
            try { using (var c = Java()) using (var a = AndroidActivity.Current()) c.CallStatic("token", a, new AndroidToken(this)); }
            catch { Finish(null, "failed"); }
        }
#else
        public static bool Native => false;
        public static bool Taps => false;
        public static string TakeTap() => null;
#endif

        /// <summary>
        /// <paramref name="ask"/> true: izin henüz sorulmadıysa iOS sorusu açılır (yalnız veli kabul ettikten sonra çağrılır).
        /// false: soru açılmaz; izin zaten verilmişse anahtar alınır; kapalıysa "off", hiç sorulmadıysa "unasked". Sonuç ana iş parçacığında.
        /// <paramref name="key"/> false: yalnız izin; Apple ve Google'dan cihaz anahtarı istenmez, izin varsa anahtar boş metin ("") döner. Anahtar
        /// ancak ebeveyn Moyo'da açtıysa üretilir (28 Aralık 2026). "nokey": izin var, anahtar alınamadı.
        /// </summary>
        public static void Request(bool ask, Action<string, string> done, bool key)
        {
            if (!Native) { done?.Invoke(null, "unavailable"); return; }
            if (_inst == null)
            {
                var go = new GameObject(Receiver);
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<PushBridge>();
            }
            _inst.Begin(ask, done, key);
        }

        private void Begin(bool ask, Action<string, string> done, bool key)
        {
            Finish(null, "failed");   // önceki istek yanıtsız kaldıysa kapat
            _key = key;
            _done = done;
            _wait = StartCoroutine(WaitTimeout(ask ? 120f : Timeout));   // izin sorusu ekrandayken veli düşünebilir
#if UNITY_IOS && !UNITY_EDITOR
            PofiPushRequest(Receiver, ask ? 1 : 0, _key ? 1 : 0);
#elif UNITY_ANDROID && !UNITY_EDITOR
            BeginAndroid(ask);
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
        public void OnPushGranted(string _) => Finish("", null);
        public void OnPushFail(string reason) => Finish(null, string.IsNullOrEmpty(reason) ? "failed" : reason);
    }
}
