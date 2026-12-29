using System.Collections.Generic;

namespace Pofi.Logic.Cosmetics
{
    /// <summary>
    /// Giyilenin yakından görünen dokusu (26 Aralık 2026; Oguz: "gerçek gibi, ayrıntılar net"): boyası aynı kalır, üstüne ipliği, hasırı,
    /// ahşabı ya da cilası gelir (Pofi/Toon `_Esya`, PofiMalzeme.hlsl ile aynı sıra). Yeni eşya buraya da yazılır (ItemSurfaceTests).
    /// </summary>
    public static class ItemSurface
    {
        public const int None = 0, Paint = 1, Wood = 2, Cloth = 5, Straw = 6, Weave = 9, Gloss = 10;

        /// <summary>Dokusu modeliyle birlikte örülen eşya (art/code3d/takilar3.py): ipliği, dikişi kendi dokusunda; renk dokusunun saydamlığı parlaklık.</summary>
        public const int Baked = 11;

        private static readonly Dictionary<string, int> Of_ = new Dictionary<string, int>();

        static ItemSurface()
        {
            Put(Cloth, "shirt_stripes shirt_hawaii apron_sailor hoodie_soft vest_explorer set_captain set_team set_garden set_pajama outfit_knit outfit_kite outfit_bee outfit_maestro outfit_pilot outfit_star " +
                       "hat_beanie hat_bucket hat_propeller set_star_cape scarf_knit cape_hero sash_belt socks_arm pompom mask_hero back_star_cape base_top base_bottom");
            Put(Baked, "hat_straw hat_cap hat_crown set_captain_hat glasses_round glasses_sun glasses_star backpack_small badge_patch glove_mitten hand_flag " +
                       "hat_banana hat_shark outfit_burger outfit_chicken backpack_rocket float_flamingo");
            Put(Straw, "outfit_hula");
            Put(Paint, "raincoat set_diver hat_cake hat_watermelon headphones bracelet_rope hat_flowers hat_leaf cape_leaf outfit_astro back_astro_pack back_pilot_jetpack");
            Put(Gloss, "glasses_heart glasses_nose glasses_snorkel glasses_swim hat_crown_tilt hat_fishbowl bag_shell hat_astro_helmet hat_pilot_goggles hat_star_antenna");
        }

        private static void Put(int kind, string ids) { foreach (var id in ids.Split(' ')) Of_[id] = kind; }

        public static bool Knows(string id) => id != null && Of_.ContainsKey(id);
        public static int Of(string id) => id != null && Of_.TryGetValue(id, out var k) ? k : None;

        /// <summary>"Items/hoodie_soft/skin_pet_15" → "hoodie_soft".</summary>
        public static string IdOf(string texBase)
        {
            if (texBase == null || !texBase.StartsWith("Items/")) return null;
            var end = texBase.IndexOf('/', 6); return end < 0 ? texBase.Substring(6) : texBase.Substring(6, end - 6);
        }

        /// <summary>
        /// Dokunun bir birimi yüzeyde kaç metre: iplik her giyside aynı incelikte görünsün. Üçgenlerin yüzey ve doku alanından; bozuk ağda 0.
        /// </summary>
        public static float MetresPerUv(float surface, float uv) => surface > 1e-9f && uv > 1e-9f ? (float)System.Math.Sqrt(surface / uv) : 0f;
    }
}
