using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pofi.Audio
{
    /// <summary>
    /// Kutlama sesleri (23 Aralık 2026, kullanıcı: "ses efektleri de eşlik etsin"). Hepsi kodla, aynı aileden: adanın ahşabı, halatı, pirinci ve
    /// arpı. Notalar Do–Re–Mi–Sol–La dizisinde (hangi sırayla çalınsa uyumlu). Her ses bir kez üretilir; en çok üç katman üst üste biner.
    /// </summary>
    public static partial class Sfx
    {
        private static readonly Dictionary<string, AudioClip> PartyClips = new Dictionary<string, AudioClip>();
        private static readonly float[] Penta = { 1f, 1.12246f, 1.25992f, 1.49831f, 1.68179f };
        private const float C5 = 523.25f, Tau = 6.2831853f;

        private static void Party(string key, float len, float vol, Func<float, float> wave)
        {
            if (Volume <= 0.001f && !_warming) return; EnsureSource();
            if (!PartyClips.TryGetValue(key, out var clip))
            {
                var n = (int)(Rate * len); var d = new float[n];
                for (var i = 0; i < n; i++) { var t = i / (float)Rate; d[i] = Mathf.Clamp(wave(t) * Mathf.Clamp01(t * 500f) * Mathf.Clamp01((len - t) * 40f), -1f, 1f); }
                clip = AudioClip.Create("party_" + key, n, 1, Rate, false); clip.SetData(d, 0); PartyClips[key] = clip;
            }
            if (!_warming) _src.PlayOneShot(clip, Volume * vol);
        }

        private static float Hz(int step) { var o = Mathf.FloorToInt(step / 5f); return C5 * Mathf.Pow(2f, o) * Penta[step - o * 5]; }

        /// <summary>Arp teli: 0 = Do5, 5 = Do6; eksi = kalın. Parmakla çekilmiş gibi parlak başlar, hızla yumuşar.</summary>
        public static void Harp(int step, float power = 1f)
        {
            step = Mathf.Clamp(step, -5, 11); var f = Hz(step);
            Party("harp" + step, 1.1f, 0.5f * power, t => (Mathf.Sin(Tau * f * t) * Mathf.Exp(-t * 4.2f) + 0.45f * Mathf.Sin(Tau * f * 2f * t) * Mathf.Exp(-t * 8f) + 0.22f * Mathf.Sin(Tau * f * 3.01f * t) * Mathf.Exp(-t * 14f) + 0.10f * Mathf.Sin(Tau * f * 5.02f * t) * Mathf.Exp(-t * 26f)) * 0.55f);
        }

        /// <summary>Tahta tok vuruşu; <paramref name="size"/> 0 küçük kapak … 2 ağır tabela.</summary>
        public static void Knock(int size = 1)
        {
            size = Mathf.Clamp(size, 0, 2); var f = new[] { 420f, 250f, 148f }[size]; var rnd = new System.Random(5 + size); var lp = 0f;
            Party("knock" + size, 0.32f, 0.75f, t => { lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * 0.3f; return (0.8f * Mathf.Sin(Tau * f * t * (1f + 0.25f * Mathf.Exp(-t * 60f))) + 0.35f * Mathf.Sin(Tau * f * 2.63f * t) * Mathf.Exp(-t * 40f)) * Mathf.Exp(-t * 19f) + lp * 0.7f * Mathf.Exp(-t * 95f); });
        }

        /// <summary>Damga: yumuşak ama dolu vuruş (deniz yıldızı yerine oturunca, rozet basılınca).</summary>
        public static void Stamp()
        {
            var rnd = new System.Random(9); var lp = 0f;
            Party("stamp", 0.6f, 0.95f, t => { lp += ((float)rnd.NextDouble() * 2f - 1f - lp) * 0.12f; return 0.9f * Mathf.Sin(Tau * (62f * t + 2.2f * (1f - Mathf.Exp(-t * 26f)))) * Mathf.Exp(-t * 8f) + lp * 1.1f * Mathf.Exp(-t * 38f) + 0.16f * Mathf.Sin(Tau * Hz(3) * t) * Mathf.Exp(-t * 7f); });
            if (!_warming) Haptics.Medium();
        }

        /// <summary>Yükselen esinti: kapaklar açılırken merak (tiz değil, dalga gibi).</summary>
        public static void Swell()
        {
            var rnd = new System.Random(21); float a = 0f, b = 0f;
            Party("swell", 0.75f, 0.55f, t => { var k = t / 0.75f; var c = 0.05f + 0.30f * k * k; a += ((float)rnd.NextDouble() * 2f - 1f - a) * c; b += (a - b) * c; return (b * 2.6f + 0.10f * Mathf.Sin(Tau * (196f * t + 130f * t * t))) * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 1.4f)); });
        }

        /// <summary>Gemi çanı: 0 dolu vuruş, 1 geri dönüşteki hafif vuruş.</summary>
        public static void ShipBell(int soft = 0)
        {
            Party("ship" + soft, 2.2f, soft == 0 ? 0.6f : 0.34f, t => { var f = 784f; return (0.50f * Mathf.Sin(Tau * f * t) * Mathf.Exp(-t * 2.0f) + 0.34f * Mathf.Sin(Tau * f * 1.004f * t) * Mathf.Exp(-t * 1.7f) + 0.26f * Mathf.Sin(Tau * f * 0.5f * t) * Mathf.Exp(-t * 2.6f) + 0.20f * Mathf.Sin(Tau * f * 2.41f * t) * Mathf.Exp(-t * 6f) + 0.10f * Mathf.Sin(Tau * f * 3.9f * t) * Mathf.Exp(-t * 13f)) * 0.75f; });
            if (soft == 0 && !_warming) Haptics.Light();
        }

        private static bool _warming;
        private static readonly Action[] Warm = { () => Knock(2), () => Knock(0), Swell, () => Harp(0), () => Harp(2), () => Harp(3), Stamp, () => Harp(5), () => Harp(7), Chord, () => Knock(1), () => Harp(4), () => Harp(6), Pearl, () => ShipBell(0), () => ShipBell(1) };
        /// <summary>Sesleri açılışta kare kare önceden üretir (ilk kutlamada takılma olmasın). Bitince false.</summary>
        public static bool WarmParty(int i) { if (i < 0 || i >= Warm.Length) return false; _warming = true; try { Warm[i](); } finally { _warming = false; } return true; }

        private static float _lastTick;
        /// <summary>Sayma tıkırtısı: iki ahşap boncuk; saniyede en çok sekiz.</summary>
        public static void Count(float k)
        {
            if (Time.unscaledTime - _lastTick < 0.12f) return; _lastTick = Time.unscaledTime; var s = Mathf.Clamp(Mathf.FloorToInt(k * 4f), 0, 3); var f = 980f + 130f * s;
            Party("count" + s, 0.07f, 0.4f, t => (Mathf.Sin(Tau * f * t) + 0.5f * Mathf.Sin(Tau * f * 2.7f * t)) * Mathf.Exp(-t * 90f) * 0.7f);
        }

        /// <summary>İnci: yuvarlak, sıcak iki ses (Do + Sol) yavaşça açılır; ailenin onayı.</summary>
        public static void Pearl()
        {
            Party("pearl", 1.8f, 0.6f, t => { var e = Mathf.Clamp01(t * 9f) * Mathf.Exp(-t * 1.9f); return (0.45f * Mathf.Sin(Tau * C5 * t) + 0.34f * Mathf.Sin(Tau * C5 * 1.498f * t) + 0.16f * Mathf.Sin(Tau * C5 * 2f * t + 0.6f * Mathf.Sin(Tau * 5f * t)) + 0.10f * Mathf.Sin(Tau * C5 * 0.5f * t)) * e; });
        }

        /// <summary>Kapanış akoru (Do–Mi–Sol–Do): büyük kutlamanın sakinleştiği an.</summary>
        public static void Chord()
        {
            Party("chord", 2.4f, 0.62f, t => { var v = 0f; for (var i = 0; i < 4; i++) { var f = C5 * (i == 0 ? 0.5f : i == 1 ? 0.62996f : i == 2 ? 0.74915f : 1f); var s = t - i * 0.035f; if (s > 0f) v += (Mathf.Sin(Tau * f * s) + 0.3f * Mathf.Sin(Tau * f * 2f * s) * Mathf.Exp(-s * 5f)) * Mathf.Exp(-s * 2.1f) * Mathf.Clamp01(s * 120f); } return v * 0.2f; });
        }
    }
}
