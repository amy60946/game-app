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
        public void Ilk_karsilasilan_arkadas_Seki_otekiler_de_secilebilir_eski_kayit_degismez()
        {
            var d = TestData.Load();
            var list = Pofi.Logic.App.PetRoster.PickList(d);
            CollectionAssert.AreEqual(new[] { "pet_15", "pet_13", "pet_14", "pet_16", "pet_17" }, list.Select(p => p.Id).ToArray());
            Assert.AreEqual(Pofi.Logic.App.PetRoster.FirstName, d.Pet(Pofi.Logic.App.PetRoster.FirstId).Name);
            Assert.AreEqual("pet_15", new Pofi.Logic.App.PetPicker(list.Select(p => p.Id).ToList()).Current);
            var old = GameState.NewFor("c", new System.DateTime(2026, 12, 24)); old.PetId = "pet_13"; old.PetName = "Okti";
            Assert.IsFalse(Pofi.Logic.App.PetRoster.Migrate(old, d)); Assert.AreEqual("pet_13", old.PetId);
            old.PetId = "pet_01"; Assert.IsTrue(Pofi.Logic.App.PetRoster.Migrate(old, d)); Assert.AreEqual("pet_13", old.PetId);   // emekli pet yine Okti'ye geçer
        }

        [Test]
        public void Arkadas_degisince_giyilenler_esyalar_ve_ilerleme_kalir_butun_gecislerde()
        {
            var d = TestData.Load();
            var wear = d.Items.Where(i => i.IsWearable).ToList();
            var slots = wear.Select(i => i.Slot).Distinct().ToList();
            foreach (var from in d.ActivePets)
                foreach (var to in d.ActivePets)
                    for (var n = 0; n < wear.GroupBy(i => i.Slot).Max(g => g.Count()); n++)
                    {
                        var s = GameState.NewFor("c", new System.DateTime(2026, 12, 24)); PetChange.Choose(s, from.Id, d, Kit);
                        foreach (var i in wear) s.Inventory.Add(i);
                        foreach (var slot in slots) { var l = wear.Where(i => i.Slot == slot).ToList(); Assert.IsTrue(s.Inventory.TryEquip(from, l[n % l.Count]).Allowed, from.Name + " " + l[n % l.Count].Id); }
                        s.Xp.TotalXp = 900; s.Xp.BestLevel = 6; s.HomePaint = 2; var before = s.Inventory.Equipped.ToDictionary(k => k.Key, k => k.Value); var owned = s.Inventory.Owned.Count;
                        Assert.IsEmpty(PetChange.Choose(s, to.Id, d, Kit), from.Name + " → " + to.Name + " giysi çıktı");
                        CollectionAssert.AreEquivalent(before, s.Inventory.Equipped); Assert.AreEqual(owned, s.Inventory.Owned.Count);
                        Assert.AreEqual(to.Name, s.PetName); Assert.AreEqual(900, s.Xp.TotalXp); Assert.AreEqual(6, s.Xp.BestLevel); Assert.AreEqual(2, s.HomePaint);
                    }
        }

        [Test]
        public void Hikayede_kahraman_secilen_arkadastir_ahtapot_sozu_kalmaz()
        {
            Assert.AreEqual("Okti geldi.", Pofi.Logic.Story.StoryHero.Text("{pet} geldi.", "Okti"));
            Assert.AreEqual("Seki'nin listesi", Pofi.Logic.Story.StoryHero.Text("Okti'nin listesi", "Seki"));
            foreach (var sc in TestData.Load().Story.Scenes)
            {
                foreach (var band in new[] { AgeBand.K, AgeBand.B, AgeBand.C })
                    foreach (var t in sc.Lines.Select(l => Pofi.Logic.Story.StoryDirector.Text(l, band)).Append(sc.Summary))
                    {
                        var x = Pofi.Logic.Story.StoryHero.Text(t, "Seki") ?? "";
                        StringAssert.DoesNotContain("Okti", x); StringAssert.DoesNotContain("ahtapot", x.ToLowerInvariant()); StringAssert.DoesNotContain("{pet}", x);
                        if (sc.Id == "ch8_peak") { StringAssert.DoesNotContain("yedisi", x.ToLowerInvariant()); StringAssert.DoesNotContain("sekizi", x); }   // iki kollu arkadaşta sekiz kol sayılmaz
                    }
            }
        }

        /// <summary>Göz kapağı açıkta, yarıda ve kapalıda aynen çizilen biçimde durur; aralarda gözün üstündeki yaydan inmez.</summary>
        [Test]
        public void Goz_kapagi_yayda_iner()
        {
            FaceTrack.Lid(0f, out var h, out var s); Assert.AreEqual(0f, h, 1e-4f); Assert.AreEqual(0f, s, 1e-4f);
            FaceTrack.Lid(0.5f, out h, out s); Assert.AreEqual(1f, h, 1e-4f); Assert.AreEqual(0f, s, 1e-4f);
            FaceTrack.Lid(1f, out h, out s); Assert.AreEqual(0f, h, 1e-4f); Assert.AreEqual(1f, s, 1e-4f);
            const double arc = 110.0 * System.Math.PI / 180.0;
            for (var t = 0f; t <= 1f; t += 0.05f)
            {
                FaceTrack.Lid(t, out h, out s);
                // kapağın ön kenarı: üç biçimin (0, yarım, tam açı) ağırlıklı toplamı birim çemberde kalmalı
                double o = 1.0 - h - s, x = o + h * System.Math.Cos(arc / 2) + s * System.Math.Cos(arc), y = h * System.Math.Sin(arc / 2) + s * System.Math.Sin(arc);
                Assert.AreEqual(1.0, System.Math.Sqrt(x * x + y * y), 0.012, "pay " + t);
            }
        }
    }
}
