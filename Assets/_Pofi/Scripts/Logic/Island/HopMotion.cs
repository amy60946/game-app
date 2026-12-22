using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Okti'nin zıplama ve yere basma hareketi (22 Aralık 2026). Yalnız düşey eksen: yatayda ada yürüyüşü sürer.
    /// Kısa basış da uzun basış da aynı yüksekliğe çıkar (küçük çocuk için öngörülebilir); havadayken bir kez daha basınca Okti
    /// mürekkep püskürtüp ikinci kez yükselir. Yere değmeden hemen önceki basış unutulmaz, kenardan ayrıldıktan hemen sonraki basış
    /// da sayılır. İnişte gövde yay gibi ezilip toparlanır (<see cref="Squash"/>).
    /// </summary>
    public sealed class HopMotion
    {
        public const float Gravity = 20f, JumpSpeed = 7.2f, SecondSpeed = 6.0f;
        public const float BufferTime = 0.14f, CoyoteTime = 0.10f, DropToFall = 0.45f;

        public enum Event { None, Jumped, SecondJump, Landed }

        /// <summary>Ayakların mutlak yüksekliği (m).</summary>
        public float Y { get; private set; }
        public float Vy { get; private set; }
        public bool Air { get; private set; }
        /// <summary>Gövde esnemesi: eksi = ezik, artı = uzamış (yaklaşık −0,3 … 0,2).</summary>
        public float Squash { get; private set; }
        /// <summary>Son inişin hızı (m/sn; toz ve ses büyüklüğü).</summary>
        public float LandSpeed { get; private set; }

        private float _sv, _buffer, _coyote;
        private bool _second, _started;

        /// <summary>Zıplama isteği (düğme). Yerde ya da kenardan yeni ayrıldıysa hemen, havadaysa ikinci zıplama ya da iniş için bekler.</summary>
        public Event Press()
        {
            if (!Air || _coyote > 0f) { Launch(JumpSpeed); _second = false; return Event.Jumped; }
            if (!_second) { _second = true; Launch(SecondSpeed); return Event.SecondJump; }
            _buffer = BufferTime;
            return Event.None;
        }

        /// <summary>Zıplatan yüzey (yaprak, davul): verilen hızla fırlatır, ikinci zıplama hakkı yenilenir.</summary>
        public void Bounce(float speed) { Launch(speed); _second = false; }

        private void Launch(float v) { Vy = v; Air = true; _coyote = 0f; _buffer = 0f; _sv = 3.2f; }

        /// <summary>Işınlanma, sahne başı: yerde ve durgun.</summary>
        public void Reset(float ground) { Y = ground; Vy = 0f; Air = false; Squash = 0f; _sv = 0f; _buffer = _coyote = 0f; _second = false; _started = true; }

        public Event Tick(float dt, float ground)
        {
            if (!_started) Reset(ground);
            dt = Math.Min(dt, 0.05f);
            var ev = Event.None;
            _buffer = Math.Max(0f, _buffer - dt);
            _coyote = Math.Max(0f, _coyote - dt);
            if (!Air)
            {
                if (Y - ground > DropToFall) { Air = true; Vy = 0f; _coyote = CoyoteTime; _second = false; }   // basamaktan/yardan ayrıldı
                else Y = ground;
            }
            if (Air)
            {
                Vy -= Gravity * dt;
                Y += Vy * dt;
                if (Y <= ground && Vy <= 0f)
                {
                    LandSpeed = -Vy;
                    Y = ground; Vy = 0f; Air = false;
                    _sv = -Math.Min(5.5f, 1.2f + LandSpeed * 0.5f);
                    ev = Event.Landed;
                    if (_buffer > 0f) { Launch(JumpSpeed); _second = false; ev = Event.Jumped; }
                }
                else if (Y < ground) Y = ground;   // yokuşa doğru zıplarken yere gömülmesin
            }
            // sönümlü yay (yarı kapalı adım: büyük dt'de de patlamaz)
            _sv += (-260f * Squash - 15f * _sv) * dt;
            Squash = Math.Max(-0.32f, Math.Min(0.22f, Squash + _sv * dt));
            return ev;
        }
    }
}
