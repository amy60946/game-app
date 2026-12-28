using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public sealed class SailStop { public float X, Z, R; public int Who; public bool Done; }
    public sealed class SailRock { public float X, Z, R; }
    /// <summary>Denizde görünen rüzgâr yolu: içine giren tekneyi ok yönünde hızlandırır.</summary>
    public sealed class SailWind { public float X, Z, Yaw, Length = 13f, Width = 5f; }
    public enum SailEvent { Wind, Delivered, Dolphins, Whale, Bump, Home }

    /// <summary>
    /// Rüzgâr Postası (sahil, 23 Aralık 2026): Okti yelkenliyle üç adacığa mektup götürür, limana döner. Tekne parmağın gösterdiği yere döner; rüzgâr yolları hızlandırır.
    /// Sıra serbest, süre ve ceza yok. Adacıkların yeri ve bekleyenler her gün değişir.
    /// </summary>
    public sealed class SailRun
    {
        public readonly List<SailStop> Stops = new List<SailStop>(); public readonly List<SailRock> Rocks = new List<SailRock>(); public readonly List<SailWind> Winds = new List<SailWind>();
        public readonly float Speed; public float X { get; private set; }
        public float Z { get; private set; } = 5f;
        /// <summary>Burun yönü (derece; 0 = +Z).</summary>
        public float Yaw { get; private set; }
        public float V { get; private set; }
        public float Turn { get; private set; }
        public float Wind { get; private set; }
        public int Delivered { get; private set; }
        public int LastStop { get; private set; } = -1;
        public bool Done { get; private set; }
        public const float Half = 46f, HomeR = 7f, Reach = 4.6f;
        private bool _dolphins, _whale, _windy; private float _bump, _far;

        public SailRun(AgeBand band, int seed)
        {
            var r = new Random(seed); Speed = band == AgeBand.K ? 5.2f : band == AgeBand.A ? 6f : band == AgeBand.B ? 6.8f : 7.4f; var who = new List<int> { 0, 1, 2, 3, 4 };
            for (var i = 0; i < 3; i++)
            {
                var a = (-52f + 52f * i + ((float)r.NextDouble() - 0.5f) * 20f) * Math.PI / 180.0; var d = 30f + 10f * (float)r.NextDouble() + (i == 1 ? 8f : 0f); var w = r.Next(who.Count); Stops.Add(new SailStop { X = (float)Math.Sin(a) * d, Z = (float)Math.Cos(a) * d + 4f, R = 4.2f + 1.2f * (float)r.NextDouble(), Who = who[w] }); who.RemoveAt(w);
            }
            var rocks = band == AgeBand.K ? 4 : band == AgeBand.A ? 7 : 11;
            for (var tries = 0; tries < 400 && Rocks.Count < rocks; tries++)
            {
                float x = ((float)r.NextDouble() * 2f - 1f) * 36f, z = 12f + (float)r.NextDouble() * 38f, rad = 1.1f + 0.9f * (float)r.NextDouble(); var ok = true;
                foreach (var s in Stops) if (Dist(x, z, s.X, s.Z) < s.R + rad + Reach + 2.5f) ok = false; foreach (var q in Rocks) if (Dist(x, z, q.X, q.Z) < 8f) ok = false; if (ok) Rocks.Add(new SailRock { X = x, Z = z, R = rad });
            }
            // rüzgâr yolları: limandan ve adacıktan adacığa giden hattın ortasında
            float px = 0f, pz = 5f; foreach (var s in Stops) { Winds.Add(Lane(px, pz, s.X, s.Z)); px = s.X; pz = s.Z; } Winds.Add(Lane(px, pz, 0f, 5f));
            for (var i = Rocks.Count - 1; i >= 0; i--) foreach (var w in Winds) if (Inside(w, Rocks[i].X, Rocks[i].Z, 2.5f)) { Rocks.RemoveAt(i); break; }
        }

        private static SailWind Lane(float ax, float az, float bx, float bz) => new SailWind { X = (ax + bx) * 0.5f, Z = (az + bz) * 0.5f, Yaw = (float)(Math.Atan2(bx - ax, bz - az) * 180.0 / Math.PI) };
        private static float Dist(float a, float b, float c, float d) => (float)Math.Sqrt((a - c) * (a - c) + (b - d) * (b - d));

        public static bool Inside(SailWind w, float x, float z, float pad = 0f)
        {
            double a = w.Yaw * Math.PI / 180.0; float dx = x - w.X, dz = z - w.Z, along = (float)(dx * Math.Sin(a) + dz * Math.Cos(a)), side = (float)(dx * Math.Cos(a) - dz * Math.Sin(a)); return Math.Abs(along) < w.Length * 0.5f + pad && Math.Abs(side) < w.Width * 0.5f + pad;
        }

        public void Step(float dt, float? tx, float? tz, List<SailEvent> ev)
        {
            if (Done) return; _bump = Math.Max(0f, _bump - dt); var want = 0f; Turn *= (float)Math.Exp(-dt * 4f);
            if (tx.HasValue && tz.HasValue && Dist(tx.Value, tz.Value, X, Z) > 1.2f)
            {
                var to = (float)(Math.Atan2(tx.Value - X, tz.Value - Z) * 180.0 / Math.PI); var d = Wrap(to - Yaw); var rate = Math.Max(-95f, Math.Min(95f, d * 3.2f)); Yaw = Wrap(Yaw + rate * dt); Turn += (rate / 95f - Turn) * (1f - (float)Math.Exp(-dt * 5f)); want = Speed * (1f - 0.35f * Math.Min(1f, Math.Abs(d) / 120f));
            }
            var windy = false; foreach (var w in Winds) if (Inside(w, X, Z)) { if (Math.Abs(Wrap(w.Yaw - Yaw)) < 75f || Math.Abs(Wrap(w.Yaw + 180f - Yaw)) < 75f) windy = true; }
            if (windy && !_windy && Wind < 0.05f) ev.Add(SailEvent.Wind); _windy = windy; Wind = windy ? Math.Min(1f, Wind + dt * 1.6f) : Math.Max(0f, Wind - dt * 0.7f); want *= 1f + 0.55f * Wind; V += (want - V) * (1f - (float)Math.Exp(-dt * (want > V ? 1.7f : 1.1f)));
            double a = Yaw * Math.PI / 180.0; X += (float)Math.Sin(a) * V * dt; Z += (float)Math.Cos(a) * V * dt; _far += V * dt;
            foreach (var s in Stops) Push(s.X, s.Z, s.R + 0.9f, ev); foreach (var q in Rocks) Push(q.X, q.Z, q.R + 1.0f, ev);
            X = Math.Max(-Half, Math.Min(Half, X)); Z = Math.Max(3.2f, Math.Min(Half + 14f, Z));
            for (var i = 0; i < Stops.Count; i++) { var s = Stops[i]; if (s.Done || Dist(X, Z, s.X, s.Z) > s.R + Reach) continue; s.Done = true; Delivered++; LastStop = i; ev.Add(SailEvent.Delivered); }
            if (!_dolphins && Delivered >= 1 && _far > 34f) { _dolphins = true; ev.Add(SailEvent.Dolphins); }
            if (!_whale && Delivered >= 2) { _whale = true; ev.Add(SailEvent.Whale); }
            if (Delivered == Stops.Count && Dist(X, Z, 0f, 3f) < HomeR) { Done = true; ev.Add(SailEvent.Home); }
        }

        private void Push(float cx, float cz, float r, List<SailEvent> ev)
        {
            var d = Dist(X, Z, cx, cz); if (d >= r) return; if (d < 0.01f) { X += 0.1f; return; } X = cx + (X - cx) / d * r; Z = cz + (Z - cz) / d * r; if (V > 2f && _bump <= 0f) { _bump = 1.2f; ev.Add(SailEvent.Bump); } V *= 0.86f;
        }

        private static float Wrap(float a) { while (a > 180f) a -= 360f; while (a < -180f) a += 360f; return a; }

        /// <summary>Sıradaki uğrak (en yakın teslim edilmemiş ada; hepsi bittiyse liman).</summary>
        public (float X, float Z) Goal() { SailStop b = null; foreach (var s in Stops) if (!s.Done && (b == null || Dist(X, Z, s.X, s.Z) < Dist(X, Z, b.X, b.Z))) b = s; return b != null ? (b.X, b.Z) : (0f, 3f); }

        /// <summary>Çekim ve denetim oyuncusu: hedefe gider, önündeki kayanın yanından dolaşır.</summary>
        public (float X, float Z) Bot()
        {
            var (gx, gz) = Goal(); float dx = gx - X, dz = gz - Z, d = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz)); dx /= d; dz /= d;
            void Avoid(float cx, float cz, float r) { float ex = cx - X, ez = cz - Z, al = ex * dx + ez * dz, si = ex * dz - ez * dx; if (al < 0f || al > 11f || al > d || Math.Abs(si) > r + 2f) return; var s = si > 0f ? -1f : 1f; gx = cx + dz * s * (r + 3.4f); gz = cz - dx * s * (r + 3.4f); }
            foreach (var q in Rocks) Avoid(q.X, q.Z, q.R); foreach (var s in Stops) if (s.Done) Avoid(s.X, s.Z, s.R); return (gx, gz);
        }
    }
}
