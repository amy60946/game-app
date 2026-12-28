using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pofi.Logic.Data;
using Pofi.Logic.Economy;
using Pofi.Logic.Progression;
using Pofi.Logic.Services;
using Pofi.Logic.Tasks;

namespace Pofi.Logic.State
{
    public sealed class SyncReport
    {
        public bool Offline;
        public List<TaskEvent> TaskEvents = new List<TaskEvent>();
        public int CoinsEarned;
        public int StreakBonusXp;
        public List<PendingSpend> RejectedSpends = new List<PendingSpend>();
        public List<RealTaskReward> RealTaskRewards = new List<RealTaskReward>();   // onaylı gerçek görevin XP'si + beceri yıldızı (Ö2)
        public int RealTaskXp;
        public bool RealTaskGoalReached;
        public int SelfStarted;            // hatırlatmadan önce yapılıp onaylanan görev sayısı (Y5)   // görünmez günlük pay doldu: "bugünkü yıldız hedefine ulaştın" (M7)
        public int SunStonesEarned;      // bu senkronda yeni gelen Güneş Taşı (Ö1)
        public Progression.LevelUp LevelUp;   // görev XP'siyle seviye atlandıysa (kutlama)
        public string AgeBand;                // sunucunun bugünkü yaş grubu (child_me; null = bilinmiyor)
        public List<Rewards.RewardEvent> RewardEvents = new List<Rewards.RewardEvent>();   // verilen / bekleyecek gerçek ödüller (Ö7)
        /// <summary>Kayıt sunucuya yedeklenemedi (None değilse); yerel kayıt durur, sonraki senkronda yeniden denenir.</summary>
        public ServiceError BackupError;
        /// <summary>Kayıt sunucunun kabul ettiği boyutu aşıyor (yedek gönderilmedi).</summary>
        public bool BackupTooLarge;
        /// <summary>Sunucudaki yedek bu sürümde okunamıyor: yedek yazılmadı, harcamalar bekletildi (oyun güncellenmeli).</summary>
        public bool BackupLocked;
    }

    /// <summary>
    /// Senkron (FR-TASK-7, kabul ölçütü 6): açılışta, ön plana gelince ve aralıkla çağrılır.
    /// Sıra: (1) görev niyetlerini gönder, (2) bekleyen harcamaları gönder, (3) görevleri çek ve birleştir,
    /// (4) bakiyeyi sunucudan al (sunucu esastır), (4b) gerçek ödülleri al, (5) kaydı sunucuya yedekle. Ağ yoksa yerel durum bozulmaz.
    /// </summary>
    public sealed class SyncCoordinator
    {
        private readonly ITaskService _tasks;
        private readonly IWalletService _wallet;
        private readonly ISaveService _save;
        private readonly GameData _data;
        private Progression.LevelTable _levels;
        /// <summary>Seviye tablosu (yaş grubuna göre; oyun girişte kendi tablosunu verir).</summary>
        public Progression.LevelTable Levels { get => _levels; set { if (value != null) _levels = value; } }
        private readonly Rewards.IRewardService _rewards;

        /// <summary>Sunucuda bu sürümün okuyamadığı bir yedek var (daha yeni sürüm ya da bozuk): üstüne yazılmaz.</summary>
        public bool BackupLocked { get; set; }

        /// <summary>Sunucunun kabul ettiği en büyük kayıt (ortak game_save_put sınırı).</summary>
        public const int MaxSaveBytes = 262144;

        /// <summary>Görevler en çok bu kadar gün geriden çekilir (sunucu en çok 31 günlük aralık kabul eder; ileriye 7 gün).</summary>
        public const int MaxBackDays = 21;

        public SyncCoordinator(ITaskService tasks, IWalletService wallet, ISaveService save, GameData data, Rewards.IRewardService rewards = null)
        {
            _tasks = tasks; _wallet = wallet; _save = save; _data = data; _rewards = rewards;
            _levels = new Progression.LevelTable(data.Levels);
        }

