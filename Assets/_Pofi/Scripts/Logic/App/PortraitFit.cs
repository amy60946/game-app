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

        /// <summary>Hareket payı: dönüş (orta ± sapma), yan yatma, zıplama.</summary>
        public struct Motion { public double Yaw, YawSwing, Roll, Hop; }

        public struct Frame
        {
            /// <summary>Kameranın baktığı nokta ve uzaklığı.</summary>
            public double X, Y, Distance;
            /// <summary>Alt kenar gövdeyi bilerek kesiyor mu (o zaman yumuşak solar).</summary>
            public bool Cropped;
        }

        // Portre ekranın köşesinden 40/560 taşar (StoryPlayer): yan pay bundan büyük olmalı.
        public const double Side = 0.09, Top = 0.03, Bottom = 0.045;
        /// <summary>Kutunun köşesi genelde boştur (yuvarlak gövde): elipsle kutu arasında, köşeye bu kadar yakın.</summary>
        public const double Corner = 0.35;

        /// <param name="from">Gösterilen bölümün altı, boyun oranı (0: bütün gövde).</param>
        public static Frame Solve(IReadOnlyList<Box> parts, Motion m, double fovDeg, double from = 0)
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
                // ayaklar (ya da kesim) alt kenarda durur: geniş karakterde boşluk üstte kalır
                f.Y = y0 - (f.Cropped ? 0 : Bottom) * size + size / 2;
                f.Distance = size / 2 / tan;
            }
            return f;
        }

        /// <summary>Hareketin bütün uçlarında, bakılan düzleme izdüşen sınırlar.</summary>
        public static void Extent(IReadOnlyList<Box> parts, Motion m, Frame f, out double x0, out double x1, out double y0, out double y1)
        {
            x0 = y0 = double.MaxValue; x1 = y1 = double.MinValue;
            for (var i = -1; i <= 1; i++)
                for (var j = -1; j <= 1; j++)
                {
                    double a = (m.Yaw + i * m.YawSwing) * Math.PI / 180, r = j * m.Roll * Math.PI / 180;
                    double ca = Math.Cos(a), sa = Math.Sin(a), cr = Math.Cos(r), sr = Math.Sin(r);
                    foreach (var p in parts)
                    {
                        // Unity sırası: önce yatma (z), sonra dönüş (y)
                        double px = p.X * cr - p.Y * sr, py = p.X * sr + p.Y * cr;
                        double x = px * ca + p.Z * sa, z = -px * sa + p.Z * ca;
                        var hx = Reach(p.Hx * cr * ca, p.Hy * sr * ca, p.Hz * sa);
                        var hy = Reach(p.Hx * sr, p.Hy * cr, 0);
                        var hz = Reach(p.Hx * cr * sa, p.Hy * sr * sa, p.Hz * ca);
                        var k = f.Distance / Math.Max(0.5, f.Distance + z - hz * 0.5);      // kameraya yakın olan büyür
                        x0 = Math.Min(x0, f.X + (x - hx - f.X) * k); x1 = Math.Max(x1, f.X + (x + hx - f.X) * k);
                        y0 = Math.Min(y0, f.Y + (py - hy - f.Y) * k); y1 = Math.Max(y1, f.Y + (py + hy + m.Hop - f.Y) * k);
                    }
                }
        }

        private static double Reach(double a, double b, double c)
        {
            var box = Math.Abs(a) + Math.Abs(b) + Math.Abs(c); var round = Math.Sqrt(a * a + b * b + c * c);
            return round + (box - round) * Corner;
        }
    }
}
