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
        /// 한 번에 내려갈 수 있는 최대 줄 수 (드릴은 3줄까지 뚫으므로 넉넉히)
        const int MaxDropPerTick = 8;

        public readonly BalanceConfig Config;
        public readonly PlayerState State;
        public readonly IReadOnlyList<ToolData> Tools;
        public readonly StrataModel Strata;
        public readonly MinerSquad Squad;
        public readonly Random Rng;

        /// 테스트용 자동 강화
        public bool AutoUpgrade;

        public event Action<BlockHit> OnBlockHit;
        public event Action<int> OnDepthChanged;
        /// 다이너마이트가 터진 칸 (depth, col). 연출용
        public event Action<int, int> OnBlast;

        float _clearDelay;
        float _secondTimer;
        float _autoTimer;
        double _earnedThisSecond;

        public GameSession(BalanceConfig config, PlayerState state, IReadOnlyList<ToolData> tools, Random rng)
        {
            Config = config;
            State = state;
            Tools = tools;
            Rng = rng;
            Strata = new StrataModel(config, state, rng);
            Squad = new MinerSquad(this);
        }

        public void Tick(float dt)
        {
            // 줄이 다 깨지면 잠깐 뒤 내려간다. 드릴·다이너마이트가 아래 줄까지 이미 비웠다면
            // 한 줄씩 멈추지 않고 남은 블록이 있는 줄까지 한 번에 내려간다.
            if (_clearDelay > 0f) _clearDelay -= dt;
            else
            {
                int guard = MaxDropPerTick;
                while (guard-- > 0 && !Strata.GetRow(State.depth).Alive) Descend();
            }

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

        /// 드릴·다이너마이트가 이 행까지 뚫고 들어갈 수 있는지. 암반(3단계)은 막는다.
        public bool CanPierce(int depth) => true;

        public void RaiseBlast(int depth, int col) => OnBlast?.Invoke(depth, col);

        /// 보석으로 도구를 count회 뽑는다. 얻은 개수를 돌려준다.
        public int PullTools(int count) => ToolInventory.Pull(Config, State, Rng, count, Tools.Count);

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
