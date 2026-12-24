using System.IO;
using System.Linq;
using NUnit.Framework;
using Pofi.Logic.App;
using Pofi.Logic.Core;
using Pofi.Logic.Pet;
using Pofi.Logic.Profile;
using Pofi.Logic.State;

namespace Pofi.Tests.Logic
{
    /// <summary>Beş arkadaş (24 Aralık 2026): ad, metindeki ad ve ek, eşyaların bedenlere oturması, yüz hareketleri.</summary>
    public class FriendTests
    {
        private static readonly string[] Bodies = { "yavru", "genc", "pet_14", "pet_15", "pet_16", "pet_17" };
        private static StarterKit Kit => new StarterKit(TestData.ReadText("start.json"));
        private static string Res => Path.Combine(TestData.PathOfData(), "..");

        [Test]
        public void Secilen_arkadas_kendi_adini_alir_ve_yuklemede_korur()
        {
            var d = TestData.Load();
            foreach (var p in d.ActivePets)
            {
                var s = new GameState { PetId = p.Id };
                PetRoster.FixName(s, Kit, d);
                Assert.AreEqual(p.Name, s.PetName);
                Assert.IsFalse(PetRoster.FixName(s, Kit, d), "ikinci kez değişmez");
            }
            Assert.AreEqual("Okti", PetRoster.NameOf("pet_04", d), "emekli pet");
        }

        [Test]
        public void Metindeki_Okti_secilen_arkadasin_adina_ve_ekine_doner()
        {
            var loc = new Localization("{\"strings\":{\"a\":\"Okti'ye dokun\",\"b\":\"Okti'nin topu\",\"c\":\"Okti'yi sev, Okti sevinsin\",\"d\":\"Oktiler\"}}");
            Assert.AreEqual("Okti'ye dokun", loc.Get("a"));
            var hero = "Seki"; loc.Hero = () => hero;
            Assert.AreEqual("Seki'ye dokun", loc.Get("a"));
            hero = "Tını"; Assert.AreEqual("Tını'nın topu", loc.Get("b"));
            hero = "Kömür"; Assert.AreEqual("Kömür'ü sev, Kömür sevinsin", loc.Get("c"));
            hero = "Çıt"; Assert.AreEqual("Çıt'a dokun", loc.Get("a"));
            Assert.AreEqual("Oktiler", loc.Get("d"));
        }

        [Test]
        public void Oyundaki_butun_Okti_ekleri_taninir()
        {
            var loc = new Localization(TestData.ReadText("tr.json")) { Hero = () => "Seki" };
            var raw = Newtonsoft.Json.Linq.JObject.Parse(TestData.ReadText("tr.json"))["strings"];
            foreach (var p in ((Newtonsoft.Json.Linq.JObject)raw).Properties())
                if (!((string)p.Value).Contains("{")) StringAssert.DoesNotContain("Okti", loc.Get(p.Name), p.Name);
        }

        [Test]
        public void Her_giysi_ve_taki_alti_bedene_de_hazir()
        {
            var d = TestData.Load(); var fit = WearFit.Parse(TestData.ReadText("esya_oturma.json"));
            var items = Path.Combine(Res, "Items");
            foreach (var b in Bodies)
            {
                Assert.IsTrue(fit.Has(b), b); Assert.That(fit.Spine(b), Is.InRange(0.1f, 0.5f), b);
                foreach (var it in d.Items.Where(i => i.IsWearable))
                    Assert.IsTrue(fit.TryGet(b, it.Id, out _) || File.Exists(Path.Combine(items, it.Id, "skin_" + b + ".fbx")), b + " · " + it.Id);
            }
        }

        [Test]
        public void Kapali_sapkada_bas_iceri_cekilir()
        {
            var fit = WearFit.Parse("{\"genc:a\":[\"Head\",0.5,0,0,0.3,0.25,0.4],\"genc:b\":[\"Head\",0.5,0,0,0.3]}");
            Assert.IsTrue(fit.TryGet("genc", "a", out var a)); Assert.AreEqual(0.25f, a.TuckFrom, 1e-5f); Assert.AreEqual(0.4f, a.Tuck, 1e-5f);
            Assert.IsTrue(fit.TryGet("genc", "b", out var b)); Assert.AreEqual(0f, b.Tuck);
            var game = WearFit.Parse(TestData.ReadText("esya_oturma.json"));
            foreach (var body in Bodies) { Assert.IsTrue(game.TryGet(body, "hat_shark", out var s), body); Assert.That(s.Tuck, Is.InRange(0f, 0.6f), body); }
        }

        [Test]
        public void Her_arkadasin_klipleri_yuzu_ve_portresi_var()
        {
            foreach (var m in new[] { "pet_13_yavru", "pet_13_genc", "pet_14", "pet_15", "pet_16", "pet_17" })
            {
                var dir = Path.Combine(Res, "Pets", m);
                foreach (var c in new[] { "idle", "walk", "run", "jump", "happy", "wave", "sleep", "dance", "dance2", "squat" })
                    Assert.IsTrue(File.Exists(Path.Combine(dir, m + "@" + c + ".fbx")), m + " " + c);
                var face = FaceTrack.Parse(File.ReadAllText(Path.Combine(dir, m + "_yuz.json")));
                Assert.Greater(face.Shapes.Length, 10, m); Assert.IsTrue(face.Clips.ContainsKey("idle"), m);
            }
            foreach (var p in TestData.Load().ActivePets) Assert.IsTrue(File.Exists(Path.Combine(Res, "Portraits", p.Id + ".png")), p.Name);
        }
    
        [Test]
        public void Hikayede_kahraman_secilen_arkadastir_ahtapot_sozu_kalmaz()
        {
            Assert.AreEqual("Okti geldi.", Pofi.Logic.Story.StoryHero.Text("{pet} geldi.", "Okti"));
            Assert.AreEqual("Seki'nin listesi", Pofi.Logic.Story.StoryHero.Text("Okti'nin listesi", "Seki"));
            foreach (var sc in TestData.Load().Story.Scenes)
            {
                if (sc.Trigger == Pofi.Logic.Story.StoryDirector.Intro) continue;   // giriş filminin resimlerinde Okti var
                foreach (var band in new[] { AgeBand.K, AgeBand.B, AgeBand.C })
                    foreach (var t in sc.Lines.Select(l => Pofi.Logic.Story.StoryDirector.Text(l, band)).Append(sc.Summary))
                    {
                        var x = Pofi.Logic.Story.StoryHero.Text(t, "Seki") ?? "";
                        StringAssert.DoesNotContain("Okti", x); StringAssert.DoesNotContain("ahtapot", x.ToLowerInvariant()); StringAssert.DoesNotContain("{pet}", x);
                    }
            }
        }
}
}
