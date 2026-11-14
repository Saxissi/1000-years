using UnityEditor;
using UnityEngine;

/// <summary>Background music streams from disk instead of loading whole into memory.</summary>
public class AudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Music/")) return;
        var imp = (AudioImporter)assetImporter;
        var s = new AudioImporterSampleSettings
        {
            loadType = AudioClipLoadType.Streaming,
            compressionFormat = AudioCompressionFormat.Vorbis,
            quality = 0.5f,
            sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate
        };
        imp.defaultSampleSettings = s;
    }
}
