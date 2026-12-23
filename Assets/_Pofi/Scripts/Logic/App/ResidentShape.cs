using System.Collections.Generic;
using Newtonsoft.Json;

namespace Pofi.Logic.App
{
    /// <summary>
    /// Adalıların bütün ifade ve hareketlerinde kapladığı yer (Resources/Data/res_sekil.json; art/code3d/adali/sekil.py ölçer): boy 1, boy
    /// dilimlerine göre kutular. Konuşma portresi bununla çerçevelenir, kol kalkınca da kesilmez.
    /// </summary>
    public static class ResidentShape
    {
        public static Dictionary<string, List<PortraitFit.Box>> Parse(string json)
        {
            var d = new Dictionary<string, List<PortraitFit.Box>>();
            var raw = string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<Dictionary<string, double[][]>>(json);
            if (raw == null) return d;
            foreach (var kv in raw)
            {
                var l = new List<PortraitFit.Box>();
                foreach (var b in kv.Value) if (b != null && b.Length == 6) l.Add(new PortraitFit.Box(b[0], b[1], b[2], b[3], b[4], b[5]));
                if (l.Count > 0) d[kv.Key] = l;
            }
            return d;
        }

        /// <summary>Kameraya dönük (180°) ve <paramref name="height"/> boyunda.</summary>
        public static List<PortraitFit.Box> Facing(List<PortraitFit.Box> parts, double height)
        {
            var l = new List<PortraitFit.Box>(parts.Count);
            foreach (var p in parts) l.Add(new PortraitFit.Box(-p.X * height, p.Y * height, -p.Z * height, p.Hx * height, p.Hy * height, p.Hz * height));
            return l;
        }
    }
}
