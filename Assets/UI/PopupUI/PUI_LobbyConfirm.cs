using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PUI_LobbyConfirm : UI_Popup
{
    public override bool PausesGame => true;

    public Button yesButton;
    public Button noButton;

    public override void Init()
    {
        yesButton.onClick.AddListener(OnYesButtonClicked);
        noButton.onClick.AddListener(OnNoButtonClicked);
    }

    private void OnYesButtonClicked()
    {
        _uiManager?.ReleasePause();
        Time.timeScale = 1.0f; // 게임 시간 재개
        AsyncLoadingSceneManager.LoadScene("Lobby"); // 로비로 이동
    }

    private void OnNoButtonClicked()
    {
        Change<PUI_Menu>();
    }
}