        /// <summary>Yerel saat: eşitleme gece yarısını aşarsa ödül yeni günün sayacına yazılsın (verilmezse başlangıç anı kullanılır).</summary>
        public Func<DateTime> Clock;

        public async Task<SyncReport> SyncAsync(GameState s, DateTime local, DateTime nowUtc, CancellationToken ct = default)
        {
            var report = new SyncReport();
            try
            {
                // 1) Görev niyetleri
                foreach (var change in s.Tasks.Outbox.ToList())
                {
                    var err = await _tasks.SetStatusAsync(change.Key, change.To, ct);
                    // Oturum süresi dolmuşsa (401) niyet silinmez: ağ yokmuş gibi bekler, oturum yenilenince gider
                    if (err == ServiceError.Network || err == ServiceError.Unauthorized) { report.Offline = true; return report; }
                    s.Tasks.Acknowledge(change); // kabul ya da kalıcı ret: tekrar gönderme; birleştirme düzeltir
                }

                // 1b) "Yapamam" nedenleri: durum sunucuya gittikten SONRA (ortak child_set_decline_reason yalnız 'declined' kaydına yazar)
                foreach (var rc in s.Tasks.ReasonsToSend())
                {
                    var err = await _tasks.SetDeclineReasonAsync(rc.Key, rc.Reason, ct);
                    if (err == ServiceError.Network || err == ServiceError.Unauthorized) { report.Offline = true; return report; }
                    s.Tasks.DropReason(rc);   // yazıldı ya da kalıcı ret (kayıt artık "Yapamam" değil, eski sunucu): yeniden denenmez
                }

                // 2) Bekleyen harcamalar. Sunucu seviye kilidini kayıttaki XP'den denetler: önce kayıt yedeklenir
                //    (yeni seviyede açılan eşya, eski yedek yüzünden reddedilmesin).
                //    Ön yedek gitmezse harcamalar gönderilmez, kuyrukta bekler (seviye kilidi eski yedekten yanlış ret vermesin).
                report.BackupLocked = BackupLocked;
                var sendSpends = !BackupLocked;
                var spends = s.Wallet.Pending.ToList();   // yedekten ÖNCE: yedek sürerken alınan eşya, yedeğe girmemiş seviyeyle denetlenmesin; sonraki turda gider
                if (sendSpends && spends.Count > 0)
                {
                    var pre = await Backup(s, nowUtc, report, ct);
                    if (pre == ServiceError.Network || pre == ServiceError.Unauthorized) { report.Offline = true; return report; }
                    if (pre != ServiceError.None) sendSpends = false;
                }
                if (sendSpends) foreach (var p in spends)
                {
                    var r = await _wallet.SpendAsync(p.TxId, p.ItemId, p.Quantity, ct);
                    // 401: satın alma geri alınmaz (eşya kaybolmasın); oturum yenilenince tekrar denenir
                    if (r.Error == ServiceError.Network || r.Error == ServiceError.Unauthorized) { report.Offline = true; return report; }
                    if (r.Error == ServiceError.None) s.Wallet.Acknowledge(p.TxId, r.Balance);
                    else
                    {
                        var back = s.Wallet.Reject(p.TxId, r.Balance);
                        var item = _data.Item(back.ItemId);
                        // Ebeveyn hediyesiyle de gelmiş kalıcı eşya geri alınmaz (yalnız satın alınan adet düşer)
                        var gifted = item != null && !item.IsConsumable && (s.Gifts?.Items?.Contains(item.Id) ?? false);
                        if (item != null && !gifted)
                        {
                            s.Inventory.Remove(item, back.Quantity);
                            if (!item.IsConsumable) s.Home?.RemoveAll(h => h.ItemId == item.Id);   // evde yerleştirildiyse oradan da kalkar
                        }
                        report.RejectedSpends.Add(back);
                    }
                }

                // 3) Görevler: son başarılı senkronun bir gün öncesinden (en çok 21 gün geri, en az dün) bir hafta sonrasına.
                //    Uzun aradan sonra onaylanan görevin XP'si ve yıldızı kaybolmasın; aynı görev iki kez ödüllenmez (RewardedKeys).
                var fromDay = FetchFrom(s.LastSyncUtcTicks, local, nowUtc, s.Tasks.Tasks);
                var usual = local.Date.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var from = fromDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var to = local.Date.AddDays(7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var server = await _tasks.FetchAsync(from, to, ct);
                var events = s.Tasks.Merge(server);
                // Geniş aralıktan gelen eski günler: yalnız henüz ödüllenmemiş onaylar haber olur (eski ret/yeni görev yeniden duyurulmaz)
                events.RemoveAll(e => e.Task != null && string.CompareOrdinal(e.Task.Date ?? "", usual) < 0
                                      && !(e.Kind == TaskEventKind.Approved && !s.Skills.RewardedKeys.Contains(e.Task.Key)));
                events.RemoveAll(e => e.Kind == TaskEventKind.Approved && e.Task != null && s.Skills.RewardedKeys.Contains(e.Task.Key));
                report.TaskEvents = events;
                var xpBefore = s.Xp.TotalXp;
                if (Clock != null && Clock() > local) local = Clock();      // yanıt gece yarısından sonra geldiyse ödül yeni günün sayacına yazılır
                foreach (var ev in report.TaskEvents.Where(e => e.Kind == TaskEventKind.Approved))
                {
                    var reward = RealTaskRewards.Apply(s.Skills, ev.Task);
                    if (reward == null) continue;
                    var bonus = s.Streak.Record(local);
                    if (bonus > 0) report.StreakBonusXp += s.Xp.Add(bonus, XpSource.TaskStreak, local, int.MaxValue).Granted;
                    var g = s.Xp.AddRealTask(reward.Xp, local);
                    report.RealTaskXp += g.Granted;
                    if (g.CapReached) report.RealTaskGoalReached = true;
                    if (reward.SelfStarted) report.SelfStarted++;
                    report.RealTaskRewards.Add(reward);
                }
                report.LevelUp = _levels.Check(s.Xp, xpBefore);
                if (report.LevelUp != null) report.LevelUp.Gifts = LevelGifts.Claim(s, _data, report.LevelUp);   // hediye XP ile aynı kayıtta: kutlama ertelenip oyun kapansa da kaybolmaz
                TaskBoosts.RecordOutcomes(s.Boosts ?? (s.Boosts = new BoostState()), s.Tasks.Tasks, local);

                // 4) Bakiye ve Güneş Taşı (sunucu esastır)
                var changes = s.Wallet.Changes;
                var balances = await _wallet.GetBalancesAsync(ct);
                if (s.Wallet.Changes != changes) balances = await _wallet.GetBalancesAsync(ct);      // beklerken hoş geldin incisi geldi: eski bakiye onu geri alıp sonra yeniden kutlatırdı
                report.CoinsEarned = s.Wallet.ApplyServerSnapshot(balances.Coins, Array.Empty<string>());
                report.SunStonesEarned = Island.SunStoneBook.ApplyServerTotal(s.SunStones, balances.SunStones);
                (s.Rewards ?? (s.Rewards = new Rewards.RewardBook())).SetSpendable(balances.SunStonesSpendable);   // üst sayaç (Moyo Oyun 4, karar A)
                report.AgeBand = balances.AgeBand;   // yaş grubu her eşitlemede sunucudan (doğum günü / ebeveyn değişikliği)

                // 4b) Gerçek ödüller (Güneş Taşı): liste, istekler, harcanabilir taş, taş düşürmeler
                // Ödül listesi alınamazsa (sunucu hatası, bozuk yanıt) senkronun geri kalanı ve yedek etkilenmez.
                if (_rewards != null)
                {
                    try
                    {
                        var snap = await _rewards.GetAsync(ct);
                        if (snap != null)
                        {
                            s.Rewards = s.Rewards ?? new Rewards.RewardBook();
                            report.RewardEvents = s.Rewards.Apply(snap);
                        }
                    }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
                    catch (Newtonsoft.Json.JsonException) { }
                }

                // 5) Yedek. Başarı zamanı yalnız yedek gerçekten yazılınca ilerler.
                if (!BackupLocked)
                {
                    // Zaman yalnız yedek yazıldıktan sonra ilerler (beklerken yerel kayda ileri tarih düşmez).
                    // Yedekteki eski zaman sorun değil: yeni cihaz biraz daha geniş aralık çeker, ödül çift verilmez.
                    var saved = await Backup(s, nowUtc, report, ct, stampSync: true);
                    if (saved == ServiceError.None) s.LastSyncUtcTicks = nowUtc.Ticks;
                }
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                report.Offline = true;
            }
            return report;
        }

        /// <summary>Kaydı sunucuya yedekler; sonucu rapora yazar. Sınırı aşan kayıt hiç gönderilmez.</summary>
        private async Task<ServiceError> Backup(GameState s, DateTime nowUtc, SyncReport report, CancellationToken ct, bool stampSync = false)
        {
            // Yedeğe bu senkronun zamanı yazılır (yeni cihaz doğru aralığı çeker); canlı kayıtta zaman yedek gidince ilerler
            var prev = s.LastSyncUtcTicks;
            string Copy()
            {
                // bildirim anahtarı ve izin geçmişi bu cihazındır: yedeğe girmez
                var push = s.Push; if (stampSync) s.LastSyncUtcTicks = nowUtc.Ticks; s.Push = new App.ChildPushState();
                try { return SaveCodec.Serialize(s, nowUtc); }
                finally { s.LastSyncUtcTicks = prev; s.Push = push; }
            }
            var json = Copy();
            if (_save is ISaveServerClock clock)
                clock.MergeConflict = theirs =>
                {
                    var other = SaveCodec.Deserialize(theirs);
                    if (other == null || !other.IsComplete()) { BackupLocked = report.BackupLocked = true; return null; }      // daha yeni sürümün kaydı: üstüne yazılmaz
                    SaveMend.Carry(other, s, false); return Copy();
                };
            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaxSaveBytes)
            {
                report.BackupTooLarge = true;
                return report.BackupError = ServiceError.Rejected;
            }
            var unsaved = s.Gifts?.Unsaved?.ToList();   // bu yedeğe giren açılmış hediyeler
            var r = await _save.SaveRemoteAsync(json, ct);
            report.BackupError = r;
            if (r == ServiceError.None && unsaved != null) foreach (var id in unsaved) s.Gifts.Unsaved.Remove(id);   // artık sunucuda kapatılabilir
            return r;
        }

