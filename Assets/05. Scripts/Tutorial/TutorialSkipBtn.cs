using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialSkipBtn : MonoBehaviour
{
    //TODO: 버튼 누르면 바로 건너뛰는 대신 확인 UI 한 번 띄우도록 변경 필요

    public void SkipTutorial()
    {
        Managers.UI.UIManager.ShowPopupUI<PUI_TutorialSkipConfirm>();
    }
}
