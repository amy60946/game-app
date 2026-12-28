using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Pofi.Logic.Auth;
using Pofi.Logic.Profile;

namespace Pofi.Logic.Services.Supabase
{
    public sealed class HttpReply
    {
        public int Status;
        private string _body = "";
        /// <summary>Hiç null olmaz (gövdesiz yanıt boş yazıdır): okuyanlar tek tek denetlemesin.</summary>
        public string Body { get => _body; set => _body = value ?? ""; }
    }

    /// <summary>HTTP soyutlaması: Unity'de UnityWebRequest, testlerde sahte. Ağ hatasında Status = 0.</summary>
    public interface IHttp
    {
        Task<HttpReply> SendAsync(string method, string url, IDictionary<string, string> headers, string body, CancellationToken ct);
    }

    /// <summary>
    /// Gerçek giriş (FR-AUTH): Supabase anonim oturum + ebeveyn uygulamasındaki redeem_child_code fonksiyonu.
    /// Yenileme anahtarı cihazda güvenli saklanır; açılışta sessizce yenilenir (FR-AUTH-2).
    /// Yayınlanabilir (anon) anahtar dışında hiçbir gizli bilgi istemcide yoktur.
    /// </summary>
    public sealed class SupabaseAuthService : IAuthService
    {
        public const string RefreshKey = "pofi.refresh_token";
        public const string ChildKey = "pofi.child";

        private readonly string _url;
        private readonly string _anonKey;
        private readonly IHttp _http;
        private readonly ISecureStore _store;
        private readonly LoginThrottle _throttle = new LoginThrottle();
        private readonly Func<DateTime> _clock;

        public string AccessToken { get; private set; }
        public string UserId { get; private set; }
        public ChildSession Current { get; private set; }
        public LoginThrottle Throttle => _throttle;

        /// <summary>Erişim anahtarının bitiş zamanı (UTC). Bilinmiyorsa DateTime.MinValue.</summary>
        public DateTime AccessExpiresUtc { get; private set; }

        public SupabaseAuthService(string url, string anonKey, IHttp http, ISecureStore store, Func<DateTime> utcClock = null)
        {
            _url = url.TrimEnd('/');
            _anonKey = anonKey;
            _http = http;
            _store = store;
            _clock = utcClock ?? (() => DateTime.UtcNow);
        }

        private Dictionary<string, string> Headers(bool authed = true)
        {
            var h = new Dictionary<string, string> { ["apikey"] = _anonKey, ["Content-Type"] = "application/json" };
            if (authed && AccessToken != null) h["Authorization"] = "Bearer " + AccessToken;
            return h;
        }

        /// <summary>false: yanıt oturum taşımıyor (araya giren sayfa, bozuk yanıt); eldeki oturuma dokunulmaz.</summary>
        private bool TakeSession(string body)
        {
            var s = Read(body); if (s == null || s["access_token"]?.Type != JTokenType.String) return false;
            TakeSession(s); return true;
        }

        private void TakeSession(JObject s)
        {
            AccessToken = (string)s["access_token"];
            UserId = s["user"] is JObject user ? (string)user["id"] : UserId;
            var expiresAt = (long?)s["expires_at"];
            var expiresIn = (long?)s["expires_in"];
            AccessExpiresUtc = expiresAt.HasValue ? DateTimeOffset.FromUnixTimeSeconds(expiresAt.Value).UtcDateTime
                : expiresIn.HasValue ? _clock().AddSeconds(expiresIn.Value) : _clock().AddMinutes(50);
            var refresh = (string)s["refresh_token"];
            if (!string.IsNullOrEmpty(refresh)) _store.Set(RefreshKey, refresh);
        }

        /// <summary>
        /// iPhone'da Anahtar Zinciri uygulama silinince silinmez: yeniden kurulan oyunda sahibi olmayan eski yenileme anahtarı kalırdı.
        /// Çocuk bilgisi yoksa o anahtar hiçbir işe yaramaz, silinir (güvenlik turu, 28 Aralık 2026).
        /// </summary>
        public void DropOrphan()
        {
            if (Current == null && string.IsNullOrEmpty(_store.Get(ChildKey)) && !_store.Exists(ChildKey) && !string.IsNullOrEmpty(_store.Get(RefreshKey))) _store.Delete(RefreshKey);
        }

        public async Task<ChildSession> RestoreAsync(CancellationToken ct = default)
        {
            var refresh = _store.Get(RefreshKey);
            var child = _store.Get(ChildKey);
            if (string.IsNullOrEmpty(refresh) || string.IsNullOrEmpty(child)) return null;
            var r = await _http.SendAsync("POST", _url + "/auth/v1/token?grant_type=refresh_token", Headers(false),
                JsonConvert.SerializeObject(new { refresh_token = refresh }), ct);
            try { Current = JsonConvert.DeserializeObject<StoredChild>(child)?.ToSession(); } catch (JsonException) { Current = null; }
            if (Current == null) return null;      // cihazdaki oturum bilgisi bozuk: açılış durmaz, giriş ekranı gelir
            if (!SessionGone(r)) { if (r.Status < 200 || r.Status >= 300) return Current; }   // çevrimdışı, geçici hata (408/429/5xx): yerel oturumla devam (FR-AUTH-2)
            else { Current = null; return null; }   // yalnız 400/401/403: yenileme anahtarı geçersiz
            TakeSession(r.Body);      // okunamayan yanıt: çevrimdışı gibi sürer, sonraki eşitlemede yenilenir
            return Current;
        }

