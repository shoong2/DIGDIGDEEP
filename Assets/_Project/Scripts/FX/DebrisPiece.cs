using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 깨진 블록의 파편 한 조각 (1655M MonsterCorpse를 줄여 씀).
    /// 물리 엔진 없이 Update에서 포물선을 직접 적분한다. 끝나면 스스로 <see cref="Finished"/>를 세워
    /// 풀이 회수해 간다. 코루틴을 쓰지 않아 할당이 없다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DebrisPiece : MonoBehaviour
    {
        /// 칸/초². 프로토타입 500px/s² ÷ 칸 51px
        const float Gravity = 9.7f;
        const float FadeStart = 0.6f;

        public bool Finished { get; private set; } = true;

        SpriteRenderer _sr;
        Vector3 _vel;
        Color _color;
        float _spin, _t, _life;

        void Awake() => _sr = GetComponent<SpriteRenderer>();

        public void Play(Vector3 pos, Vector3 velocity, float size, Color color, float lifetime)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            transform.position = pos;
            transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            transform.localScale = Vector3.one * size;
            _vel = velocity;
            _spin = Random.Range(-540f, 540f);
            _color = color;
            _sr.color = color;
            _t = 0f;
            _life = lifetime;
            Finished = false;
            gameObject.SetActive(true);
        }

        public void Stop()
        {
            Finished = true;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (Finished) return;
            float dt = Time.deltaTime;
            _t += dt;
            if (_t >= _life) { Stop(); return; }

            _vel.y -= Gravity * dt;
            transform.position += _vel * dt;
            transform.Rotate(0f, 0f, _spin * dt);

            // 끝자락만 흐려진다. 처음부터 흐리면 무엇이 깨졌는지 안 읽힌다
            float k = _t / _life;
            if (k < FadeStart) return;
            Color c = _color;
            c.a = _color.a * (1f - Mathf.InverseLerp(FadeStart, 1f, k));
            _sr.color = c;
        }
    }
}