        /// <summary>Görev çekme aralığının başı: son başarılı senkron gününden bir gün önce; en az dün, en çok 21 gün geri.</summary>
        /// <remarks>Ebeveyninin yanıtını bekleyen "Yaptım" hangi gündeyse o gün de sorulur: pazartesi yapılıp çarşamba onaylanan maceranın XP'si ve yıldızı kaçıyordu (27 Aralık 2026).</remarks>
        public static DateTime FetchFrom(long lastSyncUtcTicks, DateTime local, DateTime nowUtc, IEnumerable<ChildTask> known)
        {
            var from = FetchFrom(lastSyncUtcTicks, local, nowUtc); var floor = local.Date.AddDays(-MaxBackDays);
            foreach (var t in known)
                if (t.Status == ChildTaskStatus.ChildDone && DateTime.TryParseExact(t.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d >= floor && d < from) from = d;
            return from;
        }

        public static DateTime FetchFrom(long lastSyncUtcTicks, DateTime local, DateTime nowUtc)
        {
            var usual = local.Date.AddDays(-1);
            if (lastSyncUtcTicks <= 0 || lastSyncUtcTicks > nowUtc.Ticks) return usual;
            var floor = local.Date.AddDays(-MaxBackDays);
            var age = nowUtc - new DateTime(lastSyncUtcTicks);
            if (age > TimeSpan.FromDays(MaxBackDays)) return floor;
            var from = (local - age).Date.AddDays(-1);   // son senkronun yerel günü − 1
            if (from < floor) from = floor;
            return from < usual ? from : usual;
        }
    }
}
