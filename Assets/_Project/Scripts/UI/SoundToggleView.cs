using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>HUD의 소리 버튼: 누를 때마다 모두 켬 → 효과음만 → 끔. 설정은 PlayerPrefs에 남는다.</summary>
    public class SoundToggleView : MonoBehaviour
    {
        [SerializeField] SoundManager sound;
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;

        void Start()
        {
            button.onClick.AddListener(sound.CycleMode);
            sound.OnModeChanged += Show;
            Show(sound.CurrentMode);
        }

        void OnDestroy()
        {
            if (sound != null) sound.OnModeChanged -= Show;
        }

        void Show(SoundManager.Mode mode)
        {
            label.text = mode == SoundManager.Mode.All ? "소리 켬"
                       : mode == SoundManager.Mode.SfxOnly ? "효과음만"
                       : "소리 끔";
        }
    }
}
