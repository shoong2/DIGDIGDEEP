using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 광부 프리팹마다 붙는 연출 정보. 에디터의 MinerPrefabBuilder가 채운다.
    /// 공격 클립에서 도구가 블록에 닿는 순간(impactTime)을 알아야 MinerView가 타격 시점에 맞춰 틀 수 있다.
    /// </summary>
    public class MinerRig : MonoBehaviour
    {
        [Tooltip("Attack 상태 클립 길이(초)")]
        public float attackLength = 0.717f;
        [Tooltip("클립에서 도구가 블록에 닿는 순간(초)")]
        public float impactTime = 0.40f;
        [Tooltip("드릴처럼 휘두르지 않고 붙어서 계속 파는 도구")]
        public bool continuous;
        [Tooltip("등급 색을 칠할 도구 날")]
        public SpriteRenderer toolHead;
        [Tooltip("계속 파는 도구가 번갈아 보여 줄 두 번째 날 그림 (드릴이 도는 것처럼)")]
        public Sprite toolHeadAlt;
    }
}
