using Pofi.World;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>
    /// Gezegen kapısından geçiş (K4 A; 23 Aralık 2026'da kapının içindeki ışık tüneliyle birleşti): ekran kapının içine dalar, sarmal
    /// ışıklar hızlanır, uçtaki gezegen büyüyüp ekranı doldurur; sayfa o anda değişir, tünel söner. İlk geçiş en çok 1,5 sn, sonrakiler
    /// 0,8 sn (çocuk beklemesin). Ortası hiç kararmaz, ani yüksek ses yok. Dokunmayı engeller.
    /// </summary>
    public sealed class StarTunnel : MonoBehaviour
    {
        private RawImage _img;
        private Material _mat;
        private float _t, _len;
        private System.Action _mid;
        private bool _midDone;
        private const float In = 0.22f, Out = 0.4f;

        /// <param name="seconds">Geçiş süresi (söndürme hariç).</param>
        /// <param name="midpoint">Gezegen ekranı kaplayınca (sürenin %70'i): sayfa burada değişir.</param>
        public static void Play(Transform overlay, float seconds, System.Action midpoint)
        {
            var root = Ui.Fill(overlay, "StarTunnel");
            var t = root.gameObject.AddComponent<StarTunnel>();
            t._len = Mathf.Max(0.5f, seconds); t._mid = midpoint;
            t._img = root.gameObject.AddComponent<RawImage>(); t._img.raycastTarget = true;
            var sh = Shader.Find("Pofi/Portal");
            if (sh != null) { NoiseMap.Ensure(); t._mat = new Material(sh); World.StarGate.Earth(t._mat); t._mat.SetFloat("_Full", 1f); t._mat.SetFloat("_Lit", 1f); t._mat.SetFloat("_Fade", 0f); t._img.material = t._mat; }
            else t._img.color = new Color(0.16f, 0.35f, 0.7f, 0f);
            Audio.Sfx.Play(Audio.SfxKind.Whoosh); Audio.Haptics.Light();
        }

        private void Update()
        {
            _t += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var k = Mathf.Clamp01(_t / _len);
            var fade = _t < _len ? Mathf.Clamp01(_t / In) : 1f - Mathf.Clamp01((_t - _len) / Out);
            if (_mat != null)
            {
                var r = ((RectTransform)transform).rect;
                _mat.SetFloat("_Aspect", r.height > 1f ? r.width / r.height : 1.78f);
                _mat.SetFloat("_Fade", fade);
                _mat.SetFloat("_Zoom", Theme.ReduceMotion ? 0.35f : Mathf.Pow(Mathf.Clamp01(_t / (_len * 0.95f)), 3f));
                _mat.SetFloat("_Ripple", Theme.ReduceMotion ? 0f : (1f - k) * 0.6f);
            }
            else _img.color = new Color(0.16f, 0.35f, 0.7f, fade);
            if (!_midDone && _t >= _len * 0.7f) { _midDone = true; var m = _mid; _mid = null; m?.Invoke(); }
            if (_t >= _len + Out) Destroy(gameObject);
        }

        private void OnDestroy() { if (_mat != null) Destroy(_mat); }
    }
}
