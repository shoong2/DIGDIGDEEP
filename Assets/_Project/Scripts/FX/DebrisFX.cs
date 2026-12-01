using System.Collections.Generic;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 블록이 깨질 때 지층 색 파편을 튀긴다 (1655M CorpseFX 방식).
    /// 게임 로직은 이 컴포넌트를 모르고, 여기서 <see cref="GameSession.OnBlockHit"/>만 구독한다.
    /// 통째로 지워도 게임은 그대로 돈다.
    /// </summary>
    public class DebrisFX : MonoBehaviour
    {
        const int PiecesPerBlock = 5;      // 프로토타입과 같은 수
        const int PiecesPerBedrock = 14;
        /// 살아 있는 파편 상한. ×10 배속에서 다이너마이트가 줄을 통째로 날려도 이 안에서 멈춘다
        const int MaxLive = 140;
        const int Prewarm = 48;
        const float Lifetime = 0.6f;
        const float Size = 0.13f;
        const float BedrockSize = 0.2f;
        const int SortingOrder = 12;       // 블록(0~4)·암반보다 위, 숫자 팝업(20)보다 아래

        static readonly Color BedrockColor = new Color32(0x55, 0x55, 0x5C, 255);

        [SerializeField] GameController game;

        SimplePool<DebrisPiece> _pool;
        readonly List<DebrisPiece> _live = new List<DebrisPiece>(MaxLive);
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _pool = new SimplePool<DebrisPiece>(CreateTemplate(), transform, Prewarm);
            _session.OnBlockHit += HandleHit;
            _session.OnRebirth += HandleRebirth;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnRebirth -= HandleRebirth;
        }

        DebrisPiece CreateTemplate()
        {
            var go = new GameObject("Debris");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSprites.Square;
            sr.sortingOrder = SortingOrder;
            return go.AddComponent<DebrisPiece>();
        }

        void HandleHit(BlockHit hit)
        {
            if (!hit.destroyed) return;
            int cols = _session.Config.cols;

            if (hit.bedrock)
            {
                // 가로 한 장짜리 암반이라 폭 전체에서 흩어진다
                Vector3 center = new Vector3(0f, -hit.depth - 0.5f, 0f);
                for (int k = 0; k < PiecesPerBedrock; k++)
                    Spawn(center + new Vector3(Random.Range(-cols * 0.45f, cols * 0.45f), Random.Range(-0.3f, 0.3f), 0f),
                          new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(1.5f, 5f), 0f),
                          BedrockSize * Random.Range(0.8f, 1.3f), k % 3 == 0 ? Color.Lerp(BedrockColor, Color.white, 0.2f) : BedrockColor);
                return;
            }

            Vector3 p = StrataView.BlockCenter(hit.depth, hit.col, cols);
            Color body = _session.Config.LayerAt(hit.depth).body;
            Color ore = _session.Config.ores[hit.oreIndex].color;
            for (int k = 0; k < PiecesPerBlock; k++)
            {
                // 광석 블록은 한 조각을 광석 색으로 - 무엇을 캤는지 한눈에 읽힌다
                Color c = k == 0 && ore.a > 0f ? ore : body;
                Spawn(p + new Vector3(Random.Range(-0.2f, 0.2f), 0f, 0f),
                      new Vector3(Random.Range(-1.56f, 1.56f), Random.Range(0.8f, 3.9f), 0f),
                      Size * Random.Range(0.8f, 1.25f), c);
            }
        }

        void Spawn(Vector3 pos, Vector3 vel, float size, Color color)
        {
            if (_live.Count >= MaxLive) return;
            DebrisPiece piece = _pool.Get();
            piece.Play(pos, vel, size, color, Lifetime * Random.Range(0.85f, 1.15f));
            _live.Add(piece);
        }

        /// 환생: 지층을 처음부터 그리므로 날던 파편도 걷어낸다
        void HandleRebirth(int gain)
        {
            foreach (DebrisPiece piece in _live) piece.Stop();
            _pool.ReclaimFinished(_live, x => x.Finished);
        }

        /// 조각 스스로 Finished를 세우므로 여기서는 걷어내기만 한다
        void Update() => _pool.ReclaimFinished(_live, x => x.Finished);
    }
}
