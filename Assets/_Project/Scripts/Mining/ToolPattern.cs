namespace DigDeep
{
    /// <summary>
    /// 도구의 타격 모양 (전략 패턴). 새 도구 = 패턴 클래스 하나 + <see cref="ToolData"/> 에셋 하나.
    /// 현재 행 d, 타겟 열 c 기준으로 어느 칸에 얼마를 넣을지만 정한다.
    /// 범위 밖·이미 깨진 칸은 <see cref="GameSession.DamageBlock"/>이 알아서 무시한다.
    /// </summary>
    public abstract class ToolPattern
    {
        static readonly ToolPattern Single = new SinglePattern();
        static readonly ToolPattern Wide = new WidePattern();
        static readonly ToolPattern Deep = new DeepPattern();
        static readonly ToolPattern Blast = new BlastPattern();

        public abstract void Strike(GameSession session, int depth, int col, double damage);

        public static ToolPattern Get(ToolPatternKind kind)
        {
            switch (kind)
            {
                case ToolPatternKind.Wide:  return Wide;
                case ToolPatternKind.Deep:  return Deep;
                case ToolPatternKind.Blast: return Blast;
                default:                    return Single;
            }
        }
    }

    /// <summary>곡괭이: (d, c) 한 칸.</summary>
    public class SinglePattern : ToolPattern
    {
        public override void Strike(GameSession session, int depth, int col, double damage)
            => session.DamageBlock(depth, col, damage);
    }

    /// <summary>삽: (d, c-1), (d, c), (d, c+1).</summary>
    public class WidePattern : ToolPattern
    {
        public override void Strike(GameSession session, int depth, int col, double damage)
        {
            for (int c = col - 1; c <= col + 1; c++) session.DamageBlock(depth, c, damage);
        }
    }

    /// <summary>드릴: (d, c)×1, (d+1, c)×0.75, (d+2, c)×0.5. 아래로 관통하되 암반은 넘지 않는다.</summary>
    public class DeepPattern : ToolPattern
    {
        public const int Reach = 3;
        public const double FalloffPerRow = 0.25;

        public override void Strike(GameSession session, int depth, int col, double damage)
        {
            for (int k = 0; k < Reach; k++)
            {
                if (k > 0 && !session.CanPierce(depth + k)) break;
                session.DamageBlock(depth + k, col, damage * (1 - k * FalloffPerRow));
            }
        }
    }

    /// <summary>다이너마이트: (d ~ d+1) × (c-1 ~ c+1) 3×2 폭발.</summary>
    public class BlastPattern : ToolPattern
    {
        public override void Strike(GameSession session, int depth, int col, double damage)
        {
            session.RaiseBlast(depth, col);
            for (int k = 0; k < 2; k++)
            {
                if (k > 0 && !session.CanPierce(depth + k)) break;
                for (int c = col - 1; c <= col + 1; c++) session.DamageBlock(depth + k, c, damage);
            }
        }
    }
}
