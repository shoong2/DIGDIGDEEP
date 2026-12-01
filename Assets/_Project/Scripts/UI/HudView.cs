using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>상단 HUD: 깊이, 다음 암반까지 진행도, 지층 이름, 재화, 테스트 배속 버튼.</summary>
    public class HudView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] TMP_Text depthText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] TMP_Text layerText;
        [SerializeField] TMP_Text cashText;
        [SerializeField] TMP_Text gemText;
        [SerializeField] TMP_Text stoneText;
        [SerializeField] Button speedButton;
        [SerializeField] TMP_Text speedText;

        GameSession _session;
        int _depth = -1, _gems = -1, _stones = -1, _speed = -1;
        double _cash = -1;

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

            if (s.depth != _depth)
            {
                _depth = s.depth;
                depthText.text = _depth + "m";
                layerText.text = cfg.IsBedrockRow(_depth) ? "암반" : cfg.LayerAt(_depth).name;
                // 다음 암반까지 진행도. 암반 앞에 서 있으면 가득 찬 상태로 보인다
                float ratio = cfg.IsBedrockRow(_depth) ? 1f : (float)(_depth % cfg.bossInterval) / cfg.bossInterval;
                progressFill.anchorMax = new Vector2(ratio, 1f);
            }
            if (s.cash != _cash) { _cash = s.cash; cashText.text = NumberFormat.Short(_cash); }
            if (s.gems != _gems) { _gems = s.gems; gemText.text = NumberFormat.Short(_gems); }
            if (s.rebirthStones != _stones) { _stones = s.rebirthStones; stoneText.text = NumberFormat.Short(_stones); }
            if (game.Speed != _speed) { _speed = game.Speed; speedText.text = "속도 ×" + _speed; }
        }
    }
}
