namespace DigDeep
{
    /// <summary>
    /// 환생석으로 사는 영구 강화 3종 (파워+/속도+/수익+). 환생해도 유지된다.
    /// 효과는 <see cref="Formulas"/>의 배율에 곱해진다: 최종 배율 = 기본 강화 배율 × 영구 배율.
    /// </summary>
    public static class PermanentUpgradeSystem
    {
        /// 비용 = 기본 + 레벨당 증가 × 현재 레벨 (2, 4, 6, …)
        public static int Cost(BalanceConfig cfg, PlayerState s, StatKind k)
            => cfg.permCostBase + cfg.permCostPerLevel * s.perm.Get(k);

        public static bool CanBuy(BalanceConfig cfg, PlayerState s, StatKind k)
            => s.rebirthStones >= Cost(cfg, s, k);

        public static bool TryBuy(BalanceConfig cfg, PlayerState s, StatKind k)
        {
            if (!CanBuy(cfg, s, k)) return false;
            s.rebirthStones -= Cost(cfg, s, k);
            s.perm.Add(k);
            return true;
        }

        /// 영구 강화만의 보너스(%) — 화면 표시용. 파워 +30%/Lv, 속도 +10%/Lv, 수익 +30%/Lv
        public static int BonusPercent(BalanceConfig cfg, PlayerState s, StatKind k)
        {
            double per = k == StatKind.Power ? cfg.permPowPerLevel
                       : k == StatKind.Speed ? cfg.permSpdPerLevel
                       : cfg.permMonPerLevel;
            return (int)System.Math.Round(per * s.perm.Get(k) * 100);
        }
    }
}
