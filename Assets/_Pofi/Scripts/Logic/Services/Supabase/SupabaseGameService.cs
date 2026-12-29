using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Pofi.Logic.Tasks;

namespace Pofi.Logic.Services.Supabase
{
    /// <summary>
    /// Gerçek sunucu (M4): cüzdan, görevler ve kayıt yedeği; supabase/proposed/20261015000000_pofi_game.sql
    /// fonksiyonlarını çağırır (child_me, child_tasks, child_set_status, spend_coins, game_save_get/put).
    /// Ağ yoksa <see cref="OperationCanceledException"/> (SyncCoordinator bunu "çevrimdışı" sayar) ya da ServiceError.Network.
    /// </summary>
    public sealed class SupabaseGameService : ISaveServerClock, IWalletService, IWelcomeService, ITaskService, ISaveService, Rewards.IRewardService, App.IChildPushService, IGoalService, Mail.IMailService, Mail.IGiftService, Analytics.ITelemetrySink, Shop.IShelfService
    {
        public const string LocalSaveKey = "pofi.save.local";

        private readonly string _url;
        private readonly string _anonKey;
        private readonly IHttp _http;
        private readonly Func<string> _token;
        private readonly ISecureStore _store;

        public SupabaseGameService(string url, string anonKey, IHttp http, Func<string> accessToken, ISecureStore store)
        {
            _url = url.TrimEnd('/');
            _anonKey = anonKey;
            _http = http;
            _token = accessToken;
            _store = store;
        }

        /// <summary>200 ile gelen ama JSON olmayan gövde (otel, okul ağı giriş sayfası) sunucunun yanıtı değildir: bağlantı yokmuş gibi davranılır, bekleyen iş kuyrukta kalır.</summary>
        /// <summary>Aynısı hata kodlarında da geçerli: filtre 403/404/451 ile kendi sayfasını döndürürse bekleyen harcama ya da "Yaptım" reddedilmiş sayılıp düşmez (28 Aralık 2026).</summary>
        private static HttpReply Real(HttpReply r) => (r.Body ?? "").TrimStart().StartsWith("<", StringComparison.Ordinal) ? new HttpReply { Status = 0, Body = "" } : r;

        private async Task<HttpReply> Rpc(string fn, object args, CancellationToken ct)
        {
            var h = new Dictionary<string, string> { ["apikey"] = _anonKey, ["Content-Type"] = "application/json" };
            var t = _token();
            if (!string.IsNullOrEmpty(t)) h["Authorization"] = "Bearer " + t;
            return Real(await _http.SendAsync("POST", _url + "/rest/v1/rpc/" + fn, h, JsonConvert.SerializeObject(args ?? new { }), ct));
        }

        private static bool Ok(HttpReply r) => r.Status >= 200 && r.Status < 300;

        /// <summary>"ok" alanı olan işlem yanıtı; değilse null (200 ile gelen giriş sayfası, boş ya da yarım gövde "reddedildi" sayılmaz).</summary>
        private static JObject Answer(HttpReply r)
        {
            try { return JToken.Parse(string.IsNullOrWhiteSpace(r.Body) ? "null" : r.Body) is JObject o && o["ok"] != null && o["ok"].Type == JTokenType.Boolean ? o : null; }
            catch (JsonException) { return null; }
        }

        // ------------------------------------------------------------ cüzdan

        public async Task<int> GetBalanceAsync(CancellationToken ct = default)
        {
            var r = await Rpc("child_me", null, ct);
            return (int)Me(r)["balance"];
        }

        /// <summary>child_me yanıtı; bakiyesi olmayan yanıt "0 inci" sayılmaz (sayaç sıfırlanıp sonra yeniden kazanılmış gibi kutlanıyordu, 28 Aralık 2026).</summary>
        private static JObject Me(HttpReply r)
        {
            Need(r); JObject o = null;
            try { o = JToken.Parse(string.IsNullOrWhiteSpace(r.Body) ? "null" : r.Body) as JObject; } catch (JsonException) { }
            if (o == null || o["balance"] == null || o["balance"].Type != JTokenType.Integer) throw new OperationCanceledException("sunucu: bakiye okunamadı");
            return o;
        }

        /// <summary>Yanıt gerçekten liste mi (boş gövde ve null da boş listedir). Yarım gelen yanıt "liste boşaldı" sayılmaz.</summary>
        private static bool IsList(string body)
        {
            if (string.IsNullOrWhiteSpace(body) || body.Trim() == "null") return true;
            try { return JToken.Parse(body) is JArray; } catch (JsonException) { return false; }
        }

