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
    public static partial class SceneBuilder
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

        // 기준 해상도 1080×1920
        static readonly Vector2 Reference = new Vector2(1080, 1920);
        static readonly Color Tunnel = Hex(0x3A2C22);

        /// 비어 있어도 되는 참조 (인벤토리 칸에는 "빈 칸" 글씨가 없다)
        static readonly HashSet<string> OptionalFields = new HashSet<string> { "emptyText" };

        static TMP_FontAsset _font;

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
            _outlineFont = LoadOrCreateOutlineFont();
            _outline = LoadOrCreateOutlineMaterial(_outlineFont, OutlineMatPath, 0.2f, 0.2f, -0.45f, 0.3f);
            _outlineSmall = LoadOrCreateOutlineMaterial(_outlineFont, OutlineSmallMatPath, 0.2f, 0.22f, -0.35f, 0.15f);
            UiArtBuilder.Ensure();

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
            // 파낸 갱도 뒤 배경: 그림 두 장을 번갈아 이어 깔고 블록보다 느리게 움직인다
            var backdrop = new GameObject("MineBackdrop").AddComponent<MineBackdropView>();
            Set(backdrop, "worldCamera", cam);
            SetArray(backdrop, "tiles", new Object[] { BackgroundArt("mine_a"), BackgroundArt("mine_b") });
            var miners = new GameObject("Miners").AddComponent<MinerView>();
            var hits = new GameObject("HitFeedback").AddComponent<HitFeedback>();
            Set(miners, "game", game); Set(miners, "font", _font);
            SetArray(miners, "minerPrefabs", MinerPrefabBuilder.LoadOrBuildAll());
            Set(hits, "game", game); Set(hits, "font", _outlineFont); Set(hits, "fontMaterial", _outline);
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
            var markers = new GameObject("DepthMarkers").AddComponent<DepthMarkerView>();
            Set(markers, "game", game);
            Set(markers, "font", _font);
            RectTransform field = BuildUi(game, sound, cam);
            // 탭 가속: 지층을 두드리면 잠깐 빨라진다 (게이지는 지층 아래쪽에 스스로 만든다)
            var tap = field.gameObject.AddComponent<TapBoostView>();
            Set(tap, "game", game);
            Set(tap, "worldCamera", cam);
            Set(tap, "field", field);
            Set(tap, "font", _outlineFont);
            Set(tap, "fontMaterial", _outline);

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
            // 아이콘: 광부가 드는 그림 (Art/Miner/{이름}_handle·_head). 비어 있을 때만 채운다
            string art = "Assets/_Project/Art/Miner/" + file.Substring("Tool_".Length).ToLowerInvariant();
            if (t.iconHandle == null) t.iconHandle = AssetDatabase.LoadAssetAtPath<Sprite>(art + "_handle.png");
            if (t.iconHead == null) t.iconHead = AssetDatabase.LoadAssetAtPath<Sprite>(art + "_head.png");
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
                    LayerSkin("PackedMud16", Color.white),  // 흙층
                    LayerSkin("Gravel16", Color.white),     // 자갈층
                    LayerSkin("Stone", Color.white),        // 화강암층
                    LayerSkin("Tuff16", Color.white),       // 응회암층
                    LayerSkin("Deepslate16", Color.white),  // 심층암층
                    LayerSkin("Bedrock16", Color.white),    // 기반암층
                };
            }
            if (skin.ores == null || skin.ores.Length == 0)
                skin.ores = new[] { null, Art("Coal"), Art("Iron"), Art("Gold"), Art("Diamond") };
            if (skin.surface == null) skin.surface = Art("Grass");
            if (skin.bedrock == null) skin.bedrock = Art("Bedrock16");
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            return skin;
        }

        static BlockSkin.LayerSkin LayerSkin(string art, Color tint) => new BlockSkin.LayerSkin { sprite = Art(art), tint = tint };

        static Sprite BackgroundArt(string name)
        {
            string path = Root + "/Art/Background/" + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new System.InvalidOperationException("배경 그림이 없습니다: " + path);
            return sprite;
        }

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
