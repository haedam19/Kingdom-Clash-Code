using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameEndBanner : MonoBehaviour
{
    [SerializeField] private Button lobbyButton; // 로비로 이동
    [SerializeField] private Button retryButton; // 다시 시도

    private void Awake()
    {
        lobbyButton?.onClick.AddListener(OnLobbyButtonClicked);
        retryButton?.onClick.AddListener(OnRetryButtonClicked);
    }

    public void ShowButtons()
    {
        lobbyButton?.gameObject.SetActive(true);
        retryButton?.gameObject.SetActive(true);
    }

    private void OnLobbyButtonClicked()
    {
        Time.timeScale = 1.0f; // 게임 시간 재개
        AsyncLoadingSceneManager.LoadScene("Lobby"); // 로비로 이동
    }

    private void OnRetryButtonClicked()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); // 현재 씬 이름
    }
}