        public async Task<BalanceSnapshot> GetBalancesAsync(CancellationToken ct = default)
        {
            var o = Me(await Rpc("child_me", null, ct));
            return new BalanceSnapshot { Coins = (int)o["balance"], SunStones = (int?)o["sun_stones"], SunStonesSpendable = (int?)o["sun_stones_spendable"], AgeBand = (string)o["age_band"] };
        }

        public async Task<SpendResponse> SpendAsync(string txId, string itemId, int quantity, CancellationToken ct = default)
        {
            var r = await Rpc("spend_coins", new { p_tx = txId, p_item_id = itemId, p_quantity = quantity }, ct);
            if (r.Status == 0) return new SpendResponse { Error = ServiceError.Network };
            if (r.Status == 401 || r.Status == 403) return new SpendResponse { Error = ServiceError.Unauthorized };
            // geçici sunucu hatası (5xx, 408, 429): kuyrukta kalsın, tekrar denensin; diğer 4xx kalıcı ret (sonsuza dek takılmasın)
            if (r.Status >= 500 || r.Status == 408 || r.Status == 429) return new SpendResponse { Error = ServiceError.Network };
            if (!Ok(r)) return new SpendResponse { Error = ServiceError.Rejected, Balance = -1 };
            var o = Answer(r); if (o == null) return new SpendResponse { Error = ServiceError.Network };   // yanıt bizim sunucunun değil (ara sayfa, yarım gövde): kuyrukta kalır, eşya geri alınmaz
            var balance = (int?)o["balance"] ?? 0;
            if ((bool?)o["ok"] == true) return new SpendResponse { Balance = balance };
            var err = (string)o["error"];
            return new SpendResponse
            {
                Balance = balance,
                Error = err == "not_enough_coins" ? ServiceError.NotEnoughCoins : err == "unknown_item" ? ServiceError.UnknownItem : ServiceError.Rejected,
            };
        }

        /// <summary>
        /// Hoş geldin coin'i (ortak claim_welcome_coins). Sunucuda işlev henüz yoksa (404) ya da geçici hata: Error dolu, çağıran
        /// sonra yeniden dener; "already_claimed" ise AlreadyClaimed (bir daha istenmez).
        /// </summary>
        public async Task<WelcomeResponse> ClaimWelcomeAsync(CancellationToken ct = default)
        {
            var r = await Rpc("claim_welcome_coins", null, ct);
            if (r.Status == 0 || r.Status >= 500 || r.Status == 408 || r.Status == 429) return new WelcomeResponse { Error = ServiceError.Network };
            if (r.Status == 401 || r.Status == 403) return new WelcomeResponse { Error = ServiceError.Unauthorized };
            if (!Ok(r)) return new WelcomeResponse { Error = ServiceError.Rejected };
            var o = Answer(r); if (o == null) return new WelcomeResponse { Error = ServiceError.Network };
            var ok = (bool?)o["ok"] == true;
            return new WelcomeResponse
            {
                Ok = ok, Coins = ok ? (int?)o["coins"] ?? 0 : 0, Balance = (int?)o["balance"] ?? -1,
                AlreadyClaimed = (string)o["error"] == "already_claimed", Error = ok ? ServiceError.None : ServiceError.Rejected,
            };
        }

        // ------------------------------------------------------------ görevler

        public static ChildTaskStatus ParseStatus(string s)
        {
            switch (s)
            {
                case "pending": return ChildTaskStatus.ChildDone;
                case "approved": return ChildTaskStatus.Approved;
                case "declined": return ChildTaskStatus.DeclinedByChild;
                case "rejected": return ChildTaskStatus.RejectedByParent;
                default: return ChildTaskStatus.Assigned;   // "assigned", "retry" (bayrak ayrı: ChildTask.Retry) ve bilinmeyenler
            }
        }

        public static string StatusText(ChildTaskStatus s)
        {
            switch (s)
            {
                case ChildTaskStatus.ChildDone: return "pending";
                case ChildTaskStatus.DeclinedByChild: return "declined";
                case ChildTaskStatus.Assigned: return "assigned";
                default: return null;   // onay/ret yalnızca ebeveynin
            }
        }

        private static Recurrence ParseRecurrence(bool recurring, string kind)
        {
            if (!recurring) return Recurrence.Once;
            return kind == "weekly" ? Recurrence.Weekly : kind == "monthly" ? Recurrence.Monthly : Recurrence.Daily;
        }

