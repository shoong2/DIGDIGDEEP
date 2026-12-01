using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 큰 암반 한 덩어리. 칸으로 나누지 않고 가로 전체를 한 장으로 그린다 (1655M BossView 아이디어).
    /// 판정은 1행·공유 체력 그대로이고, 이 컴포넌트는 그리기만 한다.
    /// </summary>
    public class BedrockView : MonoBehaviour
    {
        const float FlashTime = 0.08f;
        const float PunchScale = 0.96f;
        const float RecoverSpeed = 14f;
        const float BarHeight = 0.12f;
        const float BarY = -0.36f;
        const int Order = 4;

        static readonly Color Rock = new Color32(0x4B, 0x4B, 0x52, 255);
        static readonly Color Brick = new Color32(0x6A, 0x6A, 0x73, 255);
        static readonly Color Edge = new Color32(0x2F, 0x2F, 0x35, 255);
        static readonly Color BarBack = new Color(0f, 0f, 0f, 0.45f);
        static readonly Color BarFill = new Color32(0xFF, 0x6B, 0x4A, 255);

        SpriteRenderer _body;
        Transform _fill;
        TextMeshPro _label;
        float _width, _flash;
        bool _animating;

        public int Depth { get; private set; } = -1;

        public static BedrockView Create(Transform parent, int cols, TMP_FontAsset font)
        {
            var go = new GameObject("Bedrock");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<BedrockView>();
            v._width = cols;

            // 바닥에 어두운 테두리, 그 위 본체, 표면 돌무늬
            Part(go.transform, Edge, 0f, 0f, cols, 1f, Order);
            v._body = Part(go.transform, Rock, 0f, 0.03f, cols - 0.08f, 0.9f, Order + 1);
            for (int k = 0; k < 6; k++)
                Part(go.transform, Brick, -cols * 0.5f + 0.75f + k * (cols - 1.2f) / 5f, 0.28f, 0.6f, 0.15f, Order + 2);

            Part(go.transform, BarBack, 0f, BarY, cols - 1.2f, BarHeight, Order + 2);
            var fill = Part(go.transform, BarFill, 0f, BarY, cols - 1.2f, BarHeight, Order + 3);
            v._fill = fill.transform;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            v._label = labelGo.AddComponent<TextMeshPro>();
            if (font != null) v._label.font = font;
            v._label.fontSize = 3f;
            v._label.alignment = TextAlignmentOptions.Center;
            v._label.color = Color.white;
            v._label.rectTransform.sizeDelta = new Vector2(cols, 0.6f);
            v._label.sortingOrder = Order + 4;

            go.SetActive(false);
            return v;
        }

        static SpriteRenderer Part(Transform parent, Color color, float x, float y, float w, float h, int order)
        {
            var go = new GameObject("Part");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSprites.Square;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// 행 depth의 자리에 띄운다. 중심은 블록 중심과 같은 높이.
        public void Show(int depth, Vector3 center, float hpRatio)
        {
            Depth = depth;
            transform.position = center;
            transform.localScale = Vector3.one;
            _label.text = depth + "m 암반";
            _body.color = Rock;
            _animating = false;
            SetHp(hpRatio);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Depth = -1;
            gameObject.SetActive(false);
        }

        public void SetHp(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            float full = _width - 1.2f;
            _fill.localScale = new Vector3(full * ratio, BarHeight, 1f);
            _fill.localPosition = new Vector3(-full * (1f - ratio) * 0.5f, BarY, 0f);
        }

        public void PlayHit()
        {
            _body.color = Color.white;
            _flash = FlashTime;
            transform.localScale = new Vector3(1f, PunchScale, 1f);
            _animating = true;
        }

        void Update()
        {
            if (!_animating) return;
            _flash -= Time.deltaTime;
            if (_flash <= 0f) _body.color = Rock;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, RecoverSpeed * Time.deltaTime);
            if (_flash <= 0f && Mathf.Abs(transform.localScale.y - 1f) < 0.001f)
            {
                transform.localScale = Vector3.one;
                _animating = false;
            }
        }
    }
}
