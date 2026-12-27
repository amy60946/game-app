using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// İpucu elinin geliş yönü: el hedefini gösterirken başka bir düğmeyi örtmez (27 Aralık 2026: "Adaya götür"ü gösteren el, altındaki yeşil "Yaptım"ı kapatıyordu).
    /// İstenen yönden başlanır; elin gövdesi başka düğmeye biniyorsa en az örten en yakın yön seçilir.
    /// </summary>
    public static class HandPose
    {
        private static readonly float[] Turns = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f, 145f, -145f, 180f };

        /// <param name="tx">Hedefin yeri (tuval birimi, sol alttan).</param>
        /// <param name="dx">İstenen yön (birim vektör): hedeften elin gövdesine.</param>
        /// <param name="from">Parmak ucunun hedefe uzaklığı.</param>
        /// <param name="reach">Elin boyu.</param>
        /// <param name="half">Elin yarı eni.</param>
        /// <returns>İstenen yöne eklenecek açı (derece).</returns>
        public static float Turn(float tx, float ty, float dx, float dy, float from, float reach, float half, IReadOnlyList<HudRect> buttons, float w, float h)
        {
            var best = 0f; var cost = float.MaxValue;
            foreach (var turn in Turns)
            {
                var a = turn * Math.PI / 180.0; float cx = (float)(dx * Math.Cos(a) - dy * Math.Sin(a)), cy = (float)(dx * Math.Sin(a) + dy * Math.Cos(a)); var c = 0f;
                for (var i = 0; i <= 6; i++)
                {
                    var d = from + reach * i / 6f; float x = tx + cx * d, y = ty + cy * d;
                    if (x < half || y < half || x > w - half || y > h - half) c += 0.6f;      // ekrandan taşan el yarım görünür
                    foreach (var r in buttons) if (!r.Hits(tx, ty, 0.5f) && r.Hits(x, y, half * 0.6f)) { c += 1f; break; }
                }
                if (c < cost - 0.5f) { cost = c; best = turn; if (c <= 0f) break; }
            }
            return best;
        }
    }
}
