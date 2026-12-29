using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pofi.UI
{
    /// <summary>
    /// Sayaç düğmesi (− / +): dokununca bir adım; basılı tutunca yarım saniye sonra kendi kendine saymaya başlar ve hızlanır. Adım atılamazsa
    /// (sınıra gelindi) durur. <see cref="Add"/> adımın atılıp atılmadığını söyleyen işlevi alır.
    /// </summary>
    internal sealed class HoldStep : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Func<bool> _step; private bool _down; private int _finger; private float _next; private int _count;

        public static HoldStep Add(GameObject go, Func<bool> step) { var h = go.AddComponent<HoldStep>(); h._step = step; return h; }

        public void OnPointerDown(PointerEventData e) { if (_down) return; _down = true; _finger = e.pointerId; _count = 0; _next = Time.unscaledTime + 0.5f; Take(); }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == _finger) _down = false; }
        public void OnPointerExit(PointerEventData e) { if (e.pointerId == _finger) _down = false; }
        private void OnDisable() => _down = false;
        private void OnApplicationFocus(bool on) { if (!on) _down = false; }      // arama ya da bildirim araya girerse sayaç kendi kendine saymaz
        private void OnApplicationPause(bool off) { if (off) _down = false; }

        private void Update()
        {
            if (!_down || Time.unscaledTime < _next) return;
            _count++; _next = Time.unscaledTime + (_count > 5 ? 0.09f : 0.17f); Take();
        }

        private void Take() { if (_step != null && _step()) Audio.Haptics.Light(); else _down = false; }
    }
}
