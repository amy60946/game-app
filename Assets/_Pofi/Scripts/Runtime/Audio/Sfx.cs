using System.Collections.Generic;
using UnityEngine;

namespace Pofi.Audio
{
    public enum SfxKind { Tap, Pop, Coin, Success, Fail, Whoosh, Chop, Rustle, Clink, Gain, Chime, Sparkle, Splash }

    /// <summary>
    /// Ses dosyası gelene kadar kodla üretilen kısa efektler (yumuşak "pop", coin şıngırtısı, başarı arpeji).
    /// Ses düzeyi oyuncu ayarından (<see cref="Volume"/>). WebGL'de ses ilk dokunuştan sonra başlar (tarayıcı kuralı).
    /// </summary>
    public static partial class Sfx
    {
        public static float Volume = 1f;
        private static AudioSource _src;
        private static readonly Dictionary<SfxKind, AudioClip> Clips = new Dictionary<SfxKind, AudioClip>();
        private const int Rate = 22050;

        /// <summary>Çalınan her efekt (ses kapalı olsa da): pencerede Okti'nin tepkisi (P4) bunu dinler.</summary>
        public static event System.Action<SfxKind> Played;

        public static void Play(SfxKind kind)
        {
            Played?.Invoke(kind);
            if (Volume <= 0.001f) { if (kind != SfxKind.Whoosh) Haptics.Light(); return; }
            EnsureSource();
            if (!Clips.TryGetValue(kind, out var clip)) Clips[kind] = clip = Make(kind);
            _src.PlayOneShot(clip, Volume * 0.6f);
            if (kind != SfxKind.Whoosh) Haptics.Light();   // her aksiyonda kısa hafif titreşim
        }

        private static AudioClip _bell;
        /// <summary>Tapınak çanı: derin vuruş, birbirine yakın iki kısmi sesin ağır ağır dövünen uzun çınlaması.</summary>
        public static void Bell()
        {
            if (Volume <= 0.001f) { Haptics.Medium(); return; } EnsureSource();
            if (_bell == null)
            {
                const float len = 4.2f; var n = (int)(Rate * len); var d = new float[n]; float[] part = { 1f, 1.006f, 2.02f, 2.76f, 4.1f, 5.43f }, amp = { 0.42f, 0.34f, 0.24f, 0.17f, 0.09f, 0.05f }, die = { 0.75f, 0.75f, 1.2f, 1.9f, 3.2f, 5f };
                for (var i = 0; i < n; i++) { var t = i / (float)Rate; var v = 0f; for (var k = 0; k < part.Length; k++) v += amp[k] * Mathf.Sin(6.2831853f * 131f * part[k] * t) * Mathf.Exp(-t * die[k]); d[i] = v * Mathf.Clamp01(t * 220f) * Mathf.Clamp01((len - t) * 2f); }
                _bell = AudioClip.Create("bell", n, 1, Rate, false); _bell.SetData(d, 0);
            }
            _src.PlayOneShot(_bell, Volume * 0.9f); Haptics.Medium();
        }

