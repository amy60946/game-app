using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Pofi.Logic.Economy;
using Pofi.Logic.Services;
using Pofi.Logic.Shop;

namespace Pofi.Logic.State
{
    public sealed class RemoteRestoreResult
    {
        /// <summary>Sunucuya ulaşıldı mı? Ulaşılamadıysa senkron (ve yedek yükleme) başlamaz, sonra tekrar denenir.</summary>
        public bool Reached;
        /// <summary>Yerel kayıt yerine kullanılacak sunucu yedeği; yereli korunacaksa null.</summary>
        public GameState Adopt;
        /// <summary>Sunucuda yedek var ama bu sürüm okuyamıyor (daha yeni sürümün kaydı ya da bozuk): üstüne yazılmaz.</summary>
        public bool Unreadable;
        /// <summary>Alınan yedeğin sunucu zamanı: yerel kayda yazıldıktan SONRA <see cref="ISaveServerClock.MarkSeen"/> ile işlenir.</summary>
        public string AdoptedUpdatedAt;
        /// <summary>Yerel kayıt korunuyor ama bazı bölümleri boş çıkmıştı: yalnız o bölümler bu sağlam yedekten alınır (<see cref="SaveMend.From"/>).</summary>
        public GameState Mend;
    }

    /// <summary>
    /// Boş çıkan kayıt bölümleri (27 Aralık 2026 denetimi). Bölüm başlangıç değeriyle açılıyordu; sonraki eşitleme o boş hâli sunucudaki sağlam yedeğin üstüne yazıyor,
    /// kazanılmış eşyalar geri gelmemek üzere siliniyordu.
    /// </summary>
    public static class SaveMend
    {
        /// <summary>Boş (null) gelen ama hiçbir zaman boş olmaması gereken bölümler: iç alanı boş olan bölüm de sayılır.</summary>
        public static List<string> Empty(JObject save, object fresh) { var into = new List<string>(); Look(save, fresh, into, null); return into; }

        private static void Look(JObject o, object fresh, List<string> into, string part)
        {
            foreach (var p in o.Properties())
            {
                var f = fresh.GetType().GetField(p.Name); var q = f == null ? fresh.GetType().GetProperty(p.Name) : null;
                if (f == null && (q == null || !q.CanWrite || q.GetIndexParameters().Length > 0)) continue;
                var type = f != null ? f.FieldType : q.PropertyType; if (type.IsValueType || type == typeof(string)) continue;
                var v = f != null ? f.GetValue(fresh) : q.GetValue(fresh); if (v == null) continue;
                var name = part ?? p.Name;
                if (p.Value.Type == JTokenType.Null) { if (!into.Contains(name)) into.Add(name); }
                else if (p.Value is JObject inner && !(v is System.Collections.IDictionary)) Look(inner, v, into, name);
            }
        }

        /// <summary>Dizideki boş öğe: sırası anlamlı dizide yerinde tamamlanır (göstergeler birbirine kaymasın), listede kaldırılır.</summary>
        public static void FillArrays(JObject save)
        {
            foreach (var t in save.Descendants().Where(t => t.Type == JTokenType.Null && t.Parent is JArray).ToList())
            {
                var at = (t.Parent.Parent as JProperty)?.Name;
                if (at == "Values") t.Replace(new JValue(80f)); else if (at == "DroppedToday") t.Replace(new JValue(0f)); else if (at == "Args") t.Replace(new JValue("")); else t.Remove();
            }
        }

