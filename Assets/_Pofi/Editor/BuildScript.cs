using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Pofi.EditorTools
{
    /// <summary>
    /// Komut satırı / CI derlemeleri. GameCI `buildMethod: Pofi.EditorTools.BuildScript.Build` ile çağırır;
    /// hedef platform `-buildTarget`, çıktı yolu `-customBuildPath` argümanından okunur.
    /// </summary>
    public static class BuildScript
    {
        public static void Build()
        {
            var args = Environment.GetCommandLineArgs();
            string Arg(string name, string fallback)
            {
                var i = Array.IndexOf(args, name);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
            }

            var target = EditorUserBuildSettings.activeBuildTarget;
            var path = Arg("-customBuildPath", "Build/" + target);

            ProjectSetup.Run();

            var simulator = target == BuildTarget.iOS && Arg("-iosSimulator", "") == "1" || target == BuildTarget.Android && Arg("-androidSimulator", "") == "1";
            if (target == BuildTarget.iOS)
            {
                // Mac'teki iPhone benzetimi (26 Aralık 2026): gerçek Metal derlemesi, imzasız denenir (ios.yml "sim"; docs/GORSEL.md)
                PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
                if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                // Bundle ID: -iosBundleId (CI secret IOS_BUNDLE_ID; yoksa varsayılan), derleme no: CI çalışma numarası
                var bundle = Arg("-iosBundleId", "");
                if (!string.IsNullOrWhiteSpace(bundle)) PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, bundle.Trim());
                var buildNo = System.IO.File.Exists("Assets/_Pofi/Resources/build_number.txt") ? System.IO.File.ReadAllText("Assets/_Pofi/Resources/build_number.txt").Trim() : "1";
                PlayerSettings.iOS.buildNumber = int.TryParse(buildNo, out _) ? buildNo : "1";
                Debug.Log($"[Pofi] iOS: {PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS)} {PlayerSettings.bundleVersion} ({PlayerSettings.iOS.buildNumber})");
            }

            if (target == BuildTarget.WebGL)
            {
                // 26 Ekim 2026 (derleme 147, önizleme iPhone'da çöktü): WebGL varsayılanı DXT; iPhone tarayıcısı DXT okuyamaz, Unity her
                // dokuyu açılışta sıkıştırmasız RGBA'ya çevirir (~200 MB doku → 1 GB üstü bellek). ASTC iPhone'da sıkışık kalır;
                // masaüstü tarayıcıda (bulut ekran görüntüleri) Unity yine açar, yalnız yavaşlar.
                EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;
                Debug.Log("[Pofi] WebGL doku biçimi: " + EditorUserBuildSettings.webGLBuildSubtarget);
                WebLight();
            }

            if (target == BuildTarget.Android)
            {
                // Google Play (11 Aralık 2026 hazırlık, docs/android/README.md). GameCI imza değerlerini argümanla verir
                // (-androidKeystoreName/-androidKeystorePass/-androidKeyaliasName/-androidKeyaliasPass, anahtar dosyası
                // ANDROID_KEYSTORE_BASE64'ten proje köküne yazılır). İmza varsa Play'e yüklenecek AAB, yoksa telefona
                // kurulup denenecek APK (Unity'nin deneme anahtarıyla).
                var keystore = Arg("-androidKeystoreName", "");
                var signed = !string.IsNullOrWhiteSpace(keystore) && System.IO.File.Exists(keystore);
                if (simulator && signed) { Debug.LogError("[Pofi] deneme derlemesi mağaza anahtarıyla imzalanmaz"); EditorApplication.Exit(1); return; }
                PlayerSettings.Android.useCustomKeystore = signed;
                if (signed)
                {
                    PlayerSettings.Android.keystoreName = keystore;
                    PlayerSettings.Android.keystorePass = Arg("-androidKeystorePass", "");
                    PlayerSettings.Android.keyaliasName = Arg("-androidKeyaliasName", "");
                    PlayerSettings.Android.keyaliasPass = Arg("-androidKeyaliasPass", "");
                }
                EditorUserBuildSettings.buildAppBundle = signed;
                var buildNo = System.IO.File.Exists("Assets/_Pofi/Resources/build_number.txt") ? System.IO.File.ReadAllText("Assets/_Pofi/Resources/build_number.txt").Trim() : "1";
                PlayerSettings.Android.bundleVersionCode = int.TryParse(Arg("-androidVersionCode", buildNo), out var code) && code > 0 ? code : 1;
                // GameCI -customBuildPath'i ".apk" ile verir: imzalıda uzantı ".aab" olur (önce klasör adı sanılıp
                // "PofiAdasi.apk/pofi-adasi.aab" oluşuyordu, 14 Aralık 2026)
                var ext = signed ? ".aab" : ".apk";
                if (path.EndsWith(".apk") || path.EndsWith(".aab")) path = path.Substring(0, path.Length - 4) + ext;
                else path += "/pofi-adasi" + ext;
                Debug.Log($"[Pofi] Android: {PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android)} {PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode}) {(signed ? "imzalı AAB" : "deneme APK")}");
            }

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            // 26 Ekim 2026 (derleme 148): yalnız EditorUserBuildSettings yetmedi, BuildPlayer seçeneklerdeki alt hedefi (varsayılan 0) kullanıyor
            if (target == BuildTarget.WebGL) options.subtarget = (int)WebGLTextureSubtarget.ASTC;
            if (simulator) options.extraScriptingDefines = new[] { "POFI_SIM" };      // komut dosyası yalnız benzetimde okunur (Core/SimCommands)
            Debug.Log($"[Pofi] Derleniyor: {target} → {path}{(simulator ? " (benzetim)" : "")}");
            BuildReport report;
            using (var guard = new ShaderGuard()) { try { report = BuildPipeline.BuildPlayer(options); } finally { VoiceBack(); } guard.Read(report); if (!guard.Clean()) EditorApplication.Exit(1); }
            var s = report.summary;
            Debug.Log($"[Pofi] Sonuç: {s.result}, boyut {s.totalSize / (1024f * 1024f):0.0} MB, süre {s.totalTime}");
            if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>
        /// Tarayıcı önizlemesi telefonda açılsın (26 Aralık 2026; iPhone 13'te 960 MB tutuyordu): kod boya göre derlenir, bellek küçük adımla büyür.
        /// tools/preview/sessiz dosyası varsa sesli okuma kayıtları (40 MB) önizlemeye girmez; gerçek uygulama derlemeleri etkilenmez.
        /// </summary>
        private static void WebLight()
        {
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Linear;
            PlayerSettings.WebGL.linearMemoryGrowthStep = 32;
            // WebGL eklentisi yalnız WebGL kurulu Unity'de vardır (iOS derlemesinde yok): ad ile bulunur
            var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.WebGL.UserBuildSettings")).FirstOrDefault(x => x != null);
            var prop = type?.GetProperty("codeOptimization");
            if (prop != null) prop.SetValue(null, Enum.Parse(prop.PropertyType, "DiskSize"));
            Debug.Log("[Pofi] WebGL kod ayarı: " + (prop != null ? prop.GetValue(null) : "bulunamadı"));
            if (!System.IO.File.Exists("tools/preview/sessiz")) return;
            var err = AssetDatabase.MoveAsset("Assets/_Pofi/Resources/Voice", "Assets/_Pofi/VoiceOff");
            Debug.Log("[Pofi] önizleme sessiz okumalı: " + (string.IsNullOrEmpty(err) ? "tamam" : err));
        }

        /// <summary>Sessiz önizleme için kenara konan kayıtlar derleme bitince (düşse de) yerine döner.</summary>
        private static void VoiceBack()
        {
            if (AssetDatabase.IsValidFolder("Assets/_Pofi/VoiceOff")) AssetDatabase.MoveAsset("Assets/_Pofi/VoiceOff", "Assets/_Pofi/Resources/Voice");
        }
    }
}
