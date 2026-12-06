using UnityEditor;
using UnityEngine;

namespace InnerAbyss2D.EditorTools
{
    /// <summary>
    /// Import settings for the redesigned ending keyframes (Resources/Cinematics/Finales, Codex 2026-12-06): full
    /// resolution (1672 px wide, never downscaled), BC7 high quality so the ink hatching does not block up, no mipmaps
    /// (they are always shown about screen size), bilinear, clamped, no alpha. Loaded on demand by FinalEnding2D.
    /// </summary>
    public sealed class EndingPlateImportRules : AssetPostprocessor
    {
        public const string Folder = "Assets/_InnerAbyss2D/Resources/Cinematics/Finales/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            bool crop = assetPath.Contains("/Crops/");          // close-ups: a soft elliptical alpha edge
            importer.alphaSource = crop ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = crop;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 2048;
            importer.isReadable = false;
        }
    }
}
