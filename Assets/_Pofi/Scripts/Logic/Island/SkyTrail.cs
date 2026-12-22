using System;
using System.Collections.Generic;

namespace Pofi.Logic.Island
{
    /// <summary>Havadaki ışık halkası: rüzgârdan çıkan Okti'nin süzülerek geçebileceği yer.</summary>
    public readonly struct SkyRing
    {
        public readonly float X, Y, Z, Yaw;
        public readonly int Trail, Step;
        public SkyRing(float x, float y, float z, float yaw, int trail, int step) { X = x; Y = y; Z = z; Yaw = yaw; Trail = trail; Step = step; }
    }

    /// <summary>
    /// Süzülme yolları (22 Aralık 2026): her rüzgâr sütununun önünde, şemsiyenin doğal iniş çizgisine dizili halkalar. Oyun değil keşif:
    /// sıra zorunlu değil, süre ve puan yok, kaçırılan halka bir şey kaybettirmez (docs/YER_OYUNLARI.md).
    /// </summary>
    public static class SkyTrail
    {
        /// <summary>Rüzgârın bıraktığı yükseklik (WindColumn) ve metre başına alçalma (HopMotion.GlideFall / süzülme hızı).</summary>
        public const float Top = 9.0f, Slope = 0.20f, First = 6.5f, Gap = 6f, Clear = 2.2f;
        public const int PerTrail = 5;
        /// <summary>Okti halkanın ortasına bu kadar yaklaşınca geçmiş sayılır (halkanın yarıçapından büyük: çocuk için bol pay).</summary>
        public const float Reach = 2.3f;

        public static List<SkyRing> Place(IslandTerrain t, int winds = 3)
        {
            var list = new List<SkyRing>();
            var trail = 0;
            foreach (var s in t.WindSpots(winds))
            {
                var h = t.Height(s.x, s.z);
                for (var i = 0; i < PerTrail; i++)
                {
                    var r = First + i * Gap;
                    var side = (float)Math.Sin(i * 1.15f) * 1.1f;        // hafif kıvrım: düz çizgi gibi durmasın
                    float x = s.x + s.dx * r - s.dz * side, z = s.z + s.dz * r + s.dx * side, y = h + Top - i * Gap * Slope;
                    if (y < t.Height(x, z) + Clear || !t.GlideOver(x, z, y)) break;   // yol burada kapanıyor: gerisi de konmaz
                    list.Add(new SkyRing(x, y, z, (float)(Math.Atan2(s.dx, s.dz) * 180.0 / Math.PI), trail, i));
                }
                trail++;
            }
            return list;
        }

        public static bool Through(in SkyRing r, float x, float y, float z)
        {
            float dx = x - r.X, dy = y - r.Y, dz = z - r.Z;
            return dx * dx + dy * dy + dz * dz < Reach * Reach;
        }
    }

    /// <summary>
    /// Keşif anı (22 Aralık 2026): çocuk adanın adı olan bir köşesine ilk kez yürüyerek varınca bir kez söylenir. Kayıt GameState.SeenTips'te
    /// ("found_" + yer); ödül, sayaç ve eksik listesi yok.
    /// </summary>
    public static class Discovery
    {
        public const string Prefix = "found_";

        public static string At(IReadOnlyList<(string Id, float X, float Z, float R)> places, ICollection<string> seen, float x, float z)
        {
            foreach (var p in places)
            {
                float dx = x - p.X, dz = z - p.Z;
                if (dx * dx + dz * dz < p.R * p.R && !seen.Contains(Prefix + p.Id)) return p.Id;
            }
            return null;
        }
    }
}
