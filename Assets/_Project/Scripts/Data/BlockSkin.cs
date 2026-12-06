using System;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 블록 그림. 밸런스(<see cref="BalanceConfig"/>)와 따로 둬서 그림만 바꿔 끼울 수 있다.
    /// 순서는 BalanceConfig의 layers·ores와 같다.
    /// </summary>
    [CreateAssetMenu(menuName = "DigDeep/Block Skin")]
    public class BlockSkin : ScriptableObject
    {
        [Serializable]
        public class LayerSkin
        {
            public Sprite sprite;
            [Tooltip("같은 그림을 지층마다 다른 색으로 물들인다. 흰색이면 그림 그대로")]
            public Color tint = Color.white;
        }

        [Tooltip("BalanceConfig.layers와 같은 순서")]
        public LayerSkin[] layers;
        [Tooltip("BalanceConfig.ores와 같은 순서. [0](흙)은 비워 두면 지층 그림을 쓴다")]
        public Sprite[] ores;
        [Tooltip("0m 행 흙 블록 (잔디 덮인 흙)")]
        public Sprite surface;
        [Tooltip("암반 바위 그림. 가로로 이어 깐다 (Mesh Type이 Full Rect여야 한다)")]
        public Sprite bedrock;

        /// 광석은 지층과 상관없이 광석 그림, 흙은 지층 그림 (0m은 잔디)
        public Sprite SpriteFor(int layerIndex, int oreIndex, int depth)
        {
            if (oreIndex > 0 && oreIndex < ores.Length && ores[oreIndex] != null) return ores[oreIndex];
            if (depth == 0 && surface != null) return surface;
            return Layer(layerIndex).sprite;
        }

        /// 광석 그림은 물들이지 않는다 - 광석 색이 지층 색에 섞이면 안 읽힌다
        public Color TintFor(int layerIndex, int oreIndex)
            => oreIndex > 0 && oreIndex < ores.Length && ores[oreIndex] != null ? Color.white : Layer(layerIndex).tint;

        LayerSkin Layer(int i) => layers[((i % layers.Length) + layers.Length) % layers.Length];
    }
}