        public async Task<List<ChildTask>> FetchAsync(string fromDate, string toDate, CancellationToken ct = default)
        {
            var r = await Rpc("child_tasks", new { p_from = fromDate, p_to = toDate }, ct);
            if (!Ok(r)) throw new OperationCanceledException(r.Status == 0 ? "çevrimdışı" : "sunucu: " + r.Status);
            var list = new List<ChildTask>();
            foreach (var o in JArray.Parse(r.Body).OfType<JObject>())
            {
                var date = (string)o["date"];
                if (string.IsNullOrEmpty(date) || date.Length < 10 || string.IsNullOrEmpty((string)o["task_id"])) continue;   // bozuk satır atlanır
                var d = DateTime.ParseExact(date.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture);
                list.Add(new ChildTask
                {
                    TaskId = (string)o["task_id"],
                    Date = date.Substring(0, 10),
                    Title = (string)o["title"],
                    Description = (string)o["description"],
                    RewardCoins = (int?)o["coins"] ?? 0,
                    Recurrence = ParseRecurrence((bool?)o["recurring"] ?? false, (string)o["repeat_kind"]),
                    DueLocalTicks = d.AddDays(1).AddTicks(-1).Ticks,
                    Status = ParseStatus((string)o["status"]),
                    Retry = (string)o["status"] == "retry",   // ebeveyn "Tekrar dene": görev yeniden açık (child_set_status 'retry'yi nihai saymaz)
                    ParentNote = (string)o["parent_note"],
                    Skill = (string)o["skill"],
                    Difficulty = (string)o["difficulty"],
                    Reminder = (string)o["reminder"],   // sunucu önerisi uygulanmadıysa alan yok: null
                    RoutineId = (string)o["routine_id"],   // rutin alanları (ortak 20261028210000); yoksa null: görev tek kart
                    RoutineTitle = (string)o["routine_title"],
                    RoutineIcon = (string)o["routine_icon"],
                    RoutinePosition = (int?)o["routine_position"] ?? -1,
                    FromName = (string)o["from_name"],     // Moyo Oyun 10 (ortak 1 Aralık 2026); eski sunucuda alan yok: null
                    FromAvatar = (string)o["from_avatar"],
                });
            }
            return list;
        }

        public async Task<ServiceError> SetStatusAsync(string taskKey, ChildTaskStatus to, CancellationToken ct = default)
        {
            var status = StatusText(to);
            if (status == null) return ServiceError.Rejected;   // onay/ret yalnız ebeveynin: kalıcı ret, kuyruktan düşer
            var sep = taskKey.IndexOf('|');
            if (sep <= 0) return ServiceError.Rejected;
            var r = await Rpc("child_set_status", new { p_task_id = taskKey.Substring(0, sep), p_date = taskKey.Substring(sep + 1), p_status = status }, ct);
            if (r.Status == 0) return ServiceError.Network;
            if (r.Status == 401 || r.Status == 403) return ServiceError.Unauthorized;
            if (r.Status >= 500 || r.Status == 408 || r.Status == 429) return ServiceError.Network;
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;   // ör. "Ebeveyn karar verdi": birleştirme sunucu durumunu alır
        }

        public async Task<ServiceError> SetDeclineReasonAsync(string taskKey, string reason, CancellationToken ct = default)
        {
            var sep = taskKey.IndexOf('|');
            if (sep <= 0 || !DeclineReasons.Valid(reason)) return ServiceError.Rejected;
            var r = await Rpc("child_set_decline_reason", new { p_task_id = taskKey.Substring(0, sep), p_date = taskKey.Substring(sep + 1), p_reason = reason }, ct);
            if (r.Status == 0) return ServiceError.Network;
            if (r.Status == 401) return ServiceError.Unauthorized;
            if (r.Status >= 500 || r.Status == 408 || r.Status == 429) return ServiceError.Network;
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;   // ör. "Yapamam kaydı bulunamadı" (geri alındı / ebeveyn karar verdi): kuyruktan düşer
        }

        // ------------------------------------------------------------ çocuğa anlık bildirim (K7 B; ortak migrations/20261102200000_child_push.sql)

        public async Task<bool?> ChildPushEnabledAsync(CancellationToken ct = default)
        {
            var r = await Rpc("child_push_settings_me", null, ct);
            if (!Ok(r)) return null;   // ağ yok / işlev yok (eski sunucu): bilinmiyor, akış başlamaz
            try
            {
                var tok = JToken.Parse(string.IsNullOrWhiteSpace(r.Body) ? "null" : r.Body);
                return tok.Type == JTokenType.Object && ((bool?)tok["enabled"] ?? false);
            }
            catch (JsonException) { return null; }
        }

