using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace DigDeep
{
    /// <summary>
    /// 광부 분대를 SPUM 캐릭터 프리팹으로 그린다. 장착 칸이 빈 광부는 숨긴다.
    /// 애니메이션 전환은 애니메이터 전환선 없이 여기서 직접 Play 한다:
    /// 움직이면 Move, 서 있으면 Idle, 다음 타격이 다가오면 Attack을 미리 틀어
    /// 도구가 내려오는 순간(ImpactTime)이 실제로 블록이 깎이는 순간과 맞게 한다.
    /// </summary>
    public class MinerView : MonoBehaviour
    {
        const float Scale = 1.4f;              // SPUM 캐릭터(약 0.66칸)를 한 칸 가까이로
        const float LabelY = 1.05f;
        const int Order = 10;
        const string ToolHeadName = "ToolHead";

        // 도끼 내리찍기 클립(AxeAttack_1): 길이 0.717초, 도구가 앞으로 내려오는 순간 약 0.40초
        const float AttackLength = 0.717f;
        const float ImpactTime = 0.40f;
        const float MoveEpsilon = 0.002f;      // 한 프레임에 이만큼 넘게 움직이면 걷는 중

        static readonly int IdleState = Animator.StringToHash("Idle");
        static readonly int MoveState = Animator.StringToHash("Move");
        static readonly int AttackState = Animator.StringToHash("Attack");

        [SerializeField] GameController game;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] GameObject minerPrefab;

        class Figure
        {
            public Transform root, body;
            public Animator anim;
            public SpriteRenderer toolHead;
            public TextMeshPro label;
            public int shownKey = -1;   // 등급·종류가 바뀔 때만 다시 칠한다
            public float y, vy;         // 화면상 발 높이와 낙하 속도
            public bool placed;
            public float lastX, lastSwing;
            public int facing = 1;      // SPUM 캐릭터는 왼쪽을 본다: 1 = 왼쪽, -1 = 오른쪽
            public int loopState;       // 지금 틀고 있는 Idle/Move
            public float attackT = -1f; // 공격 클립 재생 위치(초). 음수면 공격 중이 아님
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

            GameObject body = Instantiate(minerPrefab, f.root, false);
            f.body = body.transform;
            f.body.localScale = Vector3.one * Scale;
            f.anim = body.GetComponentInChildren<Animator>();
            foreach (var group in body.GetComponentsInChildren<SortingGroup>()) group.sortingOrder = Order;
            foreach (var sr in body.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.name == ToolHeadName) f.toolHead = sr;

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

                ToolData tool = _session.Tools[slot.typeIndex];
                Animate(f, m, moving, Formulas.SwingInterval(_session.Config, state, tool), dt);

                int key = slot.grade * 16 + slot.typeIndex;
                if (f.shownKey != key)
                {
                    f.shownKey = key;
                    if (f.toolHead != null) f.toolHead.color = Grades.Color(slot.grade);
                    f.label.text = Grades.Name(slot.grade);
                }
            }
        }

        /// <param name="interval">게임 시간 기준 타격 간격(초)</param>
        void Animate(Figure f, Miner m, bool moving, float interval, float dt)
        {
            int gameSpeed = Mathf.Max(1, game.Speed);
            // 실제 시간 기준 간격보다 내려찍기가 길면 그만큼 빨리 튼다
            float realInterval = interval / gameSpeed;
            float speed = Mathf.Max(1f, ImpactTime / (realInterval * 0.85f));
            float realCooldown = m.cooldown / gameSpeed;

            bool justHit = m.swing > f.lastSwing + 0.5f;
            f.lastSwing = m.swing;

            if (f.attackT >= 0f)
            {
                f.attackT += dt * speed;
                if (f.attackT >= AttackLength) f.attackT = -1f;
            }

            if (justHit && (f.attackT < 0f || f.attackT > ImpactTime + 0.1f))
                StartAttack(f, ImpactTime, speed);              // 미리 못 틀었으면 찍는 장면부터
            else if (f.attackT < 0f && !moving && realCooldown > 0f && realCooldown * speed <= ImpactTime)
                StartAttack(f, ImpactTime - realCooldown * speed, speed);   // 다음 타격에 맞춰 미리 든다

            if (f.attackT >= 0f) { f.anim.speed = speed; return; }

            int loop = moving ? MoveState : IdleState;
            f.anim.speed = 1f;
            if (f.loopState != loop)
            {
                f.loopState = loop;
                f.anim.Play(loop, 0, 0f);
            }
        }

        static void StartAttack(Figure f, float at, float speed)
        {
            f.attackT = Mathf.Max(0f, at);
            f.loopState = 0;
            f.anim.speed = speed;
            f.anim.Play(AttackState, 0, f.attackT / AttackLength);
        }
    }
}
