using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 화면에 보이는 동안에만 존재하는 블록 하나 (1655M CellView를 고쳐 씀).
    /// 물리를 쓰지 않는다. Update는 피격 연출 중에만 일을 하고 끝나면 멈춘다.
    /// 자식 오브젝트는 <see cref="Create"/>가 코드로 만든다 - 프리팹 없이 풀링한다.
    /// </summary>
    public class BlockView : MonoBehaviour
    {
        const float PunchScale = 0.86f;
        const float RecoverSpeed = 16f;
        const float FlashTime = 0.08f;
        const float BarWidth = 0.76f;
        const float BarHeight = 0.08f;
        const float BarY = 0.40f;   // 블록 윗부분

        static readonly Color EdgeColor = new Color(0f, 0f, 0f, 0.28f);
        static readonly Color FlashColor = new Color(1f, 1f, 1f, 0.6f);
        static readonly Color BarBack = new Color(0f, 0f, 0f, 0.4f);
        static readonly Color BarFill = new Color32(0xFF, 0xD2, 0x5A, 255);

        // 풀이 Instantiate로 복제할 때 자식 참조가 따라오려면 직렬화 필드여야 한다
        [SerializeField] SpriteRenderer _body, _flashFx, _barBack, _barFill;
        float _flash;
        bool _animating;

        public int Depth { get; private set; }
        public int Col { get; private set; }

        /// 풀이 복제할 원본. 비활성 상태로 만들어진다.
        public static BlockView Create(Transform parent)
        {
            var go = new GameObject("Block");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<BlockView>();

            v._body = go.AddComponent<SpriteRenderer>();
            v._body.sprite = RuntimeSprites.Block;
            v._body.sortingOrder = 0;

            Child(go.transform, "Edge", RuntimeSprites.BlockEdge, 1, Vector3.zero, Vector3.one).color = EdgeColor;
            // 그림 위를 흰색으로 덮어 번쩍인다 (그림에 흰색을 곱하면 원래 그림 그대로라 번쩍이지 않는다)
            v._flashFx = Child(go.transform, "Flash", RuntimeSprites.Square, 2, Vector3.zero, Vector3.one);
            v._flashFx.color = FlashColor;
            v._flashFx.enabled = false;
            v._barBack = Child(go.transform, "BarBack", RuntimeSprites.Square, 3,
                new Vector3(0f, BarY, 0f), new Vector3(BarWidth, BarHeight, 1f));
            v._barFill = Child(go.transform, "BarFill", RuntimeSprites.Square, 4,
                new Vector3(0f, BarY, 0f), new Vector3(BarWidth, BarHeight, 1f));
            v._barBack.color = BarBack;
            v._barFill.color = BarFill;
            return v;
        }

        static SpriteRenderer Child(Transform parent, string name, Sprite sprite, int order, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <param name="sprite">블록 그림 (광석이면 광석 그림)</param>
        /// <param name="tint">지층 물들임 × 깊이 어둡기</param>
        public void Bind(int depth, int col, Vector3 position, Sprite sprite, Color tint)
        {
            Depth = depth;
            Col = col;
            transform.position = position;
            transform.localScale = Vector3.one;
            _body.sprite = sprite;
            _body.color = tint;
            _flashFx.enabled = false;
            _flash = 0f;
            _animating = false;
            SetBar(1f, false);
            gameObject.SetActive(true);
        }

        /// 지층 깊은 곳을 어둡게 할 때 바뀐 색을 다시 칠한다.
        public void SetColor(Color tint)
        {
            _body.color = tint;
        }

        public void SetBar(float ratio, bool visible)
        {
            bool show = visible && ratio < 1f;
            _barBack.enabled = show;
            _barFill.enabled = show;
            if (!show) return;

            ratio = Mathf.Clamp01(ratio);
            Transform t = _barFill.transform;
            t.localScale = new Vector3(BarWidth * ratio, BarHeight, 1f);
            t.localPosition = new Vector3(-BarWidth * (1f - ratio) * 0.5f, BarY, 0f);   // 왼쪽 정렬
        }

        public void PlayHit()
        {
            _flashFx.enabled = true;   // 번쩍
            _flash = FlashTime;
            transform.localScale = Vector3.one * PunchScale;
            _animating = true;
        }

        public void Hide()
        {
            _animating = false;
            _flashFx.enabled = false;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!_animating) return;

            float dt = Time.deltaTime;
            _flash -= dt;
            if (_flash <= 0f) _flashFx.enabled = false;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, RecoverSpeed * dt);

            if (_flash <= 0f && (transform.localScale - Vector3.one).sqrMagnitude < 0.0001f)
            {
                transform.localScale = Vector3.one;
                _animating = false;
            }
        }
    }
}
