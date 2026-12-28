using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Beam
{
    // Fener Nöbeti (Deniz Feneri, 22 Aralık 2026; kullanıcı: "fener içindeki oyun çok basit, Gezegen oyunu gibi oyunlar geliştir").
    // Çocuk fenerin ışığını parmağıyla denizde gezdirir. Işığı gören tekne ışığa doğru yelken açar: ışığı önünde tutup kayaların
    // arasından limana getirir. Işık denizin üstünden geçerken yakamozlar parlar; gecede bir gizli deniz dostu vardır.
    // Kaybetmek yok: kayaya değen tekne yalnız geri seker, gün doğunca kalan tekneler yolunu kendi bulur. Coin yok.
    // Kurallar burada (tohumla deterministik, testli); çizim Runtime/Screens/LightWatchScreen.

    public enum WatchEvent { BoatArrives, BoatHome, Bump, Spark, FriendFound, Dawn }

    /// <summary>Yaş grubu + gece numarasına göre ayar. Gece ilerledikçe bir şey eklenir: önce kaya, sonra akıntı, sonra sis.</summary>
    public sealed class WatchConfig
    {
        public int Boats, AtOnce, Rocks, Sparks, Fogs;
        public float BoatSpeed, LightRadius, NightSeconds, SpawnEvery, Current;
        public int CleanBumps;   // üçüncü yıldız için en çok sekme

        public static WatchConfig For(AgeBand band, int night)
        {
            var n = Math.Max(1, night);
            var step = Math.Min(4, (n - 1) / 2);   // iki gecede bir küçük basamak, en çok 4
            WatchConfig c;
            switch (band)
            {
                case AgeBand.K: c = new WatchConfig { Boats = 2, AtOnce = 1, Rocks = 0, Sparks = 14, BoatSpeed = 3.2f, LightRadius = 5.2f, NightSeconds = 80f, SpawnEvery = 9f, CleanBumps = 6 }; break;
                case AgeBand.A: c = new WatchConfig { Boats = 3, AtOnce = 2, Rocks = 2, Sparks = 18, BoatSpeed = 3.2f, LightRadius = 4.6f, NightSeconds = 85f, SpawnEvery = 8f, CleanBumps = 3 }; break;
                case AgeBand.B: c = new WatchConfig { Boats = 5, AtOnce = 3, Rocks = 4, Sparks = 22, BoatSpeed = 3.4f, LightRadius = 4.1f, NightSeconds = 90f, SpawnEvery = 7f, CleanBumps = 2 }; break;
                default: c = new WatchConfig { Boats = 6, AtOnce = 3, Rocks = 5, Sparks = 24, BoatSpeed = 3.5f, LightRadius = 3.8f, NightSeconds = 95f, SpawnEvery = 6f, CleanBumps = 2 }; break;
            }
            c.Boats += band == AgeBand.K ? step / 2 : step;
            c.Rocks += n == 1 ? -Math.Min(1, c.Rocks) : step;            // ilk gece biraz daha açık deniz
            c.Current = n >= 3 ? (band == AgeBand.K ? 0.1f : band == AgeBand.A ? 0.2f : 0.32f) : 0f;
            c.Fogs = band == AgeBand.K || n < 4 ? 0 : band == AgeBand.A ? 1 : n < 7 ? 1 : 2;
            c.NightSeconds += step * 6f;
            return c;
        }
    }

    public struct SeaRock { public float X, Z, R; public int Variant; }
    public sealed class SeaSpark { public float X, Z, Lit; public bool Taken; }
    public sealed class SeaFog { public float X, Z, R, Drift; }

    public sealed class Boat
    {
        public int Id, Color;
        public float X, Z, Heading;        // yön: derece, 0 = +Z (açık deniz), 180 = liman
        public float Speed, KnockX, KnockZ, Cooldown;
        public bool Lit, Home, Active;
        public int Bumps;
    }

    /// <summary>Denizin kendisi: kayalar, yakamoz, sis ve gizli dost; aynı tohum hep aynı geceyi verir.</summary>
    public sealed class SeaMap
    {
        public const float HalfW = 19f, Far = 28f;
        public const float HarborX = 0f, HarborZ = 4f, HarborR = 2.4f, HarborPull = 5.2f;
        /// <summary>İki kayanın kenarları arasında tekneye her zaman bu kadar yol kalır (m).</summary>
        public const float Passage = 3f;

        public readonly List<SeaRock> Rocks = new List<SeaRock>();
        public readonly List<SeaSpark> Sparks = new List<SeaSpark>();
        public readonly List<SeaFog> Fogs = new List<SeaFog>();
        public readonly List<(float X, float Z)> Spawns = new List<(float, float)>();
        public readonly float FriendX, FriendZ;
        public readonly int Friend;                       // 0..FriendKinds-1
        public const int FriendKinds = 5;                 // balina, yunus, kaplumbağa, denizanası, vatoz

        public SeaMap(WatchConfig cfg, int seed)
        {
            var rng = new Random(seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (var tries = 0; Rocks.Count < cfg.Rocks && tries < 400; tries++)
            {
                var r = new SeaRock { X = R(-HalfW + 1.5f, HalfW - 1.5f), Z = R(10f, 21f), R = R(0.9f, 1.55f), Variant = rng.Next(2) };
                var ok = true;
                foreach (var o in Rocks) if (Dist(r.X, r.Z, o.X, o.Z) < r.R + o.R + Passage) { ok = false; break; }
                if (ok) Rocks.Add(r);
            }
            for (var tries = 0; Sparks.Count < cfg.Sparks && tries < 600; tries++)
            {
                var s = new SeaSpark { X = R(-HalfW, HalfW), Z = R(8f, Far - 2f) };
                var ok = !OnRock(s.X, s.Z, 0.5f);
                foreach (var o in Sparks) if (Dist(s.X, s.Z, o.X, o.Z) < 1.6f) { ok = false; break; }
                if (ok) Sparks.Add(s);
            }
            for (var i = 0; i < cfg.Fogs; i++)
                Fogs.Add(new SeaFog { X = R(-11f, 11f), Z = R(12f, 20f), R = R(3.4f, 4.4f), Drift = (rng.Next(2) == 0 ? -1f : 1f) * R(0.25f, 0.45f) });
            // tekneler dönüşümlü olarak ufkun solundan, ortasından ve sağından gelir (üst üste binmesin)
            var first = rng.Next(3);
            for (var i = 0; i < cfg.Boats; i++)
            {
                var lane = (first + i) % 3 - 1;
                var x = lane * 12f + R(-2f, 2f); var z = R(23.5f, 26.5f);
                Spawns.Add((x, z));
            }
            do { FriendX = R(-HalfW + 2f, HalfW - 2f); FriendZ = R(11f, 24f); } while (OnRock(FriendX, FriendZ, 1.6f));
            Friend = rng.Next(FriendKinds);
        }

        public bool OnRock(float x, float z, float pad)
        {
            foreach (var r in Rocks) if (Dist(x, z, r.X, r.Z) < r.R + pad) return true;
            return false;
        }

        public static float Dist(float ax, float az, float bx, float bz)
        {
            var dx = ax - bx; var dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }

    public sealed class WatchResult
    {
        public int Stars, Sparks, Home, Boats, Bumps, SuggestedXp;
        public bool Friend, AllHome;
    }

    /// <summary>Bir nöbet: ışık konumu her adımda verilir, tekneler ona göre yol alır.</summary>
    public sealed class LightWatch
    {
        public const float BoatR = 0.9f, SparkTime = 0.12f, FriendTime = 0.9f, FollowTurn = 150f;

        public WatchConfig Config { get; }
        public SeaMap Map { get; }
        public readonly List<Boat> Boats = new List<Boat>();
        public float LightX { get; private set; }
        public float LightZ { get; private set; } = 14f;
        public float Radius { get; private set; }
        public float Time { get; private set; }
        public float FriendLit { get; private set; }
        public bool FriendFound { get; private set; }
        public int Sparks { get; private set; }
        public int Bumps { get; private set; }
        public int HomeCount { get; private set; }
        public bool Over { get; private set; }
        public bool AllHome => HomeCount >= Config.Boats;
        /// <summary>Gecenin ne kadarı geçti (0..1): gökyüzü buna göre ağarır.</summary>
        public float Progress => Math.Min(1f, Time / Config.NightSeconds);

        private float _spawnIn = 0.4f;
        private int _spawned;

        public LightWatch(AgeBand band, int night, int seed) : this(WatchConfig.For(band, night), seed) { }

        public LightWatch(WatchConfig cfg, int seed)
        {
            Config = cfg; Map = new SeaMap(cfg, seed); Radius = cfg.LightRadius;
        }

        public void Step(float dt, float lightX, float lightZ, List<WatchEvent> events = null)
        {
            if (Over || dt <= 0f) return;
            LightX = Clamp(lightX, -SeaMap.HalfW, SeaMap.HalfW); LightZ = Clamp(lightZ, 3f, SeaMap.Far);
            Time += dt;
            foreach (var f in Map.Fogs)
            {
                f.X += f.Drift * dt;
                if (Math.Abs(f.X) > SeaMap.HalfW - 3f) f.Drift = -Math.Sign(f.X) * Math.Abs(f.Drift);
            }
            Radius = Config.LightRadius * (InFog(LightX, LightZ) ? 0.72f : 1f);
            Spawn(dt, events);
            foreach (var b in Boats) if (b.Active) Sail(b, dt, events);
            Separate();
            foreach (var s in Map.Sparks)
            {
                if (s.Taken) continue;
                if (SeaMap.Dist(s.X, s.Z, LightX, LightZ) < Radius * 0.7f) s.Lit += dt; else s.Lit = Math.Max(0f, s.Lit - dt);
                if (s.Lit < SparkTime) continue;
                s.Taken = true; Sparks++; events?.Add(WatchEvent.Spark);
            }
            if (!FriendFound)
            {
                FriendLit = SeaMap.Dist(Map.FriendX, Map.FriendZ, LightX, LightZ) < Radius * 0.75f ? FriendLit + dt : Math.Max(0f, FriendLit - dt * 0.6f);
                if (FriendLit >= FriendTime) { FriendFound = true; events?.Add(WatchEvent.FriendFound); }
            }
            if (AllHome || Time >= Config.NightSeconds) { Over = true; events?.Add(WatchEvent.Dawn); }
        }

        public bool InFog(float x, float z)
        {
            foreach (var f in Map.Fogs) if (SeaMap.Dist(x, z, f.X, f.Z) < f.R) return true;
            return false;
        }

        private void Spawn(float dt, List<WatchEvent> events)
        {
            if (_spawned >= Config.Boats) return;
            _spawnIn -= dt;
            var active = 0;
            foreach (var b in Boats) if (b.Active) active++;
            // denizde hiç tekne yoksa beklemeden yenisi gelir
            if (active >= Config.AtOnce || (_spawnIn > 0f && active > 0) || (_spawned == 0 && _spawnIn > 0f)) return;
            var p = Map.Spawns[_spawned];
            Boats.Add(new Boat { Id = _spawned, Color = _spawned % 5, X = p.X, Z = p.Z, Heading = 180f, Active = true });
            _spawned++; _spawnIn = Config.SpawnEvery;
            events?.Add(WatchEvent.BoatArrives);
        }

        private void Sail(Boat b, float dt, List<WatchEvent> events)
        {
            b.Cooldown = Math.Max(0f, b.Cooldown - dt);
            var toLight = SeaMap.Dist(b.X, b.Z, LightX, LightZ);
            var toHome = SeaMap.Dist(b.X, b.Z, SeaMap.HarborX, SeaMap.HarborZ);
            b.Lit = toLight < Radius + BoatR;
            var near = toHome < SeaMap.HarborPull;          // liman ağzında tekne kendi girer
            float tx, tz, want;
            if (near) { tx = SeaMap.HarborX; tz = SeaMap.HarborZ; want = Config.BoatSpeed; }
            else if (b.Lit) { tx = LightX; tz = LightZ; want = Config.BoatSpeed * Math.Min(1f, toLight / 1.1f); }
            else { tx = b.X + (float)Math.Sin(b.Heading * Rad); tz = b.Z + (float)Math.Cos(b.Heading * Rad); want = 0f; }
            if (b.Cooldown > 0f) want *= 0.25f;
            if (want > 0.05f)
            {
                var goal = (float)(Math.Atan2(tx - b.X, tz - b.Z) / Rad);
                b.Heading = Turn(b.Heading, goal, FollowTurn * dt);
            }
            b.Speed += (want - b.Speed) * Math.Min(1f, dt * 3.2f);
            var len = SeaMap.Dist(b.X, b.Z, tx, tz);
            if (len > 0.001f)
            {
                b.X += (tx - b.X) / len * Math.Min(len, b.Speed * dt); b.Z += (tz - b.Z) / len * Math.Min(len, b.Speed * dt);
            }
            if (!b.Lit && !near) b.X += Config.Current * dt * (b.Id % 2 == 0 ? 1f : -1f);
            b.X += b.KnockX * dt; b.Z += b.KnockZ * dt;
            var fade = Math.Max(0f, 1f - dt * 3f); b.KnockX *= fade; b.KnockZ *= fade;
            foreach (var r in Map.Rocks)
            {
                var d = SeaMap.Dist(b.X, b.Z, r.X, r.Z); var min = r.R + BoatR;
                if (d >= min) continue;
                var nx = d > 0.001f ? (b.X - r.X) / d : 0f; var nz = d > 0.001f ? (b.Z - r.Z) / d : 1f;
                b.X = r.X + nx * min; b.Z = r.Z + nz * min;
                if (b.Cooldown > 0f) continue;
                b.KnockX = nx * 3.4f; b.KnockZ = nz * 3.4f; b.Speed = 0f; b.Cooldown = 0.9f; b.Bumps++; Bumps++;
                events?.Add(WatchEvent.Bump);
            }
            b.X = Clamp(b.X, -SeaMap.HalfW, SeaMap.HalfW); b.Z = Clamp(b.Z, 3.5f, SeaMap.Far);
            if (SeaMap.Dist(b.X, b.Z, SeaMap.HarborX, SeaMap.HarborZ) >= SeaMap.HarborR) return;
            b.Active = false; b.Home = true; HomeCount++; events?.Add(WatchEvent.BoatHome);
        }

        /// <summary>Aynı ışığı izleyen tekneler birbirinin içine girmez.</summary>
        private void Separate()
        {
            for (var i = 0; i < Boats.Count; i++)
                for (var j = i + 1; j < Boats.Count; j++)
                {
                    var a = Boats[i]; var b = Boats[j];
                    if (!a.Active || !b.Active) continue;
                    var d = SeaMap.Dist(a.X, a.Z, b.X, b.Z); const float min = BoatR * 2.1f;
                    if (d >= min) continue;
                    var nx = d > 0.001f ? (a.X - b.X) / d : 1f; var nz = d > 0.001f ? (a.Z - b.Z) / d : 0f;
                    var push = (min - d) * 0.5f;
                    a.X += nx * push; a.Z += nz * push; b.X -= nx * push; b.Z -= nz * push; OffRocks(a); OffRocks(b);
                }
        }

        /// <summary>Komşu teknenin ittiği tekne kayanın içine girmez: bir sonraki adımda çarpma sayılıp geri sekiyordu.</summary>
        private void OffRocks(Boat b)
        {
            foreach (var r in Map.Rocks)
            {
                var d = SeaMap.Dist(b.X, b.Z, r.X, r.Z); var min = r.R + BoatR + 0.01f;
                if (d >= min || d < 0.001f) continue;
                b.X = r.X + (b.X - r.X) / d * min; b.Z = r.Z + (b.Z - r.Z) / d * min;
            }
        }

        public WatchResult Result()
        {
            var clean = AllHome && Bumps <= Config.CleanBumps;
            return new WatchResult
            {
                Stars = 1 + (AllHome ? 1 : 0) + (clean ? 1 : 0),
                Sparks = Sparks, Home = HomeCount, Boats = Config.Boats, Bumps = Bumps, Friend = FriendFound, AllHome = AllHome,
                SuggestedXp = Math.Min(40, 5 + HomeCount * 4 + Sparks / 3 + (FriendFound ? 5 : 0) + (AllHome ? 6 : 0)),
            };
        }

        /// <summary>
        /// Otomatik bekçi (testler ve çekimler): limana en yakın tekneyi seçer, ışığı onun önünde, kayaları dolanan yol (<see cref="SeaWay"/>) üstünde tutar.
        /// </summary>
        public (float X, float Z) Bot(float dt)
        {
            Boat pick = null; var best = float.MaxValue;
            foreach (var b in Boats)
            {
                if (!b.Active) continue;
                var d = SeaMap.Dist(b.X, b.Z, SeaMap.HarborX, SeaMap.HarborZ);
                if (d > SeaMap.HarborPull && d < best) { best = d; pick = b; }
            }
            if (pick == null) return Glide(0f, 14f, dt);
            _way ??= new SeaWay(Map);
            var (tx, tz) = _way.Ahead(pick.X, pick.Z, Radius * 0.75f);
            return Glide(tx, tz, dt);
        }

        private SeaWay _way;

        private (float, float) Glide(float x, float z, float dt)
        {
            var d = SeaMap.Dist(x, z, LightX, LightZ); var max = 16f * dt;
            return d <= max ? (x, z) : (LightX + (x - LightX) / d * max, LightZ + (z - LightZ) / d * max);
        }

        private const double Rad = Math.PI / 180.0;
        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        private static float Turn(float from, float to, float max)
        {
            var d = (to - from) % 360f; if (d > 180f) d -= 360f; if (d < -180f) d += 360f;
            return from + Clamp(d, -max, max);
        }
    }

    /// <summary>
    /// Limana giden yol: yarım metrelik ızgarada kayaları dolanan en kısa uzaklık. Bekçi (test, çekim) ve "yolu göster" ipucu kullanır.
    /// </summary>
    public sealed class SeaWay
    {
        private const float Cell = 0.5f;
        private readonly int _w, _h;
        private readonly float[] _d;

        public SeaWay(SeaMap map)
        {
            _w = (int)(SeaMap.HalfW * 2f / Cell) + 1; _h = (int)(SeaMap.Far / Cell) + 1;
            _d = new float[_w * _h];
            for (var i = 0; i < _d.Length; i++) _d[i] = float.MaxValue;
            var blocked = new bool[_d.Length];
            for (var i = 0; i < _d.Length; i++) blocked[i] = map.OnRock(X(i), Z(i), LightWatch.BoatR + 0.45f);
            var open = new SortedSet<(float D, int I)>();
            var s = At(SeaMap.HarborX, SeaMap.HarborZ); _d[s] = 0f; open.Add((0f, s));
            while (open.Count > 0)
            {
                var (d, i) = open.Min; open.Remove((d, i));
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        int x = i % _w + dx, z = i / _w + dz;
                        if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= _w || z >= _h) continue;
                        var j = z * _w + x; if (blocked[j]) continue;
                        var nd = d + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Cell;
                        if (nd >= _d[j]) continue;
                        if (_d[j] < float.MaxValue) open.Remove((_d[j], j));
                        _d[j] = nd; open.Add((nd, j));
                    }
            }
        }


        /// <summary>Verilen noktadan limana doğru, yol üstünde <paramref name="dist"/> metre ilerisi.</summary>
        public (float X, float Z) Ahead(float x, float z, float dist)
        {
            var i = At(x, z);
            for (var went = 0f; went < dist; )
            {
                var best = i;
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        int cx = i % _w + dx, cz = i / _w + dz;
                        if (cx < 0 || cz < 0 || cx >= _w || cz >= _h) continue;
                        if (_d[cz * _w + cx] < _d[best]) best = cz * _w + cx;
                    }
                if (best == i) break;
                went += SeaMap.Dist(X(i), Z(i), X(best), Z(best)); i = best;
            }
            return (X(i), Z(i));
        }

        private float X(int i) => i % _w * Cell - SeaMap.HalfW;
        private float Z(int i) => i / _w * Cell;
        private int At(float x, float z) =>
            Math.Max(0, Math.Min(_h - 1, (int)Math.Round(z / Cell))) * _w + Math.Max(0, Math.Min(_w - 1, (int)Math.Round((x + SeaMap.HalfW) / Cell)));
    }
}