        public async Task<ServiceError> RegisterPushTokenAsync(string token, CancellationToken ct = default)
        {
            var platform = App.ChildPush.PlatformOf(token);
            if (platform == null) return ServiceError.Rejected;
            var r = await Rpc("register_push_token", new { p_token = token, p_app = "child", p_platform = platform }, ct);
            if (r.Status == 0 || r.Status >= 500) return ServiceError.Network;
            if (r.Status == 401) return ServiceError.Unauthorized;
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;
        }

        public async Task<ServiceError> UnregisterPushTokenAsync(string token, CancellationToken ct = default)
        {
            if (App.ChildPush.PlatformOf(token) == null) return ServiceError.Rejected;      // iki platformun anahtarı da silinir (Android kalıyordu, 27 Aralık 2026)
            var r = await Rpc("unregister_push_token", new { p_token = token }, ct);
            if (r.Status == 0 || r.Status >= 500 || r.Status == 401 || r.Status == 408 || r.Status == 429) return ServiceError.Network;      // silindiği kesin değil: yeniden denenir
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;
        }

        // ------------------------------------------------------------ görev ekleri (ortak proposed/20261022210000, 20261022230000)

        public async Task<ServiceError> RecordBoostAsync(string taskKey, bool accepted, CancellationToken ct = default)
        {
            var sep = taskKey.IndexOf('|');
            if (sep <= 0) return ServiceError.Rejected;
            var r = await Rpc("child_record_boost", new { p_task_id = taskKey.Substring(0, sep), p_date = taskKey.Substring(sep + 1), p_choice = accepted ? "accepted" : "skipped" }, ct);
            if (r.Status == 0 || r.Status >= 500) return ServiceError.Network;
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;   // 404: fonksiyon henüz yok — teklif oyunda yine çalışır
        }

        public async Task<WeeklyGoal> WeeklyGoalAsync(CancellationToken ct = default)
        {
            var r = await Rpc("child_weekly_goal", null, ct);
            if (!Ok(r)) return null;   // fonksiyon yok ya da ağ yok: pano gizli
            return ParseGoal(r.Body);
        }

        public static WeeklyGoal ParseGoal(string body)
        {
            try
            {
                var o = JObject.Parse(body);
                return new WeeklyGoal
                {
                    WeekStart = (string)o["week_start"], Target = (int?)o["target"], Done = (int?)o["done"] ?? 0,
                    Assigned = (int?)o["assigned"] ?? 0, Claimed = (bool?)o["claimed"] ?? false,
                };
            }
            catch (Newtonsoft.Json.JsonException) { return null; }
        }

        public async Task<GoalClaim> ClaimWeeklyGoalAsync(CancellationToken ct = default)
        {
            var r = await Rpc("claim_weekly_goal", null, ct);
            if (!Ok(r)) return new GoalClaim { Ok = false, Error = r.Status == 0 ? "offline" : "server" };
            try
            {
                var o = Answer(r); if (o == null) return new GoalClaim { Ok = false, Error = "server" };
                return new GoalClaim { Ok = (bool?)o["ok"] ?? false, Error = (string)o["error"], Stones = (int?)o["stones"] ?? 0 };
            }
            catch (Newtonsoft.Json.JsonException) { return new GoalClaim { Ok = false, Error = "server" }; }
        }

        // ------------------------------------------------------------ gerçek ödüller (Güneş Taşı; ortak migrations/20261022130000_sun_stones_rewards)

        private async Task<HttpReply> Get(string pathAndQuery, CancellationToken ct)
        {
            var h = new Dictionary<string, string> { ["apikey"] = _anonKey, ["Accept"] = "application/json" };
            var t = _token();
            if (!string.IsNullOrEmpty(t)) h["Authorization"] = "Bearer " + t;
            return Real(await _http.SendAsync("GET", _url + "/rest/v1/" + pathAndQuery, h, null, ct));
        }

        /// <summary>Katalogdaki eşya kimlikleri (yeni eşyaların rafa çıkıp çıkmayacağı).</summary>
        public async Task<List<string>> ShelfAsync(CancellationToken ct = default)
        {
            var r = await Get("game_items?select=item_id", ct); Need(r); var list = new List<string>();
            foreach (var o in Rows(r.Body)) if (o["item_id"]?.Type == JTokenType.String) list.Add((string)o["item_id"]);
            return list;
        }

        private static void Need(HttpReply r)
        {
            if (!Ok(r)) throw new OperationCanceledException(r.Status == 0 ? "çevrimdışı" : "sunucu: " + r.Status);
        }

