using System;
using System.IO;
using Pofi.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Pofi.EditorTools
{
    /// <summary>
    /// "Kod olarak proje": Unity Editor'u kimse elle açmadığı için proje ayarları, URP varlıkları
    /// ve açılış sahnesi her derlemede bu betikle (idempotent) kurulur.
    /// Menüden de çalıştırılabilir: Pofi > Projeyi kur.
    /// </summary>
    public static class ProjectSetup
    {
        public const string BundleId = "com.gameapp.ios";
        /// <summary>Google Play paket adı (kullanıcı kararı 11 Aralık 2026, docs/android/README.md): Play'de ilk yayından sonra değişmez; iOS adı "…ios" ile bitiyor.</summary>
        public const string AndroidBundleId = "com.gameapp.oyun";
        private const string Root = "Assets/_Pofi";
        private const string SettingsDir = Root + "/Settings";
        private const string ResourcesDir = Root + "/Resources";
        public const string BootScene = Root + "/Scenes/Boot.unity";

        [MenuItem("Pofi/Projeyi kur")]
        public static void Run()
        {
            EnsureFolder(SettingsDir);
            EnsureFolder(ResourcesDir + "/Materials");
            EnsureFolder(Root + "/Scenes");

            ConfigurePlayer();
            ConfigureUrp();
            EnsurePlaceholderMaterial();
            WriteBuildNumber();
            EnsureBootScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Pofi] Proje kurulumu tamam.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "GameApp";
            PlayerSettings.productName = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? "Moyo Oyun" : "Pofi Adası";      // Android'de telefondaki ad budur (iPhone'da IosPostBuild yazar; WebGL kayıt yolu eski ada bağlı)
            PlayerSettings.legacyClampBlendShapeWeights = false;   // göz kapağının yayı eksi ağırlık ister (PetFace.Lid)
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidBundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            // Yatay oyun (14 Ekim 2026 kararı): iki yatay yöne döner, dikeye dönmez
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.enableCrashReportAPI = false;   // çocuk uygulaması: Unity çökme raporu servisi kapalı (gizlilik; güvenlik denetimi)
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.stripUnusedMeshComponents = false;      // malzemeler çalışırken takılıyor: UV2 (göz ıslaklığı, rüzgâr) ve teğet derlemede atılmasın
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            // Sıkıştırmalı dosyalar, sunucu özel başlık göndermese de açılsın (statik barındırma).
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // Google Play (11 Aralık 2026 hazırlık, docs/android/README.md): 64 bit zorunlu → IL2CPP + ARM64; hedef API kurulu en yüksek
            // sürüm (Play her yıl yükseltir); ARMv7 eklenmez (minSdk 26 cihazların çok büyük kısmı 64 bit, boyut yarıya iner).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            // iOS / TestFlight (15 Ekim 2026): tam ekran, durum çubuğu gizli, sürüm; imza Xcode'da otomatik (CI: tools/ci/ios-testflight.sh)
            PlayerSettings.bundleVersion = AppVersion;
            PlayerSettings.iOS.requiresFullScreen = true;
            // QR ile bağlanma (26 Ekim 2026, ortak akislar §2.0): telefonun kamerasıyla okutulan pofiadasi://baglan?kod=… oyunu açar
            PlayerSettings.iOS.iOSUrlSchemes = new[] { "pofiadasi" };
            PlayerSettings.iOS.cameraUsageDescription = "Moyo Ebeveyn'de gösterilen QR kodu okumak için kamerayı kullanırız. Görüntü kaydedilmez, gönderilmez.";
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1);   // ARM64
            // uygulama simgesi (art/scripts/app_icon_seki.py): tüm boyutlar bu 1024 px görselden üretilir
            AssetDatabase.ImportAsset(Root + "/Art/AppIcon.png");
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else Debug.LogWarning("ProjectSetup: AppIcon.png bulunamadı");
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) ConfigureAndroidIcon();
        }

        /// <summary>
        /// Android uyarlanır simge: arka (ada) + ön (Seki ve Moyo etiketi); telefon daire ya da kare keser. Yoksa Android
        /// tek parça simgeyi küçültüp beyaz tabağa koyar. Android modülünün türleri kullanılmaz: iOS ve WebGL derlemesinde yok.
        /// </summary>
        private static void ConfigureAndroidIcon()
        {
            var layers = new Texture2D[2];
            for (var i = 0; i < 2; i++)
            {
                var path = Root + (i == 0 ? "/Art/AppIconAndroid_arka.png" : "/Art/AppIconAndroid_on.png");
                AssetDatabase.ImportAsset(path);
                layers[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (layers[i] == null) throw new FileNotFoundException("Android simgesi yok", path);
            }
            var set = 0;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                if (icons.Length == 0 || icons[0].maxLayerCount < 2) continue;   // yalnız uyarlanır tür iki katmanlı
                foreach (var icon in icons)
                {
                    var textures = new Texture2D[icon.maxLayerCount];
                    textures[0] = layers[0]; textures[1] = layers[1];
                    icon.SetTextures(textures); set++;
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
            Debug.Log("ProjectSetup: Android uyarlanır simge, " + set + " boy");
        }

        /// <summary>Mağaza sürümü (CFBundleShortVersionString); derleme numarası CI çalışma numarasıdır.</summary>
        public static string AppVersion => Pofi.Logic.Core.GameVersion.Short;

        private static void ConfigureUrp()
        {
            var rendererPath = SettingsDir + "/PofiRenderer.asset";
            var assetPath = SettingsDir + "/PofiURP.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            urp.supportsHDR = false;          // mobil: daha ucuz
            urp.msaaSampleCount = 4;           // yuvarlak "oyuncak" kenarları yumuşak
            // gölgeler (görsel stil 15 Ekim 2026): yumuşak kenarlı ve net; harita kamerasında uzaktaki yapılar da gölge düşürsün
            urp.shadowDistance = 28f;
            urp.shadowCascadeCount = 2;
            urp.cascade2Split = 0.3f;
            urp.mainLightShadowmapResolution = 2048;
            var so = new SerializedObject(urp);
            var soft = so.FindProperty("m_SoftShadowsSupported");     // ayarlayıcı internal; varsayılanı kapalı (gölgeler sertti)
            if (soft != null) soft.boolValue = true;
            else Debug.LogWarning("ProjectSetup: m_SoftShadowsSupported bulunamadı");
            var softQ = so.FindProperty("m_SoftShadowQuality");          // orta kalite (ayarlayıcı herkese açık değil)
            if (softQ != null) softQ.intValue = (int)SoftShadowQuality.Medium;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            // renk ayarı (Volume) için son işlem kaynakları: CreateInstance ile kurulan çizicide boş kalabiliyor
            if (renderer.postProcessData == null)
            {
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                if (renderer.postProcessData == null) Debug.LogWarning("ProjectSetup: PostProcessData bulunamadı");
                EditorUtility.SetDirty(renderer);
            }

            GraphicsSettings.defaultRenderPipeline = urp;
            var current = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void EnsurePlaceholderMaterial()
        {
            var path = ResourcesDir + "/Materials/VinylPlaceholder.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new Exception("URP Lit shader bulunamadı");
            var mat = new Material(shader);
            mat.SetFloat("_Smoothness", 0.75f);
            AssetDatabase.CreateAsset(mat, path);
        }

        private static void WriteBuildNumber()
        {
            // GameCI kapsayıcısına GITHUB_RUN_NUMBER geçmez; CI dosyayı derlemeden önce yazar, burada korunur.
            var file = ResourcesDir + "/build_number.txt";
            var build = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
            if (string.IsNullOrEmpty(build) && File.Exists(file)) build = File.ReadAllText(file).Trim();
            if (string.IsNullOrEmpty(build)) build = "yerel";
            File.WriteAllText(file, build);
            AssetDatabase.ImportAsset(file);
        }

        private static void EnsureBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Bootstrap").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, BootScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
