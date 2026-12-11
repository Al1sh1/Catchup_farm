using UnityEditor;
using UnityEngine;

/// <summary>Pixel-art import settings for everything in Assets/Sprites: 16 pixels = 1 world unit, no filtering.</summary>
public class SpriteImportSettings : AssetPostprocessor
{
    public const float PPU = 16f;

    // bump when the rules change so Unity re-imports the sprites
    public override uint GetVersion() { return 6; }

    static bool FeetPivot(string n)
    {
        return n.StartsWith("player") || n == "enemy" || n.StartsWith("fox") || n.StartsWith("wolf") ||
               n.StartsWith("bear") || n.StartsWith("bug") || n == "chick" || n == "doll" ||
               n == "turrel1" || n == "turrel2" || n == "turrel3" ||                // turret bases (16 x 32)
               n == "seedingauto" || n == "wateringauto" || n == "allinone" ||      // automation devices (16 x 32)
               n.StartsWith("wheat") && n.Length == 6 ||   // wheat1..4 (not wheat.png / wheat_seed)
               n.StartsWith("tomato") && n.Length == 7 ||  // tomato1..5 (not tomato.png)
               n.StartsWith("corn") && n.Length == 5;      // corn1..4  (not corn.png / corn_seed)
    }

    // pixel fonts (Assets/Fonts): no smoothing, so the letters are made of clean pixels
    void OnPreprocessAsset()
    {
        if (!assetPath.StartsWith("Assets/Fonts/")) return;
        var fi = assetImporter as TrueTypeFontImporter;
        if (fi == null) return;
        fi.fontRenderingMode = FontRenderingMode.HintedRaster;
        fi.fontTextureCase = FontTextureCase.Dynamic;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/")) return;

        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = PPU;
        ti.filterMode = FilterMode.Point;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;

        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLower();
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)(FeetPivot(n) ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        ti.SetTextureSettings(s);
    }
}
