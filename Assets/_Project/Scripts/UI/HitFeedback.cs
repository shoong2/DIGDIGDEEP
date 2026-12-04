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
        readonly List<DamagePopup> _live = new List<DamagePopup>(MaxLive);
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _pool = new SimplePool<DamagePopup>(CreateTemplate(), transform, 24);
            _session.OnBlockHit += HandleHit;
        }

        void OnDestroy()
        {
            if (_session != null) _session.OnBlockHit -= HandleHit;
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

            int gems = _session.Config.ores[hit.oreIndex].gems;
            if (hit.destroyed && gems > 0)
                Spawn(p + Vector3.up * 0.3f, "보석 +" + gems, GemColor, 1.3f);
        }

        DamagePopup Spawn(Vector3 pos, string label, Color color, float scale)
        {
            _pool.ReclaimFinished(_live, x => x.Finished);
            if (_live.Count >= MaxLive) return null;

            DamagePopup popup = _pool.Get();
            popup.Play(pos, label, color, scale);
            _live.Add(popup);
            return popup;
        }
    }
}
