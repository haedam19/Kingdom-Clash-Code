// 디버그 HUD의 베이스 클래스.
// non-MonoBehaviour이며, 유니티 생명주기(Update/OnGUI)는 유일한 MonoBehaviour인
// DebugTools가 위임 실행한다.
//
// 주의: 이 Debug 폴더의 코드는 전부 UNITY_EDITOR || DEVELOPMENT_BUILD 가드 안에 있어
// 릴리즈 빌드에서는 아예 컴파일되지 않는다. (자세한 규약은 같은 폴더의 README.md 참고)
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

public abstract class DebugHUD
{
    // HUD 상단에 표시할 이름.
    public abstract string Title { get; }

    // IMGUI 좌표계의 화면 점유 영역. 입력 차단과 그리기에서 같은 값을 사용한다.
    public abstract Rect Area { get; }

    public virtual bool BlocksPlayerInput => false;

    // 씬에서 필요한 참조를 확보하는 초기화.
    // 대상이 아직 없을 수 있으므로(플레이어 스폰 전 등) 실패해도 이후 재시도가 가능하도록 구현할 것.
    public virtual void Init() { }

    // 매 프레임 갱신 로직이 필요할 때 override. (DebugTools.Update에서 위임)
    public virtual void Update() { }

    // IMGUI 렌더링. (DebugTools.OnGUI에서 위임)
    public abstract void OnGUI();
}
#endif
