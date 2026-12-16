using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UI_Popup : UI_Base
{
    /// <summary>이 팝업이 열려 있는 동안 게임 일시정지를 요청합니다.</summary>
    public virtual bool PausesGame => false;

    protected UIManager _uiManager; // UIManager 인스턴스 변수

    // UIManager를 설정하는 메서드
    public void SetUIManager(UIManager uiManager)
    {
        _uiManager = uiManager; // UIManager 인스턴스 저장
    }


    public override void Init()
    {

    }

    // 다른 팝업 여는 메서드
    public void Open<T>() where T : UI_Popup
    {
        if (_uiManager != null)
        {
            _uiManager.ShowPopupUI<T>();
        }
    }

    // 현재 팝업을 닫고 다른 타입의 팝업을 여는 메서드
    public void Change<T>() where T : UI_Popup
    {
        if (_uiManager != null)
        {
            _uiManager.ClosePopupUI();
            _uiManager.ShowPopupUI<T>();
        }
    }

    // 팝업을 닫는 메서드
    public void Close()
    {
        if (_uiManager != null)
        {
            _uiManager.ClosePopupUI(); // UIManager의 ClosePopupUI 호출
        }
    }
}
