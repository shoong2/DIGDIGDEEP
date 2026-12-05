using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 광부 프리팹마다 붙는 연출 정보. 에디터의 MinerPrefabBuilder가 채운다.
    /// 공격 클립에서 도구가 블록에 닿는 순간(impactTime)을 알아야 MinerView가 타격 시점에 맞춰 틀 수 있다.
    ///
    /// 자세 덧입히기: SPUM 동작은 한 손용이라, 애니메이션이 끝난 뒤(LateUpdate) 자세를 고친다.
    /// - 허리 굽히기(삽): 몸통(leanBody)을 앞으로 leanAngle만큼 숙인다.
    /// - 팔 뻗기: 각 팔을 어깨를 축으로 돌려 손이 handTargets에 닿게 한다 (삽: 뒷손이 자루를 잡음).
    ///   팔꿈치가 없어 팔 길이가 고정이므로, 손이 닿지 않으면 팔째로 조금 끌어당긴다.
    /// - 앞에 모아 쥐기(드릴·삽): 도구를 몸 앞 한 점(holdPoint)에서 아래로 세운다.
    /// - 도구 움직임(삽): 공격 중에는 쥔 점을 축으로 도구를 attackPath를 따라 움직인다 (퍼내기). MinerView가 attackTime을 넣는다.
    /// pose 에셋이 있으면 자세 값을 매 프레임 그 에셋에서 읽는다 (플레이 중 인스펙터로 조정).
    /// 몸통·팔의 위치·각도는 SPUM 클립이 매 프레임 다시 쓰므로 여기서 바꿔도 쌓이지 않는다.
    /// </summary>
    [DefaultExecutionOrder(100)]   // MinerView(공격 시간을 넣음)와 애니메이터가 끝난 뒤에 자세를 고친다
    public class MinerRig : MonoBehaviour
    {
        // 연출(DebrisFX)이 듣는 순간들. 게임 판정과는 상관없는 화면용 신호다
        /// 삽이 흙을 떠 올린 순간 (날 끝 월드 위치, 바라보는 쪽 x 부호)
        public static event System.Action<Vector3, float> Tossed;
        /// 불꽃을 튀기는 도구(곡괭이)가 블록에 닿는 순간 (날 위치)
        public static event System.Action<Vector3> Struck;
        /// 휘두르는 도구가 블록에 닿는 순간 (도구 종류, 날 위치). 도구별 타격음용
        public static event System.Action<ToolPatternKind, Vector3> Impact;
        /// 드릴이 파는 동안 일정 간격으로 (드릴 끝 위치)
        public static event System.Action<Vector3> Drilling;
        const float DustInterval = 0.08f;

        [Tooltip("이 광부의 도구 종류 (도구별 소리를 고를 때 쓴다)")]
        public ToolPatternKind kind;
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
        [Tooltip("블록에 닿는 순간을 알려 불꽃을 튀긴다 (곡괭이: 암반에서)")]
        public bool sparks;
        /// 드릴이 지금 파는 중인지. MinerView가 매 프레임 넣는다
        [System.NonSerialized] public bool drilling;

        [Header("허리 굽히기 (leanBody를 비우면 쓰지 않는다)")]
        [Tooltip("앞으로 숙일 몸통 (SPUM P_Body)")]
        public Transform leanBody;
        [Tooltip("앞으로 숙이는 각도(도). 바라보는 방향 쪽으로 숙인다")]
        public float leanAngle;

        [Header("팔 뻗기 (arms를 비우면 쓰지 않는다)")]
        [Tooltip("어깨를 축으로 돌릴 팔들")]
        public Transform[] arms;
        [Tooltip("각 팔의 손 위치 (arms와 같은 순서)")]
        public Transform[] hands;
        [Tooltip("각 손이 갈 곳 (arms와 같은 순서). 비어 있으면 holdPoint")]
        public Transform[] handTargets;
        [Tooltip("각 팔의 어깨 보호대: 팔과 같이 돌면 얼굴을 가리므로 제자리에 둔다 (없으면 비움)")]
        public Transform[] shoulderPads;
        [Tooltip("손이 목표에 닿지 않을 때 팔을 끌어당길 수 있는 최대 거리(월드 단위)")]
        public float maxStretch = 0.2f;
        [Tooltip("손 위치·팔 각도 미세 조정 에셋 (있으면 매 프레임 읽는다)")]
        public MinerHands handTweak;

        [Header("앞에 모아 쥐기 (holdPoint를 비우면 쓰지 않는다)")]
        [Tooltip("두 손이 모이고 도구를 쥐는 점 (몸에 붙어 있어 숨쉬기 동작을 따라간다)")]
        public Transform holdPoint;
        [Tooltip("도구 (원점 = 쥐는 곳, 위쪽 = 날 방향)")]
        public Transform tool;

        [Header("도구 움직임 (holdPoint가 있을 때)")]
        [Tooltip("쉬는 자세의 기울기(도). 0 = 날이 똑바로 아래, +면 날이 바라보는 쪽으로")]
        public float holdTilt;
        [Tooltip("공격 중 도구 경로. 쉬는 자세에서 시작해 이 점들을 부드럽게 잇고 attackLength에 쉬는 자세로 돌아온다")]
        public MinerPose.Key[] attackPath;
        /// 공격 클립 재생 위치(초). 음수면 공격 중이 아님. MinerView가 매 프레임 넣는다
        [System.NonSerialized] public float attackTime = -1f;

        [Header("자세 에셋 (있으면 위 값 대신 매 프레임 이 에셋 값을 쓴다)")]
        public MinerPose pose;
        [Tooltip("앞손·뒷손이 잡는 자루 위의 점 (pose의 frontGrip·backGrip으로 옮긴다)")]
        public Transform frontGripPoint, backGripPoint;

        Vector3[] _padLocalPos;
        Quaternion[] _padLocalRot;

        void LateUpdate() => ApplyPose();

        /// 애니메이션이 정한 자세 위에 허리 굽히기 → 팔 뻗기 → 도구 세우기를 차례로 덧입힌다.
        public void ApplyPose()
        {
            float time = attackTime;
            if (pose != null)
            {
                SyncPose();
                if (pose.freezePreview) time = pose.previewTime;
            }
            float prev = _lastAttackTime;
            _lastAttackTime = attackTime;
            // 공격 시간이 mark를 막 지났는지 (새 공격이 시작돼 시간이 되돌아간 경우 포함)
            bool Crossed(float mark) => mark > 0f && attackTime >= mark && (prev < mark || prev > attackTime);
            bool toss = pose != null && !pose.freezePreview && pose.tossTime > 0f && Crossed(pose.tossTime);
            bool impact = !continuous && !(pose != null && pose.freezePreview) && Crossed(impactTime);
            bool strike = sparks && impact;
            if (leanBody != null)
            {
                // 애니메이션이 이번 프레임에 몸통 회전을 쓰지 않았으면 (쓰는 곡선이 없는 클립) 지난 프레임에
                // 숙인 각도가 그대로 남아 있다: 숙이기 전으로 되돌려야 매 프레임 쌓여 빙글빙글 돌지 않는다
                if (_leaned && leanBody.localRotation == _afterLean) leanBody.localRotation = _beforeLean;
                _leaned = false;
                if (leanAngle != 0f)
                {
                    _beforeLean = leanBody.localRotation;
                    // SPUM은 +x 크기에서 왼쪽을 본다: 앞으로 숙이기 = 반시계. 좌우가 뒤집히면 반대로
                    float sign = Mathf.Sign(leanBody.lossyScale.x);
                    leanBody.RotateAround(leanBody.position, Vector3.forward, leanAngle * sign);
                    _afterLean = leanBody.localRotation;
                    _leaned = true;
                }
            }
            bool hold = holdPoint != null && tool != null;
            Vector3 at = Vector3.zero;
            Quaternion down = Quaternion.identity;
            if (hold)
            {
                // SPUM은 +x 크기에서 왼쪽을 본다. 앞 = 바라보는 쪽
                float face = Mathf.Sign(transform.lossyScale.x);
                Vector3 p = PathAt(time);   // (앞으로, 위로, 기울기)
                at = holdPoint.position + new Vector3(-face * p.x, p.y, 0f);
                down = Quaternion.Euler(0f, 0f, 180f - face * p.z);   // 180 = 날이 똑바로 아래
            }
            // 손이 도구 위 점을 잡을 수 있으니 도구를 먼저 놓고, 팔을 돌린 뒤 다시 놓는다
            // (도구가 팔에 달려 있어 팔을 돌리면 같이 움직이기 때문)
            if (hold) tool.SetPositionAndRotation(at, down);
            if (arms != null && hands != null) ReachArms();
            if (hold) tool.SetPositionAndRotation(at, down);
            if (toss && hold && Tossed != null)
                Tossed(tool.TransformPoint(0f, pose.bladeTip, 0f), -Mathf.Sign(transform.lossyScale.x));   // SPUM: +x 크기 = 왼쪽(-x)을 봄
            if (strike && toolHead != null) Struck?.Invoke(toolHead.bounds.center);
            if (impact && Impact != null) Impact(kind, toolHead != null ? toolHead.bounds.center : transform.position);
            EmitDust();
        }

        float _dustTimer;

        void EmitDust()
        {
            if (!drilling || toolHead == null) { _dustTimer = 0f; return; }
            _dustTimer -= Time.deltaTime;
            if (_dustTimer > 0f) return;
            _dustTimer = DustInterval;
            Bounds b = toolHead.bounds;   // 드릴은 아래로 세워져 있어 날 그림의 아래 끝이 드릴 끝이다
            Drilling?.Invoke(new Vector3(b.center.x, b.min.y, 0f));
        }

        float _lastAttackTime = -1f;
        bool _leaned;
        Quaternion _beforeLean, _afterLean;
        Vector2[] _targets;

        /// 자세 에셋 값을 이 광부에 옮긴다. MinerView도 impactTime·attackLength를 읽으므로 같이 맞춘다
        void SyncPose()
        {
            if (holdPoint != null) holdPoint.localPosition = pose.holdOffset;
            if (frontGripPoint != null) frontGripPoint.localPosition = new Vector3(0f, pose.frontGrip, 0f);
            if (backGripPoint != null) backGripPoint.localPosition = new Vector3(0f, pose.backGrip, 0f);
            holdTilt = pose.holdTilt;
            leanAngle = pose.leanAngle;
            maxStretch = pose.maxStretch;
            attackLength = Mathf.Max(0.05f, pose.attackLength);
            impactTime = Mathf.Clamp(pose.impactTime, 0f, attackLength);
            attackPath = pose.attackPath;
        }

        /// 공격 시간 t(초)의 도구 자세 (앞으로, 위로, 기울기). 공격 중이 아니면 쉬는 자세
        public Vector3 PathAt(float t)
        {
            if (attackPath == null || attackPath.Length == 0 || t < 0f) return new Vector3(0f, 0f, holdTilt);
            var from = new MinerPose.Key(0f, 0f, 0f, holdTilt);
            for (int i = 0; i <= attackPath.Length; i++)
            {
                MinerPose.Key to = i < attackPath.Length ? attackPath[i] : new MinerPose.Key(attackLength, 0f, 0f, holdTilt);
                if (t <= to.time)
                {
                    float span = to.time - from.time;
                    float u = span > 0f ? Mathf.Clamp01((t - from.time) / span) : 1f;
                    u = u * u * (3f - 2f * u);   // 부드럽게 출발·도착
                    return new Vector3(Mathf.Lerp(from.forward, to.forward, u), Mathf.Lerp(from.up, to.up, u), Mathf.Lerp(from.tilt, to.tilt, u));
                }
                from = to;
            }
            return new Vector3(0f, 0f, holdTilt);
        }

        void ReachArms()
        {
            float face = Mathf.Sign(transform.lossyScale.x);
            // 목표가 도구 위 점이면 앞 팔을 돌릴 때 같이 움직이므로, 모든 목표를 먼저 읽어 둔다
            if (_targets == null || _targets.Length != arms.Length) _targets = new Vector2[arms.Length];
            for (int i = 0; i < arms.Length; i++)
            {
                Transform goal = handTargets != null && i < handTargets.Length && handTargets[i] != null ? handTargets[i] : holdPoint;
                _targets[i] = goal != null ? (Vector2)goal.position : new Vector2(float.NaN, 0f);
                if (goal != null && handTweak != null)
                {
                    Vector2 o = handTweak.Offset(i);
                    _targets[i] += new Vector2(-face * o.x, o.y);   // SPUM: +x 크기 = 왼쪽(-x)을 봄
                }
            }
            for (int i = 0; i < arms.Length && i < hands.Length; i++)
            {
                Transform arm = arms[i], hand = hands[i];
                Vector2 target = _targets[i];
                if (arm == null || hand == null || float.IsNaN(target.x)) continue;
                Transform pad = shoulderPads != null && i < shoulderPads.Length ? shoulderPads[i] : null;
                Vector3 padPos = Vector3.zero;
                Quaternion padRot = Quaternion.identity;
                if (pad != null)
                {
                    // 보호대는 애니메이션이 움직이지 않으므로 매번 원래 자리에서 시작해야 어긋남이 쌓이지 않는다
                    CachePads();
                    pad.SetLocalPositionAndRotation(_padLocalPos[i], _padLocalRot[i]);
                    padPos = pad.position; padRot = pad.rotation;
                }

                Vector2 shoulder = arm.position;
                float delta = Vector2.SignedAngle((Vector2)hand.position - shoulder, target - shoulder);
                arm.RotateAround(arm.position, Vector3.forward, delta);
                Vector2 gap = target - (Vector2)hand.position;
                arm.position += (Vector3)Vector2.ClampMagnitude(gap, handTweak != null ? handTweak.maxStretch : maxStretch);
                // 조정 각도: 팔만 어깨 축에서 더 돌린다 (바라보는 쪽으로 들어 올림이 +)
                float extra = handTweak != null ? -face * handTweak.Angle(i) : 0f;
                if (extra != 0f) arm.RotateAround(arm.position, Vector3.forward, extra);

                // 어깨 보호대는 팔과 따로: 원래 자리에 둔 뒤 조정 값만큼 옮기고 자기 중심에서 돌린다
                if (pad != null)
                {
                    pad.SetPositionAndRotation(padPos, padRot);
                    if (handTweak != null)
                    {
                        Vector2 o = handTweak.ShoulderOffset(i);
                        pad.position += new Vector3(-face * o.x, o.y, 0f);
                        float a = handTweak.ShoulderAngle(i);
                        if (a != 0f) pad.RotateAround(pad.position, Vector3.forward, -face * a);
                    }
                }
            }
        }

        void CachePads()
        {
            if (_padLocalPos != null) return;
            _padLocalPos = new Vector3[shoulderPads.Length];
            _padLocalRot = new Quaternion[shoulderPads.Length];
            for (int i = 0; i < shoulderPads.Length; i++)
            {
                if (shoulderPads[i] == null) continue;
                _padLocalPos[i] = shoulderPads[i].localPosition;
                _padLocalRot[i] = shoulderPads[i].localRotation;
            }
        }
    }
}
