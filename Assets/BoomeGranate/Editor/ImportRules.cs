using UnityEditor;
using UnityEngine;

namespace BoomeGranate
{
    /// <summary>Import options for the game's own pictures and sounds.</summary>
    sealed class ImportRules : AssetPostprocessor
    {
        const string Root = "Assets/BoomeGranate/Resources/";

        /// <summary>A higher number makes Unity import the files again after a change here.</summary>
        public override uint GetVersion() { return 1; }

        void OnPreprocessTexture()
        {
            bool icon = assetPath.StartsWith("Assets/BoomeGranate/Icon/");
            if (!icon && !assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            // The back of a card is the only picture that is seen at an angle.
            t.mipmapEnabled = assetPath.EndsWith("/cardBack.png");
            t.anisoLevel = t.mipmapEnabled ? 4 : 1;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = icon ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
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
