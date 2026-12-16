using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PUI_TutorialSkipConfirm : UI_Popup
{
    public Button yesButton;
    public Button noButton;

    public override void Init()
    {
        yesButton.onClick.AddListener(OnYesButtonClicked);
        noButton.onClick.AddListener(OnNoButtonClicked);
    }

    private void OnYesButtonClicked()
    {
        Managers.Instance.ExitTutorial();
    }

    private void OnNoButtonClicked()
    {
        Close();
    }

}
