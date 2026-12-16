using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PUI_QuitConfirm : UI_Popup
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
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }

    private void OnNoButtonClicked()
    {
        Change<PUI_Menu>();
    }

}