        public static IEnumerable<string> Parts(GameState s) => (s.MendParts ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Boş çıkan bölümleri yedekten geri koyar; o günden beri kazanılanlar da kalır. Görevler ve cüzdan sunucunundur, bildirim izni bu cihazındır: alınmaz.</summary>
        public static void From(GameState s, GameState backup)
        {
            foreach (var part in Parts(s).ToList())
            {
                if (part == nameof(GameState.Wallet) && backup.Wallet?.Pending != null) Unpaid(backup, s);      // bakiyeyi sunucu söyler, ödemesi gönderilmemiş alışveriş ise yalnız kayıttadır
                var f = typeof(GameState).GetField(part); if (f == null || part == nameof(GameState.Tasks) || part == nameof(GameState.Wallet) || part == nameof(GameState.Push)) continue;
                var old = f.GetValue(backup); var now = f.GetValue(s); if (old == null) continue;
                if (old is XpSystem x) { if (x.TotalXp > (s.Xp?.TotalXp ?? 0)) s.Xp = x; continue; }
                if (old is Meta.DailyQuestState was && now is Meta.DailyQuestState today)
                {
                    if (today.Day > was.Day) continue;      // onarım beklerken yeni gün başladı: bugünün listesi kalır
                    if (today.Day == was.Day) { Add(today.Claimed, was.Claimed); was.ChestOpened |= today.ChestOpened; }      // bu arada alınan ödül yeniden alınamaz
                }
                if (old is HashSet<string> set) { if (now is HashSet<string> mine) set.UnionWith(mine); }
                else if (old is Inventory bag && now is Inventory held)
                {
                    foreach (var id in held.Owned) if (!bag.Owned.Contains(id)) bag.Owned.Add(id);
                    foreach (var c in held.Counts.ToList()) bag.Counts[c.Key] = Math.Max(bag.CountOf(c.Key), c.Value);
                    foreach (var e in held.Equipped.ToList()) bag.Equipped[e.Key] = e.Value;
                }
                f.SetValue(s, old);
            }
            s.MendParts = null;
        }

        /// <summary>
        /// İki cihazın kaydı karşılaştı: seçilen kayda ötekinde kazanılıp burada olmayanlar eklenir (eşya, koleksiyon, rozet, hediye, izlenen ipuçları).
        /// Yalnız çoğalan şeyler birleşir; hiçbir şey silinmez. <paramref name="intents"/>: bu cihazın daha gönderilmemiş "Yaptım"ları ve alışverişleri de taşınır
        /// (27 Aralık 2026 denetimi: eşit XP'li iki cihazda sonuncusu ötekinin alışverişini siliyor, çevrimdışı "Yaptım" ebeveyne ulaşmıyordu).
        /// </summary>
        public static void Carry(GameState from, GameState to, bool intents)
        {
            if (ReferenceEquals(from, to)) return;      // Unity'de (Mono/IL2CPP) sözlük gezilirken yazılınca durur; .NET 8 testinde görünmez
            to.Collection.UnionWith(from.Collection); to.Badges.UnionWith(from.Badges); to.SeenTips.UnionWith(from.SeenTips); to.SeenUnlocks.UnionWith(from.SeenUnlocks); to.VisitedRegions.UnionWith(from.VisitedRegions);
            Add(from.GiftedLevels, to.GiftedLevels);
            var had = new HashSet<string>(to.Inventory.Owned); Add(from.Inventory.Owned, to.Inventory.Owned);
            var sea = from.Story?.Voyage; var here = to.Story?.Voyage; if (sea?.Found != null && here?.Found != null) { Add(sea.Found, here.Found); here.Trips = Math.Max(Math.Max(here.Trips, sea.Trips), here.Found.Count); }      // Merak Dolabı
            if (from.DailyQuests != null && to.DailyQuests != null && from.DailyQuests.Day == to.DailyQuests.Day) { Add(from.DailyQuests.Claimed, to.DailyQuests.Claimed); to.DailyQuests.ChestOpened |= from.DailyQuests.ChestOpened; }      // aynı günün sandığı ikinci cihazda yeniden açılmaz
            foreach (var c in from.Inventory.Counts.ToList()) to.Inventory.Counts[c.Key] = Math.Max(to.Inventory.CountOf(c.Key), c.Value);
            foreach (var c in from.Counters.Totals.ToList()) to.Counters.SetMax(c.Key, c.Value);
            if (from.Gifts != null && to.Gifts != null) { Add(from.Gifts.Opened, to.Gifts.Opened); Add(from.Gifts.Told, to.Gifts.Told); Add(from.Gifts.Items, to.Gifts.Items); Add(from.Gifts.MailTold, to.Gifts.MailTold); if (intents) Add(from.Gifts.Unsaved, to.Gifts.Unsaved); }
            // ödemesi kesinleşmemiş alışveriş eşyasıyla birlikte taşınır: yoksa eşya öteki cihazda bedava kalıyordu. Sunucu aynı işlemi iki kez saymaz (28 Aralık 2026)
            Unpaid(from, to, had);
            if (!intents) return;
            foreach (var o in from.Tasks.Outbox)
            {
                if (to.Tasks.Outbox.Any(q => q.Key == o.Key && q.ClientUtcTicks >= o.ClientUtcTicks)) continue;
                to.Tasks.Outbox.RemoveAll(q => q.Key == o.Key); to.Tasks.Outbox.Add(o); to.Tasks.Reasons?.RemoveAll(q => q.Key == o.Key);      // eski kararın nedeni yeni kararla gitmez
                var mine = from.Tasks.Find(o.Key); var t = to.Tasks.Find(o.Key);
                if (t != null) { t.Status = o.To; if (mine != null) { t.DoneLocalTicks = mine.DoneLocalTicks; t.DeclineReason = mine.DeclineReason; t.Boosted |= mine.Boosted; } } else if (mine != null) to.Tasks.Tasks.Add(mine);
            }
            foreach (var r in from.Tasks.Reasons ?? new List<Tasks.ReasonChange>()) if ((to.Tasks.Reasons ?? (to.Tasks.Reasons = new List<Tasks.ReasonChange>())).All(q => q.Key != r.Key)) to.Tasks.Reasons.Add(r);
        }

        /// <summary>
        /// Ödemesi bekleyen alışverişler. <paramref name="had"/>: taşımadan önce hedefte olan kalıcı eşya; aynı eşya iki cihazda alındıysa ikinci ödeme
        /// gönderilmez (reddedilseydi ilk cihazda ödenmiş eşya da geri alınıyordu, 28 Aralık 2026).
        /// </summary>
        private static void Unpaid(GameState from, GameState to, HashSet<string> had = null)
        {
            foreach (var p in from.Wallet.Pending)
                if ((had == null || p.ItemId == null || !had.Contains(p.ItemId)) && to.Wallet.Pending.All(q => q.TxId != p.TxId)) to.Wallet.Pending.Add(p);
        }

        private static void Add<T>(List<T> from, List<T> to) { if (from != null && to != null) foreach (var x in from) if (!to.Contains(x)) to.Add(x); }

        /// <summary>
        /// Cihazdaki kayıt okunamıyorsa (bozuk ya da daha yeni sürümün kaydı) üstüne yazılmadan yanına kopyalanır; okunabildiği gün ve daha ilerideyse geri alınır.
        /// </summary>
        public static GameState Open(string main, string spare, Action<string> keep, Action drop)
        {
            var s = SaveCodec.Deserialize(main); var old = SaveCodec.Deserialize(spare);
            // saklanan kopya yeni sürümün kaydıysa üstüne bozuk bir kayıt yazılmaz (28 Aralık 2026)
            if (s == null && !string.IsNullOrWhiteSpace(main)) { if (old == null && (string.IsNullOrWhiteSpace(spare) || SaveCodec.Newer(main) || !SaveCodec.Newer(spare))) keep(main); return old; }
            if (old == null) return s;
            if (s != null && s.ChildId != old.ChildId) { drop(); return s; }
            if (s != null && (s.Xp?.TotalXp ?? 0) >= (old.Xp?.TotalXp ?? 0))
            {
                if (s.IsComplete() && old.IsComplete()) Carry(old, s, false);      // saklanan kayıtta olup burada olmayan eşya kaybolmasın
                drop(); return s;
            }
            // kopya burada silinmez: ana kayda gerçekten yazıldıysa sonraki açılışta ana kayıt en az onun kadar ileridedir ve o zaman silinir
            if (s != null && s.IsComplete() && old.IsComplete()) Carry(s, old, true); return old;
        }

        /// <summary>
        /// Açılışta (her kayıtta): balık gibi türlerin sayacı koleksiyonla aynı olur; rozet listesi boş çıkmışsa sayaçların hak ettiği rozetler XP vermeden geri konur
        /// (yoksa ilk etkinlikte hepsi yeniden kazanılıp ikinci kez XP veriyordu).
        /// </summary>
        public static void Settle(GameState s, Data.GameData data)
        {
            foreach (var g in data.Collection.Where(e => s.Collection.Contains(e.Id)).GroupBy(e => e.Category)) s.Counters.SetMax(g.Key + "_species", g.Count());
            if (Parts(s).Contains(nameof(GameState.Badges))) Meta.Badges.Evaluate(data.Badges, s.Counters, s.Badges);
        }
    }

