using System;
using System.Collections.Generic;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public enum SongState { Wait, Listen, Turn, Joy, Done }
    public enum SongEvent { Note, YourTurn, Right, Again, Verse, All }

    /// <summary>
    /// Balina Şarkısı (iskele, 23 Aralık 2026): balina renkli ses baloncuklarıyla kısa bir ezgi söyler, çocuk aynı baloncuklara dokunarak yanıt verir. Her dörtlükte ezgi uzar,
    /// denizdeki dostlar çoğalır. Yanlış dokunuşta balina ezgiyi yavaşça yeniden söyler: ceza, puan ve süre yok. Ses kapalıyken de oynanır (renk + biçim + yer).
    /// </summary>
    public sealed class WhaleSong
    {
        public readonly int Pads; public readonly List<int[]> Verses = new List<int[]>(); public SongState State { get; private set; } = SongState.Wait;
        public int Verse { get; private set; }
        public int Index { get; private set; }
        /// <summary>Şu an yanan baloncuk (-1 yok).</summary>
        public int Lit { get; private set; } = -1;
        public int Repeats { get; private set; }
        private float _t = 1.2f;

        public WhaleSong(AgeBand band, int seed)
        {
            var r = new Random(seed); Pads = band == AgeBand.K ? 3 : band == AgeBand.C ? 5 : 4; var len = band == AgeBand.K ? new[] { 2, 2, 3 } : band == AgeBand.A ? new[] { 2, 3, 4 } : band == AgeBand.B ? new[] { 3, 4, 5 } : new[] { 3, 5, 6 };
            // her dörtlük öncekinin üstüne eklenir: ezgi tanıdık gelir, hiçbir ses üç kez art arda gelmez
            var song = new List<int>(); foreach (var n in len) { if (song.Count >= n) song.Clear(); while (song.Count < n) { var p = r.Next(Pads); var c = song.Count; if (c > 0 && song[c - 1] == p && (c < 2 || song[c - 2] == p || r.Next(3) > 0)) continue; song.Add(p); } Verses.Add(song.ToArray()); }
        }

        public int[] Now => Verses[Math.Min(Verse, Verses.Count - 1)];
        /// <summary>Bir sesin süresi: yeniden söylerken yavaşlar.</summary>
        public float Beat => 0.62f + 0.16f * Math.Min(2, Repeats);

        public void Step(float dt, List<SongEvent> ev)
        {
            if (State == SongState.Turn || State == SongState.Done) { if (_t > 0f && (_t -= dt) <= 0f) Lit = -1; return; }
            if ((_t -= dt) > 0f) { if (State == SongState.Listen && Lit >= 0 && _t < Beat * 0.28f) Lit = -1; return; }
            switch (State)
            {
                case SongState.Wait: State = SongState.Listen; Index = 0; Sing(ev); break;
                case SongState.Listen: Index++; if (Index < Now.Length) Sing(ev); else { Lit = -1; Index = 0; State = SongState.Turn; ev.Add(SongEvent.YourTurn); } break;
                case SongState.Joy: Verse++; if (Verse >= Verses.Count) { State = SongState.Done; ev.Add(SongEvent.All); } else { Repeats = 0; State = SongState.Wait; _t = 0.5f; } break;
            }
        }

        private void Sing(List<SongEvent> ev) { Lit = Now[Index]; _t = Beat; ev.Add(SongEvent.Note); }

        /// <summary>Yeniden dinle: sınırsız, yanlış sayılmaz.</summary>
        public bool Replay() { if (State != SongState.Turn) return false; Index = 0; Lit = -1; State = SongState.Wait; _t = 0.35f; return true; }

        public void Tap(int pad, List<SongEvent> ev)
        {
            if (State != SongState.Turn || pad < 0 || pad >= Pads) return; Lit = pad; _t = 0.35f;
            if (pad != Now[Index]) { Repeats++; Index = 0; State = SongState.Wait; _t = 1.1f; ev.Add(SongEvent.Again); return; }
            ev.Add(SongEvent.Right); if (++Index >= Now.Length) { State = SongState.Joy; _t = 3.2f; ev.Add(SongEvent.Verse); }
        }

        private float _bot; public void Bot(float dt, List<SongEvent> ev) { if (State != SongState.Turn) { _bot = 0f; return; } if ((_bot += dt) > 0.6f) { _bot = 0f; Tap(Now[Index], ev); } }
    }
}
