using Pofi.Logic.Services;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Android: oturum belirteci Android Keystore ile şifreli saklanır (Plugins/Android/PofiNative.androidlib).
    /// PlayerPrefs'te kalmış eski değer ilk okumada şifreli depoya taşınır ve PlayerPrefs'ten silinir.
    /// Yerel parça yüklenemezse (ör. eksik derleme) SecureStore'a (Android'de PlayerPrefs) düşer; oyun durmaz.
    /// Seçim: GameBootstrap → SecureStoreFactory.Create().
    /// </summary>
    public sealed class AndroidSecureStore : ISecureStore
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly AndroidJavaClass _native = new AndroidJavaClass("com.gameapp.pofi.PofiNative");
        private static AndroidJavaObject Context
        {
            get
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    return player.GetStatic<AndroidJavaObject>("currentActivity");
            }
        }

        public string Get(string key)
        {
            using (var ctx = Context)
            {
                var value = _native.CallStatic<string>("get", ctx, key);
                if (value != null || !PlayerPrefs.HasKey(key)) return value;
                // Eski sürümden kalan düz değer: şifreli depoya taşı
                var old = PlayerPrefs.GetString(key);
                if (_native.CallStatic<bool>("set", ctx, key, old))
                {
                    PlayerPrefs.DeleteKey(key);
                    PlayerPrefs.Save();
                }
                return old;
            }
        }

        public void Set(string key, string value)
        {
            using (var ctx = Context)
            {
                if (_native.CallStatic<bool>("set", ctx, key, value)) return;
            }
            Debug.LogWarning("[Pofi] Güvenli depoya yazılamadı; PlayerPrefs kullanılıyor.");
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            using (var ctx = Context) _native.CallStatic("delete", ctx, key);
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
#else
        private readonly PrefsStore _fallback = new PrefsStore();
        public string Get(string key) => _fallback.Get(key);
        public void Set(string key, string value) => _fallback.Set(key, value);
        public void Delete(string key) => _fallback.Delete(key);
#endif
    }

    /// <summary>Platforma göre depo: Android'de Android Keystore ile şifreli, öteki platformlarda SecureStore (iOS'ta Keychain).</summary>
    public static class SecureStoreFactory
    {
        public static ISecureStore Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return new AndroidSecureStore(); }
            catch (System.Exception e) { Debug.LogWarning("[Pofi] Android güvenli depo açılamadı: " + e.Message); }
#endif
            return new SecureStore();
        }
    }
}
