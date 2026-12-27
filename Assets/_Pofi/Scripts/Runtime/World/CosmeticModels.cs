using Pofi.Logic.Pet;
using System.Collections.Generic;
using Pofi.Logic.Cosmetics;
using Pofi.Logic.Data;
using Pofi.Logic.Progression;
using UnityEngine;

namespace Pofi.World
{
    /// <summary>
    /// Giyilebilir eşyaların yer tutucu modelleri. Petin soketlerine (socket_head, socket_eyes, socket_body,
    /// socket_back, socket_hand_L/R) takılır; uyum varyantı (ör. "raised", "mane_fit", "on_shell") konumu ayarlar.
    /// Gerçek eşya modelleri gelince aynı soket/varyant sözleşmesiyle değiştirilecek.
    /// </summary>
    public static class CosmeticModels
    {
        public const string RootName = "cosmetics";
        private static string _petId;
        private static GrowthStage _stage = GrowthStage.Genc;

        private static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            ["glasses_round"] = "#3B2A20", ["glasses_sun"] = "#1B1B24", ["glasses_star"] = "#FFC400",
            ["shirt_stripes"] = "#3D7BFF", ["shirt_hawaii"] = "#FF5A7A", ["apron_sailor"] = "#F4F8FF", ["hoodie_soft"] = "#9B7BFF",
            ["vest_explorer"] = "#8A6A3A", ["raincoat"] = "#FFD23F",
            ["hat_cap"] = "#E8453C", ["hat_straw"] = "#F2D27A", ["hat_beanie"] = "#2FB59A", ["hat_crown"] = "#FFC400", ["headphones"] = "#30304A",
            ["scarf_knit"] = "#E8453C", ["backpack_small"] = "#2F80ED", ["cape_hero"] = "#D6336C", ["badge_patch"] = "#FFC400",
            ["sash_belt"] = "#7A3B00", ["glove_mitten"] = "#FF8A2A", ["hand_flag"] = "#2FB59A",
            ["set_captain"] = "#1F3A93", ["set_captain_hat"] = "#F4F8FF", ["set_star_cape"] = "#5B5BD6",
        };

        public static Color ColorOf(string itemId) =>
            Colors.TryGetValue(itemId, out var h) && ColorUtility.TryParseHtmlString(h, out var c) ? c : new Color(0.9f, 0.5f, 0.2f);

