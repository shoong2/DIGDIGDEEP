using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 아래에서 올라오는 시트(도구, 환생). 옆 버튼 i를 누르면 시트 i를 연다.
    /// 같은 버튼·X·어두운 배경을 누르면 닫는다. 한 번에 하나만 열린다.
    /// </summary>
    public class SheetController : MonoBehaviour
    {
        const float SlideTime = 0.18f;

        [Tooltip("어두운 배경 + 시트들을 담는 루트")]
        [SerializeField] GameObject root;
        [SerializeField] Button dim;
        [SerializeField] Button[] openButtons;
        [SerializeField] RectTransform[] sheets;
        [SerializeField] Button[] closeButtons;

        int _open = -1;
        float _slide;

        public int Open => _open;

        void Start()
        {
            for (int i = 0; i < openButtons.Length; i++)
            {
                int index = i;
                openButtons[i].onClick.AddListener(() => Toggle(index));
            }
            foreach (Button b in closeButtons) b.onClick.AddListener(Close);
            dim.onClick.AddListener(Close);
            Close();
        }

        public void Toggle(int index)
        {
            if (_open == index) { Close(); return; }
            _open = index;
            root.SetActive(true);
            for (int i = 0; i < sheets.Length; i++) sheets[i].gameObject.SetActive(i == index);
            _slide = 0f;
            Slide();
        }

        public void Close()
        {
            _open = -1;
            root.SetActive(false);
        }

        void Update()
        {
            if (_open < 0) return;
            if (_slide < 1f)
            {
                _slide = Mathf.Min(1f, _slide + Time.unscaledDeltaTime / SlideTime);
                Slide();
            }
        }

        /// 시트 높이만큼 아래에서 올라온다 (끝에서 살짝 감속)
        void Slide()
        {
            RectTransform sheet = sheets[_open];
            float t = 1f - (1f - _slide) * (1f - _slide);
            float h = sheet.rect.height;
            sheet.anchoredPosition = new Vector2(sheet.anchoredPosition.x, -h * (1f - t));
        }
    }
}
