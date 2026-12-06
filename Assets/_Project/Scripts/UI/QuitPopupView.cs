using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 안드로이드 뒤로가기(에디터에서는 Esc). 시트가 열려 있으면 시트를 닫고,
    /// 아니면 "게임을 종료할까요?" 창을 띄운다. 창이 떠 있을 때 한 번 더 누르면 창을 닫는다.
    /// 종료 전에 저장한다.
    /// </summary>
    public class QuitPopupView : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] SheetController sheets;
        [SerializeField] GameObject root;
        [SerializeField] Button quitButton;
        [SerializeField] Button cancelButton;

        void Awake()
        {
            root.SetActive(false);
            quitButton.onClick.AddListener(Quit);
            cancelButton.onClick.AddListener(() => root.SetActive(false));
        }

        void Update()
        {
            // 안드로이드의 뒤로가기 버튼은 Input System에서 Esc 키로 들어온다
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (root.activeSelf) { root.SetActive(false); return; }
            if (sheets != null && sheets.Open >= 0) { sheets.Close(); return; }
            root.SetActive(true);
        }

        void Quit()
        {
            game.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
