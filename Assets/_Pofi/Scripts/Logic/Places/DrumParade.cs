using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;
using Pofi.Logic.Island;

namespace Pofi.Logic.Places
{
    public enum DrumEvent { Beat, Hit, Float, PartDone, YourRhythm, Own, Echo, Done }
    public enum DrumPart { First, Second, Own, Echo, Done }
    public enum DrumNoteState { Coming, Hit, Floated }

    public sealed class DrumNote { public float Beat; public int Lane, Tone; public DrumNoteState State; }

    /// <summary>
    /// Ada Orkestrası (festival alanı, 23 Aralık 2026): fenerler ipten davullara iner, çocuk tam halkaya değince vurur. Beceri: ritim duygusu, el–göz
    /// eşgüdümü ve üçüncü bölümde kendi ritmini uydurma; ada halkı o ritmi sahnede tekrar çalar. Kaybetme yok: kaçan fener gökyüzüne süzülür.
    /// Tempo çocuğa uyar: peş peşe kaçınca biraz yavaşlar, tutturdukça ilk hızına döner. Puan, yüzde ve süre tutulmaz.
    /// </summary>
    public sealed class DrumParade
    {
        public readonly int Lanes; public readonly float BaseBpm, Window; public readonly List<DrumNote> Notes = new List<DrumNote>(); public readonly List<DrumNote> Mine = new List<DrumNote>();
        public DrumPart Part { get; private set; } = DrumPart.First; public float Beat { get; private set; } = -4f; public float Bpm { get; private set; } public int LastLane { get; private set; } = -1; public int LastTone { get; private set; } public int Lit { get; private set; }
        /// <summary>Kendi ritminin uzunluğu (vuruş) ve bölümün son vuruşu.</summary>
        public const int OwnBeats = 8, MaxOwn = OwnBeats * 2 * 3; public int End { get; private set; }
        private int _missRow; private float _calm = 1f;
        private static readonly int[] Tune = { 0, 2, 3, 2, 4, 3, 2, 0, 1, 2, 4, 5, 4, 2, 1, 0 };

        public DrumParade(AgeBand band, int seed)
        {
            Lanes = band == AgeBand.K ? 2 : band == AgeBand.C ? 4 : 3; BaseBpm = Bpm = band == AgeBand.K ? 72f : band == AgeBand.A ? 80f : band == AgeBand.B ? 90f : 100f; Window = band == AgeBand.K ? 0.34f : band == AgeBand.A ? 0.27f : band == AgeBand.B ? 0.21f : 0.18f; Write(seed, 1, 12, band); _seed = seed; _band = band;
        }
        private readonly int _seed; private readonly AgeBand _band;

        // Bir bölümün notaları: tam vuruşlar, büyüklerde yarım vuruşlu kalıplar; aynı elde üçten çok üst üste gelmez
        private void Write(int seed, int part, int beats, AgeBand band)
        {
            Notes.Clear(); var r = new Random(seed * 31 + part); var lane = r.Next(Lanes); var same = 0; End = beats; var half = part == 2 && band != AgeBand.K; var every = band == AgeBand.K && part == 1 ? 2f : 1f;
            for (var b = 0f; b < beats - 0.01f; b += every)
            {
                var bar = (int)b % 4; if (part == 1 && every < 1.5f && bar == 3) continue;                       // ilk bölümde her ölçünün sonunda nefes
                var next = same >= 2 || r.NextDouble() < 0.55 ? (lane + 1 + r.Next(Lanes - 1)) % Lanes : lane; same = next == lane ? same + 1 : 0; lane = next;
                Notes.Add(new DrumNote { Beat = b, Lane = lane, Tone = Tune[((int)b + part * 5) % Tune.Length] });
                if (half && (bar == 1 || (band == AgeBand.C && bar == 2)) && r.NextDouble() < (band == AgeBand.C ? 0.85 : 0.6)) Notes.Add(new DrumNote { Beat = b + 0.5f, Lane = band == AgeBand.A ? lane : (lane + 1) % Lanes, Tone = Tune[((int)b + part * 5 + 1) % Tune.Length] });
            }
            Beat = -4f;
        }

        /// <summary>Tekrarlanan kendi vuruşları: her <see cref="DrumEvent.Own"/> için sırayla bir nota (iki davula aynı anda vurulmuş olabilir).</summary>
        public readonly Queue<DrumNote> Echoes = new Queue<DrumNote>();

        public float Seconds(float beats) => beats * 60f / Bpm;

