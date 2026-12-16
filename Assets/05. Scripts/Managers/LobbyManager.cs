using UnityEngine;
using UnityEngine.UI;

public class LobbyManager : MonoBehaviour
{
    [SerializeField] private string startSceneName;
    [SerializeField] private AudioClip bgm;
    [SerializeField] private CanvasGroup lobbyButtons;
    [SerializeField] private Button quitButton;
    private UIManager uiManager;
    private PUI_SettingConfig setting;

    private void Awake()
    {
        GameObject uiRoot = new GameObject("@LobbyUI_Root");
        uiManager = new UIManager(uiRoot.transform);
#if PLATFORM_WEBGL
        if (quitButton) quitButton.gameObject.SetActive(false);
#endif 
    }

    private void Start()
    {
        if (bgm != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.BGM, bgm, loop: true);
    }

    public void GameStart()
    {
        CloseSettingUI();
        AsyncLoadingSceneManager.LoadScene(startSceneName);
    }

    public void OpenSetting()
    {
        setting = uiManager.ShowPopupUI<PUI_SettingConfig>();
        RefreshLobbyButtons();
    }

    private void Update()
    {
        RefreshLobbyButtons();
    }

    private void RefreshLobbyButtons()
    {
        if (lobbyButtons != null)
            lobbyButtons.interactable = setting == null || !setting.gameObject.activeInHierarchy;
    }

    private void CloseSettingUI()
    {
        if (setting != null && setting.gameObject.activeSelf)
            setting.Close();
    }

    public void GameExit()
    {
    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
    }
}
