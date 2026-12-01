using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    public enum SlotHighlight { None, Selected, CanMerge }

    /// <summary>도구 칸 하나 (장착 칸 또는 인벤토리 칸). 그리기만 하고, 누르면 버튼 이벤트만 보낸다.</summary>
    public class ToolSlotView : MonoBehaviour
    {
        static readonly Color EmptyColor = new Color32(0xEF, 0xE6, 0xD3, 255);
        static readonly Color SelectedColor = new Color32(0xFF, 0x7A, 0x1F, 255);
        static readonly Color CanMergeColor = new Color32(0xFF, 0xD2, 0x5A, 255);
        const float SelectedScale = 1.06f;

        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] Outline frame;
        [SerializeField] TMP_Text gradeText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text emptyText;

        public Button Button => button;

        public void Show(ToolSlot slot, ToolData tool, SlotHighlight highlight)
        {
            bool empty = slot.IsEmpty;
            background.color = empty ? EmptyColor : Grades.Color(slot.grade);
            gradeText.gameObject.SetActive(!empty);
            nameText.gameObject.SetActive(!empty);
            if (emptyText != null) emptyText.gameObject.SetActive(empty);
            if (!empty)
            {
                gradeText.text = Grades.Name(slot.grade);
                nameText.text = tool != null ? tool.displayName : "?";
            }

            frame.enabled = highlight != SlotHighlight.None;
            frame.effectColor = highlight == SlotHighlight.Selected ? SelectedColor : CanMergeColor;
            transform.localScale = Vector3.one * (highlight == SlotHighlight.Selected ? SelectedScale : 1f);
        }
    }
}
