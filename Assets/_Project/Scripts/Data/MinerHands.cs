using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 광부 두 팔과 어깨 보호대의 미세 조정. 광부 프리팹의 MinerRig가 매 프레임 읽으므로,
    /// 플레이 중 이 에셋을 인스펙터에서 고치면 바로 화면에 반영되고 플레이가 끝나도 값이 남는다.
    /// 뒤 = 오른팔(몸 뒤쪽), 앞 = 왼팔(몸 앞쪽). 위치 x는 바라보는 쪽이 +, 각도는 바라보는 쪽 위로 드는 방향이 +.
    /// 팔과 어깨 보호대는 따로 움직인다.
    /// </summary>
    [CreateAssetMenu(menuName = "DigDeep/Miner Hands")]
    public class MinerHands : ScriptableObject
    {
        [Header("뒤 (오른팔)")]
        [Tooltip("손이 갈 곳을 옮긴다 (월드 단위). 팔이 이 점을 향해 돈다")]
        public Vector2 backOffset;
        [Tooltip("손을 맞춘 뒤 팔만 어깨 축으로 더 돌린다(도)")]
        public float backAngle;
        [Tooltip("어깨 보호대 위치 이동 (월드 단위). 팔과 상관없이 원래 자리에서 옮긴다")]
        public Vector2 backShoulderOffset;
        [Tooltip("어깨 보호대 회전(도). 보호대 자신의 중심에서 돈다")]
        public float backShoulderAngle;

        [Header("앞 (왼팔)")]
        public Vector2 frontOffset;
        public float frontAngle;
        public Vector2 frontShoulderOffset;
        public float frontShoulderAngle;

        [Tooltip("손이 목표에 닿지 않을 때 팔을 끌어당길 수 있는 최대 거리(월드 단위)")]
        public float maxStretch = 0.2f;

        public Vector2 Offset(int arm) => arm == 0 ? backOffset : frontOffset;
        public float Angle(int arm) => arm == 0 ? backAngle : frontAngle;
        public Vector2 ShoulderOffset(int arm) => arm == 0 ? backShoulderOffset : frontShoulderOffset;
        public float ShoulderAngle(int arm) => arm == 0 ? backShoulderAngle : frontShoulderAngle;
    }
}
