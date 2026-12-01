using UnityEngine;

namespace DigDeep
{
    /// 격자 위 타격 모양
    public enum ToolPatternKind
    {
        Single,   // 곡괭이: 한 칸
        Wide,     // 삽: 좌우 3칸
        Deep,     // 드릴: 아래로 3칸 관통
        Blast,    // 다이너마이트: 3×2 폭발
    }

    /// <summary>도구 종류 하나. 새 도구 = 이 에셋 하나 + 패턴 클래스 하나.</summary>
    [CreateAssetMenu(menuName = "DIGDIGDEEP/Tool Data")]
    public class ToolData : ScriptableObject
    {
        public string displayName = "곡괭이";
        public string description = "한 칸을 세게";
        [Tooltip("초당 휘두르기 횟수")]
        public float rate = 2.4f;
        public float damageMultiplier = 1f;
        public ToolPatternKind pattern = ToolPatternKind.Single;
        [Tooltip("암반(3단계)에서는 패턴 대신 이 배율로 친다")]
        public float bossMultiplier = 1f;
    }
}
