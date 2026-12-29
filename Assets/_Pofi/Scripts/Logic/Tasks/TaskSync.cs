using System;
using System.Collections.Generic;
using System.Linq;

namespace Pofi.Logic.Tasks
{
    [Serializable]
    public sealed class OutboxChange
    {
        public string Key;
        public ChildTaskStatus To;
        public long ClientUtcTicks;
    }

    /// <summary>
    /// "Yapamam" nedeni (ortak rapor.md Karar 12, veritabani.md completions.decline_reason; kullanıcı 2 Aralık 2026: "şimdi başla").
    /// Çocuk "Yapamam" dedikten sonra tek dokunuşla seçer, geçebilir (geçilirse neden boş kalır). Değerler sunucudakiyle aynı.
    /// </summary>
    public static class DeclineReasons
    {
        public const string Hard = "hard", NoTime = "no_time", DidNotWant = "did_not_want", Other = "other";
        public static readonly string[] All = { Hard, NoTime, DidNotWant, Other };
        public static bool Valid(string reason) => reason != null && Array.IndexOf(All, reason) >= 0;
    }

    /// <summary>Sunucuya gidecek "Yapamam" nedeni (durum gittikten sonra gönderilir).</summary>
    [Serializable]
    public sealed class ReasonChange
    {
        public string Key;
        public string Reason;
    }

    public enum TaskEventKind { NewTask, Approved, Rejected, Removed, Retry }

    /// <summary>Senkron sonrası olaylar: oyun içi rozet + pet'ten sesli bildirim + onay sahnesi (FR-TASK-4/5).</summary>
    public sealed class TaskEvent
    {
        public TaskEventKind Kind;
        public ChildTask Task;
    }

    /// <summary>
    /// Görevlerin yerel önbelleği ve çevrimdışı kuyruğu (FR-TASK-7). Çocuğun işaretlemesi hemen ekranda görünür,
    /// kuyrukta bekler ve ağ gelince gönderilir. Sunucu nihai karar verdiyse (onay/ret) kuyruktaki değişiklik düşer.
    /// </summary>
    [Serializable]
    public sealed class TaskBoard
    {
        public List<ChildTask> Tasks = new List<ChildTask>();
        public List<OutboxChange> Outbox = new List<OutboxChange>();
        public List<ReasonChange> Reasons = new List<ReasonChange>();   // bekleyen "Yapamam" nedenleri (durumdan SONRA gönderilir)

        public ChildTask Find(string key) => Tasks.FirstOrDefault(t => t.Key == key);

        /// <summary>Çocuk "Yaptım" / "Yapamam" / "Geri al" dedi.</summary>
        public ChangeResult Mark(string key, ChildTaskStatus to, DateTime local, DateTime nowUtc)
        {
            var t = Find(key);
            if (t == null) return ChangeResult.NotAllowed;
            var r = TaskRules.CanChange(t, to, local);
            if (r != ChangeResult.Ok) return r;
            t.Status = to;
            if (to == ChildTaskStatus.ChildDone) t.DoneLocalTicks = local.Ticks;
            else if (to == ChildTaskStatus.Assigned) t.DoneLocalTicks = 0;
            if (to != ChildTaskStatus.Assigned) t.Retry = false;   // yeniden "Yaptım"/"Yapamam": ebeveynin tekrar isteği karşılandı
            t.DeclineReason = null;                                // her yeni "Yapamam" için neden yeniden sorulur; geri alınınca düşer
            DropReason(key);
            Outbox.RemoveAll(o => o.Key == key); // aynı görev için yalnızca son niyet gönderilir
            Outbox.Add(new OutboxChange { Key = key, To = to, ClientUtcTicks = nowUtc.Ticks });
            return ChangeResult.Ok;
        }

        /// <summary>
        /// Çocuk "Yapamam" nedenini seçti. Yalnız o an "Yapamam" durumundaki göreve yazılır; neden değişirse kuyruktaki satır güncellenir.
        /// </summary>
        public bool SetDeclineReason(string key, string reason)
        {
            var t = Find(key);
            if (t == null || t.Status != ChildTaskStatus.DeclinedByChild || !DeclineReasons.Valid(reason)) return false;
            t.DeclineReason = reason;
            DropReason(key);
            (Reasons ?? (Reasons = new List<ReasonChange>())).Add(new ReasonChange { Key = key, Reason = reason });
            return true;
        }

