namespace DigDeep
{
    /// <summary>
    /// 도구의 타격 모양 (전략 패턴). 새 도구 = 패턴 클래스 하나 + <see cref="ToolData"/> 에셋 하나.
    /// 삽·드릴·다이너마이트는 2단계에서 추가한다.
    /// </summary>
    public abstract class ToolPattern
    {
        static readonly ToolPattern Single = new SinglePattern();

        public abstract void Strike(GameSession session, int depth, int col, double damage);

        public static ToolPattern Get(ToolPatternKind kind)
        {
            switch (kind)
            {
                default: return Single;
            }
        }
    }

    /// <summary>곡괭이: (d, c) 한 칸.</summary>
    public class SinglePattern : ToolPattern
    {
        public override void Strike(GameSession session, int depth, int col, double damage)
            => session.DamageBlock(depth, col, damage);
    }
}
