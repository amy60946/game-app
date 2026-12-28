using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Pofi.Logic.Rewards;
using Pofi.Logic.Tasks;

namespace Pofi.Tests
{
    /// <summary>29 Aralık 2026 gece turunun bulguları: aynı hata geri gelmesin.</summary>
    public class NightRoundTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 28, 20, 0, 0);

        private static ChildTask Task(ChildTaskStatus s) => new ChildTask { TaskId = "a", Date = "2026-12-28", Status = s, DueLocalTicks = new DateTime(2026, 12, 28, 23, 59, 59).Ticks };

        [Test]
        public void Gunu_gecen_maceranin_yaptimi_geri_alinamaz()
        {
            Assert.AreEqual(ChangeResult.Ok, TaskRules.CanChange(Task(ChildTaskStatus.ChildDone), ChildTaskStatus.Assigned, Day));
            Assert.AreEqual(ChangeResult.Missed, TaskRules.CanChange(Task(ChildTaskStatus.ChildDone), ChildTaskStatus.Assigned, Day.AddHours(5)));
            Assert.AreEqual(ChangeResult.Missed, TaskRules.CanChange(Task(ChildTaskStatus.DeclinedByChild), ChildTaskStatus.Assigned, Day.AddHours(5)), "2× teklifi de gece yarısından sonra açmaz");
            Assert.AreEqual(ChangeResult.NotAllowed, TaskRules.CanChange(Task(ChildTaskStatus.ChildDone), ChildTaskStatus.DeclinedByChild, Day));
        }

        [Test]
        public void Yolda_olan_eski_esitleme_yeni_odul_istegini_silmez()
        {
            var book = new RewardBook(); book.Apply(new RewardsSnapshot { Spendable = 5 });
            book.Sent("q1", new RealReward { Id = "r", Title = "Sinema", Cost = 2 }, 1);
            book.Apply(new RewardsSnapshot { Spendable = 5, Requests = { new RewardRequest { Id = "q0", RewardId = "eski", Title = "Park", Cost = 1, Status = RewardStatus.Rejected, Source = "child" } } });      // istekten önce yola çıkmış yanıt
            Assert.AreEqual("q1", book.Pending?.Id);
            var e = book.Apply(new RewardsSnapshot { Spendable = 3, Requests = { new RewardRequest { Id = "q1", RewardId = "r", Title = "Sinema", Cost = 2, Status = RewardStatus.Approved, Source = "child" } } });
            Assert.AreEqual(RewardEventKind.Given, e.Single().Kind, "onay haberi kaybolmasın");
            // sunucuda gerçekten yoksa bir sonraki eşitlemede kalkar
            book.Sent("q2", new RealReward { Id = "r", Title = "Sinema", Cost = 2 }, 1);
            book.Apply(new RewardsSnapshot { Spendable = 3 }); book.Apply(new RewardsSnapshot { Spendable = 3 });
            Assert.IsNull(book.Pending);
        }

        [Test]
        public void Arayuz_ogesini_gosteren_el_silinen_ogeyi_okumaz()
        {
            var dir = Path.Combine(Repo(), "Assets/_Pofi/Scripts/Runtime"); Assert.IsTrue(Directory.Exists(dir));
            foreach (var f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
                Assert.IsFalse(Regex.IsMatch(File.ReadAllText(f), @"\(\) => (\(Vector2\))?RectTransformUtility\.WorldToScreenPoint\(null, \w+(\[\w+\])?\.position\)"), Path.GetFileName(f) + ": Ui.ScreenOf kullan");
        }

        private static string Repo()
        {
            var d = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets/_Pofi"))) d = d.Parent;
            return d?.FullName ?? ".";
        }
    }
}
