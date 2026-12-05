using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 광석·암반이 깨지면 코인이 HUD 골드 아이콘으로 날아간다 (프로토타입 coins).
    /// 오버레이 캔버스 위의 UI 이미지라, 시작점만 월드 → 화면 좌표로 바꾸고 나머지는 화면 픽셀로 움직인다.
    /// 이벤트만 구독하는 연출이라 지워도 게임은 돈다. 골드는 블록이 깨질 때 이미 들어가 있다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CoinFX : MonoBehaviour
    {
        const int CoinsPerOre = 2;         // 프로토타입과 같은 수
        const int CoinsPerBedrock = 8;
        const int MaxLive = 40;
        const float MinDuration = 0.3f, MaxDuration = 0.55f;
        const float Scatter = 0.3f;        // 시작점을 칸 단위로 살짝 흩는다
        const float CoinSize = 56f;        // 캔버스 기준 해상도 단위. 광부·숫자 사이에서도 보이게 크게
        const float IconPunch = 1.25f;
        const float IconRecover = 10f;

        static readonly Color CoinColor = new Color32(0xFF, 0xD2, 0x3A, 255);

        [SerializeField] GameController game;
        [SerializeField] Camera worldCamera;
        [Tooltip("코인이 날아갈 HUD 골드 아이콘. 도착할 때 살짝 튄다")]
        [SerializeField] RectTransform goldIcon;
        [Tooltip("코인 그림 (HUD 골드 아이콘과 같은 픽셀 코인). 비우면 노란 동그라미")]
        [SerializeField] Sprite coinSprite;

        class Coin { public RectTransform rt; public Vector3 from; public float t, dur; }

        readonly List<Coin> _live = new List<Coin>(MaxLive);
        readonly Stack<Coin> _idle = new Stack<Coin>();
        GameSession _session;
        float _iconScale = 1f;

        void Start()
        {
            _session = game.Session;
            _session.OnBlockHit += HandleHit;
            _session.OnRebirth += HandleRebirth;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnRebirth -= HandleRebirth;
        }

        void HandleHit(BlockHit hit)
        {
            if (!hit.destroyed) return;
            int count;
            Vector3 p;
            if (hit.bedrock)
            {
                count = CoinsPerBedrock;
                p = new Vector3(0f, -hit.depth - 0.5f, 0f);
            }
            else
            {
                if (hit.oreIndex <= 0) return;   // 흙은 코인 없음
                count = CoinsPerOre;
                p = StrataView.BlockCenter(hit.depth, hit.col, _session.Config.cols);
            }

            float spread = hit.bedrock ? 2.5f : Scatter;
            for (int k = 0; k < count; k++)
                Spawn(p + new Vector3(Random.Range(-spread, spread), Random.Range(-Scatter, Scatter), 0f));
        }

        void Spawn(Vector3 world)
        {
            if (_live.Count >= MaxLive || worldCamera == null) return;
            Coin c = _idle.Count > 0 ? _idle.Pop() : Create();
            Vector3 screen = worldCamera.WorldToScreenPoint(world);
            c.from = new Vector3(screen.x, screen.y, 0f);
            c.rt.position = c.from;   // 오버레이 캔버스라 월드 위치 = 화면 픽셀
            c.t = 0f;
            c.dur = Random.Range(MinDuration, MaxDuration);
            c.rt.gameObject.SetActive(true);
            _live.Add(c);
        }

        Coin Create()
        {
            var go = new GameObject("Coin", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(CoinSize, CoinSize);
            var img = go.AddComponent<Image>();
            img.sprite = coinSprite != null ? coinSprite : RuntimeSprites.Circle;
            img.color = coinSprite != null ? Color.white : CoinColor;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return new Coin { rt = rt };
        }

        void Update()
        {
            Vector3 target = goldIcon != null ? goldIcon.position : transform.position;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Coin c = _live[i];
                c.t += Time.deltaTime / c.dur;
                if (c.t >= 1f)
                {
                    Release(c, i);
                    _iconScale = IconPunch;
                    continue;
                }
                // 처음엔 느리게, 아이콘에 가까울수록 빨라진다 (프로토타입 t²)
                c.rt.position = Vector3.LerpUnclamped(c.from, target, c.t * c.t);
            }

            if (goldIcon != null && _iconScale > 1f)
            {
                _iconScale = Mathf.Max(1f, _iconScale - (_iconScale - 1f + 0.02f) * IconRecover * Time.deltaTime);
                goldIcon.localScale = Vector3.one * _iconScale;
            }
        }

        void Release(Coin c, int index)
        {
            c.rt.gameObject.SetActive(false);
            _live.RemoveAt(index);
            _idle.Push(c);
        }

        void HandleRebirth(int gain)
        {
            for (int i = _live.Count - 1; i >= 0; i--) Release(_live[i], i);
            _iconScale = 1f;
            if (goldIcon != null) goldIcon.localScale = Vector3.one;
        }
    }
}
