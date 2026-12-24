#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Pofi.EditorTools
{
    /// <summary>
    /// iOS Xcode projesi son ayarları (TestFlight): şifreleme beyanı (yalnız standart HTTPS → muaf; "Missing Compliance" sorulmaz),
    /// görünen ad, tam ekran. Derleme sonrası Info.plist'e yazılır; Keychain için Security.framework bağlanır; gizlilik bildirimi (PrivacyInfo.xcprivacy).
    /// </summary>
    public static class IosPostBuild
    {
        [PostProcessBuild(100)]
        public static void OnPostBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetString("CFBundleDisplayName", "Moyo Oyun");   // kullanıcı kararı 20 Kasım 2026, App Store adı "Moyo Oyun: Pofi Adası" (productName aynı kaldı: WebGL kayıt yolu ona bağlı)
            root.SetBoolean("UIRequiresFullScreen", true);
            // QR okuma (PofiNative.mm PofiQrScan): kamera izni metni (yalnız giriş ekranında, görüntü kaydedilmez)
            root.SetString("NSCameraUsageDescription", "Moyo Ebeveyn'de gösterilen QR kodu okumak için kamerayı kullanırız. Görüntü kaydedilmez, gönderilmez.");
            const string ipadKey = "UISupportedInterfaceOrientations~ipad";
            var orientations = root.values.TryGetValue(ipadKey, out var existing)
                ? existing.AsArray() : root.CreateArray(ipadKey);
            foreach (var direction in new[] { "UIInterfaceOrientationLandscapeLeft", "UIInterfaceOrientationLandscapeRight" })
                if (!orientations.values.Exists(item => item.AsString() == direction))
                    orientations.AddString(direction);
            plist.WriteToFile(plistPath);

            // Keychain (PofiNative.mm, oturum belirteci) için Security.framework
            var projPath = PBXProject.GetPBXProjectPath(path);
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "Security.framework", false);
            // Çocuğa bildirim köprüsü (PofiNative.mm PofiPush*, UNUserNotificationCenter) her derlemede derlenir: kitaplık bağlanmazsa
            // bağlayıcı "_OBJC_CLASS_$_UNUserNotificationCenter" hatasıyla durur (TestFlight iş 42, 3 Aralık 2026).
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "UserNotifications.framework", false);
            AddPrivacyManifest(proj, path);
            var mainTarget = proj.GetUnityMainTargetGuid();
            proj.SetBuildProperty(mainTarget, "TARGETED_DEVICE_FAMILY", "1,2");
            proj.SetBuildProperty(proj.GetUnityFrameworkTargetGuid(), "TARGETED_DEVICE_FAMILY", "1,2");
            proj.WriteToFile(projPath);

            // Çocuğa anlık bildirim (K7 B): yalnız "push" işaretli derlemede (server.json push: true; ios.yml girdi "push") bildirim
            // yetkisi (aps-environment) eklenir. İşaretsiz derlemede yetki yok: Apple'da uygulama kimliğinde Push Notifications açık
            // olmasa da imza sorunsuz geçer, oyunda bildirim akışı hiç başlamaz (GameBootstrap.PushAvailable).
            // Değer "development": arşiv geliştirme imzasıyla alınır; App Store / TestFlight dışa aktarımında Xcode "production" yapar.
            if (PushBuild())
            {
                var caps = new ProjectCapabilityManager(projPath, "Pofi.entitlements", null, mainTarget);
                caps.AddPushNotifications(true);
                caps.WriteToFile();
                UnityEngine.Debug.Log("IosPostBuild: bildirim yetkisi eklendi (aps-environment).");
            }
        }

        /// <summary>Derleme "push" işaretli mi (tools/ci/server-config.sh PUSH_BUILD=true → server.json push: true).</summary>
        private static bool PushBuild()
        {
            var file = Path.Combine(UnityEngine.Application.dataPath, "_Pofi/Resources/Data/server.json");
            if (!File.Exists(file)) return false;
            return System.Text.RegularExpressions.Regex.IsMatch(File.ReadAllText(file), "\"push\"\\s*:\\s*true");
        }

        /// <summary>
        /// Uygulama gizlilik bildirimi (Apple, Mayıs 2024'ten beri zorunlu; canlıya alma 2.1). İzleme yok, reklam yok, üçüncü taraf yok.
        /// Toplanan (cihazdan çıkan) veri ortak hukuk/00-olgular "Çocuk (GameApp)": anonim oturum kimliği, oyun kaydı, ebeveyne mesaj,
        /// kullanım olayları + açılış süresi (akislar.md §9). Hepsi hesaba bağlı, amaç uygulama işlevi / analiz; izleme değil.
        /// Gerekçeli API: PlayerPrefs = NSUserDefaults (CA92.1, yalnız uygulamanın kendi verisi). Motorun kendi API'leri
        /// UnityFramework'ün bildirimindedir. App Store Connect "App Privacy" etiketi bununla aynı olmalı (ortak magaza/app-privacy.md).
        /// </summary>
        private static void AddPrivacyManifest(PBXProject proj, string path)
        {
            const string file = "PrivacyInfo.xcprivacy";
            var doc = new PlistDocument();
            var root = doc.root;
            root.SetBoolean("NSPrivacyTracking", false);
            root.CreateArray("NSPrivacyTrackingDomains");

            var types = root.CreateArray("NSPrivacyCollectedDataTypes");
            void Collected(string type, params string[] purposes)
            {
                var d = types.AddDict();
                d.SetString("NSPrivacyCollectedDataType", type);
                d.SetBoolean("NSPrivacyCollectedDataTypeLinked", true);
                d.SetBoolean("NSPrivacyCollectedDataTypeTracking", false);
                var p = d.CreateArray("NSPrivacyCollectedDataTypePurposes");
                foreach (var x in purposes) p.AddString(x);
            }
            Collected("NSPrivacyCollectedDataTypeUserID", "NSPrivacyCollectedDataTypePurposeAppFunctionality");
            Collected("NSPrivacyCollectedDataTypeDeviceID", "NSPrivacyCollectedDataTypePurposeAppFunctionality");   // bildirim jetonu (register_push_token)
            Collected("NSPrivacyCollectedDataTypeGameplayContent", "NSPrivacyCollectedDataTypePurposeAppFunctionality");
            Collected("NSPrivacyCollectedDataTypeEmailsOrTextMessages", "NSPrivacyCollectedDataTypePurposeAppFunctionality");   // ebeveyne mesaj (child_send_message)
            Collected("NSPrivacyCollectedDataTypeOtherUserContent", "NSPrivacyCollectedDataTypePurposeAppFunctionality");
            Collected("NSPrivacyCollectedDataTypeProductInteraction", "NSPrivacyCollectedDataTypePurposeAnalytics");
            Collected("NSPrivacyCollectedDataTypePerformanceData", "NSPrivacyCollectedDataTypePurposeAnalytics");

            var apis = root.CreateArray("NSPrivacyAccessedAPITypes");
            var ud = apis.AddDict();
            ud.SetString("NSPrivacyAccessedAPIType", "NSPrivacyAccessedAPICategoryUserDefaults");
            ud.CreateArray("NSPrivacyAccessedAPITypeReasons").AddString("CA92.1");

            doc.WriteToFile(Path.Combine(path, file));
            if (!string.IsNullOrEmpty(proj.FindFileGuidByProjectPath(file))) return;
            var guid = proj.AddFile(file, file, PBXSourceTree.Source);
            var main = proj.GetUnityMainTargetGuid();
            proj.AddFileToBuildSection(main, proj.GetResourcesBuildPhaseByTarget(main), guid);
        }
    }
}
#endif
