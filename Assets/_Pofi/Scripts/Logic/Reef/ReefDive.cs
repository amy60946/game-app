using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Reef
{
    // Mercan Koyu (Yüzme Koyu, 22 Aralık 2026): Okti suyun altında parmağın gösterdiği yere yüzer. Solmuş mercan bahçelerindeki
    // çöpleri toplayınca bahçe renklenir ve saklanan bir deniz dostu geri gelir. Serbest keşif: can, süre ve ceza yok.

    public enum ReefEvent { Litter, Shell, GardenAlive, Boost, AllDone }

    public sealed class ReefConfig
    {
        public int Gardens, LitterEach, Shells, Rocks;
        public float Speed, Length;

        public static ReefConfig For(AgeBand band, int dive)
        {
            var k = Math.Min(3, (Math.Max(1, dive) - 1) / 2);
            switch (band)
            {
                case AgeBand.K: return new ReefConfig { Gardens = 2 + k / 2, LitterEach = 2, Shells = 14, Rocks = 3, Speed = 4.6f, Length = 44f + k * 4f };
                case AgeBand.A: return new ReefConfig { Gardens = 3, LitterEach = 2 + k / 2, Shells = 20, Rocks = 6, Speed = 5f, Length = 56f + k * 4f };
                case AgeBand.B: return new ReefConfig { Gardens = 3 + k / 2, LitterEach = 3, Shells = 26, Rocks = 9, Speed = 5.4f, Length = 66f + k * 5f };
                default: return new ReefConfig { Gardens = 4, LitterEach = 3 + k / 2, Shells = 30, Rocks = 11, Speed = 5.7f, Length = 72f + k * 5f };
            }
        }
    }

    public sealed class Garden { public int Id, Left, Friend; public float X, Z; public bool Alive => Left == 0; public const float R = 4f; }
    public sealed class Litter { public int Garden, Kind; public float X, Z; public bool Taken; }
    public sealed class Shell { public float X, Z; public bool Taken; }
    public struct ReefRock { public float X, Z, R; public bool Arch; }
    /// <summary>Kabarcık akıntısı: içinden geçince kısa süre hızlanır.</summary>
    public sealed class Bubbles { public float X, Z; public float Rest; public const float R = 1.5f; }

    public sealed class ReefDive
    {
        public const float HalfW = 12f, BodyR = 0.75f, Reach = 1.35f, BoostTime = 1.6f;
        public const int FriendKinds = 8;

        public ReefConfig Config { get; }
        public readonly List<Garden> Gardens = new List<Garden>();
        public readonly List<Litter> Litters = new List<Litter>();
        public readonly List<Shell> Shells = new List<Shell>();
        public readonly List<ReefRock> Rocks = new List<ReefRock>();
        public readonly List<Bubbles> Jets = new List<Bubbles>();

        public float X { get; private set; }
        public float Z { get; private set; } = 2f;
        public float VX { get; private set; }
        public float VZ { get; private set; }
        public float Time { get; private set; }
        public float Boost { get; private set; }
        public int ShellCount { get; private set; }
        public int LitterCount { get; private set; }
        public int LastGarden { get; private set; } = -1;
        public bool Done { get; private set; }

        /// <param name="friends">Bahçelere saklanacak dostlar (0..FriendKinds-1), sırayla; ekran tanışılmamışları öne koyar.</param>
        public ReefDive(AgeBand band, int dive, int seed, IReadOnlyList<int> friends = null)
        {
            Config = ReefConfig.For(band, dive);
            var rng = new Random(seed); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var gap = (Config.Length - 12f) / Config.Gardens;
            var left = rng.Next(2) == 0 ? -1f : 1f;
            for (var i = 0; i < Config.Gardens; i++)
            {
                var g = new Garden { Id = i, X = left * R(3.5f, 7f), Z = 12f + gap * (i + 0.4f) + R(-1f, 1f), Left = Config.LitterEach,
                    Friend = friends != null && friends.Count > 0 ? friends[i % friends.Count] : rng.Next(FriendKinds) };
                left = -left; Gardens.Add(g);
                var a0 = R(0f, 6.28f);
                for (var k = 0; k < Config.LitterEach; k++)
                {
                    var a = a0 + k * 6.283f / Config.LitterEach; var d = R(1.9f, 3.1f);
                    Litters.Add(new Litter { Garden = i, Kind = rng.Next(3), X = g.X + (float)Math.Cos(a) * d, Z = g.Z + (float)Math.Sin(a) * d });
                }
            }
            for (var tries = 0; Rocks.Count < Config.Rocks && tries < 500; tries++)
            {
                var r = new ReefRock { X = R(-HalfW + 1f, HalfW - 1f), Z = R(8f, Config.Length - 3f), R = R(0.9f, 1.4f) };
                var ok = true;
                foreach (var g in Gardens) if (Dist(r.X, r.Z, g.X, g.Z) < Garden.R + r.R + 1.6f) ok = false;
                foreach (var o in Rocks) if (Dist(r.X, r.Z, o.X, o.Z) < r.R + o.R + 2.6f) ok = false;
                if (ok) Rocks.Add(r);
            }
            // kabuklar bir bahçeden ötekine kıvrılan ize dizilir: çocuk izi izleyince yolu kendiliğinden bulur
            float px = 0f, pz = 3f; var extra = Math.Max(0, Config.Shells - Config.Shells / Config.Gardens * Config.Gardens);
            foreach (var g in Gardens)
            {
                var per = Math.Max(1, Config.Shells / Config.Gardens + (g.Id < extra ? 1 : 0));      // bölümden kalan kabuklar ilk bahçelere
                for (var k = 0; k < per; k++)
                {
                    var t = (k + 0.6f) / per; var bend = (float)Math.Sin(t * 3.14159f) * R(1.2f, 1.6f) * (g.Id % 2 == 0 ? 1f : -1f);
                    float sx = Clamp(px + (g.X - px) * t + bend, -HalfW + 0.8f, HalfW - 0.8f), sz = pz + (g.Z - pz) * t;
                    foreach (var r in Rocks) { var d = Dist(sx, sz, r.X, r.Z); var min = r.R + 1f; if (d < min) sx = r.X + (sx >= r.X ? 1f : -1f) * min; }
                    Shells.Add(new Shell { X = Clamp(sx, -HalfW + 0.5f, HalfW - 0.5f), Z = sz });
                }
                if (g.Id > 0)
                {
                    // baloncuk kaynağı kayanın içinde kalırsa alınamıyordu: kayanın kenarına kaydırılır
                    float jx = (px + g.X) * 0.5f, jz = (pz + g.Z) * 0.5f;
                    foreach (var r in Rocks) { var d = Dist(jx, jz, r.X, r.Z); var min = r.R + 1f; if (d < min) jx = r.X + (jx >= r.X ? 1f : -1f) * (float)Math.Sqrt(Math.Max(0f, min * min - (jz - r.Z) * (jz - r.Z))); }
                    Jets.Add(new Bubbles { X = Clamp(jx, -HalfW + 0.5f, HalfW - 0.5f), Z = jz });
                }
                px = g.X; pz = g.Z;
            }
        }

        /// <summary>Bir adım: hedef verilirse ona yüzer (yaklaşınca yavaşlar), verilmezse süzülüp durur.</summary>
        public void Step(float dt, float? tx, float? tz, List<ReefEvent> events = null)
        {
            if (dt <= 0f || Done) return;
            Time += dt; Boost = Math.Max(0f, Boost - dt);
            float wx = 0f, wz = 0f;
            if (tx.HasValue && tz.HasValue)
            {
                float dx = tx.Value - X, dz = tz.Value - Z; var d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > 0.15f) { var sp = Config.Speed * (Boost > 0f ? 1.7f : 1f) * Math.Min(1f, d / 1.6f); wx = dx / d * sp; wz = dz / d * sp; }
            }
            var ease = Math.Min(1f, dt * (tx.HasValue ? 4.2f : 1.8f));   // suda: yumuşak kalkış, süzülerek duruş
            VX += (wx - VX) * ease; VZ += (wz - VZ) * ease;
            X = Clamp(X + VX * dt, -HalfW, HalfW); Z = Clamp(Z + VZ * dt, 0f, Config.Length);
            foreach (var r in Rocks)
            {
                var d = Dist(X, Z, r.X, r.Z); var min = r.R + BodyR; if (d >= min) continue;
                float nx = d > 0.001f ? (X - r.X) / d : 1f, nz = d > 0.001f ? (Z - r.Z) / d : 0f;
                X = r.X + nx * min; Z = r.Z + nz * min;
                var into = VX * nx + VZ * nz; if (into < 0f) { VX -= nx * into; VZ -= nz * into; }   // kayanın çevresinden kayar
            }
            foreach (var j in Jets)
            {
                j.Rest = Math.Max(0f, j.Rest - dt);
                if (j.Rest > 0f || Dist(X, Z, j.X, j.Z) > Bubbles.R) continue;
                j.Rest = 6f; Boost = BoostTime; events?.Add(ReefEvent.Boost);
            }
            foreach (var s in Shells)
                if (!s.Taken && Dist(X, Z, s.X, s.Z) < Reach) { s.Taken = true; ShellCount++; events?.Add(ReefEvent.Shell); }
            foreach (var l in Litters)
            {
                if (l.Taken || Dist(X, Z, l.X, l.Z) >= Reach) continue;
                l.Taken = true; LitterCount++; events?.Add(ReefEvent.Litter);
                var g = Gardens[l.Garden]; g.Left--;
                if (g.Left > 0) continue;
                LastGarden = g.Id; events?.Add(ReefEvent.GardenAlive);
            }
            foreach (var g in Gardens) if (!g.Alive) return;
            Done = true; events?.Add(ReefEvent.AllDone);
        }

        /// <summary>Sıradaki solmuş bahçe (ok ve ışık sütunu gösterir); hepsi canlıysa null.</summary>
        public Garden Next()
        {
            Garden best = null; var bd = float.MaxValue;
            foreach (var g in Gardens) { if (g.Alive) continue; var d = Dist(X, Z, g.X, g.Z); if (d < bd) { bd = d; best = g; } }
            return best;
        }

        public int Alive { get { var n = 0; foreach (var g in Gardens) if (g.Alive) n++; return n; } }
        public int Stars => 1 + (Done ? 1 : 0) + (Done && ShellCount * 10 >= Shells.Count * 7 ? 1 : 0);
        public int SuggestedXp => Math.Min(40, 5 + LitterCount * 2 + Alive * 4 + ShellCount / 3);

        /// <summary>Otomatik dalgıç (testler, çekimler): en yakın çöpe yüzer, kayanın yanından dolanır.</summary>
        public (float X, float Z) Bot()
        {
            Litter pick = null; var bd = float.MaxValue;
            foreach (var l in Litters) { if (l.Taken) continue; var d = Dist(X, Z, l.X, l.Z); if (d < bd) { bd = d; pick = l; } }
            if (pick == null) return (X, Z);
            float dx = (pick.X - X) / Math.Max(0.01f, bd), dz = (pick.Z - Z) / Math.Max(0.01f, bd);
            foreach (var r in Rocks)
            {
                float rx = r.X - X, rz = r.Z - Z; var along = rx * dx + rz * dz; var side = rx * dz - rz * dx;
                if (along < 0f || along > Math.Min(bd, 5f) || Math.Abs(side) > r.R + BodyR + 0.2f) continue;
                var s = side >= 0f ? -1f : 1f;
                return (r.X + dz * s * (r.R + BodyR + 1f), r.Z - dx * s * (r.R + BodyR + 1f));
            }
            return (X + dx * Math.Max(2f, bd), Z + dz * Math.Max(2f, bd));
        }

        public static float Dist(float ax, float az, float bx, float bz) { float dx = ax - bx, dz = az - bz; return (float)Math.Sqrt(dx * dx + dz * dz); }
        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
