using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// Main 씬과 기본 에셋을 코드로 만든다. 씬 YAML을 손으로 고치지 않고 언제든 같은 결과로 다시 만들 수 있다.
    /// 이미 있는 에셋(밸런스, 도구, 폰트)은 덮어쓰지 않는다 - 인스펙터에서 조정한 값이 보존된다.
    /// 메뉴: DIGDIGDEEP > Main 씬 다시 만들기
    /// </summary>
    public static class SceneBuilder
    {
        const string Root = "Assets/_Project";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string ConfigPath = Root + "/ScriptableObjects/BalanceConfig.asset";
        const string ToolsFolder = Root + "/ScriptableObjects/Tools";
        const string SkinPath = Root + "/ScriptableObjects/BlockSkin.asset";
        const string BlockArt = Root + "/Art/Blocks/";
        const string FontSourcePath = Root + "/Fonts/NanumSquareB.otf";
        const string FontAssetPath = Root + "/Fonts/NanumSquareB SDF.asset";
        const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        // 기준 해상도 1080×1920. 프로토타입(너비 360)의 px 값 × 3
        static readonly Vector2 Reference = new Vector2(1080, 1920);
        const float HudHeight = 200f;
        const float PanelRatio = 0.42f;

        static readonly Color Ink = Hex(0x2B241C);
        static readonly Color Muted = Hex(0x857A68);
        static readonly Color PanelBg = Hex(0xFBF6EC);
        static readonly Color HudBg = Hex(0x2E2620);
        static readonly Color CardLine = Hex(0xE6DCC8);
        static readonly Color Green = Hex(0x3D8B5A);
        static readonly Color GreenDark = Hex(0x286640);
        static readonly Color Disabled = Hex(0xCDC3B0);
        static readonly Color Tunnel = Hex(0x3A2C22);
        static readonly Color Gem = Hex(0x2FB3D9);
        static readonly Color GemDark = Hex(0x1D82A1);
        static readonly Color Orb = Hex(0x9C5CF0);
        static readonly Color OrbDark = Hex(0x6C3CB4);

        /// 비어 있어도 되는 참조 (인벤토리 칸에는 "빈 칸" 글씨가 없다)
        static readonly HashSet<string> OptionalFields = new HashSet<string> { "emptyText" };

        static TMP_FontAsset _font;
        static Sprite _rounded, _knob;

        [MenuItem("DIGDIGDEEP/Main 씬 다시 만들기")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// CLI에서도 부른다: unity command eval --code "DigDeep.EditorTools.SceneBuilder.Build();"
        public static string Build()
        {
            // 새 씬을 먼저 연다. 에셋을 먼저 불러오면 씬을 바꿀 때 쓰이지 않는 에셋으로 내려가
            // 참조가 {fileID: 0}으로 저장된다.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureFolder(Root + "/ScriptableObjects/Tools");
            BalanceConfig config = LoadOrCreate<BalanceConfig>(ConfigPath);
            // 순서 = ToolSlot.typeIndex. 세이브가 이 순서에 묶이므로 바꾸지 않는다
            var tools = new Object[]
            {
                // 역할: 곡괭이 = 암반 전문, 삽 = 흙을 넓게, 드릴 = 빠른 하강, 다이너마이트 = 느리지만 넓게
                Tool("Tool_Pickaxe",  "곡괭이",       "한 칸을 세게 · 암반에 가장 강함", 2.4f, 1.0f, ToolPatternKind.Single, 1.5f),
                Tool("Tool_Shovel",   "삽",           "흙을 좌우 3칸씩 · 암반에 약함",   1.6f, 0.8f, ToolPatternKind.Wide,   1.0f),
                Tool("Tool_Drill",    "드릴",         "아래로 3칸 관통 · 빠른 하강",     2.0f, 0.7f, ToolPatternKind.Deep,   1.4f),
                Tool("Tool_Dynamite", "다이너마이트", "주변 3×2 폭발 · 느리지만 넓게",   0.7f, 1.1f, ToolPatternKind.Blast,  2.2f),
            };
            BlockSkin skin = Skin();
            _font = LoadOrCreateFont();
            _rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // ── 월드 ──
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Tunnel;   // 파낸 터널
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();

            var game = new GameObject("Game").AddComponent<GameController>();
            Set(game, "config", config);
            SetArray(game, "tools", tools);

            var strata = new GameObject("Strata").AddComponent<StrataView>();
            var miners = new GameObject("Miners").AddComponent<MinerView>();
            var hits = new GameObject("HitFeedback").AddComponent<HitFeedback>();
            Set(miners, "game", game); Set(miners, "font", _font);
            Set(miners, "minerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(MinerPrefabBuilder.PrefabPath)
                                       ?? MinerPrefabBuilder.Build());
            Set(hits, "game", game); Set(hits, "font", _font);
            var rings = new GameObject("BlastRings").AddComponent<BlastRingView>();
            Set(rings, "game", game);
            // 연출: 이벤트만 구독하므로 지워도 게임은 돈다
            var debris = new GameObject("Debris").AddComponent<DebrisFX>();
            Set(debris, "game", game);
            var shake = new GameObject("CameraShake").AddComponent<CameraShake>();
            Set(shake, "game", game);
            Set(shake, "worldCamera", cam);

            // 소리: Assets/_Project/Audio의 파일을 이름으로 SoundLibrary에 연결한다 (비어 있으면 무음)
            SoundLibraryTools.Link();
            var sound = new GameObject("Sound").AddComponent<SoundManager>();
            Set(sound, "game", game);
            Set(sound, "library", SoundLibraryTools.LoadOrCreateLibrary());

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            WireUiInput(es.AddComponent<InputSystemUIInputModule>());

            // ── UI ──
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0f;   // 너비 기준 - 긴 화면은 지층이 더 보인다
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = (RectTransform)canvasGo.transform;

            var topFill = Panel(canvasRt, "TopFill", HudBg);
            var bottomFill = Panel(canvasRt, "BottomFill", PanelBg);
            var safe = Rect(canvasRt, "SafeArea", Vector2.zero, Vector2.one);
            var safeArea = safe.gameObject.AddComponent<SafeArea>();
            Set(safeArea, "topFill", topFill);
            Set(safeArea, "bottomFill", bottomFill);

            var field = Rect(safe, "Field", new Vector2(0f, PanelRatio), Vector2.one, Vector2.zero, new Vector2(0f, -HudHeight));
            BannerView banner = BuildBanner(field);
            var relay = banner.gameObject.AddComponent<BannerRelay>();
            Set(relay, "game", game);
            Set(relay, "banner", banner);
            RectTransform goldIcon = BuildHud(safe, game, sound);
            BuildPanel(safe, game, banner);
            // 코인은 HUD·패널 위, 오프라인 팝업 아래로 날아간다
            var coinLayer = Rect(canvasRt, "Coins", Vector2.zero, Vector2.one);
            var coins = coinLayer.gameObject.AddComponent<CoinFX>();
            Set(coins, "game", game);
            Set(coins, "worldCamera", cam);
            Set(coins, "goldIcon", goldIcon);
            BuildOfflinePopup(canvasRt, game);

            Set(strata, "game", game);
            Set(strata, "worldCamera", cam);
            Set(strata, "field", field);
            Set(strata, "skin", skin);
            Set(strata, "font", _font);

            // 빠진 참조가 있으면 저장하지 않는다 - 플레이해서야 알게 되는 것을 막는다
            var missing = new List<string>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!(mb.GetType().Namespace ?? "").StartsWith("DigDeep")) continue;
                var it = new SerializedObject(mb).GetIterator();
                while (it.NextVisible(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue == null
                        && it.name != "m_Script" && !OptionalFields.Contains(it.name))
                        missing.Add($"{mb.name}.{mb.GetType().Name}.{it.propertyPath}");
            }
            if (missing.Count > 0) throw new System.InvalidOperationException("빈 참조: " + string.Join(", ", missing));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            return "built " + ScenePath;
        }

        // ─────────────────────────── HUD ───────────────────────────

        /// <returns>골드 칩 아이콘 (코인이 날아갈 곳)</returns>
        static RectTransform BuildHud(RectTransform safe, GameController game, SoundManager sound)
        {
            var hud = Panel(safe, "HUD", HudBg);
            Anchor(hud, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -HudHeight), Vector2.zero);
            var view = hud.gameObject.AddComponent<HudView>();
            Set(view, "game", game);

            // 1줄: 깊이 | 진행 바 | 지층 이름
            var depth = Text(hud, "Depth", "0m", 60, Color.white, TextAlignmentOptions.Left);
            Anchor(depth, new Vector2(0f, 0.5f), new Vector2(0f, 1f), new Vector2(30, 0), new Vector2(250, -12));
            var bar = Panel(hud, "Progress", new Color(0f, 0f, 0f, 0.4f), _rounded);
            Anchor(bar, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(260, 32), new Vector2(-280, -32));
            var fill = Panel(bar, "Fill", Hex(0xFFB43A), _rounded);
            Anchor(fill, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            var layer = Text(hud, "Layer", "흙층", 48, Color.white, TextAlignmentOptions.Right);
            Anchor(layer, new Vector2(1f, 0.5f), Vector2.one, new Vector2(-260, 0), new Vector2(-30, -12));

            // 2줄: 골드 / 보석 / 환생석 / 배속 버튼
            var cash = Chip(hud, "Gold", 0, Hex(0xD9A21A), "G", false);
            var gem = Chip(hud, "Gem", 1, Hex(0x2FB3D9), "", true);
            var stone = Chip(hud, "Stone", 2, Hex(0x9C5CF0), "R", false);
            var speed = Button(hud, "Speed", "속도 ×1", 42, new Color(1f, 1f, 1f, 0.14f), Color.white, out TMP_Text speedText);
            Anchor((RectTransform)speed.transform, new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(-250, 14), new Vector2(-30, -6));

            Set(view, "depthText", depth);
            Set(view, "progressFill", fill);
            Set(view, "layerText", layer);
            Set(view, "cashText", cash);
            Set(view, "gemText", gem);
            Set(view, "stoneText", stone);
            Set(view, "speedButton", speed);
            Set(view, "speedText", speedText);

            // 소리 버튼: 재화 칩과 배속 버튼 사이
            var mute = Button(hud, "Sound", "소리 켬", 34, new Color(1f, 1f, 1f, 0.14f), Color.white, out TMP_Text muteText);
            Anchor((RectTransform)mute.transform, new Vector2(1f, 0f), new Vector2(1f, 0.5f), new Vector2(-416, 14), new Vector2(-262, -6));
            var toggle = mute.gameObject.AddComponent<SoundToggleView>();
            Set(toggle, "sound", sound);
            Set(toggle, "button", mute);
            Set(toggle, "label", muteText);
            return (RectTransform)cash.transform.parent.Find("Icon");
        }

        static TMP_Text Chip(RectTransform hud, string name, int index, Color iconColor, string letter, bool diamond)
        {
            const float Width = 200, Gap = 14;   // 오른쪽에 소리·배속 버튼 자리
            var chip = Panel(hud, name, new Color(1f, 1f, 1f, 0.1f), _rounded);
            float x = 30 + index * (Width + Gap);
            Anchor(chip, new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(x, 14), new Vector2(x + Width, -6));

            var icon = Panel(chip, "Icon", iconColor, diamond ? null : _knob);
            Anchor(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14, -25), new Vector2(64, 25));
            if (diamond) { icon.localRotation = Quaternion.Euler(0, 0, 45); icon.localScale = Vector3.one * 0.78f; }
            if (letter.Length > 0)
            {
                var l = Text(icon, "Letter", letter, 32, Color.white, TextAlignmentOptions.Center);
                Stretch(l);
            }

            var value = Text(chip, "Value", "0", 45, Color.white, TextAlignmentOptions.Left);
            Anchor(value, Vector2.zero, Vector2.one, new Vector2(78, 0), new Vector2(-10, 0));
            return value;
        }

        // ─────────────────────────── 하단 패널 ───────────────────────────

        static void BuildPanel(RectTransform safe, GameController game, BannerView banner)
        {
            var panel = Panel(safe, "Panel", PanelBg);
            Anchor(panel, Vector2.zero, new Vector2(1f, PanelRatio), Vector2.zero, Vector2.zero);
            var border = Panel(panel, "TopBorder", HudBg);
            Anchor(border, new Vector2(0f, 1f), Vector2.one, new Vector2(0, -9), Vector2.zero);

            const float TabHeight = 126;
            string[] tabNames = { "강화", "도구", "환생" };
            var tabButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                tabButtons[i] = Button(panel, "Tab_" + tabNames[i], tabNames[i], 48, Hex(0xEBE2D0), Ink, out _);
                Anchor((RectTransform)tabButtons[i].transform, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f),
                       new Vector2(0, -9 - TabHeight), new Vector2(0, -9));
                tabButtons[i].transition = Selectable.Transition.None;
            }

            var pages = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var page = Rect(panel, "Page_" + tabNames[i], Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -9 - TabHeight - 24));
                pages[i] = page.gameObject;
            }

            BuildUpgradePage((RectTransform)pages[0].transform, game);
            BuildToolPage((RectTransform)pages[1].transform, game, banner);
            BuildRebirthPage((RectTransform)pages[2].transform, game);

            var tabs = panel.gameObject.AddComponent<TabBar>();
            SetArray(tabs, "buttons", tabButtons);
            SetArray(tabs, "pages", pages);
        }

        static void BuildUpgradePage(RectTransform page, GameController game)
        {
            var view = page.gameObject.AddComponent<UpgradeTabView>();
            Set(view, "game", game);

            string[] names = { "파워", "속도", "수익" };
            const float CardHeight = 360, Gap = 24;
            var so = new SerializedObject(view);
            var cards = so.FindProperty("cards");
            cards.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                var card = Panel(page, "Card_" + names[i], Color.white, _rounded);
                Anchor(card, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f),
                       new Vector2(i == 0 ? 0 : Gap / 2, -CardHeight), new Vector2(i == 2 ? 0 : -Gap / 2, 0));
                card.gameObject.AddComponent<Outline>().effectColor = CardLine;

                var title = Text(card, "Title", names[i], 48, Ink, TextAlignmentOptions.Center);
                Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -76), new Vector2(-8, -16));
                var level = Text(card, "Level", "", 34, Muted, TextAlignmentOptions.Center);
                Anchor(level, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -126), new Vector2(-8, -78));
                var value = Text(card, "Value", "", 38, Muted, TextAlignmentOptions.Center);
                Anchor(value, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -176), new Vector2(-8, -128));
                var button = Button(card, "Buy", "", 44, Green, Color.white, out TMP_Text buttonText);
                Anchor((RectTransform)button.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(18, 20), new Vector2(-18, 152));
                StyleButton(button, Green, GreenDark);

                var e = cards.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("kind").enumValueIndex = i;
                e.FindPropertyRelative("levelText").objectReferenceValue = level;
                e.FindPropertyRelative("valueText").objectReferenceValue = value;
                e.FindPropertyRelative("button").objectReferenceValue = button;
                e.FindPropertyRelative("buttonText").objectReferenceValue = buttonText;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var toggle = Toggle(page, "AutoUpgrade", "자동 강화 (테스트용)");
            Anchor((RectTransform)toggle.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(0, -CardHeight - 110), new Vector2(0, -CardHeight - 30));
            Set(view, "autoToggle", toggle);

            var note = Text(page, "Note", "광석을 판 골드로 기본 능력을 올려요. 속도에는 상한이 있어서, 그 뒤로는 파워와 도구 등급으로 성장해야 해요.",
                            34, Muted, TextAlignmentOptions.TopLeft);
            note.textWrappingMode = TextWrappingModes.Normal;
            Anchor(note, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -CardHeight - 120));
        }

        static void BuildToolPage(RectTransform page, GameController game, BannerView banner)
        {
            const float EquipH = 120, Gap = 14, CellH = 88, CellGap = 12, PullH = 92;
            var view = page.gameObject.AddComponent<ToolTabView>();
            Set(view, "game", game);
            Set(view, "banner", banner);

            // 장착 칸 3개 = 광부 1~3
            var equip = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var cell = Slot(page, "Equip_" + (i + 1), 46, true, "광부 " + (i + 1));
                Anchor((RectTransform)cell.transform, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f),
                       new Vector2(i == 0 ? 0 : 9, -EquipH), new Vector2(i == 2 ? 0 : -9, 0));
                equip[i] = cell;
            }

            // 인벤토리 5×3
            var inv = new Object[PlayerState.InventorySlots];
            float top = -EquipH - Gap;
            for (int i = 0; i < inv.Length; i++)
            {
                int row = i / 5, col = i % 5;
                var cell = Slot(page, "Inv_" + i, 38, false, null);
                float y = top - row * (CellH + CellGap);
                Anchor((RectTransform)cell.transform, new Vector2(col / 5f, 1f), new Vector2((col + 1) / 5f, 1f),
                       new Vector2(col == 0 ? 0 : CellGap / 2, y - CellH), new Vector2(col == 4 ? 0 : -CellGap / 2, y));
                inv[i] = cell;
            }

            // 뽑기 버튼
            float pullTop = top - 3 * CellH - 2 * CellGap - Gap;
            var one = Button(page, "PullOne", "", 40, Gem, Color.white, out TMP_Text oneText);
            Anchor((RectTransform)one.transform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0, pullTop - PullH), new Vector2(-9, pullTop));
            StyleButton(one, Gem, GemDark);
            var five = Button(page, "PullFive", "", 40, Gem, Color.white, out TMP_Text fiveText);
            Anchor((RectTransform)five.transform, new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(9, pullTop - PullH), new Vector2(0, pullTop));
            StyleButton(five, Gem, GemDark);

            var hint = Text(page, "Hint", "", 30, Muted, TextAlignmentOptions.TopLeft);
            hint.textWrappingMode = TextWrappingModes.Normal;
            Anchor(hint, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, pullTop - PullH - 10));

            SetArray(view, "equipSlots", equip);
            SetArray(view, "inventorySlots", inv);
            Set(view, "pullOneButton", one);
            Set(view, "pullFiveButton", five);
            Set(view, "pullOneText", oneText);
            Set(view, "pullFiveText", fiveText);
            Set(view, "hintText", hint);
        }

        /// 도구 칸 하나: 등급(크게) + 이름. 장착 칸은 "광부 n" 꼬리표와 "빈 칸" 글씨가 붙는다.
        static ToolSlotView Slot(RectTransform parent, string name, float gradeSize, bool equip, string tag)
        {
            var rt = Panel(parent, name, Hex(0xEFE6D3), _rounded);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;
            var frame = rt.gameObject.AddComponent<Outline>();
            frame.effectDistance = new Vector2(6, -6);
            frame.enabled = false;

            var grade = Text(rt, "Grade", "", gradeSize, Color.white, TextAlignmentOptions.Center);
            Anchor(grade, new Vector2(0f, 0.42f), Vector2.one, new Vector2(4, 0), new Vector2(-4, equip ? -18 : 0));
            var toolName = Text(rt, "Name", "", equip ? 28 : 22, Color.white, TextAlignmentOptions.Center);
            Anchor(toolName, Vector2.zero, new Vector2(1f, 0.45f), new Vector2(4, 4), new Vector2(-4, 0));

            TMP_Text empty = null;
            if (equip)
            {
                var label = Text(rt, "Tag", tag, 22, new Color(0f, 0f, 0f, 0.5f), TextAlignmentOptions.TopLeft);
                Anchor(label, Vector2.zero, Vector2.one, new Vector2(14, 0), new Vector2(0, -8));
                empty = Text(rt, "Empty", "빈 칸", 30, Hex(0xB9AD96), TextAlignmentOptions.Center);
                Stretch(empty);
            }

            var view = rt.gameObject.AddComponent<ToolSlotView>();
            Set(view, "button", button);
            Set(view, "background", img);
            Set(view, "frame", frame);
            Set(view, "gradeText", grade);
            Set(view, "nameText", toolName);
            if (empty != null) Set(view, "emptyText", empty);
            return view;
        }

        static BannerView BuildBanner(RectTransform field)
        {
            var root = Rect(field, "Banner", new Vector2(0.06f, 0.80f), new Vector2(0.94f, 0.95f));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var bg = Panel(root, "Back", new Color(0f, 0f, 0f, 0.45f), _rounded);
            Stretch(bg);
            var text = Text(root, "Text", "", 64, Color.white, TextAlignmentOptions.Center);
            Stretch(text);
            var view = root.gameObject.AddComponent<BannerView>();
            Set(view, "text", text);
            Set(view, "group", group);
            return view;
        }

        static void StyleButton(Button b, Color normal, Color pressed)
        {
            var colors = b.colors;
            colors.normalColor = normal;
            colors.highlightedColor = normal;
            colors.selectedColor = normal;
            colors.pressedColor = pressed;
            colors.disabledColor = Disabled;
            colors.colorMultiplier = 1f;
            b.colors = colors;
            b.image.color = Color.white;
        }

        static void BuildRebirthPage(RectTransform page, GameController game)
        {
            const float CardH = 250, PermTop = CardH + 16, PermH = 250;
            var view = page.gameObject.AddComponent<RebirthTabView>();
            Set(view, "game", game);

            var card = Panel(page, "RebirthCard", Color.white, _rounded);
            Anchor(card, new Vector2(0f, 1f), Vector2.one, new Vector2(0, -CardH), Vector2.zero);
            card.gameObject.AddComponent<Outline>().effectColor = CardLine;

            var max = Text(card, "MaxDepth", "", 36, Ink, TextAlignmentOptions.Left);
            Anchor(max, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(26, -68), new Vector2(0, -14));
            var gain = Text(card, "Gain", "", 36, Ink, TextAlignmentOptions.Right);
            Anchor(gain, new Vector2(0.5f, 1f), Vector2.one, new Vector2(0, -68), new Vector2(-26, -14));
            var rebirth = Button(card, "Rebirth", "", 42, Orb, Color.white, out TMP_Text rebirthText);
            Anchor((RectTransform)rebirth.transform, new Vector2(0f, 1f), Vector2.one, new Vector2(24, -178), new Vector2(-24, -76));
            StyleButton(rebirth, Orb, OrbDark);
            var note = Text(card, "Note", "깊이·골드·기본 강화는 초기화, 도구·보석·환생석·영구 강화는 유지돼요.", 26, Muted, TextAlignmentOptions.Center);
            Anchor(note, Vector2.zero, new Vector2(1f, 0f), new Vector2(16, 14), new Vector2(-16, 62));

            BuildPermanentCards(page, game, PermTop, PermH);

            Set(view, "maxDepthText", max);
            Set(view, "gainText", gain);
            Set(view, "rebirthButton", rebirth);
            Set(view, "buttonText", rebirthText);

            var button = Button(page, "Reset", "처음부터 다시 하기", 34, Hex(0xB9AD96), Color.white, out TMP_Text label);
            Anchor((RectTransform)button.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0, 0), new Vector2(0, 84));
            var reset = button.gameObject.AddComponent<ResetButton>();
            Set(reset, "game", game);
            Set(reset, "button", button);
            Set(reset, "label", label);
        }

        /// 영구 강화 카드 3장: 이름, 설명, "Lv n · +x%", 환생석 비용 버튼
        static void BuildPermanentCards(RectTransform page, GameController game, float top, float height)
        {
            const float Gap = 24;
            string[] names = { "파워+", "속도+", "수익+" };
            string[] descs = { "영구 채굴력", "영구 속도", "영구 골드" };
            var view = page.gameObject.AddComponent<PermanentUpgradeView>();
            Set(view, "game", game);
            var so = new SerializedObject(view);
            var cards = so.FindProperty("cards");
            cards.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                var card = Panel(page, "Perm_" + names[i], Color.white, _rounded);
                Anchor(card, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f),
                       new Vector2(i == 0 ? 0 : Gap / 2, -top - height), new Vector2(i == 2 ? 0 : -Gap / 2, -top));
                card.gameObject.AddComponent<Outline>().effectColor = CardLine;

                var title = Text(card, "Title", names[i], 42, Ink, TextAlignmentOptions.Center);
                Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -60), new Vector2(-8, -10));
                var desc = Text(card, "Desc", descs[i], 30, Muted, TextAlignmentOptions.Center);
                Anchor(desc, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -98), new Vector2(-8, -60));
                var value = Text(card, "Value", "", 32, Muted, TextAlignmentOptions.Center);
                Anchor(value, new Vector2(0f, 1f), Vector2.one, new Vector2(8, -136), new Vector2(-8, -98));
                var button = Button(card, "Buy", "", 36, Orb, Color.white, out TMP_Text buttonText);
                Anchor((RectTransform)button.transform, Vector2.zero, new Vector2(1f, 0f), new Vector2(16, 14), new Vector2(-16, 104));
                StyleButton(button, Orb, OrbDark);

                var e = cards.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("kind").enumValueIndex = i;
                e.FindPropertyRelative("levelText").objectReferenceValue = desc;
                e.FindPropertyRelative("valueText").objectReferenceValue = value;
                e.FindPropertyRelative("button").objectReferenceValue = button;
                e.FindPropertyRelative("buttonText").objectReferenceValue = buttonText;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Placeholder(RectTransform page, string message)
        {
            var t = Text(page, "Placeholder", message, 40, Muted, TextAlignmentOptions.Center);
            t.textWrappingMode = TextWrappingModes.Normal;
            Anchor(t, new Vector2(0f, 0.4f), Vector2.one, Vector2.zero, Vector2.zero);
        }

        static void BuildOfflinePopup(RectTransform canvas, GameController game)
        {
            var holder = Rect(canvas, "OfflinePopup", Vector2.zero, Vector2.one);
            var view = holder.gameObject.AddComponent<OfflinePopupView>();

            var dim = Panel(holder, "Modal", new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim);
            dim.GetComponent<Image>().raycastTarget = true;   // 뒤의 버튼이 눌리지 않게 막는다
            var box = Panel(dim, "Box", PanelBg, _rounded);
            Anchor(box, new Vector2(0.1f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0, -260), new Vector2(0, 260));
            var title = Text(box, "Title", "자리 비운 동안", 60, Ink, TextAlignmentOptions.Center);
            Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(30, -130), new Vector2(-30, -40));
            var body = Text(box, "Body", "", 42, Ink, TextAlignmentOptions.Center);
            body.textWrappingMode = TextWrappingModes.Normal;
            Anchor(body, new Vector2(0f, 0f), Vector2.one, new Vector2(40, 190), new Vector2(-40, -140));
            var ok = Button(box, "Ok", "받기", 48, Green, Color.white, out _);
            Anchor((RectTransform)ok.transform, new Vector2(0.2f, 0f), new Vector2(0.8f, 0f), new Vector2(0, 40), new Vector2(0, 172));

            Set(view, "game", game);
            Set(view, "root", dim.gameObject);
            Set(view, "bodyText", body);
            Set(view, "okButton", ok);
        }

        /// <summary>
        /// 프로젝트의 입력 액션 에셋(UI 맵)을 UI 입력 모듈에 연결한다.
        /// AssignDefaultActions()는 에셋에 속하지 않은 임시 액션을 만들어, 씬에 저장되지 않거나 두 번째 실행에서 실패한다.
        /// 그래서 .inputactions가 미리 만들어 둔 InputActionReference 하위 에셋을 이름으로 찾아 쓴다.
        /// </summary>
        static void WireUiInput(InputSystemUIInputModule module)
        {
            const string ActionsPath = "Assets/InputSystem_Actions.inputactions";
            var refs = new Dictionary<string, UnityEngine.InputSystem.InputActionReference>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(ActionsPath))
                if (o is UnityEngine.InputSystem.InputActionReference r && r.action != null)
                    refs[r.action.actionMap.name + "/" + r.action.name] = r;

            UnityEngine.InputSystem.InputActionReference Get(string name)
                => refs.TryGetValue("UI/" + name, out var r) ? r : throw new System.InvalidOperationException($"{ActionsPath}에 UI/{name} 액션이 없습니다");

            module.actionsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(ActionsPath);
            module.point = Get("Point");
            module.leftClick = Get("Click");
            module.rightClick = Get("RightClick");
            module.middleClick = Get("MiddleClick");
            module.scrollWheel = Get("ScrollWheel");
            module.move = Get("Navigate");
            module.submit = Get("Submit");
            module.cancel = Get("Cancel");
            module.trackedDevicePosition = Get("TrackedDevicePosition");
            module.trackedDeviceOrientation = Get("TrackedDeviceOrientation");
        }

        // ─────────────────────────── 에셋 ───────────────────────────

        /// 도구 에셋. 처음 만들 때만 값을 넣는다 - 인스펙터에서 조정한 값은 덮어쓰지 않는다.
        /// 곡괭이는 1단계에서 이미 만들어졌으므로 2단계에서 추가된 암반 배율만 비어 있으면 채운다.
        static ToolData Tool(string file, string displayName, string desc, float rate, float mult, ToolPatternKind pattern, float boss)
        {
            string path = ToolsFolder + "/" + file + ".asset";
            bool isNew = AssetDatabase.LoadAssetAtPath<ToolData>(path) == null;
            ToolData t = LoadOrCreate<ToolData>(path);
            if (isNew)
            {
                t.displayName = displayName;
                t.description = desc;
                t.rate = rate;
                t.damageMultiplier = mult;
                t.pattern = pattern;
            }
            if (isNew || t.bossMultiplier <= 0f) t.bossMultiplier = boss;
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            return t;
        }

        /// 블록 그림. 비어 있을 때만 채운다 - 인스펙터에서 바꾼 그림·색은 덮어쓰지 않는다.
        /// 지층 6개를 흙·돌·모래 그림 세 장으로 돌려 쓰고, 깊은 지층은 돌을 물들여 구분한다.
        static BlockSkin Skin()
        {
            BlockSkin skin = LoadOrCreate<BlockSkin>(SkinPath);
            if (skin.layers == null || skin.layers.Length == 0)
            {
                skin.layers = new[]
                {
                    LayerSkin("Dirt", Color.white),                     // 흙층
                    LayerSkin("Stone", Color.white),                    // 자갈층
                    LayerSkin("Sand", new Color(0.88f, 0.84f, 0.76f)),  // 석회암층 (그림이 밝아 눈부시지 않게)
                    LayerSkin("Stone", new Color(0.62f, 0.58f, 0.68f)), // 현무암층
                    LayerSkin("Stone", new Color(0.95f, 0.55f, 0.45f)), // 화산층
                    LayerSkin("Stone", new Color(0.70f, 0.80f, 1.00f)), // 수정층
                };
            }
            if (skin.ores == null || skin.ores.Length == 0)
                skin.ores = new[] { null, Art("Coal"), Art("Iron"), Art("Gold"), Art("Diamond") };
            if (skin.surface == null) skin.surface = Art("Grass");
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            return skin;
        }

        static BlockSkin.LayerSkin LayerSkin(string art, Color tint) => new BlockSkin.LayerSkin { sprite = Art(art), tint = tint };

        static Sprite Art(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BlockArt + name + ".png");
            if (sprite == null) throw new System.InvalidOperationException("블록 그림이 없습니다: " + BlockArt + name + ".png");
            return sprite;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// 한글이 나오는 동적 SDF 폰트. 쓰는 글자가 생길 때 아틀라스에 자동으로 추가된다.
        static TMP_FontAsset LoadOrCreateFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null) return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            var font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                     AtlasPopulationMode.Dynamic, true);
            font.name = "NanumSquareB SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);
            font.atlasTextures[0].name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);

            // 새로 만드는 TMP 텍스트의 기본 폰트로도 지정
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                so.FindProperty("m_defaultFontAsset").objectReferenceValue = font;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            return font;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        // ─────────────────────────── UI 조립 도우미 ───────────────────────────

        static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max,
                                  Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Anchor(rt, min, max, offsetMin, offsetMax);
            return rt;
        }

        static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static void Anchor(TMP_Text t, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
            => Anchor(t.rectTransform, min, max, offsetMin, offsetMax);

        static void Stretch(RectTransform rt) => Anchor(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        static void Stretch(TMP_Text t) => Stretch(t.rectTransform);

        static RectTransform Panel(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite == _rounded ? Image.Type.Sliced : Image.Type.Simple;
                img.pixelsPerUnitMultiplier = 0.35f;   // 1080 기준에서도 모서리가 둥글게 보이게
            }
            img.raycastTarget = false;
            return rt;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            return t;
        }

        static Button Button(Transform parent, string name, string label, float size, Color bg, Color fg, out TMP_Text text)
        {
            var rt = Panel(parent, name, bg, _rounded);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            text = Text(rt, "Label", label, size, fg, TextAlignmentOptions.Center);
            Anchor(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(6, 0), new Vector2(-6, 0));
            return b;
        }

        static Toggle Toggle(Transform parent, string name, string label)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var box = Panel(rt, "Box", Color.white, _rounded);
            Anchor(box, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0, -30), new Vector2(60, 30));
            box.GetComponent<Image>().raycastTarget = true;
            box.gameObject.AddComponent<Outline>().effectColor = Muted;
            var check = Panel(box, "Check", Green, _rounded);
            Anchor(check, Vector2.zero, Vector2.one, new Vector2(10, 10), new Vector2(-10, -10));
            var t = Text(rt, "Label", label, 38, Ink, TextAlignmentOptions.Left);
            Anchor(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(80, 0), Vector2.zero);
            t.raycastTarget = true;   // 글자를 눌러도 켜지게

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = false;
            return toggle;
        }

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"{target.GetType().Name}.{field} 필드가 없습니다");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, IList<Object> values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"{target.GetType().Name}.{field} 필드가 없습니다");
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
