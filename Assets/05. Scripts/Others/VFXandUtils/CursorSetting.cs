using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CursorSetting : MonoBehaviour
{
    // 커서로 사용할 텍스처 변수들
    public Texture2D defaultCursor;
    public Texture2D AimCursor;
    public Texture2D ShopCursor;

    // 커서 핫스팟 (커서가 가리키는 부분)
    public Vector2 hotSpot = Vector2.zero;
    public CursorMode cursorMode = CursorMode.Auto;

    void Start()
    {
        // 기본 커서로 설정
        SetDefaultCursor();
    }

    void Update()
    {
        /* 함수 사용 예시
  public MouseCursorManager cursorManager;  // 커서를 관리하는 스크립트 참조

    void OnMouseEnter()
    {
        cursorManager.SetHoverCursor();  // 마우스가 오브젝트 위에 있을 때 커서 변경
    }

    void OnMouseExit()
    {
        cursorManager.ResetCursor();  // 마우스가 오브젝트에서 벗어날 때 기본 커서로 변경
    }*/
}

    // 기본 커서 설정 함수
    public void SetDefaultCursor()
    {
        Cursor.SetCursor(defaultCursor, hotSpot, cursorMode);
    }

    // 마우스가 오브젝트 위로 올라가면 커서 변경
    public void SetAimCursor()
    {
        Cursor.SetCursor(AimCursor, hotSpot, cursorMode);
    }

    // 클릭 시 커서 변경
    public void SetShopCursor()
    {
        Cursor.SetCursor(ShopCursor, hotSpot, cursorMode);
    }

    // 커서를 기본으로 복구
    public void ResetCursor()
    {
        Cursor.SetCursor(defaultCursor, hotSpot, cursorMode);
    }
}
