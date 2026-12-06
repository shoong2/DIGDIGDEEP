using UnityEngine;

namespace DigDeep
{
    /// <summary>흔들기 한 종류의 세기 (1655M CameraFollow.ShakeSetting).</summary>
    [System.Serializable]
    public class ShakeSetting
    {
        [Tooltip("흔들리는 시간(초). 길면 타격감이 아니라 멀미가 된다")]
        public float duration = 0.12f;

        [Tooltip("최대 흔들림 폭(칸). 발동 직후가 가장 세고 선형으로 잦아든다")]
        public float amplitude = 0.08f;

        [Tooltip("초당 흔들리는 속도. 낮으면 묵직하게 출렁이고 높으면 잘게 떤다")]
        public float frequency = 30f;
    }

    /// <summary>
    /// 다이너마이트·암반 돌파 때 화면을 흔든다 (1655M CameraFollow의 펄린 노이즈 흔들기).
    ///
    /// <see cref="StrataView"/>가 LateUpdate에서 카메라 기준 자리를 매번 새로 계산해 넣으므로,
    /// 이 컴포넌트는 그 뒤에 돌며 흔들림만 더한다. StrataView가 transform을 다시 읽지 않으니
    /// 흔들림이 다음 프레임 추적에 섞이지 않는다. 지우면 흔들림만 사라진다.
    /// </summary>
    [DefaultExecutionOrder(100)]   // StrataView.LateUpdate 다음
    public class CameraShake : MonoBehaviour
    {
        /// 펄린 노이즈가 실제로 닿는 범위(약 ±0.744)를 ±1로 되돌린다 (1655M에서 실측)
        const float NoiseNorm = 1.34f;

        [SerializeField] GameController game;
        [SerializeField] Camera worldCamera;

        [Tooltip("다이너마이트. ×10 배속에서 연달아 터져도 어지럽지 않게 짧고 약하게")]
        [SerializeField] ShakeSetting blast = new ShakeSetting { duration = 0.12f, amplitude = 0.08f, frequency = 30f };
        [Tooltip("암반 돌파. 구간 하나를 넘는 순간이라 조금 세게")]
        [SerializeField] ShakeSetting bedrock = new ShakeSetting { duration = 0.3f, amplitude = 0.22f, frequency = 24f };
        [Tooltip("다이너마이트 흔들림 사이 최소 간격(실제 초). 여럿이 연달아 터져도 계속 떨지 않게")]
        [SerializeField] float blastCooldown = 0.35f;

        GameSession _session;
        float _left, _total, _amp, _freq, _seedX, _seedY, _nextBlast;

        void Start()
        {
            _session = game.Session;
            _session.OnBlast += HandleBlast;
            _session.OnBedrockBroken += HandleBedrock;
            _session.OnRebirth += HandleRebirth;
            BedrockView.Cracked += HandleCrack;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlast -= HandleBlast;
            _session.OnBedrockBroken -= HandleBedrock;
            _session.OnRebirth -= HandleRebirth;
            BedrockView.Cracked -= HandleCrack;
        }

        void HandleBlast(int depth, int col)
        {
            if (Time.unscaledTime < _nextBlast) return;
            _nextBlast = Time.unscaledTime + blastCooldown;
            Shake(blast);
        }

        void HandleBedrock(int depth, int gems) => Shake(bedrock);

        /// 암반에 금이 한 단계 더 갔을 때: 깨질 때보다 약하게, 단계가 갈수록 조금 세게
        void HandleCrack(int stage, Vector3 at)
            => Shake(new ShakeSetting { duration = 0.15f, amplitude = 0.05f + 0.025f * stage, frequency = 28f });

        void HandleRebirth(int gain) => _left = 0f;

        public void Shake(ShakeSetting s)
        {
            if (s == null || s.duration <= 0f || s.amplitude <= 0f) return;

            // 남은 흔들림보다 약한 것으로 덮어쓰지 않는다 (암반 돌파 직후 폭발이 큰 흔들림을 자르지 않게)
            float remaining = _left > 0f ? _amp * (_left / _total) : 0f;
            if (s.amplitude < remaining) return;

            _total = _left = s.duration;
            _amp = s.amplitude;
            _freq = s.frequency;
            // 시작점을 매번 옮겨 같은 궤적이 반복되지 않게
            _seedX = Random.value * 100f;
            _seedY = Random.value * 100f;
        }

        void LateUpdate()
        {
            if (_left <= 0f || worldCamera == null) return;
            _left -= Time.deltaTime;
            if (_left <= 0f) { _left = 0f; return; }   // 이번 프레임은 StrataView가 놓은 자리 그대로

            // 남은 비율만큼 선형으로 잦아든다 (제곱이면 노이즈가 큰 값을 뽑기 전에 끝나 버린다)
            float damp = _left / _total;
            float t = Time.time * _freq;
            float x = Mathf.Clamp((Mathf.PerlinNoise(_seedX + t, 0f) - 0.5f) * 2f * NoiseNorm, -1f, 1f);
            float y = Mathf.Clamp((Mathf.PerlinNoise(0f, _seedY + t) - 0.5f) * 2f * NoiseNorm, -1f, 1f);
            worldCamera.transform.position += new Vector3(x, y, 0f) * (_amp * damp);
        }
    }
}
