using System.Collections.Generic;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 블록이 깨질 때 지층 색 파편을 튀긴다 (1655M CorpseFX 방식).
    /// 깨지지 않은 타격에도 작은 부스러기를 1~2개 튀겨 "파고 있다"는 느낌을 준다 (광부가 선 줄만).
    /// 삽 광부가 흙을 떠 올리면(<see cref="MinerRig.Tossed"/>) 날 끝에서 흙을 앞으로 던진다.
    /// 곡괭이가 암반에 닿으면(<see cref="MinerRig.Struck"/>) 불꽃, 드릴이 파는 동안(<see cref="MinerRig.Drilling"/>) 먼지.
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

        // 타격 부스러기: 깨질 때(5조각)보다 작고 적고 짧게 - "깎는 중"과 "깨졌다"가 구분되게
        const float ChipSize = 0.075f;
        const float ChipLifetime = 0.32f;
        /// 실제 시간 1초에 튀길 수 있는 부스러기 수. 광부 3명·×10 배속에서도 화면이 지저분해지지 않게
        const float ChipsPerSecond = 36f;
        // 삽 흙 던지기
        const int TossPieces = 4;
        const float TossSize = 0.09f;
        const float TossLifetime = 0.55f;
        // 곡괭이 불꽃: 작고 밝고 빠르게, 금방 꺼진다
        const int SparkPieces = 5;
        const float SparkSize = 0.05f;
        const float SparkLifetime = 0.2f;
        // 드릴 먼지: 드릴 끝에서 양옆으로 낮게
        const float DustSize = 0.06f;
        const float DustLifetime = 0.3f;

        static readonly Color SparkHot = new Color32(0xFF, 0xF4, 0xB0, 255);
        static readonly Color SparkWarm = new Color32(0xFF, 0xB8, 0x3C, 255);

        static readonly Color BedrockColor = new Color32(0x55, 0x55, 0x5C, 255);

        [SerializeField] GameController game;

        SimplePool<DebrisPiece> _pool;
        readonly List<DebrisPiece> _live = new List<DebrisPiece>(MaxLive);
        GameSession _session;
        float _chipBudget = ChipsPerSecond;

        void Start()
        {
            _session = game.Session;
            _pool = new SimplePool<DebrisPiece>(CreateTemplate(), transform, Prewarm);
            _session.OnBlockHit += HandleHit;
            _session.OnRebirth += HandleRebirth;
            MinerRig.Tossed += HandleToss;
            MinerRig.Struck += HandleStrike;
            MinerRig.Drilling += HandleDust;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnRebirth -= HandleRebirth;
            MinerRig.Tossed -= HandleToss;
            MinerRig.Struck -= HandleStrike;
            MinerRig.Drilling -= HandleDust;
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
            if (!hit.destroyed) { SpawnChips(hit); return; }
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

        /// 깨지지 않은 타격: 광부가 서 있는 줄(지금 파는 줄)의 윗면에서만 1~2개.
        /// 삽·드릴·다이너마이트가 아래 줄을 같이 깎아도 땅속에서 튀어나오지 않게 한다
        void SpawnChips(BlockHit hit)
        {
            if (hit.depth != _session.State.depth) return;
            int cols = _session.Config.cols;
            Vector3 top = StrataView.BlockCenter(hit.depth, hit.col, cols) + new Vector3(0f, 0.45f, 0f);
            Color body = hit.bedrock ? Color.Lerp(BedrockColor, Color.white, 0.35f) : _session.Config.LayerAt(hit.depth).body;
            Color ore = hit.bedrock ? body : _session.Config.ores[hit.oreIndex].color;
            int n = Random.value < 0.5f ? 1 : 2;
            for (int k = 0; k < n; k++)
            {
                if (!TakeChip()) return;
                Color c = k == 0 && ore.a > 0f && Random.value < 0.5f ? ore : body;
                Spawn(top + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f),
                      new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(1.0f, 2.2f), 0f),
                      ChipSize * Random.Range(0.8f, 1.2f), c, ChipLifetime);
            }
        }

        /// 삽이 흙을 떠 올린 순간: 날 끝에서 바라보는 쪽 위로 흙을 던진다
        void HandleToss(Vector3 bladeTip, float forward)
        {
            int d = _session.State.depth;
            Color body = _session.Config.IsBedrockRow(d) ? BedrockColor : _session.Config.LayerAt(d).body;
            for (int k = 0; k < TossPieces; k++)
            {
                if (!TakeChip()) return;
                Spawn(bladeTip + new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(-0.03f, 0.05f), 0f),
                      new Vector3(forward * Random.Range(0.9f, 2.0f), Random.Range(1.8f, 3.0f), 0f),
                      TossSize * Random.Range(0.75f, 1.25f), k == 0 ? Color.Lerp(body, Color.black, 0.15f) : body, TossLifetime);
            }
        }

        /// 곡괭이가 블록에 닿은 순간: 암반이면 날 끝에서 불꽃이 사방으로 튄다 (흙에서는 타격 부스러기만)
        void HandleStrike(Vector3 head)
        {
            if (!_session.CurrentRowIsBedrock) return;
            for (int k = 0; k < SparkPieces; k++)
            {
                if (!TakeChip()) return;
                Spawn(head + new Vector3(Random.Range(-0.05f, 0.05f), Random.Range(-0.05f, 0.05f), 0f),
                      new Vector3(Random.Range(-2.6f, 2.6f), Random.Range(0.8f, 3.2f), 0f),
                      SparkSize * Random.Range(0.7f, 1.3f), k % 2 == 0 ? SparkHot : SparkWarm, SparkLifetime);
            }
        }

        /// 드릴이 파는 동안: 드릴 끝에서 먼지 한 조각이 옆으로 낮게 흩어진다
        void HandleDust(Vector3 tip)
        {
            if (!TakeChip()) return;
            int d = _session.State.depth;
            Color body = _session.Config.IsBedrockRow(d) ? BedrockColor : _session.Config.LayerAt(d).body;
            Color dust = Color.Lerp(body, Color.white, Random.Range(0.1f, 0.3f));
            float side = Random.value < 0.5f ? -1f : 1f;
            Spawn(tip + new Vector3(Random.Range(-0.04f, 0.04f), 0.02f, 0f),
                  new Vector3(side * Random.Range(0.6f, 1.6f), Random.Range(0.5f, 1.4f), 0f),
                  DustSize * Random.Range(0.7f, 1.3f), dust, DustLifetime);
        }

        /// 부스러기 예산: 실제 시간으로 차오르고, 비면 이번 부스러기는 건너뛴다 (깨질 때 파편은 예산을 쓰지 않음)
        bool TakeChip()
        {
            if (_chipBudget < 1f) return false;
            _chipBudget -= 1f;
            return true;
        }

        void Spawn(Vector3 pos, Vector3 vel, float size, Color color, float lifetime = Lifetime)
        {
            if (_live.Count >= MaxLive) return;
            DebrisPiece piece = _pool.Get();
            piece.Play(pos, vel, size, color, lifetime * Random.Range(0.85f, 1.15f));
            _live.Add(piece);
        }

        /// 환생: 지층을 처음부터 그리므로 날던 파편도 걷어낸다
        void HandleRebirth(int gain)
        {
            foreach (DebrisPiece piece in _live) piece.Stop();
            _pool.ReclaimFinished(_live, x => x.Finished);
        }

        /// 조각 스스로 Finished를 세우므로 여기서는 걷어내기만 한다
        void Update()
        {
            _chipBudget = Mathf.Min(ChipsPerSecond * 0.5f, _chipBudget + ChipsPerSecond * Time.unscaledDeltaTime);
            _pool.ReclaimFinished(_live, x => x.Finished);
        }
    }
}
