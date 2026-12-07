using UnityEditor;
using UnityEngine;

public class PurrscanBrandImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if(!assetPath.StartsWith("Assets/Resources/Brand/"))return;
        var importer=(TextureImporter)assetImporter;
        importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;
        importer.filterMode=FilterMode.Bilinear;importer.isReadable=false;importer.maxTextureSize=assetPath.EndsWith("logo.png")?1024:4096;
        if(assetPath.EndsWith("logo.png"))importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency=assetPath.EndsWith("logo.png");
    }
}
