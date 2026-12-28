using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pofi.World
{
    /// <summary>
    /// Görünüm: Pofi/Toon malzemeleri ve hafif renk ayarı.
    /// </summary>
    public static class Look
    {
        private static Shader _toon;
        public static Shader ToonShader => _toon != null ? _toon : _toon = Shader.Find("Pofi/Toon");

        private static Volume _volume;

        /// <summary>Kamera kurulunca bir kez: renk ayarı katmanı.</summary>
        public static void Init(Camera cam)
        {
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
            var go = new GameObject("LookVolume");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            // canlı ama dengeli: hafif kontrast, doygunluk nötr (22 Ekim 2026: +12 çimeni neon yeşil yapıyordu; taslaktaki
            // doğal yeşile yaklaştırıldı), çok az sıcak ton; parlama (bloom) yok — kullanıcı uyarısı
            var color = profile.Add<ColorAdjustments>();
            color.contrast.Override(8f);
            color.saturation.Override(-2f);
            color.colorFilter.Override(new Color(1f, 0.985f, 0.96f));
            // kenarlarda çok hafif kararma: göz ortadaki pete gider
            var vig = profile.Add<Vignette>();
            vig.intensity.Override(0.16f);
            vig.smoothness.Override(0.5f);
            vig.color.Override(new Color(0.12f, 0.1f, 0.22f));
            _volume.sharedProfile = profile;
        }
    }
}
