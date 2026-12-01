using System;
using System.Collections.Generic;

namespace DigDeep
{
    public readonly struct BlockHit
    {
        public readonly int depth, col, oreIndex;
        public readonly double damage;
        public readonly bool destroyed;
        /// 암반을 친 타격. col은 친 광부 쪽 칸(숫자 위치용)이고 체력은 한 덩어리를 공유한다
        public readonly bool bedrock;

        public BlockHit(int depth, int col, int oreIndex, double damage, bool destroyed, bool bedrock = false)
        {
            this.depth = depth;
            this.col = col;
            this.oreIndex = oreIndex;
            this.damage = damage;
            this.destroyed = destroyed;
            this.bedrock = bedrock;
        }
    }

    /// <summary>
    /// 지층의 논리 상태. 행은 처음 필요할 때 만들고 지나간 행은 버린다.
    /// 만든 행은 <see cref="PlayerState.savedRows"/>에 그대로 들어가므로
    /// 재실행해도 광석을 다시 뽑거나 체력이 회복되지 않는다.
    /// </summary>
    public class StrataModel
    {
        readonly BalanceConfig _cfg;
        readonly PlayerState _state;
        readonly Random _rng;
        readonly Dictionary<int, RowData> _rows = new Dictionary<int, RowData>();

        public int Cols => _cfg.cols;

        public StrataModel(BalanceConfig cfg, PlayerState state, Random rng)
        {
            _cfg = cfg;
            _state = state;
            _rng = rng;
            foreach (var r in state.savedRows) _rows[r.depth] = r;
        }

        public RowData GetRow(int depth)
        {
            if (_rows.TryGetValue(depth, out var row)) return row;
            row = Generate(depth);
            _rows.Add(depth, row);
            _state.savedRows.Add(row);
            return row;
        }

        RowData Generate(int depth)
        {
            var row = new RowData { depth = depth, blocks = new BlockData[_cfg.cols] };
            double baseHp = Formulas.BlockHp(_cfg, depth);

            if (_cfg.IsBedrockRow(depth))
            {
                // 가로 전체가 블록 하나. 체력은 [0]이 갖고 나머지 칸은 비워 둔다
                row.bedrock = true;
                double hp = Formulas.BedrockHp(_cfg, depth);
                row.blocks[0] = new BlockData { hp = hp, maxHp = hp };
                for (int c = 1; c < _cfg.cols; c++) row.blocks[c] = new BlockData();
                return row;
            }

            for (int c = 0; c < _cfg.cols; c++)
            {
                int ore = RollOre(_rng.NextDouble());
                double hp = baseHp * _cfg.ores[ore].hpMultiplier;
                row.blocks[c] = new BlockData { oreIndex = ore, hp = hp, maxHp = hp };
            }
            return row;
        }

        /// 칸마다 한 번 굴려 광석을 정한다. [0](흙)은 나머지 확률.
        public int RollOre(double roll)
        {
            double acc = 0;
            for (int i = 1; i < _cfg.ores.Length; i++)
            {
                acc += _cfg.ores[i].chance;
                if (roll < acc) return i;
            }
            return 0;
        }

        /// <returns>실제로 타격이 들어갔는지 (이미 깨진 칸, 지나간 행, 범위 밖은 false)</returns>
        public bool Damage(int depth, int col, double amount, out BlockHit hit)
        {
            hit = default;
            if (col < 0 || col >= _cfg.cols || depth < _state.depth) return false;

            RowData row = GetRow(depth);
            BlockData b = row.bedrock ? row.blocks[0] : row.blocks[col];
            if (b.hp <= 0) return false;

            b.hp = Math.Max(0, b.hp - amount);
            hit = new BlockHit(depth, col, b.oreIndex, amount, b.hp <= 0, row.bedrock);
            return true;
        }

        /// 이 칸에 아직 깨지지 않은 것이 있는지 (암반은 어느 칸이든 공유 체력으로 본다)
        public bool IsSolid(int depth, int col)
        {
            RowData row = GetRow(depth);
            return (row.bedrock ? row.blocks[0] : row.blocks[col]).hp > 0;
        }

        /// 환생: 만들어 둔 행을 전부 버린다
        public void Clear()
        {
            _rows.Clear();
            _state.savedRows.Clear();
        }

        /// 지나간 행을 메모리와 세이브에서 지운다.
        public void DropAbove(int depth)
        {
            for (int i = _state.savedRows.Count - 1; i >= 0; i--)
            {
                int d = _state.savedRows[i].depth;
                if (d >= depth) continue;
                _rows.Remove(d);
                _state.savedRows.RemoveAt(i);
            }
        }
    }
}
