using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public enum ClimbZone { Cave, Cliff, Cloud }
    public enum LedgeKind { Rock, Gust, Bridge, Cloud, Top }

    /// <summary>Basamak: ayak basılan yerin ortası. <see cref="Far"/>: bu basamağa uzun atlayış gerekir (basılı tut, bırak).</summary>
    public sealed class Ledge { public float X, Y, Z; public bool Far, Seed; public LedgeKind Kind; public ClimbZone Zone; }

    public enum ClimbEvent { Crouch, Full, Hop, Leap, Land, Seed, Slip, Back, Gust, Bridge, Zone, Top }
    public enum ClimbState { Stand, Charge, Air, Fall, Walk, Done }

    /// <summary>
    /// Bulut Basamakları'nın yolu (Dağ, 23 Aralık 2026): mağara dibinden zirvedeki bulutlara. Tohumla kurulur, her zaman çıkılabilir: iki uzun atlayış
    /// art arda gelmez, ilk üç basamak yakındır, yakın basamak kısa, uzak basamak uzun atlayış mesafesindedir.
    /// </summary>
    public static class ClimbCourse
    {
        public const float NearX = 1.9f, FarX = 3.7f;

        public static List<Ledge> Build(AgeBand band, int seed)
        {
            var r = new Random(seed); int n = band == AgeBand.K ? 15 : band == AgeBand.A ? 19 : band == AgeBand.B ? 23 : 26; var odds = band == AgeBand.K ? 0.22 : band == AgeBand.A ? 0.32 : band == AgeBand.B ? 0.40 : 0.46;
            int cave = n * 3 / 10, bridge = cave + Math.Max(3, (n - cave) * 3 / 10), cloud = n - Math.Max(4, n / 4); var l = new List<Ledge>(); float x = 0f, y = 0f; var side = r.Next(2) == 0 ? 1 : -1; var run = 0; var lastFar = true; var turned = false;
            for (var i = 0; i < n; i++)
            {
                var zone = i < cave ? ClimbZone.Cave : i < cloud ? ClimbZone.Cliff : ClimbZone.Cloud; var kind = zone == ClimbZone.Cloud ? LedgeKind.Cloud : LedgeKind.Rock;
                if (i == cave - 1) kind = LedgeKind.Gust; else if (i == bridge) kind = LedgeKind.Bridge; else if (i == n - 1) kind = LedgeKind.Top;
                var far = false;
                if (i > 0)
                {
                    var prev = l[i - 1]; far = i > 2 && !lastFar && prev.Kind == LedgeKind.Rock | prev.Kind == LedgeKind.Cloud && kind != LedgeKind.Bridge && kind != LedgeKind.Top && r.NextDouble() < odds;
                    if (i == 3) far = true;                                                       // uzun atlayış burada öğrenilir
                    if (i == 4) far = false;
                    if (prev.Kind == LedgeKind.Gust) { y += 7.5f; x += side * 2.2f; }             // rüzgâr yukarı taşır
                    else if (prev.Kind == LedgeKind.Bridge) { x += side * BridgeLength; y += 0.5f; far = false; }
                    else { x += side * (far ? FarX : NearX) * (0.92f + 0.16f * (float)r.NextDouble()); y += far ? 0.7f + 0.5f * (float)r.NextDouble() : 0.75f + 0.45f * (float)r.NextDouble(); }
                    if (turned) { y += TurnRise; turned = false; }                                // yol geri dönerken üstteki basamak alttakinin önünü kapatmasın
                    if (++run >= 3 + r.Next(3) && kind != LedgeKind.Bridge && prev.Kind == LedgeKind.Rock | prev.Kind == LedgeKind.Cloud) { side = -side; run = 0; turned = true; }
                    if (Math.Abs(x) > 8.5f) { var back = x > 0f ? -1 : 1; if (back != side) { side = back; turned = true; } }
                }
                lastFar = far || i == 0; l.Add(new Ledge { X = x, Y = y, Z = 0.25f * (float)Math.Sin(i * 1.7), Far = far, Seed = i > 0 && i < n - 1 && (far || r.NextDouble() < 0.55), Kind = kind, Zone = zone });
            }
            return l;
        }

        public const float BridgeLength = 6.5f;
        /// <summary>Dönüş basamağının ek yüksekliği: iki basamak üstteki taş ile Okti'nin başı arasında açıklık kalır.</summary>
        public const float TurnRise = 0.95f;
    }

    /// <summary>Tırmanış: dokun = kısa atlayış, basılı tutup bırak = uzun atlayış. Yetmeyen atlayışı bulut tutar ve aynı basamağa geri koyar; kaybetme yok.</summary>
    public sealed class ClimbRun
    {
        /// <summary>Uzun atlayışın dolma süresi (sn) ve yeten doluluk payı.</summary>
        public const float FullTime = 0.55f, Enough = 0.72f;

        public readonly List<Ledge> Path; public ClimbState State { get; private set; } = ClimbState.Stand;
        public int At { get; private set; }
        public float Charge { get; private set; }
        /// <summary>Süren hareketin payı (0..1).</summary>
        public float T { get; private set; }
        public bool Leaping { get; private set; }
        public int Seeds { get; private set; }
        /// <summary>Bu basamakta üst üste kaç kez buluta düştü (ipucu için; kaydedilmez).</summary>
        public int Slips { get; private set; }
        /// <summary>Uzun atlama için gereken basış: aynı basamakta iki kez kayınca kısalır (takılıp kalan olmasın).</summary>
        public float Need => Slips >= 2 ? Enough * 0.6f : Enough;
        public Ledge Here => Path[At];
        public Ledge Next => At + 1 < Path.Count ? Path[At + 1] : null;
        public bool Done => State == ClimbState.Done;
        private float _time; private bool _full;

        public ClimbRun(List<Ledge> path) { Path = path; }

        public void Press(List<ClimbEvent> ev) { if (State != ClimbState.Stand || Next == null) return; State = ClimbState.Charge; Charge = 0f; _full = false; ev.Add(ClimbEvent.Crouch); }

        public void Release(List<ClimbEvent> ev)
        {
            if (State != ClimbState.Charge) return; Leaping = Charge >= Need; T = 0f; var ok = Leaping || !Next.Far;
            State = ok ? ClimbState.Air : ClimbState.Fall; _time = ok ? Leaping ? 0.85f : 0.55f : 1.9f; ev.Add(Leaping ? ClimbEvent.Leap : ClimbEvent.Hop); Charge = 0f;
        }

        public void Step(float dt, List<ClimbEvent> ev)
        {
            switch (State)
            {
                case ClimbState.Charge: Charge = Math.Min(1f, Charge + dt / FullTime); if (Charge >= Need && !_full) { _full = true; ev.Add(ClimbEvent.Full); } break;
                case ClimbState.Fall:
                    var was = T; T = Math.Min(1f, T + dt / _time); if (was < 0.42f && T >= 0.42f) ev.Add(ClimbEvent.Slip); if (T >= 1f) { Slips++; State = ClimbState.Stand; ev.Add(ClimbEvent.Back); } break;
                case ClimbState.Air:
                    T = Math.Min(1f, T + dt / _time); if (T >= 1f) Arrive(ev); break;
                case ClimbState.Walk:
                    T = Math.Min(1f, T + dt / _time); if (T >= 1f) Arrive(ev); break;
            }
        }

        private void Arrive(List<ClimbEvent> ev)
        {
            var zone = Here.Zone; At++; Slips = 0; State = ClimbState.Stand; ev.Add(ClimbEvent.Land); if (Here.Seed) { Here.Seed = false; Seeds++; ev.Add(ClimbEvent.Seed); }
            if (Here.Zone != zone) ev.Add(ClimbEvent.Zone);
            if (Here.Kind == LedgeKind.Gust) { State = ClimbState.Walk; T = 0f; _time = 2.6f; ev.Add(ClimbEvent.Gust); }
            else if (Here.Kind == LedgeKind.Bridge) { State = ClimbState.Walk; T = 0f; _time = 2.4f; ev.Add(ClimbEvent.Bridge); }
            else if (Here.Kind == LedgeKind.Top || Next == null) { State = ClimbState.Done; ev.Add(ClimbEvent.Top); }
        }

        /// <summary>Ayağın yeri. Rüzgârda döne döne yükselir, köprüde halatın sarkışını izler, yetmeyen atlayışta aşağı süzülüp bulutla döner.</summary>
        public void Where(out float x, out float y, out float z)
        {
            var a = Here; x = a.X; y = a.Y; z = a.Z; if (State == ClimbState.Stand || State == ClimbState.Charge || State == ClimbState.Done) return; var b = Next; var t = T;
            if (State == ClimbState.Air) { x = a.X + (b.X - a.X) * t; z = a.Z + (b.Z - a.Z) * t; y = a.Y + (b.Y - a.Y) * t + (Leaping ? 1.7f : 0.95f) * 4f * t * (1f - t); return; }
            if (State == ClimbState.Fall)
            {
                const float peak = 0.42f; if (t < peak) { var k = t / peak; x = a.X + (b.X - a.X) * 0.5f * k; y = a.Y + 0.8f * 4f * k * (1f - k * 0.75f) * 0.6f - 1.5f * k * k; z = a.Z; return; }
                var c = (t - peak) / (1f - peak); c = c * c * (3f - 2f * c); float x0 = a.X + (b.X - a.X) * 0.5f, y0 = a.Y - 1.02f; x = x0 + (a.X - x0) * c; y = y0 + (a.Y - y0) * c + 0.9f * (float)Math.Sin(c * Math.PI); return;
            }
            var s = t * t * (3f - 2f * t); x = a.X + (b.X - a.X) * s; z = a.Z + (b.Z - a.Z) * s;
            if (Here.Kind == LedgeKind.Gust) { y = a.Y + (b.Y - a.Y) * s + 0.9f * (float)Math.Sin(s * Math.PI); x += (float)Math.Sin(t * 9f) * 0.5f * (1f - t); }
            else { x = a.X + (b.X - a.X) * t; y = a.Y + (b.Y - a.Y) * t - 0.055f * ClimbCourse.BridgeLength * 4f * t * (1f - t); }
        }

        /// <summary>Çekim ve denetim oyuncusu.</summary>
        public void Bot(float dt, List<ClimbEvent> ev) { if (State == ClimbState.Stand && (_bot += dt) > 0.35f) { _bot = 0f; Press(ev); } else if (State == ClimbState.Charge && (!Next.Far || Charge >= 0.95f)) Release(ev); }
        private float _bot;
    }
}
