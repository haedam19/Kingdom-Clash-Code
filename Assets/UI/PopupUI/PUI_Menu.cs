using System;
using UnityEngine.UI;

public class PUI_Menu : UI_Popup
{
    public override bool PausesGame => true;

    public Button settingButton;
    public Button controlGuideButton;
    public Button newGameButton;
    public Button lobbyButton;
    public Button quitButton;
    public Button creditsButton;
    public Button resetGameplayTipsButton;
    public Button returnButton;

    public override void Init()
    {
        settingButton.onClick.AddListener(OnSystemSettingButtonClicked);
        controlGuideButton.onClick.AddListener(OnControlGuideButtonClicked);
        newGameButton.onClick.AddListener(OnNewGameButtonClicked);
        lobbyButton.onClick.AddListener(OnLobbyButtonClicked);
#if PLATFORM_WEBGL
        quitButton.gameObject.SetActive(false);
#else
        quitButton.onClick.AddListener(OnQuitButtonClicked);
#endif

        resetGameplayTipsButton.onClick.AddListener(OnResetGameplayTipsButtonClicked);
        creditsButton.onClick.AddListener(OnCreditsButtonClicked);
        returnButton.onClick.AddListener(OnReturnButtonClicked);
    }

    private void OnReturnButtonClicked()
    {
        Close();
    }

    private void OnNewGameButtonClicked()
    {
        // 재시작 확인 창 열기
        Change<PUI_Restart>();
    }

    private void OnSystemSettingButtonClicked()
    {
        Open<PUI_SettingConfig>();
    }

    private void OnControlGuideButtonClicked()
    {
        Open<PUI_ControlGuide>();
    }

    private void OnLobbyButtonClicked()
    {
        // 로비화면 돌아가는 확인창 열기
        Change<PUI_LobbyConfirm>();
    }

    private void OnQuitButtonClicked()
    {
        //게임종료 확인창 열기
        Change<PUI_QuitConfirm>();
    }

    private void OnCreditsButtonClicked()
    {
        // 크레딧 창 열기
        Change<PUI_Credits>();
    }

    private void OnResetGameplayTipsButtonClicked()
    {
        // 게임 플레이 팁 초기화 확인창 열기
        Change<PUI_RemoveCacheConfirm>();
    }
}
