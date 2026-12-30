using System;
using Pofi.Logic.App;
using Pofi.Logic.Economy;
using Pofi.Logic.Services.Mock;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Pofi.Core
{
    /// <summary>
    /// Otomatik test kancası (yalnızca sahte arka uçla): tarayıcıdan
    /// <c>unityInstance.SendMessage("Bootstrap", "PofiDebug", "login A1A1A1")</c> ile çağrılır. Gerçek sunucuda kapalıdır.
    /// Komutlar: login KOD · pick pet_XX · name (ad hep Okti; eski betikler için) · open Sayfa · xp N · approve · minigame ID · tap Etiket · dismiss · maptoggle · walk X Z · tp X Z YAW · hud 0|1 · region ID · run start|auto 1|state · wear ID… · place ID… · gather [near|site|give|state] · audio · petpos
    /// </summary>
    public static class DebugCommands
    {
        public static async void Run(GameBootstrap app, string line)
        {
            if (!app.Router.DemoCodesEnabled || app.OnServer) return;   // gerçek sunucu oturumunda kapalı
            var parts = (line ?? "").Trim().Split(new[] { ' ' }, 2);
            var cmd = parts[0];
            var arg = parts.Length > 1 ? parts[1] : "";
            try
            {
                switch (cmd)
                {
                    case "mem":         // bellek ölçümü ve karşılaştırma: mem [off|on|always]
                        if (arg == "off" || arg == "on") { MemoryCare.Off = arg == "off"; MemoryCare.Always = false; }
                        else if (arg == "always") { MemoryCare.Off = false; MemoryCare.Always = true; }
                        Debug.Log($"[PofiDebug] mem doku={Texture.currentTextureMemory / 1000000UL} MB, dokuSayisi={Resources.FindObjectsOfTypeAll<Texture>().Length}, "
                            + $"ag={Resources.FindObjectsOfTypeAll<Mesh>().Length}, malzeme={Resources.FindObjectsOfTypeAll<Material>().Length}, "
                            + $"ayrilan={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1000000L} MB, birakma={MemoryCare.Sweeps}");
                        break;
                    case "login":
                        var r = await app.Auth.SignInWithCodeAsync(arg);
                        if (r.Ok) app.OnSignedIn(r.Session);
                        break;
                    case "pick":        // ad Okti olur, hoş geldin hediyesi verilir (ad ekranı yok)
                        PetChange.Choose(app.State, arg, app.Data, app.Starter);
                        app.Save(); app.EnterIsland();
                        break;
                    case "name":        // eski çekim betikleri için: ad hep Okti (24 Ekim 2026), verilen ad yok sayılır
                        PetRoster.FixName(app.State, app.Starter, app.Data);
                        app.Save(); app.Route();
                        break;
                    case "open":
                        app.Open((AppPage)Enum.Parse(typeof(AppPage), arg));
                        break;
                    case "minigame":
                        app.OpenMiniGame(arg);
                        break;
                    case "maptoggle":   // ada: yürü ↔ kuşbakışı
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugToggle();
                        break;
                    case "walk":        // ada: "walk X Z" (metre)
                        var xz = arg.Split(' ');
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugWalk(
                            float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture));
                        break;
                    case "tp":          // ada: "tp X Z YAW" (metre, derece) — görsel kontrol çekimleri
                        var tp = arg.Split(' ');
                        var inv = System.Globalization.CultureInfo.InvariantCulture;
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugTeleport(float.Parse(tp[0], inv), float.Parse(tp[1], inv), tp.Length > 2 ? float.Parse(tp[2], inv) : 0f);
                        break;
                    case "hud":         // görsel karşılaştırma çekimleri: arayüz katmanlarını gizle/göster
                        app.Canvas.enabled = arg != "0"; app.Overlay.enabled = arg != "0";
                        break;
                    case "pink":        // malzemesi silinmiş ya da gölgelendiricisi çalışmayan (ekranda pembe çizilen) parçaları sayar: 0 olmalı
                    {
                        var bad = new System.Collections.Generic.List<string>(); var all = 0;
                        foreach (var rd in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        {
                            all++;
                            foreach (var mt in rd.sharedMaterials)
                                if (mt == null || mt.shader == null || !mt.shader.isSupported || mt.shader.name == "Hidden/InternalErrorShader") { bad.Add(rd.name); break; }
                        }
                        Debug.Log($"[PofiDebug] pink={bad.Count}/{all} {string.Join(", ", System.Linq.Enumerable.Take(System.Linq.Enumerable.Distinct(bad), 12))}");
                        break;
                    }
                    case "break":       // sahne emniyeti: break <adım> (sıradaki sahne bilerek kırılır) | break state (ada kilitli mi)
                        if (int.TryParse(arg, out var brk)) Screens.MapScreen.DebugBreak = brk;
                        Debug.Log("[PofiDebug] kilit " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugLock);
                        break;
                    case "season":      // görsel deneme: autumn | winter | spring | summer | holiday | auto (adaya yeniden girince)
                        World.SeasonLook.Override = arg == "auto" ? null : arg;
                        break;
                    case "showall":     // görsel karşılaştırma: kilitli bölgeler sissiz/boyasız (ada kurulmadan önce verilir)
                        World.MapWorld.DebugShowAll = arg != "0";
                        break;
                    case "cos":         // son giydirmenin ölçüleri: pet ağı, yüzün önü, eşyaların alt/üst/genişlik (pet boyuna oran)
                        Debug.Log("[PofiDebug] cos ayak=" + World.RealAssets.Grounded.ToString("0.000") + " " + World.CosmeticModels.Describe());
                        break;
                    case "wear":        // test: eşyayı ver ve giydir ("wear hat_straw glasses_round …")
                        foreach (var id in arg.Split(' '))
                        {
                            var it = app.Data.Item(id);
                            if (it == null) continue;
                            if (!app.State.Inventory.Owns(id)) app.State.Inventory.Add(it);
                            if (it.IsWearable) app.State.Inventory.TryEquip(app.Data.Pet(app.State.PetId), it);
                        }
                        app.Save(); app.Route();
                        break;
                    case "place":       // test: ev eşyasını ver ve evde ilk boş kareye koy
                        foreach (var id in arg.Split(' '))
                        {
                            var it = app.Data.Item(id);
                            if (it != null && !app.State.Inventory.Owns(id)) app.State.Inventory.Add(it);
                        }
                        var exp = app.Levels.IsUnlocked("home_expansion", app.Level);
                        var (hw, hh) = Logic.Home.HomeLayout.Size(exp);
                        foreach (var it in Logic.Home.HomeLayout.Unplaced(app.State, app.Data))
                        {
                            var done = false; var asked = System.Array.IndexOf(arg.Split(' '), it.Id) >= 0;
                            for (var again = 0; again < 2 && !done; again++)
                            {
                            if (again == 1) { if (!asked || app.State.Home.Count == 0) break; Logic.Home.HomeLayout.Remove(app.State, app.State.Home[0].ItemId); }     // ev dolu: istenen eşyaya en eski eşya yer açar
                            for (var yy = hh - 1; yy >= 0 && !done; yy--)
                            for (var xx = 0; xx < hw && !done; xx++)
                                done = Logic.Home.HomeLayout.Place(app.State, it, xx, yy, exp) == Logic.Home.PlaceResult.Ok;
                            }
                        }
                        app.Save(); app.Route();
                        break;
                    case "region":      // ada: bölgeye gir
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.EnterById(arg);
                        break;
                    case "xp":
                        app.GrantXp(int.Parse(arg), XpSource.Achievement);
                        break;
                    case "coins":       // görsel deneme: "coins N" — sahte arka uca N inci, eşitlenir
                        if (app.Backend != null) { app.Backend.TestGrantCoins(int.Parse(arg)); await app.SyncNow(); app.Route(); }
                        break;
                    case "stones":      // görsel deneme: "stones N" — sahte arka uca N Güneş Taşı (onaylı görev gibi), eşitlenir
                        if (app.Backend != null) { app.Backend.TestGrantStones(int.Parse(arg)); await app.SyncNow(); }
                        else app.State.SunStones.Earned += int.Parse(arg);
                        app.Save(); app.Route();
                        break;
                    case "camp":        // kamera eğimi: camp <yürüyüş°> <yapı yanı°> <süzülme°>
                        {
                            var c = arg.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture;
                            Screens.MapScreen.CamPitch = float.Parse(c[0], ci);
                            if (c.Length > 1) Screens.MapScreen.CamVillagePitch = float.Parse(c[1], ci);
                            if (c.Length > 2) Screens.MapScreen.CamGlidePitch = float.Parse(c[2], ci);
                        }
                        break;
                    case "mat":         // görünüş ayarı: mat <gölgelendirici> <özellik> <değer> [y z w] (1 sayı = sayı, 3-4 sayı = renk/vektör)
                        {
                            var c = arg.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture; var n = 0;
                            float F(int i, float d) => c.Length > i ? float.Parse(c[i], ci) : d;
                            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                            {
                                if (m.shader == null || m.shader.name != c[0] || !m.HasProperty(c[1])) continue;
                                if (c.Length > 4) m.SetVector(c[1], new Vector4(F(2, 0f), F(3, 0f), F(4, 0f), F(5, 1f))); else m.SetFloat(c[1], F(2, 0f));
                                n++;
                            }
                            Debug.Log("[Pofi] mat " + arg + " -> " + n);
                        }
                        break;
                    case "cam":         // kamera denemesi: cam <uzaklık çarpanı> <en az eğim°> <görüş eki°> <bakış yükselmesi m>
                        {
                            var c = arg.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture;
                            Screens.MapScreen.CamDistMul = float.Parse(c[0], ci);
                            Screens.MapScreen.CamMinPitch = c.Length > 1 ? float.Parse(c[1], ci) : 0f;
                            Screens.MapScreen.CamFovAdd = c.Length > 2 ? float.Parse(c[2], ci) : 0f;
                            Screens.MapScreen.CamLookUp = c.Length > 3 ? float.Parse(c[3], ci) : 0f;
                        }
                        break;
                    case "story":       // hikâye sahnesini kapat (çekimlerde araya girmesin): story off
                        if (Story(app, arg)) break;
                        UI.StoryPlayer.Stop(); UI.FilmPlayer.Stop();
                        break;
                    case "mood":        // adalıların yüz ifadesi: mood <normal|sevinc|saskin|uzgun|korku|kararli|uykulu> [kim] | mood react [kim]
                        {
                            var c = arg.Split(' '); var who = c.Length > 1 ? c[1] : "";
                            foreach (var ad in Object.FindObjectsByType<World.Resident3D>(FindObjectsSortMode.None))
                            {
                                if (who.Length > 0 && ad.Who != who) continue;
                                if (c[0] == "react") ad.React(); else ad.Mood(c[0]);
                                Debug.Log("[PofiDebug] mood " + ad.Who + " iskelet " + (ad.Rig != null) + " yer " + ad.transform.localPosition);
                            }
                        }
                        break;
                    case "push":        // iPhone izin penceresi denemesi: push ask (sunucuya bir şey gitmez) | push state | push test [new]: soru akışı deneme kodunda da çalışır
                        if (arg.StartsWith("test")) { app.PushTest = true; if (arg == "test new" && app.State != null) app.State.Push = new Logic.App.ChildPushState(); }
                        if (arg == "ask") PushBridge.Request(true, (token, why) => Debug.Log("[push] anahtar " + (token != null) + " neden " + (why ?? "-")), true);
                        else Debug.Log("[push] yerel " + PushBridge.Native + " derleme " + (app.Server != null && app.Server.Push) + " açık " + app.PushAvailable + " sırası " + app.PushOfferDue + " " + Newtonsoft.Json.JsonConvert.SerializeObject(app.State?.Push));
                        break;
                    case "pushcard":    // çocuğa bildirim sorusu (görünüş denemesi)
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugPushCard();
                        break;
                    case "news":        // Mavi'nin yeni görev haberi denemesi
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.MaviNews(app.Loc.Get("mavi.news_many", 2));
                        break;
                    case "shadow":      // çerçeve gölgesi denemesi: shadow <koyuluk 0..1> <yayılım> <halka> (sonra outline 3)
                        {
                            var c = arg.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture;
                            UI.GoldKit.ShadowAlpha = float.Parse(c[0], ci);
                            if (c.Length > 1) UI.GoldKit.ShadowSpread = float.Parse(c[1], ci);
                            if (c.Length > 2) UI.GoldKit.ShadowRings = int.Parse(c[2], ci);
                            app.Route();
                        }
                        break;
                    case "outline":     // gösterge çerçevesi denemesi: outline 0..4 (ekran yeniden kurulur)
                        UI.GoldKit.Frame = int.Parse(arg);
                        app.Route();
                        break;
                    case "run":         // Gezegen Koşusu: run start | auto 1 | auto 0 | left | right | jump | slide | state
                        Debug.Log("[PofiDebug] run " + (Screens.RunnerScreen.Current?.Debug(arg) ?? "koşu ekranı yok"));
                        break;
                    case "game":        // yer oyunları (fener, mağara, koy): game start | auto 1 | state | finish | hint | room N
                        Debug.Log("[PofiDebug] game " + (Screens.GameScreen3D.Current?.Debug(arg) ?? "oyun ekranı yok"));
                        break;
                    case "cover":       // yükleme ekranı: cover load_beach (açık kalır) | cover (bulutlar açılır)
                        if (arg.Length > 0) { var kapak = UI.Ui.Art("Art/" + arg); UI.LoadingCover.Show(app.Overlay.transform, app.Theme, kapak, "Arkadaşına dokun, sana bir hareket yapsın."); }
                        else Object.FindAnyObjectByType<UI.LoadingCover>()?.Close();
                        break;
                    case "moment":      // ödül anları: moment chest|oyster|path [0-4]|level
                        Moment(arg);
                        break;
                    case "tidy":        // evi topla: tidy (başlat) | tidy step (sıradaki şeyi yerine koy)
                        Debug.Log("[PofiDebug] tidy " + (Object.FindAnyObjectByType<Screens.HomeScreen>()?.DebugTidy(arg) ?? "ev açık değil"));
                        break;
                    case "garden":      // bahçe: garden seeds|sow|water|half|grow|rain|state (bahçe açıkken)
                        Debug.Log("[PofiDebug] garden " + (Object.FindAnyObjectByType<Screens.GardenScreen>()?.DebugStep(arg) ?? "bahçe açık değil"));
                        break;
                    case "toy":         // "Oyna" oyunları: toy ball|bubble|hide|act|state|close (boş: seçim)
                        Debug.Log("[PofiDebug] toy " + (Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugToy(arg) ?? UI.PlaySession.Current?.Debug(arg) ?? Object.FindAnyObjectByType<Screens.HomeScreen>()?.DebugPlay() ?? "yok"));
                        break;
                    case "flow":        // GB17 akış durumu (Mavi zamanlayıcıları, hikâye, sinema)
                        Debug.Log("[PofiDebug] flow " + (Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugFlow() ?? "ada yok"));
                        break;
                    case "guide":       // rehber denemesi: "guide <adım>" önceki adımları ödülsüz bitirir; "guide nuts" 2 ceviz; "guide welcome" hoş geldin coin'i; "guide state"
                        {
                            var st = app.State;
                            if (arg == "nuts") { st.Inventory.Add(app.Data.Item(Logic.Island.Gathering.CoconutItem), 2); app.Save(); break; }
                            if (arg == "welcome") { app.RecordActivity("pet_fed"); break; }   // hoş geldin coin'i (ilk besleme gibi)
                            if (arg != "state")
                                foreach (var g in Logic.App.Guide.Steps)
                                {
                                    if (g.Id == arg) { st.SeenTips.Remove(Logic.App.Guide.Prefix + g.Id); st.SeenTips.Remove(Logic.App.Guide.DidPrefix + g.Counter); break; }
                                    st.SeenTips.Add(Logic.App.Guide.Prefix + g.Id); st.SeenTips.Add(Logic.App.Guide.DidPrefix + g.Counter);
                                    if (g.Id == "gift") Logic.Island.SunStoneBook.GiveGift(st.SunStones);   // GB19: hediye taş
                                    if (g.Id == "clear") app.Data.SunBook.PlaceOne(st.SunStones, Logic.Island.SunStoneBook.HutSpot);   // kulübe sisi kalktı
                                    if (g.Id == "hut" && st.Gather != null) st.Gather.HutBuilt = true;   // ada yeniden açılınca kulübe yerinde
                                }
                            if ((arg == "gather" || arg == "hut") && st.Gather != null) st.Gather.HutBuilt = false;   // yineleyen denemede kulübe yeniden kurulabilsin
                            app.Save();
                            Debug.Log("[PofiDebug] guide: " + (Logic.App.Guide.Current(st, app.Level)?.Id ?? "-") + " " + Logic.App.Guide.DoneCount(st) + "/" + Logic.App.Guide.Steps.Count
                                + " coins " + st.Wallet.Available + " nuts " + st.Inventory.CountOf(Logic.Island.Gathering.CoconutItem));
                            if (arg != "state") app.Route();
                        }
                        break;
                    case "friend":      // arkadaşların gelişi: friend arrive <pet> | add <onaylı macera> | reset | all | state
                        FriendCommand(app, arg);
                        break;
                    case "grow":        // büyüme sahnesi denemesi (kayıt değişmez): grow genc | grow yetiskin
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.PlayGrowUp(arg == "yetiskin" ? Logic.Progression.GrowthStage.Yetiskin : Logic.Progression.GrowthStage.Genc, null);
                        break;
                    case "tap":
                        // Etiketi verilen metne eşit olan ilk etkin düğmeye bas (ör. "tap Başla"; "tap intro/Oku" = intro satırındaki Oku); sondaki ünlem ayırt edilmez
                        var tapped = false; var cut = arg.IndexOf('/'); var row = cut > 0 ? arg.Substring(0, cut) : null; var says = cut > 0 ? arg.Substring(cut + 1) : arg;
                        foreach (var b in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
                        {
                            var t = b.GetComponentInChildren<UnityEngine.UI.Text>();
                            if (b.isActiveAndEnabled && b.interactable && t != null && t.text.TrimEnd('!') == says.TrimEnd('!') && (row == null || b.transform.parent != null && b.transform.parent.name == row)) { tapped = true; b.onClick.Invoke(); break; }
                        }
                        if (!tapped) Debug.Log("[PofiDebug] tap yok: " + arg);
                        break;
                    case "layout":      // yerleşim denetimi: örtülen, küçük kalan ya da ekrandan taşan düğme, kesilen yazı (Core/LayoutCheck)
                        Debug.Log(LayoutCheck.Run(app.Page.ToString()));
                        break;
                    case "gather":      // ada aksiyonları: gather [near|site|give|state] (boş: eylem düğmesine bas)
                        Debug.Log("[PofiDebug] gather " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugGather(arg));
                        break;
                    case "audio":       // müzik durumu, adım sesi ve titreşim sayısı | audio cut: görüşme gelmiş gibi kes | audio rebuild: ses motorunu baştan kur
                        if (arg == "cut") Audio.AudioGuard.Cut(); else if (arg == "rebuild") Audio.AudioGuard.Rebuild();
                        Debug.Log($"[PofiDebug] audio {Audio.Music.Describe()} {Audio.AudioGuard.Describe()} adım={Audio.Sfx.Steps} titreşim={Audio.Haptics.Count}");
                        break;
                    case "sealife":     // kıyıda deniz dostu: sealife [dolphin|whale|turtle|fish]
                        Debug.Log("[PofiDebug] sealife " + Object.FindAnyObjectByType<World.SeaLife>()?.Now(arg));
                        break;
                    case "nature":      // görünüm: nature 0 eski · 1 yeni (ada yeniden açılınca) | nature level [0-2] görüntü kademesi | nature state
                        if (arg.StartsWith("level ")) World.ViewCare.Force(int.Parse(arg.Substring(6)));
                        else if (arg == "0" || arg == "1") World.Nature.Enabled = arg == "1";
                        Debug.Log("[PofiDebug] nature " + (World.Nature.On ? "yeni" : "eski") + " kademe " + World.ViewCare.Level);
                        break;
                    case "wind":        // yukarı esen rüzgâr: wind [0-2] (yanına, yarına dönük) | wind state | wind caravan (yengeçlerin yanına)
                        Debug.Log("[PofiDebug] wind " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugWind(arg));
                        break;
                    case "fauna":       // gerçekçi hayvanlar: fauna 0|1 (ada yeniden açılınca) | tortoise [i] | gull [i] | state
                        Debug.Log("[PofiDebug] fauna " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugFauna(arg));
                        break;
                    case "wonder":      // adadaki harikalar: wonder sand | leaves [0-3] | rain | state
                        Debug.Log("[PofiDebug] wonder " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugWonder(arg));
                        break;
                    case "voyage":      // keşif teknesi: voyage tp | card | back
                        Debug.Log("[PofiDebug] voyage " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugVoyage(arg));
                        break;
                    case "questgo":     // test: "questgo surprise_found|var|" — görev satırındaki "Git" (MapScreen.DebugQuestGo)
                        Debug.Log("[PofiDebug] questgo " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugQuestGo(arg));
                        break;
                    case "surprise":    // test: "surprise N" — N. sürprizin yanına ışınlan; liste günlüğe
                        Debug.Log("[PofiDebug] surprise " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugSurprise(int.Parse(string.IsNullOrEmpty(arg) ? "0" : arg)));
                        break;
                    case "pettap":      // test: pete dokun (A1)
                        Debug.Log("[PofiDebug] pettap " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugPetTap());
                        break;
                    case "mailbox":     // test: posta kutusunun önüne ışınlan
                        Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugMailbox(arg == "tap");
                        break;
                    case "petpos":      // adadaki petin ekran konumu (piksel, sol alt köken) — gerçek dokunma testi için
                        Debug.Log("[PofiDebug] petpos " + Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugPetScreen());
                        break;
                    case "voice":       // sesli okuma: kayıt sayısı, açık mı, son okunan; "voice on|off" aç/kapa
                        if (arg == "on" || arg == "off") Audio.Voice.SetEnabled(arg == "on");
                        Debug.Log("[PofiDebug] voice " + Audio.Voice.Describe() + " hoparlör=" + Object.FindObjectsByType<UI.VoiceButton>(FindObjectsSortMode.None).Length);
                        break;
                    case "lp":          // E4 uzun bas: sayaçlar; "lp <metin>" o yazılı düğmenin bilgisini açar
                        var lps = Object.FindObjectsByType<UI.LongPressInfo>(FindObjectsSortMode.None);
                        if (!string.IsNullOrEmpty(arg))
                            foreach (var l in lps)
                            {
                                var lt = l.GetComponentInChildren<UnityEngine.UI.Text>();
                                if (lt != null && lt.text == arg) { l.DebugShow(); break; }
                            }
                        Debug.Log($"[PofiDebug] lp adet={lps.Length} basış={UI.LongPressInfo.Downs} açılış={UI.LongPressInfo.Shows} basılı={string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(lps, l => l.Pressed), l => l.name))}");
                        break;
                    case "dismiss":
                        for (var i = app.Overlay.transform.childCount - 1; i >= 0; i--)
                        {
                            var c = app.Overlay.transform.GetChild(i);
                            if (c.name == "LevelUp") Object.Destroy(c.gameObject);
                        }
                        break;
                    case "approve":
                        foreach (var t in app.State.Tasks.Tasks)
                            if (t.Status == Logic.Tasks.ChildTaskStatus.Assigned) app.State.Tasks.Mark(t.Key, Logic.Tasks.ChildTaskStatus.ChildDone, app.LocalNow, app.UtcNow);
                        await app.SyncNow();
                        DemoParent.ApproveAll(app.Backend);
                        await app.SyncNow();
                        break;
                    case "gift":   // gift [eşya]: ebeveyn hediyesi gönderir (sahte arka uç), kutu ve haber yenilenir
                        app.Backend.ParentGift(string.IsNullOrWhiteSpace(arg) ? "hat_cap" : arg, "Annem", "Seni çok seviyorum!", "okti_anne_2");
                        await app.RefreshGifts();
                        break;
                    case "retry":   // retry [not…]: yaptım denen görevlere ebeveyn "Tekrar dene" der (ortak 20261027130000)
                        foreach (var t in app.State.Tasks.Tasks)
                            if (t.Status == Logic.Tasks.ChildTaskStatus.Assigned) app.State.Tasks.Mark(t.Key, Logic.Tasks.ChildTaskStatus.ChildDone, app.LocalNow, app.UtcNow);
                        await app.SyncNow();
                        DemoParent.RetryAll(app.Backend, string.IsNullOrWhiteSpace(arg) ? null : arg);
                        await app.SyncNow();
                        break;
                    case "routine":   // routine: bugüne 3 adımlı "Güne hazır sabah" rutini ekler (sahte arka uç; ortak 20261028210000)
                    {
                        var day = DemoParent.Day(app.LocalNow);
                        var steps = new[] { "Dişlerini fırçala", "Yatağını topla", "Kahvaltını yap" };
                        for (var i = 0; i < steps.Length; i++)
                        {
                            var t = app.Backend.ParentAssign("rt_dbg_" + i, day, steps[i], 5);
                            t.RoutineId = "rt_dbg"; t.RoutineTitle = "Güne hazır sabah"; t.RoutineIcon = "sunny-outline"; t.RoutinePosition = i;
                        }
                        await app.SyncNow();
                        break;
                    }
                }
                Debug.Log($"[PofiDebug] ok {cmd} | screen={AppFlow.Decide(app.Session, app.State)} page={app.Page} level={app.Level} coins={app.State?.Wallet.Available}");
            }
            catch (Exception e)
            {
                Debug.Log("[PofiDebug] error " + cmd + ": " + e.Message);
            }
        }

        private static void FriendCommand(GameBootstrap app, string arg)
        {
            var st = app.State; var a = (arg ?? "").Split(' ');
            if (st == null) return;
            if (a[0] == "arrive" && a.Length > 1) Object.FindAnyObjectByType<Screens.MapScreen>()?.PlayFriendArrival(a[1]);
            else if (a[0] == "add" && a.Length > 1 && int.TryParse(a[1], out var n)) { st.Skills.Approved = st.Skills.ApprovedTotal() + n; Logic.App.FriendArrivals.Sync(st, app.Data); app.Save(); }
            else if (a[0] == "reset") { st.Skills.Approved = 0; st.Friends.Met.RemoveAll(x => x != st.PetId); st.Friends.Greeted.RemoveAll(x => x != st.PetId); app.Save(); }   // yalnız bugünkü arkadaş kalır
            else if (a[0] == "all") { Logic.App.FriendArrivals.OpenAll(st, app.Data); app.Save(); }
            Debug.Log("FRIEND approved=" + Logic.App.FriendArrivals.Approved(st) + " pet=" + st.PetId + " met=" + string.Join(",", st.Friends.Met) + " greeted=" + string.Join(",", st.Friends.Greeted)
                + " next=" + Logic.App.FriendArrivals.Next(st, app.Data));
        }

        /// <summary>story scene kimlik [cinema] (sahneyi oynatır) · story list n (Okti'nin listesi) · story until kimlik (o sahneye kadar yaşanmış say, adayı yeniden kur) · story state.</summary>
        private static bool Story(GameBootstrap app, string arg)
        {
            var a = (arg ?? "").Split(' '); var book = app.Data.Story; var st = app.State?.Story; if (st == null || a.Length == 0) return false;
            switch (a[0])
            {
                case "scene":
                    var s = a.Length > 1 ? book.Scene(a[1]) : null; if (s == null || UI.StoryPlayer.Playing) return true;
                    UI.StoryPlayer.Play(app.Overlay.transform, app.Theme, book, s, a.Length > 2 ? UI.StoryPlayer.Mode.Cinema : UI.StoryPlayer.Mode.Island, app.Theme.Band, app.State.PetName, app.State.PetId, app.Loc.Get("story.go"), app.Loc.Get("story.skip"), () => { }); return true;
                case "filmtext": Debug.Log("[story] " + Screens.MapScreen.DebugFilmText(arg.Substring(9), book)); return true;   // sahnelenişi bellekte değiştir (deneme)
                case "sets":   // sahne köşeleri: oyuncunun önü kapalı kalıyor mu (bütün ada, uzun sürer)
                    Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugFilmSets(a.Length > 1 ? new[] { a[1] } : book.Scenes.ConvertAll(x => x.Id)); return true;
                case "film":   // ana sahneyi film gibi oynat: story film ch3_sheep
                    if (Object.FindAnyObjectByType<Screens.MapScreen>()?.DebugFilm(a.Length > 1 ? a[1] : "ch3_sheep") != true) Debug.Log("[story] film kurulamadı"); return true;
                case "list":
                    var n = a.Length > 1 && int.TryParse(a[1], out var v) ? v : 3; var fake = new Logic.Story.StoryState(); foreach (var x in book.Scenes) if (!x.Side && x.Chapter <= n) fake.Seen.Add(x.Id);
                    UI.OktiList.Show(app.Overlay.transform, app.Theme, book, fake, n, app.Loc.Get("story.list"), app.Loc.Get("story.listed.say")); return true;
                case "until":
                    var target = a.Length > 1 ? book.Scene(a[1]) : null; if (target == null || target.Side) { Debug.Log("[story] böyle bir ana sahne yok: " + arg); return true; }
                    foreach (var x in book.Scenes) if (!x.Side) st.Seen.Remove(x.Id);
                    st.Initialized = true; st.Version = book.Version; st.IntroSeen = true; var day = Logic.Economy.XpSystem.DayNumber(app.LocalNow);
                    foreach (var x in book.Scenes) { if (x.Side) continue; Logic.Story.StoryDirector.MarkSeen(st, book, x, y => Logic.Story.StoryDirector.Count(app.State, y), day); if (x.Id == target.Id) break; }
                    app.Save(); app.Route(); return true;
                case "state": Debug.Log("[story] " + string.Join(",", st.Seen) + " pus=" + Logic.Story.StoryDirector.Pus(st)); return true;
                default: return false;
            }
        }

        private static void Moment(string arg)
        {
            var app = Object.FindAnyObjectByType<GameBootstrap>();
            if (app == null || app.State == null) return;
            var a = (arg ?? "").Split(' ');
            if (a[0] == "chest") UI.ChestMoment.Play(app, UI.Ui.Icon("hat_banana"), null, null);
            else if (a[0] == "oyster") UI.OysterMoment.Play(app.Overlay.transform, app.Loc.Get("tasks.earned", 10), 10);
            else if (a[0] == "level")
            {
                // level [n]: n. seviyenin açılanlarıyla (kayda dokunmaz: seviye zaten değişmez)
                var to = a.Length > 1 && int.TryParse(a[1], out var lv) ? lv : app.Level; var up = new Logic.Progression.LevelUp { From = to - 1, To = to }; up.Unlocked.AddRange(app.Levels.UnlocksAt(to)); Logic.Island.GameHold.FilterLevelUp(up, app.Map);
                Screens.LevelUpCelebration.Show(app, up);
            }
            else if (a[0] == "place") UI.PlaceMoment.Show(app.Overlay.transform, a.Length > 1 ? a[1] : "region_cave", System.Linq.Enumerable.FirstOrDefault(app.Map.Regions, r => r.Id == (a.Length > 1 ? a[1] : "region_cave"))?.Name ?? "Yeni yer");
            else if (a[0] == "badge") UI.BadgeMoment.Show(app.Overlay.transform, a.Length > 1 ? string.Join(" ", a, 1, a.Length - 1) : "Kaşif");
            else if (a[0] == "grow") UI.GrowUpCard.Show(app, Logic.Progression.GrowthStage.Genc, null);
            else
            {
                var n = a.Length > 1 && int.TryParse(a[1], out var v) ? Mathf.Clamp(v, 0, 4) : 2;
                var done = new bool[5]; for (var i = 0; i <= n; i++) done[i] = true;
                UI.DayPathStrip.Show(app, done, n, UI.Ui.Portrait(app.State.PetId));
            }
        }
    }
}
