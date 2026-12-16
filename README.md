# Kingdom-Clash-Code

킹덤 클래시의 **포트폴리오용 코드·데이터 열람본**입니다. 킹덤 클래시는 플레이어가 마왕이 되어 인간군의 공세로부터 마왕성을 지키는 2D 쿼터뷰 게임입니다. 핵 앤 슬래시 전투와 디펜스를 결합했으며, 원본은 Unity 2022.3.62f3과 C#으로 개발했습니다.

> **이 저장소는 그대로 컴파일하거나 실행할 수 없습니다.** 재배포가 제한된 그래픽·오디오 애셋과 외부 애셋인 SPUM을 제외했습니다. 일부 C# 코드가 SPUM의 `SPUM_SpriteList` 타입을 참조하므로 Unity에서 열어도 컴파일 오류가 발생합니다. 게임 씬과 프리팹도 공개 범위에서 제외했습니다.

## 코드와 데이터

| 경로 | 내용 |
| --- | --- |
| [Assets/05. Scripts](Assets/05.%20Scripts) | 유닛 제어, AI 상태 머신, 스킬, 버프·스탯, 웨이브, 렐릭 등 게임플레이 코드 |
| [Assets/UI](Assets/UI) | HUD, 스킬·건물 강화 팝업, 렐릭 UI를 구성하는 C# 코드 |
| [Assets/06. Shader](Assets/06.%20Shader) | 게임에서 사용한 셰이더 소스 |
| [Assets/Editor](Assets/Editor) | Unity 에디터 도구와 테스트 코드 |
| [Assets/Resources/Json](Assets/Resources/Json) | 웨이브, 스폰 패턴, 렐릭 등 JSON 데이터 |
| [Assets/Resources/ScriptableObjects](Assets/Resources/ScriptableObjects) | 유닛 스탯과 토템 버프 등의 설정 데이터 |

GitHub에서 위 경로를 열거나, 저장소를 클론한 뒤 IDE에서 폴더를 열어 소스를 읽을 수 있습니다.
