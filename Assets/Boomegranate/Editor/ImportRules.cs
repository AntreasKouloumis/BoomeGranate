using UnityEditor;
using UnityEngine;

namespace Boomegranate
{
    /// <summary>Import options for the game's own pictures and sounds.</summary>
    sealed class ImportRules : AssetPostprocessor
    {
        const string Root = "Assets/Boomegranate/Resources/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            t.mipmapEnabled = false;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var a = (AudioImporter)assetImporter;
            var s = a.defaultSampleSettings;
            // Decoded in memory at load, so the first tick and the explosion start without delay.
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
            a.defaultSampleSettings = s;
        }
    }
}
