using NUnit.Framework;
using Pofi.Logic.Audio;

namespace Pofi.Tests.Logic
{
    /// <summary>Sesli cümle sırası (Moyo Oyun 3): okunan cümle kesilmez, yeni gelen sırasını bekler.</summary>
    public class VoiceQueueTests
    {
        [Test]
        public void Bekleyen_cumleler_gelis_sirasiyla_okunur()
        {
            var q = new VoiceQueue();
            q.Add("a", 0f);
            q.Add("b", 1f);
            Assert.AreEqual(2, q.Count);
            Assert.AreEqual("a", q.Take(2f));
            Assert.AreEqual("b", q.Take(2f));
            Assert.IsNull(q.Take(2f));
        }

        [Test]
        public void Ayni_cumle_iki_kez_beklemez()
        {
            var q = new VoiceQueue();
            q.Add("a", 0f);
            q.Add("a", 1f);
            q.Add(null, 1f);
            Assert.AreEqual(1, q.Count);
            Assert.IsTrue(q.Contains("a"));
            Assert.IsFalse(q.Contains(null));
        }

        [Test]
        public void Sira_kisa_kalir_dolunca_en_eski_duser()
        {
            var q = new VoiceQueue();
            for (var i = 0; i <= VoiceQueue.MaxWaiting; i++) q.Add("k" + i, i);
            Assert.AreEqual(VoiceQueue.MaxWaiting, q.Count);
            Assert.IsFalse(q.Contains("k0"), "en eski bekleyen düşer: ses ekranın gerisinde kalmasın");
            Assert.IsTrue(q.Contains("k" + VoiceQueue.MaxWaiting));
        }

        [Test]
        public void Cok_bekleyen_cumle_okunmaz()
        {
            var q = new VoiceQueue();
            q.Add("eski", 0f);
            q.Add("yeni", VoiceQueue.MaxWait);
            Assert.AreEqual("yeni", q.Take(VoiceQueue.MaxWait + 1f), "süresi geçen atlanır, sıradaki okunur");
            Assert.AreEqual(0, q.Count);
        }

        [Test]
        public void Kapanan_balonun_cumlesi_siradan_cikar()
        {
            var q = new VoiceQueue();
            q.Add("a", 0f);
            q.Add("b", 0f);
            Assert.IsTrue(q.Remove("a"));
            Assert.IsFalse(q.Remove("a"));
            Assert.AreEqual("b", q.Take(1f));
        }

        [Test]
        public void Hikaye_satiri_siranin_basina_girer()
        {
            var q = new VoiceQueue();
            q.Add("ipucu", 0f);
            q.Add("satir", 1f, true);
            Assert.AreEqual("satir", q.Take(2f));
            Assert.AreEqual("ipucu", q.Take(2f));

            // sıra doluyken satır yine öne girer; en sondaki düşer
            q.Add("x", 0f); q.Add("y", 0f);
            q.Add("satir2", 1f, true);
            Assert.AreEqual(VoiceQueue.MaxWaiting, q.Count);
            Assert.AreEqual("satir2", q.Take(2f));
            Assert.AreEqual("x", q.Take(2f));
        }
    }
}
