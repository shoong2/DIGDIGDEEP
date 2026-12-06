using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DigDeep
{
    /// <summary>
    /// 큰 암반 한 덩어리: 보석 광맥이 박힌 봉인 바위. 칸으로 나누지 않고 가로 전체를 한 장으로 그린다.
    /// 체력이 75·50·25% 아래로 내려갈 때마다 금이 커지고, 금 사이로 광맥 빛이 새어 나온다.
    /// 깨지면 빛이 터지며 보석 조각이 흩어진다. 판정은 1행·공유 체력 그대로이고, 이 컴포넌트는 그리기만 한다.
    /// </summary>
    public class BedrockView : MonoBehaviour
    {
        const int Px = 16;                 // 1칸 = 16픽셀 (블록 그림과 같은 밀도)
        const float FlashTime = 0.08f;
        const float PunchScale = 0.96f, CrackPunchScale = 0.9f;
        const float RecoverSpeed = 14f;
        const float BarHeight = 0.14f;
        const float BarY = -0.33f;
        const float BarInset = 0.6f;       // 체력 바 좌우 여백 (칸)
        const int Order = 1;               // 블록(0~4)과 같은 층. 광부(10) 아래
        const int FxOrder = 13;            // 터지는 빛·조각은 광부 위

        static readonly float[] CrackAt = { 0.75f, 0.5f, 0.25f };

        static readonly Color RockTint = new Color(0.72f, 0.7f, 0.84f);          // 보랏빛이 도는 단단한 돌
        static readonly Color Outline = new Color32(0x16, 0x14, 0x1E, 255);
        static readonly Color TopLight = new Color32(0x9A, 0x96, 0xB0, 255);
        static readonly Color CrackDark = new Color32(0x12, 0x10, 0x18, 255);
        static readonly Color CrackShade = new Color32(0x2C, 0x28, 0x38, 255);
        static readonly Color GemA = new Color32(0x7E, 0xE8, 0xFF, 255);         // 하늘빛 보석 (보석 재화 색)
        static readonly Color GemB = new Color32(0xC3, 0x8B, 0xFF, 255);         // 보랏빛 보석
        static readonly Color GemEdge = new Color32(0x2A, 0x3C, 0x6E, 255);
        static readonly Color Glow = new Color(0.55f, 0.92f, 1f, 1f);
        static readonly Color BarFrame = new Color32(0x16, 0x14, 0x1E, 255);
        static readonly Color BarBack = new Color32(0x3A, 0x34, 0x48, 255);
        static readonly Color BarFill = new Color32(0xFF, 0x6B, 0x4A, 255);

        /// 금이 한 단계 더 갔을 때 (단계 1~3, 암반 가운데). 화면 흔들림 등이 듣는다
        public static event Action<int, Vector3> Cracked;

        SpriteRenderer _body, _veins, _cracks, _flash;
        readonly List<SpriteRenderer> _glows = new List<SpriteRenderer>();
        readonly List<Vector2> _gemSpots = new List<Vector2>();   // 광맥 자리 (로컬, 칸 단위)
        readonly Sprite[] _crackStages = new Sprite[CrackAt.Length + 1];
        Sprite _veinSprite;
        Transform _fill;
        TextMeshPro _label;
        int _cols, _stage, _percent = -1;
        float _flashT, _glowAmount;
        bool _punching;

        // 터질 때·금 갈 때 튀는 조각 (암반이 꺼져도 남도록 따로 둔다)
        Transform _fxRoot;
        class Piece { public SpriteRenderer sr; public Vector3 vel; public float t, life, spin; public bool flash; }
        readonly List<Piece> _pieces = new List<Piece>();
        readonly Stack<Piece> _idle = new Stack<Piece>();
        static Sprite _shard;

        public int Depth { get; private set; } = -1;

        public static BedrockView Create(Transform parent, int cols, Sprite rock, TMP_FontAsset font)
        {
            var go = new GameObject("Bedrock");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<BedrockView>();
            v._cols = cols;

            // 바위: 암반 그림을 가로로 이어 깐다 (그림이 없으면 단색)
            v._body = NewRenderer(go.transform, "Rock", Order);
            if (rock != null)
            {
                v._body.sprite = rock;
                v._body.drawMode = SpriteDrawMode.Tiled;
                v._body.size = new Vector2(cols, 1f);
            }
            else
            {
                v._body.sprite = RuntimeSprites.Square;
                v._body.transform.localScale = new Vector3(cols, 1f, 1f);
            }
            v._body.color = RockTint;

            // 광맥 뒤에서 새는 빛 (체력이 줄수록 밝아진다)
            v._veins = NewRenderer(go.transform, "Veins", Order + 2);
            v._cracks = NewRenderer(go.transform, "Cracks", Order + 3);
            v._flash = NewRenderer(go.transform, "Flash", Order + 4);
            v._flash.sprite = RuntimeSprites.Square;
            v._flash.transform.localScale = new Vector3(cols, 1f, 1f);
            v._flash.color = Color.clear;

            // 체력 바: 어두운 테두리 + 바탕 + 채움
            float barW = cols - BarInset * 2f;
            Part(go.transform, BarFrame, 0f, BarY, barW + 0.1f, BarHeight + 0.1f, Order + 5);
            Part(go.transform, BarBack, 0f, BarY, barW, BarHeight, Order + 6);
            v._fill = Part(go.transform, BarFill, 0f, BarY, barW, BarHeight, Order + 7).transform;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            v._label = labelGo.AddComponent<TextMeshPro>();
            if (font != null) v._label.font = font;
            v._label.fontSize = 3f;
            v._label.alignment = TextAlignmentOptions.Center;
            v._label.color = Color.white;
            v._label.textWrappingMode = TextWrappingModes.NoWrap;
            v._label.rectTransform.sizeDelta = new Vector2(cols, 0.6f);
            v._label.sortingOrder = Order + 8;

            // 조각은 암반이 꺼진 뒤에도 날아가야 하므로 따로 둔 오브젝트가 움직인다
            v._fxRoot = new GameObject("BedrockFx").transform;
            v._fxRoot.SetParent(parent, false);
            v._fxRoot.gameObject.AddComponent<FxTicker>().view = v;

            go.SetActive(false);
            return v;
        }

        static SpriteRenderer NewRenderer(Transform parent, string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        static SpriteRenderer Part(Transform parent, Color color, float x, float y, float w, float h, int order)
        {
            var sr = NewRenderer(parent, "Part", order);
            sr.transform.localPosition = new Vector3(x, y, 0f);
            sr.transform.localScale = new Vector3(w, h, 1f);
            sr.sprite = RuntimeSprites.Square;
            sr.color = color;
            return sr;
        }

        // ─────────────────────────── 보이기 ───────────────────────────

        /// 행 depth의 자리에 띄운다. 중심은 블록 중심과 같은 높이. 무늬는 깊이마다 다르다
        public void Show(int depth, Vector3 center, float hpRatio)
        {
            if (Depth != depth) Paint(depth);
            Depth = depth;
            transform.position = center;
            transform.localScale = Vector3.one;
            _flash.color = Color.clear;
            _punching = false;
            _stage = StageFor(hpRatio);
            _cracks.sprite = _crackStages[_stage];
            _percent = -1;
            SetHp(hpRatio);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Depth = -1;
            gameObject.SetActive(false);
        }

        /// 깨졌다: 빛이 터지고 보석 조각이 흩어진 뒤 사라진다
        public void Break()
        {
            if (!gameObject.activeSelf) return;
            Vector3 c = transform.position;
            Burst(c, 1.6f, 0.35f);
            foreach (Vector2 g in _gemSpots)
                for (int k = 0; k < 3; k++)
                    Shard(c + (Vector3)g, new Vector3(Random.Range(-3f, 3f), Random.Range(2.5f, 6.5f), 0f),
                          k % 2 == 0 ? GemA : GemB, Random.Range(0.16f, 0.26f), 0.9f);
            for (int k = 0; k < 10; k++)
                Shard(c + new Vector3(Random.Range(-_cols * 0.45f, _cols * 0.45f), Random.Range(-0.3f, 0.3f), 0f),
                      new Vector3(Random.Range(-2f, 2f), Random.Range(1.5f, 4.5f), 0f),
                      Color.Lerp(RockTint * 0.6f, Color.white, 0.15f), Random.Range(0.14f, 0.22f), 0.8f);
            Hide();
        }

        public void SetHp(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            float full = _cols - BarInset * 2f;
            _fill.localScale = new Vector3(full * ratio, BarHeight, 1f);
            _fill.localPosition = new Vector3(-full * (1f - ratio) * 0.5f, BarY, 0f);

            int pct = Mathf.CeilToInt(ratio * 100f);
            if (pct != _percent)
            {
                _percent = pct;
                _label.text = Depth + "m 암반  <size=80%><color=#FFD0C4>" + pct + "%</color></size>";
            }

            _glowAmount = 1f - ratio;
            _veins.color = Color.Lerp(new Color(0.62f, 0.62f, 0.7f), Color.white, 0.35f + 0.65f * _glowAmount);

            int stage = StageFor(ratio);
            if (stage > _stage && gameObject.activeInHierarchy)
            {
                _stage = stage;
                _cracks.sprite = _crackStages[stage];
                CrackPop(stage);
            }
        }

        static int StageFor(float ratio)
        {
            int s = 0;
            foreach (float at in CrackAt) if (ratio < at) s++;
            return s;
        }

        public void PlayHit()
        {
            _flash.color = new Color(1f, 1f, 1f, 0.35f);
            _flashT = FlashTime;
            transform.localScale = new Vector3(1f, PunchScale, 1f);
            _punching = true;
        }

        /// 금이 한 단계 더 갔다: 크게 움찔, 금 자리에서 빛과 돌 조각이 튄다
        void CrackPop(int stage)
        {
            transform.localScale = new Vector3(1f, CrackPunchScale, 1f);
            _flash.color = new Color(0.7f, 0.95f, 1f, 0.6f);
            _flashT = FlashTime * 2f;
            _punching = true;

            Vector3 c = transform.position;
            for (int k = 0; k < 6 + stage * 2; k++)
            {
                Vector3 p = c + new Vector3(Random.Range(-_cols * 0.45f, _cols * 0.45f), Random.Range(0f, 0.45f), 0f);
                bool gem = k % 3 == 0;
                Shard(p, new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(1.5f, 3.5f), 0f),
                      gem ? GemA : RockTint * 0.7f, Random.Range(0.1f, 0.18f), 0.6f);
            }
            if (_gemSpots.Count > 0) Burst(c + (Vector3)_gemSpots[Random.Range(0, _gemSpots.Count)], 0.6f + 0.2f * stage, 0.22f);
            Cracked?.Invoke(stage, c);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_punching)
            {
                if (_flashT > 0f)
                {
                    _flashT -= dt;
                    if (_flashT <= 0f) _flash.color = Color.clear;
                }
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, RecoverSpeed * dt);
                if (_flashT <= 0f && Mathf.Abs(transform.localScale.y - 1f) < 0.001f)
                {
                    transform.localScale = Vector3.one;
                    _punching = false;
                }
            }

            // 광맥 빛: 체력이 줄수록 밝고 빠르게 일렁인다
            float t = Time.time;
            for (int i = 0; i < _glows.Count; i++)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * (2.2f + 3f * _glowAmount) + i * 1.7f);
                float a = (0.25f + 0.6f * _glowAmount) * (0.7f + 0.3f * pulse);
                Color g = Glow; g.a = a;
                _glows[i].color = g;
                _glows[i].transform.localScale = Vector3.one * (0.55f + 0.35f * _glowAmount + 0.06f * pulse);
            }
        }

        // ─────────────────────────── 조각·빛 ───────────────────────────

        class FxTicker : MonoBehaviour
        {
            public BedrockView view;
            void LateUpdate() { if (view != null) view.TickPieces(Time.deltaTime); }
        }

        void TickPieces(float dt)
        {
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece p = _pieces[i];
                p.t += dt / p.life;
                if (p.t >= 1f)
                {
                    p.sr.gameObject.SetActive(false);
                    _pieces.RemoveAt(i);
                    _idle.Push(p);
                    continue;
                }
                Color c = p.sr.color;
                if (p.flash)
                {
                    // 퍼지는 빛: 커지며 사라진다
                    float e = 1f - (1f - p.t) * (1f - p.t);
                    p.sr.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, p.vel.x, e);
                    c.a = (1f - p.t) * 0.8f;
                }
                else
                {
                    p.vel.y -= 14f * dt;
                    p.sr.transform.position += p.vel * dt;
                    p.sr.transform.Rotate(0f, 0f, p.spin * dt);
                    c.a = 1f - Mathf.InverseLerp(0.6f, 1f, p.t);
                }
                p.sr.color = c;
            }
        }

        Piece TakePiece()
        {
            if (_pieces.Count >= 80) return null;
            Piece p = _idle.Count > 0 ? _idle.Pop() : new Piece { sr = NewRenderer(_fxRoot, "Piece", FxOrder) };
            p.t = 0f;
            p.sr.transform.rotation = Quaternion.identity;
            p.sr.gameObject.SetActive(true);
            _pieces.Add(p);
            return p;
        }

        void Shard(Vector3 pos, Vector3 vel, Color color, float size, float life)
        {
            Piece p = TakePiece();
            if (p == null) return;
            p.flash = false;
            p.sr.sprite = ShardSprite;
            p.sr.sortingOrder = FxOrder;
            p.sr.color = color;
            p.sr.transform.position = pos;
            p.sr.transform.localScale = Vector3.one * size;
            p.vel = vel;
            p.life = life;
            p.spin = Random.Range(-540f, 540f);
        }

        /// 둥글게 퍼지는 빛. size = 최종 지름(칸)
        void Burst(Vector3 pos, float size, float life)
        {
            Piece p = TakePiece();
            if (p == null) return;
            p.flash = true;
            p.sr.sprite = SoftSprite;
            p.sr.sortingOrder = FxOrder - 1;
            p.sr.color = Glow;
            p.sr.transform.position = pos;
            p.vel = new Vector3(size * 2f, 0f, 0f);
            p.life = life;
        }

        static Sprite _soft;

        /// 가운데서 바깥으로 부드럽게 옅어지는 빛 (1유닛 지름, 흰색)
        static Sprite SoftSprite
        {
            get
            {
                if (_soft != null) return _soft;
                const int n = 32;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 2f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * (1f - d) * (1f - d)));
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                return _soft;
            }
        }

        /// 마름모 보석 조각 (1유닛 크기, 흰색 - 물들여 쓴다)
        static Sprite ShardSprite
        {
            get
            {
                if (_shard != null) return _shard;
                const int n = 7;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int d = Mathf.Abs(x - 3) + Mathf.Abs(y - 3);
                    byte v = (byte)(d <= 1 ? 255 : 215);
                    px[y * n + x] = d <= 3 ? new Color32(v, v, v, 255) : new Color32(0, 0, 0, 0);
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _shard = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                return _shard;
            }
        }

        // ─────────────────────────── 무늬 그리기 ───────────────────────────

        /// 깊이마다 다른 광맥·금 무늬를 픽셀로 그린다 (암반은 25m마다 하나라 그때만 만든다)
        void Paint(int depth)
        {
            var rnd = new System.Random(depth * 7919 + 17);
            int w = _cols * Px, h = Px;

            foreach (var g in _glows) Destroy(g.gameObject);
            _glows.Clear();
            _gemSpots.Clear();
            FreeSprite(_veinSprite);
            for (int i = 0; i < _crackStages.Length; i++) { FreeSprite(_crackStages[i]); _crackStages[i] = null; }

            // ── 광맥: 테두리 + 윗면 빛 + 보석 무리 ──
            var veins = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                veins[x] = Outline;                         // 아래
                veins[(h - 1) * w + x] = Outline;           // 위
                if (x > 0 && x < w - 1) veins[(h - 2) * w + x] = TopLight;
            }
            for (int y = 0; y < h; y++) { veins[y * w] = Outline; veins[y * w + w - 1] = Outline; }

            // 보석 자리: 가운데 글자 양옆으로 3개씩, 아래 체력 바는 피한다
            var spots = new List<Vector2Int>();
            int clear = Mathf.RoundToInt(Px * 1.25f);
            int perSide = Mathf.Max(2, (_cols - 1) / 2);
            for (int side = 0; side < 2; side++)
            {
                int from = side == 0 ? 5 : w / 2 + clear;
                int to = side == 0 ? w / 2 - clear : w - 5;
                float step = (to - from) / (float)perSide;
                for (int i = 0; i < perSide; i++)
                    spots.Add(new Vector2Int(Mathf.RoundToInt(from + step * (i + 0.5f) + rnd.Next(-2, 3)), rnd.Next(7, 11)));
            }

            // 보석 사이를 잇는 가는 광맥 줄
            for (int i = 0; i + 1 < spots.Count; i++)
                Line(veins, w, h, spots[i], spots[i + 1], new Color32(0x4E, 0x6C, 0xA8, 255), rnd, 0.55f);

            for (int i = 0; i < spots.Count; i++)
            {
                Color gem = i % 3 == 1 ? GemB : GemA;
                Gem(veins, w, h, spots[i], gem, i % perSide == perSide / 2 ? 3 : 2);
                Vector2 local = new Vector2((spots[i].x + 0.5f) / Px - _cols * 0.5f, (spots[i].y + 0.5f) / Px - 0.5f);
                _gemSpots.Add(local);

                var glow = NewRenderer(transform, "Glow", Order + 1);
                glow.sprite = SoftSprite;
                glow.transform.localPosition = local;
                _glows.Add(glow);
            }
            _veinSprite = MakeSprite(veins, w, h, "BedrockVeins");
            _veins.sprite = _veinSprite;

            // ── 금: 단계마다 앞 단계 금에 더한다. 2단계부터 금 속에 광맥 빛이 비친다 ──
            var cracks = new Color32[w * h];
            _crackStages[0] = MakeSprite(cracks, w, h, "BedrockCrack0");
            int[] perStage = { 3, 4, 5 };
            for (int s = 1; s <= CrackAt.Length; s++)
            {
                for (int k = 0; k < perStage[s - 1]; k++)
                {
                    // 위 가장자리나 보석에서 출발해 비스듬히 뻗는다
                    Vector2Int start = k % 2 == 0 || spots.Count == 0
                        ? new Vector2Int(rnd.Next(4, w - 4), h - 2)
                        : spots[rnd.Next(spots.Count)];
                    Crack(cracks, w, h, start, 8 + s * 4 + rnd.Next(6), rnd, s >= 2 ? 0.3f : 0f);
                }
                _crackStages[s] = MakeSprite(cracks, w, h, "BedrockCrack" + s);
            }
        }

        static void Gem(Color32[] px, int w, int h, Vector2Int c, Color color, int r)
        {
            // 어두운 테두리의 마름모, 가운데 위쪽에 반짝이는 점
            for (int dy = -r - 1; dy <= r + 1; dy++)
            for (int dx = -r - 1; dx <= r + 1; dx++)
            {
                int d = Mathf.Abs(dx) + Mathf.Abs(dy);
                if (d > r + 1) continue;
                Color c32 = d == r + 1 ? GemEdge : d == r ? color * 0.78f : color;
                c32.a = 1f;
                Put(px, w, h, c.x + dx, c.y + dy, c32);
            }
            Put(px, w, h, c.x - (r > 1 ? 1 : 0), c.y + (r > 1 ? 1 : 0), Color.white);
        }

        static void Line(Color32[] px, int w, int h, Vector2Int a, Vector2Int b, Color32 color, System.Random rnd, float keep)
        {
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            for (int i = 1; i < steps; i++)
            {
                if (rnd.NextDouble() > keep) continue;
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t) + (rnd.Next(3) - 1) * 0.6f);
                if (y >= 3 && y <= h - 3) Put(px, w, h, x, y, color);
            }
        }

        static void Crack(Color32[] px, int w, int h, Vector2Int p, int length, System.Random rnd, float lit)
        {
            int dirX = rnd.Next(2) == 0 ? -1 : 1;
            for (int i = 0; i < length; i++)
            {
                bool inner = i > 1 && i < length - 2;
                Color32 c = inner && rnd.NextDouble() < lit ? (Color32)Glow : CrackDark;
                Put(px, w, h, p.x, p.y, c);
                // 금 아래쪽 한 픽셀을 그늘로 칠해 두께를 준다
                if (p.y - 1 >= 1 && px[(p.y - 1) * w + p.x].a == 0) Put(px, w, h, p.x, p.y - 1, CrackShade);
                // 주로 아래·옆으로 갈라진다
                int r = rnd.Next(10);
                if (r < 4) p.y--;
                else if (r < 8) p.x += dirX;
                else { p.x += dirX; p.y--; }
                if (rnd.Next(12) == 0) dirX = -dirX;
                if (p.y < 1 || p.x < 1 || p.x >= w - 1) break;
            }
        }

        static void Put(Color32[] px, int w, int h, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[y * w + x] = c;
        }

        static Sprite MakeSprite(Color32[] px, int w, int h, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Px);
            s.name = name;
            return s;
        }

        static void FreeSprite(Sprite s)
        {
            if (s == null) return;
            Destroy(s.texture);
            Destroy(s);
        }

        void OnDestroy()
        {
            FreeSprite(_veinSprite);
            foreach (var s in _crackStages) FreeSprite(s);
            if (_fxRoot != null) Destroy(_fxRoot.gameObject);
        }
    }
}
