using UnityEngine;

namespace Pofi.UI
{
    /// <summary>
    /// Klavye açıkken yazı kutusunu taşıyan kart yukarı kayar: yatay telefonda klavye ekranın üçte ikisini örtüyor, çocuk yazdığını göremiyordu
    /// (Android'de giriş kodu ve Posta; 27 Aralık 2026). Klavye kapanınca kart yerine döner.
    /// </summary>
    public sealed class KeyboardLift : MonoBehaviour
    {
        private RectTransform _move, _field, _root;
        private float _lift, _baseY;

        public static void On(RectTransform move, RectTransform field)
        {
            var k = move.gameObject.AddComponent<KeyboardLift>(); k._move = move; k._field = field; k._baseY = move.anchoredPosition.y;
        }

        private void LateUpdate()
        {
            if (_field == null) return;
            if (_root == null) { var c = GetComponentInParent<Canvas>(); if (c == null) return; _root = (RectTransform)c.rootCanvas.transform; }
            var up = 0f; var k = Mathf.Max(0.05f, _move.parent.lossyScale.y / Mathf.Max(0.0001f, _root.lossyScale.y));      // kart ölçeklenmiş bir katmandaysa
            if (TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible)
            {
                var h = _root.rect.height; var area = TouchScreenKeyboard.area.height / Mathf.Max(1f, Screen.height);   // Android çoğu zaman sıfır bildirir: telefonda %64, tablette %50 sayılır
                var top = h * (area > 0.15f && area < 0.8f ? area : Screen.width > Screen.height * 1.6f ? 0.64f : 0.5f);
                var half = _field.rect.height * 0.5f * k; var y = _root.InverseTransformPoint(_field.TransformPoint(_field.rect.center)).y - _root.rect.min.y - _lift * k;
                up = Mathf.Max(0f, Mathf.Min(top + half + 70f, h - half - 40f) - y) / k;
            }
            if (Mathf.Approximately(_lift, up)) return;
            _lift = Mathf.Lerp(_lift, up, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime)); if (Mathf.Abs(_lift - up) < 0.5f) _lift = up;
            _move.anchoredPosition = new Vector2(_move.anchoredPosition.x, _baseY + _lift);
        }
    }
}
