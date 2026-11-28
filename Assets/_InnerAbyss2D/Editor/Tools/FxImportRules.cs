using UnityEditor;
using UnityEngine;

namespace InnerAbyss2D.EditorTools
{
    /// <summary>
    /// Import settings for the sound effects (Resources/Audio/Sfx, played by Sfx2D) and the effect sheets
    /// (Resources/Fx, played by Fx2D). Short effects are decompressed on load and mono (instant, cheap to start);
    /// the 5 s ambience beds stay compressed in memory. Effect sheets: no mipmaps, clamped, transparency kept.
    /// </summary>
    public sealed class FxImportRules : AssetPostprocessor
    {
        public const string SfxFolder = "Assets/_InnerAbyss2D/Resources/Audio/Sfx/";
        public const string FxFolder = "Assets/_InnerAbyss2D/Resources/Fx/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(SfxFolder)) return;
            var importer = (AudioImporter)assetImporter;
            bool bed = assetPath.Contains("/Environments/") || assetPath.Contains("computerNoise");
            importer.forceToMono = true;
            importer.loadInBackground = bed;
            var s = importer.defaultSampleSettings;
            s.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = .7f;
            s.preloadAudioData = !bed;
            importer.defaultSampleSettings = s;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(FxFolder)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = 1024;
        }
    }
}
