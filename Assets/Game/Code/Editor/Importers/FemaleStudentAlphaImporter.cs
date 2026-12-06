using UnityEditor;
using UnityEngine;

// Generated soft alpha is not part of the pixel silhouette. Gameplay already clips
// it at .86; bake that same cutout into the imported texture so IMGUI previews agree.
public sealed class FemaleStudentAlphaImporter : AssetPostprocessor
{
    public const string SourcePath="Assets/Game/Content/Characters/Player/Art/ModularRigV3/FemaleStudent.png";
    public const int OpaqueThreshold=220; // ceil(.86 * 255), matching ModularStudentCutout.
    public override uint GetVersion()=>1;
    private void OnPreprocessTexture()
    {
        if(assetPath!=SourcePath)return;
        var importer=(TextureImporter)assetImporter;
        importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;
    }
    private void OnPostprocessTexture(Texture2D texture)
    {
        if(assetPath!=SourcePath)return;
        var pixels=texture.GetPixels32();
        for(int i=0;i<pixels.Length;i++)pixels[i].a=(byte)(pixels[i].a>=OpaqueThreshold?255:0);
        texture.SetPixels32(pixels);texture.Apply(false,false);
    }
}
