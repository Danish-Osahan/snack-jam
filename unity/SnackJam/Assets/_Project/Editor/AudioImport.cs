using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps recorded audio small: music streams from disk as mono Vorbis (about 0.6 MB a minute), short effects load
/// as mono ADPCM so they play instantly.
/// </summary>
public sealed class AudioImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.Contains("/Resources/Audio/")) return;
        var ai = (AudioImporter)assetImporter;
        var music = System.IO.Path.GetFileName(assetPath).StartsWith("music");
        ai.forceToMono = true;
        var s = ai.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.4f;
        ai.defaultSampleSettings = s;
    }
}
