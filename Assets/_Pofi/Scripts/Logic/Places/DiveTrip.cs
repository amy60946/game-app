using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public enum DiveEvent { Found, All, Opened, TopReached }

    /// <summary>Dipte aranan nesne: türü (gölgesi üstte görünür), yeri, bulundu mu.</summary>
    public sealed class DiveFind { public int Kind; public float X, Y, Z; public bool Got; }

    /// <summary>
    /// Serbest dalış (23 Aralık 2026, kullanıcı: "denize dalıp yüzebilme; gölette de"): Okti üç boyutta yüzer, gölgesi verilen üç şeyi yosunların ve kayaların arasında bulur, sonra
    /// ortadaki dev istiridyeye gider. Süre, hava sayacı ve kaybetme yok; çocuk istediği an yüzeye çıkar. Beceri: gölgeden tanıma, arama, yön bulma.
    /// </summary>
    public sealed class DiveTrip
    {
        public const int Kinds = 10;
        /// <summary>Bulma uzaklığı ve yüzme hızları (m/sn).</summary>
        public const float Reach = 1.9f, Slow = 2.3f, Fast = 4.6f;
        public readonly bool Lake; public readonly float R, Depth; public readonly List<DiveFind> Finds = new List<DiveFind>();
        public readonly List<(float X, float Z, float H, float W)> Mounds = new List<(float, float, float, float)>();
        public float X, Y, Z, Yaw, Pitch, Speed, Burst; private readonly float _ph; private bool _top;
        public int Got { get; private set; }
        public bool Opened { get; private set; }
        /// <summary>Son bulunan nesnenin sırası.</summary>
        public int Last { get; private set; } = -1;
        /// <summary>Hiçbir şey bulmadan geçen süre: uzadıkça sıradaki nesneden baloncuk yükselir (yazısız yardım).</summary>
        public float Quiet { get; private set; }

        public DiveTrip(bool lake, AgeBand band, int seed)
        {
            Lake = lake; R = lake ? 19f : 30f; Depth = lake ? 7.5f : 11f; var r = new Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); _ph = F(0f, 6.28f);
            var n = lake ? 5 : 8; for (var i = 0; i < n; i++) { var a = (i + F(0f, 0.6f)) / n * 6.2832f; var d = R * F(0.34f, 0.70f); Mounds.Add(((float)Math.Cos(a) * d, (float)Math.Sin(a) * d, F(0.9f, lake ? 1.7f : 2.8f), F(2.6f, 4.8f))); }
            var kinds = new List<int>(); while (kinds.Count < 3) { var k = r.Next(Kinds); if (!kinds.Contains(k)) kinds.Add(k); }
            var near = band == AgeBand.K || band == AgeBand.A ? 0.46f : 0.62f; var from = F(0f, 6.28f);
            for (var i = 0; i < 3; i++) { var a = from + i * 2.094f + F(-0.4f, 0.4f); var d = R * F(near - 0.12f, near + 0.10f); float x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d; Finds.Add(new DiveFind { Kind = kinds[i], X = x, Z = z, Y = Bed(x, z) + 0.35f }); }
            Y = Depth - 1.2f; X = 0f; Z = -R * 0.55f; Pitch = -34f; Speed = 3.6f;
        }

        /// <summary>Dip yüksekliği (m, en derin ≈ 0; yüzey <see cref="Depth"/>): kum tepecikleri, taş sırtlar, kıyıya doğru yükselen duvar.</summary>
        public float Bed(float x, float z)
        {
            var h = 0.55f + 0.38f * (float)(Math.Sin(x * 0.23 + _ph) * Math.Cos(z * 0.19 - _ph)) + 0.14f * (float)Math.Sin(x * 0.61 + z * 0.43);
            foreach (var m in Mounds) { var d = ((x - m.X) * (x - m.X) + (z - m.Z) * (z - m.Z)) / (m.W * m.W); if (d < 6f) h += m.H * (float)Math.Exp(-d * 1.4f); }
            var k = (float)Math.Sqrt(x * x + z * z) / R + 0.045f * (float)Math.Sin(Math.Atan2(z, x) * 5.0 + _ph); var w = Math.Min(1f, Math.Max(0f, (k - 0.80f) / 0.34f)); w = w * w * (3f - 2f * w); return h + w * (Depth + 1.5f);
        }

        public void Stroke() { Burst = 1f; }

        /// <param name="turn">−1..1 (sağ artı)</param>
        /// <param name="climb">−1..1 (yukarı artı)</param>
        /// <param name="going">Çocuk yön veriyor mu (bırakınca süzülür ve doğrulur).</param>
        public void Step(float dt, float turn, float climb, bool going, List<DiveEvent> ev)
        {
            Burst = Math.Max(0f, Burst - dt / 1.1f); var power = going ? Math.Min(1f, (float)Math.Sqrt(turn * turn + climb * climb)) : 0f; var want = (going ? Slow + (Fast - Slow) * power : 0.5f) + 4.2f * Burst;
            Speed += (want - Speed) * (1f - (float)Math.Exp(-dt * (going || Burst > 0f ? 3.2f : 1.3f))); Yaw += turn * (going ? 98f : 0f) * dt; Pitch += ((going ? climb * 56f : 0f) - Pitch) * (1f - (float)Math.Exp(-dt * 3.4f));
            double yr = Yaw * Math.PI / 180, pr = Pitch * Math.PI / 180; var c = (float)Math.Cos(pr); float nx = X + (float)Math.Sin(yr) * c * Speed * dt, nz = Z + (float)Math.Cos(yr) * c * Speed * dt; Y += (float)Math.Sin(pr) * Speed * dt;
            var top = Depth - 0.95f; if (Bed(nx, nz) + 1.0f > top) { var l = (float)Math.Sqrt(nx * nx + nz * nz); if (l > 0.01f) { var inX = -nx / l; var inZ = -nz / l; nx = X + inX * dt * 1.4f; nz = Z + inZ * dt * 1.4f; Yaw += TurnTo(inX, inZ) * Math.Min(1f, dt * 2.2f); } }      // kıyı duvarı: yumuşakça içeri döner
            X = nx; Z = nz; var floor = Bed(X, Z) + 0.85f; if (Y < floor) { Y = Math.Max(Y + (floor - Y) * Math.Min(1f, dt * 9f), floor - 0.55f); if (Pitch < 0f) Pitch *= 1f - Math.Min(1f, dt * 5f); } var hit = Y >= top; if (hit) Y = top; if (hit && !_top) ev.Add(DiveEvent.TopReached); _top = hit;
            Quiet += dt; for (var i = 0; i < Finds.Count; i++) { var f = Finds[i]; if (f.Got || Dist(f.X, f.Y + 0.4f, f.Z) > Reach) continue; f.Got = true; Got++; Last = i; Quiet = 0f; ev.Add(DiveEvent.Found); if (Got == Finds.Count) ev.Add(DiveEvent.All); }
            if (Got == Finds.Count && !Opened && Dist(0f, Bed(0f, 0f) + 1f, 0f) < 3.6f) { Opened = true; ev.Add(DiveEvent.Opened); }
        }

        private float Dist(float x, float y, float z) => (float)Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y) + (z - Z) * (z - Z));
        private float TurnTo(float dx, float dz) { var a = (float)(Math.Atan2(dx, dz) * 180 / Math.PI) - Yaw; while (a > 180f) a -= 360f; while (a < -180f) a += 360f; return a; }

        /// <summary>Sıradaki hedef: bulunmamış en yakın nesne, hepsi bulunduysa istiridye; bitince null.</summary>
        public (float X, float Y, float Z)? Target()
        {
            if (Opened) return null; var i = TargetIndex(); return i < 0 ? (0f, Bed(0f, 0f) + 1f, 0f) : (Finds[i].X, Finds[i].Y + 0.4f, Finds[i].Z);
        }

        /// <summary>Sıradaki hedefin sırası; hepsi bulunduysa −1 (istiridye).</summary>
        public int TargetIndex()
        {
            var b = -1; var bd = 1e9f; for (var i = 0; i < Finds.Count; i++) if (!Finds[i].Got) { var d = Dist(Finds[i].X, Finds[i].Y, Finds[i].Z); if (d < bd) { bd = d; b = i; } } return b;
        }

        /// <summary>Otomatik oyuncu (denetim).</summary>
        public (float Turn, float Climb) Bot()
        {
            var t = Target(); if (t == null) return (0f, 0.6f); float dx = t.Value.X - X, dz = t.Value.Z - Z, dy = t.Value.Y - Y, flat = (float)Math.Sqrt(dx * dx + dz * dz); var a = TurnTo(dx, dz); var p = (float)(Math.Atan2(dy, Math.Max(0.4f, flat)) * 180 / Math.PI);
            return (Math.Max(-1f, Math.Min(1f, a / 30f)), Math.Max(-1f, Math.Min(1f, p / 56f)));
        }
    }
}
