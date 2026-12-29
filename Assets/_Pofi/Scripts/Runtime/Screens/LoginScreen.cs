using System;
using Pofi.Core;
using Pofi.Logic.Auth;
using Pofi.Logic.Services;
using Pofi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Pofi.Screens
{
    /// <summary>
    /// Kodla giriş (FR-AUTH-1): ebeveynin ParentApp'te ürettiği 6 karakterlik kod. Hatalı denemede bekleme süresi artar.
    /// Görünüş oyunun içindeki pencere diliyle aynı (24 Ekim 2026, kullanıcı; "E · Altın Atölye"): krem kart, üst kenarında
    /// mavi kurdele başlık, altı harf yuvası, tek yeşil ana düğme, Baloo 2. Arkada canlı koy (<see cref="World.CoveSet"/>), solda Okti (dokununca dans eder).
    /// QR (26 Ekim 2026, ortak akislar §2.0): iOS uygulamasında "QR okut" düğmesi (kamera okur, kod kutuya yazılır ve giriş başlar);
    /// tarayıcı/bilgisayarda düğme yok, kod yazılır. Telefonun kendi kamerasıyla okutulan bağlantı (<see cref="DeepLink"/>) kodu yalnız
    /// kutuya yazar: çocuk "Adaya gir"e basar.
    /// </summary>
    public sealed class LoginScreen : ScreenBase
    {
        private static readonly Color Ink = new Color(0.42f, 0.25f, 0.06f), InkSoft = new Color(0.54f, 0.35f, 0.13f),
            Error = new Color(0.78f, 0.16f, 0.16f);

        private InputField _code;
        private Button _go;
        private Pulse _goPulse;
        private Text _error;
        private RectTransform _demoHint;
        private readonly Image[] _tiles = new Image[ChildCode.Length]; private readonly Text[] _letters = new Text[ChildCode.Length];
        private bool _busy;
        private string _refused;   // son reddedilen kod

        protected override void Build()
        {
            App.Stage.SetScene(World.CoveSet.Build, World.Nature.Begin);   // canlı koy (23 Aralık 2026)
            App.Stage.AllowDrag = true; App.Stage.Tapped = pos => { if (App.Stage.PetHit(pos)) App.Stage.Dance(); };
            // Yatay: solda pet (kumda), sağda kod kartı
            PetCamera(0.3f, 0.13f, 0.8f);
            MusicButton.Place(MusicButton.Corner);      // iPad'de logodaki arkadaşın üstüne biniyordu (28 Aralık 2026)
            App.Stage.ShowPet(Logic.App.PetRoster.PickList(App.Data)[0], Logic.Progression.GrowthStage.Yavru);   // ilk karşılaşılan arkadaş (Seki), çocuk boyunda

            var login = Ui.FitLayer(Root, "Login", 1920f);
            // oyun adı: oyun yazı tarzında (tanışma ekranı başlığıyla aynı), müzik düğmesinin altında kalır
            if (!Logo(login, new Vector2(0.72f, 0.866f), 258f)) Candy.Caption(login, T("auth.title"), 104, new Vector2(0.72f, 0.84f), new Vector2(1000f, 140f), Vector2.zero, Candy.Deep(Candy.Orange));

            // pencere: oyundaki pencerelerle aynı krem kart + mavi kurdele başlık
            var card = Ui.Rect(login, "Card", new Vector2(0.72f, 0.40f), new Vector2(880f, 600f));
            Candy.Shell(card, new Color(1f, 0.99f, 0.96f));   // gövdenin görünmez dokunma yüzeyi: karta dokunuş peti çevirmez
            ModalTitle(card, T("auth.code_prompt"));
            Ui.Label(card, T("auth.code_hint"), 32, InkSoft, new Vector2(0.5f, 0.8f), new Vector2(760f, 56f), FontStyle.Bold);

            _code = CodeField(card, new Vector2(0.5f, 0.56f), new Vector2(790f, 158f));
            _code.onValueChanged.AddListener(OnTyped);
            KeyboardLift.On(card, (RectTransform)_code.transform);
            // kutudan çıkmak da bu olayı çağırır: az önce reddedilen kod "QR okut"a basınca yeniden gönderilip düğmeyi yutmasın
            _code.onEndEdit.AddListener(_ => { var c = ChildCode.Normalize(_code.text); if (c != _refused && c != _linked && ChildCode.IsWellFormed(c)) Submit(); });
            _error = Ui.Label(card, "", 30, Error, new Vector2(0.5f, 0.334f), new Vector2(780f, 84f), FontStyle.Bold);

            var qr = QrScanner.Available;
            _go = Candy.Pill(card, Candy.Green, T("auth.button"), new Vector2(0.5f, 0.14f), new Vector2(qr ? 460f : 560f, 128f), new Vector2(qr ? 150f : 0f, 0f), Submit, null, 54);
            _goPulse = _go.gameObject.AddComponent<Pulse>();
            if (qr) Candy.Pill(card, new Color(1f, 0.96f, 0.86f), T("auth.qr_button"), new Vector2(0.5f, 0.14f), new Vector2(300f, 112f), new Vector2(-250f, 0f), ScanQr, "ui_qr", 40);
            SetReady(false);
            var pending = DeepLink.Take();
            if (pending != null) Prefill(pending);
            DeepLink.Arrived += OnDeepLink;

            // Önizleme Mock arka uçla çalışır: deneme kodlarını göster.
            if (App.Router.DemoCodesEnabled)
            {
                // dokunulan kod yazılmış sayılır (26 Aralık 2026: telefondaki önizlemede klavye açılmayınca girilemiyordu)
                _demoHint = Ui.Rect(login, "Deneme", new Vector2(0.72f, 0.06f), new Vector2(1100f, 80f));
                var codes = new[] { ("K4K4K4", "5 ve altı"), ("A1A1A1", "6-8"), ("B2B2B2", "9-12"), ("C3C3C3", "13+") };
                for (var i = 0; i < codes.Length; i++)
                {
                    var code = codes[i].Item1;
                    Candy.Pill(_demoHint, Candy.Blue, code + "  " + codes[i].Item2, new Vector2(0.5f, 0.5f), new Vector2(268f, 66f), new Vector2((i - 1.5f) * 276f, 0f), () => { if (_busy) return; _code.text = code; Submit(); }, null, 26);
                }
                OnRectTransformDimensionsChange();
            }
            Footer();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_demoHint != null)
                _demoHint.anchoredPosition = Ui.CanvasWidth(Root) < 1920f ? new Vector2(-32f, 0f) : Vector2.zero;
        }

        /// <summary>Oyunun logosu (Resources/Art/logo); dosya yoksa yazı kalır.</summary>
        public static bool Logo(RectTransform parent, Vector2 anchor, float height)
        {
            var tex = Resources.Load<Texture2D>("Art/logo"); if (tex == null) return false; var rt = Ui.Rect(parent, "Logo", anchor, new Vector2(height * tex.width / tex.height, height)); var im = rt.gameObject.AddComponent<RawImage>(); im.texture = tex; im.raycastTarget = false; return true;
        }

        /// <summary>
        /// Altı harf yuvası (23 Aralık 2026): ahşaba oyulmuş altı kâğıt fiş; yazılan harf fişine sekerek düşer, sıradaki yuva parlar. Asıl yazı kutusu
        /// görünmezdir ve bütün sırayı kaplar: nereye dokunulursa dokunulsun klavye açılır.
        /// </summary>
        private InputField CodeField(RectTransform parent, Vector2 anchor, Vector2 size)
        {
            var rt = Ui.Rect(parent, "Code", anchor, size); var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(1f, 1f, 1f, 0f); var step = size.x / ChildCode.Length; var tile = new Vector2(step - 18f, size.y);
            for (var i = 0; i < ChildCode.Length; i++)
            {
                var t = Ui.Rect(rt, "Slot" + i, new Vector2(0.5f, 0.5f), tile, new Vector2((i - (ChildCode.Length - 1) * 0.5f) * step, 0f)); Ui.Panel(Ui.Rect(t, "Rim", new Vector2(0.5f, 0.5f), tile + new Vector2(10f, 10f), new Vector2(0f, -3f)), new Color(0.42f, 0.25f, 0.11f), 32f).raycastTarget = false; Ui.Panel(Ui.Rect(t, "Wood", new Vector2(0.5f, 0.5f), tile + new Vector2(6f, 6f)), new Color(0.72f, 0.49f, 0.26f), 30f).raycastTarget = false; Ui.Panel(Ui.Rect(t, "Well", new Vector2(0.5f, 0.5f), tile - new Vector2(4f, 4f)), new Color(0.80f, 0.66f, 0.42f), 26f).raycastTarget = false;
                _tiles[i] = Ui.Panel(Ui.Rect(t, "Face", new Vector2(0.5f, 0.5f), tile - new Vector2(10f, 16f), new Vector2(0f, -5f)), SlotOff, 23f); _tiles[i].raycastTarget = false; _letters[i] = Ui.Label(t, "", 92, Ink, new Vector2(0.5f, 0.49f), tile, FontStyle.Bold); _letters[i].raycastTarget = false;
            }
            var field = rt.gameObject.AddComponent<InputField>(); field.targetGraphic = hit; field.transition = Selectable.Transition.None; var txt = Ui.Label(rt, "", 20, new Color(0f, 0f, 0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero); Ui.Stretch(txt.rectTransform); txt.supportRichText = false; txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.raycastTarget = false;
            field.textComponent = txt; field.characterLimit = ChildCode.Length; field.contentType = InputField.ContentType.Alphanumeric; field.lineType = InputField.LineType.SingleLine; field.customCaretColor = true; field.caretColor = new Color(0f, 0f, 0f, 0f); field.selectionColor = new Color(0f, 0f, 0f, 0f); return field;
        }
        private static readonly Color SlotOff = new Color(0.99f, 0.95f, 0.84f), SlotNext = new Color(1f, 0.90f, 0.60f), SlotOn = new Color(1f, 0.985f, 0.93f);

        private int _shown;
        private void SetPips(string code)
        {
            for (var i = 0; i < _tiles.Length; i++) { var has = i < code.Length; var c = has ? code[i].ToString() : ""; if (_letters[i].text != c) { _letters[i].text = c; if (has) Bump.Play(_letters[i].transform, 0.5f); } _tiles[i].color = has ? SlotOn : i == code.Length ? SlotNext : SlotOff; }
            if (code.Length > _shown) { Audio.Sfx.Note(Mathf.Min(4, code.Length - 1), false); if (code.Length == ChildCode.Length) App.Stage.Hop(); } _shown = code.Length;
        }
        private void Update() { if (_busy || _code == null || _code.text.Length >= _tiles.Length) return; var im = _tiles[_code.text.Length]; im.color = Color.Lerp(SlotOff, SlotNext, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.6f)); }

        private void SetReady(bool ready)
        {
            _go.interactable = ready;
            _goPulse.enabled = ready;
            if (!ready) _go.transform.localScale = Vector3.one;
        }

        private void OnTyped(string raw)
        {
            var norm = ChildCode.Normalize(raw);
            if (norm != raw) { _code.SetTextWithoutNotify(norm); _code.caretPosition = norm.Length; }
            SetPips(norm);
            SetReady(!_busy && ChildCode.IsWellFormed(norm));
            _error.text = "";
        }

        private async void Submit()
        {
            if (_busy) return;
            var code = ChildCode.Normalize(_code.text);
            if (!ChildCode.IsWellFormed(code)) return;
            _busy = true; _code.interactable = false;      // yanıt gelene kadar kod değişmez: gelen yanıt ekrandaki koda ait
            SetReady(false);
            AuthResult r;
            try { r = await App.Auth.SignInWithCodeAsync(code); }
            catch (Exception e) { Debug.LogException(e); r = AuthResult.Fail(AuthErrorKind.Unknown); }
            _busy = false;
            if (this == null) return;   // ekran bu arada kapandı
            if (r.Ok)
            {
                App.OnSignedIn(r.Session);
                return;
            }
            _refused = code; _code.interactable = true;
            Note(ErrorText(r.Error), true);
            SetReady(true);
            App.Stage.Hop();
            OnDeepLink();      // denerken gelen bağlantı
        }

        private void OnDisable() { DeepLink.Arrived -= OnDeepLink; if (App != null && App.Stage != null) App.Stage.Tapped = null; }

        private void OnDeepLink()
        {
            if (this == null || _busy) return;
            var c = DeepLink.Take();
            if (c != null) Prefill(c);
        }

        /// <summary>Bağlantıdan gelen kod: kutuya yazılır, giriş başlamaz (çocuk basar).</summary>
        private void Prefill(string code)
        {
            _linked = code; _code.text = code;   // OnTyped: harf yuvaları + düğme hazır
            Note(T("auth.qr_ready"), false);
            Bump.Play(_go.transform, 0.3f);
        }

        private string _linked;      // bağlantıdan yazılan kod: kutudan çıkmak onu göndermez, çocuk düğmeye basar

        private const string QrGateKey = "pofi.qr.gate";

        /// <summary>
        /// Uygulama içi QR: okunan kod kutuya yazılır ve giriş hemen başlar (çocuk bilerek okuttu). Kamera ilk kez istenmeden önce
        /// ebeveyn kapısı (ClinicApp/ParentApp ile ortak karar, 26 Ekim 2026: "kamera izni ebeveyn kapısı kuralına uygun"); geçildikten
        /// sonra bu cihazda yeniden sorulmaz (izin sistemde kalır).
        /// </summary>
        private void ScanQr()
        {
            if (_busy) return;
            if (PlayerPrefs.GetInt(QrGateKey, 0) == 1) { OpenScanner(); return; }
            ParentGate(() => { PlayerPrefs.SetInt(QrGateKey, 1); PlayerPrefs.Save(); OpenScanner(); }, msg => Note(msg, true));
        }

        private void OpenScanner()
        {
            if (_busy || this == null) return;
            QrScanner.Scan(T("auth.qr_title"), T("auth.qr_cancel"), T("auth.qr_hint"), (text, reason) =>
            {
                if (this == null) return;
                if (text == null)
                {
                    if (reason == "denied") Note(T("auth.qr_denied"), true);
                    else if (reason == "nocamera") Note(T("auth.qr_nocamera"), true);
                    else if (reason == "failed") Note(T("auth.qr_failed"), true);
                    return;
                }
                var code = ChildCode.FromScan(text);
                if (code == null) { Note(T(ChildCode.IsDownloadLink(text) ? "auth.qr_download" : "auth.qr_wrong"), true); App.Stage.Hop(); return; }
                _code.text = code;
                Submit();
            });
        }

        private void Note(string text, bool error)
        {
            _error.color = error ? Error : new Color(0.18f, 0.5f, 0.16f);
            _error.text = text;
        }

        private string ErrorText(AuthErrorKind e)
        {
            switch (e)
            {
                case AuthErrorKind.Throttled:
                    var secs = (int)Math.Ceiling(App.Router.ThrottleRemaining(DateTime.UtcNow).TotalSeconds);
                    return T("auth.throttled", Math.Max(1, secs));
                case AuthErrorKind.Revoked: return T("auth.revoked");
                case AuthErrorKind.SessionEnded: return T("auth.session_ended");
                case AuthErrorKind.Network: return T("auth.offline");
                case AuthErrorKind.CodeExpired: return T("auth.expired");
                case AuthErrorKind.CodeUsed: return T("auth.used");
                default: return T("auth.invalid");
            }
        }
    }
}
