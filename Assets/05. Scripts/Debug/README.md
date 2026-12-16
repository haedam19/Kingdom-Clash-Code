# Debug 폴더 규약

이 폴더는 **에디터 / 개발 빌드(Development Build) 전용 디버그 도구**를 모아둔다.

## 컴파일 가드
- 이 폴더의 모든 코드는 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 가드로 감싼다.
  (`DebugTools`처럼 씬에 붙는 MonoBehaviour는 클래스 껍데기는 남기고 **본문만** 가드로 감싼다.)
- 릴리즈 빌드(Development Build 체크 해제)에서는 이 코드가 **컴파일 자체가 안 되고 빌드에도 포함되지 않는다.**

## 의존성 방향 규칙 (중요)
- 의존은 **Debug → 게임 코드 단방향**이다. 디버그 도구가 게임 코드를 참조하는 건 OK.
- **프로덕션(릴리즈) 코드는 이 폴더의 어떤 타입도 참조하면 안 된다.**
  - 이유: 여기 타입들은 릴리즈 빌드에서 존재하지 않으므로, 프로덕션 코드가 참조하면 **릴리즈 빌드 컴파일이 깨진다.**
  - 즉 이 규칙은 주석이 아니라 컴파일러가 강제한다. (릴리즈 빌드가 곧 회귀 테스트)
- 게임 상태를 읽을 때는 프로덕션 클래스에 디버그 전용 public API를 추가하지 말고,
  가능하면 **리플렉션**으로 접근한다. (프로덕션 API 오염 방지)

## 프리팹 금지
- 디버그 HUD는 프리팹/Canvas 없이 **코드로만**(내장 IMGUI, `OnGUI`) 그린다.
- 릴리즈 빌드에 디버그용 에셋이 딸려 들어가는 것을 원천 차단하기 위함.
- 특히 디버그 에셋을 `Resources/`에 두지 말 것. (참조 여부와 무관하게 무조건 빌드에 포함됨)

## 구조
- `DebugTools` (MonoBehaviour) — 씬의 `Debug Tools` 오브젝트에 붙는 유일한 MonoBehaviour.
  HUD들의 생명주기(Update/OnGUI)를 위임 실행하고, `F1`로 전체 토글.
- `DebugHUD` (베이스, non-MonoBehaviour) — 개별 HUD의 베이스 클래스.
- `DebugPlayerStatHUD` — `PlayerStatComponent` / `PlayerStatConfig`의 상세 값을 리플렉션으로 덤프.
- 새 HUD는 `DebugHUD`를 상속해 만들고 `DebugTools.Awake`에서 `RegisterHUD`로 등록한다.
