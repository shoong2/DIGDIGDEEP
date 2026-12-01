using TMPro;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 광부 분대를 도형으로 그린다. 장착 칸이 빈 광부는 숨긴다.
    /// 크기는 프로토타입(칸 너비 약 51px)의 픽셀 값을 칸 단위로 옮긴 것.
    /// </summary>
    public class MinerView : MonoBehaviour
    {
        const float Px = 1f / 51.4f;      // 프로토타입 1픽셀 = 칸 단위
        const float Scale = 1.25f;        // 휴대폰에서 잘 보이게 살짝 키움
        const int Order = 10;

        static readonly Color Shadow = new Color(0f, 0f, 0f, 0.2f);
        static readonly Color Body = new Color32(0x3B, 0x6F, 0xB6, 255);
        static readonly Color Skin = new Color32(0xFF, 0xD9, 0xB8, 255);
        static readonly Color Helmet = new Color32(0xFF, 0xC2, 0x1A, 255);
        static readonly Color Lamp = new Color32(0xFF, 0xF6, 0xB0, 255);
        static readonly Color Handle = new Color32(0x7A, 0x55, 0x32, 255);
        static readonly Color Dynamite = new Color32(0xDD, 0x33, 0x33, 255);

        [SerializeField] GameController game;
        [SerializeField] TMP_FontAsset font;

        class Figure
        {
            public Transform root, tool;
            public SpriteRenderer toolHead;
            public TextMeshPro label;
            public int shownKey = -1;   // 등급·종류가 바뀔 때만 다시 칠한다
            public float y, vy;         // 화면상 발 높이와 낙하 속도
            public bool placed;
        }

        Figure[] _figures;
        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _figures = new Figure[PlayerState.EquipSlots];
            for (int i = 0; i < _figures.Length; i++) _figures[i] = Build(i);
            _session.OnRebirth += HandleRebirth;
        }

        void OnDestroy()
        {
            if (_session != null) _session.OnRebirth -= HandleRebirth;
        }

        /// 환생하면 지상에 바로 선다 (깊은 곳에서 떨어지는 게 아니라 위로 올라가므로)
        void HandleRebirth(int gain)
        {
            foreach (var f in _figures) f.placed = false;
        }

        Figure Build(int index)
        {
            var f = new Figure();
            f.root = new GameObject("Miner" + (index + 1)).transform;
            f.root.SetParent(transform, false);
            f.root.localScale = Vector3.one * Scale;

            Part(f.root, RuntimeSprites.Circle, Shadow, 0f, 0f, 24, 6, Order);
            Part(f.root, RuntimeSprites.Square, Body, 0f, 11, 16, 18, Order + 1);
            Part(f.root, RuntimeSprites.Circle, Helmet, 0f, 29, 18, 18, Order + 1);   // 머리 뒤에 깔린 헬멧
            Part(f.root, RuntimeSprites.Circle, Skin, 0f, 26, 16, 16, Order + 2);
            Part(f.root, RuntimeSprites.Square, Lamp, 0f, 34, 4, 4, Order + 3);

            f.tool = new GameObject("Tool").transform;
            f.tool.SetParent(f.root, false);
            f.tool.localPosition = new Vector3(8 * Px, 14 * Px, 0f);
            Part(f.tool, RuntimeSprites.Square, Handle, 0f, 7, 3, 18, Order + 4);
            f.toolHead = Part(f.tool, RuntimeSprites.Square, Color.white, 0f, 16, 16, 4, Order + 5);

            var labelGo = new GameObject("Grade");
            labelGo.transform.SetParent(f.root, false);
            labelGo.transform.localPosition = new Vector3(0f, 46 * Px, 0f);
            f.label = labelGo.AddComponent<TextMeshPro>();
            if (font != null) f.label.font = font;
            f.label.fontSize = 2f;
            f.label.alignment = TextAlignmentOptions.Center;
            f.label.color = Color.white;
            f.label.outlineWidth = 0.2f;
            f.label.outlineColor = new Color(0f, 0f, 0f, 0.6f);
            f.label.rectTransform.sizeDelta = new Vector2(1f, 0.4f);
            f.label.sortingOrder = Order + 6;
            return f;
        }

        /// 프로토타입 픽셀 좌표(가운데 x, 바닥 기준 y, 크기)로 부품 하나를 만든다.
        static SpriteRenderer Part(Transform parent, Sprite sprite, Color color, float x, float y, float w, float h, int order)
        {
            var go = new GameObject(sprite.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x * Px, y * Px, 0f);
            go.transform.localScale = new Vector3(w * Px, h * Px, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        /// 도구 머리 모양 (프로토타입 그대로): 곡괭이 가로 날, 삽 넓은 날, 드릴 삼각 날, 다이너마이트 빨간 통
        static void ShapeToolHead(SpriteRenderer head, ToolPatternKind kind, Color gradeColor)
        {
            switch (kind)
            {
                case ToolPatternKind.Wide:  SetPart(head, RuntimeSprites.Square,   gradeColor, 19.5f, 10, 9);  break;
                case ToolPatternKind.Deep:  SetPart(head, RuntimeSprites.Triangle, gradeColor, 22f,   10, 12); break;
                case ToolPatternKind.Blast: SetPart(head, RuntimeSprites.Square,   Dynamite,   19f,   8,  10); break;
                default:                    SetPart(head, RuntimeSprites.Square,   gradeColor, 16f,   16, 4);  break;
            }
        }

        static void SetPart(SpriteRenderer sr, Sprite sprite, Color color, float y, float w, float h)
        {
            sr.sprite = sprite;
            sr.color = color;
            sr.transform.localPosition = new Vector3(0f, y * Px, 0f);
            sr.transform.localScale = new Vector3(w * Px, h * Px, 1f);
        }

        const float Gravity = 60f;      // 칸/초². 2칸을 약 0.26초에 떨어진다
        const float ClimbSpeed = 14f;   // 칸/초. 구멍에서 옆 블록 위로 올라설 때

        /// 바닥보다 위에 있으면 중력으로 떨어지고, 아래에 있으면(옆 블록으로 옮겨 감) 빠르게 올라선다.
        static float Settle(float y, ref float vy, float ground, float dt)
        {
            if (y > ground)
            {
                vy -= Gravity * dt;
                y += vy * dt;
                if (y <= ground) { y = ground; vy = 0f; }
            }
            else
            {
                vy = 0f;
                y = Mathf.MoveTowards(y, ground, ClimbSpeed * dt);
            }
            return y;
        }

        void LateUpdate()
        {
            if (_session == null) return;
            PlayerState state = _session.State;
            float half = _session.Config.cols * 0.5f;

            for (int i = 0; i < _figures.Length; i++)
            {
                Figure f = _figures[i];
                ToolSlot slot = state.equipped[i];
                bool active = !slot.IsEmpty;
                if (f.root.gameObject.activeSelf != active) f.root.gameObject.SetActive(active);
                if (!active) { f.placed = false; continue; }   // 다시 장착되면 바닥에서 시작

                Miner m = _session.Squad.Miners[i];
                float ground = -_session.Squad.GroundRow(i);
                if (!f.placed) { f.y = ground; f.vy = 0f; f.placed = true; }
                f.y = Settle(f.y, ref f.vy, ground, Time.deltaTime);
                f.root.localPosition = new Vector3(m.x - half, f.y, 0f);
                // 쉬는 자세(뒤로 젖힘)에서 앞으로 내려찍는다
                f.tool.localRotation = Quaternion.Euler(0f, 0f, (1.2f - 1.6f * m.swing) * Mathf.Rad2Deg);

                int key = slot.grade * 16 + slot.typeIndex;
                if (f.shownKey != key)
                {
                    f.shownKey = key;
                    ShapeToolHead(f.toolHead, _session.Tools[slot.typeIndex].pattern, Grades.Color(slot.grade));
                    f.label.text = Grades.Name(slot.grade);
                }
            }
        }
    }
}
