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
        [SerializeField] float fontSize = 2.4f;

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
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color(0f, 0f, 0f, 0.55f);
            text.rectTransform.sizeDelta = new Vector2(3f, 0.6f);
            text.sortingOrder = SortingOrder;
            go.AddComponent<DamagePopup>();
            return go.GetComponent<DamagePopup>();
        }

        void HandleHit(BlockHit hit)
        {
            Vector3 p = StrataView.BlockCenter(hit.depth, hit.col, _session.Config.cols)
                      + new Vector3(Random.Range(-Jitter, Jitter), 0.1f, 0f);
            Spawn(p, NumberFormat.Short(hit.damage), DamageColor, 1f);

            int gems = _session.Config.ores[hit.oreIndex].gems;
            if (hit.destroyed && gems > 0)
                Spawn(p + Vector3.up * 0.3f, "보석 +" + gems, GemColor, 1.3f);
        }

        void Spawn(Vector3 pos, string label, Color color, float scale)
        {
            _pool.ReclaimFinished(_live, x => x.Finished);
            if (_live.Count >= MaxLive) return;

            DamagePopup popup = _pool.Get();
            popup.Play(pos, label, color, scale);
            _live.Add(popup);
        }
    }
}
