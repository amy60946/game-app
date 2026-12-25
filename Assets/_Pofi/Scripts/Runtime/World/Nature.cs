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
        private const float SkyTurn = -0.204f, SunPower = 3.68f;
        /// <summary>Doğrusal (1; 0,925; 0,80): öğleden sonra güneşi.</summary>
        private static readonly Color SunColor = new Color(1f, 0.967f, 0.906f);
        // gökyüzü resminden gelen ortam ışığı (xyz · yön + w), art/gercekci/pisir ile aynı resimden ölçüldü
        private static readonly Vector4 AmbR = new Vector4(-0.027f, 0.061f, 0.048f, 0.447f), AmbG = new Vector4(-0.018f, 0.141f, 0.024f, 0.484f), AmbB = new Vector4(0.002f, 0.293f, -0.021f, 0.534f);

        private static readonly int SkyTexId = Shader.PropertyToID("_PofiSkyTex"), SkyId = Shader.PropertyToID("_PofiSky"), DuskId = Shader.PropertyToID("_PofiDusk");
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
            On = true;
            Keep.Clear(); Keep.Add(sky);
            Shader.SetGlobalTexture(SkyTexId, sky);
            Set(SandId, "sand"); Set(SandNId, "sand_n"); Set(CausticId, "caustic"); Set(RockId, "rock"); Set(RockNId, "rock_n");
            Shader.SetGlobalVector(LandRectId, Vector4.zero);
            for (var i = 0; i < Rings.Length; i++) Rings[i] = new Vector4(0f, 0f, -100f, 0f);
            Shader.SetGlobalVectorArray(RingsId, Rings);
            Dusk(0f);
            if (stage != null) stage.Daylight(true, SunColor);
        }

        private static void Set(int id, string name) { var t = Load(name); if (t == null) return; Keep.Add(t); Shader.SetGlobalTexture(id, t); }

        public static void End(Stage stage)
        {
            if (!On) return;
            On = false; _landAt = Vector4.zero; Keep.Clear();
            Shader.SetGlobalVector(SkyId, Vector4.zero); Shader.SetGlobalVector(LandRectId, Vector4.zero); Shader.SetGlobalVector(DuskId, Vector4.zero);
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
            Shader.SetGlobalVector(DuskId, new Vector4(0.10f, 0.13f, 0.30f, k));
            Shader.SetGlobalVector(AmbRId, AmbR * Mathf.Lerp(1f, 0.20f, k)); Shader.SetGlobalVector(AmbGId, AmbG * Mathf.Lerp(1f, 0.22f, k)); Shader.SetGlobalVector(AmbBId, AmbB * Mathf.Lerp(1f, 0.40f, k));
        }

        /// <summary>Kıyı haritası (yükseklik, kıyıya uzaklık): deniz, köpük ve ıslak kum aynı haritadan okur. Arazi başına bir kez kurulur.</summary>
        public static void Land(IslandTerrain t, Vector3 origin)
        {
            if (!On) return;
            if (_landFor != t || _land == null)
            {
                if (_land != null) Object.Destroy(_land);
                var f = CoastField.Build(t.Height, t.MinX, t.MinZ, t.MaxX, t.MaxZ, 512);
                var px = new ushort[f.Height.Length * 2];
                for (var k = 0; k < f.Height.Length; k++) { px[k * 2] = Mathf.FloatToHalf(f.Height[k]); px[k * 2 + 1] = Mathf.FloatToHalf(f.Shore[k]); }
                _land = new Texture2D(f.Nx, f.Nz, TextureFormat.RGHalf, false, true) { name = "PofiLand", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                _land.SetPixelData(px, 0); _land.Apply(false, true);
                _landFor = t; _rect = new Vector4(f.X0, f.Z0, 1f / f.W, 1f / f.D);
            }
            Shader.SetGlobalTexture(LandId, _land);
            _landAt = new Vector4(origin.x, origin.y, origin.z, 1f);
            Shader.SetGlobalVector(LandRectId, new Vector4(_rect.x + origin.x, _rect.y + origin.z, _rect.z, _rect.w));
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
