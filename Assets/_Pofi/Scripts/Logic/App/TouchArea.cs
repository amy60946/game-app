using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Küçük düğmenin görünmeyen dokunma payı (26 Aralık 2026: telefonda "Al", "Git", "Yapamam" 20 nokta boyundaydı; Apple en az 44 nokta, Android 48 dp önerir).
    /// Pay komşu düğmeye olan boşluğun yarısını geçmez: "Yaptım"ın altına basınca "Yapamam" açılmasın.
    /// </summary>
    public static class TouchArea
    {
        /// <summary>Parmağın en küçük alanı (inç): 44 nokta.</summary>
        public const float Inch = 0.27f;

        public readonly struct Box
        {
            public readonly float X0, Y0, X1, Y1;
            public Box(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
            public float W => X1 - X0;
            public float H => Y1 - Y0;
        }

        /// <param name="want">İstenen en küçük boy (piksel).</param>
        /// <returns>Dört yana eklenecek pay (sol, alt, sağ, üst; piksel).</returns>
        public static (float L, float B, float R, float T) Pad(Box me, IReadOnlyList<Box> others, float want)
        {
            float l = Math.Max(0f, want - me.W) * 0.5f, b = Math.Max(0f, want - me.H) * 0.5f, r = l, t = b;
            if (l <= 0f && b <= 0f) return (0f, 0f, 0f, 0f);
            foreach (var o in others)
            {
                float left = me.X0 - o.X1, right = o.X0 - me.X1, down = me.Y0 - o.Y1, up = o.Y0 - me.Y1;      // eksi: o yönde üst üste
                float gx = Math.Max(left, right), gy = Math.Max(down, up);
                if (gx < 0f && gy < 0f) continue;                                                              // iç içe: satırın kendisi, pencerenin arkası
                var side = left >= right; var low = down >= up;
                if (gx >= 0f && gy < 0f) { if (side) l = Math.Min(l, gx * 0.5f); else r = Math.Min(r, gx * 0.5f); continue; }
                if (gy >= 0f && gx < 0f) { if (low) b = Math.Min(b, gy * 0.5f); else t = Math.Min(t, gy * 0.5f); continue; }
                // çapraz komşu: köşeler buluşacaksa boşluğu büyük olan yönde durulur
                if (gx * 0.5f >= (side ? l : r) || gy * 0.5f >= (low ? b : t)) continue;
                if (gx >= gy) { if (side) l = gx * 0.5f; else r = gx * 0.5f; } else if (low) b = gy * 0.5f; else t = gy * 0.5f;
            }
            return (l, b, r, t);
        }
    }
}
