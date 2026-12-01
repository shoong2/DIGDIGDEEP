using System;
using System.Collections.Generic;

namespace DigDeep
{
    /// <summary>
    /// 게임 진행의 중심. MonoBehaviour가 아니어서 화면 없이 테스트할 수 있다.
    /// 화면 쪽은 이벤트를 구독해 그리기만 한다.
    /// </summary>
    public class GameSession
    {
        const float AutoUpgradeInterval = 0.25f;
        const double CpsKeep = 0.8;

        public readonly BalanceConfig Config;
        public readonly PlayerState State;
        public readonly IReadOnlyList<ToolData> Tools;
        public readonly StrataModel Strata;
        public readonly MinerSquad Squad;

        /// 테스트용 자동 강화
        public bool AutoUpgrade;

        public event Action<BlockHit> OnBlockHit;
        public event Action<int> OnDepthChanged;

        float _clearDelay;
        float _secondTimer;
        float _autoTimer;
        double _earnedThisSecond;

        public GameSession(BalanceConfig config, PlayerState state, IReadOnlyList<ToolData> tools, Random rng)
        {
            Config = config;
            State = state;
            Tools = tools;
            Strata = new StrataModel(config, state, rng);
            Squad = new MinerSquad(this);
        }

        public void Tick(float dt)
        {
            // 줄이 다 깨지면 잠깐 뒤 한 칸 내려간다
            if (_clearDelay > 0f) _clearDelay -= dt;
            else if (!Strata.GetRow(State.depth).Alive) Descend();

            Squad.Tick(dt);

            if (AutoUpgrade)
            {
                _autoTimer -= dt;
                if (_autoTimer <= 0f)
                {
                    _autoTimer = AutoUpgradeInterval;
                    UpgradeSystem.TryBuyCheapest(Config, State);
                }
            }

            // 1초마다 cps = cps×0.8 + (지난 1초 획득)×0.2
            _secondTimer += dt;
            if (_secondTimer >= 1f)
            {
                State.cps = State.cps * CpsKeep + _earnedThisSecond / _secondTimer * (1 - CpsKeep);
                _earnedThisSecond = 0;
                _secondTimer = 0f;
            }
        }

        void Descend()
        {
            State.depth++;
            State.maxDepth = Math.Max(State.maxDepth, State.depth);
            Strata.DropAbove(State.depth);
            Squad.ResetTargets();
            _clearDelay = Config.rowClearDelay;
            OnDepthChanged?.Invoke(State.depth);
        }

        /// 모든 타격이 지나는 유일한 통로. 보상도 여기서만 준다.
        public void DamageBlock(int depth, int col, double amount)
        {
            if (!Strata.Damage(depth, col, amount, out BlockHit hit)) return;

            if (hit.destroyed)
            {
                OreData ore = Config.ores[hit.oreIndex];
                double gold = Formulas.BlockGold(Config, depth) * ore.goldMultiplier * Formulas.MoneyMultiplier(Config, State);
                State.cash += gold;
                _earnedThisSecond += gold;
                State.gems += ore.gems;
            }

            OnBlockHit?.Invoke(hit);
        }
    }
}
