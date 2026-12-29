using Pofi.Logic.Services;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Android: oturum belirteci Android Keystore ile şifreli saklanır (Plugins/Android/PofiNative.androidlib).
    /// PlayerPrefs'te kalmış eski değer ilk okumada şifreli depoya taşınır ve PlayerPrefs'ten silinir.
    /// Yazma hatasında oturum bellekte, diğer kayıtlar PlayerPrefs’te tutulur.
    /// Seçim: GameBootstrap → SecureStoreFactory.Create().
    /// </summary>
    public sealed class AndroidSecureStore : ISecureStore
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _native;
        private AndroidJavaClass Native => _native ??= new AndroidJavaClass("com.gameapp.pofi.PofiNative");
        private static readonly System.Collections.Generic.Dictionary<string, string> Session = new();

        private static bool IsSession(string key) =>
            key == Pofi.Logic.Services.Supabase.SupabaseAuthService.RefreshKey ||
            key == Pofi.Logic.Services.Supabase.SupabaseAuthService.ChildKey;

        private static string Marker(string key) => "pofi.pending." + key;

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
            if (Session.TryGetValue(key, out var current)) return current;
            if (PlayerPrefs.HasKey(Marker(key)))
            {
                // Yeniden açılışta eski oturumu geri yükleme.
                if (IsSession(key) || !PlayerPrefs.HasKey(key)) return null;
                var backup = PlayerPrefs.GetString(key);
                if (TryWrite(key, backup)) ClearFallback(key);
                return backup;
            }

            try
            {
                using var ctx = Context;
                var value = Native.CallStatic<string>("get", ctx, key);
                if (value != null || !PlayerPrefs.HasKey(key)) return value;
                // Geçici okuma hatasında eski düz değer şifreli kaydın üzerine yazılmasın.
                if (Native.CallStatic<bool>("hasRecord", ctx, key)) return null;
            }
            catch (System.Exception)
            {
                Debug.LogWarning("[Pofi] Güvenli depo okunamadı.");
                return null;
            }

            var old = PlayerPrefs.GetString(key);
            Set(key, old);
            return old;
        }

        private bool TryWrite(string key, string value)
        {
            try
            {
                using var ctx = Context;
                return Native.CallStatic<bool>("set", ctx, key, value);
            }
            catch (System.Exception)
            {
                return false;
            }
        }

        public void Set(string key, string value)
        {
            if (TryWrite(key, value))
            {
                ClearFallback(key);
                return;
            }

            if (IsSession(key))
            {
                Session[key] = value;
                PlayerPrefs.DeleteKey(key);
                Debug.LogWarning("[Pofi] Oturum yalnız bellekte tutuluyor. Yeniden giriş gerekebilir.");
            }
            else
            {
                PlayerPrefs.SetString(key, value);
                Debug.LogWarning("[Pofi] Güvenli depoya yazılamadı; PlayerPrefs kullanılıyor.");
            }
            PlayerPrefs.SetInt(Marker(key), 1);
            PlayerPrefs.Save();
        }

        public void Delete(string key)
        {
            try
            {
                using var ctx = Context;
                Native.CallStatic("delete", ctx, key);
                ClearFallback(key);
            }
            catch (System.Exception)
            {
                Session.Remove(key);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.SetInt(Marker(key), 1);
                PlayerPrefs.Save();
                Debug.LogWarning("[Pofi] Güvenli kayıt silinemedi, eski değer gizlendi.");
            }
        }

        /// <summary>Okunamayan kayıt da vardır (geçici Keystore hatası); sorulamazsa da var sayılır: oturum boşuna silinmesin.</summary>
        public bool Exists(string key)
        {
            if (Session.ContainsKey(key)) return true;
            if (PlayerPrefs.HasKey(Marker(key))) return !IsSession(key) && PlayerPrefs.HasKey(key);
            if (PlayerPrefs.HasKey(key)) return true;
            try
            {
                using var ctx = Context;
                return Native.CallStatic<bool>("hasRecord", ctx, key);
            }
            catch (System.Exception)
            {
                return true;
            }
        }

        private static void ClearFallback(string key)
        {
            Session.Remove(key);
            if (!PlayerPrefs.HasKey(key) && !PlayerPrefs.HasKey(Marker(key))) return;
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(Marker(key));
            PlayerPrefs.Save();
        }
#else
        private readonly PrefsStore _fallback = new PrefsStore();
        public string Get(string key) => _fallback.Get(key);
        public void Set(string key, string value) => _fallback.Set(key, value);
        public void Delete(string key) => _fallback.Delete(key);
        public bool Exists(string key) => _fallback.Exists(key);
#endif
    }

    /// <summary>Platforma göre depo: Android'de Android Keystore ile şifreli, öteki platformlarda SecureStore (iOS'ta Keychain).</summary>
    public static class SecureStoreFactory
    {
        public static ISecureStore Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidSecureStore();
#else
            return new SecureStore();
#endif
        }
    }
}
