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

        /// <summary>Android geri tuşunda ne olur: çarpısı, dışarı dokunuşu ya da "Adaya dön"ü. Boşsa çocuk bir düğme seçer.</summary>
        public System.Action Back;

        private void OnEnable() { _order = Stamp(); Open.Add(this); }
        private void OnDisable() => Open.Remove(this);

        /// <summary>En üstteki pencereyi geri tuşuyla kapatır; kapatacak bir şey yoksa false.</summary>
        public static bool GoBack()
        {
            ModalMark top = null; foreach (var m in Open) if (top == null || m._order > top._order) top = m;
            if (top == null || top.Back == null) return false;
            top.Back(); return true;
        }

        /// <summary>Sıra numarası: hangisi önce açıldı.</summary>
        public static int Stamp() => ++_clock;
        public static bool Any => Open.Count > 0;
        public static bool AnyAfter(int stamp) { foreach (var m in Open) if (m._order > stamp) return true; return false; }
    }
}
