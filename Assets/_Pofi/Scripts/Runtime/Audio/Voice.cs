using System.Collections.Generic;
using Pofi.Logic.Audio;
using UnityEngine;

namespace Pofi.Audio
{
    /// <summary>
    /// Sesli okuma (23 Ekim 2026, kullanıcı kararı): ekrana gelen hikâye, giriş filmi, ipucu ve adalı cümleleri önceden kaydedilmiş
    /// sesle okunur (anlatıcı B, Okti C, adalılar C'nin söyleyişi + F'nin ses tonu; art/voice/build_voice.py). Metin →
    /// <see cref="VoiceKey"/> → Resources/Voice/v_&lt;anahtar&gt; (IMA ADPCM, ham veriden AudioClip: tarayıcı çözücüsü gerekmez).
    /// Kaydı olmayan metin sessiz geçer. Herkeste açık (Settings.VoiceOn); konuşma balonunun köşesindeki hoparlör
    /// (<see cref="UI.VoiceButton"/>), avatar menüsü ya da Ayarlar'dan kapatılır. Okurken müzik kısılır.
    /// </summary>
    public static class Voice
    {
        public static bool Enabled = true;
        /// <summary>Aç/kapa kayda yazılsın (GameBootstrap verir).</summary>
        public static System.Action<bool> Persist;
        public static string CurrentKey { get; private set; }
        /// <summary>Test/ayıklama: çalınan kayıt sayısı ve son anahtar.</summary>
        public static int Played { get; private set; }
        public static string LastKey { get; private set; }

        private static HashSet<string> _index;
        private static AudioSource _src;
        private static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();
        private static readonly List<string> Order = new List<string>();
        private const int CacheSize = 8;
        // Sıra (Moyo Oyun 3): okunan cümle kesilmez, yeni gelen sırasını bekler (Logic.Audio.VoiceQueue)
        private static readonly VoiceQueue Queue = new VoiceQueue();
        private static float _gap;
        private static bool _line;   // okunan cümle hikâye / film satırı mı (yeni satır yalnız eski satırı keser)
        private static string _lineKey;   // sırada bekleyen hikâye satırı (okunmaya başlayınca yine "satır" sayılır)

        public static int Count { get { EnsureIndex(); return _index.Count; } }
        public static bool Speaking => _src != null && _src.isPlaying;
        /// <summary>Bu metnin kaydının ne kadarı çalındı (0..1; sırasını bekliyorsa 0).</summary>
        public static float PlayedPartOf(string text) => Speaking && CurrentKey == KeyFor(text) && _src.clip != null && _src.clip.length > 0f ? Mathf.Clamp01(_src.time / _src.clip.length) : 0f;

        /// <summary>Değişen bilgili metnin okunacak genel eşi (GameBootstrap verir: <c>Localization.SpokenFor</c>).</summary>
        public static System.Func<string, string> Alias;

        /// <summary>Metnin kayıt anahtarı: önce kendisi, kaydı yoksa genel eşi (ör. görev adlı Mavi haberi → genel cümle). Kayıt yoksa null.</summary>
        private static string KeyFor(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            EnsureIndex();
            var k = Hash(text);
            if (_index.Contains(k)) return k;
            var alt = Alias?.Invoke(text);
            if (string.IsNullOrEmpty(alt)) return null;
            k = Hash(alt);
            return _index.Contains(k) ? k : null;
        }

        // Ekrandaki balonlar "okunuyor mu" diye her kare sorar: aynı metnin anahtarı yeniden hesaplanmaz (28 Aralık 2026)
        private static readonly Dictionary<string, string> Keys = new Dictionary<string, string>();
        private static string Hash(string text)
        {
            if (Keys.TryGetValue(text, out var k)) return k;
            if (Keys.Count > 200) Keys.Clear();
            return Keys[text] = VoiceKey.Of(text);
        }

        public static bool Has(string text) => KeyFor(text) != null;

        /// <summary>Bu metin okunuyor ya da sırasını bekliyor mu (bekleyen cümlenin balonu erken kapanmasın, satır erken geçmesin).</summary>
        public static bool IsSpeaking(string text)
        {
            var k = KeyFor(text);
            return k != null && ((Speaking && CurrentKey == k) || Queue.Contains(k));
        }

        /// <summary>
        /// Metnin kaydı varsa okur (açıksa). Başka bir cümle okunuyorsa onu KESMEZ: sıraya girer, okunan bitince başlar.
        /// <paramref name="interrupt"/>: hemen oku, okunanı ve bekleyenleri sustur (çocuğun kendi isteği: hoparlöre dokunma, "i" penceresi);
        /// kayıt yoksa da öncekini susturur.
        /// </summary>
        public static bool Say(string text, bool interrupt = false)
        {
            if (!Enabled) return false;
            var k = KeyFor(text);
            if (k == null) { if (interrupt) Stop(); return false; }
            if (interrupt) Queue.Clear();
            else if (Speaking && CurrentKey != null && CurrentKey != k) { Queue.Add(k, Time.unscaledTime); return true; }
            return Play(k, false);
        }

        /// <summary>
        /// Hikâye / film satırı: önceki SATIRI keser (çocuk satırı geçtiyse eski satır sürmesin; kaydı olmayan satırda da susar),
        /// ama o sırada okunan başka bir cümleyi (ipucu, haber, bilgi kartı) kesmez: onun hemen ardından okunur.
        /// </summary>
        public static bool SayLine(string text)
        {
            if (!Enabled) return false;
            var k = KeyFor(text);
            var busy = Speaking && CurrentKey != null;
            if (_lineKey != null && _lineKey != k) { Queue.Remove(_lineKey); _lineKey = null; }      // çocuk o satırı geçti: sırası gelince eski satır okunmasın
            if (k == null) { if (busy && _line) StopCurrent(); return false; }
            if (busy && !_line && CurrentKey != k) { Queue.Add(k, Time.unscaledTime, true); _lineKey = k; return true; }
            return Play(k, true);
        }

