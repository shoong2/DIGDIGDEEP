using System;

namespace DigDeep
{
    /// <summary>
    /// 도구 획득(뽑기)·장착·합성. 상태만 바꾸고 화면은 모른다.
    /// 장착 칸 = 광부. 인벤토리 15칸. 같은 등급 둘을 합치면 한 등급 위.
    /// </summary>
    public static class ToolInventory
    {
        // ─────────────────────────── 뽑기 ───────────────────────────

        /// <summary>
        /// count회 뽑는다. 종류는 typeCount개 중 균등. 보석은 count회분이 있어야 시작하고, 빈 칸에 들어간 개수만큼만 차감한다.
        /// </summary>
        /// <returns>실제로 얻은 개수. 0이면 가방이 가득 찼거나 보석이 모자란 것</returns>
        public static int Pull(BalanceConfig cfg, PlayerState s, Random rng, int count, int typeCount)
        {
            if (count <= 0 || s.gems < cfg.gachaCost * count) return 0;

            int got = 0;
            for (int k = 0; k < count; k++)
            {
                int slot = FirstEmpty(s.inventory);
                if (slot < 0) break;
                s.inventory[slot] = ToolSlot.Of(RollGrade(cfg, rng.NextDouble()), rng.Next(typeCount));
                got++;
            }
            s.gems -= cfg.gachaCost * got;
            return got;
        }

        public static bool CanAfford(BalanceConfig cfg, PlayerState s, int count) => s.gems >= cfg.gachaCost * count;

        /// 누적 확률로 등급을 정한다. 표에 없는 나머지는 D.
        public static int RollGrade(BalanceConfig cfg, double roll)
        {
            double acc = 0;
            for (int g = 0; g < cfg.gachaGradeChances.Length; g++)
            {
                acc += cfg.gachaGradeChances[g];
                if (roll < acc) return g;
            }
            return 0;
        }

        // ─────────────────────────── 장착 ───────────────────────────

        public static int EquippedCount(PlayerState s)
        {
            int n = 0;
            foreach (var t in s.equipped) if (!t.IsEmpty) n++;
            return n;
        }

        /// 인벤토리 도구를 장착 칸에 넣는다. 원래 장착된 도구는 그 인벤토리 칸으로 간다.
        public static bool Equip(PlayerState s, int invIndex, int equipIndex)
        {
            if (!InRange(s.inventory, invIndex) || !InRange(s.equipped, equipIndex)) return false;
            if (s.inventory[invIndex].IsEmpty) return false;

            ToolSlot old = s.equipped[equipIndex];
            s.equipped[equipIndex] = s.inventory[invIndex];
            s.inventory[invIndex] = old;
            return true;
        }

        /// 장착 해제. 최소 1개는 항상 장착돼 있어야 하고, 빈 인벤토리 칸이 있어야 한다.
        public static bool Unequip(PlayerState s, int equipIndex)
        {
            if (!InRange(s.equipped, equipIndex) || s.equipped[equipIndex].IsEmpty) return false;
            if (EquippedCount(s) <= 1) return false;
            int slot = FirstEmpty(s.inventory);
            if (slot < 0) return false;

            s.inventory[slot] = s.equipped[equipIndex];
            s.equipped[equipIndex] = ToolSlot.Empty();
            return true;
        }

        // ─────────────────────────── 합성 ───────────────────────────

        public static bool CanMerge(PlayerState s, int from, int into)
        {
            if (from == into || !InRange(s.inventory, from) || !InRange(s.inventory, into)) return false;
            ToolSlot a = s.inventory[from], b = s.inventory[into];
            return !a.IsEmpty && !b.IsEmpty && a.grade == b.grade && a.grade < Grades.Max;
        }

        /// A(from)를 B(into)에 합친다: B 자리에 한 등급 위 도구(종류는 A), A는 비운다.
        /// <returns>새 등급. 합성할 수 없으면 -1</returns>
        public static int Merge(PlayerState s, int from, int into)
        {
            if (!CanMerge(s, from, into)) return -1;
            int grade = s.inventory[into].grade + 1;
            s.inventory[into] = ToolSlot.Of(grade, s.inventory[from].typeIndex);
            s.inventory[from] = ToolSlot.Empty();
            return grade;
        }

        // ─────────────────────────── 공통 ───────────────────────────

        public static int FirstEmpty(ToolSlot[] slots)
        {
            for (int i = 0; i < slots.Length; i++) if (slots[i].IsEmpty) return i;
            return -1;
        }

        static bool InRange(ToolSlot[] a, int i) => i >= 0 && i < a.Length;
    }
}
