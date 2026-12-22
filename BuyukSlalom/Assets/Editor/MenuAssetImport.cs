using UnityEditor;
using UnityEngine;

namespace BuyukSlalom.EditorTools
{
    /// <summary>
    /// Menü varlıklarının içe aktarma ayarları:
    /// - Resources/MenuArka: tam ekran arka plan görselleri (2048 px, mip yok, yüksek kaliteli sıkıştırma, kenar tekrarı yok).
    /// - Resources/MenuMuzik: menü müzikleri (akışla çalınır: belleğe tamamen yüklenmez; Vorbis).
    /// Bu klasörlere dosya bırakmak yeterli; menü onları adıyla bulur.
    /// </summary>
    public class MenuAssetImport : AssetPostprocessor
    {
        const string ArtDir = "Assets/Resources/MenuArka/";
        const string MusicDir = "Assets/Resources/MenuMuzik/";

        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtDir)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.sRGBTexture = true;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicDir)) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            s.preloadAudioData = false;
            ai.defaultSampleSettings = s;
            ai.loadInBackground = true;
            ai.forceToMono = false;
        }
    }
}
