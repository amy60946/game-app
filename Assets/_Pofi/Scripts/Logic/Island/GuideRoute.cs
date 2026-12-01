using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    /// <summary>
    /// Yol gösterme oklarının rotası (Moyo Oyun 1, kullanıcı 30 Kasım 2026: "oklar Okti'nin yürüyebileceği yol üzerinden gideceği
    /// yeri göstersin; şu an kuşbakışı çizgi üzerinden gösteriyor, o çizgide yürüme yolu olmayınca hata gibi duruyor").
    /// Rota, dokun-yürü ile aynı yol bulucudan gelir (<see cref="IslandTerrain.FindPath"/>: en kısa yürünebilir yol, patikayı
    /// yeğler; göl, kaya, yapı ve denizin çevresinden dolanır). Yol bulma pahalıdır: bir kez hesaplanır, Okti rotadan
    /// <see cref="ReplanOff"/> metreden fazla ayrılınca ya da hedef <see cref="TargetShift"/> metreden fazla kayınca yenilenir;
    /// arada oklar Okti'nin rota üzerindeki izdüşümünden ileri doğru dizilir.
    /// </summary>
    public sealed class GuideRoute
    {
        public const float ReplanOff = 2.5f, TargetShift = 1.5f;

        public readonly struct Spot
        {
            public readonly float X, Z, Dx, Dz;   // yer ve yürüme yönü (birim)
            public Spot(float x, float z, float dx, float dz) { X = x; Z = z; Dx = dx; Dz = dz; }
        }

        private readonly List<(float x, float z)> _pts = new List<(float x, float z)>();   // [0] başlangıç … son = hedef (yürünebilir)
        private float _tx = float.NaN, _tz = float.NaN;
        private int _seg;
        private float _along;

        public IReadOnlyList<(float x, float z)> Points => _pts;
        public bool Planned => _pts.Count >= 2;
        /// <summary>Yol kaç kez arandı (test / ayıklama).</summary>
        public int Plans { get; private set; }

        public void Clear() { _pts.Clear(); _tx = _tz = float.NaN; _seg = 0; _along = 0f; }

        /// <summary>Yeni yol aranmalı mı: rota yok, hedef kaydı ya da Okti rotadan uzaklaştı.</summary>
        public bool NeedsPlan(float x, float z, float tx, float tz)
        {
            if (!Planned) return true;
            if (IslandTerrain.Dist(tx, tz, _tx, _tz) > TargetShift) return true;
            return Project(x, z) > ReplanOff;
        }

        /// <summary>Okti'nin yerinden hedefe yürünebilir yol. Yol bulunamazsa düz çizgi (ok yine yön verir).</summary>
        public void Plan(IslandTerrain terrain, float x, float z, float tx, float tz)
        {
            Plans++;
            _tx = tx; _tz = tz;
            _pts.Clear();
            _pts.Add((x, z));
            var path = terrain != null ? terrain.FindPath(x, z, tx, tz) : null;
            if (path != null && path.Count > 0) _pts.AddRange(path);
            else _pts.Add((tx, tz));
            _seg = 0; _along = 0f;
        }

        /// <summary>
        /// Okti'nin rota üzerindeki izdüşümü (yalnız bulunduğu bölüm ve sonraki iki bölüm aranır: engelin öbür yanındaki bölüme
        /// atlamaz, geri sarmaz). Dönen: rotaya uzaklık (m).
        /// </summary>
        public float Project(float x, float z)
        {
            if (!Planned) return float.MaxValue;
            var best = float.MaxValue;
            int bs = _seg; var ba = _along;
            var last = Math.Min(_pts.Count - 2, _seg + 2);
            for (var i = _seg; i <= last; i++)
            {
                var a = _pts[i]; var b = _pts[i + 1];
                var len = IslandTerrain.Dist(a.x, a.z, b.x, b.z);
                var t = len < 0.001f ? 0f : ((x - a.x) * (b.x - a.x) + (z - a.z) * (b.z - a.z)) / (len * len);
                t = Math.Min(1f, Math.Max(0f, t));
                if (i == _seg) t = Math.Max(t, len < 0.001f ? 0f : _along / len);   // aynı bölümde geri gitmez
                var px = a.x + (b.x - a.x) * t; var pz = a.z + (b.z - a.z) * t;
                var d = IslandTerrain.Dist(x, z, px, pz);
                if (d < best - 0.001f) { best = d; bs = i; ba = t * len; }
            }
            _seg = bs; _along = ba;
            return best;
        }

        /// <summary>İzdüşümden hedefe kalan yol (m).</summary>
        public float Remaining()
        {
            if (!Planned) return 0f;
            var r = -_along;
            for (var i = _seg; i < _pts.Count - 1; i++) r += IslandTerrain.Dist(_pts[i].x, _pts[i].z, _pts[i + 1].x, _pts[i + 1].z);
            return Math.Max(0f, r);
        }

        /// <summary>
        /// Okların yerleri: Okti'nin izdüşümünden <paramref name="startAt"/> m sonra başlar, <paramref name="step"/> aralıkla rota
        /// boyunca dizilir, hedefe <paramref name="stopShort"/> kala biter; en çok <paramref name="max"/> ok. Dönen: ok sayısı.
        /// </summary>
        public int Sample(float x, float z, float startAt, float step, float stopShort, int max, List<Spot> into)
        {
            into.Clear();
            if (!Planned || step <= 0f) return 0;
            Project(x, z);
            var room = Remaining() - startAt - stopShort;
            if (room < 0f) return 0;
            var n = Math.Min(max, (int)Math.Floor(room / step) + 1);
            var seg = _seg;
            var d = _along + startAt;
            for (var k = 0; k < n; k++)
            {
                float len;
                while (d > (len = SegLen(seg)) && seg < _pts.Count - 2) { d -= len; seg++; }
                var a = _pts[seg]; var b = _pts[seg + 1];
                len = SegLen(seg);
                var t = len < 0.001f ? 0f : Math.Min(1f, d / len);
                var dx = len < 0.001f ? 0f : (b.x - a.x) / len; var dz = len < 0.001f ? 1f : (b.z - a.z) / len;
                into.Add(new Spot(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t, dx, dz));
                d += step;
            }
            return into.Count;
        }

        private float SegLen(int i) => IslandTerrain.Dist(_pts[i].x, _pts[i].z, _pts[i + 1].x, _pts[i + 1].z);
    }
}
