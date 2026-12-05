using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 탭 가속: 지층 화면을 두드리면 <see cref="GameSession.Tap"/>을 부르고,
    /// 두드린 자리에 작은 링을, 지층 아래쪽에 가속 게이지를 띄운다.
    /// 버튼·시트 위를 누른 것은 탭으로 치지 않는다. 화면을 안 건드려도 게임은 그대로 돈다.
    /// </summary>
    public class TapBoostView : MonoBehaviour
    {
        const int RingSortingOrder = 22;
        const float RingLife = 0.22f, RingFrom = 0.25f, RingTo = 0.9f;   // 칸 단위 지름
        const int MaxRings = 16;
        const float GaugeW = 320f, GaugeH = 22f, GaugeBottom = 36f;
        const float FadeSpeed = 6f;

        static readonly Color RingColor = new Color(1f, 1f, 1f, 0.85f);
        static readonly Color BarBack = new Color32(0x3A, 0x2A, 0x1E, 200);
        static readonly Color BarLow = new Color32(0xFF, 0xD4, 0x47, 255);
        static readonly Color BarHigh = new Color32(0xFF, 0x6A, 0x2A, 255);

        [SerializeField] GameController game;
        [SerializeField] Camera worldCamera;
        [Tooltip("지층이 보이는 영역. 이 안을 누르면 탭으로 친다. 게이지도 여기 아래쪽에 붙는다")]
        [SerializeField] RectTransform field;
        [SerializeField] TMP_FontAsset font;
        [SerializeField] Material fontMaterial;

        class Ring { public SpriteRenderer sr; public float t; }

        readonly List<Ring> _live = new List<Ring>();
        readonly Stack<Ring> _idle = new Stack<Ring>();
        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        PointerEventData _probe;
        GameSession _session;
        Transform _ringRoot;

        CanvasGroup _gauge;
        RectTransform _fill;
        Image _fillImage;
        TMP_Text _label;
        bool _tappedOnce;
        int _shownTenths = -1;

        void Start()
        {
            _session = game.Session;
            _ringRoot = new GameObject("TapRings").transform;
            BuildGauge();
        }

        void Update()
        {
            if (_session == null) return;
            ReadTaps();
            UpdateRings();
            UpdateGauge();
        }

        // ─────────────────────────── 입력 ───────────────────────────

        void ReadTaps()
        {
            var touch = Touchscreen.current;
            if (touch != null)
            {
                // 여러 손가락으로 두드려도 한 번씩 센다
                foreach (var t in touch.touches)
                    if (t.press.wasPressedThisFrame) TryTap(t.position.ReadValue());
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) TryTap(mouse.position.ReadValue());
        }

        void TryTap(Vector2 screen)
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(field, screen, null)) return;
            if (OverUi(screen)) return;

            _session.Tap();
            _tappedOnce = true;
            Vector3 w = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -worldCamera.transform.position.z));
            SpawnRing(new Vector3(w.x, w.y, 0f));
        }

        /// 버튼·시트·팝업 위인지. 지층 영역(field) 자체와 그 안의 표시만 있는 것은 막지 않는다
        bool OverUi(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            if (_probe == null) _probe = new PointerEventData(es);
            _probe.position = screen;
            _hits.Clear();
            es.RaycastAll(_probe, _hits);
            foreach (var h in _hits)
                if (h.gameObject != null && !h.gameObject.transform.IsChildOf(field)) return true;
            return false;
        }

        // ─────────────────────────── 링 ───────────────────────────

        void SpawnRing(Vector3 pos)
        {
            if (_live.Count >= MaxRings) return;
            Ring r = _idle.Count > 0 ? _idle.Pop() : CreateRing();
            r.sr.transform.position = pos;
            r.t = 0f;
            r.sr.gameObject.SetActive(true);
            _live.Add(r);
        }

        Ring CreateRing()
        {
            var go = new GameObject("TapRing");
            go.transform.SetParent(_ringRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSprites.Ring;
            sr.sortingOrder = RingSortingOrder;
            return new Ring { sr = sr };
        }

        void UpdateRings()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                Ring r = _live[i];
                r.t += dt / RingLife;
                if (r.t >= 1f)
                {
                    r.sr.gameObject.SetActive(false);
                    _live.RemoveAt(i);
                    _idle.Push(r);
                    continue;
                }
                float e = 1f - (1f - r.t) * (1f - r.t);   // 빨리 퍼졌다가 느려진다
                float size = Mathf.Lerp(RingFrom, RingTo, e);
                r.sr.transform.localScale = Vector3.one * (size / SpriteSize(r.sr));
                Color c = RingColor;
                c.a *= 1f - r.t;
                r.sr.color = c;
            }
        }

        static float SpriteSize(SpriteRenderer sr) => Mathf.Max(0.0001f, sr.sprite.bounds.size.x);

        // ─────────────────────────── 게이지 ───────────────────────────

        void BuildGauge()
        {
            var root = new GameObject("TapBoostGauge", typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(field, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(GaugeW, GaugeH + 52f);
            rt.anchoredPosition = new Vector2(0f, GaugeBottom);
            _gauge = root.AddComponent<CanvasGroup>();
            _gauge.blocksRaycasts = false;
            _gauge.interactable = false;

            var back = NewImage(rt, "Back", BarBack);
            back.anchorMin = new Vector2(0f, 0f); back.anchorMax = new Vector2(1f, 0f);
            back.pivot = new Vector2(0.5f, 0f);
            back.sizeDelta = new Vector2(0f, GaugeH);
            back.anchoredPosition = Vector2.zero;

            _fill = NewImage(back, "Fill", BarLow);
            _fill.anchorMin = Vector2.zero; _fill.anchorMax = new Vector2(0f, 1f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.offsetMin = new Vector2(3f, 3f); _fill.offsetMax = new Vector2(3f, -3f);
            _fillImage = _fill.GetComponent<Image>();

            var labelGo = new GameObject("Label", typeof(RectTransform));
            var lrt = (RectTransform)labelGo.transform;
            lrt.SetParent(rt, false);
            lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(-200f, GaugeH + 4f); lrt.offsetMax = new Vector2(200f, 0f);
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            if (fontMaterial != null) label.fontSharedMaterial = fontMaterial;
            label.fontSize = 36f;
            label.characterSpacing = 2f;
            label.alignment = TextAlignmentOptions.Bottom;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            label.color = Color.white;
            _label = label;

            _gauge.alpha = 1f;
            ShowHint();
        }

        static RectTransform NewImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        void ShowHint()
        {
            _label.text = "화면을 두드리면 빨라져요!";
            _fill.gameObject.SetActive(false);
            _shownTenths = -1;
        }

        void UpdateGauge()
        {
            float heat = _session.TapHeat;

            // 한 번도 안 두드렸으면 안내 문구를 깜빡이고, 그 뒤로는 가속 중에만 보인다
            if (!_tappedOnce)
            {
                _gauge.alpha = 0.55f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                return;
            }

            float target = heat > 0f ? 1f : 0f;
            _gauge.alpha = Mathf.MoveTowards(_gauge.alpha, target, FadeSpeed * Time.unscaledDeltaTime);
            if (_gauge.alpha <= 0f) return;

            if (!_fill.gameObject.activeSelf) _fill.gameObject.SetActive(true);
            float inner = GaugeW - 6f;
            _fill.sizeDelta = new Vector2(inner * heat, _fill.sizeDelta.y);
            _fillImage.color = Color.Lerp(BarLow, BarHigh, heat);

            int tenths = Mathf.RoundToInt(_session.SpeedBoost * 10f);
            if (tenths != _shownTenths)
            {
                _shownTenths = tenths;
                _label.text = "탭 가속 ×" + (tenths / 10f).ToString("0.0");
            }
        }

        void OnDestroy()
        {
            if (_ringRoot != null) Destroy(_ringRoot.gameObject);
        }
    }
}
