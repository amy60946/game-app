using System;
using System.Collections.Generic;

namespace Pofi.Logic.Pet
{
    /// <summary>Okti ile oynanan üç oyun ("Oyna", 22 Aralık 2026).</summary>
    public enum PlayToy { Ball, Bubble, Hide }

    /// <summary>Topun gidişi: yerden, kavisli, tepeye ya da uzağa.</summary>
    public enum ThrowKind { Roll, Arc, High, Far }

    /// <summary>Parmak hareketinden top atışı. Her hareket geçerli bir atıştır; kötü atış yoktur.</summary>
    public readonly struct BallThrow
    {
        public readonly ThrowKind Kind;
        /// <summary>Yana (−1 … 1) ve derine (−1 yakın … 1 uzak) hedef; oyun alanına oran.</summary>
        public readonly float Side, Depth;
        /// <summary>Kavis tepesi (petin boyuna oran) ve uçuş süresi (sn).</summary>
        public readonly float Apex, Seconds;

        public BallThrow(ThrowKind kind, float side, float depth, float apex, float seconds) { Kind = kind; Side = side; Depth = depth; Apex = apex; Seconds = seconds; }

        /// <param name="dx">Parmağın yatay yolu (ekran yüksekliğine oran; sağ artı).</param>
        /// <param name="dy">Dikey yolu (yukarı artı).</param>
        /// <param name="seconds">Hareketin süresi.</param>
        public static BallThrow From(float dx, float dy, float seconds)
        {
            if (float.IsNaN(dx) || float.IsNaN(dy)) { dx = 0f; dy = 0f; }
            var up = Math.Max(0f, dy);
            var len = (float)Math.Sqrt(dx * dx + up * up);
            var speed = len / Math.Max(0.05f, seconds);
            var side = Clamp(dx / 0.42f, -1f, 1f);
            if (len < 0.05f) return new BallThrow(ThrowKind.Arc, 0f, 0f, 0.75f, 0.85f);                       // yalnız dokunuş: düz, kolay atış
            if (len < 0.2f && speed < 1.1f) return new BallThrow(ThrowKind.Roll, side, -0.35f, 0.04f, 0.8f);  // kısa ve yavaş: yerden
            if (up > Math.Abs(dx) * 1.6f && speed > 2.4f) return new BallThrow(ThrowKind.High, side * 0.5f, 0f, 1.9f, 1.25f);   // hızlı ve dik: tepeye
            if (len > 0.45f) return new BallThrow(ThrowKind.Far, side, 0.9f, 1.0f, 1.05f);                    // uzun: uzağa
            return new BallThrow(ThrowKind.Arc, side, 0.15f, 0.8f, 0.9f);
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }

    /// <summary>Paslaşma: beş pas, sonra final. Kaçırma, süre ve puan yok; farklı atışlar Okti'ye farklı numara yaptırır.</summary>
    public sealed class BallPass
    {
        public const int Goal = 5;
        public int Passes { get; private set; }
        public bool Done => Passes >= Goal;
        private readonly HashSet<ThrowKind> _kinds = new HashSet<ThrowKind>();
        /// <summary>Bu atış türü ilk kez mi geldi (yeni numara)?</summary>
        public bool Pass(ThrowKind kind) { if (!Done) Passes++; return _kinds.Add(kind); }
        public int Tricks => _kinds.Count;
    }

    /// <summary>Baloncuk üfleme: basılı tuttukça büyür. On baloncuk patlayınca biter; kimin patlattığı fark etmez.</summary>
    public sealed class BubbleBlow
    {
        public const int Goal = 10, MaxAlive = 7;
        public const float FullSeconds = 1.1f, MinSize = 0.35f;
        public int Popped { get; private set; }
        public bool Done => Popped >= Goal;
        public void Pop() { if (!Done) Popped++; }
        /// <summary>Basılı tutma süresine göre baloncuk boyu (0,35 … 1).</summary>
        public static float Size(float held) => MinSize + (1f - MinSize) * Math.Max(0f, Math.Min(1f, held / FullSeconds));
    }

    /// <summary>Saklambaç: üç tur, çalı sayısı 3 → 4 → 5. Okti arka arkaya aynı yere saklanmaz; iki yanlıştan sonra belli eder.</summary>
    public sealed class HideRound
    {
        public const int Rounds = 3;
        public int Round { get; private set; }
        public int Spot { get; private set; } = -1;
        public int Misses { get; private set; }
        public bool Done => Round >= Rounds;
        public int Spots => 3 + Math.Min(Round, 2);
        /// <summary>Okti yerini açıkça belli etsin mi?</summary>
        public bool Hint => Misses >= 2;
        private readonly Random _rng;
        private readonly HashSet<int> _tried = new HashSet<int>();

        public HideRound(int seed) { _rng = new Random(seed); Hide(); }

        private void Hide()
        {
            var s = _rng.Next(Spots);
            if (s == Spot) s = (s + 1) % Spots;
            Spot = s; Misses = 0; _tried.Clear();
        }

        /// <summary>Çalıya bakıldı: doğruysa tur biter ve yenisi kurulur. Aynı boş çalıya ikinci bakış yanlış sayılmaz.</summary>
        public bool Look(int i)
        {
            if (Done) return false;
            if (i != Spot) { if (_tried.Add(i)) Misses++; return false; }
            Round++;
            if (!Done) Hide();
            return true;
        }
    }

    /// <summary>Günün önerilen oyunu: üç oyun sırayla başa geçer; hepsi her zaman seçilebilir.</summary>
    public static class PlayToys
    {
        public static PlayToy[] Order(int day)
        {
            var all = new[] { PlayToy.Ball, PlayToy.Bubble, PlayToy.Hide };
            var k = ((day % 3) + 3) % 3;
            return new[] { all[k], all[(k + 1) % 3], all[(k + 2) % 3] };
        }
    }
}