    /// <summary>
    /// Telefon değişince ilerleme kaybolmasın (M4): girişten sonra, ilk senkrondan ÖNCE sunucudaki yedeğe bakılır.
    /// Böylece yeni cihazdaki boş kayıt sunucudaki yedeğin üstüne yazılmaz.
    /// </summary>
    public static class SaveRestore
    {
        /// <summary>Sunucu yedeği yerelin yerine geçmeli mi? (yerel bilgiler giriş anındaki haliyle verilir)</summary>
        /// <summary>Saat farkı payı: bundan ileri tarihli kayıt zamanına güvenilmez (cihaz saati ileri alınmış olabilir).</summary>
        public static readonly TimeSpan ClockSlack = TimeSpan.FromMinutes(10);

        public static bool PreferRemote(GameState remote, string childId, bool localHasPet, long localSavedUtcTicks,
            long nowUtcTicks = 0, long localTotalXp = -1)
        {
            if (remote == null || remote.ChildId != childId || !remote.HasPet) return false;
            if (!localHasPet) return true;                                // yeni cihaz / boş kayıt
            if (nowUtcTicks > 0)
            {
                // Kayıt zamanı cihaz saatinden gelir: ileri tarihli zaman (saat ileri alınmış) tek başına kazanamaz,
                // o durumda daha çok ilerlemiş (XP) kayıt seçilir.
                var limit = nowUtcTicks + ClockSlack.Ticks;
                if (remote.LastSavedUtcTicks > limit || localSavedUtcTicks > limit)
                    return localTotalXp >= 0 && remote.Xp != null && remote.Xp.TotalXp > localTotalXp;
            }
            return remote.LastSavedUtcTicks > localSavedUtcTicks;          // başka cihazda daha yeni oynanmış
        }

