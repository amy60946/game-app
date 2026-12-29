using NUnit.Framework;
using Pofi.Logic.Audio;

namespace Pofi.Tests
{
    public class SoundWatchTests
    {
        private static (int revive, int rebuild) Run(SoundWatch w, double from, double to, System.Func<double, double> dsp, bool call = false)
        {
            int a = 0, b = 0; for (var t = from; t < to; t += 0.5) { var s = w.Step(t, dsp(t), call); if (s == SoundAction.Revive) a++; else if (s == SoundAction.Rebuild) b++; } return (a, b);
        }

        [Test] public void Akan_ses_hic_ellenmez() => Assert.AreEqual((0, 0), Run(new SoundWatch(), 0, 600, t => t));

        [Test] public void Hic_baslamayan_saat_de_yakalanir()
        {
            var w = new SoundWatch(); Run(w, 0, 5, t => 1 + t); Assert.Greater(Run(w, 5, 8, _ => 6.0).revive, 0);
        }

        [Test] public void Gorusmeden_sonra_susan_ses_bir_iki_saniyede_uyandirilir()
        {
            var w = new SoundWatch(); Run(w, 0, 10, t => t); var first = -1.0;
            for (var t = 10.0; t < 20 && first < 0; t += 0.5) if (w.Step(t, 9.5, false) == SoundAction.Revive) first = t;
            Assert.That(first, Is.InRange(10.0, 11.5));
        }

        [Test] public void Uyanmayan_ses_motoru_bastan_kurulur_ama_ust_uste_degil()
        {
            var w = new SoundWatch(); Run(w, 0, 10, t => t); var (a, b) = Run(w, 10, 40, _ => 9.5); Assert.AreEqual(1, b); Assert.GreaterOrEqual(a, SoundWatch.TriesBeforeRebuild);
        }

        [Test] public void Gorusme_surerken_seyrek_denenir_motor_kurulmaz()
        {
            var w = new SoundWatch(); Run(w, 0, 10, t => t); var (a, b) = Run(w, 10, 70, _ => 9.5, true); Assert.AreEqual(0, b); Assert.That(a, Is.InRange(1, 13));
        }

        [Test] public void Oyun_gorusme_sirasinda_acilinca_saat_sifirda_kalsa_da_denenir()
        {
            var w = new SoundWatch(); var (a, b) = Run(w, 0, 30, _ => 0.0, true); Assert.Greater(a, 0); Assert.AreEqual(0, b);
            Assert.AreEqual(1, Run(w, 30, 50, _ => 0.0).rebuild, "hat boşaldı, motor hâlâ ölü: bir kez kurulur");
            Assert.AreEqual((0, 0), Run(new SoundWatch(), 0, 4.5, _ => 0.0), "açılışta motorun kurulması beklenir");
        }

        [Test] public void Ise_yaramayan_kurma_giderek_seyreklesir()
        {
            var w = new SoundWatch(); Run(w, 0, 10, t => t); Assert.That(Run(w, 10, 3610, _ => 9.5).rebuild, Is.InRange(5, 14));
            Assert.AreEqual((0, 0), Run(w, 3610, 3700, t => t), "ses döndü"); Assert.AreEqual(1, Run(w, 3700, 3725, _ => 3699.5).rebuild, "sonraki kesintide yine çabuk");
        }

        [Test] public void Arkada_gecen_sure_durma_sayilmaz()
        {
            var w = new SoundWatch(); Run(w, 0, 10, t => t); w.Rest(500); Assert.AreEqual(SoundAction.None, w.Step(500, 9.5, false)); Assert.AreEqual(SoundAction.None, w.Step(500.5, 9.9, false));
        }
    }
}
