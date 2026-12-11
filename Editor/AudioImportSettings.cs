using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the sounds in Assets/Resources/Audio:
///   SFX   - short: decompressed on load (no delay when played), ADPCM, mono
///   Music - long: streamed from disk, Vorbis
/// </summary>
public class AudioImportSettings : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        string p = assetPath.Replace('\\', '/');
        if (!p.Contains("/Audio/")) return;
        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        if (p.Contains("/Music/"))
        {
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
        }
        else
        {
            imp.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
        }
        imp.defaultSampleSettings = s;
    }
}
