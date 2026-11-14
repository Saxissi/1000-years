using UnityEditor;
using UnityEngine;

/// <summary>Photo-based material textures in Resources/PBR: right colour space and tiling settings.</summary>
public class TextureImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Resources/PBR/")) return;
        var t = (TextureImporter)assetImporter;
        t.mipmapEnabled = true;
        t.wrapMode = TextureWrapMode.Repeat;
        t.anisoLevel = 8;
        if (assetPath.Contains("_Normal")) t.textureType = TextureImporterType.NormalMap;
        else if (assetPath.Contains("_Mask") || assetPath.Contains("_Occ")) t.sRGBTexture = false;
        // road photo textures are read pixel by pixel when the game paints its lane markings
        if (assetPath.Contains("/R_")) { t.isReadable = true; t.textureCompression = TextureImporterCompression.Uncompressed; }
        // tree foliage cards: cut-out leaves that must not vanish in the distance as mipmaps shrink
        if (assetPath.Contains("/F_Broadleaf") || assetPath.Contains("/F_Conifer"))
        {
            t.alphaIsTransparency = true;
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = 0.42f;
        }
    }
}
