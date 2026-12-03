using UnityEditor;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// 블록 그림(64×64 픽셀아트)을 넣기만 하면 맞는 설정으로 가져오게 한다.
    /// 1유닛 = 1칸이 되도록 PPU = 64, 픽셀이 뭉개지지 않게 Point 필터·무압축.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string Folder = "Assets/_Project/Art/Blocks/";
        const int PixelsPerCell = 64;
        // 광부 파츠는 SPUM 캐릭터와 같은 32ppu. 도구는 손잡이(아래에서 4.5px)를 회전 중심으로 한다.
        const string MinerFolder = "Assets/_Project/Art/Miner/";
        const int MinerPixelsPerUnit = 32;
        static readonly Vector2 ToolGrip = new Vector2(0.5f, 0.225f);

        void OnPreprocessTexture()
        {
            bool block = assetPath.StartsWith(Folder);
            bool miner = assetPath.StartsWith(MinerFolder);
            if (!block && !miner) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = block ? PixelsPerCell : MinerPixelsPerUnit;
            if (miner)
            {
                var settings = new TextureImporterSettings();
                ti.ReadTextureSettings(settings);
                bool tool = !System.IO.Path.GetFileName(assetPath).StartsWith("helmet");
                settings.spriteAlignment = (int)(tool ? SpriteAlignment.Custom : SpriteAlignment.Center);
                settings.spritePivot = tool ? ToolGrip : new Vector2(0.5f, 0.5f);
                ti.SetTextureSettings(settings);
            }
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
