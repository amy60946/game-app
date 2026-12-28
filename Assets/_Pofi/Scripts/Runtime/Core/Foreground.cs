using System;
using Pofi.Logic.App;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>Öne dönüşle gelen işi ekran oturunca çalıştırır (<see cref="Settle"/>).</summary>
    public sealed class Foreground : MonoBehaviour
    {
        private static readonly Settle Rule = new Settle();
        private static bool _on;

        public static void Init(GameObject host) { if (_on) return; _on = true; host.AddComponent<Foreground>(); }

        /// <summary>Ekran oturdu mu: ilk kez çizilecek yazı kaybolmaz.</summary>
        public static bool Ready => !_on || Rule.Ready;

        /// <param name="returning">İş uygulamayı öne getiren şeyin kendisi (bağlantı): öne gelme haberi henüz gelmemiş olabilir, yine de beklenir.</param>
        public static void Run(Action job, bool returning = false) { if (!_on) { job(); return; } if (returning) Rule.Restart(); Rule.Run(job); }

        private void OnApplicationPause(bool paused) => Rule.Pause(paused);
        private void Update() => Rule.Tick(Time.unscaledDeltaTime);
    }
}
