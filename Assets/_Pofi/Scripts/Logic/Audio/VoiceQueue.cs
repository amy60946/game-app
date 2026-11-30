using System.Collections.Generic;

namespace Pofi.Logic.Audio
{
    /// <summary>
    /// Sırasını bekleyen sesli cümleler (Moyo Oyun 3, kullanıcı 30 Kasım 2026: "seslerin üst üste binmediğinden ve birbirini kesmediğinden
    /// emin ol"). Bir cümle okunurken gelen yeni cümle onu kesmez: sıraya girer, okunan bitince kısa bir nefesten sonra başlar.
    /// Sıra kısa tutulur (ses ekranın gerisinde kalmasın): en çok <see cref="MaxWaiting"/> cümle bekler, dolunca en eski düşer;
    /// <see cref="MaxWait"/> saniyeden uzun bekleyen cümle okunmaz. Kapanan balonun cümlesi <see cref="Remove"/> ile sıradan çıkar.
    /// </summary>
    public sealed class VoiceQueue
    {
        public const int MaxWaiting = 2;
        public const float MaxWait = 10f;
        /// <summary>Biten cümle ile sıradaki arasındaki nefes (sn).</summary>
        public const float Breath = 0.3f;

        private readonly List<KeyValuePair<string, float>> _q = new List<KeyValuePair<string, float>>();

        public int Count => _q.Count;

        public bool Contains(string key)
        {
            if (key == null) return false;
            for (var i = 0; i < _q.Count; i++) if (_q[i].Key == key) return true;
            return false;
        }

        /// <summary>Sıranın sonuna ekler (aynı cümle iki kez beklemez). <paramref name="first"/>: sıranın başına (hikâye satırı).</summary>
        public void Add(string key, float now, bool first = false)
        {
            if (key == null || Contains(key)) return;
            if (_q.Count >= MaxWaiting) _q.RemoveAt(first ? _q.Count - 1 : 0);
            var item = new KeyValuePair<string, float>(key, now);
            if (first) _q.Insert(0, item); else _q.Add(item);
        }

        public bool Remove(string key) => key != null && _q.RemoveAll(x => x.Key == key) > 0;

        public void Clear() => _q.Clear();

        /// <summary>Sıradaki cümle; çok beklemiş olanlar atlanır. Sıra boşsa null.</summary>
        public string Take(float now)
        {
            while (_q.Count > 0)
            {
                var x = _q[0];
                _q.RemoveAt(0);
                if (now - x.Value <= MaxWait) return x.Key;
            }
            return null;
        }
    }
}
