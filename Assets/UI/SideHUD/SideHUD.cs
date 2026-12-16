using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class SideHUD : MonoBehaviour
{
    enum ViewMode
    {
        None,   // 완전히 꺼진 상태
        Normal,
        Detail
    }

    [SerializeField] SideHUDView normalView;
    [SerializeField] SideHUDView detailView;

    ViewMode currentMode = ViewMode.None;

    void Update()
    {
        // 탭 키다운 -> Detail View
        // 1차 fallback: Normal View, 2차 fallback: None
        if (Input.GetKeyDown(KeyCode.Tab))
            if (!SetView(ViewMode.Detail))
                if(!SetView(ViewMode.Normal))
                    SetView(ViewMode.None);

        // 탭 키업 -> Normal View
        // 1차 fallback: None
        if (Input.GetKeyUp(KeyCode.Tab))
            if (!SetView(ViewMode.Normal))
                SetView(ViewMode.None);

        switch(currentMode)
        {
            case ViewMode.None:
                break;
            case ViewMode.Normal:
                normalView?.Refresh();
                break;
            case ViewMode.Detail:
                detailView?.Refresh();
                break;
        }
    }

    void OnEnable()
    {
        SetView(ViewMode.Normal, true);
    }

    void OnDisable()
    {
        SetView(ViewMode.None, true);
    }

    /// <summary>
    /// 뷰 모드를 전환합니다.
    /// </summary>
    /// <param name="mode">전환할 뷰 모드</param>
    /// <param name="force">전환할 뷰 모드와 현재 뷰 모드가 같아도 강제 전환</param>
    /// <returns>지정한 모드로의 전환 성공</returns>
    bool SetView(ViewMode mode, bool force = false)
    {
        if (!force && currentMode == mode)
            return true; // 이미 현재 모드와 동일한 모드이므로 아무 작업도 수행하지 않음

        if (mode == ViewMode.None)
        {
            currentMode = ViewMode.None;
            normalView?.Hide();
            detailView?.Hide();
        }
        else if (mode == ViewMode.Normal)
        {
            if (!normalView)
                return false;
            currentMode = ViewMode.Normal;
            detailView?.Hide();
            normalView.Show();
        }
        else if (mode == ViewMode.Detail)
        {
            if (!detailView)
                return false;
            currentMode = ViewMode.Detail;
            normalView?.Hide();
            detailView.Show();
        }
        return true;
    }
}
  