        public void Step(float dt, List<DrumEvent> ev)
        {
            if (Part == DrumPart.Done || dt <= 0f) return; var was = Beat; _calm = Math.Min(1f, _calm + dt * 0.02f); Bpm = BaseBpm * _calm; Beat += dt * Bpm / 60f; if ((int)Math.Floor(Beat) != (int)Math.Floor(was)) ev.Add(DrumEvent.Beat);
            if (Part == DrumPart.First || Part == DrumPart.Second)
            {
                foreach (var n in Notes) if (n.State == DrumNoteState.Coming && Seconds(Beat - n.Beat) > Window) { n.State = DrumNoteState.Floated; LastLane = n.Lane; ev.Add(DrumEvent.Float); if (++_missRow >= 3) { _missRow = 0; _calm = Math.Max(0.72f, _calm - 0.12f); } }
                if (Beat < End + 1f) return; ev.Add(DrumEvent.PartDone);
                if (Part == DrumPart.First) { Part = DrumPart.Second; Write(_seed, 2, 16, _band); } else { Part = DrumPart.Own; Notes.Clear(); Beat = -2f; End = OwnBeats; ev.Add(DrumEvent.YourRhythm); }
            }
            else if (Part == DrumPart.Own)
            {
                if (Beat < OwnBeats) return; if (Mine.Count == 0) { Beat = 0f; return; }                         // hiç vurmadıysa süre dolmaz, sahne onu bekler
                Part = DrumPart.Echo; Beat = -1f; ev.Add(DrumEvent.Echo); foreach (var n in Mine) n.State = DrumNoteState.Coming; _loop = 0;
            }
            else
            {
                foreach (var n in Mine) if (n.State == DrumNoteState.Coming && Beat >= n.Beat) { n.State = DrumNoteState.Hit; LastLane = n.Lane; LastTone = n.Tone; Echoes.Enqueue(n); ev.Add(DrumEvent.Own); }
                if (Beat < OwnBeats) return; if (++_loop < 2) { Beat -= OwnBeats; foreach (var n in Mine) n.State = DrumNoteState.Coming; } else { Part = DrumPart.Done; ev.Add(DrumEvent.Done); }
            }
        }
        private int _loop;

        /// <summary>Davula vuruş. Doğru anda gelen fener varsa yanar; yoksa davul yine ses verir (boşa vuruş kaybettirmez). Kendi ritminde her vuruş yarım vuruşa oturtulur.</summary>
        public bool Tap(int lane, List<DrumEvent> ev)
        {
            LastLane = lane; if (Part == DrumPart.Own)
            {
                if (Beat < 0f) Beat = 0f; var q = (float)Math.Round(Beat * 2f) / 2f; if (q >= OwnBeats) q = OwnBeats - 0.5f; foreach (var m in Mine) if (m.Lane == lane && Math.Abs(m.Beat - q) < 0.01f) return true;
                if (Mine.Count < MaxOwn) Mine.Add(new DrumNote { Beat = q, Lane = lane, Tone = Tune[(Mine.Count + lane * 2) % Tune.Length], State = DrumNoteState.Hit }); LastTone = Mine[Mine.Count - 1].Tone; return true;
            }
            if (Part != DrumPart.First && Part != DrumPart.Second) return false; DrumNote best = null; var near = Window; foreach (var n in Notes) { if (n.State != DrumNoteState.Coming || n.Lane != lane) continue; var d = Math.Abs(Seconds(Beat - n.Beat)); if (d <= near) { near = d; best = n; } }
            if (best == null) return false; best.State = DrumNoteState.Hit; LastTone = best.Tone; Lit++; _missRow = 0; _calm = Math.Min(1f, _calm + 0.02f); ev.Add(DrumEvent.Hit); return true;
        }

        /// <summary>Sıradaki fener (yardım eli için).</summary>
        public DrumNote Next() { DrumNote best = null; foreach (var n in Notes) if (n.State == DrumNoteState.Coming && (best == null || n.Beat < best.Beat)) best = n; return best; }

        /// <summary>Kendiliğinden çalan oyuncu (denetim ve görsel deneme).</summary>
        public int Bot(List<DrumEvent> ev)
        {
            if (Part == DrumPart.Own) { if (Beat >= 0f && (int)(Beat * 2f) != _botHalf) { _botHalf = (int)(Beat * 2f); if (_botHalf % 4 != 3) { var l = _botHalf % Lanes; Tap(l, ev); return l; } } return -1; }
            var n = Next(); if (n != null && Beat >= n.Beat) { Tap(n.Lane, ev); return n.Lane; } return -1;
        }
        private int _botHalf = -1;
    }
}
