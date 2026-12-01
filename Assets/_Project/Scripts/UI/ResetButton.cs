using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>"처음부터 다시 하기". 실수로 누르지 않게 2.5초 안에 한 번 더 눌러야 한다.</summary>
    public class ResetButton : MonoBehaviour
    {
        const float ConfirmWindow = 2.5f;
        const string Idle = "처음부터 다시 하기";
        const string Confirm = "정말 초기화할까요? 한 번 더 탭";

        [SerializeField] GameController game;
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;

        float _armedUntil = -1f;

        void Start()
        {
            label.text = Idle;
            button.onClick.AddListener(Click);
        }

        void Click()
        {
            if (Time.unscaledTime < _armedUntil) { game.ResetAll(); return; }
            _armedUntil = Time.unscaledTime + ConfirmWindow;
            label.text = Confirm;
        }

        void Update()
        {
            if (_armedUntil > 0f && Time.unscaledTime >= _armedUntil)
            {
                _armedUntil = -1f;
                label.text = Idle;
            }
        }
    }
}
