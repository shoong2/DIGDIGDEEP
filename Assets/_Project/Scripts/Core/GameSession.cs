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
        /// 암반을 깼을 때 (깊이, 받은 보석)
        public event Action<int, int> OnBedrockBroken;
        /// 블록을 깨서 골드를 받았을 때 (깬 타격, 받은 골드). 연출용
        public event Action<BlockHit, double> OnGoldEarned;
        /// 환생했을 때 (받은 환생석). 화면은 지층을 처음부터 다시 그린다
        public event Action<int> OnRebirth;

        /// 탭 가속 게이지 (0~1). 화면을 두드리면 차고, 멈추면 천천히 빠진다
        public float TapHeat { get; private set; }
        /// 지금 공격 속도에 곱해지는 탭 가속 배율 (1 = 가속 없음)
        public float SpeedBoost => 1f + (Config.tapMaxBoost - 1f) * TapHeat;
        float _tapHold;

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

            if (_tapHold > 0f) _tapHold -= dt;
            else if (TapHeat > 0f) TapHeat = Math.Max(0f, TapHeat - Config.tapHeatDecay * dt);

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
        public bool CanPierce(int depth) => !Config.IsBedrockRow(depth);

        public bool CurrentRowIsBedrock => Config.IsBedrockRow(State.depth);

        // ─────────────────────────── 환생 ───────────────────────────

        /// 지금 환생하면 받을 환생석. 첫 암반을 깨기 전이면 0
        public int RebirthGain => Formulas.RebirthStones(Config, State.maxDepth);

        public bool CanRebirth => RebirthGain > 0;

        /// <summary>
        /// 깊이·골드·기본 강화·지층·초당 골드(cps)를 초기화하고 환생석을 받는다.
        /// 도구(장착+인벤토리), 보석, 환생석, 영구 강화는 유지된다.
        /// cps를 남기면 환생 직후 앱을 껐다 켤 때 이전 회차 수입 기준의 오프라인 보상이 나가므로 함께 지운다.
        /// </summary>
        /// <returns>받은 환생석. 조건 미달이면 0이고 아무것도 바뀌지 않는다</returns>
        public int Rebirth()
        {
            int gain = RebirthGain;
            if (gain <= 0) return 0;

            State.rebirthStones += gain;
            State.depth = 0;
            State.maxDepth = 0;
            State.cash = 0;
            State.lv = new StatLevels();
            State.cps = 0;
            Strata.Clear();
            Squad.ResetTargets();
            _earnedThisSecond = 0;
            _secondTimer = 0f;
            _clearDelay = 0f;

            OnRebirth?.Invoke(gain);
            return gain;
        }

        /// 화면 탭: 가속 게이지를 채운다
        public void Tap()
        {
            TapHeat = Math.Min(1f, TapHeat + Config.tapHeatPerTap);
            _tapHold = Config.tapHoldTime;
        }

        public void RaiseBlast(int depth, int col) => OnBlast?.Invoke(depth, col);

        /// 보석으로 도구를 count회 뽑는다. 얻은 개수를 돌려준다.
        public int PullTools(int count) => ToolInventory.Pull(Config, State, Rng, count, Tools.Count);

        /// 모든 타격이 지나는 유일한 통로. 보상도 여기서만 준다.
        public void DamageBlock(int depth, int col, double amount)
        {
            if (!Strata.Damage(depth, col, amount, out BlockHit hit)) return;

            if (hit.destroyed)
            {
                double baseGold = Formulas.BlockGold(Config, depth);
                int gems;
                if (hit.bedrock)
                {
                    baseGold *= Config.bossGoldMultiplier;
                    gems = Config.bossGems;
                }
                else
                {
                    OreData ore = Config.ores[hit.oreIndex];
                    baseGold *= ore.goldMultiplier;
                    gems = ore.gems;
                }
                double gold = baseGold * Formulas.MoneyMultiplier(Config, State);
                State.cash += gold;
                _lastGold = gold;
                // 초당 골드(오프라인 보상 기준)는 탭 가속을 뺀 방치 수입으로 잰다:
                // 가속 중에는 그만큼 자주 치므로 지금 배율로 나눠 평소 속도로 되돌린다
                _earnedThisSecond += gold / SpeedBoost;
                State.gems += gems;
                if (hit.bedrock) OnBedrockBroken?.Invoke(depth, gems);
            }

            OnBlockHit?.Invoke(hit);
            if (hit.destroyed) OnGoldEarned?.Invoke(hit, _lastGold);
        }

        double _lastGold;
    }
}
