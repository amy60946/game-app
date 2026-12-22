using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public sealed class SoarRing { public float X, Y, Z, R; public int Tint; public bool Passed, Gone; }
    /// <summary>Yolun üstündeki engel: kaya kulesi ya da ağaç tepesi (küre gibi yumuşak iter).</summary>
    public sealed class SoarBlock { public float X, Y, Z, R; public bool Tower; }
    public enum SoarEvent { Ring, Chain, Bump, Zone, Land }

    /// <summary>
    /// Halkalı Süzülüş (rüzgârlı tepe, 23 Aralık 2026): Okti ormanın, kanyonun, bulutların ve denizin üstünden süzülür. Parmak yön verir; halkalar kanat izini boyar.
    /// Çarpınca yumuşakça sekip sürer: kaybetme, süre ve puan yok.
    /// </summary>
    public sealed class SoarRun
    {
        public readonly float Speed, Length; public readonly List<SoarRing> Rings = new List<SoarRing>(); public readonly List<SoarBlock> Blocks = new List<SoarBlock>();
        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public float VX { get; private set; }
        public float VY { get; private set; }
        /// <summary>Halka zinciriyle gelen hız payı (0..1); kendiliğinden söner.</summary>
        public float Boost { get; private set; }
        public int Passed { get; private set; }
        public int Zone { get; private set; }
        public int LastRing { get; private set; } = -1;
        public bool Done { get; private set; }
        private int _chain; private float _bump;
        public const float HalfW = 11f;

        public static float PathX(float k, float ph) => 6.2f * (float)Math.Sin(k * 11f + ph) + 2.6f * (float)Math.Sin(k * 23f + ph * 2f);
        /// <summary>Yolun yüksekliği (0..1 pay): tepeden kanyona iner, bulutlara çıkar, denize süzülür, kumsala konar.</summary>
        private float _wait = 5f;
        private static readonly float[] PathAt = { 0f, 0.12f, 0.24f, 0.42f, 0.56f, 0.68f, 0.86f, 1f }, PathUp = { 17f, 15f, 8.5f, 8f, 19f, 21f, 6f, 1.2f };
        public static float PathY(float k)
        {
            float[] at = PathAt, y = PathUp;
            for (var i = 1; i < at.Length; i++) if (k <= at[i]) { var t = (k - at[i - 1]) / (at[i] - at[i - 1]); t = t * t * (3f - 2f * t); return y[i - 1] + (y[i] - y[i - 1]) * t; }
            return y[y.Length - 1];
        }
        /// <summary>0 orman, 1 kanyon, 2 bulut, 3 deniz.</summary>
        public static int ZoneOf(float k) => k < 0.20f ? 0 : k < 0.48f ? 1 : k < 0.72f ? 2 : 3;
        public readonly float Phase;

        public SoarRun(AgeBand band, int seed)
        {
            var r = new Random(seed); Phase = (float)r.NextDouble() * 6.28f; Speed = band == AgeBand.K ? 10f : band == AgeBand.A ? 12f : band == AgeBand.B ? 13.5f : 15f;
            var n = band == AgeBand.K ? 15 : band == AgeBand.A ? 19 : band == AgeBand.B ? 23 : 26; var size = band == AgeBand.K ? 2.7f : band == AgeBand.A ? 2.3f : band == AgeBand.B ? 2.0f : 1.8f; Length = Speed * 38f; var gap = Length * 0.86f / n;
            for (var i = 0; i < n; i++)
            {
                var z = Length * 0.06f + i * gap; var k = z / Length; float ox = ((float)r.NextDouble() - 0.5f) * 3f, oy = ((float)r.NextDouble() - 0.5f) * 2f;
                Rings.Add(new SoarRing { X = Clamp(PathX(k, Phase) + ox, -HalfW + 2f, HalfW - 2f), Y = Math.Max(2.4f, PathY(k) + oy), Z = z, R = i < 3 ? size * 1.2f : size, Tint = i % 6 });
            }
            var want = band == AgeBand.K ? 6 : band == AgeBand.A ? 9 : 13;
            for (var i = 0; i < want; i++)
            {
                var z = Length * (0.14f + 0.74f * (i + (float)r.NextDouble() * 0.6f) / want); var k = z / Length; float cx = PathX(k, Phase), s = r.Next(2) == 0 ? -1f : 1f, rad = 1.5f + (float)r.NextDouble() * 1.1f, x = cx + s * (rad + size + 2.0f + (float)r.NextDouble() * 1.6f);
                if (Math.Abs(x) > HalfW) x = cx - s * (rad + size + 2.0f); Blocks.Add(new SoarBlock { X = x, Y = PathY(k), Z = z, R = rad, Tower = ZoneOf(k) != 2 });
            }
            X = PathX(0f, Phase); Y = PathY(0f);
        }

        public void Step(float dt, float? tx, float? ty, List<SoarEvent> ev)
        {
            if (Done) return; if (_wait > 0f) { if (tx.HasValue || ty.HasValue) _wait = 0f; else { _wait -= dt; return; } }      // ilk dokunuşa kadar yerinde süzülür (en çok 5 sn)
            Boost = Math.Max(0f, Boost - dt * 0.35f); _bump = Math.Max(0f, _bump - dt); var k = Z / Length; float py = PathY(k), wx = tx ?? X, wy = ty ?? py;
            // parmak nereyi gösterirse oraya doğru yumuşakça yatar; dokunulmuyorsa yolun yüksekliğini izler
            wx = Clamp(wx, -HalfW, HalfW); wy = Clamp(wy, Math.Max(1.4f, py - 6f), py + 6f); float ax = (wx - X) * 9f - VX * 5.2f, ay = (wy - Y) * 9f - VY * 5.2f; VX = Clamp(VX + ax * dt, -11f, 11f); VY = Clamp(VY + ay * dt, -8f, 8f); X += VX * dt; Y += VY * dt; Z += Speed * (1f + 0.35f * Boost - (_bump > 0f ? 0.4f : 0f)) * dt;
            for (var i = 0; i < Rings.Count; i++)
            {
                var g = Rings[i]; if (g.Passed || g.Gone || Z < g.Z) continue; float dx = X - g.X, dy = Y + 0.5f - g.Y; if (dx * dx + dy * dy <= g.R * g.R * 1.15f) { g.Passed = true; Passed++; LastRing = i; ev.Add(SoarEvent.Ring); if (++_chain % 3 == 0) { Boost = 1f; ev.Add(SoarEvent.Chain); } } else { g.Gone = true; _chain = 0; }
            }
            foreach (var b in Blocks)
            {
                if (Math.Abs(b.Z - Z) > b.R + 0.6f) continue; float dx = X - b.X, dy = b.Tower ? 0f : Y - b.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), m = b.R + 0.55f; if (d >= m || (b.Tower && Y > b.Y + b.R + 2.2f)) continue;
                if (d < 0.01f) { dx = 1f; d = 1f; } VX = dx / d * 8f; if (!b.Tower) VY = dy / d * 6f; X = b.X + dx / d * m; if (_bump <= 0f) { _bump = 0.7f; ev.Add(SoarEvent.Bump); }
            }
            var zone = ZoneOf(Z / Length); if (zone != Zone) { Zone = zone; ev.Add(SoarEvent.Zone); }
            if (Z >= Length) { Z = Length; Done = true; ev.Add(SoarEvent.Land); }
        }

        public (float X, float Y) Bot() { foreach (var g in Rings) if (!g.Passed && !g.Gone) return (g.X, g.Y - 0.5f); return (0f, PathY(Z / Length)); }
        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
