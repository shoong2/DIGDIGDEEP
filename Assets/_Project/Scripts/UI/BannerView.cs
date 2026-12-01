using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>필드 위쪽에 잠깐 뜨는 큰 글씨 (합성, 가방 가득 등). 새 배너가 오면 앞의 것을 덮는다.</summary>
    public class BannerView : MonoBehaviour
    {
        const float ShowTime = 1.5f;   // 프로토타입은 1초였지만 휴대폰에서 읽기에 짧았다
        const float FadeSpeed = 1f / 0.25f;
        const float PopScale = 0.8f;

        [SerializeField] TMP_Text text;
        [SerializeField] CanvasGroup group;

        float _timer;
        float _visible;

        void Awake()
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public void Show(string message)
        {
            text.text = message;
            _timer = ShowTime;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _timer -= dt;
            float target = _timer > 0f ? 1f : 0f;
            _visible = Mathf.MoveTowards(_visible, target, dt * FadeSpeed);
            group.alpha = _visible;
            transform.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, _visible);
        }
    }
}
