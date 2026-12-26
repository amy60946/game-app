using System.Collections.Generic;
using Pofi.Logic.Island;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gerçekçi doğa (25 Aralık 2026, görsel yenileme): gökyüzü resmi, güneş, ortam ışığı, kum ve su dokuları ile kıyı haritasını bütün gölgelendiricilere
    /// (PofiDoga.hlsl) tek yerden verir. Açıkken Pofi/* gölgelendiricileri gerçek ışıkla, kapalıyken eski hâlleriyle çizer: henüz geçmemiş ekranlar bozulmaz.
    /// Sahne kurulurken <see cref="Begin"/>, ekran kapanırken (OnDisable) <see cref="End"/>.
    /// </summary>
    public static class Nature
    {
        /// <summary>false: oyun 25 Aralık 2026 öncesi görünümüyle açılır (PofiDebug nature 0).</summary>
        public static bool Enabled = true;
        public static bool On { get; private set; }

        /// <summary>Gökyüzü resmindeki güneş (enlem dilimi 0,207) sahnedeki güneşle (Euler 42, −32) üst üste gelsin diye dönüş, tur olarak.</summary>
        private const float SkyTurn = -0.204f, SunPower = 3.68f, CoveTurn = 0.42f;      // CoveTurn: koyun kamerası göğün mavi, küçük kümeli yanına bakar (adanınki iri bulutun gri altına denk geliyordu)
        /// <summary>Doğrusal (1; 0,925; 0,80): öğleden sonra güneşi.</summary>
        public static readonly Color SunColor = new Color(1f, 0.967f, 0.906f);
        // gökyüzü resminden gelen ortam ışığı (xyz · yön + w), art/gercekci/pisir ile aynı resimden ölçüldü
        private static readonly Vector4 AmbR = new Vector4(-0.027f, 0.061f, 0.048f, 0.447f), AmbG = new Vector4(-0.018f, 0.141f, 0.024f, 0.484f), AmbB = new Vector4(0.002f, 0.293f, -0.021f, 0.534f);

        private static readonly int SkyTexId = Shader.PropertyToID("_PofiSkyTex"), SkyId = Shader.PropertyToID("_PofiSky"), DuskId = Shader.PropertyToID("_PofiDusk");
        private static readonly int RoomId = Shader.PropertyToID("_PofiOda");      // oda ışığı: xy pencerenin güneşe dik düzlemdeki yeri, z arka duvar, w açık
        private static readonly int SeaYId = Shader.PropertyToID("_PofiSu");      // deniz yüzeyinin dünya yüksekliği (adada 0)
        private static readonly int DipId = Shader.PropertyToID("_PofiDip"), DipKId = Shader.PropertyToID("_PofiDipK");      // su altı: suyun rengi; yüzeyin yüksekliği, görüş, ışık ağı, sönme
        private static readonly int LamNId = Shader.PropertyToID("_PofiLamN"), LamPId = Shader.PropertyToID("_PofiLamP"), LamCId = Shader.PropertyToID("_PofiLamC");      // yakındaki ışıklar: yer + erim, renk × güç
        private static readonly int LandId = Shader.PropertyToID("_PofiLand"), LandRectId = Shader.PropertyToID("_PofiLandRect");
        private static readonly int AmbRId = Shader.PropertyToID("_PofiAmbR"), AmbGId = Shader.PropertyToID("_PofiAmbG"), AmbBId = Shader.PropertyToID("_PofiAmbB");
        private static readonly int SandId = Shader.PropertyToID("_PofiSand"), SandNId = Shader.PropertyToID("_PofiSandN"), CausticId = Shader.PropertyToID("_PofiCaustic"), RockId = Shader.PropertyToID("_PofiRock"), RockNId = Shader.PropertyToID("_PofiRockN");

        private static IslandTerrain _landFor;
        private static Vector4 _landAt;
        private static Texture2D _land;
        private static Mesh _sea;

        /// <summary>
        /// Yalnız genel gölgelendirici değişkenine bağlı dokular. Unity bunları "kullanılıyor" saymaz: <c>MemoryCare</c>'in
        /// <c>UnloadUnusedAssets</c>'i siliyor, kum siyah ve gök gri çıkıyordu (25 Aralık 2026, ilk tam derleme). Burada tutulur, adadan çıkınca bırakılır.
        /// </summary>
        private static readonly List<Texture2D> Keep = new List<Texture2D>();

        private static Texture2D Load(string name) => Resources.Load<Texture2D>("Nature/" + name);

        /// <summary>Gerçek ışığı açar. Gökyüzü resmi pakette yoksa hiçbir şey değişmez.</summary>
        public static void Begin(Stage stage)
        {
            if (!Enabled) return;
            var sky = Load("sky_day"); if (sky == null || Shader.Find("Pofi/Daylight") == null) return;
            On = true; _turn = CoveTurn; Special(false);
            Keep.Clear(); Keep.Add(sky);
            Shader.SetGlobalTexture(SkyTexId, sky);
            Set(SandId, "sand"); Set(SandNId, "sand_n"); Set(CausticId, "caustic"); Set(RockId, "rock"); Set(RockNId, "rock_n");
            Shader.SetGlobalVector(LandRectId, Vector4.zero); Shader.SetGlobalVector(RoomId, Vector4.zero); Shader.SetGlobalVector(DipId, Vector4.zero); Shader.SetGlobalVector(GeceId, Vector4.zero); Shader.SetGlobalVector(FenerId, Vector4.zero); Shader.SetGlobalFloat(SeaYId, 0f); Shader.SetGlobalFloat(LamNId, 0f);
            for (var i = 0; i < Rings.Length; i++) Rings[i] = new Vector4(0f, 0f, -100f, 0f);
            Shader.SetGlobalVectorArray(RingsId, Rings);
            Dusk(0f);
            if (stage != null) stage.Daylight(true, SunColor);
        }

        /// <summary>
        /// Özel sahnelerin ışığını (ev, mağara, su altı, gece, uzay, yakın ışıklar) yapan gölgelendirici sürümünü açar. Adada kapalıdır: açık kalırsa hesaplanmadığı hâlde
        /// kare hızını yarıya indirir (PofiDoga.hlsl, _POFI_OZEL). Yeni bir özel sahne ışığını yazmadan önce bunu açar; <see cref="Begin"/> ve <see cref="End"/> kapatır.
        /// </summary>
        private static void Special(bool on)
        {
            if (_special == on) return; _special = on;
            if (on) Shader.EnableKeyword("_POFI_OZEL"); else Shader.DisableKeyword("_POFI_OZEL");
        }
        private static bool _special;

        /// <summary>
        /// Oda ışığı (Evim, dolap, dükkân): güneş çıtalı pencerelerden zemine düşer, gölge ahşabın ve badananın sekmesiyle ılıktır, tavan ve köşeler kuytudur
        /// (PofiDoga: PofiPencere, PofiKuytu). <paramref name="wall"/>: arka duvarın dünya z'si.
        /// </summary>
        public static void Room(Stage stage, float wall)
        {
            Begin(stage); if (!On) return; Special(true);
            Shader.SetGlobalVector(RoomId, new Vector4(0f, 1.15f, wall, 1f)); Shader.SetGlobalVector(SkyId, new Vector4(SkyTurn, 1f, 3.6f, 1f));
            Shader.SetGlobalVector(AmbRId, new Vector4(0.03f, 0.07f, 0.03f, 0.50f)); Shader.SetGlobalVector(AmbGId, new Vector4(0.03f, 0.065f, 0.03f, 0.44f)); Shader.SetGlobalVector(AmbBId, new Vector4(0.03f, 0.06f, 0.03f, 0.37f));
        }

        /// <summary>
        /// Mağara (Kristal Işığı): gün ışığı yalnız tavandaki delikten, kenarı girintili bir havuz olarak iner; ötesini kristaller ve fener aydınlatır (<see cref="Lamp"/>).
        /// <paramref name="pool"/>: ışık havuzunun ortası, zeminde.
        /// </summary>
        public static void Cave(Stage stage, Vector3 pool)
        {
            Begin(stage); if (!On) return; Special(true);
            Shader.SetGlobalVector(RoomId, new Vector4(pool.x, pool.y, pool.z, 2f)); Shader.SetGlobalVector(SkyId, new Vector4(SkyTurn, 1f, 3.4f, 1f));
            Shader.SetGlobalVector(AmbRId, new Vector4(0.004f, 0.060f, 0.006f, 0.125f)); Shader.SetGlobalVector(AmbGId, new Vector4(0.004f, 0.075f, 0.007f, 0.150f)); Shader.SetGlobalVector(AmbBId, new Vector4(0.004f, 0.100f, 0.010f, 0.200f));
        }

        // gölgelendiricideki dizinin boyu ilk verilişte belirlenir: her zaman 12 öğe gönderilir
        private const int LampMax = 12;
        private static readonly Vector4[] LamP = new Vector4[LampMax], LamC = new Vector4[LampMax];
        private static int _lamN;

        /// <summary>Yakındaki ışıkları (fener, parlayan kristal) baştan yazmaya başlar. Sıra önem sırasıdır: eski telefonda ilk birkaçı kalır.</summary>
        public static void LampsBegin() { _lamN = 0; }
        public static void Lamp(Vector3 at, float reach, Color c, float power)
        {
            if (!On || power <= 0.001f || _lamN >= (ViewCare.Level <= Logic.App.ViewQuality.Light ? 4 : ViewCare.Level == Logic.App.ViewQuality.Middle ? 8 : LampMax)) return;
            var l = c.linear; LamP[_lamN] = new Vector4(at.x, at.y, at.z, reach); LamC[_lamN] = new Vector4(l.r * power, l.g * power, l.b * power, 0f); _lamN++;
        }
        public static void LampsEnd() { if (!On) return; if (_lamN > 0) Special(true); Shader.SetGlobalVectorArray(LamPId, LamP); Shader.SetGlobalVectorArray(LamCId, LamC); Shader.SetGlobalFloat(LamNId, _lamN); }

        /// <summary>
        /// Su altı (Mercan Koyu, serbest dalış): güneş derine indikçe söner ve dalgaların topladığı ışık ağı olarak kıpırdar, uzak yer suyun rengine karışır (PofiDoga: PofiDip*).
        /// <paramref name="top"/>: su yüzünün dünya yüksekliği. Göl daha yeşil ve bulanıktır.
        /// </summary>
        public static void Dive(Stage stage, float top, bool lake)
        {
            Begin(stage); if (!On) return; Special(true);
            Shader.SetGlobalVector(DipId, lake ? new Vector4(0.045f, 0.170f, 0.105f, 1f) : new Vector4(0.016f, 0.190f, 0.330f, 1f)); Shader.SetGlobalVector(DipKId, new Vector4(top, lake ? 0.075f : 0.045f, 1f, lake ? 1.2f : 1f));
            Shader.SetGlobalVector(SkyId, new Vector4(CoveTurn, 1f, lake ? 4.4f : 4.6f, 1f));
            Shader.SetGlobalVector(AmbRId, lake ? new Vector4(0f, 0.12f, 0.02f, 0.22f) : new Vector4(0f, 0.10f, 0.02f, 0.20f)); Shader.SetGlobalVector(AmbGId, lake ? new Vector4(0f, 0.19f, 0.03f, 0.33f) : new Vector4(0f, 0.20f, 0.03f, 0.36f)); Shader.SetGlobalVector(AmbBId, lake ? new Vector4(0f, 0.13f, 0.03f, 0.24f) : new Vector4(0f, 0.22f, 0.03f, 0.44f));
        }

        /// <summary>
        /// Pencerenin ardındaki ada: gerçek adadan çekilmiş resim (Resources/Nature/view), <paramref name="half"/> yarıçaplı cam. Yeni görünüm kapalıysa null.
        /// </summary>
        public static GameObject View(Transform parent, Vector3 at, float half)
        {
            var sh = On ? Shader.Find("Pofi/View") : null; var tex = sh != null ? Load("view") : null; if (tex == null) return null;
            if (_pane == null) _pane = Pane();
            var go = new GameObject("view"); go.transform.SetParent(parent, false); go.transform.localPosition = at; go.transform.localScale = new Vector3(half, half, 1f); go.AddComponent<MeshFilter>().sharedMesh = _pane;
            if (!Panes.TryGetValue(half, out var m) || m == null) { Panes[half] = m = new Material(sh) { name = "window_view" }; m.SetFloat("_Half", 1f); m.SetVector("_Span", new Vector4(3.4f / half, 2.12f / half, 0.74f, 0.30f)); }
            m.SetTexture("_BaseMap", tex); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go;
        }

        /// <summary>Cam boyu başına tek ortak malzeme; resmi yalnız oda açıkken tutar (<see cref="End"/> bırakır).</summary>
        private static readonly Dictionary<float, Material> Panes = new Dictionary<float, Material>();
        private static Mesh _pane;
        private static Mesh Pane()
        {
            const int n = 48; var v = new Vector3[n + 1]; var t = new int[n * 3]; v[n] = Vector3.zero;
            for (var i = 0; i < n; i++) { var a = i * 2f * Mathf.PI / n; v[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); t[i * 3] = n; t[i * 3 + 1] = (i + 1) % n; t[i * 3 + 2] = i; }
            var m = new Mesh { name = "window_pane", vertices = v, triangles = t }; m.RecalculateBounds(); return m;
        }

        private static void Set(int id, string name) { var t = Load(name); if (t == null) return; Keep.Add(t); Shader.SetGlobalTexture(id, t); }

        public static void End(Stage stage)
        {
            if (!On) return;
            On = false; Shader.SetGlobalVector(PierId, Vector4.zero); Special(false); _landAt = Vector4.zero; Keep.Clear(); foreach (var m in Panes.Values) if (m != null) m.SetTexture("_BaseMap", null);
            Shader.SetGlobalVector(SkyId, Vector4.zero); Shader.SetGlobalVector(LandRectId, Vector4.zero); Shader.SetGlobalVector(DuskId, Vector4.zero); Shader.SetGlobalVector(RoomId, Vector4.zero); Shader.SetGlobalVector(DipId, Vector4.zero); Shader.SetGlobalVector(GeceId, Vector4.zero); Shader.SetGlobalVector(FenerId, Vector4.zero); Shader.SetGlobalFloat(SeaYId, 0f); Shader.SetGlobalFloat(LamNId, 0f); Shader.SetGlobalVector("_PofiZeminRect", Vector4.zero);
            if (stage != null) stage.Daylight(false, Color.white);
        }

        private static readonly int RingsId = Shader.PropertyToID("_PofiRings");
        private static readonly Vector4[] Rings = new Vector4[4];
        private static int _ring;

        /// <summary>Su yüzünde açılan halka: yüzeyin eğimini büker (deniz ve göl çizimi okur), yapışık bir çember çizilmez.</summary>
        public static void Ring(Vector3 at, float power)
        {
            Rings[_ring] = new Vector4(at.x, at.z, Time.timeSinceLevelLoad, Mathf.Clamp(power, 0.15f, 2f)); _ring = (_ring + 1) % Rings.Length;
            Shader.SetGlobalVectorArray(RingsId, Rings);
        }

        private static readonly int PileId = Shader.PropertyToID("_PofiKazik"), PierId = Shader.PropertyToID("_PofiIskele"), DeckId = Shader.PropertyToID("_PofiIskeleB");

        /// <summary>
        /// İskelenin kazıkları denize bildirilir (26 Aralık 2026): suya girdikleri yerde köpük, yüzeyde yansımaları çizilir. Ölçüler modelinki
        /// (art/code3d/bld/b_pier.py: boy 3,2, kazık aralığı 1,45 × 1,40); <paramref name="size"/> bölgenin boyu.
        /// </summary>
        public static void Pier(Vector3 at, float yaw, float size)
        {
            var s = size / 3.74f; var turn = Quaternion.Euler(0f, yaw, 0f); var piles = new Vector4[6];
            for (var i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * 1.45f, z = i < 3 ? -0.70f : 0.70f; var w = at + turn * new Vector3(x * s, 0f, z * s);
                piles[i] = new Vector4(w.x, w.z, 0.13f * s, (i % 3 == 2 ? 0.75f : z > 0f ? 0.86f : 0.52f) * s);
            }
            Shader.SetGlobalVectorArray(PileId, piles);
            Shader.SetGlobalVector(PierId, new Vector4(at.x, at.z, 4.2f * s, 1f));
            Shader.SetGlobalVector(DeckId, Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f ? new Vector4(0.65f * s, 1.6f * s, 0.30f * s, 0.46f * s) : new Vector4(1.6f * s, 0.65f * s, 0.30f * s, 0.46f * s));
        }

        /// <summary>Nokta adanın denizinde ya da gölünde, su yüzüne yakın mı? (yeni görünüm kapalıyken hep false)</summary>
        public static bool Wet(Vector3 at)
        {
            if (!On || _landFor == null || _landAt.w < 0.5f) return false;
            float x = at.x - _landAt.x, z = at.z - _landAt.z, level = _landFor.WaterLevel(x, z);
            return Mathf.Abs(at.y - _landAt.y - level) < 0.5f && _landFor.Height(x, z) < level;
        }

        /// <summary>Akşam: 0 gündüz … 1 alacakaranlık. Gök ve ortam ışığı lacivertleşir, ufuk ılık kalır; güneşin rengini sahne ayarlar.</summary>
        public static void Dusk(float k)
        {
            if (!On) return;
            Shader.SetGlobalVector(SkyId, new Vector4(SkyTurn, 1f, SunPower, 1f));
            var t = Mathf.InverseLerp(0.45f, 1f, k); var c = Vector3.Lerp(new Vector3(1.05f, 0.72f, 0.58f), new Vector3(0.34f, 0.34f, 0.62f), t);      // önce altın saat, sonra mor alacakaranlık; yüzler hep okunur
            Shader.SetGlobalVector(DuskId, new Vector4(c.x, c.y, c.z, k));
            Shader.SetGlobalVector(AmbRId, AmbR * Mathf.Lerp(1f, 0.50f, k)); Shader.SetGlobalVector(AmbGId, AmbG * Mathf.Lerp(1f, 0.47f, k)); Shader.SetGlobalVector(AmbBId, AmbB * Mathf.Lerp(1f, 0.62f, k));
        }

        /// <summary>Hikâye akşamında güneşin rengi: gündüz → altın → gülkurusu.</summary>
        public static Color DuskSun(Color day, float k) => Color.Lerp(Color.Lerp(day, new Color(1f, 0.74f, 0.47f), Mathf.InverseLerp(0f, 0.5f, k)), new Color(0.86f, 0.60f, 0.66f), Mathf.InverseLerp(0.45f, 1f, k));

        /// <summary>
        /// Küçük oyunların göğü (26 Aralık 2026): güneş <paramref name="yaw"/> yönünde durur; gök resmi ve gölgeyi dolduran ışık onunla birlikte döner, böylece gölge resimdeki
        /// güneşe uyar. <paramref name="gold"/> 0 gündüz … 1 altın saat: gök şeftali rengine döner, ufuk ılıktır. <paramref name="shade"/>: gölgeyi dolduran ışığın payı (mağara ağzında az).
        /// </summary>
        public static void Face(float yaw, float gold = 0f, float shade = 1f)
        {
            if (!On) return;
            _turn = Mathf.Repeat(-0.2929f - yaw / 360f, 1f); var q = Quaternion.Euler(0f, yaw + 32f, 0f);
            Shader.SetGlobalVector(SkyId, new Vector4(_turn, Mathf.Lerp(1f, 0.90f, gold), SunPower, 1f)); Shader.SetGlobalVector(DuskId, new Vector4(1.05f, 0.70f, 0.57f, gold));
            Vector4 Turn(Vector4 a, float dim) { dim *= shade; var v = q * new Vector3(a.x, a.y, a.z) * dim; return new Vector4(v.x, v.y, v.z, a.w * dim); }
            Shader.SetGlobalVector(AmbRId, Turn(AmbR, Mathf.Lerp(1f, 0.92f, gold))); Shader.SetGlobalVector(AmbGId, Turn(AmbG, Mathf.Lerp(1f, 0.74f, gold))); Shader.SetGlobalVector(AmbBId, Turn(AmbB, Mathf.Lerp(1f, 0.72f, gold)));
        }

        private static readonly int GeceId = Shader.PropertyToID("_PofiGece"), FenerId = Shader.PropertyToID("_PofiFener"), FenerPId = Shader.PropertyToID("_PofiFenerP"), FenerCId = Shader.PropertyToID("_PofiFenerC");

        /// <summary>
        /// Gece (Fener Nöbeti): 1 dolunaylı gece … 0 gün doğumu. Gök lacivertleşir, güneşin yerini dolunay ve yıldızlar alır (ay ana ışığın yönündedir), gölge mavi bir ay
        /// ışığıyla dolar. Ana ışığın rengini ve eğimini sahne ayarlar.
        /// </summary>
        public static void Night(float yaw, float k, float gold)
        {
            if (!On) return;
            Face(yaw, gold); Shader.SetGlobalVector(GeceId, new Vector4(k, 0.085f, 0.130f, 0.250f)); if (k <= 0.001f) return; Special(true);
            Shader.SetGlobalVector(SkyId, new Vector4(_turn, Mathf.Lerp(Mathf.Lerp(1f, 0.90f, gold), 1f, k), Mathf.Lerp(SunPower, 1f, k), 1f));
            Vector4 Mix(Vector4 a, Vector4 b) => Vector4.Lerp(a * Mathf.Lerp(1f, 0.74f, gold), b, k);
            Shader.SetGlobalVector(AmbRId, Mix(AmbR, new Vector4(0.006f, 0.028f, 0.004f, 0.060f))); Shader.SetGlobalVector(AmbGId, Mix(AmbG, new Vector4(0.009f, 0.044f, 0.006f, 0.092f))); Shader.SetGlobalVector(AmbBId, Mix(AmbB, new Vector4(0.014f, 0.080f, 0.010f, 0.165f)));
        }

        /// <summary>
        /// Ay yüzü (Gezegen Koşusu): siyah gök, yıldızlar, Samanyolu; hava yok. Gölgeyi yalnız aydınlık topraktan seken ışık ve Dünya'nın mavisi (<paramref name="earth"/> yönünden) açar.
        /// Güneşin yönünü ve gücünü sahne ayarlar.
        /// </summary>
        public static void Space(Vector3 earth)
        {
            if (!On) return; Special(true); earth.Normalize(); Set(RegolitId, "regolit");
            Shader.SetGlobalVector(GeceId, new Vector4(2f, earth.x, earth.y, earth.z)); Shader.SetGlobalVector(SkyId, new Vector4(_turn, 1f, SunPower, 1f));
            // seken ışık aşağıdan, dolgu Dünya'dan: yukarı bakan yüzler koyu, yanlar okunur
            Vector4 Amb(float bounce, float blue, float fill) => new Vector4(earth.x * blue, earth.y * blue - bounce, earth.z * blue, fill);
            Shader.SetGlobalVector(AmbRId, Amb(0.022f, 0.012f, 0.078f)); Shader.SetGlobalVector(AmbGId, Amb(0.021f, 0.020f, 0.081f)); Shader.SetGlobalVector(AmbBId, Amb(0.019f, 0.040f, 0.096f));
        }
        private static readonly int RegolitId = Shader.PropertyToID("_PofiRegolit");

        /// <summary>Deniz fenerinin ışığı: suda <paramref name="at"/> çevresinde <paramref name="radius"/> yarıçaplı aydınlık; hüzmenin içindeki her şey <paramref name="lens"/>'ten gelen ışıkla aydınlanır.</summary>
        public static void Beacon(Vector3 at, float radius, float power, Vector3 lens, Color c)
        {
            if (!On) return; Special(true); var l = c.linear;
            Shader.SetGlobalVector(FenerId, new Vector4(at.x, at.z, Mathf.Max(0.2f, radius), power)); Shader.SetGlobalVector(FenerPId, lens); Shader.SetGlobalVector(FenerCId, new Vector4(l.r, l.g, l.b, 0f) * (6f * power));
        }

        private static float _turn = CoveTurn;

        /// <summary>Açık denizde suyun o anki yüksekliği (m) ve eğimi: Pofi/Sea'nin çizdiği dalganın aynısı. Yüzen her şey bununla iner çıkar; <paramref name="at"/> dünyadaki yer.</summary>
        public static float Swell(Vector3 at, out Vector2 slope)
        {
            float t = Time.timeSinceLevelLoad, y = 0f; slope = Vector2.zero;
            for (var k = 0; k < 4; k++) { var w = Waves[k]; var a = (at.x * w.x + at.z * w.y) * w.z - t * WaveRate[k].x + WaveRate[k].y; y += w.w * Mathf.Sin(a); slope += new Vector2(w.x, w.y) * (w.w * w.z * Mathf.Cos(a)); }
            return y;
        }

        // yön (x, z), sıklık, boy: PofiSea.shader Swell ile aynı
        private static readonly Vector4[] Waves = { new Vector4(0.2425f, 0.9701f, 0.42f, 0.13f), new Vector4(-0.3303f, 0.9439f, 0.63f, 0.062f), new Vector4(0.7526f, 0.6585f, 1.05f, 0.026f), new Vector4(-0.8742f, 0.4856f, 1.7f, 0.010f) };
        private static readonly Vector2[] WaveRate = { new Vector2(1.35f, 0f), new Vector2(1.75f, 0.6f), new Vector2(2.35f, 0f), new Vector2(2.9f, 0f) };

        /// <summary>Kıyı haritası (yükseklik, kıyıya uzaklık): deniz, köpük ve ıslak kum aynı haritadan okur. Arazi başına bir kez kurulur.</summary>
        public static void Land(IslandTerrain t, Vector3 origin)
        {
            if (!On) return;
            if (_landFor != t || _land == null)
            {
                Chart(CoastField.Build(t.Height, t.MinX, t.MinZ, t.MaxX, t.MaxZ, 512)); _landFor = t;
            }
            Shader.SetGlobalTexture(LandId, _land);
            _landAt = new Vector4(origin.x, origin.y, origin.z, 1f);
            Shader.SetGlobalVector(LandRectId, new Vector4(_rect.x + origin.x, _rect.y + origin.z, _rect.z, _rect.w));
        }

        /// <summary>
        /// Ada dışındaki kıyı (giriş koyu): zemin <paramref name="height"/> (sahne metresi), deniz yüzeyi <paramref name="sea"/> yüksekliğinde. Harita, gölgelendiricinin
        /// beklediği orandadır (512 × 451): <paramref name="width"/> en, boyu ondan gelir.
        /// </summary>
        public static void Shore(System.Func<float, float, float> height, float minX, float minZ, float width, float sea, Vector3 origin)
        {
            if (!On) return;
            Chart(CoastField.Build((x, z) => height(x, z) - sea, minX, minZ, minX + width, minZ + width * 451f / 512f, 512)); _landFor = null;
            Shader.SetGlobalVector(SkyId, new Vector4(_turn, 1f, SunPower, 1f));
            Shader.SetGlobalTexture(LandId, _land); Shader.SetGlobalFloat(SeaYId, origin.y + sea); Shader.SetGlobalVector(LandRectId, new Vector4(_rect.x + origin.x, _rect.y + origin.z, _rect.z, _rect.w));
        }

        private static void Chart(CoastField f)
        {
            if (_land != null) Object.Destroy(_land);
            var px = new ushort[f.Height.Length * 2];
            for (var k = 0; k < f.Height.Length; k++) { px[k * 2] = Mathf.FloatToHalf(f.Height[k]); px[k * 2 + 1] = Mathf.FloatToHalf(f.Shore[k]); }
            _land = new Texture2D(f.Nx, f.Nz, TextureFormat.RGHalf, false, true) { name = "PofiLand", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _land.SetPixelData(px, 0); _land.Apply(false, true); _rect = new Vector4(f.X0, f.Z0, 1f / f.W, 1f / f.D);
        }

        /// <summary>Ufuktaki ada: adanın denizden çekilmiş resmi (Resources/Nature/isle, art/gercekci/pisir/uzakada.py); alt kenarı su çizgisidir.</summary>
        public static GameObject Isle(Transform parent, Vector3 at, float width, List<Object> owned)
        {
            var sh = On ? Shader.Find("Pofi/Isle") : null; var tex = sh != null ? Load("isle") : null; if (tex == null) return null;
            Keep.Add(tex); var m = new Material(sh); owned.Add(m); m.SetTexture("_BaseMap", tex); var h = width / 4.66f; var go = new GameObject("isle"); go.transform.SetParent(parent, false); go.transform.localPosition = at;
            var q = new Mesh { name = "isle", vertices = new[] { new Vector3(-width * 0.5f, 0f, 0f), new Vector3(width * 0.5f, 0f, 0f), new Vector3(width * 0.5f, h, 0f), new Vector3(-width * 0.5f, h, 0f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; owned.Add(q); q.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = q; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return go;
        }

        private static Vector4 _rect;

        /// <summary>Deniz: kameranın çevresinde sık, ufka doğru seyrelen tek ağ (köşeleri Pofi/Sea yerleştirir). Yoksa null: eski deniz kurulur.</summary>
        public static GameObject Sea(Transform parent, float level, System.Collections.Generic.List<Object> owned)
        {
            var sh = On ? Shader.Find("Pofi/Sea") : null; if (sh == null) return null;
            var m = new Material(sh); owned.Add(m);
            m.SetTexture("_Waves", Load("waves")); m.SetTexture("_FoamTex", Load("foam")); m.SetFloat("_Half", 1f); m.SetFloat("_Level", level);
            if (_sea == null) _sea = Grid(180);
            var go = new GameObject("Water"); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(0f, level, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = _sea;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        private static Mesh Grid(int n)
        {
            var v = new Vector3[(n + 1) * (n + 1)]; var tri = new int[n * n * 6]; var k = 0;
            for (var j = 0; j <= n; j++) for (var i = 0; i <= n; i++) v[j * (n + 1) + i] = new Vector3(i * 2f / n - 1f, 0f, j * 2f / n - 1f);
            for (var j = 0; j < n; j++) for (var i = 0; i < n; i++)
            {
                var a = j * (n + 1) + i;
                tri[k++] = a; tri[k++] = a + n + 1; tri[k++] = a + 1; tri[k++] = a + 1; tri[k++] = a + n + 1; tri[k++] = a + n + 2;
            }
            // gölgelendirici köşeleri kameraya göre dağıtır: sınır bütün denizi kapsar, ağ hiç elenmez
            return new Mesh { name = "PofiSea", vertices = v, triangles = tri, bounds = new Bounds(Vector3.zero, new Vector3(8000f, 40f, 8000f)) };
        }
    }
}