        public async Task<Rewards.RewardsSnapshot> GetAsync(CancellationToken ct = default)
        {
            // satır güvenliği: çocuk yalnız ailesinin etkin ve kendine açık ödüllerini, kendi isteklerini ve kendi defterini görür
            var rw = await Get("rewards?select=id,title,kind,cost,unit,unit_amount,icon&order=cost.asc", ct);
            if (rw.Status == 404) return null;   // sunucuda ödüller yok: bölüm gizli kalır
            Need(rw);
            var rq = await Get("reward_requests?select=id,reward_id,title,quantity,cost,unit,amount,source,status,note,created_at&order=created_at.desc&limit=30", ct);
            Need(rq);
            var pen = await Get("sun_stone_ledger?select=id,amount,note,created_at&reason=eq.penalty&order=created_at.desc&limit=10", ct);
            Need(pen);
            var me = await Rpc("child_me", null, ct);
            if (!IsList(rw.Body) || !IsList(rq.Body) || !IsList(pen.Body)) throw new OperationCanceledException("sunucu: ödül listesi okunamadı");      // son geçerli liste ve hedef kalır
            var snap = ParseRewards(rw.Body, rq.Body, pen.Body);
            snap.Spendable = (int?)Me(me)["sun_stones_spendable"] ?? 0;
            return snap;
        }

        public static Rewards.RewardsSnapshot ParseRewards(string rewards, string requests, string deductions)
        {
            var snap = new Rewards.RewardsSnapshot();
            foreach (var x in Rows(rewards))
                snap.Rewards.Add(new Rewards.RealReward
                {
                    Id = (string)x["id"], Title = (string)x["title"], Kind = (string)x["kind"] ?? Rewards.RewardKind.Item,
                    Cost = (int?)x["cost"] ?? 0, Unit = (string)x["unit"], UnitAmount = (int?)x["unit_amount"] ?? 0, Icon = (string)x["icon"],
                });
            foreach (var x in Rows(requests))
                snap.Requests.Add(new Rewards.RewardRequest
                {
                    Id = (string)x["id"], RewardId = (string)x["reward_id"], Title = (string)x["title"], Quantity = (int?)x["quantity"] ?? 1,
                    Cost = (int?)x["cost"] ?? 0, Unit = (string)x["unit"], Amount = (int?)x["amount"] ?? 0, Source = (string)x["source"],
                    Status = (string)x["status"], Note = (string)x["note"], CreatedAt = (string)x["created_at"],
                });
            foreach (var x in Rows(deductions))
                snap.Deductions.Add(new Rewards.StoneDeduction
                {
                    Id = (string)x["id"], Amount = Math.Abs((int?)x["amount"] ?? 0), Note = (string)x["note"], CreatedAt = (string)x["created_at"],
                });
            return snap;
        }

        private static IEnumerable<JObject> Rows(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return Enumerable.Empty<JObject>();
            try { return JToken.Parse(body) is JArray a ? a.OfType<JObject>().ToList() : Enumerable.Empty<JObject>(); }
            catch (JsonException) { return Enumerable.Empty<JObject>(); }
        }

        /// <summary>RPC hatası (raise exception): PostgREST gövdesi {code, message, hint}; hint sözleşmedeki anahtar.</summary>
        private static Rewards.RewardReply ParseReply(HttpReply r)
        {
            if (r.Status == 0 || r.Status >= 500 || r.Status == 401 || r.Status == 408 || r.Status == 429)
                return new Rewards.RewardReply { Error = Rewards.RewardReply.Network };
            if (Ok(r))
            {
                string id = null; var first = false;
                try { if (!string.IsNullOrWhiteSpace(r.Body) && JToken.Parse(r.Body) is JObject o) { id = (string)o["request_id"]; first = (bool?)o["first"] == true; } }
                catch (JsonException) { }
                return new Rewards.RewardReply { RequestId = id, First = first };
            }
            try
            {
                var o = JObject.Parse(r.Body);
                var hint = (string)o["hint"];
                var msg = (string)o["message"] ?? "";
                if (!string.IsNullOrEmpty(hint)) return new Rewards.RewardReply { Error = hint };
                if (msg.Contains("bulunamadı")) return new Rewards.RewardReply { Error = "not_found" };
            }
            catch (JsonException) { }
            return new Rewards.RewardReply { Error = "rejected" };
        }

        public async Task<Rewards.RewardReply> RequestAsync(string rewardId, int quantity, CancellationToken ct = default)
            => ParseReply(await Rpc("request_reward", new { p_reward_id = rewardId, p_quantity = Math.Max(1, quantity) }, ct));

