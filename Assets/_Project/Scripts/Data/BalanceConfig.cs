using System;
using UnityEngine;

namespace DigDeep
{
    [Serializable]
    public class OreData
    {
        public string name;
        [Range(0f, 1f)] public float chance;
        public float goldMultiplier = 1f;
        public float hpMultiplier = 1f;
        public int gems;
        [Tooltip("알파가 0이면 광석 점을 그리지 않는다 (흙)")]
        public Color color;
    }

    [Serializable]
    public class LayerData
    {
        public string name;
        public Color body;
    }

    /// <summary>게임 수치는 이 에셋 한 곳에서만 바꾼다.</summary>
    [CreateAssetMenu(menuName = "DIGDIGDEEP/Balance Config")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("지층")]
        public int cols = 7;
        public double blockHpBase = 6;
        public double blockHpGrowth = 1.12;
        public double blockGoldBase = 2;
        public double blockGoldGrowth = 1.07;
        [Header("암반 (보스 행)")]
        [Tooltip("이 간격(m)마다 가로 전체를 막는 암반이 나온다")]
        public int bossInterval = 25;
        [Tooltip("암반 체력 = 같은 깊이 블록 체력 × 열 수 × 이 값")]
        public double bossHpMultiplier = 3;
        [Tooltip("암반 골드 = 같은 깊이 블록 골드 × 이 값")]
        public double bossGoldMultiplier = 20;
        public int bossGems = 10;
        public int layerInterval = 50;

        [Header("광석 - [0]은 기본 흙 (확률 무시)")]
        public OreData[] ores =
        {
            Ore("흙",   0f,     1f,  1f,   0, new Color32(0, 0, 0, 0)),
            Ore("석탄", 0.14f,  3f,  1.5f, 0, new Color32(0x2B, 0x2B, 0x2B, 255)),
            Ore("철",   0.06f,  8f,  1.5f, 0, new Color32(0xDC, 0xDC, 0xEB, 255)),   // 철 광석 그림의 은색
            Ore("금",   0.02f,  25f, 1.5f, 0, new Color32(0xFF, 0xD2, 0x3A, 255)),
            Ore("보석", 0.012f, 1f,  1f,   1, new Color32(0x2F, 0xB3, 0xD9, 255)),
        };

        [Header("지층 - 위에서부터 차례로. 마지막 지층(기반암) 아래로는 끝까지 그 지층")]
        [Tooltip("body = 파편 색. 블록 그림의 평균색")]
        public LayerData[] layers =
        {
            Layer("흙층",     0x8E6B50),
            Layer("자갈층",   0x84807F),
            Layer("화강암층", 0x797979),
            Layer("응회암층", 0x6C6D67),
            Layer("심층암층", 0x505053),
            Layer("기반암층", 0x555555),
        };

        [Header("광부")]
        [Tooltip("초당 이동 칸 수. 프로토타입 값(너비 360, 7칸 기준 초당 260)")]
        public float minerMoveSpeed = 260f / (360f / 7f);
        [Tooltip("다른 광부가 이미 노리는 칸에 더하는 거리(칸)")]
        public float takenTargetPenalty = 2.5f;
        [Tooltip("한 줄을 다 깬 뒤 내려가기까지의 대기(초)")]
        public float rowClearDelay = 0.05f;
        public double toolBaseDamage = 4;
        public double toolGradeGrowth = 2.4;

        [Header("도구 뽑기 (보석)")]
        public int gachaCost = 20;
        [Tooltip("등급별 확률 [D, C, B, A]. 합이 1보다 작으면 나머지는 D")]
        public float[] gachaGradeChances = { 0.6f, 0.3f, 0.09f, 0.01f };

        [Header("기본 강화 (골드)")]
        public double powGrowth = 1.14;
        public double powCostBase = 8, powCostGrowth = 1.17;
        public double spdPerLevel = 0.05;
        public int spdMaxLevel = 50;
        public double spdCostBase = 12, spdCostGrowth = 1.21;
        [Tooltip("반드시 선형. 지수로 하면 수익 강화가 스스로 돈을 불려 경제가 폭주한다")]
        public double monPerLevel = 0.08;
        public double monCostBase = 15, monCostGrowth = 1.2;

        [Header("영구 강화 (환생석)")]
        [Tooltip("비용 = 기본 + 레벨당 증가 × 현재 레벨")]
        public int permCostBase = 2;
        public int permCostPerLevel = 2;
        public double permPowPerLevel = 0.3;
        public double permSpdPerLevel = 0.1;
        public double permMonPerLevel = 0.3;

        [Header("오프라인 보상")]
        public double offlineMinSeconds = 30;
        public double offlineMaxSeconds = 7200;
        public double offlineEfficiency = 0.5;

        [Header("환생")]
        [Tooltip("환생석 = floor(계수 × (최고깊이/나눔 − 뺌)^지수)")]
        public double rebirthScale = 0.5;
        public double rebirthDepthDivisor = 5;
        public double rebirthDepthOffset = 3;
        public double rebirthExponent = 1.25;

        [Header("시작값")]
        public int startGems = 100;

        [Header("탭 가속 (화면을 두드리면 잠깐 빨라진다)")]
        [Tooltip("탭 한 번에 차는 게이지 (0~1)")]
        public float tapHeatPerTap = 0.08f;
        [Tooltip("탭을 멈춘 뒤 이 시간(초)은 게이지가 줄지 않는다")]
        public float tapHoldTime = 0.5f;
        [Tooltip("그 뒤 1초에 줄어드는 게이지")]
        public float tapHeatDecay = 0.35f;
        [Tooltip("게이지가 가득일 때 공격 속도 배율")]
        public float tapMaxBoost = 2f;

        public bool IsBedrockRow(int depth) => depth > 0 && bossInterval > 0 && depth % bossInterval == 0;

        /// 환생 조건: 첫 암반(bossInterval m 행)을 깨고 그 아래로 내려감
        public int RebirthUnlockDepth => bossInterval + 1;

        public LayerData LayerAt(int depth) => layers[LayerIndexAt(depth)];

        /// 이 깊이의 지층 번호. 마지막 지층에 닿으면 더 내려가도 마지막 지층이다 (순환하지 않는다)
        public int LayerIndexAt(int depth) => Mathf.Min(Mathf.Max(0, depth) / Mathf.Max(1, layerInterval), layers.Length - 1);

        /// 새 지층이 시작되는 깊이인가 (마지막 지층 아래의 50m 간격은 아니다)
        public bool IsLayerStart(int depth)
            => depth > 0 && depth % Mathf.Max(1, layerInterval) == 0 && depth / Mathf.Max(1, layerInterval) < layers.Length;

        static OreData Ore(string n, float chance, float gold, float hp, int gems, Color color)
            => new OreData { name = n, chance = chance, goldMultiplier = gold, hpMultiplier = hp, gems = gems, color = color };

        static LayerData Layer(string n, int rgb)
            => new LayerData { name = n, body = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255) };
    }
}
