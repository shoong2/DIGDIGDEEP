using UnityEditor;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// 블록 그림(80×80 픽셀아트)을 넣기만 하면 맞는 설정으로 가져오게 한다.
    /// 1유닛 = 1칸이 되도록 PPU = 80, 픽셀이 뭉개지지 않게 Point 필터·무압축.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string Folder = "Assets/_Project/Art/Blocks/";
        const int PixelsPerCell = 80;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = PixelsPerCell;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
