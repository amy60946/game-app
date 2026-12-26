using System.Collections.Generic;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Gerçek (Meshy) varlıklar: Resources/Pets/&lt;id&gt;/&lt;id&gt;.fbx, Resources/Env/&lt;ad&gt;/&lt;ad&gt;.fbx.
    /// Varsa kullanılır, yoksa yer tutucuya dönülür. Malzeme çalışma anında URP Lit olarak kurulur
    /// (taban renk + normal haritası), boy hedef yüksekliğe ölçeklenir, ayaklar y = 0'a oturur.
    /// </summary>
    public static class RealAssets
    {
        private static Material _base;
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        public static bool HasPet(string petId) => Resources.Load<GameObject>($"Pets/{petId}/{petId}") != null;

        /// <summary>
        /// Büyüme evresine özel model (Okti, 20 Ekim 2026: çocuk / ergen / yetişkin ayrı Meshy modelleri): Pets/&lt;id&gt;_yavru|genc|yetiskin.
        /// Yoksa tek model (eski petler; evre yalnız ölçekle gösterilir).
        /// </summary>
        public static string StageModel(string petId, Logic.Progression.GrowthStage stage)
        {
            var id = petId + "_" + stage.ToString().ToLowerInvariant();
            if (HasPet(id)) return id;
            // Okti'nin iki bedeni var (kısa ve uzun): yetişkin, uzun bedenin büyüğüdür
            if (stage == Logic.Progression.GrowthStage.Yetiskin && HasPet(petId + "_genc")) return petId + "_genc";
            return petId;
        }

        /// <summary>Gerçek pet modeli + animasyonlar. Yoksa null.</summary>
        public static Transform Pet(string petId, Transform parent, float height)
        {
            var prefab = Resources.Load<GameObject>($"Pets/{petId}/{petId}");
            if (prefab == null) return null;
            var root = new GameObject(petId + "_real").transform;
            root.SetParent(parent, false);
            var go = Object.Instantiate(prefab, root, false);
            go.name = "model";
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * go.transform.localRotation;   // Meshy/Blender önü +Z → kameraya (−Z) dön
            ApplyMaterial(go, $"Pets/{petId}/{petId}", 0.28f); FurLayers.Add(go, $"Pets/{petId}/{petId}");
            Fit(root, go.transform, height);

            RestPose.Capture(go);   // eşyalar bu duruşta yerleşir (animasyon başlamadan)
            var anim = go.GetComponent<Animation>() ?? go.AddComponent<Animation>();
            var face = PetFace.Track(petId) != null;
            if (!face) GaitCalm.Add(go);       // eski petlerde yürüyüş/koşu salınımı yumuşar; yeni karakterlerin yürüyüşü zaten kendine göre çizildi
            foreach (var clip in Resources.LoadAll<AnimationClip>($"Pets/{petId}"))
            {
                clip.legacy = true;
                if (anim.GetClip(clip.name) == null) anim.AddClip(clip, clip.name);
            }
            // döngüsel klipler: içe aktarma ayarı Legacy durumuna her zaman geçmiyor (yürüme 2 adımda duruyordu) → çalışırken de döngü
            foreach (var loop in LoopClips)
                if (anim.GetClip(loop) != null) anim[loop].wrapMode = WrapMode.Loop;
            if (face) PetFace.Add(go, petId, anim);
            if (anim.GetClip("idle") != null)
            {
                anim.clip = anim.GetClip("idle");
                anim.Play("idle");
            }
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            AddSockets(root, go.transform);
            Grounded = FootGap(root, anim, height);
            root.position -= Vector3.up * (Grounded * root.lossyScale.y);
            return root;
        }

        /// <summary>Son kurulan petin ayağı kaç birim havadaydı (hata ayıklama: "cos").</summary>
        public static float Grounded { get; private set; }

        /// <summary>
        /// Çizici sınırı deri ağında gerçek ağdan büyüktür: sığdırma peti yerden biraz yukarıda bırakıyordu (22 Aralık 2026). Bekleme
        /// duruşunda en alttaki köşe kemiklerle hesaplanır, kök o kadar indirilir; eşya yuvaları köke bağlı olduğu için kaymaz.
        /// </summary>
        private static float FootGap(Transform root, Animation anim, float height)
        {
            if (anim.isPlaying) anim.Sample();
            var low = float.MaxValue;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = r.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var v = mesh.vertices; var w = mesh.boneWeights; var bind = mesh.bindposes; var bones = r.bones;
                if (w.Length != v.Length || bind.Length != bones.Length) continue;
                var m = new Matrix4x4[bones.Length];
                for (var i = 0; i < m.Length; i++) m[i] = (bones[i] != null ? bones[i].localToWorldMatrix : Matrix4x4.identity) * bind[i];
                for (var i = 0; i < v.Length; i++)
                {
                    var b = w[i];
                    var y = b.weight0 * m[b.boneIndex0].MultiplyPoint3x4(v[i]).y;
                    if (b.weight1 > 0f) y += b.weight1 * m[b.boneIndex1].MultiplyPoint3x4(v[i]).y;
                    if (b.weight2 > 0f) y += b.weight2 * m[b.boneIndex2].MultiplyPoint3x4(v[i]).y;
                    if (b.weight3 > 0f) y += b.weight3 * m[b.boneIndex3].MultiplyPoint3x4(v[i]).y;
                    if (y < low) low = y;
                }
            }
            if (low == float.MaxValue || root.lossyScale.y < 1e-4f) return 0f;
            var gap = (low - root.position.y) / root.lossyScale.y;
            return Mathf.Abs(gap) < height * 0.25f ? gap : 0f;      // beklenmeyen ölçü: dokunma
        }

        /// <summary>Gerçek çevre modeli (palmiye, ada parçası…). Yoksa null.</summary>
        public static Transform Env(string name, Transform parent, float height)
        {
            var prefab = Resources.Load<GameObject>($"Env/{name}/{name}");
            if (prefab == null) return null;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var go = Object.Instantiate(prefab, root, false);
            ApplyMaterial(go, $"Env/{name}/{name}", 0.15f);
            if (!name.StartsWith("res_") || ResidentRig.Attach(root, go.transform, name.Substring(4), height) == null) Fit(root, go.transform, height);
            return root;
        }

        /// <summary>Çevre modeli, yatay en büyük boyutu <paramref name="footprint"/> olacak şekilde (harita karoları için).</summary>
        public static Transform EnvFootprint(string name, Transform parent, float footprint, float yaw = 0f) =>
            Footprint("Env", name, parent, footprint, yaw);

        /// <summary>
        /// v6 ada modeli (art/code3d/v6/assets_v6_game.py): gerçek ölçüde dışa aktarılmış; yalnız <paramref name="scale"/> ile büyütülür,
        /// taban = modelin orijini (taslaktaki yerleşimle birebir).
        /// </summary>
        public static Transform EnvScaled(string name, Transform parent, float scale, float yaw = 0f)
        {
            var tree = TreeMeshes.Create(name, parent, scale, yaw);      // ağaç ve çalılar kodla örülür (23 Aralık 2026)
            if (tree != null) return tree;
            var rock = NatureMeshes.Prop(name, parent, scale, yaw);      // kayalar da
            if (rock != null) return rock;
            var prefab = Resources.Load<GameObject>($"Env/{name}/{name}");
            if (prefab == null) return null;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            if (name.StartsWith("res_"))
            {
                // iskeletli adalı: eski dosyanın boyu; iskelet kendi yönlü köküne bağlanır (kapalı/açık kanat ayrımı onun işi)
                var turn = new GameObject("yon").transform; turn.SetParent(root, false); turn.localRotation = Quaternion.Euler(0f, yaw, 0f);      // adalıların önü +Z
                var rigged = Object.Instantiate(prefab, turn, false);
                ApplyMaterial(rigged, $"Env/{name}/{name}", 0.15f);
                var who = name.Substring(4);
                if (ResidentRig.Attach(turn, rigged.transform, who, ResidentRig.OldHeight(who) * scale) != null) return root;
                Object.DestroyImmediate(turn.gameObject);
            }
            var go = Object.Instantiate(prefab, root, false);
            // Blender→FBX (ileri −Z, yukarı Y) + Unity'nin X çevirmesi: Blender (x, y) → Unity (−x, −y). Taslak koordinatı (x, z) = Blender (x, y)
            // olduğundan model 180° döndürülür (mağara ağzı, tapınak önü, kayak bayrakları taslaktaki yöne bakar).
            go.transform.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f) * go.transform.localRotation;
            // FBX birim ölçeği içe aktarmada farklı yorumlanabilir: gerçek boy tablosuna (Data/env_v6_sizes.json) göre düzelt
            var fix = 1f;
            if (V6Sizes().TryGetValue(name, out var real) && real > 0.0001f)
            {
                var b = Bounds(go.transform);
                var h = b.size.y / Mathf.Max(0.0001f, Mathf.Abs(root.lossyScale.y));
                if (h > 0.0001f) fix = real / h;
            }
            go.transform.localScale *= scale * fix;
            ApplyMaterial(go, $"Env/{name}/{name}", 0.15f);
            return root;
        }

        private static readonly Dictionary<string, float> LodFix = new Dictionary<string, float>();
        private static readonly Dictionary<string, GameObject> LodPrefab = new Dictionary<string, GameObject>();

        /// <summary>
        /// Uzak görünüm: <c>Env/ad/ad_lod.fbx</c> varsa (art/code3d/lod/make_lod.py) belli bir ekran boyunun altında sade ağ çizilir; aynı malzeme
        /// ve doku, aynı duruş. Çalı/kaya gibi alçaklar ufukta tümüyle kalkar. Oranlar ekran yüksekliğine göre (cihazdan bağımsız).
        /// </summary>
        public static void AddLod(Transform root, string name, bool low)
        {
            if (root == null || root.childCount == 0 || root.GetComponent<LODGroup>() != null) return;
            if (!LodPrefab.TryGetValue(name, out var prefab)) LodPrefab[name] = prefab = Resources.Load<GameObject>($"Env/{name}/{name}_lod");
            if (prefab == null) return;      // çoğu süsün uzak modeli yok: arama ad başına bir kez
            var full = root.GetChild(0); var fr = full.GetComponentsInChildren<Renderer>();
            if (fr.Length == 0) return;
            var go = Object.Instantiate(prefab, root, false).transform;
            go.localRotation = full.localRotation; go.localPosition = full.localPosition;
            // iki dosyanın birim ölçeği ayrı yorumlanabilir: ad başına bir kez boy oranı ölçülür (sadeleştirme boyu en çok %3 değiştirir)
            if (!LodFix.TryGetValue(name, out var fix))
            {
                go.localScale = full.localScale;
                float a = Bounds(full).size.y, b = Bounds(go).size.y;
                fix = b > 0.0001f && Mathf.Abs(a / b - 1f) > 0.05f ? a / b : 1f;
                LodFix[name] = fix;
            }
            go.localScale = full.localScale * fix;
            var lr = go.GetComponentsInChildren<Renderer>();
            foreach (var r in lr) r.sharedMaterial = fr[0].sharedMaterial;
            var g = root.gameObject.AddComponent<LODGroup>();
            g.SetLODs(low ? new[] { new LOD(0.09f, fr), new LOD(0.018f, lr) } : new[] { new LOD(0.26f, fr), new LOD(0.004f, lr) });
            g.RecalculateBounds();
        }

        private static Dictionary<string, float> _v6Sizes;

        private static Dictionary<string, float> V6Sizes()
        {
            if (_v6Sizes != null) return _v6Sizes;
            _v6Sizes = new Dictionary<string, float>();
            var ta = Resources.Load<TextAsset>("Data/env_v6_sizes");
            if (ta == null) return _v6Sizes;
            _v6Sizes = Logic.Island.EnvSizes.Parse(ta.text);
            return _v6Sizes;
        }

        /// <summary>Ev eşyası modeli, taban genişliğine göre (Resources/Items).</summary>
        public static Transform ItemFootprint(string id, Transform parent, float footprint, float yaw = 0f) =>
            Footprint("Items", id, parent, footprint, yaw);

        private static Transform Footprint(string folder, string name, Transform parent, float footprint, float yaw)
        {
            var prefab = Resources.Load<GameObject>($"{folder}/{name}/{name}");
            if (prefab == null) return null;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            var go = Object.Instantiate(prefab, root, false);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.localRotation;
            ApplyMaterial(go, $"{folder}/{name}/{name}", 0.15f);
            var b = Bounds(go.transform);
            var w = Mathf.Max(b.size.x, b.size.z);
            if (w <= 0.0001f) return root;
            if (folder == "Env")
            {
                // kodla yenilenen çevre modelleri (art/code3d, 15 Ekim 2026): zemin = modelin orijini (diorama tabanı yok;
                // iskele kazıkları suyun altına iner), yalnız ölçeklenir
                var s = footprint * Mathf.Abs(root.lossyScale.x) / w;
                go.transform.localScale *= s;
            }
            else Fit(root, go.transform, b.size.y * footprint / w);
            return root;
        }

        public static bool HasEnv(string id) => Resources.Load<GameObject>($"Env/{id}/{id}") != null;
        public static bool HasItem(string id) => Resources.Load<GameObject>($"Items/{id}/{id}") != null;

        /// <summary>Eşya modeli (Resources/Items/&lt;id&gt;), ölçeklenmemiş. Yoksa null.</summary>
        public static Transform Item(string id, Transform parent)
        {
            var prefab = Resources.Load<GameObject>($"Items/{id}/{id}");
            if (prefab == null) return null;
            var root = new GameObject(id).transform;
            root.SetParent(parent, false);
            var go = Object.Instantiate(prefab, root, false);
            ApplyMaterial(go, $"Items/{id}/{id}", 0.3f);
            var spin = Resources.Load<GameObject>($"Items/{id}/{id}_spin");   // dönen parça (pervane, balıklar): aynı koordinatta
            if (spin != null)
            {
                var sp = Object.Instantiate(spin, root, false);
                sp.name = SpinPart;
                ApplyMaterial(sp, $"Items/{id}/{id}_spin", 0.3f);
            }
            var glass = Resources.Load<GameObject>($"Items/{id}/{id}_glass");   // saydam parça (astronot kaskının camı): aynı koordinatta
            if (glass != null)
            {
                var gl = Object.Instantiate(glass, root, false);
                gl.name = "glass";
                if (!Materials.TryGetValue($"Items/{id}/{id}_glass", out var gm))
                {
                    gm = InkHeart.SpriteMat(Resources.Load<Texture2D>($"Items/{id}/{id}_glass_basecolor")); gm.name = id + "_glass";
                    Materials[$"Items/{id}/{id}_glass"] = gm;
                }
                foreach (var r in gl.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = gm;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                }
            }
            return root;
        }

        public const string SpinPart = "spin";

        /// <summary>
        /// Eşya yerine oturduktan sonra dönen parçayı kendi sınır merkezinden geçen dikey eksende (eşyanın yukarısı) döndürür.
        /// Parça yoksa bir şey yapmaz.
        /// </summary>
        public static void ArmSpin(Transform item, float degPerSec)
        {
            var sp = item.Find(SpinPart);
            if (sp == null) return;
            var any = false; Bounds b = default;
            foreach (var r in sp.GetComponentsInChildren<Renderer>())
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return;
            var pivot = new GameObject("spin_pivot").transform;
            pivot.SetParent(item, false);
            pivot.position = b.center;
            sp.SetParent(pivot, true);
            pivot.gameObject.AddComponent<SpinAxis>().Speed = degPerSec;
        }

        /// <summary>Paylaşılan malzemeyi bozmadan renk çarpanı (ör. kilitli bölge grisi).</summary>
        public static void Tint(Transform t, Color c)
        {
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", c);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(mpb);
        }

        /// <summary>Modelin dünya sınırları (etiket yüksekliği vb. için).</summary>
        public static Bounds WorldBounds(Transform t) => Bounds(t);

        /// <summary>Önbellekli Meshy/kod varlığı malzemesi (doku &lt;texBase&gt;_basecolor, stil Pofi/Toon). Paylaşılır: yok edilmez.</summary>
        public static Material SharedMaterial(string texBase, float smoothness)
        {
            ApplyMaterial(null, texBase, smoothness);
            return Materials.TryGetValue(texBase, out var m) ? m : null;
        }

        private static bool PalmSkin(string t) => t.StartsWith("Env/gr_govde0") || t.StartsWith("Env/gr_govde2") || t.StartsWith("Env/gr_tac0") || t.StartsWith("Env/gr_tac2");

        private static void ApplyMaterial(GameObject go, string texBase, float smoothness)
        {
            if (texBase.StartsWith("Env/t_palm_") || PalmSkin(texBase)) texBase = "Env/palm/palm";      // palmiyeler tek dokuyu paylaşır (art/gercekci/oyun/palmiye.py)
            else if (texBase.StartsWith("Env/gr_")) texBase = "Env/gr_agac/gr_agac";      // Ceviz Yakala'nın muzu ve meyveleri (art/gercekci/oyun/koru.py)
            if (!Materials.TryGetValue(texBase, out var mat))
            {
                if (_base == null) _base = Resources.Load<Material>("Materials/VinylPlaceholder");
                mat = new Material(_base) { name = texBase };
                var baseTex = Resources.Load<Texture2D>(texBase + "_basecolor");
                var normal = Resources.Load<Texture2D>(texBase + "_normal");
                mat.SetColor("_BaseColor", Color.white);
                if (baseTex != null) mat.SetTexture("_BaseMap", baseTex);
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0f);
                Materials[texBase] = mat;
                // görsel stil çalışması: petler/eşyalar "vinyl" (daha parlak), çevre mat; dış çizgi petlerde biraz kalın
                var pet = texBase.StartsWith("Pets/");
                var info = new LookInfo { LitSmooth = smoothness, ToonSmooth = pet ? 0.6f : texBase.StartsWith("Items/") ? 0.45f : 0.12f, Outline = pet ? 1.6f : 1.3f };
                LookInfos[mat] = info;
                SetLook(mat, info, Look.Stylized);
            }
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (var i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
        }

        /// <summary>Sahnede hiçbir modelin kullanmadığı malzemelerin ve uzak modellerin kaydını unutur (<see cref="Core.MemoryCare"/>):
        /// dokuları bırakılabilir, yeniden istenirse yeniden kurulur. Kullanılanlar kayıtlı kalır (paylaşım ve görünüm ayarı sürer).</summary>
        internal static void ForgetUnusedModels()
        {
            var used = new HashSet<Material>(); var mats = new List<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                r.GetSharedMaterials(mats);
                foreach (var m in mats) if (m != null) used.Add(m);
            }
            var drop = new List<string>();
            foreach (var kv in Materials) if (kv.Value == null || !used.Contains(kv.Value)) drop.Add(kv.Key);
            foreach (var k in drop) { if (!ReferenceEquals(Materials[k], null)) LookInfos.Remove(Materials[k]); Materials.Remove(k); }
            LodPrefab.Clear();
        }

        /// <summary>İkinci UV'sinde malzeme bilgisi olan yapılar: bld_kit.yuzey_uv ile yeniden dışa aktarılanlar (yoksa Pofi/Toon _Yapi kapalı kalmalı).</summary>
        private static readonly HashSet<string> Surfaced = new HashSet<string> { "b_home", "b_shop", "b_hut", "b_task_board", "b_garden", "b_pier", "b_lighthouse", "b_surf", "b_temple", "p_fence", "p_lantern", "p_sign", "p_crates", "p_site", "p_coconut", "p_campfire", "p_driftwood" };

        /// <summary>
        /// Yüzen canlının dalgası (Pofi/Toon _Swim; ağırlıklar ikinci UV'de, art/gercekci/model/denizoyun.py): kuyruk dalgasının boyu (model metresi), 0 yana (balık) 1 aşağı-yukarı (balina), yüzgecin çırpması, hız.
        /// </summary>
        private static readonly Dictionary<string, Vector4> Swims = new Dictionary<string, Vector4>
        {
            { "sf_whale", new Vector4(0.34f, 1f, 0.10f, 1.5f) }, { "sf_dolphin", new Vector4(0.17f, 1f, 0.03f, 4.2f) }, { "sf_turtle", new Vector4(0.02f, 1f, 0.26f, 1.9f) }, { "sf_ray", new Vector4(0.05f, 0f, 0.24f, 2.1f) },
            { "sf_fish", new Vector4(0.085f, 0f, 0.02f, 7.5f) }, { "sf_fish_b", new Vector4(0.080f, 0f, 0.02f, 7f) }, { "sf_seahorse", new Vector4(0.03f, 0f, 0.03f, 3f) }, { "rf_kelp", new Vector4(0.13f, 0f, 0f, 1.3f) },
        };

        private struct LookInfo { public float LitSmooth, ToonSmooth, Outline; }
        private static readonly Dictionary<Material, LookInfo> LookInfos = new Dictionary<Material, LookInfo>();

        /// <summary>Önbellekteki tüm Meshy malzemelerini yeni stile (Pofi/Toon) ya da eski görünüme (URP Lit) geçirir.</summary>
        internal static void ApplyLook(bool stylized)
        {
            foreach (var kv in LookInfos) SetLook(kv.Key, kv.Value, stylized);
        }

        /// <summary>Ay toprağıyla örtülen modeller: (dokunun boyu m, 1 = modelin kendi yerinden, 1 = saydamlık boyalı parça). Dokunun boyu 40 m'lik zemin parçasını tam böler.</summary>
        private static readonly Dictionary<string, Vector3> Moons = new Dictionary<string, Vector3>
        {
            ["rs_ground_a"] = new Vector3(8f, 0f, 1f), ["rs_ground_b"] = new Vector3(8f, 0f, 1f), ["rs_crater_bridge"] = new Vector3(8f, 0f, 1f),
            ["rs_ridge"] = new Vector3(90f, 1f, 0f), ["rs_rocks"] = new Vector3(2.6f, 1f, 0f),
        };

        private static void SetLook(Material m, LookInfo info, bool stylized)
        {
            var sh = stylized ? Look.ToonShader : _base != null ? _base.shader : null;
            if (m == null || sh == null) return;
            if (stylized && m.name == "Env/sf_jelly/sf_jelly") { var jel = Shader.Find("Pofi/Jelly"); if (jel != null) { m.shader = jel; m.renderQueue = -1; return; } }      // saydam çan, nabız ve dokunaçlar gölgelendiricide
            if (stylized && Moons.TryGetValue(m.name.Substring(m.name.LastIndexOf('/') + 1), out var ay))
            {
                // Ay toprağı ve taşı: dokusu dünyadan (zemin) ya da modelin kendi yerinden (dağ, taş); boyalı parça payı renk dokusunun saydamlığında
                var mn = Shader.Find("Pofi/Moon"); if (mn != null) { m.shader = mn; m.renderQueue = -1; m.SetFloat("_Boy", ay.x); m.SetFloat("_Yerel", ay.y); m.SetFloat("_Boya", ay.z); return; }
            }
            if (stylized && (m.name.StartsWith("Env/kr_") || m.name.StartsWith("Env/fn_") || m.name.StartsWith("Env/rs_block/") || m.name.StartsWith("Env/rs_crystal") || m.name.StartsWith("Env/rs_comet/"))) { var kr = Shader.Find(m.name.StartsWith("Env/kr_cavern/") ? "Pofi/Cave" : "Pofi/Crystal"); if (kr != null) { m.shader = kr; m.renderQueue = -1; return; } }      // mağara ve fener takımı: kristalin içi, ayna, ıslak taş, metal, ışıyan cam
            if (m.shader != sh) m.shader = sh;
            m.SetFloat("_Smoothness", stylized ? info.ToonSmooth : info.LitSmooth);
            if (stylized) m.SetFloat("_OutlineWidth", info.Outline);
            if (stylized && m.name.StartsWith("Env/"))
            {
                // çevre: kenar ışığı az (soluk kaya "saydam" görünüyordu), taslaktan pişmiş normal tam güçte (22 Ekim 2026)
                m.SetFloat("_Rim", 0.3f);
                m.SetFloat("_BumpScale", 1f);
                if (Surfaced.Contains(m.name.Substring(m.name.LastIndexOf('/') + 1))) m.SetFloat("_Yapi", 1f);      // yapının ikinci UV'si hangi yüzün ahşap, kumaş, taş olduğunu söyler (art/code3d/bld/bld_kit.py)
                if (m.name.StartsWith("Env/res_")) m.SetFloat("_Tuy", 1f);      // adalı: renk dokusunun saydamlığı parlaklıktır (göz ıslak, kabuk cilalı, kumaş mat; art/code3d/adali/yuzey.py)
                if (Swims.TryGetValue(m.name.Substring(m.name.LastIndexOf('/') + 1), out var swim)) { m.SetVector("_Swim", swim); m.SetFloat("_Rim", 0f); if (swim.z > 0f || swim.x > 0f) m.SetFloat("_Cull", 0f); }      // yüzgeçler ince: iki yüzü de çizilir
                if (m.name == "Env/palm/palm" || m.name == "Env/gr_agac/gr_agac") { m.SetFloat("_Frond", 1f); m.SetFloat("_Cull", 0f); }      // yaprakçıklar tek kat: iki yüzü de çizilir
            }
            if (stylized && m.name.StartsWith("Items/")) { ItemWeave.Kind(m, m.name); m.SetFloat("_BumpScale", 1f); }      // kumaş, hasır, cila: boyanın üstünde yakından görünen doku
            if (stylized && m.name.StartsWith("Pets/"))
            {
                // gerçekçi arkadaş (25 Aralık 2026): pul pul deri tam güçte, göz ve ağız ıslak parlar
                var face = PetFace.Track(m.name.Substring(m.name.LastIndexOf('/') + 1));
                if (face != null && (m.name.Contains("/pet_13_") || Resources.Load<Texture2D>(m.name + "_kurk") != null)) { m.SetFloat("_Tuy", 1f); m.SetFloat("_BumpScale", 1f); m.SetFloat("_Rim", 0.3f); }      // tüylü arkadaş ve ıslak derili Okti: göz, burun ve deri parlaklığı renk dokusunun saydamlığında (art/arkadas/kurk.py)
                if (face != null && face.Real) { m.SetFloat("_Skin", 1f); m.SetFloat("_BumpScale", 1f); m.SetFloat("_Rim", 0.3f); }
            }
            // dış çizgi kapalı (kullanıcı kararı 15 Ekim 2026: yeni tasarımda nesne/karakter çevresinde çizgi olmayacak)
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            if (m.GetTexture("_BumpMap") != null) m.EnableKeyword("_NORMALMAP");
        }

        /// <summary>Modeli hedef yüksekliğe ölçekler, yatayda ortalar, tabanı y = 0'a koyar.</summary>
        private static void Fit(Transform root, Transform model, float height)
        {
            var b = Bounds(model);
            if (b.size.y <= 0.0001f) return;
            // height kökün yerel biriminde: üst nesne o an ölçekliyse (ör. büyüme animasyonu) dünya ölçüsüne çevir
            var s = height * Mathf.Abs(root.lossyScale.y) / b.size.y;
            model.localScale *= s;
            b = Bounds(model);
            var offset = root.position - new Vector3(b.center.x, b.min.y, b.center.z);
            model.position += offset;
        }

        private static Bounds Bounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (var i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        /// <summary>Kıyafet soketleri: iskelet kemiklerine bağlı boş nesneler (ad sözleşmesi PetModels ile aynı).</summary>
        private static void AddSockets(Transform root, Transform model)
        {
            // kemik adı: Meshy eski iskeleti ("Spine01", "LeftHand") ya da Mixamo adları ("mixamorig:Spine1", "mixamorig:LeftHand")
            Transform Bone(params string[] names)
            {
                var all = model.GetComponentsInChildren<Transform>(true);
                foreach (var n in names)
                    foreach (var t in all)
                        if (t.name == n || t.name.EndsWith(":" + n)) return t;
                return null;
            }
            void Socket(string name, Transform bone, Vector3 fallback)
            {
                var s = new GameObject(name).transform;
                s.SetParent(bone != null ? bone : root, false);
                if (bone == null) s.localPosition = fallback;
            }
            var b = Bounds(model);
            var headEnd = Bone("head_end", "HeadTop_End");
            var head = headEnd == null ? Bone("Head") : null;
            if (head != null)
            {
                // uç kemiği yok (Mixamo iskeleti): şapka soketi baş kemiğine bağlı, modelin tepesinde
                var s = new GameObject("socket_head").transform;
                s.SetParent(head, false);
                s.position = new Vector3(head.position.x, b.max.y, head.position.z);
            }
            else Socket("socket_head", headEnd, new Vector3(0f, b.max.y, 0f));
            Socket("socket_eyes", Bone("headfront"), new Vector3(0f, b.max.y * 0.7f, -0.3f));
            Socket("socket_body", Bone("Spine01", "Spine1"), new Vector3(0f, b.max.y * 0.3f, -0.2f));
            Socket("socket_back", Bone("Spine"), new Vector3(0f, b.max.y * 0.35f, 0.2f));
            Socket("socket_hand_L", Bone("LeftHand"), new Vector3(-0.3f, 0.4f, 0f));
            Socket("socket_hand_R", Bone("RightHand"), new Vector3(0.3f, 0.4f, 0f));
        }

        private static readonly string[] LoopClips = { "idle", "walk", "run", "sleep", "swim" };

        /// <summary>Animasyon oynat (varsa); yoksa false.</summary>
        /// <summary>Oynayan döngüsel klibin döngü içindeki konumu (0..1); oynamıyorsa -1 (adım sesleri için).</summary>
        public static float Phase(Transform pet, string clip)
        {
            if (pet == null) return -1f;
            var anim = pet.GetComponentInChildren<Animation>();
            if (anim == null || anim.GetClip(clip) == null || !anim.IsPlaying(clip)) return -1f;
            return Mathf.Repeat(anim[clip].normalizedTime, 1f);
        }

        /// <summary>Petin modelinde bu klip var mı (evre dosyasına göre: ek hareketler yalnız bazı evrelerde).</summary>
        public static bool HasClip(Transform pet, string clip)
        {
            var anim = pet == null ? null : pet.GetComponentInChildren<Animation>();
            return anim != null && anim.GetClip(clip) != null;
        }

        /// <summary>Klibin süresi (sn); yoksa 0.</summary>
        public static float ClipLength(Transform pet, string clip)
        {
            var anim = pet == null ? null : pet.GetComponentInChildren<Animation>();
            var c = anim == null ? null : anim.GetClip(clip);
            return c == null ? 0f : c.length;
        }

        /// <summary>Bekleme klibine verilen sürede geç (devrildikten sonra yavaşça kalkış).</summary>
        public static void BlendToIdle(Transform pet, float seconds)
        {
            var anim = pet == null ? null : pet.GetComponentInChildren<Animation>();
            if (anim != null && anim.GetClip("idle") != null) anim.CrossFade("idle", seconds);
        }

        public static bool Play(Transform pet, string clip, bool returnToIdle = true)
        {
            if (pet == null) return false;
            var anim = pet.GetComponentInChildren<Animation>();
            if (anim == null || anim.GetClip(clip) == null) return false;
            anim.CrossFade(clip, 0.15f);
            if (returnToIdle && anim.GetClip("idle") != null && clip != "idle") anim.CrossFadeQueued("idle", 0.2f);
            return true;
        }
    }
}
