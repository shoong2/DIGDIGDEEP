using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// UI 임시 그림을 PNG로 만든다. 파일이 이미 있으면 건드리지 않는다:
    /// 같은 이름의 PNG로 덮어쓰면 씬을 다시 만들지 않아도 그림이 바뀐다 (.meta의 9-slice 여백은 유지).
    ///
    /// 틀 그림(Art/UI)은 흰 바탕 + 진한 외곽선 + 아래쪽 음영이라 Image.color로 물들여 여러 색으로 쓴다.
    /// 아이콘(Art/UI/Icons)은 색이 들어간 그림이라 물들이지 않는다.
    /// </summary>
    public static class UiArtBuilder
    {
        public const string Folder = "Assets/_Project/Art/UI";
        public const string IconFolder = Folder + "/Icons";

        static readonly Color Line = new Color32(0x3A, 0x2A, 0x1E, 255);
        static readonly Color Shade = new Color(0.74f, 0.74f, 0.74f, 1f);

        /// 틀 그림 이름과 9-slice 여백 (왼, 아래, 오른, 위 · 픽셀)
        public const string Box = "ui_box";         // 버튼·카드·탭: 외곽선 + 아래 음영
        public const string Flat = "ui_flat";       // 알약·칸·줄: 외곽선만
        public const string Inset = "ui_inset";     // 안쪽으로 파인 칸 (가격표, 빈 칸): 외곽선 없음
        public const string Sheet = "ui_sheet";     // 아래 시트: 위 모서리만 둥글다
        public const string Circle = "ui_circle";   // 동그란 버튼·노드
        public const string Stripe = "ui_stripe";   // 배너 사선 무늬 (반복)

        public static readonly string[] Icons =
        {
            "icon_gold", "icon_gem", "icon_stone", "icon_tool", "icon_rebirth", "icon_auto",
            "icon_sound", "icon_miner", "icon_bedrock",
            "icon_power", "icon_swing", "icon_money", "icon_close",
        };

        public static Sprite Load(string name)
        {
            if (IsPixelIcon(name)) return LoadPixelIcon(name);
            string path = (name.StartsWith("icon_") ? IconFolder : Folder) + "/" + name + ".png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new InvalidOperationException("UI 그림이 없습니다: " + path);
            return s;
        }

        /// 빠진 그림만 만든다
        public static void Ensure()
        {
            Directory.CreateDirectory(IconFolder);

            Make(Box, 128, 128, new Vector4(44, 54, 44, 44), (x, y) =>
                RoundBox(x, y, 64, 64, 64, 64, 38), outline: 7, shadeBelow: 18);
            Make(Flat, 128, 128, new Vector4(42, 42, 42, 42), (x, y) =>
                RoundBox(x, y, 64, 64, 64, 64, 38), outline: 6, shadeBelow: 0);
            Make(Inset, 128, 128, new Vector4(40, 40, 40, 40), (x, y) =>
                RoundBox(x, y, 64, 64, 64, 64, 36), outline: 0, shadeBelow: 0, shadeAbove: 12);
            Make(Sheet, 128, 128, new Vector4(60, 4, 60, 60), (x, y) =>
                RoundBox(x, y, 64, 0, 64, 128, 52), outline: 7, shadeBelow: 0);
            Make(Circle, 128, 128, Vector4.zero, (x, y) =>
                RoundBox(x, y, 64, 64, 64, 64, 64), outline: 8, shadeBelow: 16);
            MakeStripe();

            Icon("icon_gold", 0xFFC531, (x, y) => RoundBox(x, y, 64, 64, 54, 54, 54));
            Icon("icon_gem", 0x4FC9F5, (x, y) => Diamond(x, y, 64, 64, 58, 52));
            Icon("icon_stone", 0xC07BF0, (x, y) => Hexagon(x, y, 64, 64, 54));
            Icon("icon_tool", 0x7FB2FF, (x, y) => RoundBox(x, y, 64, 64, 50, 50, 14));
            Icon("icon_rebirth", 0xD58AF5, (x, y) => Math.Max(RoundBox(x, y, 64, 64, 54, 54, 54), -RoundBox(x, y, 64, 64, 24, 24, 24)));
            Icon("icon_auto", 0xFF7A6B, (x, y) => RoundBox(x, y, 64, 64, 50, 50, 26));
            Icon("icon_sound", 0xF2F2F2, (x, y) => RoundBox(x, y, 64, 64, 44, 44, 12));
            Icon("icon_miner", 0xFFB347, (x, y) => RoundBox(x, y, 64, 64, 54, 54, 54));
            Icon("icon_bedrock", 0x6E6A78, (x, y) => RoundBox(x, y, 64, 64, 54, 50, 12));
            Icon("icon_power", 0xFF5A4A, (x, y) => Diamond(x, y, 64, 64, 54, 54));
            Icon("icon_swing", 0x7FD7FF, (x, y) => RoundBox(x, y, 64, 64, 22, 56, 10));
            Icon("icon_money", 0x6CCB5F, (x, y) => RoundBox(x, y, 64, 64, 56, 36, 10));
            Icon("icon_close", 0xFFFFFF, (x, y) => Cross(x, y));
            EnsurePixelTints();
            ShrinkLargeIcons();
        }

        /// 크게 늘려 저장된 아이콘(fire.png는 2048px)은 아이콘 크기에 맞게 가져온다 - 메모리 낭비 방지
        static void ShrinkLargeIcons()
        {
            const int Max = 256;
            foreach (var icon in PixelIcons.Values)
            {
                var imp = AssetImporter.GetAtPath($"{PixelSource}/icons/{icon}.png") as TextureImporter;
                if (imp == null || imp.maxTextureSize <= Max) continue;
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);
                if (Mathf.Max(w, h) <= Max) continue;
                imp.maxTextureSize = Max;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }

        // ─────────────────────────── 픽셀 나무 스킨 (Pixel UI Free) ───────────────────────────

        /// 픽셀 아트 원본 (Asset Store 'Pixel UI Free'). 16px 남짓한 그림이라 크게 늘려 쓴다
        public const string PixelSource = "Assets/PixelUIFree/Sprites";
        public const string PixelFolder = Folder + "/Pixel";
        /// 그림 1픽셀이 캔버스(1080 기준)에서 차지하는 크기. 9-slice 배율은 이 값의 역수를 곱한다
        public const float PixelSize = 6f;

        /// 틀 역할 → 나무 테마 그림
        static readonly System.Collections.Generic.Dictionary<string, string> WoodFrames = new()
        {
            { Box, "button_normal" }, { Flat, "panel" }, { Inset, "panel_inset" },
            { Sheet, "window" }, { Circle, "button_normal" },
        };

        /// 임시 아이콘 중 픽셀 아이콘으로 바꾼 것 (나머지는 아직 임시 그림)
        static readonly System.Collections.Generic.Dictionary<string, string> PixelIcons = new()
        {
            { "icon_gold", "coin" }, { "icon_gem", "gem" }, { "icon_close", "cross" }, { "icon_money", "bag" },
            { "icon_power", "fire" }, { "icon_swing", "sword" }, { "icon_rebirth", "star" },
            { "icon_miner", "user" }, { "icon_auto", "play" },
        };

        public static bool IsPixelIcon(string icon) => PixelIcons.ContainsKey(icon);

        /// 틀 그림. tint = false면 나무 색 그대로 (흰색으로 그린다), true면 흑백으로 바꾼 나무 그림이라
        /// Image.color로 물들여 초록 버튼·등급 색 칸 같은 의미 있는 색을 낸다. 배너 무늬는 원래 그림
        public static Sprite Frame(string role, bool tint)
        {
            if (!WoodFrames.TryGetValue(role, out var wood)) return Load(role);
            string path = tint ? $"{PixelFolder}/{wood}_tint.png" : $"{PixelSource}/themes/wood/{wood}.png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new InvalidOperationException("UI 그림이 없습니다: " + path);
            return s;
        }

        static Sprite LoadPixelIcon(string icon)
        {
            string path = $"{PixelSource}/icons/{PixelIcons[icon]}.png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) throw new InvalidOperationException("UI 그림이 없습니다: " + path);
            return s;
        }

        /// 나무 그림을 밝기만 남긴 흑백으로 (가장 밝은 픽셀이 흰색). 외곽선·음영은 그대로 어둡게 남아 물들여도 입체감이 산다
        static void EnsurePixelTints()
        {
            Directory.CreateDirectory(PixelFolder);
            foreach (var wood in new System.Collections.Generic.HashSet<string>(WoodFrames.Values))
            {
                string src = $"{PixelSource}/themes/wood/{wood}.png";
                string dst = $"{PixelFolder}/{wood}_tint.png";
                if (File.Exists(dst)) continue;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(src));
                var px = tex.GetPixels();
                float max = 0.001f;
                foreach (var c in px) if (c.a > 0.5f) max = Mathf.Max(max, c.grayscale);
                for (int i = 0; i < px.Length; i++)
                {
                    float g = Mathf.Clamp01(px[i].grayscale / max);
                    px[i] = new Color(g, g, g, px[i].a);
                }
                tex.SetPixels(px);
                File.WriteAllBytes(dst, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);

                var srcImp = (TextureImporter)AssetImporter.GetAtPath(src);
                AssetDatabase.ImportAsset(dst);
                var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = srcImp.spritePixelsPerUnit;
                imp.spriteBorder = srcImp.spriteBorder;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }

        // ─────────────────────────── 그리기 ───────────────────────────

        /// 픽셀 중심에서 도형까지의 부호 있는 거리 (안쪽이 음수)
        delegate float Sdf(float x, float y);

        static void Make(string name, int w, int h, Vector4 border, Sdf sdf, int outline, int shadeBelow, int shadeAbove = 0)
        {
            string path = $"{Folder}/{name}.png";
            if (File.Exists(path)) return;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = sdf(x + 0.5f, y + 0.5f);
                float alpha = Mathf.Clamp01(0.5f - d);
                Color fill = Color.white;
                // 아래 음영: 도형 바닥에서 shadeBelow 픽셀 / 위 음영: 꼭대기에서 shadeAbove 픽셀 (파인 칸)
                if (shadeBelow > 0 && sdf(x + 0.5f, y + 0.5f - shadeBelow) > 0f) fill = Shade;
                if (shadeAbove > 0 && sdf(x + 0.5f, y + 0.5f + shadeAbove) > 0f) fill = Shade;
                float inner = outline > 0 ? Mathf.Clamp01(-d - outline + 0.5f) : 1f;
                Color c = Color.Lerp(Line, fill, inner);
                c.a = alpha;
                px[y * w + x] = c;
            }
            Save(path, w, h, px, border, wrap: false);
        }

        static void Icon(string name, int rgb, Sdf sdf)
        {
            string path = $"{IconFolder}/{name}.png";
            if (File.Exists(path)) return;
            const int S = 128;
            Color body = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = sdf(x + 0.5f, y + 0.5f);
                Color fill = sdf(x + 0.5f, y + 0.5f - 12f) > 0f ? body * 0.8f : body;   // 아래쪽 음영
                float inner = Mathf.Clamp01(-d - 7f + 0.5f);
                Color c = Color.Lerp(Line, fill, inner);
                c.a = Mathf.Clamp01(0.5f - d);
                px[y * S + x] = c;
            }
            Save(path, S, S, px, Vector4.zero, wrap: false);
        }

        static void MakeStripe()
        {
            string path = $"{Folder}/{Stripe}.png";
            if (File.Exists(path)) return;
            const int S = 64;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float t = Mathf.Repeat(x + y, 32f);
                float a = Mathf.Clamp01(Mathf.Min(t - 0.5f, 16.5f - t)) ;   // 16픽셀 줄, 16픽셀 틈
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
            Save(path, S, S, px, Vector4.zero, wrap: true);
        }

        static void Save(string path, int w, int h, Color[] px, Vector4 border, bool wrap)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 100;
            imp.spriteBorder = border;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = wrap ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            if (wrap)
            {
                // 반복(Tiled) 이미지는 꽉 찬 사각형 메시여야 한다
                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(settings);
            }
            imp.SaveAndReimport();
        }

        // ─────────────────────────── 도형 ───────────────────────────

        /// 중심 (cx, cy), 반폭 (hw, hh), 모서리 반지름 r
        static float RoundBox(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            r = Mathf.Min(r, Mathf.Min(hw, hh));
            float qx = Mathf.Abs(x - cx) - hw + r, qy = Mathf.Abs(y - cy) - hh + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Diamond(float x, float y, float cx, float cy, float hw, float hh)
            => (Mathf.Abs(x - cx) / hw + Mathf.Abs(y - cy) / hh - 1f) * Mathf.Min(hw, hh) * 0.7f;

        static float Hexagon(float x, float y, float cx, float cy, float r)
        {
            float px = Mathf.Abs(x - cx), py = Mathf.Abs(y - cy);
            return Mathf.Max(px * 0.866f + py * 0.5f, py) - r * 0.866f;
        }

        static float Cross(float x, float y)
        {
            float u = (x - 64f + y - 64f) * 0.7071f, v = (x - 64f - y + 64f) * 0.7071f;
            float a = RoundBox(u, v, 0, 0, 50, 14, 10), b = RoundBox(u, v, 0, 0, 14, 50, 10);
            return Mathf.Min(a, b);
        }
    }
}
