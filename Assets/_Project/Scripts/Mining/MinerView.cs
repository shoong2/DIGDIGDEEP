using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace DigDeep
{
    /// <summary>
    /// 광부 분대를 SPUM 캐릭터 프리팹으로 그린다. 도구 종류마다 다른 캐릭터·동작을 쓰고, 장착 칸이 빈 광부는 숨긴다.
    /// 애니메이션 전환은 애니메이터 전환선 없이 여기서 직접 Play 한다:
    /// 움직이면 Move, 서 있으면 Idle, 다음 타격이 다가오면 Attack을 미리 틀어
    /// 도구가 닿는 순간(MinerRig.impactTime)이 실제로 블록이 깎이는 순간과 맞게 한다.
    /// 드릴처럼 계속 파는 도구는 휘두르지 않고 몸을 떨며 날을 돌린다.
    /// </summary>
    public class MinerView : MonoBehaviour
    {
        const float Scale = 1.4f;              // SPUM 캐릭터(약 0.66칸)를 한 칸 가까이로
        const float LabelY = 1.05f;
        const int Order = 10;
        const float MoveEpsilon = 0.002f;      // 한 프레임에 이만큼 넘게 움직이면 걷는 중
        const float DrillShake = 0.018f;       // 드릴로 파는 동안 몸 떨림(칸)
        const float DrillSpinInterval = 0.05f; // 드릴 날 그림을 바꾸는 간격(초)

        static readonly int IdleState = Animator.StringToHash("Idle");
        static readonly int MoveState = Animator.StringToHash("Move");
        static readonly int AttackState = Animator.StringToHash("Attack");

        [SerializeField] GameController game;
        [SerializeField] TMP_FontAsset font;
        [Tooltip("ToolPatternKind 순서: 곡괭이, 삽, 드릴, 다이너마이트")]
        [SerializeField] GameObject[] minerPrefabs;

        class Figure
        {
            public Transform root, body;
            public MinerRig rig;
            public Animator anim;
            public Sprite headMain;
            public TextMeshPro label;
            public int kind = -1;       // 지금 보이는 도구 종류 (바뀌면 캐릭터를 갈아 끼운다)
            public int shownKey = -1;   // 등급·종류가 바뀔 때만 다시 칠한다
            public float y, vy;         // 화면상 발 높이와 낙하 속도
            public bool placed;
            public float lastX, lastSwing;
            public int facing = 1;      // SPUM 캐릭터는 왼쪽을 본다: 1 = 왼쪽, -1 = 오른쪽
            public int loopState;       // 지금 틀고 있는 Idle/Move
            public float attackT = -1f; // 공격 클립 재생 위치(초). 음수면 공격 중이 아님
            public float sinceHit = 99f, spin;
        }

        Figure[] _figures;
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _figures = new Figure[PlayerState.EquipSlots];
            for (int i = 0; i < _figures.Length; i++) _figures[i] = Build(i);
            _session.OnRebirth += HandleRebirth;
        }

        void OnDestroy()
        {
            if (_session != null) _session.OnRebirth -= HandleRebirth;
        }

        /// 환생하면 지상에 바로 선다 (깊은 곳에서 떨어지는 게 아니라 위로 올라가므로)
        void HandleRebirth(int gain)
        {
            foreach (var f in _figures) f.placed = false;
        }

        Figure Build(int index)
        {
            var f = new Figure();
            f.root = new GameObject("Miner" + (index + 1)).transform;
            f.root.SetParent(transform, false);

            var labelGo = new GameObject("Grade");
            labelGo.transform.SetParent(f.root, false);
            labelGo.transform.localPosition = new Vector3(0f, LabelY, 0f);
            f.label = labelGo.AddComponent<TextMeshPro>();
            if (font != null) f.label.font = font;
            f.label.fontSize = 2f;
            f.label.alignment = TextAlignmentOptions.Center;
            f.label.color = Color.white;
            f.label.outlineWidth = 0.2f;
            f.label.outlineColor = new Color(0f, 0f, 0f, 0.6f);
            f.label.rectTransform.sizeDelta = new Vector2(1f, 0.4f);
            f.label.sortingOrder = Order + 6;
            return f;
        }

        /// 도구 종류에 맞는 캐릭터로 갈아 끼운다.
        void SetKind(Figure f, int kind)
        {
            if (f.body != null) Destroy(f.body.gameObject);
            f.kind = kind;
            GameObject body = Instantiate(minerPrefabs[Mathf.Clamp(kind, 0, minerPrefabs.Length - 1)], f.root, false);
            f.body = body.transform;
            f.rig = body.GetComponent<MinerRig>();
            f.anim = body.GetComponentInChildren<Animator>();
            f.headMain = f.rig.toolHead.sprite;
            foreach (var group in body.GetComponentsInChildren<SortingGroup>()) group.sortingOrder = Order;
            f.attackT = -1f;
            f.loopState = 0;
            f.shownKey = -1;
        }

        const float Gravity = 60f;      // 칸/초². 2칸을 약 0.26초에 떨어진다
        const float ClimbSpeed = 14f;   // 칸/초. 구멍에서 옆 블록 위로 올라설 때

        /// 바닥보다 위에 있으면 중력으로 떨어지고, 아래에 있으면(옆 블록으로 옮겨 감) 빠르게 올라선다.
        static float Settle(float y, ref float vy, float ground, float dt)
        {
            if (y > ground)
            {
                vy -= Gravity * dt;
                y += vy * dt;
                if (y <= ground) { y = ground; vy = 0f; }
            }
            else
            {
                vy = 0f;
                y = Mathf.MoveTowards(y, ground, ClimbSpeed * dt);
            }
            return y;
        }

        void LateUpdate()
        {
            if (_session == null) return;
            PlayerState state = _session.State;
            float half = _session.Config.cols * 0.5f;
            float dt = Time.deltaTime;

            for (int i = 0; i < _figures.Length; i++)
            {
                Figure f = _figures[i];
                ToolSlot slot = state.equipped[i];
                bool active = !slot.IsEmpty;
                if (f.root.gameObject.activeSelf != active) f.root.gameObject.SetActive(active);
                if (!active) { f.placed = false; f.attackT = -1f; f.loopState = 0; continue; }   // 다시 장착되면 바닥에서 시작

                ToolData tool = _session.Tools[slot.typeIndex];
                if (f.kind != (int)tool.pattern) SetKind(f, (int)tool.pattern);

                Miner m = _session.Squad.Miners[i];
                float ground = -_session.Squad.GroundRow(i);
                if (!f.placed) { f.y = ground; f.vy = 0f; f.placed = true; f.lastX = m.x; f.lastSwing = m.swing; }
                f.y = Settle(f.y, ref f.vy, ground, dt);
                f.root.localPosition = new Vector3(m.x - half, f.y, 0f);

                float dx = m.x - f.lastX;
                f.lastX = m.x;
                bool moving = Mathf.Abs(dx) > MoveEpsilon;
                if (moving) f.facing = dx < 0f ? 1 : -1;
                f.body.localScale = new Vector3(Scale * f.facing, Scale, 1f);

                float interval = Formulas.SwingInterval(_session.Config, state, tool);
                if (f.rig.continuous) AnimateContinuous(f, m, moving, interval, dt);
                else AnimateSwing(f, m, moving, interval, dt);

                int key = slot.grade * 16 + slot.typeIndex;
                if (f.shownKey != key)
                {
                    f.shownKey = key;
                    f.rig.toolHead.color = Grades.Color(slot.grade);
                    f.label.text = Grades.Name(slot.grade);
                }
            }
        }

        /// 곡괭이·삽·다이너마이트: 다음 타격에 맞춰 미리 휘두른다.
        /// <param name="interval">게임 시간 기준 타격 간격(초)</param>
        void AnimateSwing(Figure f, Miner m, bool moving, float interval, float dt)
        {
            MinerRig rig = f.rig;
            int gameSpeed = Mathf.Max(1, game.Speed);
            // 실제 시간 기준 간격보다 휘두르기가 길면 그만큼 빨리 튼다
            float realInterval = interval / gameSpeed;
            float speed = Mathf.Max(1f, rig.impactTime / (realInterval * 0.85f));
            float realCooldown = m.cooldown / gameSpeed;

            bool justHit = m.swing > f.lastSwing + 0.5f;
            f.lastSwing = m.swing;

            if (f.attackT >= 0f)
            {
                f.attackT += dt * speed;
                if (f.attackT >= rig.attackLength) f.attackT = -1f;
            }

            if (justHit && (f.attackT < 0f || f.attackT > rig.impactTime + 0.1f))
                StartAttack(f, rig.impactTime, speed);              // 미리 못 틀었으면 닿는 장면부터
            else if (f.attackT < 0f && !moving && realCooldown > 0f && realCooldown * speed <= rig.impactTime)
                StartAttack(f, rig.impactTime - realCooldown * speed, speed);   // 다음 타격에 맞춰 미리 든다

            rig.attackTime = f.attackT;
            if (f.attackT >= 0f) { f.anim.speed = speed; return; }
            PlayLoop(f, moving ? MoveState : IdleState);
        }

        /// 드릴: 블록에 붙어 있는 동안 몸을 떨고 날을 돌린다.
        void AnimateContinuous(Figure f, Miner m, bool moving, float interval, float dt)
        {
            bool justHit = m.swing > f.lastSwing + 0.5f;
            f.lastSwing = m.swing;
            f.sinceHit = justHit ? 0f : f.sinceHit + dt * Mathf.Max(1, game.Speed);
            bool working = !moving && f.sinceHit < interval * 1.5f;

            PlayLoop(f, moving ? MoveState : working ? AttackState : IdleState);
            f.rig.drilling = working;
            if (working)
            {
                f.body.localPosition = new Vector3(Random.Range(-DrillShake, DrillShake), Random.Range(-DrillShake, DrillShake) * 0.5f, 0f);
                f.spin += dt;
                if (f.spin >= DrillSpinInterval && f.rig.toolHeadAlt != null)
                {
                    f.spin = 0f;
                    f.rig.toolHead.sprite = f.rig.toolHead.sprite == f.headMain ? f.rig.toolHeadAlt : f.headMain;
                }
            }
            else
            {
                f.body.localPosition = Vector3.zero;
                f.rig.toolHead.sprite = f.headMain;
            }
        }

        static void PlayLoop(Figure f, int state)
        {
            f.anim.speed = 1f;
            if (f.loopState == state) return;
            f.loopState = state;
            f.anim.Play(state, 0, 0f);
        }

        static void StartAttack(Figure f, float at, float speed)
        {
            f.attackT = Mathf.Max(0f, at);
            f.loopState = 0;
            f.anim.speed = speed;
            f.anim.Play(AttackState, 0, f.attackT / f.rig.attackLength);
        }
    }
}
