using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 도구 탭: 장착 칸 3개(광부 1~3) + 인벤토리 5×3 + 뽑기 버튼 + 선택한 도구 설명.
    ///
    /// 조작은 모두 탭 두 번:
    ///   인벤토리 도구 선택 → 같은 등급 도구 탭 = 합성
    ///   인벤토리 도구 선택 → 장착 칸 탭 = 장착(교체)
    ///   선택 없이 장착 칸 탭 = 해제 (최소 1개는 남는다)
    /// </summary>
    public class ToolTabView : MonoBehaviour
    {
        const string IdleHint = "같은 등급 도구 두 개를 차례로 탭하면 합성돼요. 도구를 고른 뒤 위 광부 칸을 탭하면 장착(교체)돼요. 장착한 수만큼 광부가 같이 파요.";

        [SerializeField] GameController game;
        [SerializeField] ToolSlotView[] equipSlots;
        [SerializeField] ToolSlotView[] inventorySlots;
        [SerializeField] Button pullOneButton;
        [SerializeField] Button pullFiveButton;
        [SerializeField] TMP_Text pullOneText;
        [SerializeField] TMP_Text pullFiveText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] BannerView banner;

        GameSession _session;
        int _selected = -1;
        bool _dirty = true;
        int _shownGems = -1;

        void Start()
        {
            _session = game.Session;
            for (int i = 0; i < equipSlots.Length; i++)
            {
                int index = i;
                equipSlots[i].Button.onClick.AddListener(() => TapEquip(index));
            }
            for (int i = 0; i < inventorySlots.Length; i++)
            {
                int index = i;
                inventorySlots[i].Button.onClick.AddListener(() => TapInventory(index));
            }
            pullOneButton.onClick.AddListener(() => Pull(1));
            pullFiveButton.onClick.AddListener(() => Pull(5));

            int cost = _session.Config.gachaCost;
            pullOneText.text = $"도구 뽑기 1회 · {cost}";
            pullFiveText.text = $"5회 · {cost * 5}";
        }

        void OnEnable()
        {
            // 탭을 다시 열면 선택은 풀고 새로 그린다
            _selected = -1;
            _dirty = true;
        }

        // ─────────────────────────── 조작 ───────────────────────────

        void TapInventory(int i)
        {
            PlayerState s = _session.State;
            ToolSlot tapped = s.inventory[i];

            if (_selected < 0) { if (!tapped.IsEmpty) _selected = i; }
            else if (_selected == i) _selected = -1;
            else if (ToolInventory.CanMerge(s, _selected, i))
            {
                int grade = ToolInventory.Merge(s, _selected, i);
                _selected = -1;
                banner.Show(Grades.Name(grade) + " 합성!");
                UiSound.Play(Sfx.Merge);
            }
            else _selected = tapped.IsEmpty ? -1 : i;

            _dirty = true;
        }

        void TapEquip(int i)
        {
            PlayerState s = _session.State;
            if (_selected >= 0)
            {
                ToolInventory.Equip(s, _selected, i);
                _selected = -1;
            }
            else if (!s.equipped[i].IsEmpty && !ToolInventory.Unequip(s, i))
            {
                banner.Show(ToolInventory.EquippedCount(s) <= 1 ? "광부가 한 명은 있어야 해요" : "가방이 가득 찼어요");
            }
            _dirty = true;
        }

        void Pull(int count)
        {
            if (!ToolInventory.CanAfford(_session.Config, _session.State, count)) return;
            int got = _session.PullTools(count);
            if (got == 0) banner.Show("가방이 가득 찼어요");
            else if (got < count) banner.Show($"{got}개만 들어갔어요 (가방 가득)");
            if (got > 0) UiSound.Play(Sfx.Gacha);
            _selected = -1;
            _dirty = true;
        }

        // ─────────────────────────── 그리기 ───────────────────────────

        void LateUpdate()
        {
            if (_session == null) return;
            PlayerState s = _session.State;
            if (s.gems != _shownGems) { _shownGems = s.gems; _dirty = true; }
            if (!_dirty) return;
            _dirty = false;

            for (int i = 0; i < equipSlots.Length; i++)
                equipSlots[i].Show(s.equipped[i], ToolOf(s.equipped[i]), SlotHighlight.None);

            for (int i = 0; i < inventorySlots.Length; i++)
            {
                var h = i == _selected ? SlotHighlight.Selected
                      : _selected >= 0 && ToolInventory.CanMerge(s, _selected, i) ? SlotHighlight.CanMerge
                      : SlotHighlight.None;
                inventorySlots[i].Show(s.inventory[i], ToolOf(s.inventory[i]), h);
            }

            pullOneButton.interactable = ToolInventory.CanAfford(_session.Config, s, 1);
            pullFiveButton.interactable = ToolInventory.CanAfford(_session.Config, s, 5);
            hintText.text = _selected >= 0 ? Describe(s.inventory[_selected]) : IdleHint;
        }

        ToolData ToolOf(ToolSlot slot) => slot.IsEmpty ? null : _session.Tools[slot.typeIndex];

        string Describe(ToolSlot slot)
        {
            ToolData t = ToolOf(slot);
            string dmg = NumberFormat.Short(Formulas.ToolBaseDamage(_session.Config, slot, t));
            return $"{Grades.Name(slot.grade)}등급 {t.displayName}: {t.description} · 채굴력 {dmg} · 초당 {t.rate:0.#}회. " +
                   "같은 등급을 탭하면 합성, 위 광부 칸을 탭하면 장착.";
        }
    }
}
