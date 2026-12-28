using System;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Görüntü kademesi (25 Aralık 2026; Oguz: "yeni telefonlarda tam kalite, eskilerde kendiliğinden hafiflesin"). 2 tam · 1 orta · 0 hafif.
    /// Cihazın belleğiyle başlar; ada akıcı değilse bir kademe iner ve orada kalır (oturum içinde çıkıp inmez: görüntü gidip gelmesin).
    /// </summary>
    public sealed class ViewQuality
    {
        public const int Full = 2, Middle = 1, Light = 0;
        /// <summary>Ölçüm penceresi ve ısınma (sn): ada kurulurken ve yeni bölge yüklenirken ölçülmez.</summary>
        public const float Window = 4f, WarmUp = 6f;
        /// <summary>Art arda iki pencerede bu hızın altı "akıcı değil" sayılır.</summary>
        public const float SlowFps = 42f;
        private const float Hiccup = 0.25f;
        private const int LongRow = 8;
        /// <summary>Telefon tarayıcısındaki önizleme belleği bilemez: orta kademeyle başlar (iPhone 13, 4 GB).</summary>
        public const int PhoneWeb = 4000;

        public int Level { get; private set; }
        private float _wait = WarmUp, _time; private int _frames, _slow, _long;

        /// <param name="memoryMb">Cihaz belleği (MB); bilinmiyorsa 0.</param>
        /// <param name="saved">Bu cihazda daha önce inilen kademe; yoksa −1.</param>
        public ViewQuality(int memoryMb, int saved)
        {
            Level = Start(memoryMb);
            if (saved >= Light && saved < Level) Level = saved;
        }

        /// <summary>Bellekten ilk tahmin: 5 GB ve üstü tam, 3,5 GB ve üstü orta, altı hafif. Bilinmiyorsa tam (ölçüm indirir).</summary>
        public static int Start(int memoryMb) => memoryMb <= 0 || memoryMb >= 5000 ? Full : memoryMb >= 3400 ? Middle : Light;

        /// <summary>Doku boyu kaç kez yarıya iner: 3,4 GB'ın altındaki telefonda bir kez (dokunun belleği dörtte bire düşer), ötekilerde tam.</summary>
        public static int TextureDrop(int memoryMb) => memoryMb > 0 && Start(memoryMb) == Light ? 1 : 0;

        /// <summary>Çözünürlük payı.</summary>
        public static float Scale(int level) => level >= Full ? 1f : level == Middle ? 0.85f : 0.72f;
        /// <summary>
        /// Android'de çözünürlük payı ekranın kısa kenarına göre (26 Aralık 2026): 1440 piksellik ekranda tam çözünürlük iPhone'un üstünde iş demek,
        /// 720 piksellik ucuz telefonda ise 0,72 pay görüntüyü bulanıklaştırırdı. Arayüz her zaman ekranın kendi çözünürlüğünde çizilir.
        /// </summary>
        public static float AndroidScale(int level, int shortSide)
        {
            if (shortSide <= 0) return Scale(level);
            var lines = level >= Full ? 1200f : level == Middle ? 960f : 660f;
            return Math.Max(0.45f, Math.Min(1f, lines / shortSide));
        }
        public static int Samples(int level) => level >= Middle ? 4 : 2;
        public static float Shadow(int level) => level >= Full ? 28f : level == Middle ? 24f : 18f;
        /// <summary>Gölgelendiricilere giden sadelik (0 hepsi, 1 ince ayrıntılar kapalı).</summary>
        public static float Plain(int level) => level >= Middle ? 0f : 1f;

        /// <summary>Yeni yer ya da duraklama: ölçüm yeniden ısınır.</summary>
        public void Rest() { _wait = WarmUp; _time = 0f; _frames = 0; }

        /// <summary>Her karede (duraklamayan süreyle). Kademe değişirse true.</summary>
        public bool Tick(float dt)
        {
            if (Level <= Light || dt <= 0f) return false;
            // tek takılma (yükleme) kaliteyi düşürmez, ama arada takılan telefonda ölçüm de baştan başlamaz: o kare sayılmaz. Üst üste gelen uzun kareler ise yavaşlığın kendisidir
            if (dt <= Hiccup) _long = 0; else if (++_long < LongRow) return false;
            if (_wait > 0f) { _wait -= dt; return false; }
            _time += dt; _frames++;
            if (_time < Window) return false;
            var fps = _frames / _time; _time = 0f; _frames = 0;
            _slow = fps < SlowFps ? _slow + 1 : 0;
            if (_slow < 2) return false;
            _slow = 0; Level = Math.Max(Light, Level - 1); _wait = WarmUp;
            return true;
        }
    }
}
