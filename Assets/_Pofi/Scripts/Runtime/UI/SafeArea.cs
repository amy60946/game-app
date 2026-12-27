using UnityEngine;

namespace Pofi.UI
{
    /// <summary>
    /// Çentik / Dynamic Island, ev çubuğu, Android kesik ve sistem çubukları için güvenli alan (yatay oyun): kök RectTransform'u
    /// Screen.safeArea'nın dört kenarına daraltır (platform hizalama, 21 Aralık 2026). Yalnız iPhone'da alt pay en fazla %6
    /// (ev çubuğu; eski davranış korunur). WebGL/editörde güvenli alan tüm ekran → etkisiz.
    /// </summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect _last;
        private int _w, _h;

        private void OnEnable() => Apply();
        private void Update()
        {
            if (Screen.safeArea != _last || Screen.width != _w || Screen.height != _h) Apply();
        }

        // Sol alta sabitlenmiş öğelerde anchoredPosition ebeveynin sol altından başlar.
        internal static Vector2 FromBottomLeft(RectTransform parent, Vector2 screen)
        {
            var canvas = parent.GetComponentInParent<Canvas>()?.rootCanvas;
            var camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var local)
                ? local - parent.rect.min : Vector2.zero;
        }

        private void Apply()
        {
            _last = Screen.safeArea; _w = Screen.width; _h = Screen.height;
            if (_w <= 0 || _h <= 0) return;
            var rt = (RectTransform)transform;
            var min = _last.position; var max = _last.position + _last.size;
            var bottom = min.y / _h;
#if UNITY_IOS && !UNITY_EDITOR
            // iPhone'da ev çubuğu için en fazla %6 boşluk bırak.
            if (SystemInfo.deviceModel.StartsWith("iPhone")) bottom = Mathf.Min(bottom, 0.06f);
#endif
            rt.anchorMin = new Vector2(min.x / _w, bottom);
            rt.anchorMax = new Vector2(max.x / _w, max.y / _h);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Ekran noktasını ekran kökünün (<see cref="SafeArea"/>) kendi ölçüsüne çevirir. Kök çentikli iPhone'da ekrandan dardır: nokta yalnız genişlik oranıyla
    /// çarpılınca kenarlardaki adlar, baloncuklar, ipucu ışığı ve joystick hedefinden kayıyordu (27 Aralık 2026). Dünyaya bağlı her arayüz öğesi bunu kullanır.
    /// </summary>
    internal readonly struct UiFrame
    {
        public readonly float Scale;
        private readonly Vector2 _origin;

        public UiFrame(RectTransform root)
        {
            var canvas = root.GetComponentInParent<Canvas>(); Scale = 1f / Mathf.Max(0.01f, canvas != null ? canvas.rootCanvas.scaleFactor : 1f);
            _origin = SafeArea.FromBottomLeft(root, Vector2.zero);
        }

        public float X(float screen) => screen * Scale + _origin.x;
        public float Y(float screen) => screen * Scale + _origin.y;
        public Vector2 At(Vector2 screen) => screen * Scale + _origin;
    }
}