        /// <summary>Neden sunucuya gitti (ya da kalıcı olarak reddedildi).</summary>
        public void DropReason(string key) => Reasons?.RemoveAll(r => r.Key == key);

        /// <summary>Yalnız gönderilen satırı kaldırır: istek sürerken çocuk nedeni değiştirdiyse yenisi kuyrukta kalır.</summary>
        public void DropReason(ReasonChange sent) => Reasons?.Remove(sent);

        /// <summary>Şimdi gönderilebilecek nedenler: durumu sunucuya gitmiş (kuyrukta beklemeyen) "Yapamam"lar.</summary>
        public List<ReasonChange> ReasonsToSend() =>
            (Reasons ?? (Reasons = new List<ReasonChange>())).Where(r => Outbox.All(o => o.Key != r.Key)).ToList();

        public bool IsUnsent(string key) => Outbox.Any(o => o.Key == key);

        /// <summary>Mark her niyet için yeni nesne oluşturur. Yalnız gönderilen nesneyi kaldır.</summary>
        public void Acknowledge(OutboxChange sent) => Outbox.Remove(sent);

        /// <summary>
        /// Sunucudan gelen listeyle birleştir. Kural: nihai durum (Approved/RejectedByParent) her zaman sunucudan gelir;
        /// nihai olmayan durumlarda kuyrukta bekleyen çocuk niyeti korunur.
        /// </summary>
        public List<TaskEvent> Merge(IEnumerable<ChildTask> server)
        {
            var events = new List<TaskEvent>();
            // aynı macera listede iki kez gelirse (ya da eski kayıtta iki kez duruyorsa) eşitleme durmaz, sonuncusu geçerlidir: aksi hâlde yeni macera
            // ve onay bir daha hiç gelmezdi (zorlama denemesi, 26 Aralık 2026)
            var incoming = Unique(server);
            var old = Unique(Tasks).ToDictionary(t => t.Key);
            var merged = new List<ChildTask>();
            foreach (var s in incoming)
            {
                old.TryGetValue(s.Key, out var local);
                if (local != null) { s.DoneLocalTicks = local.DoneLocalTicks; s.Boosted = local.Boosted; s.DeclineReason = local.DeclineReason; }   // yalnız cihazdaki alanlar
                var pending = Outbox.FirstOrDefault(o => o.Key == s.Key);
                if (s.IsFinal)
                {
                    if (pending != null) Outbox.Remove(pending);
                    if (local == null || local.Status != s.Status)
                        events.Add(new TaskEvent { Kind = s.Status == ChildTaskStatus.Approved ? TaskEventKind.Approved : TaskEventKind.Rejected, Task = s });
                }
                else if (pending != null)
                {
                    s.Status = pending.To;
                    s.Retry = local != null && local.Retry && pending.To == ChildTaskStatus.Assigned;   // çocuğun son niyeti geçerli
                }
                if (s.Retry && pending == null && (local == null || !local.Retry))
                    events.Add(new TaskEvent { Kind = TaskEventKind.Retry, Task = s });   // ebeveyn "Tekrar dene" dedi
                else if (local == null && !s.IsFinal) events.Add(new TaskEvent { Kind = TaskEventKind.NewTask, Task = s });
                if (s.Status != ChildTaskStatus.DeclinedByChild) { s.DeclineReason = null; DropReason(s.Key); }   // artık "Yapamam" değil: neden gönderilmez
                merged.Add(s);
            }
            foreach (var gone in old.Values.Where(o => incoming.All(s => s.Key != o.Key)))
            {
                events.Add(new TaskEvent { Kind = TaskEventKind.Removed, Task = gone });
                Outbox.RemoveAll(o => o.Key == gone.Key);
                DropReason(gone.Key);
            }
            Tasks = merged;
            return events;
        }

        private static List<ChildTask> Unique(IEnumerable<ChildTask> list) => list.Where(t => t != null).GroupBy(t => t.Key).Select(g => g.Last()).ToList();

        /// <summary>Panoda gösterim sırası: yapılacaklar, bekleyenler, sonuçlananlar.</summary>
        public IEnumerable<ChildTask> ForDisplay(DateTime local) =>
            Tasks.OrderBy(t => t.IsMissed(local) ? 3 : t.Status == ChildTaskStatus.Assigned ? 0 : t.Status == ChildTaskStatus.ChildDone ? 1 : 2)
                 .ThenBy(t => t.DueLocalTicks);
    }
}
