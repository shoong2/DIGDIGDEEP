using UnityEngine;

namespace DigDeep
{
    /// <summary>환생 시트 아래쪽의 영구 강화 줄 3개 (파워/속도/수익). 비용은 환생석.</summary>
    public class PermanentUpgradeView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] UpgradeCard[] cards;

        GameSession _session;
        int _shownStones = -1;

        void Start()
        {
            _session = game.Session;
            foreach (UpgradeCard card in cards)
            {
                StatKind k = card.kind;
                card.button.onClick.AddListener(() =>
                {
                    if (PermanentUpgradeSystem.TryBuy(_session.Config, _session.State, k)) UiSound.Play(Sfx.Upgrade);
                });
            }
        }

        void LateUpdate()
        {
            if (_session == null) return;
            BalanceConfig cfg = _session.Config;
            PlayerState s = _session.State;

            bool stonesChanged = s.rebirthStones != _shownStones;
            _shownStones = s.rebirthStones;

            foreach (UpgradeCard card in cards)
            {
                int level = s.perm.Get(card.kind);
                if (level != card.shownLevel)
                {
                    card.shownLevel = level;
                    card.valueText.text = $"+{PermanentUpgradeSystem.BonusPercent(cfg, s, card.kind)}%";
                    card.levelText.text = "Lv." + level;
                    card.buttonText.text = PermanentUpgradeSystem.Cost(cfg, s, card.kind).ToString();
                    stonesChanged = true;
                }
                if (stonesChanged)
                {
                    int state = PermanentUpgradeSystem.CanBuy(cfg, s, card.kind) ? 1 : 0;
                    if (state != card.shownState) { card.shownState = state; card.button.interactable = state == 1; }
                }
            }
        }
    }
}
