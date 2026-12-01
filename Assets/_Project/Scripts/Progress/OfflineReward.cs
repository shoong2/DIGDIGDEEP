using System;

namespace DigDeep
{
    public readonly struct OfflineResult
    {
        /// 상한을 적용한 부재 시간(초)
        public readonly double awaySeconds;
        public readonly double gold;

        public OfflineResult(double awaySeconds, double gold)
        {
            this.awaySeconds = awaySeconds;
            this.gold = gold;
        }

        public bool Paid => gold > 0;
    }

    public static class OfflineReward
    {
        /// <summary>
        /// 자리 비운 시간만큼 골드를 지급하고 기준 시각을 지금으로 당긴다.
        /// 그래서 같은 부재 시간이 두 번 지급되지 않는다. 지급 직후 저장은 호출자 몫.
        /// </summary>
        public static OfflineResult Claim(BalanceConfig cfg, PlayerState s, long nowUnixMs)
        {
            long last = s.lastSaveUnixMs;
            s.lastSaveUnixMs = nowUnixMs;
            if (last <= 0) return default;   // 첫 실행

            double away = (nowUnixMs - last) / 1000.0;
            if (away <= cfg.offlineMinSeconds || s.cps <= 0) return default;

            double capped = Math.Min(away, cfg.offlineMaxSeconds);
            double gold = capped * s.cps * cfg.offlineEfficiency;
            s.cash += gold;
            return new OfflineResult(capped, gold);
        }
    }
}
