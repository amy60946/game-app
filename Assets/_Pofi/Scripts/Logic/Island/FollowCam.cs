using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Ada kamerasının yön kuralı (GB21-2, kullanıcı 3 Kasım 2026: "kamera karakteri hep arkasından takip etsin, hızlıca arkasına
    /// konumlansın, optimal uzaklığı korusun; parmağımı alt kenara çekince gittiğim yeri görmüyorum"). Benchmark (alt ajan raporu,
    /// 3 Kasım): Roblox Follow (~23° eşik), Unity Cinemachine FreeLook (1 sn bekle, 2 sn ortala), Roblox elle çevirmeden 2 sn sonra
    /// otomatik; Mario 3D World paralel kamera ve Xbox erişilebilirlik kılavuzu 117 (otomatik ortalama baş döndürebilir → hız/ivme sınırı).
    /// Kural: Okti yürürken yana sapma (&gt;15°) 0,25 sn sürerse kamera en çok 140°/sn (dokun-yürü 60°/sn), 320°/sn² ivmeyle yumuşakça
    /// arkasına döner; küçük sapmayı yavaşça izler. Kameraya doğru yürürken (&gt;110°) önce görüş açılır (<see cref="Back"/>; çağıran
    /// bakışı yükseltir, önden bakışı yürüme yönüne verir), 0,6 sn sürerse en çok 120°/sn ile kısa taraftan arkaya geçer. Yeni dokunuşun
    /// ilk 0,3 sn'sinde dönmez; joystick yönü dokunuş başında kilitli (döngü olmaz), kamera arkaya yerleşince kilit yeniden kurulur
    /// (<see cref="StickAnchor"/>). Okti dururken kamera yerinde kalır.
    /// </summary>
    public sealed class FollowCam
    {
        /// <summary>
        /// Bakış noktasının (arkadaşın ayağına göre) yüksekliği: kamera yaklaşınca ayaklar ekranın altından taşmasın. Ayaklar, yarım
        /// görüşün en çok <paramref name="share"/> kadarı aşağıda kalır; zaten içerideyse bakış değişmez.
        /// </summary>
        /// <param name="camUp">kameranın ayaktan yüksekliği</param> <param name="camBack">arkadaşa yatay uzaklığı</param>
        /// <param name="lookUp">bakış noktasının ayaktan yüksekliği</param> <param name="lookFar">bakış noktasının kameraya yatay uzaklığı</param>
        public static float KeepFeet(float camUp, float camBack, float lookUp, float lookFar, float fov, float share = 0.84f)
        {
            if (!(camBack > 0.05f) || !(lookFar > 0.05f) || !(fov > 1f)) return lookUp;
            var feet = Math.Atan2(camUp, camBack); var limit = Math.Atan(Math.Tan(fov * 0.5 * Math.PI / 180.0) * share);
            var most = camUp - (float)Math.Tan(Math.Min(1.4, feet - limit)) * lookFar;      // bakış bundan yukarı çıkarsa ayaklar taşar
            return lookUp > most ? most : lookUp;
        }

        public const float SideAngle = 15f, BackAngle = 110f, DeadZone = 2f;
        // Moyo Oyun 6 (kullanıcı 30 Kasım 2026: "kamera optimal hız ve açıyla takip edemiyor"): kamera Okti'nin arkasına daha
        // erken ve biraz daha çabuk geçer (yana bekleme 0,4 → 0,25 sn, hız 120 → 140°/sn, ivme 240 → 320°/sn²; kameraya doğru
        // yürüyüşte bekleme 0,8 → 0,6 sn, hız 100 → 120°/sn). 90° dönüş ≈ 1,4 sn yerine ≈ 1,1 sn. Hassas çocuk için Ayarlar ›
        // Yavaş kamera (yarı hız) duruyor.
        public const float SideDelay = 0.25f, BackDelay = 0.6f, TouchGrace = 0.3f, SmoothTime = 0.35f;
        public const float SideSpeed = 140f, BackSpeed = 120f, TapWalkSpeed = 60f, DriftSpeed = 12f, Accel = 320f;

        private float _waited, _vel;

        /// <summary>Hız ölçeği (Ayarlar › Yavaş kamera: 0,5); hız ve ivme sınırlarını çarpar.</summary>
        public float SpeedScale = 1f;

        /// <summary>Okti kameraya doğru yürüyor mu (çağıran görüşü açar: bakış yükselir, önden bakış yürüme yönünde)?</summary>
        public bool Back { get; private set; }

        /// <summary>Şu anki açısal hız (°/sn; testler ve ayıklama için).</summary>
        public float Velocity => _vel;

        /// <param name="byStick">Joystickle mi yürüyor (yoksa dokun-yürü rotası)?</param>
        /// <param name="touchAge">Joystick dokunuşunun yaşı (sn); dokun-yürüde büyük bir sayı.</param>
        private bool _wasBack;
        public float Step(float camYaw, float heading, bool moving, bool byStick, float touchAge, float dt)
        {
            Back = false;
            if (!moving || dt <= 0f) { _waited = 0f; _vel = 0f; return camYaw; }
            var diff = DeltaAngle(camYaw, heading);
            var ad = Math.Abs(diff);
            Back = ad >= BackAngle;
            if (ad <= DeadZone) { _waited = 0f; _vel = 0f; return heading; }
            if (byStick && touchAge < TouchGrace) { _vel = 0f; return camYaw; }
            var k = Math.Max(0.1f, SpeedScale);
            float max;
            // küçük sapma: yavaşça izle. Dönüşün sonu ise (kamera zaten dönüyor) yavaşlayarak tamamlanır: eskiden son 15° birden
            // 12°/sn'ye düşüyor, kamera bir saniyeden uzun süre Okti'nin tam arkasına geçemiyordu (Moyo Oyun 6: "optimal açı").
            if (ad <= SideAngle) { _waited = 0f; max = Math.Max(DriftSpeed, Math.Abs(_vel) / k); }
            else
            {
                if (Back != _wasBack) _waited = 0f; _wasBack = Back;      // yana dönüşün beklemesi kameraya doğru yürüyüşe sayılmaz
                _waited += dt;
                if (_waited < (Back ? BackDelay : SideDelay)) { _vel = 0f; return camYaw; }
                max = Back ? BackSpeed : byStick ? SideSpeed : TapWalkSpeed;
            }
            var want = Math.Sign(diff) * Math.Min(max * k, ad / SmoothTime);      // yaklaştıkça yavaşlar
            _vel = MoveTowards(_vel, want, Accel * k * dt);
            var step = _vel * dt;
            if (Math.Abs(step) >= ad && Math.Sign(step) == Math.Sign(diff)) { _vel = 0f; return heading; }
            return camYaw + step;
        }

        private static float MoveTowards(float cur, float target, float maxDelta) =>
            Math.Abs(target - cur) <= maxDelta ? target : cur + Math.Sign(target - cur) * maxDelta;

        /// <summary>Unity'deki Mathf.DeltaAngle gibi: a'dan b'ye en kısa işaretli fark (−180..180].</summary>
        public static float DeltaAngle(float a, float b)
        {
            var d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d <= -180f) d += 360f;
            return d;
        }
    }
}
