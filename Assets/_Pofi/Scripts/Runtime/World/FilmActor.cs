using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Film sahnesinin 3B oyuncusu (örnek, 23 Aralık 2026): iskeletsiz adalı modeli kodla oynatılır. Duruş yayla izlenir
    /// (kabarma, büzülme, eğilme, dönme), zıplama ve titreme tek seferlik eklenir. Konumu ve yönü sahne verir.
    /// </summary>
    public sealed class FilmActor : MonoBehaviour
    {
        private Transform _model;
        private Vector3 _pos0, _scale0;
        private float _puff = 1f, _puffV, _lean, _leanV, _yaw, _yawV, _hop = -1f, _hopUp, _t;

        /// <summary>Hedef duruş: 1 olağan, 1,3 kabarmış, 0,7 büzülmüş.</summary>
        public float Puff = 1f;
        /// <summary>Öne (+) ya da arkaya (−) eğilme, derece.</summary>
        public float Lean;
        public float Yaw;
        public float Shiver, Float;
        public Vector3 At;
        public float Height { get; private set; }

        public static FilmActor Create(Transform parent, string model, Vector3 local, float height, float yaw)
        {
            var root = new GameObject("film_" + model).transform;
            root.SetParent(parent, false);
            root.localPosition = local;
            var m = RealAssets.Env(model, root, height);
            if (m == null) { Destroy(root.gameObject); return null; }
            var a = root.gameObject.AddComponent<FilmActor>();
            a._model = m; a._pos0 = m.localPosition; a._scale0 = m.localScale; a.At = local; a.Height = height;
            a.Yaw = a._yaw = yaw; a.Late();
            return a;
        }

        /// <summary>Tek kişilik planda ötekiler kadrajın kenarında kesik durmasın diye çizilmez; durmaya devam eder.</summary>
        public void Show(bool on) { foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on; }

        public void Hop(float up = 0.35f) { _hop = 0f; _hopUp = up; }

        /// <summary>Duruşu hemen al (sahneye girmeden önce).</summary>
        public void Snap(float puff) { Puff = _puff = puff; _puffV = 0f; }

        private void LateUpdate() => Late();

        private void Late()
        {
            var dt = Mathf.Min(Time.deltaTime, 0.04f);
            _t += dt;
            Spring(ref _puff, ref _puffV, Puff, 190f, 13f, dt);     // hafif taşan yay: kabarma "pof" diye oturur
            Spring(ref _lean, ref _leanV, Lean, 160f, 15f, dt);
            _yaw = Mathf.SmoothDampAngle(_yaw, Yaw, ref _yawV, 0.13f, 900f, Mathf.Max(0.001f, dt));
            var up = Float > 0f ? Float + Mathf.Sin(_t * 2.1f) * 0.05f : 0f;
            var squash = 0f;
            if (_hop >= 0f)
            {
                _hop += dt / 0.5f;
                var k = Mathf.Clamp01(_hop);
                up += Mathf.Sin(k * Mathf.PI) * _hopUp;
                squash = k < 0.8f ? -0.1f * Mathf.Sin(k / 0.8f * Mathf.PI) : 0.16f * Mathf.Sin((k - 0.8f) / 0.2f * Mathf.PI);
                if (_hop >= 1f) _hop = -1f;
            }
            var breathe = Mathf.Sin(_t * 2.6f) * 0.015f;
            transform.localPosition = At + Vector3.up * up + new Vector3(Mathf.Sin(_t * 47f), 0f, Mathf.Cos(_t * 41f)) * Shiver * 0.03f;
            transform.localRotation = Quaternion.Euler(0f, _yaw, 0f) * Quaternion.Euler(_lean, 0f, Mathf.Sin(_t * 1.6f) * 2f);
            var wide = _puff * (1f + squash * 0.6f - breathe * 0.5f);
            transform.localScale = new Vector3(wide, _puff * (1f - squash + breathe), wide);
            _model.localPosition = _pos0; _model.localScale = _scale0;
        }

        private static void Spring(ref float x, ref float v, float to, float k, float damp, float dt)
        {
            v += ((to - x) * k - v * damp) * dt;
            x += v * dt;
        }
    }
}
