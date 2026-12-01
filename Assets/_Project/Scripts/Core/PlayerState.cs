using System;
using System.Collections.Generic;

namespace DigDeep
{
    public enum StatKind { Power = 0, Speed = 1, Money = 2 }

    [Serializable]
    public class StatLevels
    {
        public int pow, spd, mon;

        public int Get(StatKind k) => k == StatKind.Power ? pow : k == StatKind.Speed ? spd : mon;

        public void Add(StatKind k)
        {
            if (k == StatKind.Power) pow++;
            else if (k == StatKind.Speed) spd++;
            else mon++;
        }
    }

    /// <summary>
    /// 도구 칸 하나. JsonUtility는 배열 안의 null을 보존하지 못하므로
    /// (불러오면 기본값 객체가 된다) 빈 칸은 grade = -1로 표시한다.
    /// </summary>
    [Serializable]
    public class ToolSlot
    {
        public int grade = -1;
        public int typeIndex;

        public bool IsEmpty => grade < 0;

        public static ToolSlot Empty() => new ToolSlot();
        public static ToolSlot Of(int grade, int typeIndex) => new ToolSlot { grade = grade, typeIndex = typeIndex };
    }

    [Serializable]
    public class BlockData
    {
        public int oreIndex;
        public double hp;
        public double maxHp;
    }

    [Serializable]
    public class RowData
    {
        public int depth;
        /// 암반 행: 가로 전체가 블록 하나이고 체력은 blocks[0]이 갖는다
        public bool bedrock;
        public BlockData[] blocks;

        public bool Alive
        {
            get
            {
                for (int i = 0; i < blocks.Length; i++)
                    if (blocks[i].hp > 0) return true;
                return false;
            }
        }
    }

    /// <summary>저장되는 게임 상태 전부.</summary>
    [Serializable]
    public class PlayerState
    {
        public const int EquipSlots = 3;
        public const int InventorySlots = 15;

        public int version = 1;
        public double cash;
        public int gems;
        public int rebirthStones;
        public int depth;
        public int maxDepth;
        public StatLevels lv = new StatLevels();
        public StatLevels perm = new StatLevels();
        public ToolSlot[] equipped;
        public ToolSlot[] inventory;
        /// 현재 행과 그 아래에 이미 생성된 행. 재실행해도 광석·체력이 그대로다.
        public List<RowData> savedRows = new List<RowData>();
        public long lastSaveUnixMs;
        /// 초당 골드 지수이동평균. 오프라인 보상의 기준
        public double cps;

        public static PlayerState CreateNew(BalanceConfig cfg)
        {
            var s = new PlayerState
            {
                gems = cfg.startGems,
                equipped = EmptySlots(EquipSlots),
                inventory = EmptySlots(InventorySlots),
            };
            s.equipped[0] = ToolSlot.Of(0, 0);   // D 등급 곡괭이
            return s;
        }

        /// <summary>손상됐거나 구버전인 세이브에서 빠지거나 잘못된 값을 메운다.</summary>
        public void Repair(BalanceConfig cfg, int toolCount)
        {
            if (lv == null) lv = new StatLevels();
            if (perm == null) perm = new StatLevels();
            equipped = Fit(equipped, EquipSlots, toolCount);
            inventory = Fit(inventory, InventorySlots, toolCount);

            bool anyEquipped = false;
            foreach (var t in equipped) anyEquipped |= !t.IsEmpty;
            if (!anyEquipped) equipped[0] = ToolSlot.Of(0, 0);

            if (!IsFinite(cash) || cash < 0) cash = 0;
            if (!IsFinite(cps) || cps < 0) cps = 0;
            if (depth < 0) depth = 0;
            if (maxDepth < depth) maxDepth = depth;

            if (savedRows == null) savedRows = new List<RowData>();
            savedRows.RemoveAll(r => r == null || r.depth < depth || r.blocks == null
                                     || r.blocks.Length != cfg.cols || HasBadBlock(r, cfg)
                                     || r.bedrock != cfg.IsBedrockRow(r.depth));   // 암반 자리에 일반 행이 저장된 구버전 등
        }

        static bool HasBadBlock(RowData r, BalanceConfig cfg)
        {
            foreach (var b in r.blocks)
                if (b == null || b.oreIndex < 0 || b.oreIndex >= cfg.ores.Length || !IsFinite(b.hp) || !IsFinite(b.maxHp))
                    return true;
            return false;
        }

        static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

        static ToolSlot[] EmptySlots(int n)
        {
            var a = new ToolSlot[n];
            for (int i = 0; i < n; i++) a[i] = ToolSlot.Empty();
            return a;
        }

        static ToolSlot[] Fit(ToolSlot[] src, int n, int toolCount)
        {
            var a = EmptySlots(n);
            if (src == null) return a;
            for (int i = 0; i < n && i < src.Length; i++)
                if (src[i] != null && !src[i].IsEmpty && src[i].typeIndex >= 0 && src[i].typeIndex < toolCount)
                    a[i] = src[i];
            return a;
        }
    }
}
