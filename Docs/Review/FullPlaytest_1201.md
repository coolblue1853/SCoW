# 전체 플레이 검증 (PLAYTEST-FULL) 12-01 — 미완료

착수 시각이 21:56 이라 22시 규칙에 따라 실제 검증은 하지 못했다. 아래는 이번에 확인한 것과 다음 세션이 이어받을 계획이다.

## 이번에 확인한 것
- SCoW 에디터 연결 정상(`execute_code`: `Application.dataPath` = `C:/Users/user/SCoW/Assets`, Unity 6000.4.0f1). Unity 프로세스 여러 개 중 SCoW 인스턴스가 활성임.
- `Tools/playtest.sh` 로 Insert 씬(타이틀) 플레이 진입·종료: 콘솔 error/warning 0건. 스크린샷은 저장되지 않음(`Logs/playtest/title.png` 없음) — 스크린샷 경로 확인 필요.

## 모드별 통과 여부
| 모드 | 결과 |
|---|---|
| 끔 | 미검증 |
| 표준 | 미검증 |

## 입력 경로 표
| 화면 | 키보드 | 패드 | 마우스 |
|---|---|---|---|
| 타이틀 메뉴·대사 넘김·수첩·룰렛·전투 행동 선택·설정 | 미검증 | 미검증 | 미검증 |

## 기타 미검증
- 전투 종료 직후 LimbToast, 광기 자해·동료 부상(LimbHazard), 1280x720·2560x1440 UI.

## 발견 버그 / UI·UX 문제
없음(검증 미수행).

## 다음 세션 준비 메모
1. 기존 도구: `Assets/Editor/FlowPlaytestDriver.cs`(SewerSetup·Door·Investigate·PumpRollet), `LimbFlowDriver.cs`(Prep(seed, mode 0끔/1순화/2표준)·Walk·Injure·Status), `BattlePlaytestDriver.cs`(Setup·Begin(mode, enc)·Tail). 가상 입력 장치 도구는 아직 없다(`QueueStateEvent` 사용처 0).
2. 입력은 `Assets/Script/Input/GameInput.cs` 의 InputAction 으로 읽는다. 가상 `Keyboard`/`Gamepad` 를 `InputSystem.AddDevice` 로 추가하고 `QueueStateEvent` 로 누름, 다음 프레임에 뗌(Runner MonoBehaviour 로 프레임 분리). 에디터 비포커스 대비 `InputSystem.settings.editorInputBehaviorInPlayMode` 를 올리고 끝나면 되돌린다.
3. 해상도는 `resize`가 아닌 Game 뷰 해상도 설정으로 1280x720·2560x1440 을 바꿔 캡처한다.
4. 세이브는 임시 경로(ES3)만 쓴다.
