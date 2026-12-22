using System;

namespace Pofi.Logic.Meta
{
    /// <summary>
    /// Günün yolu (22 Aralık 2026): adadaki bir günün beş durağı — bak, oyna, keşfet, yardım et, oyun oyna. Sırası serbest; her biri
    /// zaten var olan günlük sayaçlardan okunur, ayrı kayıt ve ayrı ödül yoktur (XP ve sandık mevcut görevlerden gelir).
    /// Beşi de bitince gün sakin bir cümleyle kapanır: seri, kaçırma, geri sayım yok.
    /// </summary>
    public static class DayPath
    {
        public const int Stops = 5;
        private static readonly string[][] Keys =
        {
            new[] { "pet_fed", "pet_washed", "home_tidied" },
            new[] { "pet_played" },
            new[] { "surprise_found", "gathered", "voyage_sent", "voyage_done", "coconut_picked" },
            new[] { "resident_helped", "coconut_delivered", "fire_stoked", "plants_watered", "harvests" },
            new[] { "minigames_played", "runner_played", "beam_played", "crystal_played", "swim_runs" },
        };

        public static bool[] Done(Counters c, DateTime local)
        {
            var d = new bool[Stops];
            if (c == null || c.Day != Economy.XpSystem.DayNumber(local)) return d;   // gün döndü, sayaç henüz sıfırlanmadı
            for (var i = 0; i < Stops; i++) foreach (var k in Keys[i]) d[i] |= c.TodayCount(k) > 0;
            return d;
        }

        /// <summary>
        /// Yol takımları: tamamlanan gün SAYISINA bağlı (art arda olması gerekmez, ara verilince hiçbir şey kaybolmaz). İnciyle satılmaz,
        /// sunucu kataloğunda yoktur; yalnız oyun içi kıyafet.
        /// </summary>
        public static readonly (int Days, string Item)[] Sets = { (1, "set_team"), (3, "set_garden"), (6, "set_pajama"), (10, "set_diver") };

        /// <summary>Bugünün yolu bittiyse günü bir kez sayar; bu günle bir takım kazanıldıysa envantere koyup döndürür.</summary>
        public static Data.ItemDef CloseDay(State.GameState s, Data.GameData data, DateTime local)
        {
            if (s == null || data == null) return null;
            var today = Economy.XpSystem.DayNumber(local);
            if (s.PathLastDay == today || !Array.TrueForAll(Done(s.Counters, local), x => x)) return null;
            s.PathLastDay = today; s.PathDays++;
            foreach (var g in Sets)
            {
                if (g.Days > s.PathDays || s.Inventory.Owns(g.Item)) continue;
                var item = data.Item(g.Item);
                if (item == null) continue;
                s.Inventory.Add(item); s.PathGift = item.Id;
                return item;
            }
            return null;
        }

        /// <summary>Öncekine göre yeni biten durak (birden çoksa en sondaki); yoksa −1.</summary>
        public static int Fresh(bool[] before, bool[] now)
        {
            for (var i = Stops - 1; i >= 0; i--) if (now[i] && (before == null || !before[i])) return i;
            return -1;
        }
    }
}
