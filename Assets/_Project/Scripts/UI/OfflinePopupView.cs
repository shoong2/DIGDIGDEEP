using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>"자리 비운 동안" 팝업. 골드는 이미 지급돼 있고 버튼은 닫기만 한다.</summary>
    public class OfflinePopupView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Button okButton;

        void Awake()
        {
            root.SetActive(false);
            okButton.onClick.AddListener(() => root.SetActive(false));
            game.OnOfflineReward += Show;
        }

        void OnDestroy()
        {
            if (game != null) game.OnOfflineReward -= Show;
        }

        void Show(OfflineResult r)
        {
            BalanceConfig cfg = game.Config;
            int maxHours = (int)(cfg.offlineMaxSeconds / 3600);
            int efficiency = (int)System.Math.Round(cfg.offlineEfficiency * 100);
            bodyText.text = $"{Duration(r.awaySeconds)} 동안 골드 {NumberFormat.Short(r.gold)} 획득\n<size=80%>(최대 {maxHours}시간, 효율 {efficiency}%)</size>";
            root.SetActive(true);
        }

        /// 52초 / 12분 / 1시간 20분
        public static string Duration(double seconds)
        {
            int s = (int)seconds;
            if (s < 60) return s + "초";
            int minutes = s / 60;
            if (minutes < 60) return minutes + "분";
            return minutes % 60 == 0 ? $"{minutes / 60}시간" : $"{minutes / 60}시간 {minutes % 60}분";
        }
    }
}
