using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Pofi.Logic.Economy;
using Pofi.Logic.Garden;
using Pofi.Logic.Meta;
using Pofi.Logic.Pet;
using Pofi.Logic.Shop;
using Pofi.Logic.Tasks;

namespace Pofi.Logic.State
{
    [Serializable]
    public sealed class Placement
    {
        public string ItemId;
        public float X, Y;       // ev ızgarası / serbest konum
        public int Rotation;
    }

    [Serializable]
    public sealed class PlayerSettings
    {
        [Newtonsoft.Json.JsonExtensionData] public IDictionary<string, Newtonsoft.Json.Linq.JToken> Unknown;   // yeni sürümün alanları kaybolmasın
        public float MusicVolume = 0.7f;
        public float SfxVolume = 1f;
        public bool VoiceOn = true;
        public bool SubtitlesOn = true;
        public float TextScale = 1f;
        public bool HighContrast;
        public bool ReduceMotion;
        public bool NotificationsAllowed;
        public bool StoryOn = true;      // hikâye sahneleri (kapalıyken yalnız tek satırlık özet balonu)
        public bool HintsOn = true;      // K6 A: ipucu yazısı, rehber eli, yol okları, öğretici ses (Geç ile kapanır; Defter › Nasıl oynanır'dan açılır)
        public bool CameraLook;          // GB21-2: iki parmakla etrafa bak (varsayılan kapalı; 9 yaş ve üstüne önerilir), bırakınca kamera arkaya döner
        public bool SlowCamera;          // GB21-2: yavaş kamera (otomatik dönüş hızları yarıya iner; baş dönmesine karşı)
    }

    /// <summary>
    /// Oyunun kaydedilen tüm durumu (tek doğruluk kaynağı). Yerelde saklanır, sunucuyla senkronlanır.
    /// Coin bakiyesi Wallet içinde ama her zaman sunucudan düzeltilir.
    /// </summary>
    [Serializable]
    public sealed class GameState
    {
        public const int CurrentSchema = 1;

        public int Schema = CurrentSchema;
        /// <summary>Bu sürümün tanımadığı alanlar (daha yeni sürümün kaydı) yeniden kaydedilirken korunur.</summary>
        [JsonExtensionData] public IDictionary<string, JToken> Unknown;
        public string ChildId;
        public string PathGift;             // kazanıldı, daha gösterilmedi (sandık sakin anda açılır)
        public int PathDays, PathLastDay;   // günün yolu: tamamlanan gün sayısı (seri değil), son sayılan gün
        public string PetId;            // pet_01 … pet_12; null = henüz seçilmedi
        public string PetName;
        public PetStats Stats;
        public XpSystem Xp = new XpSystem();
        public TaskStreak Streak = new TaskStreak();
        public Wallet Wallet = new Wallet();
        public Inventory Inventory = new Inventory();
        public TaskBoard Tasks = new TaskBoard();
        public List<Placement> Home = new List<Placement>();
        public int HomePaint;                      // evin duvar boyası (0 turkuaz; Evi süsle)
        public HashSet<string> Collection = new HashSet<string>();
        public HashSet<string> Badges = new HashSet<string>();
        public HashSet<string> SeenUnlocks = new HashSet<string>();   // kutlaması gösterilmiş açılışlar
        public List<int> GiftedLevels = new List<int>();              // L1: hediyesi verilmiş seviyeler (bir kez; List: WebGL kaydında denenmiş tür)
        public HashSet<string> SeenTips = new HashSet<string>();      // tamamlanan tanıtım ipuçları (Onboarding)
        public HashSet<string> VisitedRegions = new HashSet<string>(); // haritada ziyaret edilen bölgeler ("yeni" işareti için)
        public string LastRegion;                                       // adada en son girilen bölge: pet dönüşte onun kapısında belirir
        public Counters Counters = new Counters();
        public DailyQuestState DailyQuests = new DailyQuestState();
        public GardenState Garden = new GardenState();
        public PlayerSettings Settings = new PlayerSettings();
        public long LastSavedUtcTicks;
        public long LastSyncUtcTicks;
        public Island.SparkleState Sparkles = new Island.SparkleState();
        public Island.EventState Events = new Island.EventState();
        public Island.GatherState Gather = new Island.GatherState();   // kütük/çalı/taş toplama + kulübe (Island/Gathering)
        public Island.CampfireState Campfire = new Island.CampfireState();   // kamp ateşi harlama (Island/CampfireRules, GB18)
        public HashSet<string> HomeEffectsApplied = new HashSet<string>(); // ev eşyası etkisi bir kez (ilk yerleştirme)
        public bool StarterGiven;        // hoş geldin hediyesi verildi mi (App/StarterKit)
        public Island.SunStoneState SunStones = new Island.SunStoneState();   // Güneş Taşı (Ö1): kazanılan + yerleştirilen
        public SkillState Skills = new SkillState();                          // beceri yıldızları (Ö2)
        public Rewards.RewardBook Rewards = new Rewards.RewardBook();         // gerçek ödüller (Ö7): son bilinen liste + istekler
        public Pofi.Logic.Tasks.BoostState Boosts = new Pofi.Logic.Tasks.BoostState();             // zor görevde 2× XP teklifi (Y2)
        public Pofi.Logic.Story.StoryState Story = new Pofi.Logic.Story.StoryState();                 // hikâye, günlük, adalı istekleri, sürprizler
        public Pofi.Logic.Mail.GiftState Gifts = new Pofi.Logic.Mail.GiftState();                      // ebeveynin hediyeleri (açılanlar, haberi verilenler)
        public long FirstLaunchUtcTicks;  // ilk açılış: ilk gün akışı (App/FirstDay) en geç 24 saat sürer
        public Pofi.Logic.App.ChildPushState Push = new Pofi.Logic.App.ChildPushState();               // çocuğa anlık bildirim (K7 B): bu cihazdaki izin durumu