        private static readonly AudioClip[] Drums = new AudioClip[5];
        /// <summary>Ada davulları (festival): 0 ağaç gövdesi (kalın) · 1 hindistan cevizi (orta) · 2 bambu (tok, kısa) · 3 deniz kabuğu zili · 4 yumuşak marakas (tempo).</summary>
        public static void Drum(int kind, float power = 1f)
        {
            if (Volume <= 0.001f) { if (kind != 4) Haptics.Light(); return; } EnsureSource(); kind = Mathf.Clamp(kind, 0, 4);
            if (Drums[kind] == null)
            {
                var len = new[] { 0.55f, 0.38f, 0.22f, 0.85f, 0.09f }[kind]; var hz = new[] { 92f, 168f, 620f, 1180f, 0f }[kind]; var n = (int)(Rate * len); var d = new float[n]; float ph = 0f, ph2 = 0f, lp = 0f; var rnd = new System.Random(17 + kind);
                for (var i = 0; i < n; i++)
                {
                    var t = i / (float)Rate; var k = t / len; var noise = (float)rnd.NextDouble() * 2f - 1f; lp += (noise - lp) * 0.35f; var f = hz * (kind < 2 ? 1f + 0.9f * Mathf.Exp(-t * 34f) : 1f); ph += f * 6.2831853f / Rate; ph2 += f * (kind == 3 ? 1.503f : 2.76f) * 6.2831853f / Rate; var fade = Mathf.Pow(1f - k, kind == 3 ? 2.6f : 1.5f);
                    d[i] = kind == 4 ? (noise - lp) * 0.30f * Mathf.Sin(k * Mathf.PI) : kind == 3 ? (0.42f * Mathf.Sin(ph) + 0.30f * Mathf.Sin(ph2) + 0.16f * Mathf.Sin(ph * 2.71f)) * fade * Mathf.Clamp01(t * 400f) + (noise - lp) * 0.20f * Mathf.Exp(-t * 26f) : (0.92f * Mathf.Sin(ph) + (kind == 2 ? 0.42f : 0.22f) * Mathf.Sin(ph2) * Mathf.Exp(-t * 28f)) * fade * Mathf.Exp(-t * (kind == 2 ? 16f : 5.5f)) + lp * 0.55f * Mathf.Exp(-t * 90f);
                }
                Drums[kind] = AudioClip.Create("drum" + kind, n, 1, Rate, false); Drums[kind].SetData(d, 0);
            }
            _src.PlayOneShot(Drums[kind], Volume * power * (kind == 4 ? 0.35f : 0.85f)); if (kind != 4) Haptics.Light();
        }

        private static readonly AudioClip[] Notes = new AudioClip[12];
        /// <summary>Balina şarkısının sesi (pentatonik): alttan kayarak başlar, hafif titrer, yankıyla söner. <paramref name="whale"/>: balinanın kalın sesi (bir oktav aşağı).</summary>
        public static void Note(int step, bool whale)
        {
            if (Volume <= 0.001f) { Haptics.Light(); return; } EnsureSource(); step = Mathf.Clamp(step, 0, 5); var id = step + (whale ? 6 : 0);
            if (Notes[id] == null)
            {
                float[] ratio = { 1f, 1.125f, 1.25f, 1.5f, 1.6667f, 2f }; var hz = 392f * ratio[step] * (whale ? 0.5f : 1f); var len = whale ? 1.0f : 0.75f; var n = (int)(Rate * len); var d = new float[n]; var ph = 0f;
                for (var i = 0; i < n; i++)
                {
                    var t = i / (float)Rate; var k = t / len; var f = hz * (1f - 0.16f * Mathf.Exp(-t * (whale ? 11f : 20f))) * (1f + 0.007f * Mathf.Sin(t * 34f) * Mathf.Clamp01(t * 5f)); ph += f / Rate * 2f * Mathf.PI;
                    var env = Mathf.Clamp01(t * (whale ? 14f : 45f)) * Mathf.Pow(1f - k, 1.6f); d[i] = (Mathf.Sin(ph) + 0.28f * Mathf.Sin(ph * 2f) * (1f - k) + (whale ? 0.20f : 0.08f) * Mathf.Sin(ph * 3f) * (1f - k)) * env * 0.42f;
                }
                for (var i = (int)(Rate * 0.13f); i < n; i++) d[i] += d[i - (int)(Rate * 0.13f)] * 0.26f; Notes[id] = AudioClip.Create("note" + id, n, 1, Rate, false); Notes[id].SetData(d, 0);
            }
            _src.PlayOneShot(Notes[id], Volume * 0.8f); Haptics.Light();
        }

