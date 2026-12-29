using System;
using System.Runtime.InteropServices;
using Pofi.Logic.Auth;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// QR ile oyuna bağlanma (26 Ekim 2026, kullanıcı: "QR ile ilerleriz; kodla da giriş yapılabildiği için PC'de o kullanılır";
    /// ortak akislar.md §2.0). Yalnız iOS uygulamasında: yerel kamera okuyucu (Plugins/iOS/PofiNative.mm, AVFoundation) tam ekran açılır,
    /// giriş kodunun QR'ını okuyunca kapanır (başka bağlantıda ipucu yazar, aramayı sürdürür). Tarayıcı / bilgisayar / düzenleyicide <see cref="Available"/> false: giriş ekranı kod kutusuyla kalır.
    /// Görüntü kaydedilmez, gönderilmez; yalnız okunan metin döner.
    /// </summary>
    public sealed class QrScanner : MonoBehaviour
    {
        private const string Receiver = "PofiQr";
        private static QrScanner _inst;
        private Action<string, string> _done;   // (okunan metin, iptal nedeni: "cancel" | "denied" | "nocamera" | "failed")

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int PofiQrAvailable();
        [DllImport("__Internal")] private static extern void PofiQrScan(string receiver, string title, string cancel, string hint);
        public static bool Available { get { try { return PofiQrAvailable() == 1; } catch { return false; } } }
#elif UNITY_ANDROID && !UNITY_EDITOR
        // Android (docs/android/README.md): uygulama içi ZXing okuyucusu (Plugins/Android PofiQr.java + PofiQrActivity; ağa çıkmaz,
        // görüntü kaydetmez; ortak hukuk/11 §7.1). Kamera izni okuyucu açılınca istenir (ebeveyn kapısından sonra, LoginScreen.ScanQr).
        // Kamerası olmayan cihazda false. Sonuç Java iş parçacığından gelir, Update'te ana iş parçacığına alınır.
        private static bool? _android;
        public static bool Available
        {
            get
            {
                if (_android == null)
                {
                    try { using (var c = new AndroidJavaClass("com.gameapp.pofi.PofiQr")) using (var a = AndroidActivity.Current()) _android = c.CallStatic<bool>("available", a); }
                    catch { _android = false; }
                }
                return _android.Value;
            }
        }
        private readonly System.Collections.Concurrent.ConcurrentQueue<(string text, string reason)> _results = new System.Collections.Concurrent.ConcurrentQueue<(string, string)>();
        private sealed class AndroidResult : AndroidJavaProxy
        {
            private readonly QrScanner _owner;
            public AndroidResult(QrScanner owner) : base("com.gameapp.pofi.PofiQr$Callback") { _owner = owner; }
            // Java imzası: void onResult(String text, String reason)
            public void onResult(string text, string reason) => _owner._results.Enqueue((text, reason));
        }
        private void Update()
        {
            while (Foreground.Ready && _results.TryDequeue(out var r))      // okuyucu ayrı ekrandır: dönüşte ekran oturmadan yazı değişmez
            {
                if (r.text != null) OnQrScanned(r.text);
                else OnQrCancel(r.reason == "failed" || r.reason == "denied" ? r.reason : "cancel");
            }
        }
#else
        public static bool Available => false;
#endif

        /// <summary>Kamerayı açar; sonuç ana iş parçacığında: done(metin, null) ya da done(null, neden).</summary>
        public static void Scan(string title, string cancel, string hint, Action<string, string> done)
        {
            if (!Available) { done?.Invoke(null, "nocamera"); return; }
            if (_inst == null)
            {
                var go = new GameObject(Receiver);
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<QrScanner>();
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            // okuyucu açıkken ikinci dokunuş yeni istek başlatmaz (ilk isteğin sonucu kaybolmasın)
            if (_inst._done != null) return;
#endif
            _inst._done = done;
#if UNITY_IOS && !UNITY_EDITOR
            PofiQrScan(Receiver, title, cancel, hint);
#elif UNITY_ANDROID && !UNITY_EDITOR
            try { using (var c = new AndroidJavaClass("com.gameapp.pofi.PofiQr")) using (var a = AndroidActivity.Current()) c.CallStatic("scan", a, title, new AndroidResult(_inst)); }
            catch { _inst.OnQrCancel("failed"); }
#endif
        }

        // yerel taraftan (UnitySendMessage)
        public void OnQrScanned(string text) { var d = _done; _done = null; d?.Invoke(text, null); }
        public void OnQrCancel(string reason) { var d = _done; _done = null; d?.Invoke(null, string.IsNullOrEmpty(reason) ? "cancel" : reason); }
    }

    /// <summary>
    /// <c>pofiadasi://baglan?kod=…</c> bağlantısı (telefonun kendi kamerasıyla QR okutulunca oyun açılır). Güvenlik: kod yalnız giriş
    /// kutusuna YAZILIR, giriş kendiliğinden başlamaz (başka bir sitenin bağlantısı cihazı habersizce başka hesaba bağlayamasın);
    /// oturum açıksa yok sayılır (LoginScreen yalnız oturum yokken açılır).
    /// </summary>
    public static class DeepLink
    {
        public static string PendingCode { get; private set; }
        public static event Action Arrived;
        private static bool _init;
        private static DateTime _at;
        // giriş kodu 15 dakika geçerli (ortak codes_15min): oturum açıkken gelen bağlantı sonraki çıkışta eski kodu yazmasın
        private static readonly TimeSpan Life = TimeSpan.FromMinutes(15);

        public static void Init()
        {
            if (_init) return;
            _init = true;
            Application.deepLinkActivated += Handle;
            if (!string.IsNullOrEmpty(Application.absoluteURL)) Handle(Application.absoluteURL);
        }

        private static void Handle(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(ChildCode.Scheme, StringComparison.OrdinalIgnoreCase)) return;
            var code = ChildCode.FromScan(url);
            if (code == null) return;
            PendingCode = code;
            _at = DateTime.UtcNow;
            Foreground.Run(() => Arrived?.Invoke(), true);      // uygulama daha yeni öne geliyor: hemen yazılan harfler Android'de görünmüyordu (28 Aralık 2026)
        }

        /// <summary>Bekleyen kodu bir kez verir (15 dakikadan eskiyse vermez).</summary>
        public static string Take()
        {
            var c = PendingCode;
            PendingCode = null;
            return c != null && DateTime.UtcNow - _at <= Life ? c : null;
        }
    }
}
