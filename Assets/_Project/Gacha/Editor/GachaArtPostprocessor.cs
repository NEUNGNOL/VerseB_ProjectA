using UnityEditor;

namespace Gacha.EditorTools
{
    /// <summary>Gacha/Art 아래 그림은 들여올 때 자동으로 UI용 Sprite로 설정한다.</summary>
    public class GachaArtPostprocessor : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/_Project/Gacha/Art/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtRoot)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 512;
        }
    }
}