        public async Task<Rewards.RewardReply> CancelAsync(string requestId, CancellationToken ct = default)
            => ParseReply(await Rpc("cancel_reward_request", new { p_request_id = requestId }, ct));

        /// <summary>Çocuğun bildirim satırları (app='child') okundu sayılır: oyun aynı haberleri eşitlemeyle gösterir, satırlar birikmesin.</summary>
        public async Task<int> MarkNotificationsReadAsync(CancellationToken ct = default)
        {
            var r = await Rpc("mark_notifications_read", new { }, ct);
            return Ok(r) && int.TryParse(r.Body?.Trim(), out var n) ? n : -1;
        }

        // ------------------------------------------------------------ kullanım ölçümü (ortak akislar.md §9; birinci taraf, içerik yok)

        private static Analytics.TelemetrySend SendResult(HttpReply r) =>
            Ok(r) ? Analytics.TelemetrySend.Sent
            : r.Status == 0 || r.Status == 401 || r.Status == 408 || r.Status == 429 || r.Status >= 500 ? Analytics.TelemetrySend.Retry
            : Analytics.TelemetrySend.Drop;   // istek reddedildi (ör. geçersiz ad): yeniden denenmez

        public async Task<Analytics.TelemetrySend> SessionAsync(string platform, string version, CancellationToken ct = default)
            => SendResult(await Rpc("track_session", new { p_app = Analytics.Telemetry.App, p_platform = platform, p_version = version }, ct));

        public async Task<Analytics.TelemetrySend> SendAsync(IReadOnlyList<Analytics.TelemetryEvent> events, string platform, string version, CancellationToken ct = default)
        {
            if (events == null || events.Count == 0) return Analytics.TelemetrySend.Sent;
            var list = events.Select(e => new Dictionary<string, object>
            {
                ["event"] = e.Event,
                ["props"] = (object)e.Props ?? new Dictionary<string, object>(),
                ["session_id"] = e.SessionId,
                ["at"] = e.At,
            }).ToList();
            return SendResult(await Rpc("track_events", new { p_app = Analytics.Telemetry.App, p_events = list, p_platform = platform, p_version = version }, ct));
        }

        // ------------------------------------------------------------ posta kutusu (H2; ortak migrations/20261022120000_messages)

        public async Task<List<Mail.MailMessage>> MessagesAsync(int limit = 100, CancellationToken ct = default)
        {
            var r = await Rpc("child_messages", new { p_limit = Math.Max(1, Math.Min(200, limit)) }, ct);
            return Ok(r) && IsList(r.Body) ? Mail.MailBox.Parse(r.Body) : null;   // null: ağ yok / fonksiyon yok / yanıt yarım
        }

        // ------------------------------------------------------------ ebeveyn hediyesi (ortak 20261027140000_parent_tasks_gifts)

        public async Task<List<Mail.ParentGift>> PendingGiftsAsync(CancellationToken ct = default)
        {
            var r = await Rpc("child_gifts_pending", null, ct);
            return Ok(r) ? Mail.GiftBook.Parse(r.Body) : null;   // null: ağ yok / işlev henüz yok (404)
        }

        public async Task<bool?> ClaimGiftAsync(string id, CancellationToken ct = default)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var r = await Rpc("claim_child_gift", new { p_id = id }, ct);
            if (!Ok(r)) return null;
            return (r.Body ?? "").Trim() == "true";
        }

