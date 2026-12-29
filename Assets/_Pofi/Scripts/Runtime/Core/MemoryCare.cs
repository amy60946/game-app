using System.Collections;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using UnityEngine;

namespace Pofi.Core
{
    /// <summary>
    /// Kullanılmayan görsel, model ve malzemeleri bellekten bırakır; kural <see cref="MemoryPolicy"/> (testli). Önbellekler yalnız
    /// kaydı unutur: ekranda duran bir görselin sahibi vardır, bırakılmaz; yeniden gerekirse dosyadan okunur.
    /// </summary>
    public sealed class MemoryCare : MonoBehaviour
    {
        /// <summary>Karşılaştırma denemesi (PofiDebug "mem off|on|always").</summary>
        public static bool Off, Always;
        public static int Sweeps { get; private set; }

        private float _last = -9999f;
        private bool _left, _low, _busy;
        private AppPage _page = AppPage.Map;

        private void OnEnable() { Application.lowMemory += Low; }
        private void OnDisable() { Application.lowMemory -= Low; }

        private void Low() { _low = true; }

        /// <summary>Ekran değişiyor (yeni ekran kurulmadan önce çağrılır).</summary>
        public void ScreenChanging(AppPage next)
        {
            _left |= MemoryPolicy.Heavy(_page);
            _page = next;
            if (!_busy && Due()) StartCoroutine(Sweep());
        }

        private bool Due() => !Off && (Always || MemoryPolicy.ShouldSweep(_left, Time.realtimeSinceStartup - _last, SystemInfo.systemMemorySize, _low));

        private void Update()
        {
            if (_low && !_busy && Due()) StartCoroutine(Sweep());   // uyarı ekran değişmeden de gelebilir (uzun oyun)
        }

        /// <summary>Ada kurulmadan önce (yükleme kapağı arkasında): seçim ekranının beş arkadaşı bırakılır, ikisi aynı anda bellekte durmaz.</summary>
        public IEnumerator SweepNow() { while (_busy) yield return null; yield return Sweep(); }

        private IEnumerator Sweep()
        {
            _busy = true; _left = _low = false;
            yield return null; yield return null;      // eski ekran kare sonunda yok olur, yeni ekran kurulmuş olur
            // Kayıtlar yeni ekran kurulduktan sonra unutulur: o arada hızla geçilen ekranınkiler de bırakılabilsin
            UI.Ui.ForgetImages();
            World.RealAssets.ForgetUnusedModels();
            World.CosmeticModels.ForgetWear();
            World.FurLayers.Forget();
            yield return Resources.UnloadUnusedAssets();
            _last = Time.realtimeSinceStartup; Sweeps++;
            _busy = false;
        }
    }
}
