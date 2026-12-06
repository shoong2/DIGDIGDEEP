using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// 화면 UI. 게임 화면(지층)이 화면 전체를 쓰고, 그 위에 떠 있는 것만 만든다:
    ///   위 - 다음 암반까지 바, 미터 눈금 5칸, 깊이·지층, 재화, 소리·배속
    ///   옆 - 도구·환생 버튼(왼쪽), 자동 강화(오른쪽)
    ///   아래 - 강화 카드 3장
    ///   시트 - 도구·환생 (아래에서 올라온다)
    /// 그림은 Art/UI의 임시 PNG (<see cref="UiArtBuilder"/>). 같은 이름으로 덮어쓰면 바뀐다.
    /// </summary>
    public static partial class SceneBuilder
    {
        const string OutlineFontPath = Root + "/Fonts/NanumSquareB SDF Outline.asset";
        const string OutlineMatPath = Root + "/Fonts/NanumSquareB SDF Outline.mat";
        const string OutlineSmallMatPath = Root + "/Fonts/NanumSquareB SDF Outline Small.mat";
        /// 이 크기보다 작은 외곽선 글자는 얇은 머티리얼을 쓴다 (작은 한글은 획 사이가 메워진다)
        const float SmallText = 40f;

        const float HudH = 330f;        // 안전 영역 위에서부터
        const float CardsH = 300f;      // 강화 카드 줄 (제목 포함)
        const float SheetBelow = 300f;  // 시트 배경을 안전 영역 아래(홈 바)까지 늘이는 길이

        static readonly Color Line = Hex(0x3A2A1E);
        static readonly Color Ink = Hex(0x4A3426);
        static readonly Color Cream = Hex(0xFFF1D6);
        static readonly Color CreamDark = Hex(0xE9D5AC);
        static readonly Color RowBg = Hex(0xFFF8EA);
        static readonly Color Green = Hex(0x8DDB5B);
        static readonly Color GreenDark = Hex(0x6DBA3F);
        static readonly Color Sky = Hex(0x76C8FF);
        static readonly Color Lilac = Hex(0xCF96F2);
        static readonly Color LilacLight = Hex(0xE2B9F7);
        static readonly Color Pink = Hex(0xFF8FC8);
        static readonly Color PinkDark = Hex(0xE86AAE);
        static readonly Color Yellow = Hex(0xFFD447);
        static readonly Color YellowDark = Hex(0xE8B92A);
        static readonly Color Red = Hex(0xF0605A);
        static readonly Color Disabled = Hex(0xC8BCA6);

        static TMP_FontAsset _outlineFont;
        static Material _outline, _outlineSmall;

        /// <returns>지층이 보이는 영역 (StrataView가 카메라를 맞춘다)</returns>
        static RectTransform BuildUi(GameController game, SoundManager sound, Camera cam)
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 0f;   // 너비 기준 - 긴 화면은 지층이 더 보인다
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = (RectTransform)canvasGo.transform;

            // 노치·펀치홀 쪽도 게임 화면(갱도 배경)이 그대로 보이게 투명하게 둔다
            var topFill = Plain(canvasRt, "TopFill", Color.clear);
            var bottomFill = Plain(canvasRt, "BottomFill", Color.clear);
            var safe = Rect(canvasRt, "SafeArea", Vector2.zero, Vector2.one);
            var safeArea = safe.gameObject.AddComponent<SafeArea>();
            Set(safeArea, "topFill", topFill);
            Set(safeArea, "bottomFill", bottomFill);

            // 지층 자리: HUD 아래 ~ 강화 카드 위. 현재 줄이 이 영역 위 34% 지점에 온다
            var field = Rect(safe, "Field", Vector2.zero, Vector2.one, new Vector2(0, CardsH), new Vector2(0, -HudH));
            BannerView banner = BuildBanner(field);
            var relay = banner.gameObject.AddComponent<BannerRelay>();
            Set(relay, "game", game);
            Set(relay, "banner", banner);

            RectTransform goldIcon = BuildHud(safe, game, sound);
            var (toolTab, rebirthTab) = BuildSideButtons(safe, out Toggle autoToggle);
            BuildUpgradeCards(safe, game, autoToggle);
            BuildSheets(safe, game, banner, toolTab, rebirthTab);

            // 코인은 HUD·시트 위, 오프라인 팝업 아래로 날아간다
            var coinLayer = Rect(canvasRt, "Coins", Vector2.zero, Vector2.one);
            var coins = coinLayer.gameObject.AddComponent<CoinFX>();
            Set(coins, "game", game);
            Set(coins, "worldCamera", cam);
            Set(coins, "goldIcon", goldIcon);
            Set(coins, "coinSprite", UiArtBuilder.Load("icon_gold"));
            BuildOfflinePopup(canvasRt, game);
            BuildQuitPopup(canvasRt, game);
            return field;
        }

        // ─────────────────────────── HUD ───────────────────────────

        /// <returns>골드 아이콘 (코인이 날아갈 곳)</returns>
        static RectTransform BuildHud(RectTransform safe, GameController game, SoundManager sound)
        {
            var hud = Rect(safe, "HUD", new Vector2(0f, 1f), Vector2.one, new Vector2(0, -HudH), Vector2.zero);
            var view = hud.gameObject.AddComponent<HudView>();
            Set(view, "game", game);

            // 왼쪽: 소리, 배속 (동그란 버튼 + 아래 이름)
            var soundBtn = RoundButton(hud, "Sound", 24, out _, out TMP_Text soundLabel);
            Icon(soundBtn.transform, "Icon", "icon_sound", 56);
            var toggle = soundBtn.gameObject.AddComponent<SoundToggleView>();
            Set(toggle, "sound", sound);
            Set(toggle, "button", soundBtn);
            Set(toggle, "label", soundLabel);

            var speedBtn = RoundButton(hud, "Speed", 148, out TMP_Text speedText, out TMP_Text speedLabel);
            speedLabel.text = "배속";

            // 맨 위: 미터 눈금 바 (화면 폭 가득, 5칸, 마지막은 암반) + 광부 표시
            const float TrackX = 70, TrackY = -48;
            var track = Img(hud, "Track", UiArtBuilder.Flat, Hex(0x2A1F17), 2.4f);
            Anchor(track, new Vector2(0f, 1f), Vector2.one, new Vector2(TrackX, TrackY - 15), new Vector2(-TrackX, TrackY + 15));
            var trackFill = Img(track, "Fill", UiArtBuilder.Flat, Yellow, 2.4f);
            Anchor(trackFill, Vector2.zero, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);

            var nodes = new Object[DepthMarks.PerSegment];
            var nodeLabels = new Object[DepthMarks.PerSegment];
            for (int i = 0; i < nodes.Length; i++)
            {
                float r = (i + 1f) / nodes.Length;
                bool last = i == nodes.Length - 1;
                float size = last ? 80 : 50;
                var node = last ? Icon(track, "Node_" + i, "icon_bedrock", size)
                                : Img(track, "Node_" + i, UiArtBuilder.Circle, Color.white, 1f);
                Anchor(node, new Vector2(r, 0.5f), new Vector2(r, 0.5f), new Vector2(-size / 2, -size / 2), new Vector2(size / 2, size / 2));
                if (!last) node.GetComponent<Image>().preserveAspect = true;
                nodes[i] = node.GetComponent<Image>();

                var label = Text(track, "Label_" + i, "", 28, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(label, new Vector2(r, 0f), new Vector2(r, 0f), new Vector2(-70, -58), new Vector2(70, -18));
                nodeLabels[i] = label;
            }
            var marker = Rect(track, "Marker", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            Anchor(marker, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-42, -42), new Vector2(42, 42));
            PickaxeIcon(marker);

            // 가운데: 깊이, 지층, 남은 거리
            var depth = Text(hud, "Depth", "0m", 84, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(depth, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-220, -218), new Vector2(220, -126));
            var layerPill = Img(hud, "LayerPill", UiArtBuilder.Flat, new Color(0.16f, 0.12f, 0.09f, 0.75f), 2f);
            Anchor(layerPill, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-120, -266), new Vector2(120, -222));
            var layer = Text(layerPill, "Text", "흙층", 30, Cream, TextAlignmentOptions.Center);
            Stretch(layer);
            var remain = Text(hud, "Remain", "", 28, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(remain, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-220, -310), new Vector2(220, -270));

            // 오른쪽: 재화 알약 2개 (환생석은 환생 시트 안에서만 보인다)
            var cash = CurrencyPill(hud, "Gold", "icon_gold", 0, out RectTransform goldIcon);
            var gem = CurrencyPill(hud, "Gem", "icon_gem", 1, out _);

            Set(view, "depthText", depth);
            Set(view, "layerText", layer);
            Set(view, "progressText", remain);
            Set(view, "trackFill", trackFill);
            SetArray(view, "nodes", nodes);
            SetArray(view, "nodeLabels", nodeLabels);
            Set(view, "marker", marker);
            Set(view, "cashText", cash);
            Set(view, "gemText", gem);
            Set(view, "speedButton", speedBtn);
            Set(view, "speedText", speedText);
            return goldIcon;
        }

        /// 왼쪽 위 동그란 버튼. center = 안의 글자, label = 아래 이름
        static Button RoundButton(RectTransform hud, string name, float x, out TMP_Text center, out TMP_Text label)
        {
            const float Size = 104, Top = -132;
            var rt = Img(hud, name, UiArtBuilder.Circle, Cream, 1f);
            Anchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, Top - Size), new Vector2(x + Size, Top));
            var b = MakeButton(rt, Cream, Hex(0xE0CFA8));
            center = Text(rt, "Text", "", 40, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(center, Vector2.zero, Vector2.one, new Vector2(0, 8), Vector2.zero);
            label = Text(rt, "Label", "", 24, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(label, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-30, -36), new Vector2(30, 0));
            return b;
        }

        static TMP_Text CurrencyPill(RectTransform hud, string name, string icon, int index, out RectTransform iconRt)
        {
            const float W = 236, H = 60, Gap = 8, Top = -128, Right = -20;
            float top = Top - index * (H + Gap);
            var pill = Img(hud, name, UiArtBuilder.Flat, Cream, 1.6f);
            Anchor(pill, Vector2.one, Vector2.one, new Vector2(Right - W, top - H), new Vector2(Right, top));
            iconRt = Icon(pill, "Icon", icon, 76);
            Anchor(iconRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-34, -38), new Vector2(42, 38));
            var value = Text(pill, "Value", "0", 38, Color.white, TextAlignmentOptions.Right, outlined: true);
            Anchor(value, Vector2.zero, Vector2.one, new Vector2(50, 2), new Vector2(-20, 0));
            return value;
        }

        // ─────────────────────────── 옆 버튼 ───────────────────────────

        static (Button tool, Button rebirth) BuildSideButtons(RectTransform safe, out Toggle auto)
        {
            var tool = SideTab(safe, "ToolButton", "도구", PickaxeIconName, Sky, 0, left: true);
            var rebirth = SideTab(safe, "RebirthButton", "환생", "icon_rebirth", Lilac, 1, left: true);

            // 자동 강화(테스트용): 오른쪽 탭. 켜지면 초록 덮개가 보인다
            var rt = SideTabRect(safe, "AutoUpgrade", 0, left: false);
            var back = Img(rt, "Back", UiArtBuilder.Box, Hex(0xBFAF92), 1.2f);
            Stretch(back);
            back.GetComponent<Image>().raycastTarget = true;
            var on = Img(rt, "On", UiArtBuilder.Box, Green, 1.2f);
            Stretch(on);
            SideTabContent(rt, "자동", "icon_auto", left: false);
            auto = rt.gameObject.AddComponent<Toggle>();
            auto.targetGraphic = back.GetComponent<Image>();
            auto.graphic = on.GetComponent<Image>();
            auto.isOn = false;
            return (tool, rebirth);
        }

        const float TabW = 190, TabH = 150, TabHidden = 40, TabGap = 20;

        /// 화면 가장자리에 붙은 탭. 바깥쪽 둥근 모서리는 화면 밖으로 숨긴다
        static RectTransform SideTabRect(RectTransform safe, string name, int index, bool left)
        {
            float top = -HudH - 24 - index * (TabH + TabGap);
            var rt = Rect(safe, name, new Vector2(left ? 0f : 1f, 1f), new Vector2(left ? 0f : 1f, 1f));
            float x0 = left ? -TabHidden : -(TabW - TabHidden);
            Anchor(rt, rt.anchorMin, rt.anchorMax, new Vector2(x0, top - TabH), new Vector2(x0 + TabW, top));
            return rt;
        }

        const string PickaxeIconName = "pickaxe";
        static readonly Color PickaxeSilver = new Color32(0xD2, 0xD8, 0xE0, 255);
        const float PickaxeIconScale = 2f;   // 그림 1픽셀 = 캔버스 2. 정수 배라 픽셀 크기가 고르다

        /// 은색 곡괭이 아이콘 (광부가 드는 그림 그대로: 손잡이 + 은색으로 칠한 날, 오른쪽으로 45도).
        /// parent의 가운데에 놓는다. 진행바의 광부 표시와 도구 버튼이 같이 쓴다
        public static void PickaxeIcon(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name.StartsWith("Pickaxe")) Object.DestroyImmediate(parent.GetChild(i).gameObject);
            var old = parent.GetComponent<Image>();
            if (old != null) old.enabled = false;   // 예전 아이콘 그림은 끈다

            var holder = new GameObject("Pickaxe", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(parent, false);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = Vector2.zero;
            holder.localRotation = Quaternion.Euler(0f, 0f, -45f);
            foreach (var (part, color) in new[] { ("pickaxe_handle", Color.white), ("pickaxe_head", PickaxeSilver) })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Miner/" + part + ".png");
                var go = new GameObject(part, typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(holder, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = sprite.rect.size * PickaxeIconScale;
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = color;
                img.raycastTarget = false;
            }
            // 그림이 칸 위쪽으로 3픽셀 치우쳐 있어 45도 돌리면 오른쪽 위로 뜬다: 그만큼 되돌린다
            holder.anchoredPosition = new Vector2(-2f, -2f);
        }

        static void SideTabContent(RectTransform rt, string label, string icon, bool left)
        {
            // 보이는 부분(숨긴 40 제외)의 가운데
            float cx = left ? TabHidden / 2 : -TabHidden / 2;
            RectTransform ic;
            if (icon == PickaxeIconName)
            {
                ic = Rect(rt, "Icon", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
                PickaxeIcon(ic);
            }
            else ic = Icon(rt, "Icon", icon, 72);
            Anchor(ic, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx - 36, -94), new Vector2(cx + 36, -22));
            var t = Text(rt, "Label", label, 34, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(t, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(cx - 10, 18), new Vector2(cx + 10, 62));
        }

        static Button SideTab(RectTransform safe, string name, string label, string icon, Color color, int index, bool left)
        {
            var rt = SideTabRect(safe, name, index, left);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiArtBuilder.Frame(UiArtBuilder.Box, tint: true);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.2f / UiArtBuilder.PixelSize;
            var b = MakeButton(rt, color, new Color(color.r * 0.85f, color.g * 0.85f, color.b * 0.85f, 1f));
            SideTabContent(rt, label, icon, left);
            return b;
        }

        // ─────────────────────────── 강화 카드 ───────────────────────────

        static void BuildUpgradeCards(RectTransform safe, GameController game, Toggle autoToggle)
        {
            var row = Rect(safe, "UpgradeCards", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0, CardsH));
            var view = row.gameObject.AddComponent<UpgradeTabView>();
            Set(view, "game", game);
            Set(view, "autoToggle", autoToggle);

            string[] titles = { "파워", "속도", "수익" };
            string[] icons = { "icon_power", "icon_swing", "icon_money" };
            const float Margin = 24, Gap = 18, Bottom = 16, CardH = 264;   // 제목이 카드 안에 들어가 카드가 줄 높이를 거의 다 쓴다
            var so = new SerializedObject(view);
            var cards = so.FindProperty("cards");
            cards.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                // 균등 3칸
                float w = (Reference.x - Margin * 2 - Gap * 2) / 3f;
                float x = Margin + i * (w + Gap);
                var card = Img(row, "Card_" + titles[i], UiArtBuilder.Box, Green, 1f);
                Anchor(card, Vector2.zero, Vector2.zero, new Vector2(x, Bottom), new Vector2(x + w, Bottom + CardH));
                var button = MakeButton(card, Green, GreenDark);

                var ic = Icon(card, "Icon", icons[i], 76);
                Anchor(ic, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-14, -58), new Vector2(62, 18));
                // 제목: 카드 윗줄 가운데 (왼쪽 아이콘, 오른쪽 레벨 사이)
                var title = Text(card, "Title", titles[i], 38, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(60, -60), new Vector2(-60, -12));
                var level = Text(card, "Level", "", 30, Color.white, TextAlignmentOptions.TopRight, outlined: true);
                Anchor(level, new Vector2(0f, 1f), Vector2.one, new Vector2(60, -58), new Vector2(-20, -14));
                var value = Text(card, "Value", "", 58, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(value, new Vector2(0f, 0f), Vector2.one, new Vector2(8, 88), new Vector2(-8, -50));

                var price = Img(card, "Price", UiArtBuilder.Inset, Hex(0x3E6B26), 1.6f);
                Anchor(price, Vector2.zero, new Vector2(1f, 0f), new Vector2(22, 26), new Vector2(-22, 88));
                var coin = Icon(price, "Icon", "icon_gold", 56);
                Anchor(coin, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(6, -28), new Vector2(62, 28));
                var priceText = Text(price, "Text", "", 36, Hex(0xFFE27A), TextAlignmentOptions.Center, outlined: true);
                Anchor(priceText, Vector2.zero, Vector2.one, new Vector2(56, 0), new Vector2(-8, 0));

                var e = cards.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("kind").enumValueIndex = i;
                e.FindPropertyRelative("levelText").objectReferenceValue = level;
                e.FindPropertyRelative("valueText").objectReferenceValue = value;
                e.FindPropertyRelative("button").objectReferenceValue = button;
                e.FindPropertyRelative("buttonText").objectReferenceValue = priceText;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─────────────────────────── 시트 ───────────────────────────

        static void BuildSheets(RectTransform safe, GameController game, BannerView banner, Button toolTab, Button rebirthTab)
        {
            var holder = Rect(safe, "Sheets", Vector2.zero, Vector2.one);
            var controller = holder.gameObject.AddComponent<SheetController>();
            var overlay = Rect(holder, "Overlay", Vector2.zero, Vector2.one);

            // 어두운 배경은 노치·홈 바까지 덮는다
            var dimRt = Plain(overlay, "Dim", new Color(0f, 0f, 0f, 0.5f));
            Anchor(dimRt, Vector2.zero, Vector2.one, new Vector2(-400, -400), new Vector2(400, 400));
            var dimImg = dimRt.GetComponent<Image>();
            dimImg.raycastTarget = true;
            var dim = dimRt.gameObject.AddComponent<Button>();
            dim.transition = Selectable.Transition.None;
            dim.targetGraphic = dimImg;

            var tool = Sheet(overlay, "ToolSheet", 1180, out Button closeTool);
            BuildToolSheet(tool, game, banner);
            var rebirth = Sheet(overlay, "RebirthSheet", 1110, out Button closeRebirth);
            BuildRebirthSheet(rebirth, game);

            Set(controller, "root", overlay.gameObject);
            Set(controller, "dim", dim);
            SetArray(controller, "openButtons", new Object[] { toolTab, rebirthTab });
            SetArray(controller, "sheets", new Object[] { tool, rebirth });
            SetArray(controller, "closeButtons", new Object[] { closeTool, closeRebirth });
            overlay.gameObject.SetActive(false);
        }

        /// 크림색 시트 + 빨간 X. 반환값의 안쪽(높이 h)에 내용을 놓는다
        static RectTransform Sheet(RectTransform parent, string name, float h, out Button close)
        {
            var sheet = Rect(parent, name, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0, h));
            sheet.pivot = new Vector2(0.5f, 0f);
            Anchor(sheet, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0, h));
            var back = Img(sheet, "Back", UiArtBuilder.Sheet, Cream, 1f);
            Anchor(back, Vector2.zero, Vector2.one, new Vector2(0, -SheetBelow), Vector2.zero);
            back.GetComponent<Image>().raycastTarget = true;   // 시트를 눌러도 뒤의 어두운 배경(닫기)이 눌리지 않게

            var x = Img(sheet, "Close", UiArtBuilder.Circle, Red, 1f);
            Anchor(x, Vector2.one, Vector2.one, new Vector2(-136, -50), new Vector2(-26, 60));
            close = MakeButton(x, Red, Hex(0xC94A45));
            var ic = Icon(x, "Icon", "icon_close", 60);
            Anchor(ic, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -24), new Vector2(30, 36));
            sheet.gameObject.SetActive(false);
            return sheet;
        }

        static void BuildToolSheet(RectTransform sheet, GameController game, BannerView banner)
        {
            const float Pad = 40, Top = -80, EquipH = 230, CellH = 140, CellGap = 16, PullH = 140;
            var view = sheet.gameObject.AddComponent<ToolTabView>();
            Set(view, "game", game);
            Set(view, "banner", banner);

            // 장착 칸 3개 = 광부 1~3
            var equip = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var cell = Slot(sheet, "Equip_" + (i + 1), true, "광부 " + (i + 1));
                Anchor((RectTransform)cell.transform, new Vector2(i / 3f, 1f), new Vector2((i + 1) / 3f, 1f),
                       new Vector2(i == 0 ? Pad : 10, Top - EquipH), new Vector2(i == 2 ? -Pad : -10, Top));
                equip[i] = cell;
            }

            var hint = Text(sheet, "Hint", "", 28, Ink, TextAlignmentOptions.Center);
            hint.textWrappingMode = TextWrappingModes.Normal;
            float hintTop = Top - EquipH - 10;
            Anchor(hint, new Vector2(0f, 1f), Vector2.one, new Vector2(Pad, hintTop - 90), new Vector2(-Pad, hintTop));

            // 인벤토리 5×3: 파인 판 위에
            float invTop = hintTop - 100;
            float invH = 3 * CellH + 2 * CellGap + 40;
            var board = Img(sheet, "Inventory", UiArtBuilder.Inset, CreamDark, 1f);
            Anchor(board, new Vector2(0f, 1f), Vector2.one, new Vector2(Pad - 10, invTop - invH), new Vector2(-Pad + 10, invTop));
            var inv = new Object[PlayerState.InventorySlots];
            for (int i = 0; i < inv.Length; i++)
            {
                int row = i / 5, col = i % 5;
                var cell = Slot(board, "Inv_" + i, false, null);
                float y = -24 - row * (CellH + CellGap);
                Anchor((RectTransform)cell.transform, new Vector2(col / 5f, 1f), new Vector2((col + 1) / 5f, 1f),
                       new Vector2(col == 0 ? 20 : CellGap / 2, y - CellH), new Vector2(col == 4 ? -20 : -CellGap / 2, y));
                inv[i] = cell;
            }

            // 뽑기 버튼 2개
            float pullTop = invTop - invH - 30;
            var one = PullButton(sheet, "PullOne", new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(Pad + 40, pullTop - PullH), new Vector2(-15, pullTop), out TMP_Text oneText);
            var five = PullButton(sheet, "PullFive", new Vector2(0.5f, 1f), new Vector2(1f, 1f), new Vector2(15, pullTop - PullH), new Vector2(-Pad - 40, pullTop), out TMP_Text fiveText);

            SetArray(view, "equipSlots", equip);
            SetArray(view, "inventorySlots", inv);
            Set(view, "pullOneButton", one);
            Set(view, "pullFiveButton", five);
            Set(view, "pullOneText", oneText);
            Set(view, "pullFiveText", fiveText);
            Set(view, "hintText", hint);
        }

        static Button PullButton(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax, out TMP_Text text)
        {
            var rt = Img(parent, name, UiArtBuilder.Box, Yellow, 1f);
            Anchor(rt, min, max, offMin, offMax);
            var b = MakeButton(rt, Yellow, YellowDark);
            var gem = Icon(rt, "Icon", "icon_gem", 64);
            Anchor(gem, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, -40), new Vector2(90, 24));
            text = Text(rt, "Label", "", 32, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(text, Vector2.zero, Vector2.one, new Vector2(80, 14), new Vector2(-12, -4));
            return b;
        }

        /// 도구 칸 하나: 등급(크게, 왼쪽 위) + 이름(아래). 장착 칸은 "광부 n" 꼬리표와 "빈 칸" 글씨가 붙는다.
        static ToolSlotView Slot(RectTransform parent, string name, bool equip, string tag)
        {
            var rt = Img(parent, name, equip ? UiArtBuilder.Box : UiArtBuilder.Flat, Color.white, equip ? 1f : 1.3f, tintable: true);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;
            var frame = rt.gameObject.AddComponent<Outline>();
            frame.effectDistance = new Vector2(7, -7);
            frame.enabled = false;

            var grade = Text(rt, "Grade", "", equip ? 72 : 48, Color.white, TextAlignmentOptions.TopLeft, outlined: true);
            Anchor(grade, Vector2.zero, Vector2.one, new Vector2(equip ? 22 : 12, 0), new Vector2(0, equip ? -14 : -8));
            var toolName = Text(rt, "Name", "", equip ? 34 : 24, Color.white, equip ? TextAlignmentOptions.Bottom : TextAlignmentOptions.BottomRight, outlined: true);
            Anchor(toolName, Vector2.zero, Vector2.one, new Vector2(8, equip ? 26 : 12), new Vector2(equip ? -8 : -10, 0));

            TMP_Text empty = null;
            if (equip)
            {
                var label = Text(rt, "Tag", tag, 26, new Color(0.23f, 0.16f, 0.12f, 0.7f), TextAlignmentOptions.TopRight);
                Anchor(label, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20, -16));
                empty = Text(rt, "Empty", "빈 칸", 34, new Color(0.23f, 0.16f, 0.12f, 0.5f), TextAlignmentOptions.Center);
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

        static void BuildRebirthSheet(RectTransform sheet, GameController game)
        {
            const float Pad = 40, Top = -80, CardH = 260;
            var view = sheet.gameObject.AddComponent<RebirthTabView>();
            Set(view, "game", game);

            // 시트 머리(나무 띠) 왼쪽: 가진 환생석
            var ownedIcon = Icon(sheet, "OwnedIcon", "icon_stone", 52);
            Anchor(ownedIcon, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Pad, -64), new Vector2(Pad + 52, -12));
            var owned = Text(sheet, "Owned", "", 34, Color.white, TextAlignmentOptions.Left, outlined: true);
            Anchor(owned, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(Pad + 64, -66), new Vector2(0, -10));
            Set(view, "ownedText", owned);

            // 환생 줄: 환생석 아이콘, 최고 깊이, 얻을 환생석, 환생 버튼
            var card = Img(sheet, "RebirthCard", UiArtBuilder.Box, Lilac, 1f);
            Anchor(card, new Vector2(0f, 1f), Vector2.one, new Vector2(Pad, Top - CardH), new Vector2(-Pad, Top));
            var stone = Icon(card, "Icon", "icon_stone", 120);
            Anchor(stone, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26, -56), new Vector2(146, 64));
            var max = Text(card, "MaxDepth", "", 30, Color.white, TextAlignmentOptions.Left, outlined: true);
            Anchor(max, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(170, -78), new Vector2(-300, -24));
            var gain = Text(card, "Gain", "", 78, Color.white, TextAlignmentOptions.Left, outlined: true);
            Anchor(gain, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(170, 60), new Vector2(-300, -78));
            var note = Text(card, "Note", "깊이·골드·기본 강화 초기화", 24, Color.white, TextAlignmentOptions.Left, outlined: true);
            Anchor(note, Vector2.zero, new Vector2(1f, 0f), new Vector2(170, 26), new Vector2(-300, 62));

            var btn = Img(card, "Rebirth", UiArtBuilder.Box, Pink, 1f);
            Anchor(btn, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-284, -80), new Vector2(-26, 80));
            var rebirth = MakeButton(btn, Pink, PinkDark);
            var rebirthText = Text(btn, "Label", "", 36, Color.white, TextAlignmentOptions.Center, outlined: true);
            rebirthText.textWrappingMode = TextWrappingModes.Normal;
            Anchor(rebirthText, Vector2.zero, Vector2.one, new Vector2(10, 12), new Vector2(-10, -6));

            var keep = Text(sheet, "Keep", "도구·보석·환생석·영구 강화는 유지돼요", 26, Ink, TextAlignmentOptions.Center);
            Anchor(keep, new Vector2(0f, 1f), Vector2.one, new Vector2(Pad, Top - CardH - 60), new Vector2(-Pad, Top - CardH - 12));

            BuildPermanentRows(sheet, game, Top - CardH - 76);

            Set(view, "maxDepthText", max);
            Set(view, "gainText", gain);
            Set(view, "rebirthButton", rebirth);
            Set(view, "buttonText", rebirthText);

            var reset = Img(sheet, "Reset", UiArtBuilder.Flat, Disabled, 1.4f);
            Anchor(reset, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230, 26), new Vector2(230, 96));
            var resetBtn = MakeButton(reset, Disabled, Hex(0xAFA38C));
            var resetLabel = Text(reset, "Label", "처음부터 다시 하기", 28, Color.white, TextAlignmentOptions.Center, outlined: true);
            Stretch(resetLabel);
            var resetView = reset.gameObject.AddComponent<ResetButton>();
            Set(resetView, "game", game);
            Set(resetView, "button", resetBtn);
            Set(resetView, "label", resetLabel);
        }

        /// 영구 강화 줄 3개: 아이콘(+Lv), 이름, 보너스 %, 분홍 업그레이드 버튼(환생석 가격)
        static void BuildPermanentRows(RectTransform sheet, GameController game, float top)
        {
            const float Pad = 40, RowH = 170, Gap = 18;
            string[] names = { "영구 파워 증가", "영구 속도 증가", "영구 수익 증가" };
            string[] icons = { "icon_power", "icon_swing", "icon_money" };
            var view = sheet.gameObject.AddComponent<PermanentUpgradeView>();
            Set(view, "game", game);
            var so = new SerializedObject(view);
            var cards = so.FindProperty("cards");
            cards.arraySize = 3;

            for (int i = 0; i < 3; i++)
            {
                float y = top - i * (RowH + Gap);
                var row = Img(sheet, "Perm_" + i, UiArtBuilder.Box, RowBg, 1f);
                Anchor(row, new Vector2(0f, 1f), Vector2.one, new Vector2(Pad, y - RowH), new Vector2(-Pad, y));

                var ic = Icon(row, "Icon", icons[i], 96);
                Anchor(ic, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30, -36), new Vector2(126, 60));
                var level = Text(row, "Level", "", 26, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(level, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18, -72), new Vector2(138, -34));
                var title = Text(row, "Title", names[i], 32, Ink, TextAlignmentOptions.Left);
                Anchor(title, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(160, 4), new Vector2(-300, -16));
                var value = Text(row, "Value", "", 52, Color.white, TextAlignmentOptions.Left, outlined: true);
                Anchor(value, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(160, 20), new Vector2(-300, 4));

                // 줄 높이를 꽉 채우지 않게 위아래·오른쪽에 여백을 둔 버튼 (230×124)
                var btn = Img(row, "Buy", UiArtBuilder.Box, Pink, 1f);
                Anchor(btn, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-266, -58), new Vector2(-36, 66));
                var button = MakeButton(btn, Pink, PinkDark);
                var label = Text(btn, "Label", "업그레이드", 28, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(label, new Vector2(0f, 0.5f), Vector2.one, new Vector2(8, 2), new Vector2(-8, -6));
                var price = Img(btn, "Price", UiArtBuilder.Inset, Hex(0x5A2747), 1.8f);
                Anchor(price, Vector2.zero, new Vector2(1f, 0.5f), new Vector2(20, 20), new Vector2(-20, -2));
                var pIcon = Icon(price, "Icon", "icon_stone", 40);
                Anchor(pIcon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-6, -20), new Vector2(34, 20));
                var priceText = Text(price, "Text", "", 28, Color.white, TextAlignmentOptions.Center, outlined: true);
                Anchor(priceText, Vector2.zero, Vector2.one, new Vector2(36, 0), new Vector2(-6, 0));

                var e = cards.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("kind").enumValueIndex = i;
                e.FindPropertyRelative("levelText").objectReferenceValue = level;
                e.FindPropertyRelative("valueText").objectReferenceValue = value;
                e.FindPropertyRelative("button").objectReferenceValue = button;
                e.FindPropertyRelative("buttonText").objectReferenceValue = priceText;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ─────────────────────────── 배너·팝업 ───────────────────────────

        /// 화면 가운데를 가로지르는 줄무늬 띠
        static BannerView BuildBanner(RectTransform field)
        {
            var root = Rect(field, "Banner", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0, -80), new Vector2(0, 80));
            var group = root.gameObject.AddComponent<CanvasGroup>();
            var bg = Plain(root, "Back", new Color(0.18f, 0.13f, 0.09f, 0.78f));
            Stretch(bg);
            var stripes = Plain(root, "Stripes", new Color(1f, 1f, 1f, 0.07f));
            Stretch(stripes);
            var si = stripes.GetComponent<Image>();
            si.sprite = UiArtBuilder.Load(UiArtBuilder.Stripe);
            si.type = UnityEngine.UI.Image.Type.Tiled;
            for (int k = 0; k < 2; k++)
            {
                var line = Plain(root, k == 0 ? "LineTop" : "LineBottom", new Color(1f, 0.94f, 0.8f, 0.55f));
                float y = k == 0 ? 1f : 0f;
                Anchor(line, new Vector2(0f, y), new Vector2(1f, y), new Vector2(0, k == 0 ? -10 : 4), new Vector2(0, k == 0 ? -4 : 10));
            }
            var text = Text(root, "Text", "", 64, Color.white, TextAlignmentOptions.Center, outlined: true);
            Stretch(text);
            var view = root.gameObject.AddComponent<BannerView>();
            Set(view, "text", text);
            Set(view, "group", group);
            return view;
        }

        static void BuildOfflinePopup(RectTransform canvas, GameController game)
        {
            var holder = Rect(canvas, "OfflinePopup", Vector2.zero, Vector2.one);
            var view = holder.gameObject.AddComponent<OfflinePopupView>();

            var dim = Plain(holder, "Modal", new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim);
            dim.GetComponent<Image>().raycastTarget = true;   // 뒤의 버튼이 눌리지 않게 막는다
            var box = Img(dim, "Box", UiArtBuilder.Box, Cream, 1f);
            Anchor(box, new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0, -270), new Vector2(0, 270));
            var title = Text(box, "Title", "자리 비운 동안", 60, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(30, -130), new Vector2(-30, -40));
            var body = Text(box, "Body", "", 40, Ink, TextAlignmentOptions.Center);
            body.textWrappingMode = TextWrappingModes.Normal;
            Anchor(body, new Vector2(0f, 0f), Vector2.one, new Vector2(40, 200), new Vector2(-40, -140));
            var okRt = Img(box, "Ok", UiArtBuilder.Box, Green, 1f);
            Anchor(okRt, new Vector2(0.2f, 0f), new Vector2(0.8f, 0f), new Vector2(0, 50), new Vector2(0, 186));
            var ok = MakeButton(okRt, Green, GreenDark);
            var okText = Text(okRt, "Label", "받기", 50, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(okText, Vector2.zero, Vector2.one, new Vector2(0, 12), Vector2.zero);

            Set(view, "game", game);
            Set(view, "root", dim.gameObject);
            Set(view, "bodyText", body);
            Set(view, "okButton", ok);
        }

        /// 뒤로가기 → "게임을 종료할까요?" (종료 / 계속하기). 오프라인 팝업보다 위에 뜬다
        internal static void BuildQuitPopup(RectTransform canvas, GameController game)
        {
            var holder = Rect(canvas, "QuitPopup", Vector2.zero, Vector2.one);
            var view = holder.gameObject.AddComponent<QuitPopupView>();

            var dim = Plain(holder, "Modal", new Color(0f, 0f, 0f, 0.55f));
            Stretch(dim);
            dim.GetComponent<Image>().raycastTarget = true;   // 뒤의 버튼이 눌리지 않게 막는다
            var box = Img(dim, "Box", UiArtBuilder.Box, Cream, 1f);
            Anchor(box, new Vector2(0.08f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0, -220), new Vector2(0, 220));
            var title = Text(box, "Title", "게임을 종료할까요?", 56, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(title, new Vector2(0f, 1f), Vector2.one, new Vector2(30, -150), new Vector2(-30, -50));
            var body = Text(box, "Body", "진행 상황은 저장돼요", 40, Ink, TextAlignmentOptions.Center);
            Anchor(body, new Vector2(0f, 1f), Vector2.one, new Vector2(40, -230), new Vector2(-40, -150));

            var cancelRt = Img(box, "Cancel", UiArtBuilder.Box, Green, 1f);
            Anchor(cancelRt, new Vector2(0.06f, 0f), new Vector2(0.48f, 0f), new Vector2(0, 50), new Vector2(0, 186));
            var cancel = MakeButton(cancelRt, Green, GreenDark);
            var cancelText = Text(cancelRt, "Label", "계속하기", 46, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(cancelText, Vector2.zero, Vector2.one, new Vector2(0, 12), Vector2.zero);

            var quitRt = Img(box, "Quit", UiArtBuilder.Box, Red, 1f);
            Anchor(quitRt, new Vector2(0.52f, 0f), new Vector2(0.94f, 0f), new Vector2(0, 50), new Vector2(0, 186));
            var quit = MakeButton(quitRt, Red, Hex(0xC94A45));
            var quitText = Text(quitRt, "Label", "종료", 46, Color.white, TextAlignmentOptions.Center, outlined: true);
            Anchor(quitText, Vector2.zero, Vector2.one, new Vector2(0, 12), Vector2.zero);

            Set(view, "game", game);
            Set(view, "sheets", canvas.GetComponentInChildren<SheetController>(true));
            Set(view, "root", dim.gameObject);
            Set(view, "quitButton", quit);
            Set(view, "cancelButton", cancel);
        }

        // ─────────────────────────── 도우미 ───────────────────────────

        /// 그림 없는 단색 사각형
        static RectTransform Plain(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        /// Art/UI의 틀 그림을 9-slice로. ppuMultiplier가 클수록 모서리·외곽선이 얇아진다 (작은 알약용)
        /// 틀은 픽셀 나무 그림(UiArtBuilder.Frame). 크림·흰색 계열(neutral)은 나무 색 그대로 쓰고, 그 밖의 색은
        /// 흑백 나무 그림을 그 색으로 물들인다. tintable = 실행 중 색이 바뀌는 곳(등급 칸, 눈금 노드)이라 항상 물들인다.
        /// ppuMultiplier는 예전 128px 그림 기준 값이라 그림 1픽셀 = PixelSize가 되게 나눠 쓴다
        static RectTransform Img(Transform parent, string name, string sprite, Color color, float ppuMultiplier, bool tintable = false)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var img = rt.gameObject.AddComponent<Image>();
            bool wood = !tintable && sprite != UiArtBuilder.Circle && IsNeutral(color);
            img.sprite = UiArtBuilder.Frame(sprite, tint: !wood);
            img.type = img.sprite.border == Vector4.zero ? UnityEngine.UI.Image.Type.Simple : UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = sprite == UiArtBuilder.Stripe ? ppuMultiplier : ppuMultiplier / UiArtBuilder.PixelSize;
            img.color = wood ? new Color(1f, 1f, 1f, color.a) : color;
            img.raycastTarget = false;
            return rt;
        }

        /// 크림·흰색처럼 채도가 낮고 밝은 색: 나무 색 그대로 둔다
        static bool IsNeutral(Color c)
        {
            Color.RGBToHSV(c, out _, out float s, out float v);
            return s < 0.3f && v > 0.7f;
        }

        /// 색이 든 아이콘 (물들이지 않는다). 크기는 부모 가운데 기준 정사각형 - 위치는 부르는 쪽에서 다시 잡는다
        static RectTransform Icon(Transform parent, string name, string icon, float size)
        {
            // 16px 픽셀 아이콘은 정수 배로만 늘려야 픽셀 크기가 고르다
            if (UiArtBuilder.IsPixelIcon(icon)) size = Mathf.Max(16f, Mathf.Round(size / 16f) * 16f);
            var rt = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-size / 2, -size / 2), new Vector2(size / 2, size / 2));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UiArtBuilder.Load(icon);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return rt;
        }

        /// 이미 붙은 Image를 버튼으로. 색은 버튼 상태 색으로 준다 (이미지 색은 흰색)
        static Button MakeButton(RectTransform rt, Color normal, Color pressed)
        {
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = normal;
            colors.highlightedColor = normal;
            colors.selectedColor = normal;
            colors.pressedColor = pressed;
            colors.disabledColor = Disabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            img.color = Color.white;
            return b;
        }

        /// outlined = 흰 글자에 진한 외곽선과 아래 그림자 (레퍼런스의 통통한 글자)
        static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align, bool outlined = false)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = outlined ? _outlineFont : _font;
            if (outlined)
            {
                t.fontSharedMaterial = size >= SmallText ? _outline : _outlineSmall;
                t.characterSpacing = 2f;
            }
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// 외곽선 글자 전용 글꼴. 기본 글꼴(여백 9)은 SDF 거리가 짧아 두꺼운 외곽선·그림자가 잘린다.
        /// 같은 원본(NanumSquareB)으로 여백을 넓게 잡은 동적 SDF를 따로 둔다
        static TMP_FontAsset LoadOrCreateOutlineFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutlineFontPath);
            if (existing != null) return existing;
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            var font = TMP_FontAsset.CreateFontAsset(source, 72, 20, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                                                     AtlasPopulationMode.Dynamic, true);
            font.name = "NanumSquareB SDF Outline";
            AssetDatabase.CreateAsset(font, OutlineFontPath);
            font.atlasTextures[0].name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = font.name + " Base";
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// 외곽선 글꼴 머티리얼을 복사해 외곽선·그림자를 켠 프리셋. 값은 빌드할 때마다 다시 넣는다
        static Material LoadOrCreateOutlineMaterial(TMP_FontAsset font, string path, float dilate, float outline, float shadowY, float shadowDilate)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(mat, path);
            }
            // 모바일 SDF 셰이더는 외곽선과 그림자를 함께 쓰면 그림자가 거의 안 보여 일반 SDF 셰이더를 쓴다
            mat.shader = Shader.Find("TextMeshPro/Distance Field");
            mat.SetTexture(ShaderUtilities.ID_MainTex, font.material.GetTexture(ShaderUtilities.ID_MainTex));
            mat.SetFloat(ShaderUtilities.ID_GradientScale, font.material.GetFloat(ShaderUtilities.ID_GradientScale));
            mat.SetFloat(ShaderUtilities.ID_TextureWidth, font.material.GetFloat(ShaderUtilities.ID_TextureWidth));
            mat.SetFloat(ShaderUtilities.ID_TextureHeight, font.material.GetFloat(ShaderUtilities.ID_TextureHeight));
            mat.SetFloat(ShaderUtilities.ID_WeightNormal, font.normalStyle);
            mat.SetFloat(ShaderUtilities.ID_WeightBold, font.boldStyle);
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            // 외곽선은 절반이 글자 안쪽을 먹으므로 글자 면(dilate)을 먼저 키운다
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineSoftness, 0f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, Line);
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, Line);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, shadowY);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, shadowDilate);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            ShaderUtilities.UpdateShaderRatios(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
