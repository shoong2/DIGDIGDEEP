using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    [Serializable]
    public class UpgradeCard
    {
        public StatKind kind;
        public TMP_Text levelText;
        public TMP_Text valueText;
        public Button button;
        public TMP_Text buttonText;

        [NonSerialized] public int shownLevel = -1;
        [NonSerialized] public int shownState = -1;   // 0 = 살 수 없음, 1 = 살 수 있음, 2 = 최대
        [NonSerialized] public int shownPerm = -1;    // 영구 강화가 오르면 배율 표시도 바뀐다
    }

    /// <summary>강화 탭: 파워/속도/수익 카드 3개와 테스트용 자동 강화 토글.</summary>
    public class UpgradeTabView : MonoBehaviour
    {
        static readonly string[] Descriptions = { "채굴력", "휘두르기", "골드 획득" };

        [SerializeField] GameController game;
        [SerializeField] UpgradeCard[] cards;
        [SerializeField] Toggle autoToggle;

        GameSession _session;

        void Start()
        {
            _session = game.Session;
            foreach (UpgradeCard card in cards)
            {
                StatKind k = card.kind;
                card.button.onClick.AddListener(() =>
                {
                    if (UpgradeSystem.TryBuy(_session.Config, _session.State, k)) UiSound.Play(Sfx.Upgrade);
                });
            }
            autoToggle.isOn = _session.AutoUpgrade;
            autoToggle.onValueChanged.AddListener(on => _session.AutoUpgrade = on);
        }

        void LateUpdate()
        {
            if (_session == null) return;
            BalanceConfig cfg = _session.Config;
            PlayerState s = _session.State;

            foreach (UpgradeCard card in cards)
            {
                int level = s.lv.Get(card.kind);
                bool maxed = UpgradeSystem.IsMaxed(cfg, s, card.kind);
                int state = maxed ? 2 : UpgradeSystem.CanBuy(cfg, s, card.kind) ? 1 : 0;

                int perm = s.perm.Get(card.kind);
                if (level != card.shownLevel || perm != card.shownPerm)
                {
                    card.shownLevel = level;
                    card.shownPerm = perm;
                    card.levelText.text = $"{Descriptions[(int)card.kind]} · Lv {level}{(maxed ? " (MAX)" : "")}";
                    double m = Formulas.Multiplier(cfg, s, card.kind);
                    card.valueText.text = "×" + (m < 1000 ? m.ToString("0.00") : NumberFormat.Short(m));
                    card.buttonText.text = maxed ? "MAX" : "G " + NumberFormat.Short(UpgradeSystem.Cost(cfg, s, card.kind));
                }
                if (state != card.shownState)
                {
                    card.shownState = state;
                    card.button.interactable = state == 1;
                }
            }
        }
    }
}
