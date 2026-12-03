using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 미터 눈금: 암반 사이(bossInterval)를 5등분한다. 25m 간격이면 5m마다 눈금, 5번째 눈금이 암반.
    /// 진행 상태는 깊이만으로 정해진다 (따로 저장하지 않는다).
    /// </summary>
    public static class DepthMarks
    {
        public const int PerSegment = 5;

        public static int Step(BalanceConfig c) => Mathf.Max(1, c.bossInterval / PerSegment);

        /// 지금 구간의 시작 깊이. 암반 앞에 서 있으면 그 암반이 끝인 구간이다
        public static int SegmentStart(BalanceConfig c, int depth)
        {
            int b = Mathf.Max(1, c.bossInterval);
            return c.IsBedrockRow(depth) ? depth - b : depth - depth % b;
        }

        /// 블록 줄 사이 눈금선을 그을 깊이인가 (암반 줄은 제외 - 암반 자체가 표시다)
        public static bool IsMark(BalanceConfig c, int depth)
            => depth > 0 && depth % Step(c) == 0 && !c.IsBedrockRow(depth);
    }

    /// <summary>
    /// 상단 HUD: 맨 위 미터 눈금 바(5칸, 마지막 = 암반)와 광부 표시, 깊이·지층·남은 거리, 재화, 소리·배속 버튼.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        static readonly Color NodeOn = new Color32(0xFF, 0xC9, 0x3C, 255);
        static readonly Color NodeOff = new Color32(0x6B, 0x5A, 0x4C, 255);
        const float MarkerFollow = 6f;

        [SerializeField] GameController game;
        [SerializeField] TMP_Text depthText;
        [SerializeField] TMP_Text layerText;
        [Tooltip("다음 암반까지 남은 거리")]
        [SerializeField] TMP_Text progressText;
        [Tooltip("눈금 바의 채워진 부분")]
        [SerializeField] RectTransform trackFill;
        [Tooltip("눈금 5개. 마지막이 암반")]
        [SerializeField] Image[] nodes;
        [SerializeField] TMP_Text[] nodeLabels;
        [Tooltip("눈금 바 위를 움직이는 광부 표시 (앵커 x를 0~1로 옮긴다)")]
        [SerializeField] RectTransform marker;
        [SerializeField] TMP_Text cashText;
        [SerializeField] TMP_Text gemText;
        [SerializeField] TMP_Text stoneText;
        [SerializeField] Button speedButton;
        [SerializeField] TMP_Text speedText;

        GameSession _session;
        int _depth = -1, _gems = -1, _stones = -1, _speed = -1, _segment = -1;
        double _cash = -1;
        float _shownRatio = -1f, _targetRatio;

        void Start()
        {
            _session = game.Session;
            speedButton.onClick.AddListener(game.CycleSpeed);
        }

        /// 값이 바뀐 것만 다시 쓴다 (매 프레임 문자열을 만들지 않는다)
        void LateUpdate()
        {
            if (_session == null) return;
            PlayerState s = _session.State;
            BalanceConfig cfg = _session.Config;

            if (s.depth != _depth) ShowDepth(cfg, s.depth);

            // 광부 표시는 깊이가 바뀔 때 툭 뛰지 않고 미끄러진다. 구간이 바뀌면(암반 돌파·환생) 바로 옮긴다
            if (!Mathf.Approximately(_shownRatio, _targetRatio))
            {
                _shownRatio = Mathf.MoveTowards(_shownRatio, _targetRatio,
                                                Mathf.Max(0.02f, Mathf.Abs(_targetRatio - _shownRatio)) * MarkerFollow * Time.unscaledDeltaTime);
                Place(_shownRatio);
            }

            if (s.cash != _cash) { _cash = s.cash; cashText.text = NumberFormat.Short(_cash); }
            if (s.gems != _gems) { _gems = s.gems; gemText.text = NumberFormat.Short(_gems); }
            if (s.rebirthStones != _stones) { _stones = s.rebirthStones; stoneText.text = NumberFormat.Short(_stones); }
            if (game.Speed != _speed) { _speed = game.Speed; speedText.text = "×" + _speed; }
        }

        void ShowDepth(BalanceConfig cfg, int depth)
        {
            _depth = depth;
            depthText.text = depth + "m";
            layerText.text = cfg.IsBedrockRow(depth) ? "암반" : cfg.LayerAt(depth).name;

            int interval = Mathf.Max(1, cfg.bossInterval);
            int start = DepthMarks.SegmentStart(cfg, depth);
            int step = DepthMarks.Step(cfg);
            int end = start + interval;
            _targetRatio = Mathf.Clamp01((float)(depth - start) / interval);

            if (start != _segment)
            {
                _segment = start;
                for (int i = 0; i < nodeLabels.Length; i++) nodeLabels[i].text = (start + step * (i + 1)) + "m";
                _shownRatio = _targetRatio;
                Place(_shownRatio);
            }
            // 지나온 눈금만 밝게. 마지막(암반) 눈금은 아이콘이라 물들이지 않는다
            for (int i = 0; i < nodes.Length - 1; i++)
                nodes[i].color = depth >= start + step * (i + 1) ? NodeOn : NodeOff;

            progressText.text = cfg.IsBedrockRow(depth) ? "암반을 깨는 중!" : $"암반까지 {end - depth}m";
        }

        void Place(float ratio)
        {
            trackFill.anchorMax = new Vector2(ratio, 1f);
            marker.anchorMin = new Vector2(ratio, marker.anchorMin.y);
            marker.anchorMax = new Vector2(ratio, marker.anchorMax.y);
        }
    }
}
