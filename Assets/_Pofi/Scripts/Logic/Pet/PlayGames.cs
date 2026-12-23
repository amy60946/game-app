using System;
using System.Collections.Generic;

namespace Pofi.Logic.Pet
{
    /// <summary>Okti ile oynanan üç oyun ("Oyna", 22 Aralık 2026).</summary>
    public enum PlayToy { Ball, Bubble, Hide }

    /// <summary>
    /// Top: hasır çemberden geçir (23 Aralık 2026, kullanıcı: "çocuktan bir şey yapması beklensin, bir becerisini çalıştırsın").
    /// Çalışan beceri: nişan alma ve zamanlama (el-göz uyumu). Beş çember: önce karşıda durur, sonra yanda ve yüksekte, sonra
    /// yavaşça gezinir, sonuncuyu Okti elinde taşır. Kaçan atışta ceza yok; çember her kaçışta biraz büyür. Süre ve puan yok.
    /// </summary>
    public sealed class HoopGame
    {
        public const int Goal = 5;

        /// <summary>Çemberin yeri: yana (−1 … 1, oyun alanına oran), yükseklik (Okti'nin boyuna oran), gezinme payları ve hızı.</summary>
        public readonly struct Hoop
        {
            public readonly float Side, Height, SwayX, SwayY, Speed; public readonly bool Held;
            public Hoop(float side, float height, float swayX, float swayY, float speed, bool held) { Side = side; Height = height; SwayX = swayX; SwayY = swayY; Speed = speed; Held = held; }
            public float SideAt(float t) => Side + SwayX * (float)Math.Sin(t * Speed);
            public float HeightAt(float t) => Height + SwayY * (float)Math.Sin(t * Speed * 1.3f + 0.8f);
        }

        private readonly Hoop[] _h = new Hoop[Goal];
        public int Round { get; private set; }
        public int Misses { get; private set; }
        public bool Done => Round >= Goal;
        public Hoop Now => _h[Math.Min(Round, Goal - 1)];
        /// <summary>Çemberin yarıçapı (boya oran): kaçırdıkça büyür, en çok 1,6 kat.</summary>
        public float Radius => 0.40f * Math.Min(1.6f, 1f + 0.15f * Misses);

        public HoopGame(int seed)
        {
            var r = new Random(seed); var s = r.Next(2) == 0 ? 1f : -1f; float F(double a, double b) => (float)(a + r.NextDouble() * (b - a));
            _h[0] = new Hoop(0f, F(1.15, 1.3), 0f, 0f, 0f, false);
            _h[1] = new Hoop(s * F(0.6, 0.8), F(0.75, 1.0), 0f, 0f, 0f, false);
            _h[2] = new Hoop(-s * F(0.35, 0.6), F(1.75, 1.95), 0f, 0f, 0f, false);
            _h[3] = new Hoop(0f, F(1.25, 1.45), 0.75f, 0.12f, 0.95f, false);
            _h[4] = new Hoop(0f, 1.45f, 0.65f, 0f, 0.75f, true);
        }

        /// <summary>Parmağın yolundan (ekran yüksekliğine oran) topun varacağı yer: yana ve yükseğe. Her hareket geçerli bir atıştır.</summary>
        public static void Aim(float dx, float dy, out float side, out float height)
        {
            if (float.IsNaN(dx) || float.IsNaN(dy)) { dx = 0f; dy = 0f; }
            side = Clamp(dx / 0.40f, -1.25f, 1.25f);
            height = 0.12f + Clamp(dy / 0.42f, 0f, 1.12f) * 2.1f;
        }

        /// <summary>
        /// Top çemberin hizasına vardı: geçti mi? Kenara değen top (yarıçapın 1,25 katına kadar) da içeri düşer.
        /// <paramref name="sideUnit"/>: yandaki 1 birimin boya oranı (geniş alanda yana kaçmak daha uzaktır).
        /// </summary>
        public bool Throw(float side, float height, float time, float sideUnit)
        {
            if (Done) return false;
            var dx = (side - Now.SideAt(time)) * sideUnit; var dy = height - Now.HeightAt(time);
            if (Math.Sqrt(dx * dx + dy * dy) > Radius * 1.25f) { Misses++; return false; }
            Round++; Misses = 0;
            return true;
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }

    /// <summary>
    /// Baloncuk: Okti üfler, çocuk aradığını kurtarır (23 Aralık 2026, kullanıcı: "hem balonu sen çıkarıyorsun hem sen patlatıyorsun
    /// gibi"). Her baloncuğun içinde bir şey var. Çalışan beceri: dikkat, seçme ve örüntü. Tur 1: üç aynı; tur 2: iki tür karışık;
    /// tur 3: örüntü sırayla (A B A B). Yanlış baloncuk patlamaz, sekip gider; sayılmaz.
    /// </summary>
    public sealed class BubbleHunt
    {
        public const int Rounds = 3, Kinds = 4, MaxAlive = 6;
        private readonly Random _r;
        private readonly int[][] _wish = new int[Rounds][];
        private readonly bool[][] _got = new bool[Rounds][];
        public int Round { get; private set; }
        public int Freed { get; private set; }
        /// <summary>Üst üste yanlış dokunuş: 2'den sonra aranan baloncuk kendini belli eder.</summary>
        public int Slips { get; private set; }
        public bool Done => Round >= Rounds;
        public bool Ordered => Round == Rounds - 1;
        public IReadOnlyList<int> Wish => _wish[Math.Min(Round, Rounds - 1)];
        public bool Got(int slot) => _got[Math.Min(Round, Rounds - 1)][slot];

