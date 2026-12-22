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

        /// <summary>Süzülme (22 Aralık 2026): düşerken yerden bu kadar yüksekteyse Okti'nin eteği şemsiye gibi açılır.</summary>
        public const float GlideFrom = 1.5f, GlideFall = 1.45f, GlideRise = 6.2f;

        public enum Event { None, Jumped, SecondJump, Landed, GlideOpened, GlideClosed }

        /// <summary>Şemsiye açık mı?</summary>
        public bool Gliding { get; private set; }
        /// <summary>Yerden yükseklik (son adımda).</summary>
        public float Above { get; private set; }
        private bool _shut;       // çocuk kapattı: bu düşüşte yeniden açılmaz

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
            if (Gliding) { Gliding = false; _shut = true; return Event.GlideClosed; }   // süzülürken basış: kapanır, iner
            if (!_second) { _second = true; Launch(SecondSpeed); return Event.SecondJump; }
            _buffer = BufferTime;
            return Event.None;
        }

        /// <summary>Zıplatan yüzey (yaprak, davul): verilen hızla fırlatır, ikinci zıplama hakkı yenilenir.</summary>
        public void Bounce(float speed) { Launch(speed); _second = false; }

        /// <summary>Yardan atlayış: zıplarken önü boşsa yüksekliğe bakmadan açılır (çocuk kapattıysa açılmaz).</summary>
        public bool Open()
        {
            if (!Air || Gliding || _shut) return false;
            Gliding = true;
            return true;
        }

        /// <summary>Yukarı esen rüzgâr: her karede çağrılır, şemsiye açık yükselir. Tavana (mutlak) yaklaşınca yavaşlar.</summary>
        public bool Lift(float dt, float ceiling)
        {
            var opened = !Gliding;
            Air = true; Gliding = true; _shut = false; _coyote = 0f;
            var want = GlideRise * Math.Max(0f, Math.Min(1f, (ceiling - Y) / 2f));
            Vy += (want - Vy) * Math.Min(1f, 5f * dt);
            return opened;
        }

        /// <summary>Halkadan geçince hafif bir esinti: süzülen Okti biraz yükselir (yerdeyse etkisi yok).</summary>
        public void Waft() { if (Gliding) Vy = Math.Max(Vy, 2.4f); }

        private void Launch(float v) { Vy = v; Air = true; Gliding = false; _shut = false; _coyote = 0f; _buffer = 0f; _sv = 3.2f; }

        /// <summary>Işınlanma, sahne başı: yerde ve durgun.</summary>
        public void Reset(float ground) { Y = ground; Vy = 0f; Air = false; Gliding = false; _shut = false; Above = 0f; Squash = 0f; _sv = 0f; _buffer = _coyote = 0f; _second = false; _started = true; }

        /// <summary><paramref name="clear"/> inilmez yerin üstünde kalınacak en az yükseklik (kayanın, ağacın boyu). <paramref name="land"/> false: altı inilecek yer değil (yar, ağaç); Okti yere değmez, süzülmeyi sürdürür.</summary>
        public Event Tick(float dt, float ground, bool land = true, float clear = 0.6f)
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
                if (!Gliding && Vy < -0.6f && ((!_shut && Y - ground > GlideFrom) || (!land && Y - ground > -0.5f))) { Gliding = true; ev = Event.GlideOpened; }
                if (!Gliding) Vy -= Gravity * dt;
                else if (Vy > 0f) Vy -= Gravity * 0.4f * dt;
                else Vy += (-GlideFall - Vy) * Math.Min(1f, 7f * dt);      // düşüş yumuşakça yavaşlar
                Y += Vy * dt;
                if (!land)
                {
                    if (Y < ground + clear) { Y += (ground + clear - Y) * Math.Min(1f, 10f * dt); if (Vy < 0f) Vy = 0f; }   // yamacın üstünden kayar
                }
                else if (Y <= ground && Vy <= 0f)
                {
                    LandSpeed = -Vy;
                    Y = ground; Vy = 0f; Air = false; Gliding = false; _shut = false;
                    _sv = -Math.Min(5.5f, 1.2f + LandSpeed * 0.5f);
                    ev = Event.Landed;
                    if (_buffer > 0f) { Launch(JumpSpeed); _second = false; ev = Event.Jumped; }
                }
                else if (Y < ground) Y = ground;   // yokuşa doğru zıplarken yere gömülmesin
            }
            Above = Math.Max(0f, Y - ground);
            // sönümlü yay (yarı kapalı adım: büyük dt'de de patlamaz)
            _sv += (-260f * Squash - 15f * _sv) * dt;
            Squash = Math.Max(-0.32f, Math.Min(0.22f, Squash + _sv * dt));
            return ev;
        }
    }
}
