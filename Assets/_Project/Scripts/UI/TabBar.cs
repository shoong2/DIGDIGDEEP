using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>하단 패널의 탭. 버튼 i를 누르면 페이지 i만 켠다.</summary>
    public class TabBar : MonoBehaviour
    {
        [SerializeField] Button[] buttons;
        [SerializeField] GameObject[] pages;
        [SerializeField] Color onColor = new Color32(0xFB, 0xF6, 0xEC, 255);
        [SerializeField] Color offColor = new Color32(0xEB, 0xE2, 0xD0, 255);

        void Start()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => Select(index));
            }
            Select(0);
        }

        public void Select(int index)
        {
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);
                buttons[i].image.color = i == index ? onColor : offColor;
            }
        }
    }
}
