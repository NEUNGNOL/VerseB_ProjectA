using UnityEditor;
using UnityEngine;

namespace Gacha.EditorTools
{
    /// <summary>
    /// Gacha/Art 아래 그림은 들여올 때 자동으로 UI용 Sprite로 설정한다.
    /// ui_round.png는 모서리가 늘어나지 않도록 9-slice 테두리를 넣는다.
    /// </summary>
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

            if (assetPath == GachaUiArtGenerator.RoundPath)
            {
                float b = GachaUiArtGenerator.RoundRadius;
                importer.spriteBorder = new Vector4(b, b, b, b);
                importer.filterMode = FilterMode.Bilinear;
            }
        }
    }
}
