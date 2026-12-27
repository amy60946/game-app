using System.Collections.Generic;
using UnityEngine;

namespace Pofi.UI
{
    /// <summary>
    /// Açık pencerenin işareti (27 Aralık 2026): Keşif Teknesi kartı açıkken arkadaki ipucu eli ve kararması kartın üstünde kalıyor, görünmeyen bir
    /// düğmeyi gösteriyordu. Pencereden önce açılmış ipucu o kapanana kadar görünmez ve dokunmayı almaz; pencerenin kendi ipucu (sonra açılan) görünür.
    /// </summary>
    public sealed class ModalMark : MonoBehaviour
    {
        private static readonly List<ModalMark> Open = new List<ModalMark>();
        private static int _clock;
        private int _order;

        private void OnEnable() { _order = Stamp(); Open.Add(this); }
        private void OnDisable() => Open.Remove(this);

        /// <summary>Sıra numarası: hangisi önce açıldı.</summary>
        public static int Stamp() => ++_clock;
        public static bool Any => Open.Count > 0;
        public static bool AnyAfter(int stamp) { foreach (var m in Open) if (m._order > stamp) return true; return false; }
    }
}
