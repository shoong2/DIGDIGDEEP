using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 환생 탭: 이번 회차 최고 깊이, 지금 받을 환생석, 환생 버튼.
    /// 조건(첫 암반 돌파) 전에는 남은 거리를 버튼에 보여 준다.
    /// 되돌릴 수 없는 조작이라 2.5초 안에 한 번 더 눌러야 환생한다.
    /// </summary>
    public class RebirthTabView : MonoBehaviour
    {
        const float ConfirmWindow = 2.5f;

        [SerializeField] GameController game;
        [SerializeField] TMP_Text maxDepthText;
        [SerializeField] TMP_Text gainText;
        [SerializeField] Button rebirthButton;
        [SerializeField] TMP_Text buttonText;
        [SerializeField] TMP_Text ownedText;   // 가진 환생석 (HUD에는 없고 이 시트에서만 보인다)

        GameSession _session;
        float _armedUntil = -1f;
        int _shownMax = -1, _shownStones = -1;
        bool _shownArmed;

        void Start()
        {
            _session = game.Session;
            rebirthButton.onClick.AddListener(Click);
        }

        void OnEnable() => _armedUntil = -1f;

        void Click()
        {
            if (!_session.CanRebirth) return;
            if (Time.unscaledTime < _armedUntil)
            {
                _armedUntil = -1f;
                _session.Rebirth();
                return;
            }
            _armedUntil = Time.unscaledTime + ConfirmWindow;
        }

        void LateUpdate()
        {
            if (_session == null) return;
            PlayerState s = _session.State;
            bool armed = Time.unscaledTime < _armedUntil;
            if (s.maxDepth == _shownMax && s.rebirthStones == _shownStones && armed == _shownArmed) return;
            _shownMax = s.maxDepth;
            _shownStones = s.rebirthStones;
            _shownArmed = armed;

            int gain = _session.RebirthGain;
            int unlock = _session.Config.RebirthUnlockDepth;
            maxDepthText.text = $"이번 회차 최고 깊이 {s.maxDepth}m";
            gainText.text = "+" + gain;
            if (ownedText != null) ownedText.text = "보유 환생석 " + NumberFormat.Short(s.rebirthStones);

            rebirthButton.interactable = gain > 0;
            if (gain <= 0)
                buttonText.text = $"{unlock}m부터\n<size=80%>{Mathf.Max(0, unlock - s.maxDepth)}m 남음</size>";
            else
                buttonText.text = armed ? "한 번 더\n누르면 환생" : "환생하기";
        }
    }
}
