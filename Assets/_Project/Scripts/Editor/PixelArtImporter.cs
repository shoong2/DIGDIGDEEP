using UnityEditor;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// 블록 그림(정사각 픽셀아트, 16·32·64px 등)을 넣기만 하면 맞는 설정으로 가져오게 한다.
    /// 1유닛 = 1칸이 되도록 PPU = 그림 가로 크기, 픽셀이 뭉개지지 않게 Point 필터·무압축.
    /// </summary>
    public class PixelArtImporter : AssetPostprocessor
    {
        const string Folder = "Assets/_Project/Art/Blocks/";
        const int PixelsPerCell = 64;
        // 광부 파츠(헬멧)는 SPUM 캐릭터와 같은 32ppu. 도구 그림(약 30×40px)은 그대로 두면 캐릭터 키만 해서
        // 48ppu로 조금 줄인다. 도구는 캔버스 높이의 22.5% 지점(손잡이)을 회전 중심으로 한다 - 그림을 그렇게 맞춰 둔다
        const string MinerFolder = "Assets/_Project/Art/Miner/";
        const int MinerPixelsPerUnit = 32;
        const int ToolPixelsPerUnit = 48;
        static readonly Vector2 ToolGrip = new Vector2(0.5f, 0.225f);

        /// 그림 가로 픽셀 수. 처음 가져올 때는 아직 모르므로 기본값을 쓰고 OnPostprocessTexture에서 고친다
        void OnPostprocessTexture(Texture2D texture)
        {
            if (!assetPath.StartsWith(Folder)) return;
            var ti = (TextureImporter)assetImporter;
            if (texture.width > 0 && !Mathf.Approximately(ti.spritePixelsPerUnit, texture.width))
            {
                ti.spritePixelsPerUnit = texture.width;
                EditorApplication.delayCall += () => ti.SaveAndReimport();
            }
        }

        void OnPreprocessTexture()
        {
            bool block = assetPath.StartsWith(Folder);
            bool miner = assetPath.StartsWith(MinerFolder);
            if (!block && !miner) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            if (!block) ti.spritePixelsPerUnit = System.IO.Path.GetFileName(assetPath).StartsWith("helmet") ? MinerPixelsPerUnit : ToolPixelsPerUnit;
            else if (ti.spritePixelsPerUnit <= 0 || ti.spritePixelsPerUnit == 100f) ti.spritePixelsPerUnit = PixelsPerCell;   // 새 파일. 실제 크기는 OnPostprocessTexture가 맞춘다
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
