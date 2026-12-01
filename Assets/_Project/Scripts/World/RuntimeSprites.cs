using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 그림 리소스가 생기기 전까지 쓰는 단순한 도형 스프라이트. 처음 쓸 때 한 번만 만든다.
    /// 모두 흰색이라 SpriteRenderer.color로 물들여 쓴다. 크기는 1유닛 = 1칸.
    /// </summary>
    public static class RuntimeSprites
    {
        const int Size = 64;

        static Sprite _square, _block, _blockEdge, _circle, _oreDots, _triangle, _ring;

        /// 위쪽을 향한 삼각형 (드릴 날)
        public static Sprite Triangle => _triangle ? _triangle : (_triangle = Make("Triangle", (x, y) =>
        {
            float py = (y + 0.5f) / Size, px = Mathf.Abs((x + 0.5f) / Size - 0.5f);
            return Mathf.Clamp01(((1f - py) * 0.5f - px) * Size + 0.5f);
        }));

        /// 테두리만 있는 원 (폭발 링). 두께는 반지름의 약 12%
        public static Sprite Ring => _ring ? _ring : (_ring = Make("Ring", (x, y) =>
            Mathf.Min(Disc(x, y, 0.5f, 0.5f, 0.5f), 1f - Disc(x, y, 0.5f, 0.5f, 0.44f))));

        public static Sprite Square => _square ? _square : (_square = Make("Square", (x, y) => 1f));

        /// 오른쪽·아래 가장자리가 살짝 어두운 블록 (프로토타입의 지층 음영)
        public static Sprite Block => _block ? _block : (_block = Make("Block", (x, y) =>
            x >= Size - 4 || y < 5 ? 0.82f : 1f));

        /// 블록 그림 위에 얹는 테두리 그림자 (오른쪽·아래는 진하게, 왼쪽·위는 옅게).
        /// 이음매 없는 그림이 같은 흙으로 이어져도 칸 경계가 읽힌다
        public static Sprite BlockEdge => _blockEdge ? _blockEdge : (_blockEdge = Make("BlockEdge", (x, y) =>
            x >= Size - 3 || y < 3 ? 1f : x < 2 || y >= Size - 2 ? 0.4f : 0f));

        public static Sprite Circle => _circle ? _circle : (_circle = Make("Circle", (x, y) =>
            Disc(x, y, 0.5f, 0.5f, 0.5f)));

        /// 광석 점 세 개. 프로토타입 좌표(위에서부터)를 그대로 옮겼다.
        public static Sprite OreDots => _oreDots ? _oreDots : (_oreDots = Make("OreDots", (x, y) =>
            Mathf.Max(Disc(x, y, 0.30f, 1f - 0.35f, 5f / 51f),
            Mathf.Max(Disc(x, y, 0.62f, 1f - 0.55f, 6f / 51f),
                      Disc(x, y, 0.40f, 1f - 0.70f, 4f / 51f)))));

        /// 0~1 좌표계의 원. 가장자리 1픽셀은 부드럽게.
        static float Disc(int x, int y, float cx, float cy, float r)
        {
            float px = (x + 0.5f) / Size, py = (y + 0.5f) / Size;
            float d = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            return Mathf.Clamp01((r - d) * Size + 0.5f);
        }

        /// value가 1이면 불투명한 흰색, 0~1 사이 값은 회색 음영 또는 가장자리 알파로 쓴다.
        static Sprite Make(string name, System.Func<int, int, float> value)
        {
            bool alpha = name != "Square" && name != "Block";
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float v = value(x, y);
                byte b = (byte)(255 * (alpha ? 1f : v));
                px[y * Size + x] = new Color32(b, b, b, (byte)(255 * (alpha ? v : 1f)));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            var sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = name;
            return sprite;
        }
    }
}
