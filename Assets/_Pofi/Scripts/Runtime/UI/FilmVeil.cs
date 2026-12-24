using UnityEngine;
using UnityEngine.UI;

namespace Pofi.UI
{
    /// <summary>Hikâye filmine giriş ve çıkışta kısa kararma: sahne bu sırada kurulur, çocuk ışınlanmayı görmez.</summary>
    public sealed class FilmVeil : MonoBehaviour
    {
        private Image _img;
        private float _out, _idle;

        public static FilmVeil Create(Transform overlay)
        {
            var rt = Ui.Fill(overlay, "FilmVeil");
            var v = rt.gameObject.AddComponent<FilmVeil>();
            v._img = rt.gameObject.AddComponent<Image>(); v._img.color = Color.clear;   // dokunuşu da keser
            return v;
        }

        public void Set(float a) { _idle = 0f; Paint(a); }
        private void Paint(float a) => _img.color = new Color(0.03f, 0.05f, 0.1f, Mathf.Clamp01(a));
        public void Clear(float seconds) { _out = Mathf.Max(0.05f, seconds); _img.raycastTarget = false; }

        private void Update()
        {
            if (_out <= 0f) { if ((_idle += Time.unscaledDeltaTime) > 2.5f) Clear(0.4f); return; }   // sahneyi kuran ekran kapandıysa kararma kalmaz
            var a = _img.color.a - Mathf.Min(Time.unscaledDeltaTime, 0.05f) / _out; Paint(a);
            if (a <= 0f) Destroy(gameObject);
        }
    }
}
