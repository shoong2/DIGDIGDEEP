using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 지층 안의 미터 눈금: 5m마다 블록 줄 사이에 점선과 "70m" 꼬리표를 긋는다 (암반 줄은 빼고).
    /// 행 d의 윗면(y = -d)에 그리므로, 광부가 그 줄에 들어서는 순간 선을 지나간다.
    /// 화면 표시만 한다 - 깊이 이벤트만 구독하고 게임 상태는 건드리지 않는다.
    /// </summary>
    public class DepthMarkerView : MonoBehaviour
    {
        const int Order = 5;                // 블록·암반(0~8) 위, 광부(10)·파편·숫자 팝업 아래. 꼬리표는 5~8
        const int Dashes = 18;
        const float DashHeight = 0.05f;
        static readonly Color LineColor = new Color(1f, 0.82f, 0.3f, 0.9f);
        static readonly Color TagColor = new Color32(0x3A, 0x2A, 0x1E, 235);

        [SerializeField] GameController game;
        [SerializeField] TMP_FontAsset font;

        Marker[] _markers;
        GameSession _session;

        class Marker
        {
            public Transform root;
            public TextMeshPro label;
        }

        void Start()
        {
            _session = game.Session;
            int cols = _session.Config.cols;
            // 화면에 보이는 행 수 / 눈금 간격 + 여유
            int count = StrataView.RowsBelow / DepthMarks.Step(_session.Config) + 2;
            _markers = new Marker[count];
            for (int i = 0; i < count; i++) _markers[i] = Create(cols, i);

            _session.OnDepthChanged += Sync;
            _session.OnRebirth += HandleRebirth;
            Sync(_session.State.depth);
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnDepthChanged -= Sync;
            _session.OnRebirth -= HandleRebirth;
        }

        void HandleRebirth(int gain) => Sync(_session.State.depth);

        void Sync(int depth)
        {
            BalanceConfig cfg = _session.Config;
            int step = DepthMarks.Step(cfg);
            int next = 0;
            // 지금 서 있는 줄의 윗면은 이미 지나왔으므로 그 아래 줄부터
            for (int d = (depth / step + 1) * step; d <= depth + StrataView.RowsBelow && next < _markers.Length; d += step)
            {
                if (!DepthMarks.IsMark(cfg, d)) continue;
                Marker m = _markers[next++];
                m.root.gameObject.SetActive(true);
                m.root.localPosition = new Vector3(0f, -d, 0f);
                m.label.text = d + "m";
            }
            for (int i = next; i < _markers.Length; i++) _markers[i].root.gameObject.SetActive(false);
        }

        Marker Create(int cols, int index)
        {
            var root = new GameObject("Mark_" + index).transform;
            root.SetParent(transform, false);

            float width = cols;
            float dash = width / Dashes;
            for (int k = 0; k < Dashes; k++)
                Part(root, LineColor, -width * 0.5f + dash * (k + 0.25f) + dash * 0.25f, 0f, dash * 0.5f, DashHeight, Order);

            // 꼬리표: 왼쪽 끝, 선 위에 걸친다
            const float TagW = 0.95f, TagH = 0.34f;
            float x = -width * 0.5f + 0.1f + TagW * 0.5f;
            Part(root, TagColor, x, 0f, TagW, TagH, Order + 1);
            Part(root, LineColor, x, 0f, TagW - 0.06f, TagH - 0.06f, Order + 2).color = new Color(0.25f, 0.18f, 0.12f, 1f);

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root, false);
            labelGo.transform.localPosition = new Vector3(x, 0f, 0f);
            var label = labelGo.AddComponent<TextMeshPro>();
            if (font != null) label.font = font;
            label.fontSize = 2.2f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = LineColor;
            label.rectTransform.sizeDelta = new Vector2(TagW, TagH);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.sortingOrder = Order + 3;

            root.gameObject.SetActive(false);
            return new Marker { root = root, label = label };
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
    }
}
