using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 떠오르며 사라지는 피해/회복 숫자 하나.
    /// 월드 공간 TMP 텍스트라 격자 위 정확한 칸에 뜬다.
    ///
    /// 살아 있는 동안에만 동작하고, 수명이 끝나면 스스로 <see cref="Finished"/> 를
    /// 세워 풀이 회수해 간다. 코루틴을 쓰지 않아 할당이 없다.
    /// </summary>
    [RequireComponent(typeof(TextMeshPro))]
    public class DamagePopup : MonoBehaviour
    {
        [SerializeField] float lifetime  = 0.55f;
        [SerializeField] float riseSpeed = 2.6f;
        [SerializeField] float drift     = 0.14f;   // 좌우 미세 흔들림. 좌우 분리는 CombatFeedback 이 담당
        [SerializeField] float maxRise   = 1.0f;    // 처음 자리에서 이만큼(칸)까지만 오른다. 끝없이 치솟지 않게

        [Header("치솟는 맛")]
        [SerializeField] float popScale    = 1.35f;   // 뜨는 순간 확 커졌다가
        [SerializeField] float settleSpeed = 14f;     // 제 크기로 수렴
        [SerializeField] float fadeStart   = 0.7f;    // 수명의 이 지점부터 사라진다

        public bool Finished { get; private set; } = true;
        /// Play할 때마다 1씩 오른다. 풀에서 다른 칸에 다시 쓰였는지 가려낼 때 쓴다
        public int Serial { get; private set; }

        TextMeshPro _text;
        float       _t;
        float       _restScale;   // 이번 팝업이 수렴할 크기
        Vector3     _vel;
        float       _topY;        // 이 높이 위로는 오르지 않는다
        Vector3     _origin;      // 처음 뜬 자리. 같은 칸을 또 치면 여기서 다시 솟는다

        void Awake() => _text = GetComponent<TextMeshPro>();

        /// 풀 템플릿을 만들 때 움직임을 바꾼다 (골드 숫자: 더 오래, 더 천천히 떠서 읽히게)
        public void Configure(float life, float rise, float pop, float maxHeight)
        {
            lifetime = life;
            riseSpeed = rise;
            popScale = pop;
            maxRise = maxHeight;
        }

        /// <param name="scale">크기 배수. 큰 피해일수록 크게 띄운다.</param>
        public void Play(Vector3 worldPos, string label, Color color, float scale)
        {
            if (_text == null) _text = GetComponent<TextMeshPro>();

            _text.text  = label;
            _text.color = color;

            _restScale = scale;

            transform.position   = worldPos;
            _origin = worldPos;
            _topY = worldPos.y + maxRise;
            transform.localScale = Vector3.one * (_restScale * popScale);

            _vel = new Vector3(Random.Range(-drift, drift), riseSpeed, 0f);
            _t   = 0f;

            Serial++;
            Finished = false;
            gameObject.SetActive(true);
        }

        /// 같은 칸을 또 쳤을 때: 새 숫자를 겹쳐 띄우지 않고 이 숫자를 바꿔 다시 튀긴다
        public void Bump(string label)
        {
            _text.text = label;
            // 제자리에서 다시 솟는다: 연타 중에도 올라가는 움직임은 보이되 화면 위로 치솟지 않는다
            transform.position = _origin;
            transform.localScale = Vector3.one * (_restScale * popScale);
            _vel = new Vector3(Random.Range(-drift, drift), riseSpeed, 0f);
            _t = 0f;
            Color c = _text.color;
            c.a = 1f;
            _text.color = c;
        }

        public void Despawn()
        {
            Finished = true;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (Finished) return;

            float dt = Time.deltaTime;
            _t += dt / lifetime;

            if (_t >= 1f) { Despawn(); return; }

            // 위로 뜨면서 감속
            Vector3 pos = transform.position + _vel * dt;
            if (pos.y > _topY) pos.y = _topY;
            transform.position = pos;
            _vel = Vector3.Lerp(_vel, new Vector3(0f, riseSpeed * 0.25f, 0f), 4f * dt);

            // 확 커졌다가 제 크기로
            transform.localScale = Vector3.Lerp(
                transform.localScale, Vector3.one * _restScale, settleSpeed * dt);

            // 뒤쪽 구간에서만 흐려진다 - 너무 일찍 흐려지면 숫자가 안 읽힌다
            Color c = _text.color;
            c.a = 1f - Mathf.InverseLerp(fadeStart, 1f, _t);
            _text.color = c;
        }
    }
}