        /// <summary>Petteki tüm eşyaları kaldırıp verilenleri takar. Uymayan eşya atlanır.</summary>
        public static void Apply(Transform pet, PetSpeciesDef def, IEnumerable<ItemDef> items, GrowthStage stage = GrowthStage.Genc)
        {
            PetModels.Retire(pet, RootName);
            var gone = new HashSet<RealCosmetic>(pet.GetComponentsInChildren<RealCosmetic>(true));   // Destroy kare sonunda olur: eskiler ölçüye girmesin
            foreach (var tag in gone) Object.Destroy(tag.gameObject);   // kemiklere takılı gerçek eşyalar
            BodyTuck.Restore(pet);
            var root = new GameObject(RootName).transform;
            root.SetParent(pet, false);
            if (items == null) items = System.Array.Empty<ItemDef>();   // eşyasız da temel giysi giyilir
            _petId = def?.Id; _stage = stage;
            var key = WearFit.BodyKey(_petId, stage == GrowthStage.Yavru); _body = Fit.Has(key) ? key : null;
            // yerleşim dinlenme duruşunda (kurallar bu duruşta ölçüldü); bitince o anki animasyon duruşu geri gelir
            var rest = pet.GetComponentInChildren<RestPose>();
            var hold = rest != null ? rest.Hold() : default; List<Vector3> hard = null; var hardKey = ""; List<Vector3> hat = null; var hatKey = ""; var list = new List<ItemDef>();
            try
            {
                Capture(pet, root);
                list.Clear();
                foreach (var item in items) if (item != null) list.Add(item);
                BuildBase(pet, root, list);
                foreach (var item in list)
                {
                    if (item == null) continue;
                    var fit = CosmeticFit.Evaluate(def, item);
                    if (!fit.Allowed) continue;
                    Build(pet, root, item, fit.Variant ?? "normal");
                }
                var fur = _body != null ? BodyOf(pet) : null;
                if (FurLayers.Has(fur)) { hard = new List<Vector3>(); foreach (var tag in pet.GetComponentsInChildren<RealCosmetic>()) if (!gone.Contains(tag)) foreach (var mf in tag.GetComponentsInChildren<MeshFilter>()) { var c0 = hard.Count; BodyTuck.Sample(fur, mf, hard); if (hard.Count > c0) hardKey += "/" + tag.name; } }
                if (fur != null) foreach (var tag in pet.GetComponentsInChildren<RealCosmetic>()) if (!gone.Contains(tag) && list.Exists(i => i != null && i.Slot == "head" && i.Id == tag.name && !OpenHats.Contains(i.Id))) foreach (var mf in tag.GetComponentsInChildren<MeshFilter>()) { hat = hat ?? new List<Vector3>(); BodyTuck.Sample(fur, mf, hat); hatKey = tag.name; }
            }
            finally { hold.Dispose(); }
            if (_body != null) { var wear = new List<SkinnedMeshRenderer>(); foreach (var tag in pet.GetComponentsInChildren<RealCosmetic>()) if (!gone.Contains(tag) && !SkinTrims.Contains(tag.name)) foreach (var sw in tag.GetComponentsInChildren<SkinnedMeshRenderer>()) if (!wear.Contains(sw)) wear.Add(sw); BodyTuck.Fit(BodyOf(pet), wear, hard, hardKey, list.Exists(i => i != null && HandCovers.Contains(i.Id)), hat, hatKey, Fit.EyeLine(_body)); }
            foreach (var c in root.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            foreach (var tag in pet.GetComponentsInChildren<RealCosmetic>()) if (!gone.Contains(tag)) foreach (var x in tag.GetComponentsInChildren<Renderer>()) ItemWeave.Fit(x);
        }

        // ---- temel giysi (kullanıcı, 23 Ekim 2026: "karakter kıyafetsiz kalmasın"): Okti hep sarı tişört + mercan şortla görünür.
        // Öteki dört arkadaş (Çıt, Seki, Tını, Kömür) tüyü ve derisiyle, giysisiz onaylandı (23 Aralık 2026): onlarda temel giysi yok.
        // Başka bir üst (giysi kategorisinde gövde eşyası) tişörtün yerine geçer, çıkarınca tişört geri gelir; altı da kaplayan
        // kostümler şortun yerine geçer. Envanterde değil, dolapta çıkarılamaz; her evrede o evrenin bedenine göre oturur.
        /// <summary>Altı da kaplayan eşyalar (çim etek, hamburger, tavuk kostümü): şort giyilmez.</summary>
        private static readonly HashSet<string> CoversBottom = new HashSet<string> { "outfit_hula", "outfit_burger", "outfit_chicken", "outfit_astro", "outfit_pilot", "outfit_star", "set_team", "set_garden", "set_pajama", "set_diver", "set_captain", "outfit_kite", "outfit_knit", "outfit_maestro", "outfit_bee" };
        /// <summary>
        /// Uzay takımları (kullanıcı onayı, 26 Ekim 2026; art/code3d/space_wear): her evre için vücuttan kesilmiş, vücudun kemik
        /// ağırlıklarıyla esneyen tam takım (Items/&lt;id&gt;/skin_&lt;evre&gt;.fbx); koşarken, zıplarken vücutla birlikte bükülür.
        /// </summary>
        private static readonly HashSet<string> SuitSkins = new HashSet<string> { "outfit_astro", "outfit_pilot", "outfit_star", "set_team", "set_garden", "set_pajama", "set_diver",
            // 23 Aralık 2026: eski katı üstler vücuttan yeniden kesildi (sırtları açık kalıyordu) + yeni kıyafetler (art/code3d/okti_desen.py)
            "shirt_stripes", "shirt_hawaii", "hoodie_soft", "raincoat", "vest_explorer", "apron_sailor", "set_captain", "outfit_kite", "outfit_knit", "outfit_maestro", "outfit_bee",
            // vücudun üstünde örülen aksesuarlar (art/code3d/okti_takilar.py): bant, pelerin, bere yüzeyi izler
            // 24 Aralık 2026: gözlük, maske ve çim etek her bedenin yüzüne ve beline göre (art/code3d/yuze_sar.py)
            "glasses_round", "glasses_sun", "glasses_star", "glasses_heart", "glasses_nose", "glasses_snorkel", "mask_hero", "outfit_hula",
            "hat_flowers", "hat_leaf", "hat_star_antenna", "glasses_swim", "cape_leaf", "bag_shell", "bracelet_rope", "cape_hero", "set_star_cape", "scarf_knit", "sash_belt", "hat_beanie", "headphones" };

        /// <summary>Deriyi örtmeyen, yalnız süsleyen aksesuarlar: altlarındaki deri içeri çekilmez (gözlük camının içi çukurlaşmasın).</summary>
        /// <summary>İçi görünen ya da başa gömülü duran başlık: altındaki baş çekilmez.</summary>
        private static readonly HashSet<string> OpenHats = new HashSet<string> { "hat_fishbowl", "hat_astro_helmet", "hat_pilot_goggles", "hat_star_antenna" };
        /// <summary>Eli tamamen örten: içindeki el küçülür, parmaklar dışarı çıkmaz.</summary>
        private static readonly HashSet<string> HandCovers = new HashSet<string> { "glove_mitten" };
        private static readonly HashSet<string> SkinTrims = new HashSet<string> { "glasses_round", "glasses_sun", "glasses_star", "glasses_heart", "glasses_nose", "glasses_snorkel", "mask_hero", "outfit_hula", "hat_flowers", "hat_leaf", "hat_star_antenna", "glasses_swim", "cape_leaf", "bag_shell", "bracelet_rope", "cape_hero", "set_star_cape", "scarf_knit", "sash_belt", "hat_beanie", "headphones", "back_star_cape" };

        private static void BuildBase(Transform pet, Transform root, List<ItemDef> items)
        {
            if (_petId != "pet_13") return;
            var top = true; var bottom = true;
            foreach (var i in items)
            {
                if (i.Slot == Slot.Body && i.Category == ItemCategory.Clothes) top = false;
                if (CoversBottom.Contains(i.Id)) bottom = false;
            }
            if (top) BuildSkinWear(pet, "base_top");
            if (bottom) BuildSkinWear(pet, "base_bottom");
        }

        // ---- vücuttan kesilmiş temel giysi (kullanıcı, 24 Ekim 2026: "ilk kıyafetler karakterin vücuduna optimal oturmuyor").
        // art/meshy/scripts/base_wear.py her evre için Pets/<evre>/<evre>_wear.fbx yazar: tişört ve şort vücut ağının o bölgesinden
        // kesilip biraz dışarı itilmiş, kalınlık verilmiş kabuklardır; ağırlıkları vücuttan gelir. Burada vücudun kemiklerine
        // bağlanır (kemik sırası vücudunkine çevrilir, bağlanma duruşu vücudunki) → yürürken, dans ederken kumaş vücutla esner.
        private static readonly Dictionary<string, Mesh> WearMeshes = new Dictionary<string, Mesh>();

        /// <summary>Giydirilmiş ağ kayıtlarını unutur (<see cref="Core.MemoryCare"/>); petin üstündeki kalır.</summary>
        internal static void ForgetWear() => WearMeshes.Clear();

        /// <summary>Uzay takımını vücuda deri olarak giydirir (evrenin skin_ dosyası yoksa false: eski yol denenir).</summary>
        private static bool BuildSuit(Transform pet, string id)
        {
            SkinnedMeshRenderer body = null;
            foreach (var r in pet.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.GetComponentInParent<RealCosmetic>() == null && r.sharedMesh != null && (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = r;
            if (body == null || body.bones == null || body.bones.Length == 0) return false;
            var path = "Items/" + id + "/skin_" + _body;
            var key = path + "/" + body.sharedMesh.GetInstanceID();
            if (!WearMeshes.TryGetValue(key, out var mesh))
            {
                mesh = RemapSkin(Resources.Load<GameObject>(path), null, body, id + "_" + _body);
                WearMeshes[key] = mesh;
            }
            if (mesh == null) return false;
            var go = new GameObject(id);
            go.AddComponent<RealCosmetic>();
            var t = go.transform;
            t.SetParent(body.transform.parent, false);
            t.localPosition = body.transform.localPosition; t.localRotation = body.transform.localRotation; t.localScale = body.transform.localScale;
            go.layer = body.gameObject.layer;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = body.bones;
            smr.rootBone = body.rootBone;
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = body.shadowCastingMode;
            smr.sharedMaterial = RealAssets.SharedMaterial(SkinTexture(id, path), 0.3f);
            return true;
        }

        /// <summary>Evreye özel doku yoksa eşyanın kendi dokusu (art/code3d/okti_sets.py sadele: aynı resim pakete bir kez girer).</summary>
        private static string SkinTexture(string id, string path) => Resources.Load<Texture2D>(path + "_basecolor") != null ? path : "Items/" + id + "/" + id;

        private static bool BuildSkinWear(Transform pet, string part)
        {
            var model = RealAssets.StageModel(_petId, _stage);
            SkinnedMeshRenderer body = null;
            foreach (var r in pet.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.GetComponentInParent<RealCosmetic>() == null && r.sharedMesh != null && (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = r;
            if (body == null || body.bones == null || body.bones.Length == 0) return false;
            var key = model + "/" + part;
            if (!WearMeshes.TryGetValue(key, out var mesh))
            {
                mesh = WearMesh(model, part, body);
                WearMeshes[key] = mesh;
            }
            if (mesh == null) return false;
            var go = new GameObject(part);
            go.AddComponent<RealCosmetic>();
            var t = go.transform;
            t.SetParent(body.transform.parent, false);
            t.localPosition = body.transform.localPosition; t.localRotation = body.transform.localRotation; t.localScale = body.transform.localScale;
            go.layer = body.gameObject.layer;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = body.bones;
            smr.rootBone = body.rootBone;
            smr.updateWhenOffscreen = true;
            smr.shadowCastingMode = body.shadowCastingMode;
            smr.sharedMaterial = RealAssets.SharedMaterial("Items/" + part + "/shell", 0.15f);
            return true;
        }

        private static SkinnedMeshRenderer BodyOf(Transform pet)
        {
            SkinnedMeshRenderer body = null;
            foreach (var r in pet.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (r.GetComponentInParent<RealCosmetic>() == null && r.sharedMesh != null && (body == null || r.sharedMesh.vertexCount > body.sharedMesh.vertexCount)) body = r;
            return body != null && body.bones != null && body.bones.Length > 0 && body.sharedMesh.isReadable && body.sharedMesh.bindposes.Length == body.bones.Length ? body : null;
        }

        /// <summary>Giysi ağının kemik dizinleri vücudun kemik sırasına çevrilmiş kopyası; olmazsa null.</summary>
        private static Mesh WearMesh(string model, string part, SkinnedMeshRenderer body) =>
            RemapSkin(Resources.Load<GameObject>("Pets/" + model + "/" + model + "_wear"), part, body, model + "_" + part);

        /// <summary>Dosyadaki deri ağını vücudun kemik sırasına çevirir (<paramref name="part"/> null: ilk deri ağı).</summary>
        private static Mesh RemapSkin(GameObject prefab, string part, SkinnedMeshRenderer body, string name)
        {
            if (prefab == null) return null;
            SkinnedMeshRenderer src = null;
            foreach (var r in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (part == null ? src == null : r.name == part) src = r;
            if (src == null || src.sharedMesh == null || !src.sharedMesh.isReadable || body.sharedMesh.bindposes.Length != body.bones.Length) return null;
            var index = new Dictionary<string, int>();
            for (var i = 0; i < body.bones.Length; i++) if (body.bones[i] != null) index[body.bones[i].name] = i;
            var map = new int[src.bones.Length];
            for (var i = 0; i < map.Length; i++)
                if (src.bones[i] == null || !index.TryGetValue(src.bones[i].name, out map[i])) return null;
            var mesh = Object.Instantiate(src.sharedMesh);
            mesh.name = name;
            var w = mesh.boneWeights;
            for (var i = 0; i < w.Length; i++)
            {
                var b = w[i];
                b.boneIndex0 = map[b.boneIndex0]; b.boneIndex1 = map[b.boneIndex1]; b.boneIndex2 = map[b.boneIndex2]; b.boneIndex3 = map[b.boneIndex3];
                w[i] = b;
            }
            mesh.boneWeights = w;
            mesh.bindposes = body.sharedMesh.bindposes;
            return mesh;
        }

        /// <summary>Gerçek eşya yerleşim kuralı: kemik, boy (pet boyuna oran), yukarı/ileri/yan kayma, alttan mı oturur.</summary>
        private struct Rule
        {
            public string Bone; public float Size, Up, Fwd, Side; public bool Bottom;
            public Rule(string bone, float size, float up = 0f, float fwd = 0f, float side = 0f, bool bottom = false)
            { Bone = bone; Size = size; Up = up; Fwd = fwd; Side = side; Bottom = bottom; }
        }

        // art/meshy önizlemesiyle (Blender, 3 farklı pet) ayarlandı; Meshy iskelet kemik adları
        private static readonly Dictionary<string, Rule> Rules = new Dictionary<string, Rule>
        {
            ["head"] = new Rule("head_end", 0.55f, up: -0.07f, bottom: true),
            ["eyes"] = new Rule("headfront", 0.32f, fwd: -0.03f),   // yükseklik: EyeLine (pet başına)
            ["body"] = new Rule("Spine02", 0.44f, up: 0.02f),
            ["back"] = new Rule("Spine01", 0.30f, up: -0.08f, fwd: -0.12f),
            ["hand"] = new Rule("RightHand", 0.16f, side: 0.04f),
        };

        /// <summary>Beş arkadaşın altı bedeninde katı takıların yeri (Blender'da ölçüldü: art/code3d/esya_oturt.py).</summary>
        private static WearFit _fit;
        private static WearFit Fit => _fit ?? (_fit = WearFit.Parse(Resources.Load<TextAsset>("Data/esya_oturma")?.text));
        /// <summary>Giydirilen karakterin bedeni (yavru, genc, pet_14 … pet_17); oyundan kalkan eski petlerde null.</summary>
        private static string _body;
        /// <summary>Dosyada ters dönük eşyalar: sırt çantasının cebi önde, askıları arkada modellenmiş → petin sırtında askılar gövdeye dönsün.</summary>
        private static readonly HashSet<string> Reversed = new HashSet<string> { "backpack_small", "badge_patch", "hand_flag" };      // rozetin yüzü arkadan bakana, bayrak dışa
        /// <summary>Dönen parçası olan eşyalar (Items/&lt;id&gt;/&lt;id&gt;_spin): derece/sn.</summary>
        private static readonly Dictionary<string, float> SpinSpeed = new Dictionary<string, float> { ["hat_propeller"] = 620f, ["hat_fishbowl"] = 40f };

        /// <summary>Gözlerin yüksekliği: Head kemiğinden head_end'e oranla (Blender'da 12 pet ölçüldü).</summary>
        private static readonly Dictionary<string, float> EyeLine = new Dictionary<string, float>
        {
            ["pet_01"] = 0.38f, ["pet_02"] = 0.6f, ["pet_03"] = 0.55f, ["pet_04"] = 0.5f, ["pet_05"] = 0.45f, ["pet_06"] = 0.5f,
            ["pet_07"] = 0.5f, ["pet_08"] = 0.3f, ["pet_09"] = 0.55f, ["pet_10"] = 0.47f, ["pet_11"] = 0.45f, ["pet_12"] = 0.5f,
        };

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name || t.name.EndsWith(":" + name)) return t;   // Mixamo iskeleti: "mixamorig:Head"

            for (var i = 0; i < t.childCount; i++)
            {
                var r = FindDeep(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>Gerçek pet + gerçek eşya: kemiğe takılır (animasyonla birlikte hareket eder). Olmazsa false.</summary>
        private static bool BuildReal(Transform pet, Transform root, ItemDef item, string variant, string petId)
        {
            if (_body != null) return BuildFitted(pet, root, item, variant);
            if (item.Slot == null || !Rules.TryGetValue(item.Slot, out var rule)) return false;
            var bone = FindDeep(pet, rule.Bone);
            if (bone == null || !RealAssets.HasItem(item.Id)) return false;

            // petin dünyadaki boyu ve yönü (eşyalar hariç): önce gerçek ağdan (Capture), olmazsa çizici sınırlarından
            Bounds pb = _geoBounds; var any = _geoOk;
            if (!any)
                foreach (var r in pet.GetComponentsInChildren<Renderer>())
                {
                    if (r.transform.IsChildOf(root) || r.GetComponentInParent<RealCosmetic>() != null) continue;   // eşyalar ölçüye girmesin
                    if (!any) { pb = r.bounds; any = true; } else pb.Encapsulate(r.bounds);
                }
            if (!any) return false;
            var h = pb.size.y;
            var front = pet.TransformDirection(Vector3.back);   // gerçek pet kameraya (−z) dönük kurulu
            front.y = 0f; front = front.sqrMagnitude > 0.001f ? front.normalized : Vector3.back;
            var right = Vector3.Cross(Vector3.up, front);
            if (item.Pair) return BuildPair(pet, root, item, rule, h, front);

            var t = RealAssets.Item(item.Id, root);
            var face = Quaternion.LookRotation(Reversed.Contains(item.Id) ? -front : front, Vector3.up);   // eşyanın önü (+z) petin önüne
            // ölçüler eşyanın kendi ekseninde: pet yana dönükken (dolap, ada) dünya kutusu şişiyor, gözlük yüze gömülüyor,
            // şapka küçülüyordu (23 Ekim 2026); Blender oturma denemesi dönüksüz ölçer
            t.rotation = Quaternion.identity;
            var ib = RealAssets.WorldBounds(t);
            var w = Mathf.Max(ib.size.x, ib.size.z);
            if (w < 0.0001f) return false;
            t.localScale *= rule.Size * h / w;
            ib = RealAssets.WorldBounds(t);
            var off = ib.center - t.position;
            var up = rule.Up + (variant == "raised" ? 0.05f : 0f);
            var target = bone.position + Vector3.up * (up * h) + front * (rule.Fwd * h) + right * (rule.Side * h);
            var headBone = FindDeep(pet, "Head");
            var headEnd = FindDeep(pet, "head_end");
            if (item.Slot == "eyes" && headBone != null && headEnd != null)
            {
                var hh = Vector3.Distance(headEnd.position, headBone.position);
                target.y = headBone.position.y + (EyeLine.TryGetValue(petId ?? "", out var k) ? k : 0.48f) * hh;
            }
            t.rotation = face;
            var c = face * off;                                       // dönüş yalnız dikey eksende: düşey kayma aynı
            var y = rule.Bottom ? target.y - (off.y - ib.extents.y) : target.y - off.y;
            t.position = new Vector3(target.x - c.x, y, target.z - c.z);
            // head_end bir uç kemik: animasyonlarda ölçeği bozulabiliyor → kafa eşyaları asıl Head kemiğine takılır
            t.SetParent(rule.Bone == "head_end" && headBone != null ? headBone : bone, true);
            t.gameObject.AddComponent<RealCosmetic>();
            if (SpinSpeed.TryGetValue(item.Id, out var spin)) RealAssets.ArmSpin(t, spin);
            Note(item.Id, t, pb);
            return true;
        }

        /// <summary>Beş arkadaşa katı takı: yer ve boy ölçü dosyasından, kemiğe sert bağlı. Ölçüsü yoksa false.</summary>
        private static bool BuildFitted(Transform pet, Transform root, ItemDef item, string variant)
        {
            if (!_geoOk || !Fit.TryGet(_body, item.Id, out var spot) || !RealAssets.HasItem(item.Id)) return false;
            var bone = FindDeep(pet, spot.Bone);
            if (bone == null) return false;
            var h = _geoBounds.size.y;
            var front = pet.TransformDirection(Vector3.back);   // karakter kameraya (−z) dönük kurulu
            front.y = 0f; front = front.sqrMagnitude > 0.001f ? front.normalized : Vector3.back;
            var right = Vector3.Cross(Vector3.up, front);
            if (item.Pair) return BuildPair(pet, root, item, new Rule(spot.Bone, spot.Size, fwd: spot.Reach), h, front);
            var t = RealAssets.Item(item.Id, root);
            t.rotation = Quaternion.identity;                   // boy eşyanın kendi ekseninde (karakter dönükken kutu şişmesin)
            var ib = RealAssets.WorldBounds(t);
            var w = Mathf.Max(ib.size.x, ib.size.z);
            if (w < 0.0001f) { Object.Destroy(t.gameObject); return false; }
            t.localScale *= spot.Size * h / w;
            var off = RealAssets.WorldBounds(t).center - t.position;
            var face = Quaternion.LookRotation(Reversed.Contains(item.Id) ? -front : front, Vector3.up);
            t.rotation = face;
            t.position = bone.position + (front * spot.Front - right * spot.Left + Vector3.up * (spot.Up + (variant == "raised" ? 0.05f : 0f))) * h - face * off;
            t.SetParent(bone, true);
            t.gameObject.AddComponent<RealCosmetic>();
            if (SpinSpeed.TryGetValue(item.Id, out var spin)) RealAssets.ArmSpin(t, spin);
            Note(item.Id, t, _geoBounds);
            return true;
        }

        // ---- karakterin gerçek boyu kemiklerden: çizici sınırı deri ağında %14'e kadar büyük çıkıyordu (23 Ekim 2026)
        private static Bounds _geoBounds; private static bool _geoOk;
        private static readonly System.Text.StringBuilder Report = new System.Text.StringBuilder();

        private static void Capture(Transform pet, Transform root)
        {
            _geoOk = false; Report.Length = 0;
            Bounds rb = default; var rany = false;
            foreach (var r in pet.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(root) || r.GetComponentInParent<RealCosmetic>() != null) continue;
                if (!rany) { rb = r.bounds; rany = true; } else rb.Encapsulate(r.bounds);
            }
            var head = FindDeep(pet, "Head"); var hips = FindDeep(pet, "Hips");
            if (_body == null || head == null || hips == null) { Report.Append("kemik=yok "); return; }
            var h = Vector3.Distance(head.position, hips.position) / Fit.Spine(_body);
            if (h <= 1e-4f || (rany && (h < rb.size.y * 0.5f || h > rb.size.y * 1.5f))) { Report.Append($"kemik boyu şüpheli {h:0.###} "); return; }
            _geoBounds = new Bounds(new Vector3(head.position.x, (rany ? rb.min.y : head.position.y - h * 0.6f) + h / 2f, head.position.z), Vector3.one * h);
            _geoOk = true;
            Report.Append($"beden={_body} kemik boyu={h:0.###} çizici={(rany ? rb.size.y : 0f):0.###} ");
        }

        private static void Note(string id, Transform t, Bounds pb)
        {
            var b = RealAssets.WorldBounds(t);
            var h = Mathf.Max(1e-5f, pb.size.y);
            Report.Append($"| {id} alt={(b.min.y - pb.min.y) / h:0.##} üst={(b.max.y - pb.min.y) / h:0.##} gen={b.size.x / h:0.##} ");
        }

        /// <summary>Son giydirmenin ölçüleri (ayıklama komutu "cos").</summary>
        public static string Describe() => Report.ToString();

        /// <summary>
        /// Çift eşya (pair: kol çorabı, ponpon): tek model iki ele birden. Modelin altı önkol → el yönüne (kol ucuna), önü petin önüne;
        /// boy döndürmeden önceki genişlikten, Fwd = kol boyunca uca doğru kayma (art/meshy/scripts/fit_test_okti.py place_pair ile aynı).
        /// </summary>
        private static bool BuildPair(Transform pet, Transform root, ItemDef item, Rule rule, float h, Vector3 front)
        {
            var any = false;
            var face = Quaternion.LookRotation(front, Vector3.up);
            foreach (var side in new[] { "Right", "Left" })
            {
                var hand = FindDeep(pet, side + "Hand");
                var fore = FindDeep(pet, side + "ForeArm");
                if (hand == null || fore == null) continue;
                var d = hand.position - fore.position;
                if (d.sqrMagnitude < 1e-8f) continue;
                d.Normalize();
                var t = RealAssets.Item(item.Id, root);
                if (t == null) return any;
                t.rotation = Quaternion.identity;                     // boy eşyanın kendi ekseninde (pet dönükken kutu şişmesin)
                var ib = RealAssets.WorldBounds(t);
                var w = Mathf.Max(ib.size.x, ib.size.z);
                if (w < 0.0001f) { Object.Destroy(t.gameObject); continue; }
                t.localScale *= rule.Size * h / w;
                t.rotation = Quaternion.FromToRotation(Vector3.down, d) * face;
                ib = RealAssets.WorldBounds(t);
                t.position += hand.position + d * (rule.Fwd * h) - ib.center;
                t.SetParent(hand, true);
                t.gameObject.AddComponent<RealCosmetic>();
                Note(item.Id + "_" + side, t, new Bounds(hand.position, Vector3.one * h));
                any = true;
            }
            return any;
        }

        private static void Build(Transform pet, Transform root, ItemDef item, string variant)
        {
            if (_body != null && SuitSkins.Contains(item.Id) && BuildSuit(pet, item.Id)) return;
            if (BuildReal(pet, root, item, variant, _petId)) return;
            var col = ColorOf(item.Id);
            var m = PetModels.OwnMaterial(col, 0.55f);
            switch (item.Slot)
            {
                case "head": Head(At(pet, root, "socket_head", item.Id), item.Id, variant, m); break;
                case "eyes": Eyes(At(pet, root, "socket_eyes", item.Id), item.Id, variant, m); break;
                case "body": Body(At(pet, root, null, item.Id), item, m); break;
                case "back": Back(At(pet, root, "socket_back", item.Id), item.Id, variant, m); break;
                case "hand": Hand(pet, root, item.Id, m); break;
            }
        }

        /// <summary>Soketin konumunda (soket yoksa kökte) eşya için boş nesne.</summary>
        private static Transform At(Transform pet, Transform root, string socket, string id)
        {
            var t = new GameObject(id).transform;
            t.SetParent(root, false);
            var s = socket != null ? pet.Find(socket) : null;
            if (s != null) t.localPosition = s.localPosition;
            return t;
        }

        private static void Head(Transform t, string id, string variant, Material m)
        {
            if (variant == "raised") t.localPosition += Vector3.up * 0.1f;
            if (variant == "mane_fit") t.localScale = Vector3.one * 1.15f;
            switch (id)
            {
                case "hat_straw":
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, -0.06f, 0f), new Vector3(0.95f, 0.015f, 0.95f), m);
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.09f, 0.5f), m);
                    break;
                case "hat_beanie":
                    P(PrimitiveType.Sphere, t, new Vector3(0f, -0.04f, 0f), new Vector3(0.62f, 0.38f, 0.62f), m);
                    P(PrimitiveType.Sphere, t, new Vector3(0f, 0.17f, 0f), Vector3.one * 0.14f, PetModels.OwnMaterial(Color.white, 0.2f));
                    break;
                case "hat_crown":
                    for (var i = 0; i < 6; i++)
                    {
                        var a = i / 6f * Mathf.PI * 2f;
                        P(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 0.18f, 0.02f, Mathf.Sin(a) * 0.18f), new Vector3(0.09f, 0.16f, 0.09f), m, new Vector3(0f, -a * Mathf.Rad2Deg, 45f));
                    }
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, -0.05f, 0f), new Vector3(0.42f, 0.03f, 0.42f), m);
                    break;
                case "headphones":
                    t.localPosition += Vector3.down * 0.3f;
                    P(PrimitiveType.Sphere, t, new Vector3(-0.47f, 0f, 0f), new Vector3(0.12f, 0.2f, 0.2f), m);
                    P(PrimitiveType.Sphere, t, new Vector3(0.47f, 0f, 0f), new Vector3(0.12f, 0.2f, 0.2f), m);
                    P(PrimitiveType.Capsule, t, new Vector3(0f, 0.36f, 0f), new Vector3(0.06f, 0.46f, 0.06f), m, new Vector3(0f, 0f, 90f));
                    break;
                case "set_captain_hat":
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, 0.02f, 0f), new Vector3(0.52f, 0.1f, 0.52f), m);
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, -0.08f, -0.12f), new Vector3(0.4f, 0.012f, 0.3f), PetModels.OwnMaterial(new Color(0.1f, 0.1f, 0.2f)));
                    break;
                default: // kasket
                    P(PrimitiveType.Sphere, t, new Vector3(0f, -0.04f, 0f), new Vector3(0.6f, 0.32f, 0.6f), m);
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, -0.1f, -0.3f), new Vector3(0.36f, 0.012f, 0.3f), m);
                    break;
            }
        }

        private static void Eyes(Transform t, string id, string variant, Material m)
        {
            var lens = id == "glasses_sun" ? PetModels.OwnMaterial(new Color(0.1f, 0.1f, 0.15f), 0.95f)
                : id == "glasses_star" ? PetModels.OwnMaterial(new Color(1f, 0.9f, 0.4f), 0.6f) : null;
            t.localPosition += new Vector3(0f, -0.02f, -0.04f);
            foreach (var s in new[] { -1f, 1f })
            {
                if (id == "glasses_star")
                {
                    P(PrimitiveType.Cube, t, new Vector3(0.17f * s, 0f, 0f), new Vector3(0.17f, 0.17f, 0.03f), m, new Vector3(0f, 0f, 45f));
                    P(PrimitiveType.Cube, t, new Vector3(0.17f * s, 0f, -0.005f), new Vector3(0.17f, 0.17f, 0.03f), lens);
                }
                else
                {
                    P(PrimitiveType.Cylinder, t, new Vector3(0.17f * s, 0f, 0f), new Vector3(0.2f, 0.015f, 0.2f), m, new Vector3(90f, 0f, 0f));
                    if (lens != null) P(PrimitiveType.Cylinder, t, new Vector3(0.17f * s, 0f, -0.01f), new Vector3(0.17f, 0.01f, 0.17f), lens, new Vector3(90f, 0f, 0f));
                }
            }
            if (variant != "clip") P(PrimitiveType.Capsule, t, Vector3.zero, new Vector3(0.025f, 0.06f, 0.025f), m, new Vector3(0f, 0f, 90f));
        }

        private static void Body(Transform t, ItemDef item, Material m)
        {
            var id = item.Id;
            if (id == "scarf_knit")
            {
                P(PrimitiveType.Capsule, t, new Vector3(0f, 0.66f, -0.02f), new Vector3(0.22f, 0.36f, 0.22f), m, new Vector3(0f, 0f, 90f));
                P(PrimitiveType.Capsule, t, new Vector3(0.12f, 0.52f, -0.24f), new Vector3(0.1f, 0.14f, 0.05f), m);
                return;
            }
            if (id == "sash_belt")
            {
                P(PrimitiveType.Capsule, t, new Vector3(0f, 0.4f, -0.12f), new Vector3(0.1f, 0.36f, 0.5f), m, new Vector3(0f, 0f, 40f));
                return;
            }
            if (item.Cut == "apron" || id == "apron_sailor")
            {
                P(PrimitiveType.Sphere, t, new Vector3(0f, 0.36f, -0.22f), new Vector3(0.48f, 0.5f, 0.16f), m);
                return;
            }
            P(PrimitiveType.Sphere, t, new Vector3(0f, 0.43f, 0f), new Vector3(0.67f, 0.5f, 0.61f), m);
            if (id == "shirt_stripes")
                for (var i = 0; i < 2; i++)
                    P(PrimitiveType.Sphere, t, new Vector3(0f, 0.36f + i * 0.13f, 0f), new Vector3(0.68f, 0.05f, 0.62f), PetModels.OwnMaterial(Color.white, 0.4f));
            if (id == "hoodie_soft" || id == "raincoat")
                P(PrimitiveType.Sphere, t, new Vector3(0f, 0.75f, 0.24f), new Vector3(0.5f, 0.3f, 0.26f), m);
        }

        private static void Back(Transform t, string id, string variant, Material m)
        {
            if (variant == "on_shell") t.localPosition += new Vector3(0f, 0.38f, -0.1f);
            switch (id)
            {
                case "cape_hero":
                case "set_star_cape":
                    P(PrimitiveType.Cube, t, new Vector3(0f, -0.05f, 0.04f), new Vector3(0.5f, 0.5f, 0.03f), m, new Vector3(-12f, 0f, 0f));
                    break;
                case "badge_patch":
                    P(PrimitiveType.Cylinder, t, new Vector3(0f, 0f, 0.0f), new Vector3(0.16f, 0.01f, 0.16f), m, new Vector3(90f, 0f, 0f));
                    break;
                default:
                    P(PrimitiveType.Cube, t, new Vector3(0f, 0f, 0.08f), new Vector3(0.34f, 0.36f, 0.18f), m);
                    P(PrimitiveType.Cube, t, new Vector3(0f, -0.08f, 0.18f), new Vector3(0.26f, 0.14f, 0.05f), m);
                    break;
            }
        }

        private static void Hand(Transform pet, Transform root, string id, Material m)
        {
            if (id == "glove_mitten")
            {
                foreach (var s in new[] { "socket_hand_L", "socket_hand_R" })
                    P(PrimitiveType.Sphere, At(pet, root, s, id), Vector3.zero, Vector3.one * 0.15f, m);
                return;
            }
            var t = At(pet, root, "socket_hand_R", id);
            P(PrimitiveType.Cylinder, t, new Vector3(0f, 0.2f, 0f), new Vector3(0.03f, 0.25f, 0.03f), PetModels.OwnMaterial(new Color(0.55f, 0.38f, 0.2f)));
            P(PrimitiveType.Cube, t, new Vector3(0.13f, 0.36f, 0f), new Vector3(0.24f, 0.15f, 0.015f), m);
        }

        private static GameObject P(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return go;
        }
    }

    /// <summary>Kemiğe takılmış gerçek eşya işareti (yeniden giydirirken bulunup kaldırılır).</summary>
    public sealed class RealCosmetic : MonoBehaviour { }
}
