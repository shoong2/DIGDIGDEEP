namespace DigDeep
{
    /// <summary>골드로 사는 기본 강화 3종 (파워/속도/수익). 환생하면 초기화된다.</summary>
    public static class UpgradeSystem
    {
        public static bool IsMaxed(BalanceConfig cfg, PlayerState s, StatKind k)
            => k == StatKind.Speed && s.lv.spd >= cfg.spdMaxLevel;

        public static double Cost(BalanceConfig cfg, PlayerState s, StatKind k)
            => Formulas.UpgradeCost(cfg, k, s.lv.Get(k));

        public static bool CanBuy(BalanceConfig cfg, PlayerState s, StatKind k)
            => !IsMaxed(cfg, s, k) && s.cash >= Cost(cfg, s, k);

        public static bool TryBuy(BalanceConfig cfg, PlayerState s, StatKind k)
        {
            if (!CanBuy(cfg, s, k)) return false;
            s.cash -= Cost(cfg, s, k);
            s.lv.Add(k);
            return true;
        }

        /// 살 수 있는 것 중 가장 싼 것 하나를 산다 (테스트용 자동 강화).
        public static bool TryBuyCheapest(BalanceConfig cfg, PlayerState s)
        {
            bool found = false;
            StatKind best = StatKind.Power;
            double bestCost = double.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                var k = (StatKind)i;
                if (!CanBuy(cfg, s, k)) continue;
                double c = Cost(cfg, s, k);
                if (c < bestCost) { bestCost = c; best = k; found = true; }
            }
            return found && TryBuy(cfg, s, best);
        }
    }
}
