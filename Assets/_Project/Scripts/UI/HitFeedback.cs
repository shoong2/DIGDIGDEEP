using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 타격 숫자를 띄운다 (1655M CombatFeedback을 고쳐 씀).
    /// 게임 로직은 이 컴포넌트를 모른다. 이벤트만 구독하므로 지워도 게임은 그대로 돈다.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        const int MaxLive = 60;          // 프로토타입과 같은 상한. 넘치면 새 숫자를 건너뛴다
        const float Jitter = 0.14f;
        const int SortingOrder = 20;

        static readonly Color DamageColor = Color.white;
        static readonly Color GemColor = new Color32(0x7E, 0xE8, 0xFF, 255);
        static readonly Color GoldColor = new Color32(0xFF, 0xD2, 0x3A, 255);

        // 골드 숫자: 광부가 블록 바로 위에서 치므로 블록이 아니라 광부 머리 위에 띄운다 (데미지 숫자와 겹치지 않게)
        const float GoldAboveRow = 1.25f;    // 줄 윗면에서 이만큼 위 (칸)
        const float GoldScale = 1.6f;
        const float GoldLife = 1.0f, GoldRise = 1.1f, GoldPop = 1.3f, GoldMaxRise = 0.8f;
        const float GoldMergeWindow = 0.6f;  // 같은 칸에서 이 안에 또 받으면 숫자를 합친다

        [SerializeField] GameController game;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material fontMaterial;   // 외곽선·그림자가 켜진 머티리얼 (UI 외곽선 글자와 같은 것)
        [SerializeField] float fontSize = 2.4f;

        const float MergeWindow = 0.35f;

        struct CellPopup
        {
            public DamagePopup popup;
            public int serial;
            public double total;
            public float time;
        }

        readonly Dictionary<int, CellPopup> _byCell = new Dictionary<int, CellPopup>(64);
        SimplePool<DamagePopup> _pool;
        SimplePool<DamagePopup> _goldPool;
        readonly List<DamagePopup> _goldLive = new List<DamagePopup>(16);
        readonly Dictionary<int, CellPopup> _goldByCol = new Dictionary<int, CellPopup>(16);
        readonly List<DamagePopup> _live = new List<DamagePopup>(MaxLive);
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _pool = new SimplePool<DamagePopup>(CreateTemplate(), transform, 24);
            DamagePopup gold = CreateTemplate();
            gold.Configure(GoldLife, GoldRise, GoldPop, GoldMaxRise);
            gold.GetComponent<TextMeshPro>().sortingOrder = SortingOrder + 1;   // 데미지 숫자보다 앞
            _goldPool = new SimplePool<DamagePopup>(gold, transform, 12);
            _session.OnBlockHit += HandleHit;
            _session.OnGoldEarned += HandleGold;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnGoldEarned -= HandleGold;
        }

        DamagePopup CreateTemplate()
        {
            var go = new GameObject("Popup");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            // 맞은 블록이 하얗게 번쩍여도 읽히게 UI와 같은 진한 갈색 외곽선 + 그림자
            if (fontMaterial != null) text.fontSharedMaterial = fontMaterial;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
            text.sortingOrder = SortingOrder;
            go.AddComponent<DamagePopup>();
            return go.GetComponent<DamagePopup>();
        }

        void HandleHit(BlockHit hit)
        {
            Vector3 p = StrataView.BlockCenter(hit.depth, hit.col, _session.Config.cols)
                      + new Vector3(Random.Range(-Jitter, Jitter), 0.1f, 0f);

            // 같은 칸을 MergeWindow 안에 또 치면 떠 있는 숫자에 더한다. 여러 광부·범위 도구가 한 칸을
            // 연달아 치면 숫자가 한자리에 겹겹이 쌓여 읽을 수 없었다
            int key = hit.depth * 64 + hit.col;
            float now = Time.time;
            if (_byCell.TryGetValue(key, out var e) && now - e.time < MergeWindow
                && !e.popup.Finished && e.popup.Serial == e.serial)
            {
                e.total += hit.damage;
                e.time = now;
                e.popup.Bump(NumberFormat.Short(e.total));
                _byCell[key] = e;
            }
            else
            {
                var popup = Spawn(p, NumberFormat.Short(hit.damage), DamageColor, 1f);
                if (popup != null)
                {
                    if (_byCell.Count > MaxLive * 2) _byCell.Clear();   // 지나간 칸이 쌓이지 않게
                    _byCell[key] = new CellPopup { popup = popup, serial = popup.Serial, total = hit.damage, time = now };
                }
            }
        }

        /// 블록을 깨서 받은 골드: 광부 머리 위에 금색으로 크게. 같은 칸에서 연달아 받으면 한 숫자로 합친다
        void HandleGold(BlockHit hit, double gold)
        {
            int cols = _session.Config.cols;
            Vector3 top = hit.bedrock ? new Vector3(0f, -hit.depth, 0f)
                                      : StrataView.BlockCenter(hit.depth, hit.col, cols) + Vector3.up * 0.5f;
            Vector3 p = top + new Vector3(Random.Range(-Jitter, Jitter), GoldAboveRow, 0f);

            int key = hit.bedrock ? -1 : hit.col;
            float now = Time.time;
            if (_goldByCol.TryGetValue(key, out var e) && now - e.time < GoldMergeWindow
                && !e.popup.Finished && e.popup.Serial == e.serial)
            {
                e.total += gold;
                e.time = now;
                e.popup.Bump("+" + NumberFormat.Short(e.total));
                _goldByCol[key] = e;
            }
            else if (gold > 0)
            {
                var popup = SpawnFrom(_goldPool, _goldLive, p, "+" + NumberFormat.Short(gold), GoldColor, GoldScale);
                if (popup != null) _goldByCol[key] = new CellPopup { popup = popup, serial = popup.Serial, total = gold, time = now };
            }

            int gems = hit.bedrock ? 0 : _session.Config.ores[hit.oreIndex].gems;
            if (gems > 0) Spawn(p + Vector3.up * 0.55f, "보석 +" + gems, GemColor, 1.4f);
        }

        DamagePopup Spawn(Vector3 pos, string label, Color color, float scale) => SpawnFrom(_pool, _live, pos, label, color, scale);

        /// 풀마다 살아 있는 목록을 따로 둔다 (끝난 숫자가 자기 풀로 돌아가야 움직임 설정이 섞이지 않는다)
        DamagePopup SpawnFrom(SimplePool<DamagePopup> pool, List<DamagePopup> live, Vector3 pos, string label, Color color, float scale)
        {
            pool.ReclaimFinished(live, x => x.Finished);
            if (live.Count >= MaxLive) return null;

            DamagePopup popup = pool.Get();
            popup.Play(pos, label, color, scale);
            live.Add(popup);
            return popup;
        }
    }
}