        /// <summary>
        /// Mesajları okundu yap. <paramref name="until"/> verilirse yalnız o zamana kadarki (ekranda gösterilen en yeni) mesajlar;
        /// sunucu bu alanı henüz tanımıyorsa (PGRST202 / 404) eski çağrıya döner. null = ağ ya da sunucu hatası (sayaç değişmez).
        /// </summary>
        public async Task<int?> MarkReadAsync(DateTime? until = null, CancellationToken ct = default)
        {
            HttpReply r;
            if (until.HasValue)
            {
                r = await Rpc("mark_messages_read", new { p_until = until.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) }, ct);
                if (r.Status == 404 || (r.Body ?? "").Contains("PGRST202")) r = await Rpc("mark_messages_read", null, ct);
            }
            else r = await Rpc("mark_messages_read", null, ct);
            if (!Ok(r)) return null;
            return int.TryParse((r.Body ?? "").Trim(), out var n) ? n : (int?)null;   // anlaşılmayan yanıt: okundu sayılmaz
        }

        public async Task<Mail.MailSend> SendAsync(string kind, string body, CancellationToken ct = default)
        {
            var r = await Rpc("child_send_message", new { p_kind = kind, p_body = body }, ct);
            if (r.Status == 0 || r.Status >= 500) return new Mail.MailSend { Error = "offline" };
            if (!Ok(r)) return new Mail.MailSend { Error = "server" };
            try { return new Mail.MailSend { Ok = true, Id = (string)JObject.Parse(r.Body)["id"] }; }
            catch (Newtonsoft.Json.JsonException) { return new Mail.MailSend { Ok = true }; }
        }

        private static readonly System.Text.RegularExpressions.Regex MediaPathRx =
            new System.Text.RegularExpressions.Regex(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}(/[A-Za-z0-9_.\-]{1,120}){1,4}$");

        /// <summary>Posta kutusu medya yolu (sunucudan gelir; ebeveyn yazar): "aile-kimliği/…/dosya.uzantı" biçiminde mi? (güvenlik denetimi 24 Ekim 2026)</summary>
        public static bool SafeMediaPath(string p) => !string.IsNullOrEmpty(p) && p.Length <= 400 && !p.Contains("..") && MediaPathRx.IsMatch(p);

        public async Task<string> MediaUrlAsync(string mediaPath, CancellationToken ct = default)
        {
            if (!SafeMediaPath(mediaPath)) return null;   // adrese eklenmeden önce: aile klasörü + düz dosya adı, ".." ve sorgu karakteri yok
            var h = new Dictionary<string, string> { ["apikey"] = _anonKey, ["Content-Type"] = "application/json" };
            var t = _token();
            if (!string.IsNullOrEmpty(t)) h["Authorization"] = "Bearer " + t;
            var r = await _http.SendAsync("POST", _url + "/storage/v1/object/sign/mail/" + mediaPath, h, JsonConvert.SerializeObject(new { expiresIn = 600 }), ct);
            if (!Ok(r)) return null;
            try
            {
                var u = (string)JObject.Parse(r.Body)["signedURL"];
                return string.IsNullOrEmpty(u) ? null : _url + "/storage/v1" + (u.StartsWith("/") ? u : "/" + u);
            }
            catch (Newtonsoft.Json.JsonException) { return null; }
        }

        // ------------------------------------------------------------ kayıt

        public Task<string> LoadLocalAsync(CancellationToken ct = default) => Task.FromResult(_store.Get(LocalSaveKey));

        public Task SaveLocalAsync(string json, CancellationToken ct = default)
        {
            _store.Set(LocalSaveKey, json);
            return Task.CompletedTask;
        }

        /// <summary>Sunucudaki yedek; yedek yoksa null. Ağ/sunucu hatasında <see cref="OperationCanceledException"/>
        /// (çağıran "yedek yok" ile "ulaşılamadı"yı ayırır: ulaşılamazsa yerel kayıt sunucudakinin üstüne yazılmaz).</summary>
        // ---- sunucu zamanlı yedek (game_save_read / game_save_sync; yoksa game_save_get / game_save_put)

        public const string SeenKeyPrefix = "pofi.save.seen.";
        private int _clock;               // 0 bilinmiyor · 1 var · −1 yok (eski sunucu)
        public string RemoteUpdatedAt { get; private set; }
        public string SeenFor(string childId) => string.IsNullOrEmpty(childId) ? null : _store.Get(SeenKeyPrefix + childId);
        private void Remember(string childId, string updatedAt)
        {
            if (!string.IsNullOrEmpty(childId) && !string.IsNullOrEmpty(updatedAt)) _store.Set(SeenKeyPrefix + childId, updatedAt);
        }

        public void MarkSeen(string childId, string updatedAt) => Remember(childId, updatedAt);

        /// <summary>Yalnız hata yanıtı "işlev yok" sayılır (başarılı yanıttaki kayıt verisi bu metni içerebilir).</summary>
        private static bool Missing(HttpReply r) => r.Status == 404 || (!Ok(r) && (r.Body ?? "").Contains("PGRST202"));

        /// <summary>Tarihler metin kalır: sunucunun zamanı yuvarlanmadan geri gönderilir.</summary>
        private static JToken ParseRaw(string body)
        {
            using (var reader = new JsonTextReader(new System.IO.StringReader(body ?? "")) { DateParseHandling = DateParseHandling.None })
                return JToken.ReadFrom(reader);
        }

        private static string Text(JToken t) => t == null || t.Type == JTokenType.Null ? null : t.Type == JTokenType.String ? (string)t : t.ToString(Formatting.None);
        private static string ChildOf(JToken data) => data is JObject o ? Text(o["ChildId"]) : null;
        private static long XpOf(JToken data) => data is JObject o && o["Xp"] is JObject x && x["TotalXp"] != null && long.TryParse(Text(x["TotalXp"]), out var v) ? v : 0;

        public async Task<string> LoadRemoteAsync(CancellationToken ct = default)
        {
            if (_clock >= 0)
            {
                var n = await Rpc("game_save_read", null, ct);
                if (Ok(n))
                {
                    _clock = 1;
                    if (string.IsNullOrWhiteSpace(n.Body) || n.Body.Trim() == "null") { RemoteUpdatedAt = null; return null; }
                    JToken o;
                    try { o = ParseRaw(n.Body); } catch (JsonException) { throw new OperationCanceledException("sunucu yanıtı okunamadı"); }
                    if (o is JArray a) o = a.Count > 0 ? a[0] : null;
                    if (!(o is JObject obj)) { RemoteUpdatedAt = null; return null; }
                    RemoteUpdatedAt = Text(obj["updated_at"]);
                    var data = obj["data"];
                    return data == null || data.Type == JTokenType.Null ? null : data.ToString(Formatting.None);
                }
                if (!Missing(n)) throw new OperationCanceledException(n.Status == 0 ? "çevrimdışı" : "sunucu: " + n.Status);
                _clock = -1;   // eski sunucu: bu oturumda eski yol
            }
            var r = await Rpc("game_save_get", null, ct);
            if (!Ok(r)) throw new OperationCanceledException(r.Status == 0 ? "çevrimdışı" : "sunucu: " + r.Status);
            if (string.IsNullOrWhiteSpace(r.Body) || r.Body.Trim() == "null") return null;
            return r.Body;
        }

        public Func<string, string> MergeConflict { get; set; }

        public async Task<ServiceError> SaveRemoteAsync(string json, CancellationToken ct = default)
        {
            JToken data;
            try { data = JToken.Parse(json); }
            catch (JsonException) { return ServiceError.Rejected; }
            if (_clock >= 0)
            {
                var child = ChildOf(data);
                var seen = SeenFor(child);
                for (var attempt = 0; attempt < 2; attempt++)
                {
                    var s = await Rpc("game_save_sync", new { p_data = data, p_seen = seen }, ct);
                    if (Missing(s)) { _clock = -1; break; }
                    if (s.Status == 0 || s.Status >= 500 || s.Status == 408 || s.Status == 429) return ServiceError.Network;
                    if (s.Status == 401 || s.Status == 403) return ServiceError.Unauthorized;
                    if (!Ok(s)) return ServiceError.Rejected;
                    _clock = 1;
                    JToken o;
                    try { o = ParseRaw(s.Body); } catch (JsonException) { return ServiceError.Rejected; }
                    if (o is JArray a) o = a.Count > 0 ? a[0] : null;
                    if (!(o is JObject res)) return ServiceError.Rejected;
                    var at = Text(res["updated_at"]);
                    if (res["ok"]?.Type == JTokenType.Boolean && (bool)res["ok"])
                    {
                        Remember(child, at); RemoteUpdatedAt = at;
                        return ServiceError.None;
                    }
                    // Arada başka cihaz yazmış: o yedek daha ilerideyse üstüne yazılmaz (sonraki açılışta o alınır);
                    // değilse bu cihazın kaydı, sunucunun verdiği yeni zamanla bir kez yeniden gönderilir.
                    var theirs = res["data"];
                    RemoteUpdatedAt = at;
                    if (theirs != null && theirs.Type != JTokenType.Null && XpOf(theirs) > XpOf(data)) return ServiceError.Rejected;
                    if (MergeConflict != null && theirs != null && theirs.Type != JTokenType.Null)
                    {
                        var merged = MergeConflict(theirs.ToString(Formatting.None)); if (merged == null) return ServiceError.Rejected;
                        data = JToken.Parse(merged);
                    }
                    seen = at;
                }
                if (_clock >= 0) return ServiceError.Rejected;   // iki denemede de yarış: sonraki senkronda yeniden
            }
            var r = await Rpc("game_save_put", new { p_data = data }, ct);
            if (r.Status == 0 || r.Status >= 500 || r.Status == 408 || r.Status == 429) return ServiceError.Network;   // geçici: sonra yeniden
            if (r.Status == 401 || r.Status == 403) return ServiceError.Unauthorized;   // oturum yenilenince yeniden
            return Ok(r) ? ServiceError.None : ServiceError.Rejected;
        }
    }
}
