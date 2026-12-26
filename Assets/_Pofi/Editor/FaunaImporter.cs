using System.IO;
using UnityEditor;
using UnityEngine;

namespace Pofi.EditorTools
{
    /// <summary>
    /// Gerçekçi hayvanların (Resources/Fauna; üretim art/hayvan/oyun.py) içe aktarma kuralları. Genel kurallardan (PofiArtImporter) sonra çalışır.
    /// Kemikler olduğu gibi kalır (hareket kodla: World/BoneRig), malzeme oyunda kurulur, dokular telefonda ASTC.
    /// </summary>
    public sealed class FaunaImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 1;
        public override int GetPostprocessOrder() => 100;
        private bool Mine => assetPath.Replace('\\', '/').Contains("/Resources/Fauna/");

        private void OnPreprocessModel()
        {
            if (!Mine) return; var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.useFileScale = true; m.importCameras = false; m.importLights = false; m.importBlendShapes = false; m.importAnimation = false; m.isReadable = false;
            m.meshCompression = ModelImporterMeshCompression.Off; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.preserveHierarchy = true;
            m.animationType = Path.GetFileNameWithoutExtension(assetPath) == "hy_kelebek" ? ModelImporterAnimationType.None : ModelImporterAnimationType.Legacy;
        }

        private void OnPreprocessTexture()
        {
            if (!Mine) return; var t = (TextureImporter)assetImporter; var ad = Path.GetFileNameWithoutExtension(assetPath); var renk = ad.EndsWith("_renk"); var tuy = renk && !ad.StartsWith("hy_kaplumbaga");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = renk; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.isReadable = false;
            t.mipmapEnabled = true; t.streamingMipmaps = false; t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.anisoLevel = 4; t.npotScale = TextureImporterNPOTScale.None;
            t.mipMapsPreserveCoverage = tuy; t.alphaTestReferenceValue = 0.4f;      // uzakta tüyün ve kanadın kenarı incelip yok olmasın
            t.textureCompression = TextureImporterCompression.Compressed; t.maxTextureSize = renk ? 2048 : 1024;
            foreach (var (ad2, en, bicim) in new[] { ("iPhone", renk ? 2048 : 1024, renk ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4), ("Android", renk ? 2048 : 1024, renk ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_4x4), ("WebGL", 1024, renk ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5) })
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = ad2, overridden = true, maxTextureSize = en, format = bicim, compressionQuality = 60, crunchedCompression = false });
        }
    }
}
