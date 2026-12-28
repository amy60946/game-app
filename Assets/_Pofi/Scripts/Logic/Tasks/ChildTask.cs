using System;

namespace Pofi.Logic.Tasks
{
    /// <summary>Sunucudaki durumlar (FR-TASK-2). "Missed" sunucuda tutulmaz; süre geçince istemci hesaplar.</summary>
    public enum ChildTaskStatus { Assigned, ChildDone, Approved, DeclinedByChild, RejectedByParent }

    public enum Recurrence { Once, Daily, Weekly, Monthly }

    /// <summary>
    /// Çocuğa görünen bir görev örneği. Tekrarlayan görevlerin her günü ayrı örnektir: Key = görevKimliği|tarih.
    /// </summary>
    [Serializable]
    public sealed class ChildTask
    {
        public string TaskId;
        public string Date;            // yyyy-MM-dd (yerel)
        public string Title;
        public string Description;
        public int RewardCoins;
        public Recurrence Recurrence;
        public long DueLocalTicks;     // bu saatten sonra "kaçırıldı" (varsayılan: günün sonu)
        public ChildTaskStatus Status;
        public string ParentNote;      // ret/onay/tekrar deneme notu
        public bool Retry;             // ebeveyn "Tekrar dene" dedi (sunucu 'retry'; ortak 20261027130000): görev Atandı gibi açık, kartta not
        public string Skill;           // sunucudaki beceri metni (ParentApp etiketi; SkillCatalog eşler)
        public string Difficulty;      // "easy" | "medium" | "hard" (XP ve Güneş Taşı buna göre)
        public string Reminder;        // ebeveynin hatırlatma saati "HH:MM" (null: yok) — Y5
        public long DoneLocalTicks;    // çocuğun "Yaptım" dediği yerel an (yalnız cihazda; Y5 "kendiliğinden yaptı")
        public bool Boosted;           // 2× XP teklifini kabul etti (Y2; yalnız cihazda)
        public string DeclineReason;   // "Yapamam" nedeni (DeclineReasons; yalnız cihazda tutulur, sunucuya TaskBoard.Reasons kuyruğuyla gider)
        // rutin (uzmanın/ebeveynin rutin paketi; ortak 20261028210000_child_tasks_routine): aynı RoutineId'li adımlar tek kartta
        public string RoutineId;
        public string RoutineTitle;
        public string RoutineIcon;
        public int RoutinePosition = -1;   // -1: sıra yok
        // macerayı veren ebeveyn (Moyo Oyun 10; ortak veritabani.md 47, akislar.md 3): Moyo'daki adı ve Okti avatarı
        // (durumlar.md §6a). Bilinmiyorsa / eski sunucuda null: kart "Ailenden" der.
        public string FromName;
        public string FromAvatar;

        /// <summary>Kartın kurdelesindeki ad: ebeveynin adı (en çok 12 harf, uzunsa "…"); yoksa null.</summary>
        public string FromLabel
        {
            get
            {
                var n = FromName?.Trim();
                if (string.IsNullOrEmpty(n)) return null;
                return n.Length <= 12 ? n : n.Substring(0, 11).TrimEnd() + "…";
            }
        }

        public string Key => TaskId + "|" + Date;

        public bool IsFinal => Status == ChildTaskStatus.Approved || Status == ChildTaskStatus.RejectedByParent;

        /// <summary>Atanmış ama süresi geçmiş: nazikçe "kaçırıldı" gösterilir, ceza yok (FR-TASK-3).</summary>
        public bool IsMissed(DateTime local) => Status == ChildTaskStatus.Assigned && local.Ticks > DueLocalTicks;

        /// <summary>İleri bir günün macerası: günü gelene kadar panoda görünmez, haberi de verilmez.</summary>
        public bool IsLater(DateTime local) => string.CompareOrdinal(Date, local.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) > 0;
    }

    public enum ChangeResult { Ok, NotAllowed, Missed, AlreadyFinal }

    /// <summary>Çocuğun yapabileceği durum geçişleri.</summary>
    public static class TaskRules
    {
        /// <summary>
        /// Assigned → ChildDone ("Yaptım") / DeclinedByChild ("Yapamam").
        /// ChildDone ya da DeclinedByChild → Assigned (geri al), ebeveyn karar vermeden önce.
        /// </summary>
        public static ChangeResult CanChange(ChildTask t, ChildTaskStatus to, DateTime local)
        {
            if (t.IsFinal) return ChangeResult.AlreadyFinal;
            switch (t.Status)
            {
                case ChildTaskStatus.Assigned:
                    if (to != ChildTaskStatus.ChildDone && to != ChildTaskStatus.DeclinedByChild) return ChangeResult.NotAllowed;
                    return t.IsMissed(local) ? ChangeResult.Missed : ChangeResult.Ok;
                case ChildTaskStatus.ChildDone:
                case ChildTaskStatus.DeclinedByChild:
                    if (to != ChildTaskStatus.Assigned) return ChangeResult.NotAllowed;
                    // süresi geçmiş maceranın "Yaptım"ı geri alınırsa bir daha işaretlenemez, çocuğun emeği kaybolurdu (pano gece yarısını açık geçerse)
                    return local.Ticks > t.DueLocalTicks ? ChangeResult.Missed : ChangeResult.Ok;
                default:
                    return ChangeResult.NotAllowed;
            }
        }
    }
}
