using UnityEngine;

namespace Pofi.Core
{
    /// <summary>Android: oyunun etkinliği (JNI çağrılarına bağlam olarak). Çağıran <c>using</c> ile bırakır. Başka platformda kullanılmaz.</summary>
    public static class AndroidActivity
    {
        public static AndroidJavaObject Current()
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                return player.GetStatic<AndroidJavaObject>("currentActivity");
        }
    }
}
