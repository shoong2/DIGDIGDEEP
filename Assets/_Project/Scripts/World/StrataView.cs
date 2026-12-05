using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 지층 단면을 그린다: 블록 풀, 하늘·잔디, 카메라 위치.
    /// 월드 좌표: 칸 (d, c)의 중앙 = (c + 0.5 - cols/2, -d - 0.5). 행 d의 윗면은 y = -d.
    /// 블록은 현재 행부터 아래로 <see cref="RowsBelow"/>행까지만 존재한다. 위쪽은 파낸 터널(배경색).
    /// </summary>
    public class StrataView : MonoBehaviour
    {
        public const int RowsBelow = 14;
        const int DarkenFrom = 6;          // 현재 행보다 이만큼 아래부터 어두워진다
        const float DarkenPerRow = 0.1f;
        const float DarkenMax = 0.6f;
        const float CameraFollow = 8f;
        /// 현재 행 윗면이 필드 위에서 이 비율 지점에 온다

        static readonly Color SkyColor = new Color32(0x8F, 0xD0, 0xFF, 255);
        static readonly Color GrassColor = new Color32(0x5B, 0xB0, 0x4F, 255);

        [SerializeField] GameController game;
        [SerializeField] Camera worldCamera;
        [Tooltip("UI에서 지층이 보이는 영역. 카메라가 이 영역에 맞춰 위치를 잡는다")]
        [SerializeField] RectTransform field;
        [Tooltip("광부가 선 줄(현재 행 윗면)을 필드 위에서 이 비율 지점에 둔다. 클수록 카메라가 올라가 광부가 화면 아래쪽에 선다")]
        [Range(0.2f, 0.8f)] [SerializeField] float rowTopInField = 0.5f;
        [Tooltip("블록 그림")]
        [SerializeField] BlockSkin skin;
        [Tooltip("암반 글씨용")]
        [SerializeField] TMP_FontAsset font;

        public static Vector3 BlockCenter(int depth, int col, int cols)
            => new Vector3(col + 0.5f - cols * 0.5f, -depth - 0.5f, 0f);

        readonly Dictionary<int, BlockView[]> _rows = new Dictionary<int, BlockView[]>();
        readonly List<int> _drop = new List<int>();
        readonly Vector3[] _corners = new Vector3[4];
        SimplePool<BlockView> _pool;
        BedrockView _bedrock;   // 암반 간격(25)이 화면 행 수보다 커서 동시에 하나만 보인다
        GameSession _session;
        float _cam;

        /// 화면에 보이는 카메라 기준 깊이 (부드럽게 따라감)
        public float CameraDepth => _cam;

        void Start()
        {
            _session = game.Session;
            _pool = new SimplePool<BlockView>(BlockView.Create(transform), transform, (RowsBelow + 1) * _session.Config.cols);
            _bedrock = BedrockView.Create(transform, _session.Config.cols, font);
            BuildBackdrop();

            _session.OnBlockHit += HandleHit;
            _session.OnDepthChanged += HandleDepthChanged;
            _session.OnRebirth += HandleRebirth;

            _cam = _session.State.depth;
            SyncWindow();
            LateUpdate();
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnDepthChanged -= HandleDepthChanged;
            _session.OnRebirth -= HandleRebirth;
        }

        /// 환생: 지층을 전부 걷어내고 지상(0m)부터 다시 그린다. 카메라도 곧바로 지상으로.
        void HandleRebirth(int gain)
        {
            _drop.Clear();
            _drop.AddRange(_rows.Keys);
            foreach (int d in _drop) ReleaseRow(d);
            _cam = _session.State.depth;
            SyncWindow();
        }

        void BuildBackdrop()
        {
            float width = _session.Config.cols + 2f;
            Backdrop("Sky", SkyColor, new Vector3(0f, 25f, 0f), new Vector3(width, 50f, 1f));
            Backdrop("Grass", GrassColor, new Vector3(0f, 0.1f, 0f), new Vector3(width, 0.2f, 1f));
        }

        void Backdrop(string name, Color color, Vector3 pos, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSprites.Square;
            sr.color = color;
            sr.sortingOrder = -10;
        }

        // ─────────────────────────── 블록 창 ───────────────────────────

        void HandleDepthChanged(int depth) => SyncWindow();

        void SyncWindow()
        {
            int depth = _session.State.depth;

            _drop.Clear();
            foreach (var kv in _rows) if (kv.Key < depth) _drop.Add(kv.Key);
            foreach (int d in _drop) ReleaseRow(d);

            for (int d = depth; d <= depth + RowsBelow; d++)
                if (!_rows.ContainsKey(d)) ShowRow(d);

            foreach (var kv in _rows) Refresh(kv.Key, kv.Value);
        }

        void ShowRow(int depth)
        {
            BalanceConfig cfg = _session.Config;
            RowData row = _session.Strata.GetRow(depth);
            var views = new BlockView[cfg.cols];
            _rows[depth] = views;

            if (row.bedrock)
            {
                if (row.blocks[0].hp > 0)
                    _bedrock.Show(depth, new Vector3(0f, -depth - 0.5f, 0f), (float)(row.blocks[0].hp / row.blocks[0].maxHp));
                return;
            }

            for (int c = 0; c < cfg.cols; c++)
            {
                BlockData b = row.blocks[c];
                if (b.hp <= 0) continue;
                BlockView v = _pool.Get();
                int layer = cfg.LayerIndexAt(depth);
                v.Bind(depth, c, BlockCenter(depth, c, cfg.cols), skin.SpriteFor(layer, b.oreIndex, depth),
                       Tint(depth, b.oreIndex));
                views[c] = v;
            }
        }

        void ReleaseRow(int depth)
        {
            foreach (BlockView v in _rows[depth])
                if (v != null) { v.Hide(); _pool.Return(v); }
            _rows.Remove(depth);
            if (_bedrock.Depth == depth) _bedrock.Hide();
        }

        /// 깊이에 따른 어둡기와 체력 바(깎인 블록만)를 다시 칠한다.
        void Refresh(int depth, BlockView[] views)
        {
            RowData row = _session.Strata.GetRow(depth);
            for (int c = 0; c < views.Length; c++)
            {
                if (views[c] == null) continue;
                BlockData b = row.blocks[c];
                views[c].SetColor(Tint(depth, b.oreIndex));
                views[c].SetBar((float)(b.hp / b.maxHp), true);   // 깎인 블록이면 어느 줄이든 보인다
            }
        }

        /// 지층 물들임에 깊이 어둡기를 곱한다
        Color Tint(int depth, int oreIndex)
        {
            Color c = skin.TintFor(_session.Config.LayerIndexAt(depth), oreIndex);
            float dark = Mathf.Min(DarkenMax, (depth - _session.State.depth - DarkenFrom) * DarkenPerRow);
            if (dark > 0f) c = Color.Lerp(c, Color.black, dark);
            return c;
        }

        void HandleHit(BlockHit hit)
        {
            if (hit.bedrock)
            {
                if (_bedrock.Depth != hit.depth) return;
                if (hit.destroyed) { _bedrock.Hide(); return; }
                BlockData rock = _session.Strata.GetRow(hit.depth).blocks[0];
                _bedrock.PlayHit();
                _bedrock.SetHp((float)(rock.hp / rock.maxHp));
                return;
            }

            if (!_rows.TryGetValue(hit.depth, out BlockView[] views)) return;
            BlockView v = views[hit.col];
            if (v == null) return;

            if (hit.destroyed)
            {
                v.Hide();
                _pool.Return(v);
                views[hit.col] = null;
                return;
            }

            BlockData b = _session.Strata.GetRow(hit.depth).blocks[hit.col];
            v.PlayHit();
            v.SetBar((float)(b.hp / b.maxHp), true);
        }

        // ─────────────────────────── 카메라 ───────────────────────────

        void LateUpdate()
        {
            if (_session == null || worldCamera == null) return;

            _cam += (_session.State.depth - _cam) * Mathf.Min(1f, Time.deltaTime * CameraFollow);

            // 가로 7칸이 화면 너비에 딱 맞게
            float halfWidth = _session.Config.cols * 0.5f;
            worldCamera.orthographicSize = halfWidth / Mathf.Max(0.01f, worldCamera.aspect);

            // 현재 행 윗면(y = -cam)을 필드 위에서 rowTopInField 지점에 맞춘다
            float screenH = Mathf.Max(1, Screen.height);
            float targetY = screenH * (1f - 0.6f * rowTopInField);
            if (field != null)
            {
                field.GetWorldCorners(_corners);   // 오버레이 캔버스라 픽셀 좌표
                float top = _corners[1].y, bottom = _corners[0].y;
                targetY = top - (top - bottom) * rowTopInField;
            }
            float unitsPerPixel = 2f * worldCamera.orthographicSize / screenH;
            float camY = -_cam + (screenH * 0.5f - targetY) * unitsPerPixel;

            worldCamera.transform.position = new Vector3(0f, camY, -10f);
        }
    }
}
