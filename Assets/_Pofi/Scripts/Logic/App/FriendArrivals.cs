using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Pofi.Logic.Data;
using Pofi.Logic.State;

namespace Pofi.Logic.App
{
    /// <summary>Çocuğun tanıştığı arkadaşlar (oyun kaydında).</summary>
    [Serializable]
    public sealed class FriendState
    {
        public List<string> Met = new List<string>();       // geliş sırasıyla; ilki çocuğun seçtiği
        public List<string> Greeted = new List<string>();   // adada karşılanmış olanlar
        [JsonExtensionData] public IDictionary<string, JToken> Unknown;
    }

    /// <summary>
    /// Arkadaşlar onaylanan maceralarla gelir (24 Aralık 2026, kullanıcı): ilk arkadaş beşi arasından serbestçe seçilir, öteki dördü toplam
    /// 3, 10, 20 ve 35 onaylı macerada adaya gelir; gelenler arasında geçiş her zaman serbest ve ücretsizdir. Taş ya da inci harcanmaz,
    /// süre ve şans yoktur, gelen arkadaş geri gitmez (onay geri alınsa da).
    /// </summary>
    public static class FriendArrivals
    {
        /// <summary>Sırayla gelen arkadaşların istediği toplam onaylı macera.</summary>
        public static readonly int[] At = { 3, 10, 20, 35 };

        /// <summary>Bugüne dek onaylanan macera sayısı. Sayaç bu sürümde başladı: eski kayıtta ödüllenen maceralardan bulunur.</summary>
        public static int Approved(GameState s) => s?.Skills == null ? 0 : s.Skills.ApprovedTotal();

        /// <summary>
        /// Kaydı güncel sayıya getirir; değiştiyse true (çağıran kaydeder). İlk kez kurulurken (yeni oyuncu ya da eski kayıt) hak edilmiş
        /// arkadaşlar sessizce gelir: art arda karşılama oynamaz.
        /// </summary>
        public static bool Sync(GameState s, GameData data)
        {
            if (s == null || data == null || string.IsNullOrEmpty(s.PetId)) return false;
            var f = s.Friends ?? (s.Friends = new FriendState());
            if (f.Met == null) f.Met = new List<string>();
            if (f.Greeted == null) f.Greeted = new List<string>();
            var first = f.Met.Count == 0; var changed = false;
            if (!f.Met.Contains(s.PetId)) { f.Met.Add(s.PetId); changed = true; }
            if (!f.Greeted.Contains(s.PetId)) { f.Greeted.Add(s.PetId); changed = true; }
            var due = 1 + At.Count(n => n <= Approved(s));
            while (f.Met.Count < due)
            {
                var next = Next(s, data);
                if (next == null) break;
                f.Met.Add(next); changed = true;
                if (first) f.Greeted.Add(next);
            }
            return changed;
        }

        /// <summary>Seçilebilir mi: ilk seçimde hepsi, sonra yalnız adaya gelmiş olanlar.</summary>
        public static bool IsOpen(GameState s, string id) =>
            s == null || string.IsNullOrEmpty(s.PetId) || id == s.PetId || (s.Friends?.Met != null && s.Friends.Met.Contains(id));

        /// <summary>Sırada gelecek arkadaş; hepsi geldiyse null.</summary>
        public static string Next(GameState s, GameData data) => Waiting(s, data).FirstOrDefault();

        /// <summary>Bu arkadaşın gelmesine kalan onaylı macera; geldiyse 0.</summary>
        public static int Left(GameState s, GameData data, string id)
        {
            var i = Waiting(s, data).IndexOf(id);
            if (i < 0) return 0;
            var step = Math.Min(At.Length - 1, Math.Max(0, (s.Friends?.Met?.Count ?? 1) - 1) + i);
            return Math.Max(1, At[step] - Approved(s));
        }

        /// <summary>Gelmiş ama adada daha karşılanmamış arkadaş (yoksa null).</summary>
        public static string ToGreet(GameState s) => s?.Friends?.Met?.FirstOrDefault(id => s.Friends.Greeted == null || !s.Friends.Greeted.Contains(id));

        public static void MarkGreeted(GameState s, string id)
        {
            if (s?.Friends == null || id == null) return;
            if (s.Friends.Greeted == null) s.Friends.Greeted = new List<string>();
            if (!s.Friends.Greeted.Contains(id)) s.Friends.Greeted.Add(id);
        }

        /// <summary>Deneme erişimi: hepsi gelmiş ve karşılanmış sayılır.</summary>
        public static void OpenAll(GameState s, GameData data)
        {
            Sync(s, data);
            foreach (var id in Waiting(s, data)) s.Friends.Met.Add(id);
            foreach (var id in s.Friends.Met) MarkGreeted(s, id);
        }

        private static List<string> Waiting(GameState s, GameData data) =>
            PetRoster.PickList(data).Select(p => p.Id).Where(id => !IsOpen(s, id)).ToList();
    }
}
