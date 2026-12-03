using System;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 두 손으로 쥐는 도구(삽)의 자세와 공격 동작 값. 광부 프리팹의 MinerRig가 매 프레임 읽으므로,
    /// 플레이 중 이 에셋을 인스펙터에서 고치면 바로 화면에 반영되고 플레이가 끝나도 값이 남는다.
    /// 위치는 몸(P_Body) 기준이고, SPUM 캐릭터는 왼쪽을 본다 (x가 작을수록 앞).
    /// </summary>
    [CreateAssetMenu(menuName = "DigDeep/Miner Pose")]
    public class MinerPose : ScriptableObject
    {
        /// 공격 중 도구 경로의 한 점. 쉬는 자세에서 시작해 점들을 부드럽게 잇고, attackLength에 쉬는 자세로 돌아온다
        [Serializable]
        public struct Key
        {
            [Tooltip("공격 시작부터 시간(초)")] public float time;
            [Tooltip("쥐는 점이 앞으로 가는 거리 (월드 단위, 바라보는 쪽이 +)")] public float forward;
            [Tooltip("쥐는 점이 위로 가는 거리 (월드 단위)")] public float up;
            [Tooltip("도구 기울기(도). 0 = 날이 똑바로 아래, 90 = 날이 앞으로 수평")] public float tilt;

            public Key(float time, float forward, float up, float tilt)
            {
                this.time = time; this.forward = forward; this.up = up; this.tilt = tilt;
            }
        }

        [Header("쥐는 자세")]
        [Tooltip("자루 끝(쥐는 점) 위치. 몸(P_Body) 기준, x가 작을수록 앞 · y가 클수록 위")]
        public Vector2 holdOffset = new Vector2(-0.2f, 0.12f);
        [Tooltip("앞손이 잡는 자루 위치 (자루 끝에서 날 쪽으로)")]
        public float frontGrip = 0.08f;
        [Tooltip("뒷손이 잡는 자루 위치 (자루 끝에서 날 쪽으로)")]
        public float backGrip = 0.22f;
        [Tooltip("쉬는 자세의 도구 기울기(도)")]
        public float holdTilt = 20f;
        [Tooltip("허리를 앞으로 굽히는 각도(도)")]
        public float leanAngle = 20f;
        [Tooltip("손이 잡을 곳에 닿지 않을 때 팔을 몸에서 끌어낼 수 있는 최대 거리. 크면 팔이 몸에서 떨어져 보인다")]
        public float maxStretch = 0.06f;

        [Header("공격 동작")]
        [Tooltip("공격 한 번의 길이(초). 공격 속도가 빨라지면 같이 빨라진다")]
        public float attackLength = 0.7f;
        [Tooltip("블록이 깎이는 순간(초). 경로에서 날이 땅에 박히는 점의 시간과 맞춘다")]
        public float impactTime = 0.28f;
        public Key[] attackPath =
        {
            new Key(0.16f, -0.06f,  0.12f,  5f),   // 들어 올림
            new Key(0.28f,  0.04f, -0.08f, 30f),   // 앞 아래로 꽂기 (impactTime)
            new Key(0.40f, -0.19f, -0.26f, 60f),   // 자루를 눌러 지렛대처럼 날을 젖힘
            new Key(0.54f, -0.05f,  0.05f, 85f),   // 흙을 뜬 날을 가슴 높이로
        };

        [Header("흙 던지기")]
        [Tooltip("공격 중 흙을 던지는 순간(초). 0 이하면 던지지 않는다. 경로에서 날을 들어 올리는 점 근처로 맞춘다")]
        public float tossTime = 0.5f;
        [Tooltip("흙이 나오는 날 끝 위치 (자루 끝에서 날 쪽으로)")]
        public float bladeTip = 0.42f;

        [Header("미리보기 (플레이 중 자세를 멈춰 놓고 고칠 때)")]
        [Tooltip("켜면 모든 삽 광부가 아래 시간의 자세로 멈춘다")]
        public bool freezePreview;
        [Tooltip("멈춰 볼 공격 시간(초). 음수면 쉬는 자세")]
        public float previewTime = -1f;
    }
}