        /// <summary>
        /// Erişim anahtarı (1 saat geçerli) bitmek üzereyse ya da hiç yoksa (çevrimdışı açılış) yeniler.
        /// Senkrondan önce çağrılır. Ağ yoksa false; sunucu yenilemeyi reddederse false (oturum ValidateAsync ile denetlenir).
        /// </summary>
        public async Task<bool> EnsureFreshAsync(CancellationToken ct = default)
        {
            if (Current == null) return false;
            if (AccessToken != null && _clock() < AccessExpiresUtc - TimeSpan.FromMinutes(5)) return true;
            var refresh = _store.Get(RefreshKey);
            if (string.IsNullOrEmpty(refresh)) return false;
            var owner = Current;
            var r = await _http.SendAsync("POST", _url + "/auth/v1/token?grant_type=refresh_token", Headers(false),
                JsonConvert.SerializeObject(new { refresh_token = refresh }), ct);
            // Yanıt gelene dek çıkış ya da başka çocuk girişi olduysa sonuç uygulanmaz (yeni oturumun anahtarı ezilmez)
            if (Current != owner || _store.Get(RefreshKey) != refresh) return false;
            if (SessionGone(r)) { RefreshRejected = true; return false; }   // kalıcı ret: yeniden kodla girilmeli
            if (r.Status < 200 || r.Status >= 300) return false;
            if (!TakeSession(r.Body)) return false;      // araya giren sayfa (okul, otel ağı): oturum sürer, sonra yeniden denenir
            RefreshRejected = false;
            return true;
        }

        /// <summary>Oyun açıkken yenileme anahtarı kalıcı reddedildi (400/401/403): oyun giriş ekranına döner.</summary>
        public bool RefreshRejected { get; private set; }

        /// <summary>Yalnız 400/401/403 oturumu bitirir; 408, 429 ve 5xx geçicidir.</summary>
        public static bool SessionGone(int status) => status == 400 || status == 401 || status == 403;

        /// <summary>
        /// Ret gerçekten bizim sunucudan mı? Okul, otel ya da ebeveyn filtresi aynı kodlarla kendi sayfasını (HTML) döndürür;
        /// o yanıt oturumu bitirmez, yoksa çocuk giriş ekranına düşer ve ebeveynden yeni kod gerekir (güvenlik turu, 28 Aralık 2026).
        /// </summary>
        public static bool SessionGone(HttpReply r) => SessionGone(r.Status) && Read(r.Body) != null;

        /// <summary>Yanıt okunabilen bir JSON nesnesiyse o, değilse null (hata fırlatmaz).</summary>
        private static JObject Read(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return null;
            try { return JToken.Parse(body) as JObject; } catch (JsonException) { return null; }
        }

        public async Task<AuthResult> SignInWithCodeAsync(string code, CancellationToken ct = default)
        {
            var now = _clock();
            if (!_throttle.CanTry(now)) return AuthResult.Fail(AuthErrorKind.Throttled);
            var normalized = ChildCode.Normalize(code);
            if (!ChildCode.IsWellFormed(normalized)) { _throttle.RecordFailure(now); return AuthResult.Fail(AuthErrorKind.InvalidCode); }

            if (AccessToken == null)
            {
                var anon = await _http.SendAsync("POST", _url + "/auth/v1/signup", Headers(false), "{}", ct);
                if (anon.Status == 0 || anon.Status >= 500 || anon.Status == 408 || anon.Status == 401) return AuthResult.Fail(AuthErrorKind.Network);
                if (anon.Status == 429) return AuthResult.Fail(AuthErrorKind.Throttled);
                if (anon.Status >= 400) return AuthResult.Fail(Read(anon.Body) == null ? AuthErrorKind.Network : AuthErrorKind.Unknown);
                if (!TakeSession(anon.Body)) return AuthResult.Fail(AuthErrorKind.Network);      // araya giren sayfa: kod yanlış sayılmaz
            }

            var r = await _http.SendAsync("POST", _url + "/rest/v1/rpc/redeem_child_code", Headers(),
                JsonConvert.SerializeObject(new { p_code = normalized }), ct);
            if (r.Status == 0 || r.Status >= 500 || r.Status == 408) return AuthResult.Fail(AuthErrorKind.Network);   // ağ/sunucu: deneme sayılmaz
            if (r.Status == 429) return AuthResult.Fail(AuthErrorKind.Throttled);   // sunucu deneme sınırı (15 dk'da 10 hata)
            if (r.Status == 401 || r.Status == 403)
            {
                AccessToken = null;   // geçici anonim oturum geçersiz: sonraki denemede yenisi alınır; kod yanlış sayılmaz
                return AuthResult.Fail(AuthErrorKind.Network);
            }
            var o = Read(r.Body);
            if (r.Status >= 400)
            {
                if (o == null) return AuthResult.Fail(AuthErrorKind.Network);      // yanıt sunucudan değil: deneme sayılmaz
                _throttle.RecordFailure(now);
                var reason = o["reason"]?.Type == JTokenType.String ? (string)o["reason"] : null;
                return AuthResult.Fail(reason == "expired" ? AuthErrorKind.CodeExpired : reason == "used" ? AuthErrorKind.CodeUsed : AuthErrorKind.InvalidCode);
            }

            if (o == null || string.IsNullOrEmpty((string)o["child_id"])) return AuthResult.Fail(AuthErrorKind.Network);
            _throttle.RecordSuccess();
            var stored = new StoredChild
            {
                ChildId = (string)o["child_id"], Name = (string)o["name"], Avatar = (string)o["avatar"],
                AgeBand = (string)o["age_band"] ?? "A",   // sütun eklenene kadar en güvenli bant
            };
            _store.Set(ChildKey, JsonConvert.SerializeObject(stored));
            Current = stored.ToSession(); _logins++;
            return AuthResult.Success(Current);
        }

