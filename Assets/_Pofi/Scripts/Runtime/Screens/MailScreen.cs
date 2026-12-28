using System.Collections.Generic;
using System.Linq;
using Pofi.Logic.App;
using Pofi.Logic.Mail;
using Pofi.UI;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Posta kutusu (H2 / Ö6, 23 Ekim 2026): ParentApp'ten gelen yazı, çıkartma, fotoğraf ve sesli mesajlar; çocuk çıkartmayla
    /// (9 yaş ve üstü yazıyla da) yanıtlar. Açınca ebeveyn mesajları okundu olur. Sözleşme: ortak/sozlesme/akislar.md P10.
    /// </summary>
    public sealed class MailScreen : ScreenBase
    {
        private RectTransform _list;
        private InputField _input;
        private Text _status;
        private bool _sending;
        private int _loadTurn, _shownTurn, _voiceTurn;   // sırası geçen yanıt (eski liste, eski ses) ekrana yazılmaz
        private readonly Dictionary<string, Object> _media = new Dictionary<string, Object>();   // indirilen resim ve sesler: ekran kapanınca bellekten de gider

        private void OnDestroy() { foreach (var o in _media.Values) if (o != null) Destroy(o); }
        private static readonly Dictionary<string, string> StickerIcons = new Dictionary<string, string>
        {
            { "heart", "ui_heart" }, { "star", "ui_star" }, { "party", "ui_gift" }, { "thumbs_up", "ui_check" }, { "love_you", "ui_heart" },
        };   // diğerleri (gülümseme, kahkaha, vay, üzgün, uykulu, sarılma, teşekkür) kodla çizilen yüz: StickerFace
        private static readonly string[] StickerColors = { "#FFB3C7", "#FFE27A", "#A8E6A1", "#FFC9A8", "#BFE3FF", "#FFD6F0", "#D9C8FF", "#C7D3E6", "#C8D9FF", "#FFDF9E", "#B8F0D8", "#FFB8B8" };

        protected override void Build()
        {
            App.Stage.SetPetVisible(false);
            Page.Desk(Root); Header(T("mail.title"));
            var write = MailBox.CanWrite(Th.Band);
            var sheet = CenterColumn("List", Mathf.Min(1400f, Ui.CanvasWidth(Root) - 60f), HeaderHeight, write ? 330f : 220f); Page.Sheet(sheet);      // mektuplar masadaki büyük kâğıtta
            var inside = Ui.Fill(sheet, "Inside"); inside.offsetMin = new Vector2(26f, 26f); inside.offsetMax = -inside.offsetMin; _list = Ui.ScrollList(inside, Vector2.zero, Vector2.one, 16f);
            _status = Ui.Label(Root, T("mail.loading"), Th.Font(40), Page.InkSoft, new Vector2(0.5f, 0.6f), new Vector2(1000f, 80f));
            BuildReply(write);
            NavBar(AppPage.Map);
            Load();
        }

        private async void Load()
        {
            var app = App; var st = app.State; var turn = ++_loadTurn;
            var list = await app.RefreshMail();
            await app.RefreshGifts();
            if (this == null) return;
            if (list == null && App.PendingGifts.Count == 0) { _status.text = T("mail.offline"); return; }
            if (turn <= _shownTurn) { if (_drawn != null && _drawnGifts != App.PendingGifts.Count) Render(_drawn); return; }      // daha yeni liste ekrana geldi: eskisi ne çizilir ne okundu sayılır
            _shownTurn = turn; Render(list ?? new List<MailMessage>()); Read(list, st);
        }

        /// <summary>Ekranda çizilen mektuplar okundu olur (hepsi çizilir: <see cref="MailBox.Shown"/> en eski okunmamıştan başlar).</summary>
        private async void Read(List<MailMessage> list, Logic.State.GameState st)
        {
            var app = App; if (list == null) return;
            if (MailBox.UnreadCount(list) > 0)
            {
                var until = (System.DateTime?)MailBox.Shown(list).Max(m => m.CreatedAt);
                int? n;
                try { n = await app.Mail.MarkReadAsync(until); } catch (System.Exception) { return; }   // çevrimdışı: sonra yeniden denenir
                if (n == null || app == null || !ReferenceEquals(st, app.State)) return;   // hata ya da başka çocuk: sayaç değişmez
                app.MailRead(until);   // çocuk bu arada adaya dönse de okundu: kutunun bayrağı iner
            }
        }

        private List<MailMessage> _drawn; private int _drawnGifts;      // ekrandaki liste ve paket sayısı: geç gelen hediye de çizilsin

        private void Render(List<MailMessage> list)
        {
            _drawn = list; _drawnGifts = App.PendingGifts.Count;
            Ui.Clear(_list);
            var gifts = App.PendingGifts.ToList();
            _status.gameObject.SetActive(list.Count == 0 && gifts.Count == 0);
            if (list.Count == 0) _status.text = T("mail.empty");
            foreach (var g in gifts) GiftCard(g);   // ebeveynin hediye paketleri en üstte (ParentApp, 27 Ekim 2026)
            foreach (var m in MailBox.Shown(list)) Bubble(m);
            Canvas.ForceUpdateCanvases();
            var sr = _list.GetComponentInParent<ScrollRect>();
            if (sr != null) sr.verticalNormalizedPosition = gifts.Count > 0 ? 1f : 0f;   // en yeni altta; açılmamış hediye varsa liste ondan başlar (26 Aralık 2026: paket üstte, ekranın dışında kalıyordu)
        }

        /// <summary>
        /// Ebeveynin Güneş Taşı ile gönderdiği hediye paketi: kimden, ne, not; "Aç" → eşya envantere (seviye kilidi yok),
        /// kart "artık senin" olur ve dolaba / ev süslemeye götürür.
        /// </summary>
        private void GiftCard(Logic.Mail.ParentGift g)
        {
            var item = App.Data.Item(g.ItemId);
            if (item == null) return;
            const float width = 1040f;
            var note = string.IsNullOrWhiteSpace(g.Note) ? null : "“" + g.Note.Trim() + "”";
            var h = note == null ? 250f : 300f;
            var row = Ui.Row(_list, "Gift " + g.Id, h);
            var box = Ui.Rect(row, "Box", new Vector2(0.5f, 0.5f), new Vector2(width, h - 14f));
            Page.Note(box, new Color(1f, 0.96f, 0.80f));
            var seal = Ui.Rect(box, "Item", new Vector2(0f, 0.5f), new Vector2(190f, 190f), new Vector2(125f, 0f));
            GoldKit.RimDisc(seal, Theme.Hex("#FFFDF5"), Theme.Hex("#F0C96A"), 6f);
            Ui.IconImage(seal, item.Id, new Vector2(0.5f, 0.5f), 150f);
            Ui.IconImage(seal, "ui_gift", new Vector2(1f, 1f), 74f, new Vector2(-14f, -14f));
            var textW = width - 250f - 300f;
            // gönderenin Okti yüzü "kimden" satırının başında (ortak durumlar.md §6a; alan yoksa varsayılan Okti)
            const float face = 76f;
            var fromW = width - 250f - face - 12f - 40f;      // "kimden" satırı düğmenin üstünde: tek satıra sığar
            Ui.ParentAvatar(box, g.FromAvatar, new Vector2(0f, 1f), face, new Vector2(250f + face * 0.5f, -50f));
            var fl = Ui.Label(box, T("mailgift.from", App.FromLabel(g.FromName)), Th.Font(36), Theme.Hex("#8A4F0E"), new Vector2(0f, 1f), new Vector2(fromW, 56f),
                FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(250f + face + 12f + fromW * 0.5f, -50f));
            fl.resizeTextForBestFit = true; fl.resizeTextMinSize = 20; fl.resizeTextMaxSize = Th.Font(36);
            Ui.Label(box, item.Name, Th.Font(44), Theme.Hex("#3A2508"), new Vector2(0f, 1f), new Vector2(textW, 64f),
                FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(250f + textW * 0.5f, -110f));
            if (note != null)
            {
                var nl = Ui.Label(box, note, Th.Font(32), Theme.Hex("#6B4A1E"), new Vector2(0f, 1f), new Vector2(textW, 90f),
                    FontStyle.Italic, TextAnchor.UpperLeft, new Vector2(250f + textW * 0.5f, -190f));
                nl.resizeTextForBestFit = true; nl.resizeTextMinSize = 22; nl.resizeTextMaxSize = Th.Font(32);
            }
            Candy.Pill(box, Candy.Green, T("mailgift.open"), new Vector2(1f, 0.5f), new Vector2(240f, 110f), new Vector2(-150f, 0f), () =>
            {
                if (!App.OpenGift(g)) return;
                Audio.Sfx.Play(Audio.SfxKind.Success);
                Confetti.Burst(App.Overlay.transform, 60, 2.2f);
                Opened(row, item, h);
            }, null, 44).gameObject.AddComponent<Pulse>();
        }

        /// <summary>Açılan paketin yeri: "artık senin" + giydir / evde süsle.</summary>
        private void Opened(RectTransform row, Logic.Data.ItemDef item, float h)
        {
            Ui.Clear(row);
            var box = Ui.Rect(row, "Box", new Vector2(0.5f, 0.5f), new Vector2(1040f, h - 14f));
            Page.Note(box, Page.Done);
            Ui.IconImage(box, item.Id, new Vector2(0f, 0.5f), 150f, new Vector2(125f, 0f));
            Ui.Label(box, T("mailgift.opened", item.Name), Th.Font(40), Theme.Hex("#2F6A1E"), new Vector2(0f, 0.5f), new Vector2(520f, 120f),
                FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(250f + 260f, 0f));
            var wear = item.IsWearable;
            Candy.Pill(box, Candy.Green, T(wear ? "mailgift.wear" : "mailgift.place"), new Vector2(1f, 0.5f), new Vector2(260f, 104f), new Vector2(-160f, 0f),
                () => App.Open(wear ? AppPage.Wardrobe : AppPage.Decorate), null, 38);
        }

        private void Bubble(MailMessage m)
        {
            var mine = !m.FromParent;
            var width = 860f;
            var text = m.Kind == MailBox.Text ? m.Body ?? "" : null;
            var bodyH = 110f;
            Text probe = null;
            if (text != null)
            {
                probe = Ui.Label(Root, text, Th.Font(40), Th.Text, new Vector2(0.5f, 0.5f), new Vector2(width - 60f, 10f), FontStyle.Normal, TextAnchor.UpperLeft);
                bodyH = Mathf.Max(70f, probe.preferredHeight + 10f);
                Destroy(probe.gameObject);
            }
            else if (m.Kind == MailBox.Sticker) bodyH = 190f;
            else if (m.Kind == MailBox.Image) bodyH = 380f;
            var h = bodyH + 90f;
            var row = Ui.Row(_list, "Msg " + m.Id, h);
            var box = Ui.Rect(row, "Bubble", new Vector2(mine ? 1f : 0f, 0.5f), new Vector2(width, h - 10f));
            box.pivot = new Vector2(mine ? 1f : 0f, 0.5f);
            // ebeveynin mesajında solda gönderenin Okti yüzü (sohbet uygulaması gibi); balon onun yanından başlar
            const float face = 116f;
            if (!mine) Ui.ParentAvatar(row, m.FromAvatar, new Vector2(0f, 1f), face, new Vector2(10f + face * 0.5f, -6f - face * 0.5f));
            box.anchoredPosition = new Vector2(mine ? -10f : 10f + face + 14f, 0f);
            Page.Note(box, mine ? Page.Waiting : Page.Plain);
            var who = mine ? App.State.PetName + " · " + T("mail.me") : (string.IsNullOrEmpty(m.FromName) ? T("mail.family") : m.FromName);
            Ui.Label(box, who + "   " + m.CreatedAt.ToLocalTime().ToString("HH:mm"), Th.Font(30), Theme.Hex(mine ? "#2B5EA8" : "#9A6B30"),
                new Vector2(0.5f, 1f), new Vector2(width - 60f, 50f), FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0f, -32f));
            var body = Ui.Rect(box, "Body", new Vector2(0.5f, 1f), new Vector2(width - 60f, bodyH), new Vector2(0f, -66f - bodyH * 0.5f));
            switch (m.Kind)
            {
                case MailBox.Text:
                    Ui.Stretch(Ui.Label(body, text, Th.Font(40), Theme.Hex("#3A2508"), new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Normal, TextAnchor.UpperLeft).rectTransform);
                    break;
                case MailBox.Sticker:
                    Sticker(body, m.Body, new Vector2(mine ? 1f : 0f, 0.5f), 170f);
                    break;
                case MailBox.Image:
                    var pic = Ui.Rect(body, "Photo", new Vector2(0.5f, 0.5f), new Vector2(width - 60f, bodyH));
                    var img = pic.gameObject.AddComponent<RawImage>(); img.color = new Color(1f, 1f, 1f, 0.25f); img.raycastTarget = false;
                    var hint = Ui.Label(pic, T("mail.photo"), Th.Font(38), Th.SubtleText, new Vector2(0.5f, 0.5f), new Vector2(600f, 80f));
                    LoadPhoto(m.MediaPath, img, hint);
                    break;
                case MailBox.Audio:
                    var secs = Mathf.Max(1, Mathf.RoundToInt(m.DurationMs / 1000f));
                    Ui.Button(body, Th, T("mail.voice", secs), new Vector2(mine ? 0.75f : 0.25f, 0.5f), new Vector2(420f, 96f), () => PlayVoice(m.MediaPath), true, default, 36, false);
                    break;
            }
        }

        private void Sticker(RectTransform parent, string key, Vector2 anchor, float size)
        {
            var idx = System.Array.FindIndex(MailBox.Stickers, s => s.Key == key);
            var c = Ui.Rect(parent, "Sticker " + key, anchor, new Vector2(size, size));
            c.pivot = anchor;
            var disc = c.gameObject.AddComponent<Image>(); disc.sprite = GoldKit.GoldDisc; disc.raycastTarget = false; disc.color = Color.Lerp(Color.white, Theme.Hex(StickerColors[Mathf.Max(0, idx) % StickerColors.Length]), 0.6f);      // ahşap kenarlı renkli pul
            // Tepsideki küçük çıkartmada yazı okunmuyordu (telefonda ~5 px; tasarım turu 24 Ekim 2026): orada yalnız resim, büyük
            // çıkartmada resim + okunur boyda ad. Tepside ad uzun basınca görünür (E4 bilgi).
            var labeled = size >= 140f;
            var y = labeled ? 0.6f : 0.5f;
            var k = labeled ? 1f : 1.18f;
            var pic = Ui.Icon("stk_" + key) != null ? "stk_" + key : StickerIcons.TryGetValue(key ?? "", out var own) ? own : null;
            if (pic != null) { disc.color = Color.clear; Ui.IconImage(c, pic, new Vector2(0.5f, labeled ? 0.62f : 0.5f), size * (labeled ? 0.72f : 0.94f)); }      // resmin kendisi çıkartma: arkasına disk konmaz
            else if (StickerIcons.TryGetValue(key ?? "", out var icon)) Ui.IconImage(c, icon, new Vector2(0.5f, y), size * 0.55f * k);
            else if (StickerFace.For(key) is Sprite face)
            {
                var f = Ui.Rect(c, "Face", new Vector2(0.5f, y), new Vector2(size * 0.58f * k, size * 0.58f * k));
                var fi = f.gameObject.AddComponent<Image>(); fi.sprite = face; fi.preserveAspect = true; fi.raycastTarget = false;
            }
            if (labeled) Ui.Label(c, MailBox.StickerLabel(key), Th.Font(Mathf.Max(26, (int)(size * 0.15f))), Theme.Hex("#3A2508"), new Vector2(0.5f, 0.2f), new Vector2(size + 60f, size * 0.32f), FontStyle.Bold);
        }

        private void BuildReply(bool write)
        {
            var bar = Ui.Rect(Root, "Reply", new Vector2(0.5f, 0f), new Vector2(Mathf.Min(1500f, Ui.CanvasWidth(Root) - 60f), write ? 312f : 180f), new Vector2(0f, write ? 180f : 114f));
            Page.Sheet(bar).raycastTarget = true;
            for (var i = 0; i < MailBox.Stickers.Length; i++)
            {
                var key = MailBox.Stickers[i].Key;
                var x = 0.03f + 0.94f * (i + 0.5f) / MailBox.Stickers.Length;      // ilk ve son yüz kâğıdın kenarına değmesin
                var holder = Ui.Rect(bar, "S" + i, new Vector2(x, write ? 0.7f : 0.5f), new Vector2(118f, 118f));
                Sticker(holder, key, new Vector2(0.5f, 0.5f), 104f);
                var hit = holder.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0.001f);
                var b = holder.gameObject.AddComponent<Button>(); b.targetGraphic = hit; b.transition = Selectable.Transition.None;
                holder.gameObject.AddComponent<PressBounce>();
                LongPressInfo.Add(holder.gameObject, MailBox.StickerLabel(key));   // küçük çıkartmanın adı: uzun bas
                b.onClick.AddListener(() => Send(MailBox.Sticker, key));
            }
            if (!write) return;
            _input = Ui.Input(bar, Th, T("mail.write"), new Vector2(0.4f, 0.25f), new Vector2(1000f, 118f), MailBox.ChildTextMax, InputField.ContentType.Standard, 40);
            KeyboardLift.On(bar, (RectTransform)_input.transform);
            Ui.Button(bar, Th, T("mail.send"), new Vector2(0.86f, 0.25f), new Vector2(260f, 118f), () => Send(MailBox.Text, _input.text), true, default, 40, false);
        }

        private async void Send(string kind, string body)
        {
            if (_sending) return;
            var err = MailBox.Check(kind, body, Th.Band);
            if (err != null)
            {
                Toast.Post(App.Overlay.transform, Th, err == "empty" ? T("mail.err_empty") : err == "too_long" ? T("mail.err_too_long") : T("mail.err_not_allowed"));
                return;
            }
            _sending = true; var app = App; var st = app.State;
            MailSend r;
            try { r = await app.Mail.SendAsync(kind, kind == MailBox.Text ? body.Trim() : body); }
            catch (System.Exception) { r = new MailSend { Ok = false, Error = "offline" }; }
            finally { _sending = false; }
            if (r.Ok && st != null && ReferenceEquals(st, app.State)) app.RecordActivity("mail_sent");      // çocuk yanıtı beklemeden adaya dönse de sayılır
            if (this == null) return;
            if (!r.Ok) { Toast.Post(App.Overlay.transform, Th, T(r.Error == "offline" ? "mail.offline" : "mail.err_server")); return; }
            Audio.Sfx.Play(Audio.SfxKind.Whoosh);
            if (_input != null && kind == MailBox.Text && _input.text == body) _input.text = "";      // bu arada yeni bir şey yazmaya başladıysa silinmez
            var turn = ++_loadTurn;
            var list = await App.RefreshMail();
            if (this != null && list != null && turn > _shownTurn) { _shownTurn = turn; Render(list); Read(list, App.State); }
        }

        private async void LoadPhoto(string path, RawImage img, Text hint)
        {
            void Put(Texture tex)
            {
                img.texture = tex; img.color = Color.white; hint.gameObject.SetActive(false);
                var rt = img.rectTransform; var k = Mathf.Min(rt.sizeDelta.x / tex.width, rt.sizeDelta.y / tex.height);
                rt.sizeDelta = new Vector2(tex.width * k, tex.height * k);
            }
            if (string.IsNullOrEmpty(path)) { hint.text = T("mail.photo_later"); return; }      // yolu boş gelen fotoğraf
            if (_media.TryGetValue(path, out var had) && had is Texture old) { Put(old); return; }      // liste yeniden çizilince aynı fotoğraf yeniden inmez
            var url = await App.Mail.MediaUrlAsync(path);
            if (this == null || img == null) return;
            if (url == null) { hint.text = T("mail.photo_later"); return; }
            using (var req = UnityWebRequestTexture.GetTexture(url))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await System.Threading.Tasks.Task.Yield();
                if (this == null || img == null) return;
                if (req.result != UnityWebRequest.Result.Success) { hint.text = T("mail.photo_later"); return; }
                Object got = DownloadHandlerTexture.GetContent(req);
                if (_media.TryGetValue(path, out var twin)) { Destroy(got); got = twin; } else _media[path] = got;
                Put((Texture)got);
            }
        }

        private AudioSource _voice;

        private async void PlayVoice(string path)
        {
            var turn = ++_voiceTurn;
            if (string.IsNullOrEmpty(path)) { Toast.Post(App.Overlay.transform, Th, T("mail.voice_later")); return; }
            void Play(AudioClip clip) { if (_voice == null) _voice = gameObject.AddComponent<AudioSource>(); _voice.clip = clip; _voice.Play(); }
            if (_media.TryGetValue(path, out var had) && had is AudioClip old) { Play(old); return; }
            var url = await App.Mail.MediaUrlAsync(path);
            if (this == null || turn != _voiceTurn) return;   // bu arada başka sesli mektuba dokunuldu
            if (url == null) { Toast.Post(App.Overlay.transform, Th, T("mail.voice_later")); return; }
            using (var req = UnityWebRequestMultimedia.GetAudioClip(url, AudioType.UNKNOWN))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await System.Threading.Tasks.Task.Yield();
                if (this == null || turn != _voiceTurn) return;
                if (req.result != UnityWebRequest.Result.Success) { Toast.Post(App.Overlay.transform, Th, T("mail.voice_later")); return; }
                var clip = DownloadHandlerAudioClip.GetContent(req); _media[path] = clip; Play(clip);
            }
        }
    }

    /// <summary>
    /// Çıkartma yüzleri (H2): simgesi olmayan duygular için kodla çizilen sarı yüz (göz + ağız biçimi duyguya göre, yanak pembesi).
    /// 128 px, 2×2 örnekle yumuşak kenar; bir kez çizilir, saklanır.
    /// </summary>
    public static class StickerFace
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static readonly string[] Kinds = { "smile", "laugh", "wow", "sad", "sleepy", "hug", "thanks" };

        public static Sprite For(string key)
        {
            if (key == null || System.Array.IndexOf(Kinds, key) < 0) return null;
            if (Cache.TryGetValue(key, out var sp) && sp != null) return sp;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "sticker_" + key };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var acc = new Color(0f, 0f, 0f, 0f);
                    for (var sy = 0; sy < 2; sy++)
                        for (var sx = 0; sx < 2; sx++)
                        {
                            var u = ((x + 0.25f + sx * 0.5f) / n) * 2f - 1f;
                            var v = ((y + 0.25f + sy * 0.5f) / n) * 2f - 1f;
                            var c = Sample(key, u, v);
                            acc += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        }
                    acc /= 4f;
                    px[y * n + x] = acc.a > 0.001f ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : new Color(0f, 0f, 0f, 0f);
                }
            tex.SetPixels32(px); tex.Apply();
            return Cache[key] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        private static readonly Color Skin = new Color(1f, 0.84f, 0.29f), Rim = new Color(0.91f, 0.62f, 0.2f), Ink = new Color(0.29f, 0.17f, 0.05f),
            Blush = new Color(1f, 0.55f, 0.55f), Mouth = new Color(0.6f, 0.18f, 0.2f), Tongue = new Color(1f, 0.5f, 0.55f);

        private static Color Sample(string k, float u, float v)
        {
            var r = Mathf.Sqrt(u * u + v * v);
            if (r > 0.94f) return new Color(0f, 0f, 0f, 0f);
            var c = r > 0.86f ? Rim : Color.Lerp(Skin, Color.white, Mathf.Clamp01(0.35f - Dist(u, v, -0.3f, 0.38f) * 1.2f));   // sol üst parıltı
            var happyEyes = k == "laugh" || k == "hug" || k == "thanks";
            var blush = k == "hug" || k == "thanks" || k == "laugh";
            if (blush && (Dist(u, v, -0.52f, -0.16f) < 0.14f || Dist(u, v, 0.52f, -0.16f) < 0.14f)) c = Color.Lerp(c, Blush, 0.75f);
            // gözler
            for (var side = -1; side <= 1; side += 2)
            {
                var ex = side * 0.32f;
                if (happyEyes || k == "sleepy")
                {
                    // ∩ (mutlu) ya da ∪ (uykulu) kapalı göz: yay çizgisi
                    var cy = k == "sleepy" ? 0.22f : 0.12f;
                    var d = Mathf.Abs(Dist(u, v, ex, cy) - 0.12f);
                    var upper = k == "sleepy" ? v < cy : v > cy;
                    if (d < 0.035f && upper) c = Ink;
                }
                else
                {
                    var ry = k == "wow" ? 0.15f : 0.13f; var rx = k == "wow" ? 0.12f : 0.09f;
                    var ey = k == "sad" ? 0.12f : 0.18f;
                    var q = Mathf.Pow((u - ex) / rx, 2f) + Mathf.Pow((v - ey) / ry, 2f);
                    if (q < 1f) c = Ink;
                    if (Mathf.Pow((u - ex + rx * 0.35f) / (rx * 0.35f), 2f) + Mathf.Pow((v - ey - ry * 0.35f) / (ry * 0.35f), 2f) < 1f) c = Color.white;   // göz ışığı
                    if (k == "sad" && Mathf.Abs((v - 0.36f) - side * (u - ex) * -0.35f) < 0.03f && Mathf.Abs(u - ex) < 0.13f) c = Ink;   // eğik kaş
                }
            }
            // ağız
            switch (k)
            {
                case "smile": case "hug": case "thanks":
                    if (Mathf.Abs(Dist(u, v, 0f, 0.02f) - 0.42f) < 0.045f && v < -0.18f) c = Ink;
                    break;
                case "laugh":
                    if (Dist(u, v, 0f, -0.14f) < 0.4f && v < -0.14f) c = Dist(u, v, 0f, -0.62f) < 0.2f ? Tongue : Mouth;
                    break;
                case "wow":
                    if (Mathf.Pow(u / 0.13f, 2f) + Mathf.Pow((v + 0.38f) / 0.17f, 2f) < 1f) c = Mouth;
                    break;
                case "sad":
                    if (Mathf.Abs(Dist(u, v, 0f, -0.78f) - 0.36f) < 0.045f && v > -0.5f) c = Ink;
                    break;
                case "sleepy":
                    if (Mathf.Pow(u / 0.09f, 2f) + Mathf.Pow((v + 0.36f) / 0.07f, 2f) < 1f) c = Mouth;
                    break;
            }
            if (k == "thanks")
            {
                // teşekkür: sağ üstte küçük kalp ((x²+y²−1)³ − x²y³ < 0)
                var hx = (u - 0.5f) / 0.2f; var hy = (v - 0.46f) / 0.2f; var a = hx * hx + hy * hy - 1f;
                if (a * a * a - hx * hx * hy * hy * hy < 0f) c = new Color(0.93f, 0.25f, 0.32f);
            }
            return c;
        }

        private static float Dist(float u, float v, float x, float y) => Mathf.Sqrt((u - x) * (u - x) + (v - y) * (v - y));
    }
}
