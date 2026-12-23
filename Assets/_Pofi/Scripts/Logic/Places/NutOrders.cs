using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Places
{
    public enum NutKind { Coconut, Banana, Date, Golden, Leaf }
    public enum NutState { Shaking, Falling, Caught, Bounced, Missed }
    public enum NutEventKind { Shake, Drop, Caught, Bounced, Missed, OrderDone, Shower, Finished }
    /// <summary><see cref="As"/>: yakalanan meyvenin siparişte yerine geçtiği tür (altın ceviz eksik olanın yerine sayılır).</summary>
    public struct NutEvent { public NutEventKind Kind; public Falling Item; public NutKind As; }
    public sealed class Falling { public int Palm; public NutKind Kind; public NutState State; public float T, X; }

    /// <summary>
    /// Ceviz Yakala (23 Aralık 2026): Kıskaç'ın siparişindeki meyveler yakalanır, ötekiler bırakılır. Meyve düşmeden önce ağacı hışırdar: çocuk bakar,
    /// neyin düşeceğini görür, seçer ve altına geçer (seçici dikkat, sıralama, sayma). Yanlış meyve sepetten seker, kaçan kuma düşer: ceza, süre ve puan yok.
    /// Üç siparişten sonra kısa bir ceviz yağmuru: hepsi yakalanabilir.
    /// </summary>
    public sealed class NutOrders
    {
        public const float ShowerSeconds = 9f;
        public readonly int Palms; public readonly float Shake, Fall, Gap, Reach; public readonly List<Dictionary<NutKind, int>> Orders = new List<Dictionary<NutKind, int>>();
        public readonly List<Falling> Live = new List<Falling>(); public int Order { get; private set; } public int Coconuts { get; private set; } public int Caught { get; private set; } public bool Shower { get; private set; } public bool Done { get; private set; }
        public Dictionary<NutKind, int> Left { get; private set; }
        private readonly Random _r; private float _next = 1.2f, _shower, _pause; private int _dull, _last = -1, _made; private bool _gold;

        public NutOrders(AgeBand band, int seed)
        {
            _r = new Random(seed); var young = band.Young(); Palms = young ? 3 : 4; Shake = young ? 1.25f : band == AgeBand.B ? 0.95f : 0.75f; Fall = young ? 1.75f : band == AgeBand.B ? 1.35f : 1.1f; Gap = young ? 1.55f : band == AgeBand.B ? 1.1f : 0.85f; Reach = young ? 0.95f : band == AgeBand.B ? 0.8f : 0.68f; var n = young ? 2 : 3;
            Orders.Add(new Dictionary<NutKind, int> { [NutKind.Coconut] = n }); Orders.Add(new Dictionary<NutKind, int> { [NutKind.Coconut] = n - 1, [NutKind.Banana] = 2 }); Orders.Add(new Dictionary<NutKind, int> { [NutKind.Coconut] = young ? 1 : 2, [NutKind.Banana] = young ? 1 : 2, [NutKind.Date] = 2 }); Left = new Dictionary<NutKind, int>(Orders[0]);
        }

        /// <summary>Ağacın verdiği meyve: her ağaç kendi meyvesini düşürür, çocuk ağacı tanır.</summary>
        public static NutKind Tree(int palm) => palm == 1 ? NutKind.Banana : palm == 2 ? NutKind.Date : NutKind.Coconut;
        public float PalmX(int i) => (i - (Palms - 1) * 0.5f) * 2.1f;
        public bool Wanted(NutKind k) => Shower ? k != NutKind.Leaf : k == NutKind.Golden || Left.TryGetValue(k, out var n) && n > 0;

        public void Step(float dt, float basket, List<NutEvent> ev)
        {
            if (Done) return; if (_pause > 0f) _pause -= dt; if (Shower) { _shower += dt; if (_shower >= ShowerSeconds && Live.Count == 0) { Done = true; ev.Add(new NutEvent { Kind = NutEventKind.Finished }); return; } }
            _next -= dt; if (_next <= 0f && _pause <= 0f && !(Shower && _shower > ShowerSeconds - Shake * 0.5f - Fall)) { Spawn(ev); _next = Shower ? Gap * 0.42f : Gap * (0.85f + 0.3f * (float)_r.NextDouble()); }
            for (var i = Live.Count - 1; i >= 0; i--)
            {
                var f = Live[i]; f.T += dt; if (f.State == NutState.Shaking) { if (f.T >= (Shower ? Shake * 0.5f : Shake)) { f.State = NutState.Falling; f.T = 0f; ev.Add(new NutEvent { Kind = NutEventKind.Drop, Item = f }); } continue; }
                if (f.T < FallTime(f)) continue; Live.RemoveAt(i); if (Math.Abs(f.X - basket) > Reach) { f.State = NutState.Missed; ev.Add(new NutEvent { Kind = NutEventKind.Missed, Item = f }); continue; }
                if (!Wanted(f.Kind)) { f.State = NutState.Bounced; ev.Add(new NutEvent { Kind = NutEventKind.Bounced, Item = f }); continue; }
                f.State = NutState.Caught; Caught++; if (f.Kind == NutKind.Coconut || f.Kind == NutKind.Golden) Coconuts++; var k = !Shower && f.Kind == NutKind.Golden ? Left.OrderByDescending(p => p.Value).First().Key : f.Kind; ev.Add(new NutEvent { Kind = NutEventKind.Caught, Item = f, As = k }); if (Shower) continue;
                Left[k]--; if (Left.Values.Any(v => v > 0)) continue;
                ev.Add(new NutEvent { Kind = NutEventKind.OrderDone }); _gold = false; Order++; if (Order < Orders.Count) { Left = new Dictionary<NutKind, int>(Orders[Order]); _pause = 1.6f; } else { Shower = true; _pause = 1.8f; _shower = -1.8f; ev.Add(new NutEvent { Kind = NutEventKind.Shower }); }
            }
        }
        public float FallTime(Falling f) => Fall * (f.Kind == NutKind.Leaf ? 1.7f : 1f);

        private void Spawn(List<NutEvent> ev)
        {
            // iki istenmeyenden sonra mutlaka siparişten bir meyve; altın ceviz sipariş başına en çok bir kez, eksik olan herhangi birinin yerine geçer
            int palm; NutKind kind; _made++; var need = Enumerable.Range(0, Palms).Where(p => Wanted(Tree(p))).ToList(); if (Shower) { palm = _r.Next(Palms); kind = _made % 5 == 0 ? NutKind.Golden : Tree(palm); }
            else if (need.Count > 0 && (_dull >= 2 || _r.NextDouble() < 0.6)) { palm = need[_r.Next(need.Count)]; if (palm == _last && need.Count > 1) palm = need[(need.IndexOf(palm) + 1) % need.Count]; kind = Tree(palm); _dull = 0; }
            else if (!_gold && Order > 0 && _r.NextDouble() < 0.25) { palm = _r.NextDouble() < 0.5 ? 0 : Palms - 1; if (Tree(palm) != NutKind.Coconut) palm = 0; kind = NutKind.Golden; _gold = true; _dull = 0; }
            else { palm = _r.Next(Palms); kind = Wanted(Tree(palm)) || _r.NextDouble() < 0.35 ? NutKind.Leaf : Tree(palm); _dull++; }
            _last = palm; var f = new Falling { Palm = palm, Kind = kind, X = PalmX(palm) + ((float)_r.NextDouble() - 0.5f) * 0.9f }; Live.Add(f); ev.Add(new NutEvent { Kind = NutEventKind.Shake, Item = f });
        }

        /// <summary>Denetim ve çekim için: sıradaki istenen meyvenin altına gider, istenmeyenden kaçar.</summary>
        public float Bot(float basket)
        {
            var f = Live.Where(x => Wanted(x.Kind)).OrderBy(x => (x.State == NutState.Falling ? 0f : Shake) - x.T + (x.State == NutState.Falling ? FallTime(x) : FallTime(x))).FirstOrDefault(); return f != null ? f.X : basket;
        }
    }
}
