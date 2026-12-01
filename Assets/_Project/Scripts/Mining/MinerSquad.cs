using System;

namespace DigDeep
{
    /// <summary>광부 한 명의 실행 중 상태. 장착 칸 번호와 1:1이며 저장하지 않는다.</summary>
    public class Miner
    {
        /// 칸 단위 가로 위치. 칸 c의 중앙은 c + 0.5
        public float x;
        public int targetCol = -1;
        public float cooldown;
        /// 1 = 방금 휘두름, 0 = 대기. 화면 애니메이션용
        public float swing;
    }

    /// <summary>
    /// 장착한 도구 수만큼의 광부가 타겟을 고르고, 이동하고, 휘두른다.
    /// 장착 칸 i가 비어 있으면 광부 i는 쉰다.
    /// </summary>
    public class MinerSquad
    {
        const float ArriveDistance = 0.08f;
        const float SwingFadePerSecond = 4f;

        readonly GameSession _session;
        public readonly Miner[] Miners = new Miner[PlayerState.EquipSlots];

        public MinerSquad(GameSession session)
        {
            _session = session;
            for (int i = 0; i < Miners.Length; i++) Miners[i] = new Miner { x = 2f + i * 1.5f };
        }

        public void ResetTargets()
        {
            foreach (var m in Miners) m.targetCol = -1;
        }

        public void Tick(float dt)
        {
            PlayerState state = _session.State;
            BalanceConfig cfg = _session.Config;
            RowData row = _session.Strata.GetRow(state.depth);

            for (int i = 0; i < Miners.Length; i++)
            {
                if (state.equipped[i].IsEmpty) continue;

                Miner m = Miners[i];
                m.swing = Math.Max(0f, m.swing - dt * SwingFadePerSecond);
                m.cooldown -= dt;

                if (m.targetCol < 0 || row.blocks[m.targetCol].hp <= 0) m.targetCol = PickTarget(row, i);
                if (m.targetCol < 0) continue;

                float tx = m.targetCol + 0.5f + SharedTargetOffset(i);
                float gap = tx - m.x;
                m.x += Math.Sign(gap) * Math.Min(Math.Abs(gap), cfg.minerMoveSpeed * dt);

                if (Math.Abs(tx - m.x) >= ArriveDistance || m.cooldown > 0f) continue;

                ToolSlot slot = state.equipped[i];
                ToolData tool = _session.Tools[slot.typeIndex];
                m.cooldown = Formulas.SwingInterval(cfg, state, tool);
                m.swing = 1f;
                ToolPattern.Get(tool.pattern).Strike(
                    _session, state.depth, m.targetCol, Formulas.ToolDamage(cfg, state, slot, tool));
            }
        }

        /// 살아 있는 칸 중 내 위치와 가장 가까운 칸. 다른 광부가 노리는 칸은 멀게 쳐서 흩어지게 한다.
        public int PickTarget(RowData row, int minerIndex)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int c = 0; c < row.blocks.Length; c++)
            {
                if (row.blocks[c].hp <= 0) continue;
                float d = Math.Abs(c + 0.5f - Miners[minerIndex].x);
                if (IsTaken(c, minerIndex)) d += _session.Config.takenTargetPenalty;
                if (d < bestDistance) { bestDistance = d; best = c; }
            }
            return best;
        }

        /// 같은 칸을 노리는 광부들이 한 점에 겹쳐 서지 않게 좌우로 벌린다 (남은 블록이 하나일 때 등).
        /// 앞 번호 광부는 가운데, 다음부터 왼쪽·오른쪽 순.
        float SharedTargetOffset(int index)
        {
            int before = 0;
            for (int j = 0; j < index; j++)
                if (!_session.State.equipped[j].IsEmpty && Miners[j].targetCol == Miners[index].targetCol) before++;
            return before == 0 ? 0f : (before % 2 == 1 ? -SharedSpread : SharedSpread);
        }

        const float SharedSpread = 0.3f;

        bool IsTaken(int col, int except)
        {
            for (int j = 0; j < Miners.Length; j++)
                if (j != except && !_session.State.equipped[j].IsEmpty && Miners[j].targetCol == col)
                    return true;
            return false;
        }
    }
}
