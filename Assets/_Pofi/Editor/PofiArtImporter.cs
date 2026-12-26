using System.IO;
using UnityEditor;
using UnityEngine;

namespace Pofi.EditorTools
{
    /// <summary>
    /// Meshy'den gelen sanat varlıklarının içe aktarma ayarları (Resources/Pets, Resources/Env).
    /// - Modeller: malzeme içe aktarılmaz (çalışma anında URP Lit kurulur), ölçek dosyadan.
    /// - Petler: Legacy animasyon; "pet_01@idle.fbx" dosyasındaki klip "idle" adını alır, döngüsel klipler loop.
    /// - Dokular: *_normal → normal haritası; en fazla 1024 px, mobil sıkıştırma.
    /// </summary>
    public sealed class PofiArtImporter : AssetPostprocessor
    {
        // Ayar değişince artırılır: CI'daki önbellekli Library varlıkları yeni ayarlarla yeniden içe aktarır.
        public override uint GetVersion() => 33;   // 33: Ay toprağı ve Dünya resmi   // 32: bulut kartları   // 31: deniz canlıları 1024   // 30: dokusu modeliyle örülen eşya 1024   // 28: tarayıcı önizlemesi iPhone 13 belleğine sığsın, yüz biçimleri yalnız konum   // 27: tüylü arkadaşlar (ikinci ağ bölümü, _kurk)   // 25: kabuk, çimen ve bitki resimleri   // 24: gökyüzü sıkışık   // 22: palmiye 2048   // 21: gerçekçi arkadaşın normali 2048   // 19: beş karakter (yüz biçimleri, 2048 doku)   // 18: kıyafetler   // 17: WebGL ASTC   // 16: normal haritaları en çok 512   // 15: uzay kıyafetleri 1024   // 14: koşu oyunu Env/rs_* dokuları 1024, Ay arazisi/krater 2048   // 13: eşyalar okunabilir (gövde giysisi vücuda deri olarak bağlanır)   // 12: evre petleri okunabilir (eşya yerleşimi gerçek ağı ölçer)   // 11: evre klasörleri (Okti) kırpılmaz   // 9: idle 2–98, 10: Resources/UI (v3 arayüz parçaları)

        private static readonly string[] Loops = { "idle", "walk", "run", "sleep", "swim" };

        // idle: Meshy klibi 18–80. kareler arasında gövdeyi ±45° sağa sola çeviriyor (dolap/evde pet arkasını dönüyordu, 15 Ekim 2026);
        // yalnız baştaki sakin kısım döngülenir, nefes alma Stage/PetLife tarafından verilir.
        /// <summary>Klip başına gerçek hareket aralığı (kare, 24 fps; art/meshy/anim_ranges.json ölçümü, 12 petin hepsinde aynı).</summary>
        private static readonly System.Collections.Generic.Dictionary<string, Vector2> ClipFrames = new System.Collections.Generic.Dictionary<string, Vector2>
        {
            // idle: ölçülen hareket 2–98. kare (4 sn, döngü hatası 0.01). Önceki 2–14 kesimi yarım saniyelik, başa uymayan bir
            // döngüydü: pet seçme ekranında "takılıp sıçrıyor" gibi görünüyordu (kullanıcı geri bildirimi, 19 Ekim 2026).
            { "walk", new Vector2(2f, 27f) }, { "run", new Vector2(2f, 17f) }, { "idle", new Vector2(2f, 98f) },
            { "sleep", new Vector2(2f, 139f) }, { "wave", new Vector2(2f, 130f) },
        };

        private bool IsStagePet
        {
            get
            {
                var dir = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? "");
                return dir.EndsWith("_yavru") || dir.EndsWith("_genc") || dir.EndsWith("_yetiskin") || IsFriend;
            }
        }

        /// <summary>Kodla çizilen beş karakter (art/arkadas): yanında yüz eğrisi (&lt;ad&gt;_yuz.json) olan pet klasörü.</summary>
        private bool IsFriend
        {
            get
            {
                if (!IsPet) return false;
                var dir = Path.GetDirectoryName(assetPath) ?? "";
                return File.Exists(Path.Combine(dir, Path.GetFileName(dir) + "_yuz.json"));
            }
        }