        /// <summary>Ses motoru baştan kuruldu: üretilmiş efektler boşaldı, gerekince yeniden üretilir.</summary>
        public static void Rebuild()
        {
            void Drop(AudioClip c) { if (c != null) Object.Destroy(c); }
            if (_src != null) _src.Stop();
            foreach (var c in Clips.Values) Drop(c); Clips.Clear();
            foreach (var c in PartyClips.Values) Drop(c); PartyClips.Clear();
            Drop(_bell); _bell = null;
            for (var i = 0; i < Drums.Length; i++) { Drop(Drums[i]); Drums[i] = null; }
            for (var i = 0; i < Notes.Length; i++) { Drop(Notes[i]); Notes[i] = null; }
            if (_steps != null) foreach (var c in _steps) Drop(c); _steps = null;
        }

        private static void EnsureSource()
        {
            if (_src != null) return;
            var go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false;
        }

        private static AudioClip[] _steps;
        private static int _stepIdx;
        /// <summary>Test için: çalınan adım sesi sayısı.</summary>
        public static int Steps { get; private set; }

        /// <summary>
        /// Adım sesi (yürüyüşte ayağın yere değdiği anda, World.PetWalker çağırır): yumuşak "pıt" — süzülmüş kısa hışırtı +
        /// alçak tok vuruş; 4 çeşit sırayla (tekdüze olmasın). Titreşim yok (çok sık).
        /// </summary>
        public static void Step(bool run)
        {
            if (Volume <= 0.001f) return;
            EnsureSource();
            if (_steps == null)
            {
                _steps = new AudioClip[4];
                for (var v = 0; v < 4; v++) _steps[v] = StepClip(v);
            }
            Steps++;
            _stepIdx = (_stepIdx + 1) % _steps.Length;
            _src.PlayOneShot(_steps[_stepIdx], Volume * (run ? 0.42f : 0.32f));
        }

