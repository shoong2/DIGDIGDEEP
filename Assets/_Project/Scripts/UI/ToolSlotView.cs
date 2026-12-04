using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    public enum SlotHighlight { None, Selected, CanMerge }

    /// <summary>도구 칸 하나 (장착 칸 또는 인벤토리 칸). 그리기만 하고, 누르면 버튼 이벤트만 보낸다.</summary>
    public class ToolSlotView : MonoBehaviour
    {
        static readonly Color EmptyColor = new Color32(0xE2, 0xD2, 0xAE, 255);
        static readonly Color SelectedColor = new Color32(0xFF, 0x7A, 0x1F, 255);
        static readonly Color CanMergeColor = new Color32(0xFF, 0xD2, 0x5A, 255);
        const float SelectedScale = 1.06f;

        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] Outline frame;
        [SerializeField] TMP_Text gradeText;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text emptyText;

        // 칸 배경은 등급색을 옅게 깐다. 날이 진한 등급색이라 배경까지 같은 색이면 날이 묻힌다
        const float BackgroundTint = 0.4f;
        // 가장 큰 도구 그림(드릴)의 세로 픽셀. 모든 도구를 같은 정수 배율로 그려 픽셀 크기를 맞춘다
        const float TallestIconPx = 49f;
        const float IconFill = 0.72f;
        // 이름 글자가 아래에 붙으니 그림은 조금 위로
        const float IconLift = 0.09f;
        // 오른쪽으로 45도 눕혀 놓는다 (세로로 긴 그림이 칸에 덜 답답하다)
        const float IconTilt = -45f;

        public Button Button => button;

        Image _iconHandle, _iconHead;

        public void Show(ToolSlot slot, ToolData tool, SlotHighlight highlight)
        {
            bool empty = slot.IsEmpty;
            Color gradeColor = empty ? EmptyColor : Grades.Color(slot.grade);
            background.color = empty ? EmptyColor : Color.Lerp(EmptyColor, gradeColor, BackgroundTint);
            ShowIcon(empty ? null : tool, gradeColor);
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

        /// 손잡이 + 등급색 날. 그림 칸은 처음 그릴 때 만든다 (씬을 다시 짓지 않아도 된다)
        void ShowIcon(ToolData tool, Color headColor)
        {
            bool show = tool != null && tool.iconHandle != null;
            if (!show)
            {
                if (_iconHandle != null) _iconHandle.gameObject.SetActive(false);
                if (_iconHead != null) _iconHead.gameObject.SetActive(false);
                return;
            }
            if (_iconHandle == null)
            {
                // 배경 바로 위, 글자 아래에 깐다 (머리가 손잡이 위)
                _iconHead = MakeIcon("IconHead");
                _iconHandle = MakeIcon("IconHandle");
            }

            float h = ((RectTransform)transform).rect.height;
            float scale = Mathf.Max(1f, Mathf.Floor(h * IconFill / TallestIconPx));
            Vector2 pos = new Vector2(0f, Mathf.Round(h * IconLift)) + tool.iconOffset * scale;
            Place(_iconHandle, tool.iconHandle, Color.white, scale, pos);
            Place(_iconHead, tool.iconHead, headColor, scale, pos);
        }

        Image MakeIcon(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.SetSiblingIndex(0);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, IconTilt);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        static void Place(Image img, Sprite sprite, Color color, float scale, Vector2 pos)
        {
            img.gameObject.SetActive(sprite != null);
            if (sprite == null) return;
            img.sprite = sprite;
            img.color = color;
            img.rectTransform.sizeDelta = sprite.rect.size * scale;
            img.rectTransform.anchoredPosition = pos;
        }
    }
}
