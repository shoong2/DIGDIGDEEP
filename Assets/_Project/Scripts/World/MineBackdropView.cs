using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 파낸 갱도 뒤로 보이는 배경. 그림 여러 장을 위에서 아래로 번갈아(A, B, A, B…) 끝없이 이어 깐다.
    /// 블록보다 느리게 움직여(패럴랙스) 멀리 있는 벽처럼 보인다.
    /// 화면 전체를 덮는다: 시작할 때 0m 위도 갱도 벽이라 처음부터 땅속에서 시작한다. 아직 안 판 줄은 블록이 가린다.
    /// </summary>
    [DefaultExecutionOrder(100)]   // StrataView가 카메라를 옮긴 뒤에 따라간다
    public class MineBackdropView : MonoBehaviour
    {
        const int SortingOrder = -11;   // 블록·광부보다 뒤

        [SerializeField] Camera worldCamera;
        [Tooltip("위에서부터 번갈아 이어 깔 그림. 위·아래 끝이 서로 이어지게 다듬어 둔다")]
        [SerializeField] Sprite[] tiles;
        [Tooltip("그림 가로 = 이만큼 칸 (지층 가로 칸 수)")]
        [SerializeField] float width = 7f;
        [Tooltip("블록 대비 움직이는 비율. 1이면 블록에 붙어 움직이고, 작을수록 멀어 보인다")]
        [Range(0f, 1f)] [SerializeField] float parallax = 0.5f;
        [Tooltip("배경을 어둡게 눌러 블록·광부가 앞에 읽히게 한다 (흰색 = 그림 그대로)")]
        [SerializeField] Color tint = new Color(0.85f, 0.85f, 0.85f, 1f);

        readonly System.Collections.Generic.List<SpriteRenderer> _pieces = new System.Collections.Generic.List<SpriteRenderer>();
        float _tileH, _scale;

        void Start()
        {
            if (tiles == null || tiles.Length == 0 || tiles[0] == null || worldCamera == null) { enabled = false; return; }
            Vector2 size = tiles[0].bounds.size;
            _scale = width / size.x;
            _tileH = size.y * _scale;
        }

        /// 화면 높이를 덮고 위아래로 한 장씩 여유 (화면 비율이 바뀌면 늘린다)
        void EnsurePieces(int count)
        {
            while (_pieces.Count < count)
            {
                var go = new GameObject("Backdrop_" + _pieces.Count);
                go.transform.SetParent(transform, false);
                go.transform.localScale = new Vector3(_scale, _scale, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = SortingOrder;
                sr.color = tint;
                _pieces.Add(sr);
            }
        }

        void LateUpdate()
        {
            float camY = worldCamera.transform.position.y;
            float viewH = worldCamera.orthographicSize * 2f;
            EnsurePieces(Mathf.CeilToInt(viewH / _tileH) + 2);

            // 무늬 기준점: 카메라가 1 내려가면 배경은 (1 - parallax)만큼 같이 내려간다 → 화면에서는 parallax만큼 올라간다
            float origin = camY * (1f - parallax);
            float top = camY + viewH * 0.5f;
            int first = Mathf.FloorToInt((origin - top) / _tileH);   // 화면 맨 위를 덮는 장 번호 (아래로 갈수록 +)

            for (int i = 0; i < _pieces.Count; i++)
            {
                int k = first + i;
                SpriteRenderer sr = _pieces[i];
                int idx = ((k % tiles.Length) + tiles.Length) % tiles.Length;
                if (sr.sprite != tiles[idx]) sr.sprite = tiles[idx];
                float centerY = origin - (k + 0.5f) * _tileH;
                sr.transform.position = new Vector3(0f, centerY, 0f);
            }
        }
    }
}
