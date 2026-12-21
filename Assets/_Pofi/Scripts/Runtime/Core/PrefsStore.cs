using Pofi.Logic.Services;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Cihazda kalıcı küçük depo (PlayerPrefs; WebGL'de tarayıcının IndexedDB'si).
    /// Önizleme ve Mock içindir. Gerçek oturum belirteci iOS'ta Keychain'e taşınacak (FR-AUTH-2, M4).
    /// </summary>
    public sealed class PrefsStore : ISecureStore
    {
        public string Get(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        public void Set(string key, string value)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Tarayıcı deposu (IndexedDB) kota hatası verirse son başarılı kayıt kalır: bellekteki değer de eskisine döner,
            // böylece sonraki bir Save yarım/başarısız değişikliği taşımaz; oyun durmaz, bir kez uyarı yazılır.
            var previous = Get(key);
            TryWrite(() =>
            {
                try
                {
                    PlayerPrefs.SetString(key, value);
                    PlayerPrefs.Save();
                }
                catch
                {
                    if (previous == null) PlayerPrefs.DeleteKey(key);
                    else PlayerPrefs.SetString(key, previous);
                    throw;
                }
            });
#else
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private static bool _warned;
#endif
        internal static void TryWrite(System.Action write)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try { write(); }
            catch (System.Exception)
            {
                if (_warned) return;
                _warned = true;
                Debug.LogWarning("[Pofi] Tarayıcıya yazılamadı. Depolama kotası dolmuş olabilir.");
            }
#else
            write();
#endif
        }

        public void Delete(string key)
        {
            TryWrite(() =>
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            });
        }
    }
}
