using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIController : MonoBehaviour
{
    // UI 패널을 참조할 변수
    public GameObject uiPanel;

    // 시작할 때, UI 패널을 비활성화
    void Start()
    {
        // 만약 uiPanel이 인스펙터에서 설정되지 않았다면, 에러 메시지를 표시
        if (uiPanel == null)
        {
            Debug.LogError("UI Panel not assigned in the Inspector");
            return;
        }

        // UI 패널을 처음에는 비활성화하고, 게임은 정상적으로 진행
        uiPanel.SetActive(false);
        Time.timeScale = 1f; // 게임 시간 속도를 1로 설정 (정상 속도)
    }

    // 매 프레임마다 키 입력을 체크하여 UI 창을 열거나 닫음
    void Update()
    {
        // ESC 키를 눌렀을 때 UI 창의 활성화 상태를 토글
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ToggleUI();
        }
    }

    // UI 창을 토글하는 함수 (활성화/비활성화 전환)
    public void ToggleUI()
    {
        // 현재 UI 패널의 활성화 상태를 반전시킴
        bool isActive = uiPanel.activeSelf;
        uiPanel.SetActive(!isActive);

        // UI가 활성화되면 게임을 일시정지, 비활성화되면 게임을 재개
        if (uiPanel.activeSelf)
        {
            // UI가 열리면 게임을 일시정지
            Time.timeScale = 0f;
        }
        else
        {
            // UI가 닫히면 게임을 재개
            Time.timeScale = 1f;
        }
    }

    // 버튼을 통해 UI 창을 열거나 닫을 수 있는 함수
    public void OnButtonClick()
    {
        ToggleUI();
    }
}