        private bool IsPet => assetPath.Replace('\\', '/').Contains("/Resources/Pets/");
        private bool IsArt => IsPet || assetPath.Replace('\\', '/').Contains("/Resources/Env/") || assetPath.Replace('\\', '/').Contains("/Resources/Items/");

        /// <summary>Tüylü arkadaş: tüyü olan yüzler ağın ikinci bölümüne de yazılır (World/FurLayers onu kat kat çizer). Harita 128 × 128, 1 = tüylü.</summary>
        private void OnPostprocessModel(GameObject g)
        {
            if (!IsFriend || assetPath.Contains("@")) return;
            var map = Path.ChangeExtension(assetPath, null) + "_tuy.bytes"; if (!File.Exists(map)) return;
            var b = File.ReadAllBytes(map); const int N = 128; if (b.Length != N * N) return;
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (m == null || m.subMeshCount != 1) continue; var uv = m.uv; var tri = m.triangles; var o = new System.Collections.Generic.List<int>(tri.Length);
                bool Fur(Vector2 q) => b[Mathf.Clamp((int)(q.y * N), 0, N - 1) * N + Mathf.Clamp((int)(q.x * N), 0, N - 1)] != 0;
                for (var i = 0; i < tri.Length; i += 3) { Vector2 p = uv[tri[i]], q = uv[tri[i + 1]], s = uv[tri[i + 2]]; var c = (p + q + s) / 3f; if (Fur(c) || Fur((p + c) / 2f) || Fur((q + c) / 2f) || Fur((s + c) / 2f)) { o.Add(tri[i]); o.Add(tri[i + 1]); o.Add(tri[i + 2]); } }
                if (o.Count == 0) continue; m.subMeshCount = 2; m.SetTriangles(tri, 0); m.SetTriangles(o, 1); r.sharedMaterials = new Material[2];
            }
        }

        private void OnPreprocessModel()
        {
            if (!IsArt) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.useFileScale = true;
            m.importCameras = false;
            m.importLights = false;
            // evre petleri: CosmeticModels deri ağını pişirip gerçek boyu/yüzü ölçer; eşyalar: gövde giysisi vücuttan kemik ağırlığı alır (SkinToBody)
            // Gezegen Koşusu Ay arazisi/krateri okunabilir: oyunda çarpıştırıcı olur, ayrıntı katmanı (MoonField) taşları zemine oturtur
            var moonGround = assetPath.Replace('\\', '/').Contains("/Resources/Env/rs_ground") || assetPath.Replace('\\', '/').Contains("/Resources/Env/rs_crater");
            m.isReadable = IsStagePet || assetPath.Replace('\\', '/').Contains("/Resources/Items/") || moonGround;
            // çevre modellerinde normal haritası var: yüksek sıkıştırma UV/teğetleri kaydırıp pişmiş dikişleri belli ediyordu
            m.meshCompression = assetPath.Replace('\\', '/').Contains("/Resources/Env/") || IsFriend ? ModelImporterMeshCompression.Low : ModelImporterMeshCompression.High;
            var isAnim = Path.GetFileNameWithoutExtension(assetPath).Contains("@");
            // uzay takımlarının evre derileri (Items/<id>/skin_<evre>.fbx): vücudun kemik ağırlıklarıyla gelir; temel giysi gibi Legacy
            // iskelet (deri ağı ve kemikler korunsun, animasyon yok)
            if (!IsPet && assetPath.Replace('\\', '/').Contains("/Resources/Items/") && Path.GetFileName(assetPath).StartsWith("skin_"))
            {
                m.animationType = ModelImporterAnimationType.Legacy;
                m.importAnimation = false;
                m.preserveHierarchy = true;
                return;
            }
            // adalılar (art/code3d/adali): kemikler ve ağız biçimleri oyunda kodla oynatılır (World/ResidentRig)
            if (Path.GetFileName(assetPath).StartsWith("res_") && assetPath.Replace('\\', '/').Contains("/Resources/Env/"))
            {
                m.animationType = ModelImporterAnimationType.Legacy;
                m.importAnimation = false;
                m.importBlendShapes = true; m.importBlendShapeNormals = ModelImporterNormals.None;
                m.preserveHierarchy = true;
                return;
            }
            if (IsPet)
            {
                m.animationType = ModelImporterAnimationType.Legacy;
                m.importAnimation = isAnim;
                m.importBlendShapes = !isAnim;   // göz kapağı, kaş, ağız (World/PetFace)
                // yalnız konum farkı: normaller hesaplanınca her biçim bütün köşeleri saklıyordu (arkadaş başına 9 MB; altı bedende 50 MB)
                m.importBlendShapeNormals = ModelImporterNormals.None;
                // Model ve animasyon dosyalarında kök düğüm aynı kalsın: aksi halde Unity boş kökü modelde siler ama
                // animasyonlu kökü korur → kemik yolları uyuşmaz, hiçbir animasyon oynamaz (14 Ekim 2026 önizlemesi).
                m.preserveHierarchy = true;
                m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
            }
            else
            {
                m.animationType = ModelImporterAnimationType.None;
                m.importAnimation = false;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!IsPet) return;
            var file = Path.GetFileNameWithoutExtension(assetPath);
            var at = file.IndexOf('@');
            if (at < 0) return;
            var clipName = file.Substring(at + 1);
            var m = (ModelImporter)assetImporter;
            var clips = m.defaultClipAnimations;
            var loop = System.Array.IndexOf(Loops, clipName) >= 0;
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i].name = clipName;
                clips[i].loopTime = loop;
                clips[i].wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
                // Meshy klipleri 10 sn uzunluğunda ama hareket yalnız baştaki kısımda (yürüme 2–27. kare); geri kalanı donuk.
                // Kırpılmazsa döngü 10 sn sürer: pet iki adım atıp kayıyormuş gibi görünüyordu. Ölçüm: art/scripts/anim_ranges.py
                // Meshy web sitesinin "All Animations" klipleri (Okti, evre klasörleri) zaten tam döngü: kırpılmaz
                if (!IsStagePet && ClipFrames.TryGetValue(clipName, out var fr))
                {
                    clips[i].firstFrame = Mathf.Max(clips[i].firstFrame, fr.x);
                    clips[i].lastFrame = Mathf.Min(clips[i].lastFrame, fr.y);
                }
            }
            m.clipAnimations = clips;
        }

        private void OnPreprocessTexture()
        {
            PreprocessTexture();
            WebGLAstc();
        }

        /// <summary>Gökyüzü 6x6 (içe alınırken 8192 × 2048'e büyür), kum ve su 4x4: geçişler ve ince taneler blok blok görünmesin.</summary>
        /// <summary>Kumaş, örgü, halat, taş (art/gercekci/model/malzeme.py): dört kanalı da sayı taşır.</summary>
        private static bool Yuzey(string n) => n == "kumas" || n == "orgu" || n == "halat" || n == "tas" || n == "tel";

        private static TextureImporterFormat NatureFormat(string path)
        {
            var n = Path.GetFileNameWithoutExtension(path); if (n.StartsWith("sky_") || n == "view" || n == "isle" || n == "cumulus" || n == "dunya") return TextureImporterFormat.ASTC_6x6;
            var wood = n.StartsWith("bark") || n.StartsWith("birch") || n.StartsWith("wood") || n.StartsWith("grass") || n.StartsWith("leaf_");      // ağaç takımı: sekiz doku, bellek için bir kademe sıkı
            return Yuzey(n) && n != "tel" ? TextureImporterFormat.ASTC_5x5 : !wood ? TextureImporterFormat.ASTC_4x4 : n.EndsWith("_n") ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
        }

        /// <summary>
        /// WebGL'de ASTC (26 Ekim 2026): varsayılan DXT iPhone tarayıcısında okunamıyor, Unity açılışta sıkıştırmasız RGBA'ya açıyordu
        /// (önizleme belleğe sığmayıp çöktü). Sıkıştırılan her dokuya WebGL için ASTC (renk 6x6, normal 5x5) yazılır; derleme alt hedefinden
        /// bağımsız. Masaüstü tarayıcı ASTC bilmiyorsa Unity yine açar (bulut ekran görüntüsü yavaşlar, sorun değil).
        /// </summary>
        private void WebGLAstc()
        {
            if (!(assetImporter is TextureImporter t) || t.textureCompression == TextureImporterCompression.Uncompressed) return;
            var p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/") && !p.Contains("/_Pofi/Art/")) return;
            var normal = t.textureType == TextureImporterType.NormalMap;
            var (size, format) = WebSize(p, t.maxTextureSize, normal);
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "WebGL", overridden = true, maxTextureSize = size, format = format, compressionQuality = 50, crunchedCompression = false,
            });
        }

        /// <summary>
        /// Tarayıcı önizlemesinin doku ölçüsü (26 Aralık 2026): sayfa bütün veriyi bellekte tutar; iPhone 13'te 960 MB'lık önizleme açılmıyordu.
        /// Yakından bakılan (arkadaş, yer, yaprak, arayüz) korunur, ötekiler bir kademe sıkışır. Gerçek uygulama (iOS, Android) etkilenmez.
        /// </summary>
        private static (int, TextureImporterFormat) WebSize(string p, int size, bool normal)
        {
            var n = Path.GetFileNameWithoutExtension(p); const TextureImporterFormat iyi = TextureImporterFormat.ASTC_6x6, az = TextureImporterFormat.ASTC_8x8;
            if (p.Contains("/Resources/Nature/")) return n.StartsWith("sky_") ? (size, az) : (size, NatureFormat(p) == TextureImporterFormat.ASTC_4x4 ? TextureImporterFormat.ASTC_5x5 : iyi);
            if (p.Contains("/Resources/Pets/"))
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(n, "^pet_(0[1-9]|1[0-2])")) return (128, az);      // emekli petler: yalnız bekleyen kart oyununda
                return normal ? (Mathf.Min(size, 1024), TextureImporterFormat.ASTC_5x5) : n.EndsWith("_kurk") ? (size, iyi) : (size, az);
            }
            if (p.Contains("/Resources/Items/")) return normal ? (Mathf.Min(size, 256), iyi) : (Mathf.Min(size, 512), az);
            if (p.Contains("/Resources/Env/"))
            {
                if (n.StartsWith("gr_")) return (Mathf.Min(size, normal ? 512 : 1024), iyi);
                if (n.StartsWith("res_")) return (Mathf.Min(size, normal ? 512 : 1024), iyi);
                if (n.StartsWith("leaf_") || n.StartsWith("ground_")) return (size, iyi);
                if (n.StartsWith("rs_") || n.StartsWith("rn_")) return (Mathf.Min(size, n.StartsWith("rs_ground") || n.StartsWith("rs_crater") ? 1024 : 512), az);
                return (size, normal ? iyi : az);
            }
            if (p.Contains("/Resources/Art/")) return (size, az);
            return (size, normal ? TextureImporterFormat.ASTC_5x5 : iyi);
        }

        /// <summary>
        /// Ekranda kaynağından küçük çizilen arayüz görselleri (25 Aralık 2026): ara boylar yoksa kenarlar tırtıklı ve titrek görünüyordu.
        /// Ara boylar keskin süzgeçle üretilir, hafif eksi kaydırma bulanıklığı önler; hafif görüntü ayarı bunları küçültmez.
        /// </summary>
        private static void Kucultme(TextureImporter t, bool acik)
        {
            t.mipmapEnabled = acik; if (!acik) return;
            t.mipmapFilter = TextureImporterMipFilter.KaiserFilter; t.mipMapBias = -0.6f; t.filterMode = FilterMode.Trilinear; t.ignoreMipmapLimit = true; t.borderMipmap = false;
        }

        private void PreprocessTexture()
        {
            if (assetPath.Replace('\\', '/').Contains("/Resources/Nature/"))
            {
                // gerçekçi doğa (World/Nature): önceden pişmiş gökyüzü, kum, su. Sayı taşıyan dokular (_n, dalga, köpük, ışık ağı) renk sayılmaz.
                var nt = (TextureImporter)assetImporter; var n = Path.GetFileNameWithoutExtension(assetPath); var sky = n.StartsWith("sky_");
                nt.textureType = TextureImporterType.Default; nt.alphaSource = Yuzey(n) || n == "isle" || n == "cumulus" || n == "dunya" || n == "regolit" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; nt.alphaIsTransparency = n == "isle" || n == "dunya"; nt.mipmapEnabled = true;
                nt.npotScale = TextureImporterNPOTScale.ToLarger;      // boyu ikinin kuvveti olmayan ve ara boylu doku sıkışmaz: 6144'lük gökyüzü derlemede 48 MB tutuyordu
                nt.sRGBTexture = sky || n == "sand" || n == "rock" || n == "bark" || n == "birch" || n == "wood" || n == "grass" || n == "view" || n == "isle" || n == "dunya"; nt.maxTextureSize = sky ? 8192 : n == "view" || n == "isle" || n == "cumulus" ? 2048 : 1024; nt.anisoLevel = sky ? 1 : 8; nt.filterMode = FilterMode.Trilinear;
                nt.wrapModeU = n == "view" || n == "isle" || n == "cumulus" || n == "dunya" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; nt.wrapModeV = sky || n == "view" || n == "isle" || n == "cumulus" || n == "dunya" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                nt.textureCompression = TextureImporterCompression.CompressedHQ;
                foreach (var pn in new[] { "iPhone", "Android" })
                    nt.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pn, overridden = true, maxTextureSize = nt.maxTextureSize, format = NatureFormat(assetPath), compressionQuality = 100 });
                return;
            }
            if (assetPath.Replace('\\', '/').Contains("/Resources/Games/") || assetPath.Replace('\\', '/').Contains("/Resources/Art/") || assetPath.Replace('\\', '/').Contains("/Resources/UI/"))
            {
                // kodla üretilmiş 3B arayüz görselleri (art/scripts/ui_games.py, keyart.py): şeffaf, mipmapsiz
                var gi = (TextureImporter)assetImporter;
                gi.alphaIsTransparency = true;
                Kucultme(gi, assetPath.Replace('\\', '/').Contains("/Resources/UI/"));
                // tam ekran sahne arka planları (Art/, Games/*_bg — ör. Ceviz Yakala kumsalı, art/scripts/coconut_scene.py) 2048
                var fullScreen = assetPath.Contains("/Resources/Art/") || Path.GetFileNameWithoutExtension(assetPath).EndsWith("_bg");
                gi.maxTextureSize = assetPath.EndsWith("/sky_clouds.png") ? 4096 : fullScreen ? 2048 : 512;      // gökyüzü panoraması 360°: 4096 × 1024
                gi.npotScale = TextureImporterNPOTScale.None;
                gi.sRGBTexture = true;
                gi.textureCompression = TextureImporterCompression.Compressed;
                return;
            }
            if (assetPath.Replace('\\', '/').Contains("/Resources/Icons/"))
            {
                var ti = (TextureImporter)assetImporter;
                ti.alphaIsTransparency = true;
                Kucultme(ti, true);
                ti.maxTextureSize = 512;      // yeni simgeler 512 px (iPad ve büyük telefonda net); eskiler 256 px'lik kaynağıyla kalır
                ti.sRGBTexture = true;
                ti.textureCompression = TextureImporterCompression.Compressed;
                return;
            }
            if (!IsArt) return;
            var t = (TextureImporter)assetImporter;
            if (Path.GetFileName(assetPath).StartsWith("g_"))
            {
                // kodla üretilmiş modellerin palet dokusu (art/code3d/kit.py export_palette_fbx): her renk 8 px'lik kare,
                // UV kare ortasında → mipmap/sıkıştırma renkleri karıştırmasın
                t.mipmapEnabled = false;
                t.textureCompression = TextureImporterCompression.Uncompressed;
                t.filterMode = FilterMode.Point;
                t.sRGBTexture = true;
                t.maxTextureSize = 256;
                return;
            }
            if (Path.GetFileName(assetPath).StartsWith("leaf_"))
            {
                // dal ve yaprak kartları (art/gercekci/model/yaprak.py, bitki.py): küçülen resimde dallar incelip kaybolmasın (kapsama korunur)
                t.maxTextureSize = 2048;
                t.mipmapEnabled = true;
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = 0.4f;
                t.alphaSource = TextureImporterAlphaSource.FromInput;
                t.alphaIsTransparency = true;
                t.sRGBTexture = true;
                t.wrapMode = TextureWrapMode.Clamp;
                t.anisoLevel = 2;
                t.textureCompression = TextureImporterCompression.Compressed;
                t.crunchedCompression = false;
                return;
            }
            if (Path.GetFileName(assetPath).StartsWith("ground_"))
            {
                // v6 ada zemini (art/code3d/v6/bake_game.py): 200 m'ye 2048 px (10 cm/px); alfa = kum ağırlığı (gölgelendirici)
                var isMask = Path.GetFileNameWithoutExtension(assetPath).EndsWith("_mask");   // kaldırım maskesi: doğrusal, 1024
                t.maxTextureSize = isMask ? 1024 : 2048;
                t.mipmapEnabled = true;
                t.sRGBTexture = !isMask;
                t.alphaSource = TextureImporterAlphaSource.FromInput;
                t.alphaIsTransparency = false;
                t.wrapMode = TextureWrapMode.Clamp;
                t.anisoLevel = 4;
                t.textureCompression = TextureImporterCompression.Compressed;
                t.crunchedCompression = false;
                return;
            }
            if (Path.GetFileName(assetPath).StartsWith("floor_"))
            {
                // Evim zemini (art/scripts/home_floor.py, 24 Ekim 2026): 7,4 m'ye 2048 px (kum, kabuk, hasır boyalı); kamera zemine
                // yatık bakar → anizotropik süzme. Yeni dosya: ilk içe aktarmada bu ayar uygulanır (sürüm artırılmadı).
                t.maxTextureSize = 2048;
                t.mipmapEnabled = true;
                t.sRGBTexture = true;
                t.wrapMode = TextureWrapMode.Clamp;
                t.anisoLevel = 4;
                t.textureCompression = TextureImporterCompression.Compressed;
                t.crunchedCompression = false;
                return;
            }
            if (IsFriend && Path.GetFileNameWithoutExtension(assetPath).EndsWith("_kurk"))
            {
                // tüy haritası (art/arkadas/kurk.py): RG yatış yönü, B boy, A öbek; renk değil, sayı
                t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.maxTextureSize = 1024; t.mipmapEnabled = true; t.anisoLevel = 4;
                t.textureCompression = TextureImporterCompression.CompressedHQ; t.crunchedCompression = false;
                foreach (var pn in new[] { "iPhone", "Android", "WebGL" }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = pn, overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_4x4, compressionQuality = 100 });
                return;
            }
            var normal = Path.GetFileNameWithoutExtension(assetPath).EndsWith("_normal");
            // Telefon/WebGL boyutu (14 Ekim 2026: veri 88 MB'tı): pet rengi 1024, diğer her şey 512.
            // Crunch kapalı: CI kapsayıcısında crnlib iş parçacığı (sem_wait) Unity'yi çökertti (derleme 46).
            // kodla yenilenen yapılar (b_*, adacık; art/code3d/export_game.py): pişirilmiş ayrıntı 1024'te korunur
            var file = Path.GetFileName(assetPath);
            var building = assetPath.Replace('\\', '/').Contains("/Resources/Env/") && (file.StartsWith("b_") || file.StartsWith("island_chunk"));
            // v6 ağaçları (art/code3d/v6/proxy_bake.py): taç yaprak dokusu taslaktan pişirilir, 1024'te korunur
            var tree = assetPath.Replace('\\', '/').Contains("/Resources/Env/t_") && !normal;
            // 3B adalılar (Kıskaç, Mavi, Pus, Tosbi, Pıtır, Hışır; GB18: "detaylı 3D olsun"): yüz ve kabuk ayrıntısı 1024'te korunur
            var resident = (assetPath.Replace('\\', '/').Contains("/Resources/Env/res_") || assetPath.Replace('\\', '/').Contains("/Resources/Env/palm/")) && !normal;   // + ayrıntılı palmiye (palm_v2)
            // tapınak avlusu (30 × 22 m, tek doku; art/code3d/v6/temple_game.py): eskitme/fener ayrıntısı 1024'te siliniyordu (24 Ekim 2026)
            var hero = file.StartsWith("b_temple") && !normal;
            // adalı (25 Aralık 2026; art/code3d/adali/yuzey.py): tüy, pul, muşamba ve kumaşın dokusu film yakın planında görünür; saydamlık = parlaklık
            var adali = assetPath.Replace('\\', '/').Contains("/Resources/Env/res_");
            // Gezegen Koşusu (25 Ekim 2026; art/code3d/runner): yol, korkuluk, kapı, Ay üssü 1024; Ay arazisi ve krater köprüsü
            // (40–80 m'ye tek doku, kamera hemen üstünde) 2048 — kullanıcı: "hız, derinlik ve ayrıntı en iyi şekilde geçsin"
            var runnerPath = assetPath.Replace('\\', '/').Contains("/Resources/Env/rs_");
            var runnerGround = runnerPath && (file.StartsWith("rs_ground") || file.StartsWith("rs_crater")) && !normal;
            // uzay kıyafetleri (26 Ekim 2026; art/code3d/space_wear): kask, takım dikişleri, rozetler 512'de siliniyordu; kask camı saydam (RGBA)
            var space = System.Text.RegularExpressions.Regex.IsMatch(assetPath.Replace('\\', '/'),
                "/Resources/Items/(outfit_(astro|pilot|star)|hat_(astro_helmet|pilot_goggles|star_antenna)|back_(astro_pack|pilot_jetpack|star_cape))/");
            // deniz canlıları ve resif (26 Aralık 2026; art/gercekci/model/denizoyun.py): balina, yunus, kaplumbağa ve vatoz yakından, kemer başın üstünden görülür
            var deniz = !normal && System.Text.RegularExpressions.Regex.IsMatch(file, "^(sf_(whale|dolphin|turtle|ray)|rf_(arch|coral_c))_");
            var palm = assetPath.Replace('\\', '/').Contains("/Resources/Env/palm/") || assetPath.Replace('\\', '/').Contains("/Resources/Env/gr_agac/");      // palmiyelerin ve Ceviz Yakala ağaçlarının ortak dokuları
            // dokusu modeliyle birlikte örülen şapka, gözlük, çanta (26 Aralık 2026; art/code3d/takilar3.py): iplik ve dikiş 1024'te görünür
            var ek = assetPath.Replace('\\', '/'); var yer = ek.IndexOf("/Resources/Items/", System.StringComparison.Ordinal);
            var orulu = yer >= 0 && Pofi.Logic.Cosmetics.ItemSurface.Of(Pofi.Logic.Cosmetics.ItemSurface.IdOf(ek.Substring(yer + 11))) == Pofi.Logic.Cosmetics.ItemSurface.Baked;
            t.maxTextureSize = palm || hero || runnerGround || ((IsFriend || adali) && !normal) ? 2048 : (IsPet && !normal) || building || tree || resident || runnerPath || space || orulu || deniz ? 1024 : 512;
            // normal haritaları en çok 512 (26 Ekim 2026: veri 172 MB, önizleme iPhone'da belleğe sığmadı; 1024'lük 40 normal = 53 MB,
            // telefonda kabartma farkı görünmüyor)
            if (normal) t.maxTextureSize = Mathf.Min(IsFriend || adali ? 2048 : t.maxTextureSize, IsFriend ? 2048 : palm || adali ? 1024 : 512);
            t.mipmapEnabled = true;
            t.textureCompression = TextureImporterCompression.Compressed;
            t.crunchedCompression = false;
            if (normal)
                t.textureType = TextureImporterType.NormalMap;
            else
                t.sRGBTexture = true;
        }
    }
}
