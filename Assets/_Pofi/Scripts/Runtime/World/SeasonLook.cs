using System;
using System.Collections.Generic;
using Pofi.Logic.Story;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gerçek takvimle mevsim görünüşü (H6, 23 Ekim 2026). Sonbaharda yapraklı ağaçlar ağaç ağaç altın/kızıla döner ve yaprak
    /// süzülür, kışın süslerin ve çatıların üstü karlanır ve kar yağar, ilkbaharda çiçek yaprakları uçuşur, 20 Aralık – 5 Ocak arası
    /// meydanda yılbaşı ışıkları yanar. Kaçırılırsa kaybolan bir şey yok. Toon/Grass gölgelendiricileri _PofiAutumn, _PofiSnow okur.
    /// </summary>
    public static class SeasonLook
    {
        /// <summary>Görsel deneme (PofiDebug "season ..."): autumn, winter, spring, summer, holiday; boş = takvim.</summary>
        public static string Override;
        private static readonly HashSet<Material> Marked = new HashSet<Material>();

        public static Season Current(DateTime local) =>
            Override == "autumn" ? Season.Autumn : Override == "winter" || Override == "holiday" ? Season.Winter :
            Override == "spring" ? Season.Spring : Override == "summer" ? Season.Summer : Seasons.For(local);

        public static bool Holiday(DateTime local) => Override == "holiday" || (string.IsNullOrEmpty(Override) && Seasons.HolidayLights(local));

        /// <summary>Ada dışındaki ekranlar mevsim boyası almaz (toprak ve çimen solmasın); ada açılınca <see cref="Apply"/> yeniden kurar.</summary>
        public static void Clear() { Shader.SetGlobalFloat("_PofiAutumn", 0f); Shader.SetGlobalFloat("_PofiSnow", 0f); }

        public static void Apply(MapWorld world, DateTime local)
        {
            var s = Current(local);
            Shader.SetGlobalFloat("_PofiAutumn", s == Season.Autumn ? 1f : 0f);
            Shader.SetGlobalFloat("_PofiSnow", s == Season.Winter ? WinterSnow : 0f);
            if (s != Season.Summer) SeasonFall.Create(world.transform, s);
            if (Holiday(local)) HolidayLights.Build(world);
        }

        /// <summary>
        /// Kış karı artık hafif serpinti (22 Aralık 2026, kullanıcının referans videosu: canlı yeşil, çeşitli bitkiler): ağaç tepeleri ve çatılarda
        /// lekeler. Önceki 0,85 bütün çalı ve taşları beyaza boyuyor, bitki ve kabuk renkleri kayboluyordu. Dağın karı araziden gelir, değişmedi.
        /// </summary>
        public static float WinterSnow = 0.34f;

        /// <summary>Gövdeye oluklu, yosunlu kabuk (Pofi/Toon _Bark): 1 ağaç, 2 kök parçası.</summary>
        public static void Bark(Transform t, float kind)
        {
            if (t == null) return;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m != null && m.HasProperty("_Bark")) m.SetFloat("_Bark", kind);
        }

        /// <summary>Ada süsü/yapısı malzemelerini işaretle: kışın karlanır; yapraklıysa sonbaharda renk değiştirir.</summary>
        public static void Mark(Transform t, bool foliage)
        {
            if (t == null) return;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.HasProperty("_Env")) continue;
                    if (!Marked.Add(m) && !foliage) continue;
                    m.SetFloat("_Env", 1f);
                    if (foliage) m.SetFloat("_Foliage", 1f);
                }
        }
    }

    /// <summary>
    /// Kameranın çevresinde süzülen yaprak (sonbahar), kar (kış) ya da çiçek yaprağı (ilkbahar). Az ve yavaş. Parçacık modülü
    /// kullanılmaz (projede yok, WebGL boyutu): kameraya dönük küçük dörtgenler kendi döngüsünde düşer, aşağı inince yukarıda yeniden doğar.
    /// </summary>
    public sealed class SeasonFall : MonoBehaviour
    {
        private Season _s;
        private Transform[] _q;
        private Vector3[] _p;
        private float[] _ph, _sp, _sz;
        private static readonly Dictionary<Season, Material> Mats = new Dictionary<Season, Material>();
        private const float Box = 17f, Top = 10f, Bottom = -3f;

        public static SeasonFall Create(Transform parent, Season s)
        {
            var go = new GameObject("season_" + s);
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<SeasonFall>();
            f._s = s;
            var n = s == Season.Winter ? 140 : 46;
            f._q = new Transform[n]; f._p = new Vector3[n]; f._ph = new float[n]; f._sp = new float[n]; f._sz = new float[n];
            var m = Mat(s);
            var rnd = new System.Random(7);
            for (var i = 0; i < n; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(go.transform, false);
                var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                f._q[i] = q.transform;
                f._p[i] = new Vector3(((float)rnd.NextDouble() * 2f - 1f) * Box, Bottom + (float)rnd.NextDouble() * (Top - Bottom), ((float)rnd.NextDouble() * 2f - 1f) * Box);
                f._ph[i] = (float)rnd.NextDouble() * 10f;
                f._sp[i] = s == Season.Winter ? 0.7f + (float)rnd.NextDouble() * 0.5f : 0.45f + (float)rnd.NextDouble() * 0.35f;
                f._sz[i] = s == Season.Winter ? 0.08f + (float)rnd.NextDouble() * 0.08f : 0.16f + (float)rnd.NextDouble() * 0.12f;
            }
            return f;
        }

        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            // kutu kameranın önünde ve biraz yukarısında: düşen parçalar kadrajdan geçer
            var fw = cam.transform.forward; fw.y = 0f;
            var c = cam.transform.position + fw.normalized * 8f;
            transform.position = c;
            var t = Time.time; var dt = Time.deltaTime;
            var face = cam.transform.rotation;
            for (var i = 0; i < _q.Length; i++)
            {
                var p = _p[i];
                p.y -= _sp[i] * dt;
                var sway = _s == Season.Winter ? 0.25f : 0.8f;
                p.x += Mathf.Sin(t * 0.9f + _ph[i]) * sway * dt;
                p.z += Mathf.Cos(t * 0.7f + _ph[i] * 1.3f) * sway * 0.6f * dt;
                if (p.y < Bottom) { p.y = Top; p.x = Mathf.Repeat(p.x * 7.13f + 3f, Box * 2f) - Box; }
                _p[i] = p;
                var q = _q[i];
                q.localPosition = p;
                q.rotation = face * Quaternion.Euler(0f, 0f, _s == Season.Winter ? 0f : (t * 60f + _ph[i] * 40f));
                q.localScale = Vector3.one * _sz[i];
            }
        }

        private static Material Mat(Season s)
        {
            if (Mats.TryGetValue(s, out var m) && m != null) return m;
            m = InkHeart.SpriteMat(Tex(s));
            return Mats[s] = m;
        }

        /// <summary>Kodla çizilen tek parça: kar = yumuşak nokta, yaprak = turuncu/kızıl damla yaprak, çiçek = pembe yaprak.</summary>
        private static Texture2D Tex(Season s)
        {
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "season_" + s };
            var px = new Color32[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var u = (x - n * 0.5f) / (n * 0.5f); var v = (y - n * 0.5f) / (n * 0.5f);
                    Color c;
                    if (s == Season.Winter)
                    {
                        var d = Mathf.Sqrt(u * u + v * v);
                        var a = Mathf.Clamp01(1f - d); c = new Color(1f, 1f, 1f, a * a * (3f - 2f * a));
                    }
                    else
                    {
                        // sivri uçlu, sapı olan yaprak: orta damar, yan damarlar, kenara doğru koyulaşma
                        var w = v < -0.78f ? (s == Season.Autumn ? 0.035f : 0f) : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01((v + 0.78f) / 1.72f) * Mathf.PI)), 0.8f) * (s == Season.Autumn ? 0.50f * (1f - 0.18f * (v + 0.78f)) + 0.018f * Mathf.Sin(v * 34f) : 0.56f);
                        var a = Mathf.Clamp01((w - Mathf.Abs(u)) * 26f) * (v < 0.96f && v > -0.97f ? 1f : 0f); var kenar = Mathf.Clamp01(Mathf.Abs(u) / Mathf.Max(w, 0.02f));
                        var orta = Mathf.Clamp01(1f - Mathf.Abs(u) / 0.035f); var yan = v > -0.7f ? Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat((v - Mathf.Abs(u) * 0.9f) * 5.5f, 1f) - 0.5f) / 0.13f) * (1f - kenar) : 0f; var ben = Mathf.PerlinNoise(x * 0.11f + 3f, y * 0.11f);
                        c = s == Season.Autumn
                            ? Color.Lerp(Color.Lerp(new Color(0.93f, 0.60f, 0.16f), new Color(0.80f, 0.27f, 0.11f), Mathf.Clamp01((v + 1f) * 0.35f + ben * 0.5f)) * (1.05f - 0.32f * kenar * kenar), new Color(0.98f, 0.80f, 0.42f), Mathf.Max(orta * 0.75f, yan * 0.40f))
                            : Color.Lerp(new Color(1f, 0.92f, 0.95f), new Color(0.97f, 0.60f, 0.74f), Mathf.Clamp01((v + 1f) * 0.35f + kenar * 0.25f)) * (1f - 0.06f * yan);
                        c.a = a;
                    }
                    px[y * n + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            return t;
        }
    }

    /// <summary>Yılbaşı ışıkları: meydanın çevresinde kurdeleli direkler arasında sarkık ışık dizisi; üç grup cam ampul sırayla yavaşça parlar.
    /// Bütün kablo tek ağ, her yanma grubu tek ağ: direklerle birlikte 14 çizim.</summary>
    public sealed class HolidayLights : MonoBehaviour
    {
        private const int Poles = 10, PerSpan = 7;
        private static readonly int Glow = Shader.PropertyToID("_Glow");
        private readonly Material[] _glow = new Material[3];
        private readonly List<Mesh> _own = new List<Mesh>();
        private void OnDestroy() { foreach (var m in _glow) if (m != null) Destroy(m); foreach (var m in _own) if (m != null) Destroy(m); }

        public static void Build(MapWorld world)
        {
            var root = new GameObject("holiday_lights").transform; root.SetParent(world.transform, false);
            var h = root.gameObject.AddComponent<HolidayLights>(); var cx = world.Terrain.PlazaX; var cz = world.Terrain.PlazaZ; const float rad = 7.5f, top = 2.7f; var tops = new Vector3[Poles];
            for (var i = 0; i < Poles; i++)
            {
                var a = i * Mathf.PI * 2f / Poles; var x = cx + Mathf.Cos(a) * rad; var z = cz + Mathf.Sin(a) * rad; var y = world.Terrain.Height(x, z);
                var p = FestivalProps.WinterPost(root, top); p.localPosition = new Vector3(x, y, z); p.localRotation = Quaternion.Euler(0f, 90f - a * Mathf.Rad2Deg, 0f);   // fiyonk dışa, gelene bakar
                tops[i] = new Vector3(x, y + top - 0.05f, z);
            }
            var wire = new Craft(); var bulbs = new[] { new Craft(), new Craft(), new Craft() }; var k = 0;
            for (var i = 0; i < Poles; i++) FestivalProps.LightString(wire, bulbs, tops[i], tops[(i + 1) % Poles], 0.55f, PerSpan, ref k);
            h.Show("kablo", wire, Craft.Solid); for (var g = 0; g < 3; g++) h.Show("ampul" + g, bulbs[g], h._glow[g] = Craft.Make(2f, 0f));
        }

        private void Show(string name, Craft c, Material m)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); var mesh = c.Mesh(name); _own.Add(mesh); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Üç grup sırayla parlar (yumuşak nefes; yanıp sönme ve parlama yok).</summary>
        private void Update()
        {
            for (var g = 0; g < 3; g++) if (_glow[g] != null) _glow[g].SetFloat(Glow, 0.75f + 0.45f * Mathf.Sin(Time.time * 1.6f + g * 2.1f));
        }
    }
}
