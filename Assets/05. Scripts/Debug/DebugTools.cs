using System.Collections.Generic;
using UnityEngine;

// 씬에 배치되는 디버그 도구 루트.
// 유일한 MonoBehaviour로서 non-MonoBehaviour인 DebugHUD들의 생명주기(Update/OnGUI)를 위임 실행한다.
//
// 내부 구현 전체가 UNITY_EDITOR || DEVELOPMENT_BUILD 가드 안에 있으므로,
// 릴리즈 빌드에서는 아무 동작도 하지 않는 빈 컴포넌트가 된다. (씬의 오브젝트는 남지만 비용 0)
public class DebugTools : MonoBehaviour
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD

    readonly List<DebugHUD> _huds = new List<DebugHUD>();
    int currentHudIndex = -1;

    void Awake()
    {
        // 사용할 디버그 HUD들을 여기에 등록한다.
        RegisterHUD(new DebugPlayerStatHUD());
        RegisterHUD(new DebugPlayerCombatHUD());
        RegisterHUD(new DebugTurretRevival());
    }

    void RegisterHUD(DebugHUD hud)
    {
        hud.Init();
        _huds.Add(hud);
    }

    void Update()
    {
        for (int i = 0; i < _huds.Count && i < 12; i++)
        {
            if (!Input.GetKeyDown((KeyCode)((int)KeyCode.F1 + i)))
                continue;

            currentHudIndex = currentHudIndex == i ? -1 : i;
            break;
        }

        if (currentHudIndex >= 0)
            _huds[currentHudIndex].Update();
    }

    void OnGUI()
    {
        if (currentHudIndex >= 0)
            _huds[currentHudIndex].OnGUI();
    }

    public bool IsPointerOverInteractiveHud(Vector2 screenPosition)
    {
        if (currentHudIndex < 0)
            return false;

        DebugHUD hud = _huds[currentHudIndex];
        if (!hud.BlocksPlayerInput)
            return false;

        Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        return hud.Area.Contains(guiPosition);
    }
#endif
}
