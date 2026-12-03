using UnityEngine;

namespace DigDeep
{
    /// <summary>게임 이벤트를 배너 문구로 바꿔 띄운다: 암반 등장·돌파, 지층 진입, 미터 눈금 돌파, 환생.</summary>
    public class BannerRelay : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] BannerView banner;

        GameSession _session;

        void Start()
        {
            _session = game.Session;
            _session.OnDepthChanged += HandleDepth;
            _session.OnBedrockBroken += HandleBedrock;
            _session.OnRebirth += HandleRebirth;
        }

        void OnDestroy()
        {
            if (_session == null) return;
            _session.OnDepthChanged -= HandleDepth;
            _session.OnBedrockBroken -= HandleBedrock;
            _session.OnRebirth -= HandleRebirth;
        }

        void HandleDepth(int depth)
        {
            BalanceConfig cfg = _session.Config;
            if (cfg.IsBedrockRow(depth)) banner.Show(depth + "m 암반 등장");
            else if (depth % cfg.layerInterval == 0) banner.Show(cfg.LayerAt(depth).name + " 진입");
            else if (DepthMarks.IsMark(cfg, depth)) banner.Show(depth + "m 돌파!");
        }

        void HandleBedrock(int depth, int gems) => banner.Show($"암반 돌파! +{gems} 보석");

        void HandleRebirth(int gain) => banner.Show($"환생! 환생석 +{gain}");
    }
}
