using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PUI_Restart : UI_Popup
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
        // 재시작 로직
        Scene currentScene = SceneManager.GetActiveScene();
        _uiManager?.ReleasePause();
        SceneManager.LoadScene(currentScene.name);
        Time.timeScale = 1.0f;

        Close(); // 팝업 닫기
    }

    private void OnNoButtonClicked()
    {
        Change<PUI_Menu>();
    }

}
