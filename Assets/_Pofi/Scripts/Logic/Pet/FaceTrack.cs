using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Pofi.Logic.Pet
{
    /// <summary>
    /// Karakterin yüz eğrileri (24 Aralık 2026; art/arkadas/oyun.py &lt;ad&gt;_yuz.json): her klip için 17 yüz biçiminin 0–100 değerleri,
    /// ayakların yere değdiği anlar ve zıplama klibinin havada geçen bölümü. Oyunda World/PetFace uygular.
    /// </summary>
    public sealed class FaceTrack
    {
        [JsonProperty("bicim")] public string[] Shapes = new string[0];
        [JsonProperty("fps")] public float Fps = 15f;
        [JsonProperty("klip")] public Dictionary<string, float[][]> Clips = new Dictionary<string, float[][]>();
        /// <summary>Göz kapağının ön kenarının açıktan kapalıya döndüğü açı (derece); yazmayan eski modellerde 110.</summary>
        [JsonProperty("yay")] public float LidArc = 110f;
        /// <summary>Gerçekçi beden (art/arkadas/gercek.py): canlı deri ışığı, ıslak göz.</summary>
        [JsonProperty("gercek")] public bool Real;
        /// <summary>Zıplama klibinde ayağın yerden kesildiği ve yere değdiği an (sn).</summary>
        [JsonProperty("zipla")] public float[] Jump;
        /// <summary>Klip → [sol, sağ] temas anı (0..1).</summary>
        [JsonProperty("temas")] public Dictionary<string, float[]> Contacts = new Dictionary<string, float[]>();

        public static FaceTrack Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            var t = JsonConvert.DeserializeObject<FaceTrack>(json);
            return t == null || t.Shapes == null || t.Shapes.Length == 0 || t.Clips == null || t.Fps <= 0f ? null : t;
        }

        /// <summary>
        /// Göz kapağı göz küresinin üstünde yay çizer. Yarı kapalı ve kapalı biçimler doğrudan karışınca kapak kirişten gider, göz bebeği
        /// kapağın içinden çıkar (24 Aralık 2026). Kapanma payı (0 açık, 0,5 yarı, 1 kapalı) → iki biçimin yay ağırlığı (eksi olabilir).
        /// </summary>
        public static void Lid(float t, out float half, out float shut, float degrees = 110f)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            var arc = (degrees > 1f && degrees < 170f ? degrees : 110.0) * Math.PI / 180.0;
            double f = t * arc, mid = arc * 0.5;
            half = (float)(Math.Sin(f * 0.5) * Math.Sin((f - arc) * 0.5) / (Math.Sin(mid * 0.5) * Math.Sin((mid - arc) * 0.5)));
            shut = (float)(Math.Sin(f * 0.5) * Math.Sin((f - mid) * 0.5) / (Math.Sin(arc * 0.5) * Math.Sin((arc - mid) * 0.5)));
        }

        /// <summary>Klibin o anki yüzünü <paramref name="into"/> üstüne ağırlıkla ekler. Klip yoksa false.</summary>
        public bool Add(string clip, float time, bool loop, float weight, float[] into)
        {
            if (clip == null || !Clips.TryGetValue(clip, out var k) || k == null || k.Length == 0) return false;
            var f = time * Fps;
            if (f < 0f || float.IsNaN(f)) f = 0f;
            if (loop) f %= k.Length;
            var i = (int)f; int j;
            if (i >= k.Length - 1) { i = k.Length - 1; j = loop ? 0 : i; } else j = i + 1;
            var u = f - (int)f; if (i == j) u = 0f;
            var a = k[i]; var b = k[j];
            for (var s = 0; s < into.Length && s < a.Length && s < b.Length; s++) into[s] += weight * (a[s] + (b[s] - a[s]) * u);
            return true;
        }
    }
}
