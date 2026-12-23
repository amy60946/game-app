using System;
using System.Collections.Generic;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Konuşan portrenin çerçevesi (23 Aralık 2026, kullanıcı: "11. saniyede bulutun sağ kenarı kesik duruyor, kesilmemiş olduklarından
    /// emin ol"). Çerçeve karakterin boyuna göre elle yazılmış sayılardan değil, parçalarının gerçek ölçüsünden hesaplanır: karakter
    /// dönerken, sallanırken ve zıplarken de yanlardan ve üstten taşmaz. Alt kenar yalnız bilerek (uzun palmiye, yakın plan) kesilir.
    /// Eksen: x sağ, y yukarı, z ileri; kamera −z'de, +z'ye bakar. Birim metre.
    /// </summary>
    public static class PortraitFit
    {
        /// <summary>Bir parçanın kutusu (dönme noktasına göre): orta + yarım boy.</summary>
        public struct Box
        {
            public double X, Y, Z, Hx, Hy, Hz;
            public Box(double x, double y, double z, double hx, double hy, double hz) { X = x; Y = y; Z = z; Hx = Math.Abs(hx); Hy = Math.Abs(hy); Hz = Math.Abs(hz); }
        }

        /// <summary>Hareket payı: dönüş (orta ± sapma), yan yatma, zıplama, öne eğilme, esneme (oran).</summary>
        public struct Motion { public double Yaw, YawSwing, Roll, Hop, Dip, Pitch, Stretch; }

        public struct Frame
        {
            /// <summary>Kameranın baktığı nokta ve uzaklığı.</summary>
            public double X, Y, Distance;
            /// <summary>Alt kenar gövdeyi bilerek kesiyor mu (o zaman yumuşak solar).</summary>
            public bool Cropped;
        }

        // Portre ekranın köşesinden 40/560 taşar (StoryPlayer): yan pay bundan büyük olmalı.
        public const double Side = 0.09, Top = 0.03, Bottom = 0.045;
        /// <param name="from">Gösterilen bölümün altı, boyun oranı (0: bütün gövde).</param>
        /// <param name="lift">Boyca boşluk kalırsa ne kadarı alta verilir (0: ayaklar alt kenarda, 1: tepe üst kenarda). Ekranın köşesindeki
        /// yapraklar portrenin altını örter: geniş ama alçak karakterin yüzü yaprakların üstünde kalsın.</param>
        public static Frame Solve(IReadOnlyList<Box> parts, Motion m, double fovDeg, double from = 0, double lift = 0.5)
        {
            var tan = Math.Tan(fovDeg * Math.PI / 360.0);
            var f = new Frame { Y = 0.85, Distance = 4 };
            if (parts == null || parts.Count == 0) return f;
            double lowest = double.MaxValue, highest = double.MinValue;
            foreach (var p in parts) { lowest = Math.Min(lowest, p.Y - p.Hy); highest = Math.Max(highest, p.Y + p.Hy); }
            var cut = lowest + (highest - lowest) * Math.Max(0, Math.Min(0.8, from));
            f.Cropped = from > 0.001;
            for (var it = 0; it < 8; it++)
            {
                Extent(parts, m, f, out var x0, out var x1, out var y0, out var y1);
                if (f.Cropped) y0 = cut;
                var size = Math.Max((x1 - x0) / (1 - 2 * Side), (y1 - y0) / (1 - Top - (f.Cropped ? 0 : Bottom)));
                f.X = (x0 + x1) / 2;
                var down = f.Cropped ? 0 : Bottom; var free = size * (1 - Top - down) - (y1 - y0);
                if (f.Cropped && free > 0) { var more = Math.Min(free, cut - lowest); y0 -= more; free -= more; }      // yer varsa gövdenin daha çoğu görünür
                f.Y = y0 - down * size - Math.Max(0, free) * lift + size / 2;
                f.Distance = size / 2 / tan;
            }
            return f;
        }

        /// <summary>Hareketin bütün uçlarında, her kutunun sekiz köşesinin bakılan düzleme izdüşümü.</summary>
        public static void Extent(IReadOnlyList<Box> parts, Motion m, Frame f, out double x0, out double x1, out double y0, out double y1)
        {
            x0 = y0 = double.MaxValue; x1 = y1 = double.MinValue;
            double wide = 1 + m.Stretch * 0.6, tall = 1 + m.Stretch;
            for (var i = -1; i <= 1; i++)
                for (var j = -1; j <= 1; j++)
                    for (var n = -1; n <= 1; n++)
                    {
                        double a = (m.Yaw + i * m.YawSwing) * Math.PI / 180, r = j * m.Roll * Math.PI / 180, t = n * m.Pitch * Math.PI / 180;
                        double ca = Math.Cos(a), sa = Math.Sin(a), cr = Math.Cos(r), sr = Math.Sin(r), ct = Math.Cos(t), st = Math.Sin(t);
                        foreach (var p in parts)
                            for (var c = 0; c < 8; c++)
                            {
                                double bx = (p.X + ((c & 1) == 0 ? -p.Hx : p.Hx)) * wide, by = (p.Y + ((c & 2) == 0 ? -p.Hy : p.Hy)) * tall, bz = (p.Z + ((c & 4) == 0 ? -p.Hz : p.Hz)) * wide;
                                // Unity sırası: yatma (z), eğilme (x), dönüş (y)
                                double px = bx * cr - by * sr, q = bx * sr + by * cr, py = q * ct - bz * st, pz = q * st + bz * ct;
                                double x = px * ca + pz * sa, z = -px * sa + pz * ca, k = f.Distance / Math.Max(0.3, f.Distance + z);      // yakın olan büyür
                                x0 = Math.Min(x0, f.X + (x - f.X) * k); x1 = Math.Max(x1, f.X + (x - f.X) * k);
                                y0 = Math.Min(y0, f.Y + (py - m.Dip - f.Y) * k); y1 = Math.Max(y1, f.Y + (py + m.Hop - f.Y) * k);
                            }
                    }
        }
    }
}
