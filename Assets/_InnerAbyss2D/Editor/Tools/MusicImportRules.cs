using UnityEditor;
using UnityEngine;

namespace InnerAbyss2D.EditorTools
{
    /// <summary>
    /// Import settings for the long music tracks under Assets/_InnerAbyss2D/Resources/Audio/Music (MusicDirector2D):
    /// streamed from disk (a 2–8 minute track is never fully decoded into memory), Vorbis, stereo, loaded in the
    /// background so a context change never stalls a frame. Sound effects and other audio are untouched.
    /// </summary>
    public sealed class MusicImportRules : AssetPostprocessor
    {
        public const string Folder = "Assets/_InnerAbyss2D/Resources/Audio/Music/";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            importer.ambisonic = false;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .6f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