        public Pofi.Logic.App.FriendState Friends = new Pofi.Logic.App.FriendState();                  // adaya gelen arkadaşlar (App/FriendArrivals)

        [JsonIgnore] public bool HasPet => !string.IsNullOrEmpty(PetId) && !string.IsNullOrEmpty(PetName);

        /// <summary>Okunurken boş bulunup başlangıç değeriyle açılan bölümler (virgülle). Kayda da yazılır: sunucudaki sağlam yedekten geri alınana kadar unutulmaz (<see cref="SaveMend"/>).</summary>
        public string MendParts;
        [JsonIgnore] public bool Healed => !string.IsNullOrEmpty(MendParts);

        /// <summary>
        /// Varsayılanı dolu olan iç nesneler kayıtta da var mı; okurken tamamlanan (<see cref="Healed"/>) kayıt da eksik sayılır (bozuk ya da elle değiştirilmiş yedekte null olabilir; WebGL'de null başvuru ölümcül).
        /// Metin alanları sayılmaz.
        /// </summary>
        public bool IsComplete()
        {
            if (Healed) return false;
            var fresh = new GameState();   // varsayılanı dolu olan alanlar kayıtta da dolu olmalı
            foreach (var f in typeof(GameState).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                if (!f.FieldType.IsValueType && f.FieldType != typeof(string) && f.GetValue(fresh) != null && f.GetValue(this) == null) return false;
            return true;
        }

        public static GameState NewFor(string childId, DateTime nowUtc) =>
            new GameState { ChildId = childId, Stats = PetStats.New(nowUtc) };
    }

    /// <summary>JSON kayıt/yükleme + şema göçü. Bozuk kayıt oyunu çökertmez: null döner, çağıran yedekten ya da sunucudan yükler.</summary>
    public static class SaveCodec
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Formatting = Formatting.None,
            NullValueHandling = NullValueHandling.Include,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        private static readonly GameState Fresh = new GameState();

        /// <summary>Okurken boş (null) gelen alan yazılmaz: sınıfın kendi başlangıç değeri kalır (boş liste, boş cüzdan …), oyun ona takılmaz.</summary>
        private static readonly JsonSerializerSettings Reading = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        public static string Serialize(GameState s, DateTime nowUtc)
        {
            s.LastSavedUtcTicks = nowUtc.Ticks;
            s.Schema = GameState.CurrentSchema;
            return JsonConvert.SerializeObject(s, Settings);
        }

        /// <summary>Kayıt bozuk değil, daha yeni bir sürümün mü.</summary>
        public static bool Newer(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { return (JObject.Parse(json).Value<int?>("Schema") ?? 0) > GameState.CurrentSchema; }
            catch (Exception) { return false; }
        }

        public static GameState Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var obj = JObject.Parse(json);
                var schema = obj.Value<int?>("Schema") ?? 0;
                if (schema > GameState.CurrentSchema) return null; // daha yeni sürümün kaydı: dokunma
                Migrate(obj, schema);
                // bir bölümü (ya da bölümün içi) boş kayıt: cihazda başlangıç değeriyle açılır (çocuk kilitli kalmaz), boş bulunan bölümler not edilir; sunucudaki böyle bir yedek ne alınır ne üstüne yazılır
                var parts = SaveMend.Empty(obj, Fresh);
                SaveMend.FillArrays(obj);
                var state = obj.ToObject<GameState>(JsonSerializer.Create(Reading));
                state?.Stats?.Repair();
                if (state != null && parts.Count > 0) state.MendParts = string.Join(",", parts.Union(SaveMend.Parts(state)));
                state?.Story?.Diary.ForEach(d => d.Lines.RemoveAll(l => string.IsNullOrEmpty(l.Key)));   // anahtarı boş günlük satırı Defter'i durduruyordu (27 Aralık 2026)
                state?.Skills?.Normalize();   // eski beceri anahtarları (23 Ekim 2026 öncesi) → yeni altı beceri
                return state;
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is InvalidCastException || e is OverflowException || e is ArgumentException)
            {
                return null;   // yanlış türde alan da (ör. "Schema": "abc") bozuk kayıttır
            }
        }

        /// <summary>Şema göçleri burada sırayla uygulanır (ör. 1→2 alan adı değişikliği).</summary>
        private static void Migrate(JObject obj, int from)
        {
            if (from < 1)
            {
                obj["Schema"] = 1;
            }
            obj.Remove("HasPet");   // hesaplanan alan kayda da yazılıyordu; geri okununca "tanınmayan alan" sayılıp ikinci kez, eski değeriyle duruyordu (26 Aralık 2026)
        }
    }
}
