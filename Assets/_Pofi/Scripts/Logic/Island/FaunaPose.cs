using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Gerçekçi hayvanlar (26 Aralık 2026; kaplumbağa, martı, kelebek). Tek anahtar: <see cref="On"/> kapalıyken ada eski hâliyle kurulur
    /// (kodla örülen martı ve kelebek, kaplumbağa yok). Modeller `Resources/Fauna`, üretimi `art/hayvan/oyun.py`.
    /// </summary>
    public static class Fauna { public static bool On = true; }

    /// <summary>
    /// Bir kemiğin dinlenme duruşundan sapması, hayvanın kendi eksenlerinde (x sağ, y yukarı, z ileri; derece). X: burun aşağı (+), Y: sağa dönüş (+),
    /// Z: sağ yan yukarı (+). Fwd ve Up: metre (modelin kendi ölçüsü). S: ölçek.
    /// </summary>
    public struct Bend
    {
        public float X, Y, Z, Fwd, Up, S;
        public static Bend Of(float x = 0f, float y = 0f, float z = 0f, float fwd = 0f, float up = 0f, float s = 1f) => new Bend { X = x, Y = y, Z = z, Fwd = fwd, Up = up, S = s };
    }

    /// <summary>Kaplumbağanın duruşu: dört ayaklı ağır yürüyüş, etrafa bakma, otlama, kabuğuna çekilme.</summary>
    public static class TortoisePose
    {
        public static readonly string[] Bones =
        {
            "pelvis", "neck_0", "neck_1", "neck_2", "neck_3", "head", "jaw", "lid_up_L", "lid_up_R", "lid_lo_L", "lid_lo_R",
            "humerus_L", "humerus_R", "radius_L", "radius_R", "femur_L", "femur_R", "tibia_L", "tibia_R", "carpus_L", "carpus_R", "tarsus_L", "tarsus_R", "tail_0", "tail_1",
        };
        private const int Pelvis = 0, N0 = 1, N1 = 2, N2 = 3, N3 = 4, Head = 5, Jaw = 6, LidUp = 7, LidLo = 9, Hum = 11, Rad = 13, Fem = 15, Tib = 17, Carp = 19, Tars = 21, Tail = 23;

        /// <summary>Adım: ayak, döngünün bu payında yerde; bacağın ileri-geri açısı (derece); omuzdan ayağa yatay uzaklık (m, model ölçüsü).</summary>
        public const float Duty = 0.72f, Swing = 21f, Reach = 0.20f;
        /// <summary>Bir döngüde alınan yol (model ölçüsü): yerdeki ayak kaymasın diye hız ile adım buna göre eşlenir.</summary>
        public static readonly float Stride = 2f * Reach * (float)Math.Sin(Swing * Math.PI / 180.0) / Duty;

        private static float Sin(float a) => (float)Math.Sin(a);
        private static float Wrap(float a) { a %= 1f; return a < 0f ? a + 1f : a; }
        public static float Smooth(float a, float b, float x) { var t = Math.Min(1f, Math.Max(0f, (x - a) / (b - a))); return t * t * (3f - 2f * t); }

        /// <summary>Ayağın yeri: ileri-geri (+1 önde … −1 arkada; yerdeyken düz hızla geriye) ve havadaki yüksekliği (0…1).</summary>
        public static (float swing, float lift) Foot(float phase)
        {
            var q = Wrap(phase); if (q < Duty) return (1f - 2f * q / Duty, 0f);
            var t = (q - Duty) / (1f - Duty); return (-1f + 2f * Smooth(0f, 1f, t), Sin(t * (float)Math.PI));
        }

        /// <param name="walk">0 durur … 1 yürür.</param><param name="phase">Adım döngüsü (tur).</param>
        /// <param name="lookYaw">Başın baktığı yan (derece, + sağ).</param><param name="lookUp">Başını kaldırma (derece).</param>
        /// <param name="graze">0…1 otlama.</param><param name="hide">0…1 kabuğuna çekilme.</param><param name="t">Saniye (nefes, göz kırpma).</param>
        public static void Eval(Bend[] o, float walk, float phase, float lookYaw, float lookUp, float graze, float hide, float t)
        {
            for (var i = 0; i < o.Length; i++) o[i] = Bend.Of();
            var open = 1f - hide; walk *= open;
            // yan yana değil çapraz: arka sol, ön sol, arka sağ, ön sağ
            Leg(o, 0, phase + 0.25f, phase, walk, hide); Leg(o, 1, phase + 0.75f, phase + 0.5f, walk, hide);
            var w = phase * 2f * (float)Math.PI; var breath = Sin(t * 1.1f);
            o[Pelvis] = Bend.Of(x: 0.9f * Sin(2f * w + 0.6f) * walk, y: 1.6f * Sin(w) * walk, z: 1.7f * Sin(w + 0.9f) * walk, up: -0.10f * hide + 0.004f * breath * open + 0.006f * Sin(2f * w) * walk);
            // boyun: yürürken ileri uzanır ve gövdenin yalpasını karşılar; bakarken yavaş yavaş kıvrılır
            var yaw = Math.Max(-62f, Math.Min(62f, lookYaw)) * open; var up = Math.Max(-20f, Math.Min(38f, lookUp)) * open * (1f - graze); var dip = graze * open;
            var nod = 2.2f * Sin(2f * w - 0.8f) * walk; var bite = dip * Math.Max(0f, Sin(t * 5.2f)); var hold = -1.6f * Sin(w) * walk;
            o[N0] = Bend.Of(x: -up * 0.30f + 19f * dip + 7f * hide, y: yaw * 0.20f + hold, fwd: -0.265f * hide + 0.012f * walk, up: 0.03f * hide);
            o[N1] = Bend.Of(x: -up * 0.30f + 13f * dip, y: yaw * 0.22f, s: 1f);
            o[N2] = Bend.Of(x: -up * 0.18f + 6f * dip + nod, y: yaw * 0.22f);
            o[N3] = Bend.Of(x: up * 0.05f + 2f * dip, y: yaw * 0.18f);
            o[Head] = Bend.Of(x: up * 0.42f - 10f * dip + 3f * bite - nod * 0.7f, y: yaw * 0.18f, z: 2.5f * Sin(t * 0.43f) * open);
            o[Jaw] = Bend.Of(x: 13f * bite);
            var blink = Math.Max(0.82f * hide, Smooth(0.955f, 0.985f, Sin(t * 0.83f) * 0.5f + 0.5f + 0.02f * Sin(t * 2.7f)));
            for (var s = 0; s < 2; s++) { o[LidUp + s] = Bend.Of(x: 42f * blink); o[LidLo + s] = Bend.Of(x: -24f * blink); }
            o[Tail] = Bend.Of(y: 6f * Sin(w) * walk + 3f * Sin(t * 0.7f), x: 10f * hide); o[Tail + 1] = Bend.Of(y: 7f * Sin(w - 0.7f) * walk);
        }

        private static void Leg(Bend[] o, int side, float front, float back, float walk, float hide)
        {
            var g = side == 0 ? 1f : -1f; var (fs, fl) = Foot(front); var (bs, bl) = Foot(back);      // sol −x'te: ileri = +dönüş, yukarı = −yatış
            o[Hum + side] = Bend.Of(y: g * (Swing * fs * walk + 40f * hide), z: -g * (15f * fl * walk + 22f * hide));
            o[Rad + side] = Bend.Of(x: (-10f * fl - 4f * fs) * walk, z: g * (6f * fl * walk + 14f * hide));
            o[Carp + side] = Bend.Of(x: (22f * fl) * walk);
            o[Fem + side] = Bend.Of(y: g * (Swing * bs * walk - 30f * hide), z: -g * (13f * bl * walk + 22f * hide));
            o[Tib + side] = Bend.Of(x: (12f * bl - 3f * bs) * walk, z: g * (5f * bl * walk + 14f * hide));
            o[Tars + side] = Bend.Of(x: (18f * bl) * walk);
        }
    }

    /// <summary>Martının duruşu: yerde kapalı kanat, yürüyüş, gagalama; havada omuz, dirsek ve bilekten gecikmeli çırpma.</summary>
    public sealed class GullPose
    {
        public static readonly string[] Bones =
        {
            "pelvis", "thorax", "neck_1", "neck_3", "neck_5", "neck_7", "head", "jaw", "humerus_L", "humerus_R", "forearm_L", "forearm_R", "hand_L", "hand_R", "kapali_L", "kapali_R",
            "femur_L", "femur_R", "tibiotarsus_L", "tibiotarsus_R", "tarsometatarsus_L", "tarsometatarsus_R", "caudal_0", "pygostyle",
        };
        private const int Pelvis = 0, Thorax = 1, N1 = 2, N3 = 3, N5 = 4, N7 = 5, Head = 6, Jaw = 7, Hum = 8, Fore = 10, Hand = 12, Kapali = 14, Fem = 16, Tib = 18, Tars = 20, Tail = 22;
        /// <summary>Görünmeyen kanat yok edilmez, küçülür: sıfır ölçek normalleri bozar.</summary>
        public const float Gone = 0.012f;
        /// <summary>Bir adım döngüsünde alınan yol (model ölçüsü, metre).</summary>
        public const float Stride = 0.13f;

        private float _elbow, _wrist, _tuck, _open, _flare; private bool _first = true;

        /// <param name="open">0 kapalı … 1 açık kanat.</param><param name="beat">Kanadın o anki açısı (derece, + yukarı).</param>
        /// <param name="peck">Baş aşağı (derece).</param><param name="look">Başın baktığı yan (derece, + sağ).</param>
        /// <param name="step">Adım döngüsü (tur).</param><param name="walk">0…1.</param><param name="down">Konmak üzere: ayaklar uzanır, gövde dikleşir.</param>
        public void Eval(Bend[] o, float open, float beat, float peck, float look, float step, float walk, float t, float dt, bool down = false)
        {
            for (var i = 0; i < o.Length; i++) o[i] = Bend.Of();
            // dirsek omzu, bilek dirseği geriden izler: kanat dalga gibi çırpar
            if (_first) { _first = false; _elbow = _wrist = beat; _open = open; _tuck = open; }
            _open += (open - _open) * (1f - (float)Math.Exp(-14f * dt)); _elbow += (beat - _elbow) * (1f - (float)Math.Exp(-24f * dt)); _wrist += (_elbow - _wrist) * (1f - (float)Math.Exp(-20f * dt));
            _flare += ((down && open > 0.5f ? 1f : 0f) - _flare) * (1f - (float)Math.Exp(-5f * dt)); _tuck += ((open > 0.5f && !down ? 1f : 0f) - _tuck) * (1f - (float)Math.Exp(-2.6f * dt));
            var a = TortoisePose.Smooth(0.08f, 0.72f, _open); var shut = 1f - TortoisePose.Smooth(0.02f, 0.38f, _open); var rise = Math.Max(0f, Math.Min(1f, (beat - _wrist) / 26f));      // yukarı çıkarken bilek kırılır
            for (var s = 0; s < 2; s++)
            {
                var g = s == 0 ? -1f : 1f;      // sol −x'te
                o[Hum + s] = Bend.Of(y: g * (58f * (1f - a) + 5f * rise * a), z: g * (beat * 0.74f + 5f) * a, s: Gone + (1f - Gone) * a);
                o[Fore + s] = Bend.Of(y: -g * (46f * (1f - a) + 9f * rise * a), z: g * ((_elbow - beat) * 0.85f + _elbow * 0.12f - 4f) * a);
                o[Hand + s] = Bend.Of(y: g * (52f * (1f - a) + 17f * rise * a), z: g * ((_wrist - _elbow) * 0.95f + _wrist * 0.14f - 5f) * a);
                o[Kapali + s] = Bend.Of(z: -g * 7f * (1f - shut), s: Gone + (1f - Gone) * shut);
                // ayak: yürürken sırayla; havada kuyruğun altına toplanır
                var q = step + (s == 0 ? 0f : 0.5f); q -= (float)Math.Floor(q); var ground = q < 0.6f; var u = ground ? 1f - 2f * q / 0.6f : -1f + 2f * TortoisePose.Smooth(0f, 1f, (q - 0.6f) / 0.4f); var lift = ground ? 0f : (float)Math.Sin((q - 0.6f) / 0.4f * Math.PI);
                o[Fem + s] = Bend.Of(x: 46f * _tuck + (-13f * u - 9f * lift) * walk - 0.42f * peck * (1f - a)); o[Tib + s] = Bend.Of(x: 34f * _tuck + (-9f * u + 26f * lift) * walk); o[Tars + s] = Bend.Of(x: 24f * _tuck + (22f * u - 34f * lift) * walk);
            }
            var bow = 0.42f * peck * (1f - a); var bob = (float)Math.Sin(step * 4f * Math.PI) * walk; var breath = (float)Math.Sin(t * 2.1f) * (1f - a);
            o[Pelvis] = Bend.Of(x: 7f * _tuck + bow - 24f * _flare, z: 2.4f * (float)Math.Sin(step * 2f * Math.PI) * walk, up: -0.012f * beat / 30f * a);
            o[Thorax] = Bend.Of(x: 0.16f * peck * (1f - a) + 0.5f * breath);
            // boyun: gagalarken bütün boyun uzanır, bakarken üst boyun ve baş döner; havada baş yatay kalır
            o[N1] = Bend.Of(x: 0.34f * peck + 13f * _tuck, y: 0.10f * look); o[N3] = Bend.Of(x: 0.40f * peck + 12f * _tuck, y: 0.18f * look, fwd: 0.008f * bob); o[N5] = Bend.Of(x: 0.28f * peck - 6f * _tuck, y: 0.22f * look, fwd: 0.008f * bob);
            o[N7] = Bend.Of(x: 0.12f * peck - 10f * _tuck, y: 0.22f * look); o[Head] = Bend.Of(x: 0.05f * peck - 14f * _tuck + 20f * _flare, y: 0.28f * look); o[Jaw] = Bend.Of(x: peck > 30f ? 8f : 0f);
            o[Tail] = Bend.Of(x: -5f * _tuck - 0.10f * beat * a + 16f * _flare); o[Tail + 1] = Bend.Of(x: -4f * _tuck, y: 4f * (float)Math.Sin(t * 0.9f) * (1f - a));
        }
    }
}