        public static async Task<RemoteRestoreResult> CheckAsync(ISaveService save, string childId, bool localHasPet,
            long localSavedUtcTicks, CancellationToken ct = default, long nowUtcTicks = 0, long localTotalXp = -1, bool localHealed = false)
        {
            string json;
            try { json = await save.LoadRemoteAsync(ct); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return new RemoteRestoreResult(); }
            var remote = SaveCodec.Deserialize(json);
            var hasJson = !string.IsNullOrWhiteSpace(json) && json.Trim() != "null";
            // Eksik alanlı yedek (bozuk): ne alınır ne üstüne yazılır; içinde çocuk kimliği yoksa boş sayılır
            if (remote != null && !remote.IsComplete())
            {
                var meaningful = !string.IsNullOrEmpty(remote.ChildId);
                return new RemoteRestoreResult { Reached = true, Unreadable = meaningful };
            }
            var adopt = PreferRemote(remote, childId, localHasPet, localSavedUtcTicks, nowUtcTicks, localTotalXp);
            // Sunucu zamanı biliniyorsa cihaz saatine bakılmaz: yedek bu cihazın en son gördüğüyse yerel kayıt güncel;
            // arada başka cihaz yazdıysa daha çok ilerlemiş olan alınır (eşitse sunucudaki).
            // Bu cihaz sunucu zamanını hiç görmediyse daha çok ilerlemiş olan alınır (cihaz saatine bakılmaz).
            var clock = save as ISaveServerClock;
            if (remote != null && remote.HasPet && localHasPet && remote.ChildId == childId && clock?.RemoteUpdatedAt != null
                && localTotalXp >= 0 && remote.Xp != null)
            {
                var seen = clock.SeenFor(childId);
                // yedek bu cihazın gördüğü olsa da XP'si yerelden ilerideyse cihazdaki kayıt yazılamamıştır (dolu depolama): yedek alınır
                if (seen != null) adopt = remote.Xp.TotalXp > localTotalXp || clock.RemoteUpdatedAt != seen && remote.Xp.TotalXp == localTotalXp;
                else if (remote.Xp.TotalXp != localTotalXp) adopt = remote.Xp.TotalXp > localTotalXp;
                // hiç görülmemiş ve XP eşit: eski kural (kayıt zamanı, ileri tarih payıyla) karar verir
            }
            return new RemoteRestoreResult
            {
                Reached = true,
                Unreadable = remote == null && hasJson,   // "yedek yok" ile "okunamadı" ayrı
                Adopt = adopt ? remote : null,
                AdoptedUpdatedAt = adopt ? clock?.RemoteUpdatedAt : null,
                Mend = !adopt && localHealed && remote != null && remote.HasPet && remote.ChildId == childId ? remote : null,
            };
        }
    }
}