        public BubbleHunt(int seed)
        {
            _r = new Random(seed);
            var k = new[] { 0, 1, 2, 3 };
            for (var i = 3; i > 0; i--) { var j = _r.Next(i + 1); var t = k[i]; k[i] = k[j]; k[j] = t; }
            _wish[0] = new[] { k[0], k[0], k[0] };
            _wish[1] = new[] { k[1], k[2], k[1], k[2] };
            _wish[2] = new[] { k[3], k[0], k[3], k[0] };
            for (var i = 0; i < Rounds; i++) _got[i] = new bool[_wish[i].Length];
        }

        /// <summary>Bu tür şu anda aranıyor mu? Örüntü turunda yalnız sıradaki.</summary>
        public bool Wants(int kind) => Slot(kind) >= 0;

        private int Slot(int kind)
        {
            if (Done) return -1;
            var w = _wish[Round]; var g = _got[Round];
            for (var i = 0; i < w.Length; i++) { if (g[i]) continue; if (w[i] == kind) return i; if (Ordered) return -1; }
            return -1;
        }

        /// <summary>Baloncuğa dokunuldu. Doğruysa dolan yerin sırası, değilse −1 (baloncuk sekip gider).</summary>
        public int Tap(int kind)
        {
            var s = Slot(kind);
            if (s < 0) { Slips++; return -1; }
            _got[Round][s] = true; Freed++; Slips = 0;
            var all = true; foreach (var g in _got[Round]) all &= g;
            if (all) Round++;
            return s;
        }

        /// <summary>Okti'nin üfleyeceği sıradaki baloncuk: havada aranan yoksa mutlaka aranan, varsa çoğunlukla başkası.</summary>
        public int Next(IEnumerable<int> alive)
        {
            var wanted = false; foreach (var a in alive) wanted |= Wants(a);
            if (!wanted || _r.NextDouble() < 0.3) { var list = new List<int>(); for (var k = 0; k < Kinds; k++) if (Wants(k)) list.Add(k); if (list.Count > 0) return list[_r.Next(list.Count)]; }
            // aranmayan türler: ilk turda tek tür (kolay), sonra hepsi
            var other = new List<int>(); for (var k = 0; k < Kinds; k++) if (!Wants(k)) other.Add(k);
            return other[Round == 0 ? 0 : _r.Next(other.Count)];
        }
    }

    /// <summary>
    /// Saklambaç, üç tur üç beceri (23 Aralık 2026): kıpırdayanı fark et (dikkat), ayak izlerini izle (ipucundan sonuç çıkarma),
    /// karışan sepetleri gözünle takip et (görsel takip). İki yanlıştan sonra saklandığı yer kendini belli eder.
    /// </summary>
    public sealed class HideRound
    {
        public enum Clue { Rustle, Prints, Shuffle }
        public const int Rounds = 3;
        public int Round { get; private set; }
        public int Spot { get; private set; } = -1;
        public int Misses { get; private set; }
        public bool Done => Round >= Rounds;
        public bool Hint => Misses >= 2;
        public Clue Kind => (Clue)Math.Min(Round, Rounds - 1);
        public int Spots => Kind == Clue.Shuffle ? 3 : Kind == Clue.Prints ? 5 : 4;
        /// <summary>Ayak izi turunda yengecin gittiği yer (küçük izler): şaşırtmaca, yanlış sayılır ama yengeç çıkar.</summary>
        public int Decoy { get; private set; } = -1;
        /// <summary>Sepet turunda yer değiştirecek çiftler (sırayla).</summary>
        public IReadOnlyList<(int A, int B)> Swaps => _swaps;
        private readonly List<(int A, int B)> _swaps = new List<(int A, int B)>();
        private readonly Random _rng;
        private readonly HashSet<int> _tried = new HashSet<int>();

        public HideRound(int seed) { _rng = new Random(seed); Hide(); }

        private void Hide()
        {
            var s = _rng.Next(Spots);
            if (s == Spot) s = (s + 1) % Spots;
            Spot = s; Misses = 0; _tried.Clear(); _swaps.Clear(); Decoy = -1;
            if (Kind == Clue.Prints) Decoy = (Spot + 1 + _rng.Next(Spots - 1)) % Spots;
            if (Kind != Clue.Shuffle) return;
            // beş yer değiştirme; Okti'nin sepeti en az iki kez oynar, aynı çift üst üste gelmez
            var last = -1; var moved = 0;
            for (var i = 0; i < 5; i++)
            {
                var still = _rng.Next(3);                                     // yerinde kalan sepet
                if (still == last || (still == Spot && moved < 2 && i >= 2)) still = (still + 1) % 3;
                if (still == last) still = (still + 1) % 3;
                last = still; if (still != Spot) moved++;
                _swaps.Add(((still + 1) % 3, (still + 2) % 3));
            }
        }

        /// <summary>
        /// Oraya bakıldı: doğruysa tur biter ve yenisi kurulur. Aynı boş yere ikinci bakış yanlış sayılmaz. Sepet turunda sıra numarası
        /// sepetin kendisidir (yer değiştirse de numarası değişmez).
        /// </summary>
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
