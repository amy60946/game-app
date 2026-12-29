using System;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Yol arkadaşı martı (Oguz, 23 Aralık 2026: "yanında yürüsün, sen hızlanırsan uçarak sana yetişsin"). Unity'siz hareket kuralları:
    /// Okti yürürken yanında paytak paytak yürür; Okti hızlanınca, havalanınca, yüzünce ya da arayı açınca kalkar ve yanında uçar;
    /// yavaşlayınca süzülüp konar. Konum hiç sıçramaz (yalnız <see cref="Place"/> taşır).
    /// </summary>
    public sealed class Companion
    {
        /// <summary>Okti'nin o anki hâli (ada yerel ölçüleri: metre, derece).</summary>
        public struct Leader
        {
            public float X, Z, Y, Yaw, Speed;
            /// <summary>Süzülüyor, yüzüyor ya da uçurumdan düşüyor: yerde eşlik edilemez.</summary>
            public bool OffGround;
            /// <summary>Yol gösterilen hedefin yönü (birim; 0 = yok): o yanda, yarım adım önden gider.</summary>
            public float LeadX, LeadZ;
        }

        public const float WalkMax = 3.0f, FlyMax = 9.5f, TakeOffSpeed = 3.4f, LandSpeed = 2.9f, FarAway = 4.5f;
        public const float SideGap = 1.15f, BackGap = 0.25f, LeadGap = 0.9f, Cruise = 1.25f;

        public float X, Y, Z, Yaw;
        /// <summary>Yatay hız (m/sn), dikey hız (m/sn), dönüş (derece/sn; yana yatış için).</summary>
        public float Speed, Climb, Turn;
        /// <summary>0 yerde … 1 havada (kanat ve bacak geçişi).</summary>
        public float Fly;
        /// <summary>0 süzülme … 1 güçlü kanat çırpma.</summary>
        public float Flap;
        /// <summary>Adım evresi (radyan); yürüdükçe ilerler.</summary>
        public float Step;
        public bool Flying { get; private set; }
        /// <summary>Okti'nin yanında durup beklediği süre (sn): bekleme hareketleri.</summary>
        public float Waiting { get; private set; }

        /// <summary>Hangi yanında: +1 sağ, −1 sol (Kıskaç da yürüyorsa sağ onundur).</summary>
        public float Side { get => _side; set => _side = value < 0f ? -1f : 1f; }
        /// <summary>Konuğun durduğu yan (dünya yönü, birim): Mavi oraya ne konar ne geçer (29 Aralık 2026: öbür yan doluyken konuğun arkasına giriyordu). (0, 0): konuk yok.</summary>
        public (float X, float Z) Guest;
        private Func<float, float, bool> Free(Leader l, Func<float, float, bool> walkable)
        {
            if (Guest.X == 0f && Guest.Z == 0f) return walkable; var g = Guest;
            return (x, z) => (x - l.X) * g.X + (z - l.Z) * g.Z < 0.2f && (walkable == null || walkable(x, z));
        }
        private float _side = 1f, _fast, _slow, _vx, _vz, _sideT, _stuck; private bool _over;

        public void Place(float x, float y, float z, float yaw, bool flying)
        {
            X = x; Y = y; Z = z; Yaw = yaw; Flying = flying; Fly = flying ? 1f : 0f; Speed = Climb = Turn = _vx = _vz = _fast = _slow = _stuck = Waiting = 0f; _over = false;
        }

        public void Tick(float dt, Leader l, Func<float, float, float> ground, Func<float, float, bool> walkable)
        {
            // düşük kare hızında geride kalmasın: uzun kare küçük adımlarla yürütülür (en çok yarım saniye)
            for (dt = Math.Min(dt, 0.5f); dt > 0f; dt -= 0.05f) Advance(Math.Min(dt, 0.05f), l, ground, walkable);
        }

        private void Advance(float dt, Leader l, Func<float, float, float> ground, Func<float, float, bool> walkable)
        {
            walkable = Free(l, walkable);
            var rad = l.Yaw * Deg; float fx = Sin(rad), fz = Cos(rad), rx = fz, rz = -fx;

            // yol gösterirken Okti'nin yanından ayrılmaz: hedefin olduğu yana geçer, hedefe doğru biraz önden gider
            var at = l; at.X += l.LeadX * LeadGap; at.Z += l.LeadZ * LeadGap;
            // hangi yanında: yer uygun değilse öbür yana geçer (her karede yer değiştirmesin)
            _sideT -= dt;
            var toward = l.LeadX * rx + l.LeadZ * rz;
            if (_sideT <= 0f && Math.Abs(toward) > 0.45f && toward * _side < 0f && Lead(at, l, fx, fz, rx, rz, -_side, walkable, out _, out _)) { _side = -_side; _sideT = 1.5f; }
            var ok = Lead(at, l, fx, fz, rx, rz, _side, walkable, out var gx, out var gz);
            if (!ok && _sideT <= 0f && Lead(at, l, fx, fz, rx, rz, -_side, walkable, out var ox, out var oz)) { _side = -_side; _sideT = 1.5f; gx = ox; gz = oz; ok = true; }
            if (!ok) ok = Behind(l, fx, fz, rx, rz, walkable, ref gx, ref gz);      // iki yanı da kapalı (dar geçit): arkasından gider

            float dx = gx - X, dz = gz - Z, dist = Len(dx, dz), far = Len(l.X - X, l.Z - Z);
            _fast = l.Speed > TakeOffSpeed ? _fast + dt : 0f;
            _slow = l.Speed < LandSpeed && !l.OffGround ? _slow + dt : 0f;
            if (!Flying && (l.OffGround || _fast > 0.25f || far > FarAway || _stuck > 0.3f || !ok && l.Speed > 0.3f)) { _over = _stuck > 0.3f; Flying = true; _slow = _stuck = 0f; }
            else if (Flying && _slow > 0.7f && ok && dist < (_over ? 0.45f : 1.4f) && (walkable == null || walkable(X, Z))) Flying = _over = false;

            float wantX, wantZ, limit, accel;
            if (Flying || Fly > 0.55f)
            {
                // yanında, omuz hizasının biraz üstünde; arayı hızla kapatır, yaklaşınca Okti'nin hızına uyar
                limit = Math.Min(FlyMax, Math.Max(l.Speed * 1.55f, 3.2f) + dist * 0.8f); accel = 14f;
                wantX = fx * l.Speed + dx * 2.6f; wantZ = fz * l.Speed + dz * 2.6f;
            }
            else
            {
                limit = WalkMax; accel = 11f;
                var stop = l.Speed < 0.15f ? 0.45f : 0.05f;            // Okti dururken dibine girmeye çalışmaz
                if (dist < stop) { wantX = wantZ = 0f; }
                else { wantX = fx * l.Speed * 0.9f + dx * 2.4f; wantZ = fz * l.Speed * 0.9f + dz * 2.4f; }
            }
            Clamp(ref wantX, ref wantZ, limit);
            float ax = wantX - _vx, az = wantZ - _vz; Clamp(ref ax, ref az, accel * dt); _vx += ax; _vz += az;
            float nx = X + _vx * dt, nz = Z + _vz * dt;
            if (!Flying && Fly < 0.05f && walkable != null && !walkable(nx, nz) && walkable(X, Z)) { nx = X; nz = Z; _vx = _vz = 0f; _stuck += dt; }   // önünde kaya, yapı: üstünden uçar
            else _stuck = Math.Max(0f, _stuck - dt * 0.5f);
            X = nx; Z = nz; Speed = Len(_vx, _vz);

            // yükseklik: kalkışta hızla yükselir, inişte yavaşlayarak konar
            var g = ground != null ? ground(X, Z) : 0f;
            var top = Math.Max(g, l.Y) + Cruise;
            var y0 = Y;
            if (Flying) Y += Limit((top - Y) * 3.2f, 5.5f) * dt;
            else if (Fly > 0f && Y > g + 0.02f) Y = Math.Max(g, Y - Math.Min(2.6f, 0.5f + (Y - g) * 2.2f) * dt);
            else Y = g;
            if (Y < g) Y = g;
            Climb = (Y - y0) / dt;
            var air = Flying || Y > g + 0.12f;
            Fly = Move(Fly, air ? 1f : 0f, dt * (air ? 4.5f : 3.6f));

            // baktığı yön: giderken yoluna, dururken Okti'ye
            var moving = Speed > 0.35f;
            var want = moving ? (float)Math.Atan2(_vx, _vz) / Deg : far > 0.2f && l.Speed < 0.15f ? (float)Math.Atan2(l.X - X, l.Z - Z) / Deg : l.Yaw;
            var d = Wrap(want - Yaw); var turn = Limit(d * 6f, air ? 260f : 320f); Yaw = Wrap(Yaw + turn * dt); Turn = turn;

            // kanat: yükselirken ve yetişirken çırpar, aynı hızda giderken arada süzülür
            var work = Clamp01(Climb * 0.6f) + Clamp01((dist - 0.6f) * 0.5f) + (l.OffGround ? 0f : 0.25f) + (Speed < 2f ? 0.6f : 0f);
            Flap = Move(Flap, air ? Clamp01(work) : 0f, dt * 2.2f);
            if (!air && Speed > 0.05f) Step += dt * Speed * 2f * (float)Math.PI / (0.40f + 0.15f * Speed);
            Waiting = !air && !moving && l.Speed < 0.15f ? Waiting + dt : 0f;
        }

        private static bool Spot(Leader l, float fx, float fz, float rx, float rz, float side, Func<float, float, bool> walkable, out float x, out float z)
        {
            x = l.X + rx * SideGap * side - fx * BackGap; z = l.Z + rz * SideGap * side - fz * BackGap;
            return walkable == null || walkable(x, z);
        }

        /// <summary>Hedefe kaymış yer Okti'nin içine düşüyorsa (hedef öbür yanda, orası kapalı) kaymamış yan yer.</summary>
        private static bool Lead(Leader at, Leader l, float fx, float fz, float rx, float rz, float side, Func<float, float, bool> walkable, out float x, out float z)
            => Spot(at, fx, fz, rx, rz, side, walkable, out x, out z) && Len(x - l.X, z - l.Z) > 0.95f || Spot(l, fx, fz, rx, rz, side, walkable, out x, out z);

        private static bool Behind(Leader l, float fx, float fz, float rx, float rz, Func<float, float, bool> walkable, ref float gx, ref float gz)
        {
            // Okti'nin çevresi: önce tam arkası, sonra iki yana açılarak öne doğru; önce yakın, sonra uzak halka
            for (var ring = 0; ring < 2; ring++)
                for (var i = 0; i < 16; i++)
                {
                    float a = ((i & 1) == 0 ? -1f : 1f) * ((i + 1) / 2) * 22.5f * Deg, d = ring == 0 ? 1.0f : 1.7f, back = Cos(a) * d, side = Sin(a) * d;
                    float x = l.X + rx * side - fx * back, z = l.Z + rz * side - fz * back;
                    if (walkable == null || walkable(x, z)) { gx = x; gz = z; return true; }
                }
            return false;
        }

        private const float Deg = (float)(Math.PI / 180.0);
        private static float Sin(float a) => (float)Math.Sin(a);
        private static float Cos(float a) => (float)Math.Cos(a);
        private static float Len(float a, float b) => (float)Math.Sqrt(a * a + b * b);
        private static float Limit(float v, float m) => v > m ? m : v < -m ? -m : v;
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Move(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        private static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a < -180f ? a + 360f : a; }
        private static void Clamp(ref float x, ref float z, float m) { var l = Len(x, z); if (l > m) { x *= m / l; z *= m / l; } }
    }
}
