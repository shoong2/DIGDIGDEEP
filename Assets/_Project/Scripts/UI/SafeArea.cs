using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 노치·홈 바를 피해 이 RectTransform을 안전 영역에 맞춘다.
    /// 안전 영역 밖(위·아래)은 채움 이미지로 덮어 빈 화면이 보이지 않게 한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        [SerializeField] RectTransform topFill;
        [SerializeField] RectTransform bottomFill;

        RectTransform _rt;
        Rect _applied;
        Vector2Int _screen;

        void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (_applied != Screen.safeArea || _screen.x != Screen.width || _screen.y != Screen.height) Apply();
        }

        void Apply()
        {
            Rect safe = Screen.safeArea;
            _applied = safe;
            _screen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;

            // 에디터(기기 시뮬레이터 설정이 남은 경우 등)는 화면보다 큰 안전 영역을 줄 때가 있다.
            // 화면 밖으로 나가는 값은 잘라 쓴다.
            var min = new Vector2(Mathf.Clamp01(safe.xMin / Screen.width), Mathf.Clamp01(safe.yMin / Screen.height));
            var max = new Vector2(Mathf.Clamp01(safe.xMax / Screen.width), Mathf.Clamp01(safe.yMax / Screen.height));
            if (max.x - min.x < 0.5f || max.y - min.y < 0.5f) { min = Vector2.zero; max = Vector2.one; }   // 말이 안 되는 값
            _rt.anchorMin = min;
            _rt.anchorMax = max;
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;

            Fill(topFill, new Vector2(0f, max.y), Vector2.one);
            Fill(bottomFill, Vector2.zero, new Vector2(1f, min.y));
        }

        static void Fill(RectTransform rt, Vector2 min, Vector2 max)
        {
            if (rt == null) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