        private static AudioClip StepClip(int variant)
        {
            var n = (int)(Rate * 0.11f);
            var data = new float[n];
            var rng = new System.Random(31 + variant * 17);
            var lp = 0f;
            var thump = 105f + variant * 9f;
            var bright = 0.18f + variant * 0.03f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)Rate;
                var noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += bright * (noise - lp);                                   // tek kutuplu alçak geçiren: yumuşak hışırtı
                var env = Mathf.Min(1f, i / (Rate * 0.002f)) * Mathf.Exp(-t * 48f);
                var low = Mathf.Sin(2f * Mathf.PI * thump * t) * Mathf.Exp(-t * 38f);
                data[i] = (lp * 1.6f + low * 0.55f) * env * 0.7f;
            }
            var clip = AudioClip.Create("step" + variant, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Water()
        {
            var n = (int)(Rate * 0.62f); var d = new float[n]; var r = new System.Random(71); float lp = 0f, hp = 0f, ph = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)Rate; var w = (float)(r.NextDouble() * 2.0 - 1.0); lp += (0.42f * Mathf.Exp(-t * 5f) + 0.05f) * (w - lp); hp += 0.05f * (lp - hp);
                ph += 2f * Mathf.PI * (150f + 260f * Mathf.Exp(-t * 20f)) / Rate; var spray = (lp - hp) * 1.7f * Mathf.Min(1f, t * 90f) * Mathf.Exp(-t * 7.5f); d[i] = Mathf.Clamp(spray + Mathf.Sin(ph) * 0.42f * Mathf.Exp(-t * 19f), -1f, 1f) * 0.8f;
            }
            for (var k = 0; k < 7; k++) { var at = (int)(Rate * (0.16f + 0.055f * k + 0.02f * (float)r.NextDouble())); var hz = 780f + 760f * (float)r.NextDouble(); for (var i = 0; i < Rate / 28 && at + i < n; i++) { var t = i / (float)Rate; d[at + i] += Mathf.Sin(2f * Mathf.PI * (hz + 9000f * t) * t) * Mathf.Exp(-t * 85f) * 0.15f; } }
            var c = AudioClip.Create("splash", n, 1, Rate, false); c.SetData(d, 0); return c;
        }

        private static AudioClip Make(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Tap: return Tone("tap", new[] { 880f }, 0.05f, 0.4f);
                case SfxKind.Pop: return Tone("pop", new[] { 520f, 780f }, 0.07f, 0.6f);
                case SfxKind.Coin: return Tone("coin", new[] { 1318.5f, 1760f }, 0.09f, 0.5f);
                case SfxKind.Success: return Tone("success", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, 0.55f);
                case SfxKind.Fail: return Tone("fail", new[] { 392f, 311f }, 0.14f, 0.5f);
                case SfxKind.Chop: return Hit("chop", 190f, 0.32f, 0.10f, 0.9f);     // tahta "tok"
                case SfxKind.Splash: return Water();                                 // suya giriş: tok "cup" + dağılan damlalar
                case SfxKind.Rustle: return Hit("rustle", 0f, 0.55f, 0.22f, 0.7f);  // yaprak hışırtısı
                case SfxKind.Clink: return Hit("clink", 1250f, 0.2f, 0.12f, 0.75f); // taş "çın"
                case SfxKind.Gain: return Tone("gain", new[] { 1046.5f, 1318.5f, 1568f, 2093f }, 0.055f, 0.45f);    // XP pete girdi: parlak yükselen pırıltı
                case SfxKind.Chime: return Tone("chime", new[] { 784f, 1174.7f, 1568f }, 0.11f, 0.5f);             // Güneş Taşı: daha tok, çan gibi
                case SfxKind.Sparkle: return Tone("sparkle", new[] { 1568f, 2093f, 2637f, 3136f, 2637f }, 0.04f, 0.35f);  // parıltı açıldı
                default: return Tone("whoosh", new[] { 300f, 600f }, 0.08f, 0.3f);
            }
        }

        /// <summary>Vuruş sesi: kısa süzülmüş gürültü (doku) + sönen ton (gövde; 0 Hz = yalnız gürültü).</summary>
        private static AudioClip Hit(string name, float hz, float noise, float seconds, float amp)
        {
            var n = (int)(Rate * seconds);
            var data = new float[n];
            var rng = new System.Random(name.Length * 31);
            var lp = 0f;
            for (var i = 0; i < n; i++)
            {
                var t = i / (float)Rate;
                lp += 0.35f * ((float)(rng.NextDouble() * 2.0 - 1.0) - lp);
                var env = Mathf.Min(1f, i / (Rate * 0.002f)) * Mathf.Exp(-t * (hz > 0f ? 30f : 14f));
                var tone = hz > 0f ? Mathf.Sin(2f * Mathf.PI * hz * t * (1f - t * 0.8f)) + 0.4f * Mathf.Sin(4.1f * Mathf.PI * hz * t) : 0f;
                data[i] = (tone * (1f - noise) + lp * noise * 2.2f) * env * amp * 0.7f;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Notalar art arda; her biri yumuşak başlangıç ve üstel sönümle (tıkırtısız).</summary>
        private static AudioClip Tone(string name, float[] notes, float noteSeconds, float amp)
        {
            var per = (int)(Rate * noteSeconds);
            var tail = (int)(Rate * 0.12f);
            var data = new float[per * notes.Length + tail];
            for (var n = 0; n < notes.Length; n++)
            {
                var len = per + (n == notes.Length - 1 ? tail : per / 2);
                for (var i = 0; i < len && n * per + i < data.Length; i++)
                {
                    var t = i / (float)Rate;
                    var env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Exp(-t * 18f);
                    var s = Mathf.Sin(2f * Mathf.PI * notes[n] * t) + 0.25f * Mathf.Sin(4f * Mathf.PI * notes[n] * t);
                    data[n * per + i] += s * env * amp * 0.8f;
                }
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