        public async Task<AuthErrorKind> ValidateAsync(CancellationToken ct = default)
        {
            if (RefreshRejected && Current != null) return AuthErrorKind.SessionEnded;
            if (Current == null || AccessToken == null) return AuthErrorKind.InvalidCode;
            // RLS: çocuk yalnızca user_id'si kendisine bağlı kaydı görür. Ebeveyn bağlantıyı kaldırınca boş liste döner.
            var r = await _http.SendAsync("GET", $"{_url}/rest/v1/children?select=id&user_id=eq.{UserId}", Headers(), null, ct);
            if (r.Status == 0) return AuthErrorKind.Network;
            // 401 = erişim anahtarı geçersiz/eskimiş (yenilenince düzelir); bağlantı kaldırma değildir.
            if (r.Status >= 400) return AuthErrorKind.Unknown;
            JArray rows; try { rows = JToken.Parse(r.Body ?? "") as JArray; } catch (JsonException) { rows = null; }
            return rows == null ? AuthErrorKind.Network : rows.Count == 0 ? AuthErrorKind.Revoked : AuthErrorKind.None;
        }

        private int _logins;   // kaç kez kodla girildi (süren çıkış yeni oturumu silmesin)

        /// <summary>
        /// Çıkış sunucuda da yapılır (güvenlik denetimi, 22 Kasım 2026): GoTrue <c>/auth/v1/logout</c> bu kullanıcının yenileme
        /// anahtarlarını geçersiz kılar. Erişim anahtarı eskidiyse önce yenilenir. Ağ yoksa, sunucu yanıt vermezse ya da süre
        /// dolarsa (en çok 6 sn) cihazdaki oturum yine silinir: çıkış hiçbir zaman takılmaz.
        /// </summary>
        public async Task SignOutAsync(CancellationToken ct = default)
        {
            var logins = _logins;
            try
            {
                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(TimeSpan.FromSeconds(6));
                    if (Current != null && await EnsureFreshAsync(cts.Token) && AccessToken != null)
                        await _http.SendAsync("POST", _url + "/auth/v1/logout", Headers(), "{}", cts.Token);
                }
            }
            catch (Exception) { /* ağ hatası ya da süre doldu: yerel çıkış yine yapılır */ }
            if (logins != _logins) return;   // sunucu yanıtı beklenirken yeni kodla girildi: yeni oturum silinmez
            AccessToken = null; UserId = null; Current = null; AccessExpiresUtc = DateTime.MinValue; RefreshRejected = false;
            _store.Delete(RefreshKey);
            _store.Delete(ChildKey);
            // oyun kaydı silinmez (FR-AUTH-4)
        }

        /// <summary>Sunucunun bugünkü yaş grubu (child_me) değiştiyse saklanan oturum da güncellenir: uygulama yeniden açılınca eski grupla başlamasın.</summary>
        public void RememberAgeBand(string band)
        {
            if (Current == null || string.IsNullOrEmpty(band)) return;
            StoredChild stored;
            try { stored = JsonConvert.DeserializeObject<StoredChild>(_store.Get(ChildKey) ?? ""); }
            catch (JsonException) { return; }
            if (stored == null || stored.ChildId != Current.ChildId || stored.AgeBand == band) return;
            stored.AgeBand = band;
            _store.Set(ChildKey, JsonConvert.SerializeObject(stored));
            Current = stored.ToSession();
        }

        private sealed class StoredChild
        {
            public string ChildId, Name, Avatar, AgeBand;
            public ChildSession ToSession() => new ChildSession(ChildId, Name, AgeBandProfile.Parse(AgeBand), Avatar);
        }
    }
}
