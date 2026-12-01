using System.Collections.Generic;
using UnityEngine;

namespace DigDeep
{
    /// <summary>다이너마이트가 터질 때 퍼지는 주황 링. 이벤트만 구독하는 연출이라 지워도 게임은 돈다.</summary>
    public class BlastRingView : MonoBehaviour
    {
        const float Lifetime = 0.3f;
        const float MaxRadius = 1.6f;    // 칸 단위 (프로토타입 BS×1.6)
        const float MinRadius = 0.15f;
        const int MaxLive = 12;
        const int SortingOrder = 18;

        static readonly Color RingColor = new Color32(0xFF, 0x8C, 0x28, 255);

        [SerializeField] GameController game;

        class Ring { public SpriteRenderer sr; public float t; }

        readonly List<Ring> _live = new List<Ring>();
        readonly Stack<Ring> _idle = new Stack<Ring>();
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _session.OnBlast += HandleBlast;
        }

        void OnDestroy()
        {
            if (_session != null) _session.OnBlast -= HandleBlast;
        }

        void HandleBlast(int depth, int col)
        {
            if (_live.Count >= MaxLive) return;
            Ring r = _idle.Count > 0 ? _idle.Pop() : Create();
            // 폭발 중심 = 현재 행과 아래 행의 경계
            Vector3 center = StrataView.BlockCenter(depth, col, _session.Config.cols) + Vector3.down * 0.5f;
            r.sr.transform.position = center;
            r.t = 0f;
            r.sr.gameObject.SetActive(true);
            _live.Add(r);
        }

        Ring Create()
        {
            var go = new GameObject("BlastRing");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSprites.Ring;
            sr.sortingOrder = SortingOrder;
            return new Ring { sr = sr };
        }

        void Update()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Ring r = _live[i];
                r.t += Time.deltaTime / Lifetime;
                if (r.t >= 1f)
                {
                    r.sr.gameObject.SetActive(false);
                    _live.RemoveAt(i);
                    _idle.Push(r);
                    continue;
                }
                float radius = Mathf.Lerp(MinRadius, MaxRadius, r.t);
                r.sr.transform.localScale = Vector3.one * radius * 2f;
                Color c = RingColor;
                c.a = 1f - r.t;
                r.sr.color = c;
            }
        }
    }
}
