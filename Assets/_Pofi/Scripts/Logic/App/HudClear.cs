using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>Ekranda bir göstergenin kapladığı dikdörtgen (tuval birimi, sol alt köşeden).</summary>
    public readonly struct HudRect
    {
        public readonly float X0, Y0, X1, Y1;
        public HudRect(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        public bool Hits(float x, float y, float half) => x + half > X0 && x - half < X1 && y + half > Y0 && y - half < Y1;
    }

    /// <summary>
    /// Adadaki bir yere bağlı baloncuk (adalının isteği, taş rozeti) göstergelerin altına girmez: en kısa yoldan yanına kayar
    /// (ekran incelemesi, 27 Aralık 2026: istek baloncuğu Görev, Harita ve sayaçların arkasında kalıp basılamıyordu).
    /// </summary>
    public static class HudClear
    {
        /// <param name="half">Baloncuğun yarı boyu.</param>
        /// <returns>false: boş yer yok (baloncuk o an gizlenir).</returns>
        public static bool Push(ref float x, ref float y, float half, IReadOnlyList<HudRect> rects, float w, float h)
        {
            if (Free(x, y, half, rects)) return true;
            var best = float.MaxValue; float bx = x, by = y;
            void Try(float cx, float cy, float ox, float oy)
            {
                if (cx < half || cx > w - half || cy < half || cy > h - half || !Free(cx, cy, half, rects)) return;
                var d = Math.Abs(cx - ox) + Math.Abs(cy - oy); if (d < best) { best = d; bx = cx; by = cy; }
            }
            const float gap = 0.5f;
            foreach (var r in rects)
            {
                float l = r.X0 - half - gap, rr = r.X1 + half + gap, b = r.Y0 - half - gap, t = r.Y1 + half + gap;
                Try(l, y, x, y); Try(rr, y, x, y); Try(x, b, x, y); Try(x, t, x, y);
                foreach (var q in rects) { Try(l, q.Y0 - half - gap, x, y); Try(rr, q.Y0 - half - gap, x, y); Try(l, q.Y1 + half + gap, x, y); Try(rr, q.Y1 + half + gap, x, y); }
            }
            if (best == float.MaxValue) return false;
            x = bx; y = by; return true;
        }

        private static bool Free(float x, float y, float half, IReadOnlyList<HudRect> rects)
        {
            foreach (var r in rects) if (r.Hits(x, y, half)) return false;
            return true;
        }
    }
}
