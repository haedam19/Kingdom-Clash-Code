using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PUI_RemoveCacheConfirm : UI_Popup
{
    // 최소 수정을 위해 수동으로 일치시키도록 제작.
    // TODO: 추후 Main Map의 초기값 helpName들을 자동으로 가져오도록 수정 필요
    [Header("일단 수동으로 하나씩 채워!!!!")]
    [Tooltip("Main Map의 helpName들과 일치하는지 꼭 확인")]
    [SerializeField] List<string> playerPrefKeys;

    [Header("ButtonReferences")]
    public Button yesButton;
    public Button noButton;

    public override void Init()
    {
        yesButton.onClick.AddListener(OnYesButtonClicked);
        noButton.onClick.AddListener(OnNoButtonClicked);
    }

    private void OnYesButtonClicked()
    {
        foreach (var key in playerPrefKeys)
        {
            PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();
        Change<PUI_Menu>();
    }

    private void OnNoButtonClicked()
    {
        Change<PUI_Menu>();
    }

}
