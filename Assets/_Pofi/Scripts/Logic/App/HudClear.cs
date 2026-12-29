using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>Ekranda bir göstergenin kapladığı dikdörtgen (tuval birimi, sol alt köşeden).</summary>
    public readonly struct HudRect
    {
        public readonly float X0, Y0, X1, Y1;
        public HudRect(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        public bool Hits(float x, float y, float half) => Hits(x, y, half, half);
        public bool Hits(float x, float y, float hw, float hh) => x + hw > X0 && x - hw < X1 && y + hh > Y0 && y - hh < Y1;
    }

    /// <summary>
    /// Adadaki bir yere bağlı baloncuk (adalının isteği, taş rozeti) göstergelerin altına girmez: en kısa yoldan yanına kayar
    /// (ekran incelemesi, 27 Aralık 2026: istek baloncuğu Görev, Harita ve sayaçların arkasında kalıp basılamıyordu).
    /// </summary>
    public static class HudClear
    {
        /// <param name="half">Baloncuğun yarı boyu.</param>
        /// <returns>false: boş yer yok (baloncuk o an gizlenir).</returns>
        public static bool Push(ref float x, ref float y, float half, IReadOnlyList<HudRect> rects, float w, float h) => Push(ref x, ref y, half, half, rects, w, h);

        /// <summary>Enine boyuna farklı kutu (haritadaki yer adı) için; <paramref name="hw"/> ve <paramref name="hh"/> yarı en ve yarı boy.</summary>
        public static bool Push(ref float x, ref float y, float hw, float hh, IReadOnlyList<HudRect> rects, float w, float h)
        {
            if (Free(x, y, hw, hh, rects)) return true;
            var best = float.MaxValue; float bx = x, by = y;
            void Try(float cx, float cy, float ox, float oy)
            {
                if (cx < hw || cx > w - hw || cy < hh || cy > h - hh || !Free(cx, cy, hw, hh, rects)) return;
                var d = Math.Abs(cx - ox) + Math.Abs(cy - oy); if (d < best) { best = d; bx = cx; by = cy; }
            }
            const float gap = 0.5f;
            for (var i = 0; i < rects.Count; i++)      // arayüz üstünden foreach her karede bellek ayırıyordu
            {
                var r = rects[i]; float l = r.X0 - hw - gap, rr = r.X1 + hw + gap, b = r.Y0 - hh - gap, t = r.Y1 + hh + gap;
                Try(l, y, x, y); Try(rr, y, x, y); Try(x, b, x, y); Try(x, t, x, y);
                for (var j = 0; j < rects.Count; j++) { var q = rects[j]; Try(l, q.Y0 - hh - gap, x, y); Try(rr, q.Y0 - hh - gap, x, y); Try(l, q.Y1 + hh + gap, x, y); Try(rr, q.Y1 + hh + gap, x, y); }
            }
            if (best == float.MaxValue) return false;
            x = bx; y = by; return true;
        }

        /// <summary>Ekranda görünen bir yerin adı yana kayıp bütünüyle görünür; ekranın dışında kalan yerinki kenara yapışmaz (27 Aralık 2026).</summary>
        public static float Keep(float x, float hw, float w, float edge = 8f)
        {
            if (x < -0.06f * w || x > 1.06f * w || 2f * (hw + edge) > w) return x;
            return Math.Max(hw + edge, Math.Min(w - hw - edge, x));
        }

        public static bool Free(float x, float y, float hw, float hh, IReadOnlyList<HudRect> rects)
        {
            for (var i = 0; i < rects.Count; i++) if (rects[i].Hits(x, y, hw, hh)) return false;
            return true;
        }
    }
}
