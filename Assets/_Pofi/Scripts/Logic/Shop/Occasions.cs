using System;
using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.Data;

namespace Pofi.Logic.Shop
{
    /// <summary>
    /// Gardıroptaki "Dışarıda ne var?" tabelası (23 Aralık 2026): çocuk duruma uygun giysiyi düşünüp seçer (yağmurda ne ıslatmaz, karda ne
    /// sıcak tutar?). Yalnız çocuğun ELİNDEKİ eşyalarla sorulur: hiç uygun eşyası yoksa o durum gelmez, satın almaya yönlendirmez.
    /// Yanlış yoktur, puan, süre ve ödül de yoktur; uygun olmayan giysi de giyilir.
    /// </summary>
    public sealed class Occasion
    {
        public string Id, Icon; public string[] Items;
        public bool Fits(string item) => Array.IndexOf(Items, item) >= 0;
    }

    public static class Occasions
    {
        public static readonly Occasion[] All =
        {
            new Occasion { Id = "sun", Icon = "oc_sun", Items = new[] { "hat_straw", "hat_cap", "hat_bucket", "glasses_sun", "shirt_hawaii", "hat_leaf", "hat_watermelon" } },
            new Occasion { Id = "rain", Icon = "oc_rain", Items = new[] { "raincoat", "hat_bucket", "hat_leaf", "cape_leaf" } },
            new Occasion { Id = "snow", Icon = "oc_snow", Items = new[] { "hat_beanie", "hat_propeller", "hoodie_soft", "scarf_knit", "glove_mitten", "outfit_knit", "socks_arm" } },
            new Occasion { Id = "sea", Icon = "oc_sea", Items = new[] { "glasses_snorkel", "glasses_swim", "set_diver", "float_flamingo" } },
            new Occasion { Id = "garden", Icon = "ui_garden", Items = new[] { "set_garden", "hat_straw", "glove_mitten", "outfit_bee", "apron_sailor", "hat_flowers" } },
            new Occasion { Id = "space", Icon = "ui_earth", Items = new[] { "outfit_astro", "outfit_pilot", "outfit_star", "hat_astro_helmet", "hat_pilot_goggles", "back_astro_pack", "back_pilot_jetpack", "backpack_rocket" } },
            new Occasion { Id = "trip", Icon = "oc_trip", Items = new[] { "vest_explorer", "backpack_small", "bag_shell", "hat_cap", "outfit_kite" } },
            new Occasion { Id = "party", Icon = "oc_party", Items = new[] { "hat_cake", "hat_crown", "hat_crown_tilt", "hat_flowers", "glasses_star", "glasses_heart", "glasses_nose", "pompom", "hand_flag", "outfit_maestro", "outfit_hula", "outfit_burger", "outfit_chicken", "bracelet_rope" } },
        };

        /// <summary>Elindeki eşyalardan en az biri uygun olan durumlardan sıradaki (gün + bu oturumdaki tur). Yoksa null.</summary>
        /// <param name="usable">Çocuğun giydirebildiği (sahip olunan ve pete uyan) giyilebilir eşyalar.</param>
        public static Occasion Pick(IEnumerable<ItemDef> usable, int day, int turn)
        {
            var ids = new HashSet<string>(usable.Where(i => i != null && i.IsWearable).Select(i => i.Id)); var open = All.Where(o => o.Items.Any(ids.Contains)).ToList();
            return open.Count == 0 ? null : open[(int)((((long)day + turn) % open.Count + open.Count) % open.Count)];
        }

        /// <summary>Kaç uygun parça istenir: farklı yuvalardaki uygun eşya sayısı, en çok 2 (elindekiyle her zaman yapılabilir).</summary>
        public static int Goal(Occasion o, IEnumerable<ItemDef> usable) => o == null ? 0 : Math.Min(2, usable.Where(i => i != null && i.IsWearable && o.Fits(i.Id)).Select(i => i.Slot).Distinct().Count());

        public static int Worn(Occasion o, IEnumerable<string> equipped) => o == null ? 0 : equipped.Count(o.Fits);
    }
}
