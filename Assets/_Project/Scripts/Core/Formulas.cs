using System;

namespace DigDeep
{
    /// <summary>수치 공식. 값은 전부 <see cref="BalanceConfig"/>에서 온다.</summary>
    public static class Formulas
    {
        public static double BlockHp(BalanceConfig c, int depth) => c.blockHpBase * Math.Pow(c.blockHpGrowth, depth);

        public static double BlockGold(BalanceConfig c, int depth) => c.blockGoldBase * Math.Pow(c.blockGoldGrowth, depth);

        public static double BedrockHp(BalanceConfig c, int depth) => BlockHp(c, depth) * c.cols * c.bossHpMultiplier;

        /// 이번 회차 최고 깊이로 받을 환생석. 첫 암반을 깨기 전이면 0
        public static int RebirthStones(BalanceConfig c, int maxDepth)
        {
            if (maxDepth < c.RebirthUnlockDepth) return 0;
            double x = maxDepth / c.rebirthDepthDivisor - c.rebirthDepthOffset;
            return x <= 0 ? 0 : (int)Math.Floor(c.rebirthScale * Math.Pow(x, c.rebirthExponent));
        }

        /// 최종 배율 = 기본 강화 배율 × 영구 배율
        public static double PowerMultiplier(BalanceConfig c, PlayerState s)
            => Math.Pow(c.powGrowth, s.lv.pow) * (1 + c.permPowPerLevel * s.perm.pow);

        public static double SpeedMultiplier(BalanceConfig c, PlayerState s)
            => (1 + c.spdPerLevel * Math.Min(s.lv.spd, c.spdMaxLevel)) * (1 + c.permSpdPerLevel * s.perm.spd);

        public static double MoneyMultiplier(BalanceConfig c, PlayerState s)
            => (1 + c.monPerLevel * s.lv.mon) * (1 + c.permMonPerLevel * s.perm.mon);

        public static double Multiplier(BalanceConfig c, PlayerState s, StatKind k)
            => k == StatKind.Power ? PowerMultiplier(c, s)
             : k == StatKind.Speed ? SpeedMultiplier(c, s)
             : MoneyMultiplier(c, s);

        public static double UpgradeCost(BalanceConfig c, StatKind k, int level)
        {
            switch (k)
            {
                case StatKind.Power: return c.powCostBase * Math.Pow(c.powCostGrowth, level);
                case StatKind.Speed: return c.spdCostBase * Math.Pow(c.spdCostGrowth, level);
                default:             return c.monCostBase * Math.Pow(c.monCostGrowth, level);
            }
        }

        /// 강화를 빼고 도구 자체만의 1회 피해 (도구 설명용)
        public static double ToolBaseDamage(BalanceConfig c, ToolSlot slot, ToolData tool)
            => c.toolBaseDamage * Math.Pow(c.toolGradeGrowth, slot.grade) * tool.damageMultiplier;

        /// 도구 1회 피해 = 기본 × 등급 성장^등급 × 도구 배율 × 파워 배율
        public static double ToolDamage(BalanceConfig c, PlayerState s, ToolSlot slot, ToolData tool)
            => ToolBaseDamage(c, slot, tool) * PowerMultiplier(c, s);

        public static float SwingInterval(BalanceConfig c, PlayerState s, ToolData tool)
            => (float)(1.0 / (tool.rate * SpeedMultiplier(c, s)));
    }
}
