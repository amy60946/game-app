using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Pofi.Logic.Pet
{
    /// <summary>
    /// Katı takıların (şapka, gözlük, çanta, kostüm, el eşyası) altı bedendeki yeri (24 Aralık 2026; art/code3d/esya_oturt.py →
    /// Resources/Data/esya_oturma.json). Konum, eşya kutusunun ortasıdır: kemikten uzaklık, karakterin boyuna oranla ve dinlenme duruşunda.
    /// </summary>
    public sealed class WearFit
    {
        public readonly struct Spot
        {
            public readonly string Bone;
            /// <summary>Eşyanın yatay genişliği ve kemikten uzaklıkları (karakterin sol yanı, önü, yukarısı); hepsi boya oranla.</summary>
            public readonly float Size, Left, Front, Up;
            /// <summary>Kapalı şapkada başın içeride kalan kısmı: kemikten bu yükseklikten sonrası bu oranda içeri çekilir (0 = çekilmez; art/code3d/esya_delik.py).</summary>
            public readonly float TuckFrom, Tuck;
            public Spot(string bone, float size, float left, float front, float up, float tuckFrom = 0f, float tuck = 0f) { Bone = bone; Size = size; Left = left; Front = front; Up = up; TuckFrom = tuckFrom; Tuck = tuck; }
            /// <summary>Çift eşyada elden kol boyunca uca doğru kayma.</summary>
            public float Reach => (float)Math.Sqrt(Left * Left + Front * Front + Up * Up);
        }

        private readonly Dictionary<string, Spot> _spots = new Dictionary<string, Spot>();
        private readonly Dictionary<string, float> _bodies = new Dictionary<string, float>();

        public IEnumerable<string> Bodies => _bodies.Keys;

        /// <summary>Karakterin beden adı: Okti'nin iki bedeni var (çocuk kısa, sonrası uzun), ötekilerin tek.</summary>
        public static string BodyKey(string petId, bool child) => petId == "pet_13" ? (child ? "yavru" : "genc") : petId ?? "";

        public static WearFit Parse(string json)
        {
            var fit = new WearFit();
            if (string.IsNullOrEmpty(json)) return fit;
            foreach (var p in JObject.Parse(json).Properties())
            {
                var i = p.Name.IndexOf(':'); if (i <= 0 || !(p.Value is JArray a)) continue;
                if (p.Name.EndsWith(":_boy", StringComparison.Ordinal)) { if (a.Count == 2) fit._bodies[p.Name.Substring(0, i)] = (float)a[1]; continue; }
                if (a.Count == 5) fit._spots[p.Name] = new Spot((string)a[0], (float)a[1], (float)a[2], (float)a[3], (float)a[4]);
                else if (a.Count == 7) fit._spots[p.Name] = new Spot((string)a[0], (float)a[1], (float)a[2], (float)a[3], (float)a[4], (float)a[5], (float)a[6]);
            }
            return fit;
        }

        public bool Has(string body) => body != null && _bodies.ContainsKey(body);
        /// <summary>Kalça ile baş kemiği arasındaki uzaklığın karakterin boyuna oranı (oyunda boy bundan bulunur).</summary>
        public float Spine(string body) => _bodies[body];
        public bool TryGet(string body, string item, out Spot spot) => _spots.TryGetValue(body + ":" + item, out spot);
    }
}