        /// <summary>Okunanı ve sırada bekleyenleri susturur (ekran değişimi, sesli okumayı kapatma).</summary>
        public static void Stop()
        {
            Queue.Clear();
            StopCurrent();
        }

        /// <summary>Yalnız okunanı susturur; sırada bekleyen varsa kısa nefesten sonra o okunur.</summary>
        private static void StopCurrent()
        {
            if (_src != null && _src.isPlaying) _src.Stop();
            if (CurrentKey == null) { if (Queue.Count == 0) Music.Duck(false); return; }      // cümleler arası nefeste susturuldu: müzik kısık kalmasın
            CurrentKey = null;
            _gap = VoiceQueue.Breath;
            if (Queue.Count == 0) Music.Duck(false);
        }

        /// <summary>Yalnız bu metin okunuyorsa sustur, sırada bekliyorsa sıradan çıkar (kapanan balon sıradakinin sesini kesmesin).</summary>
        public static void StopIf(string text)
        {
            var k = KeyFor(text);
            if (k == null) return;
            Queue.Remove(k);
            if (CurrentKey == k) StopCurrent();
        }

        /// <summary>Aç/kapa. Açılınca <paramref name="replay"/> metni baştan okunur; <paramref name="line"/>: hikâye satırıdır (çocuk satırı geçince kesilir).</summary>
        public static void SetEnabled(bool on, string replay = null, bool line = false)
        {
            Enabled = on;
            Persist?.Invoke(on);
            if (!on) Stop();
            else if (replay != null && Say(replay, true)) _line = line;
        }

        /// <summary>Durum (ayıklama komutu "voice").</summary>
        public static string Describe()
        {
            EnsureIndex();
            return $"kayıt={_index.Count} açık={Enabled} okuyor={Speaking} anahtar={CurrentKey ?? "-"} çalınan={Played} son={LastKey ?? "-"}";
        }

        private static bool Play(string key, bool line)
        {
            var clip = Load(key);
            if (clip == null) return false;
            EnsureSource();
            _src.Stop();
            _src.clip = clip;
            _src.Play();
            CurrentKey = LastKey = key;
            _line = line;
            Queue.Remove(key);
            Played++;
            Music.Duck(true);
            return true;
        }

        private static void EnsureIndex()
        {
            if (_index != null) return;
            _index = new HashSet<string>();
            var asset = Resources.Load<TextAsset>("Voice/index");
            if (asset == null) return;
            foreach (var line in asset.text.Split('\n'))
            {
                var tab = line.IndexOf('\t');
                var k = (tab > 0 ? line.Substring(0, tab) : line).Trim();
                if (k.Length == 16) _index.Add(k);
            }
            Resources.UnloadAsset(asset);
        }

        /// <summary>Ses motoru baştan kuruldu: saklanan kayıtlar boşaldı; yarıda kalan cümle baştan okunur.</summary>
        public static void Rebuild()
        {
            var key = CurrentKey; var line = _line;
            if (_src != null) { _src.Stop(); _src.clip = null; }
            foreach (var c in Cache.Values) if (c != null) Object.Destroy(c);
            Cache.Clear(); Order.Clear();
            if (key != null) Play(key, line);
        }

        private static AudioClip Load(string key)
        {
            if (Cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var asset = Resources.Load<TextAsset>("Voice/v_" + key);
            if (asset == null) return null;
            var pcm = ImaAdpcm.Decode(asset.bytes, out var rate);
            Resources.UnloadAsset(asset);
            if (pcm == null || pcm.Length == 0) return null;
            var clip = AudioClip.Create("voice_" + key, pcm.Length, 1, rate, false);
            clip.SetData(pcm, 0);
            Cache[key] = clip;
            Order.Remove(key);
            Order.Add(key);
            while (Order.Count > CacheSize)
            {
                var old = Order[0];
                Order.RemoveAt(0);
                if (old == CurrentKey) { Order.Add(old); continue; }
                if (Cache.TryGetValue(old, out var c) && c != null) Object.Destroy(c);
                Cache.Remove(old);
            }
            return clip;
        }

        private static void EnsureSource()
        {
            if (_src != null) return;
            var go = new GameObject("Voice");
            Object.DontDestroyOnLoad(go);
            _src = go.AddComponent<AudioSource>();
            _src.playOnAwake = false; _src.loop = false; _src.spatialBlend = 0f; _src.priority = 0; _src.volume = 1f;
            go.AddComponent<VoiceWatch>();
        }

        /// <summary>
        /// Kayıt kendiliğinden bitince sıradaki cümle kısa nefesten sonra okunur; sıra boşsa müzik eski düzeyine döner
        /// (<see cref="VoiceWatch"/> her kare çağırır).
        /// </summary>
        internal static void Watch()
        {
            if (_src == null || !Application.isFocused) return;
            if (CurrentKey != null && !_src.isPlaying)
            {
                CurrentKey = null;
                _gap = VoiceQueue.Breath;
                if (Queue.Count == 0) Music.Duck(false);
            }
            if (CurrentKey != null || Queue.Count == 0) return;
            _gap -= Time.unscaledDeltaTime;
            if (_gap > 0f) return;
            var next = Queue.Take(Time.unscaledTime);
            if (next == null || !Play(next, next == _lineKey)) { if (Queue.Count == 0) Music.Duck(false); }
        }
    }

    internal sealed class VoiceWatch : MonoBehaviour
    {
        private void Update() => Voice.Watch();
    }
}
