using UnityEditor;
using UnityEngine;

namespace SkyAges.Editor
{
    /// <summary>Gives every generated texture in Resources/Art sensible import settings automatically.</summary>
    public class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.maxTextureSize = 1024;
            ti.sRGBTexture = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
        }
    }
}
