using UnityEngine;

namespace DigDeep
{
    /// 타격 모양. 나머지 3종은 2단계에서 추가한다.
    public enum ToolPatternKind { Single }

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
    }
}
