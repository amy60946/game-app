using System;
using System.Threading;
using System.Threading.Tasks;
using Pofi.Logic.Services;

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
            long localSavedUtcTicks, CancellationToken ct = default, long nowUtcTicks = 0, long localTotalXp = -1)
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
                if (seen != null) adopt = clock.RemoteUpdatedAt != seen && remote.Xp.TotalXp >= localTotalXp;
                else if (remote.Xp.TotalXp != localTotalXp) adopt = remote.Xp.TotalXp > localTotalXp;
                // hiç görülmemiş ve XP eşit: eski kural (kayıt zamanı, ileri tarih payıyla) karar verir
            }
            return new RemoteRestoreResult
            {
                Reached = true,
                Unreadable = remote == null && hasJson,   // "yedek yok" ile "okunamadı" ayrı
                Adopt = adopt ? remote : null,
                AdoptedUpdatedAt = adopt ? clock?.RemoteUpdatedAt : null,
            };
        }
    }
}
