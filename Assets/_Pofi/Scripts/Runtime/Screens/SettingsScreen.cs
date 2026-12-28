using Pofi.Audio;
using Pofi.Logic.App;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Ayarlar (FR-SET-1..3, M9 erişilebilirlik): ses, yazı boyutu, hareketi azalt, pet değiştir, çıkış.
    /// Ekrana yalnızca ebeveyn sorusu geçilerek gelinir.
    /// </summary>
    public sealed class SettingsScreen : ScreenBase
    {
        private RectTransform _list;

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            Page.Desk(Root); Header(T("settings.title"));
            _list = Ui.ScrollList(CenterColumn("List", 1240f, HeaderHeight, 20f), Vector2.zero, Vector2.one, 20f);
            NavBar(AppPage.Home);
            Fill();
        }

        private void Fill()
        {
            Ui.Clear(_list);
            var st = App.State.Settings;
            Choice(T("settings.sfx"), new[] { T("settings.off"), T("settings.low"), T("settings.high") },
                st.SfxVolume <= 0.01f ? 0 : st.SfxVolume < 0.75f ? 1 : 2,
                i => { st.SfxVolume = i == 0 ? 0f : i == 1 ? 0.5f : 1f; Sfx.Volume = st.SfxVolume; Sfx.Play(SfxKind.Pop); });
            Choice(T("settings.text"), new[] { T("settings.normal"), T("settings.large") }, st.TextScale > 1.05f ? 1 : 0,
                i => { st.TextScale = i == 0 ? 1f : 1.15f; App.Theme.TextScale = st.TextScale; });
            Choice(T("settings.motion"), new[] { T("settings.on"), T("settings.off") }, st.ReduceMotion ? 1 : 0,
                i => { st.ReduceMotion = i == 1; Theme.ReduceMotion = st.ReduceMotion; });
            // hikâye sahneleri (kapalıyken yalnız tek satırlık özet balonu; Defter'den yine okunur)
            Choice(T("settings.story"), new[] { T("settings.on"), T("settings.off") }, st.StoryOn ? 0 : 1, i => st.StoryOn = i == 0);
            // sesli okuma (herkeste açık; çocuk balon köşesindeki hoparlörden de kapatır)
            Choice(T("settings.voice"), new[] { T("settings.on"), T("settings.off") }, st.VoiceOn ? 0 : 1, i => Voice.SetEnabled(i == 0));
            // GB21-2 kamera (benchmark: Roblox/Sky elle bakma, Xbox XAG 117 hız ayarı): iki parmakla etrafa bak (varsayılan kapalı,
            // 9 yaş ve üstüne önerilir) ve yavaş kamera
            Choice(T("settings.camera_look"), new[] { T("settings.on"), T("settings.off") }, st.CameraLook ? 0 : 1, i => st.CameraLook = i == 0);
            Choice(T("settings.camera_slow"), new[] { T("settings.on"), T("settings.off") }, st.SlowCamera ? 0 : 1, i => st.SlowCamera = i == 0);

            // arkadaşını değiştirme burada değil: adadaki avatar menüsünde (AppPage.Friend), çocuk kendisi yapar
            // çocuğa anlık bildirim (K7 B): bu ekran zaten kapının arkasında. Ebeveynin Moyo'daki anahtarı kapalıyken de görünür: izin önceden
            // verilebilir, bildirim yine yalnız anahtar açılınca başlar (26 Aralık 2026: "Şimdi değil" diyenin izni açacak yeri yoktu)
            if (App.PushAvailable)
                Action(T("settings.push"), T(App.State.Push != null && App.State.Push.Allowed ? "settings.push_on" : "settings.push_hint"), ChildPushExplain);
            Action(T("settings.sign_out"), T("settings.sign_out_hint"), App.SignOut);
            // hukuk (ortak hukuk/50-uygulama-ici-metinler.md §10; taslak, avukat onayı bekler): çocuğa kısa not + veliye bilgi + belgeler
            Action(T("settings.info"), T("settings.info_hint"), ShowInfo);
            // önizleme test erişimi: XP biriktirmeden tüm seviyeler, eşyalar, coin (yalnız sahte arka uçta)
            if (App.Backend != null)
                Action(T("settings.test"), T("settings.test_hint"), async () =>
                {
                    var added = Logic.App.TestAccess.GiveAllItems(App.Data, App.State.Inventory);
                    Logic.App.FriendArrivals.OpenAll(App.State, App.Data);
                    App.Backend.TestGrantCoins(Logic.App.TestAccess.Coins);
                    App.Backend.TestGrantStones(Logic.App.TestAccess.SunStones);   // tüm onarım noktaları için yeterli taş
                    var xp = Logic.App.TestAccess.XpToMax(App.Levels, App.State.Xp.TotalXp);
                    if (xp > 0) App.GrantXp(xp, Logic.Economy.XpSource.Achievement);
                    App.Save();
                    await App.SyncNow();
                    Debug.Log(T("settings.test_done", App.Level, added));
                    Fill();
                });
            // Alttaki beyaz yazılar kalktı (Moyo Oyun 5): sesli okuma atfı ve sürüm Bilgi penceresinin sonunda (ShowInfo).
        }

        // ------------------------------------------------------------------ Bilgi (ebeveyn kapısının arkası)

        /// <summary>Belge anahtarı → sunucudaki herkese açık metin (alan adı alınınca kendi adresimize taşınır). Sunucu yoksa null.</summary>
        private string LegalUrl(string doc) =>
            App.Server != null && App.Server.IsConfigured ? App.Server.Url.TrimEnd('/') + "/functions/v1/legal?doc=" + doc : null;

        /// <summary>Destek sayfası (leikki.com.tr/destek, herkese açık; 28 Aralık 2026'ya kadar moyoapp.com.tr). Form oradan ekibin Destek kuyruğuna gider.</summary>
        private const string SupportUrl = "https://leikki.com.tr/destek";

        private static readonly (string doc, string key)[] LegalDocs =
        {
            ("gizlilik", "info.link.gizlilik"), ("kosullar-gameapp", "info.link.kosullar"),
            ("aydinlatma-cocuk", "info.link.aydinlatma"), ("kvkk-basvuru", "info.link.kvkk"),
        };

        /// <summary>
        /// Bilgi penceresi: en üstte çocuğa kısa not (büyük yazı, sesli okunur; aydinlatma-cocuk Kısım B), altında ebeveynler için
        /// bilgi ve belge bağlantıları (tarayıcıda açılır, önce haber verilir). Çocuk hiçbir metni onaylamaz: onay velinin, ParentApp'te.
        /// </summary>
        private void ShowInfo()
        {
            RectTransform box;
            var root = Modal(980f, out box, true);
            box.sizeDelta = new Vector2(1400f, box.sizeDelta.y);
            root.gameObject.AddComponent<MusicCover>();   // geniş pencere: telefonda müzik düğmesi çarpının üstüne geliyordu
            ModalTitle(box, T("info.title"));
            ModalClose(box, () => { Voice.StopIf(T("info.child")); Destroy(root.gameObject); });
            var list = Ui.ScrollList(box, Vector2.zero, Vector2.one, 18f);
            var area = (RectTransform)list.parent;
            if (area != box) { area.offsetMin = new Vector2(48f, 36f); area.offsetMax = new Vector2(-48f, -96f); }
            const float w = 1230f;   // satır genişliği (kutu 1400 − kenar payları)

            // çocuğa kısa not
            var child = T("info.child");
            var ch = TextHeight(child, Th.Font(40), w - 120f) + 60f;
            var crow = Ui.Row(list, "Child", ch);
            Ui.Panel(crow, Theme.Hex("#E7F3FF"), 36f).raycastTarget = false;
            var cl = Ui.Label(crow, child, Th.Font(40), Theme.Hex("#1F3F6E"), new Vector2(0.5f, 0.5f), new Vector2(w - 120f, ch - 40f),
                FontStyle.Bold, TextAnchor.MiddleLeft);
            VoiceButton.Attach(cl.rectTransform);
            Voice.Say(child, true);

            // ebeveynler için
            Ui.Label(Ui.Row(list, "ParentsTitle", 70f), T("info.parents_title"), Th.Font(38), Theme.Hex("#5A3A10"), new Vector2(0.5f, 0.5f),
                new Vector2(w, 64f), FontStyle.Bold, TextAnchor.MiddleLeft);
            var parents = T("info.parents", App.Session != null ? App.Session.DisplayName : "");
            var ph = TextHeight(parents, Th.Font(32), w - 40f) + 20f;
            Ui.Label(Ui.Row(list, "Parents", ph), parents, Th.Font(32), Theme.Hex("#3A2508"), new Vector2(0.5f, 0.5f), new Vector2(w - 40f, ph),
                FontStyle.Normal, TextAnchor.UpperLeft);

            // belgeler (sunucuya bağlı sürümde)
            var linkRow = Ui.Row(list, "Links", 130f);
            if (LegalUrl("gizlilik") == null)
                Ui.Label(linkRow, T("info.no_server"), Th.Font(30), Th.SubtleText, new Vector2(0.5f, 0.5f), new Vector2(w, 110f));
            else
                for (var i = 0; i < LegalDocs.Length; i++)
                {
                    var d = LegalDocs[i];
                    Ui.Button(linkRow, Th, T(d.key), new Vector2((i + 0.5f) / LegalDocs.Length, 0.5f), new Vector2(w / LegalDocs.Length - 20f, 110f),
                        () => OpenLegal(LegalUrl(d.doc)), false, default, 26, false);
                }

            // yardım ve iletişim: herkese açık destek sayfası (sunucusuz sürümde de çalışır; ortak admin.md "Destek")
            var helpRow = Ui.Row(list, "Help", 130f);
            Ui.Label(helpRow, T("info.help"), Th.Font(30), Theme.Hex("#3A2508"), new Vector2(0.34f, 0.5f), new Vector2(w * 0.64f, 110f),
                FontStyle.Normal, TextAnchor.MiddleLeft);
            Ui.Button(helpRow, Th, T("info.link.help"), new Vector2(0.84f, 0.5f), new Vector2(360f, 110f),
                () => OpenLegal(SupportUrl), false, default, 28, false);
            Ui.Label(Ui.Row(list, "Version", 60f), T("info.version", App.BuildLabel), Th.Font(26), Th.SubtleText, new Vector2(0.5f, 0.5f), new Vector2(w, 56f));
            // sesli okuma atfı (seslerin yapay olduğu belirtilir): Ayarlar'ın altından buraya taşındı
            // ve bahçe modellerini üreten aracın lisans metni (MIT: metin ürünle birlikte verilir; docs/lisans/TreeGen-MIT.txt)
            foreach (var credits in new[] { T("settings.voice_credits"), T("settings.model_credits") })
            {
                var crh = TextHeight(credits, Th.Font(24), w - 40f) + 16f;
                Ui.Label(Ui.Row(list, "Credits", crh), credits, Th.Font(24), Th.SubtleText, new Vector2(0.5f, 0.5f), new Vector2(w - 40f, crh),
                    FontStyle.Normal, TextAnchor.UpperLeft);
            }
        }

        /// <summary>Bağlantı tarayıcıda açılır; önce haber verilir (hukuk/50 §10).</summary>
        private void OpenLegal(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            RectTransform box;
            var root = Modal(420f, out box, true);
            Ui.Label(box, T("info.open_browser"), Th.Font(40), Th.Text, new Vector2(0.5f, 0.66f), new Vector2(860f, 140f), FontStyle.Bold);
            Ui.Button(box, Th, T("info.cancel"), new Vector2(0.28f, 0.22f), new Vector2(320f, 110f), () => Destroy(root.gameObject), false, default, 34, false);
            Candy.Pill(box, Candy.Green, T("info.open"), new Vector2(0.72f, 0.22f), new Vector2(320f, 110f), Vector2.zero, () =>
            {
                Application.OpenURL(url);
                Destroy(root.gameObject);
            }, null, 40);
        }

        private float TextHeight(string text, int size, float width)
        {
            var probe = Ui.Label(Root, text, size, Color.white, new Vector2(0.5f, 0.5f), new Vector2(width, 10f), FontStyle.Normal, TextAnchor.UpperLeft);
            var h = probe.preferredHeight;
            Destroy(probe.gameObject);
            return Mathf.Ceil(h);
        }

        private void Choice(string title, string[] options, int selected, System.Action<int> onPick)
        {
            var row = Ui.Row(_list, title, 230f);
            Page.Note(row, Page.Plain);
            Ui.Label(row, title, Th.Font(42), Page.Ink, new Vector2(0.5f, 0.78f), new Vector2(940f, 70f), FontStyle.Bold, TextAnchor.MiddleLeft);
            var w = 900f / options.Length;
            for (var i = 0; i < options.Length; i++)
            {
                var idx = i;
                Ui.Button(row, Th, options[i], new Vector2(0.5f, 0.3f), new Vector2(w - 20f, 100f), () =>
                {
                    onPick(idx);
                    App.Save();
                    App.Route();   // yazı boyutu vb. hemen görünsün
                }, i == selected, new Vector2((i - (options.Length - 1) / 2f) * w, 0f), 38, false);
            }
        }

        private void Action(string title, string hint, System.Action onClick)
        {
            var row = Ui.Row(_list, title, 200f);
            Page.Note(row, Page.Plain);
            Ui.FitDown(Ui.Label(row, hint, Th.Font(32), Page.InkSoft, new Vector2(0.33f, 0.5f), new Vector2(560f, 160f), FontStyle.Normal, TextAnchor.MiddleLeft));
            Ui.Button(row, Th, title, new Vector2(0.8f, 0.5f), new Vector2(330f, 110f), onClick, false, default, 36, false);
        }
    }
}
