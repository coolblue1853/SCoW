# 전체 플레이 검증 (PLAYTEST-FULL) 12-01 결과

검증 환경: Unity 6000.4.0f1, 에디터 최소화·비포커스 상태, 가상 키보드·패드(`VirtualInput`), 기존 `FlowPlaytestDriver`·`BattlePlaytestDriver`·`LimbFlowDriver`. 세이브 슬롯은 쓰지 않았다(검증 전후 `readlog`·`settings`·`TestResults` md5 비교). EditMode 714 통과. 스샷은 `Docs/Review/FullPlaytest_1201/`(960px 축소 10장).

## 가상 입력 도구 (`Assets/Editor/VirtualInput.cs`)

에디터 전용. `InputSystem.AddDevice<Keyboard>()`·`<Gamepad>()` 로 가상 장치를 붙이고, 플레이어 루프 안의 Runner(MonoBehaviour)가 누름→(0.12초)→뗌을 프레임이 다르게 `QueueStateEvent` 로 보낸다.
사용(execute_code): `VirtualInput.Seq("kb:S kb:E pad:South wait:10")` 후 `VirtualInput.Pending` 이 0 이 될 때까지 기다린다. 끝나면 `VirtualInput.Teardown()`.
토큰: `kb:<Key>`(Digit1·Escape·Enter·Tab·DownArrow …), `pad:<GamepadButton>`(South·East·West·North·Start·Select·DpadUp/Down/Left/Right·LeftShoulder·RightShoulder·LeftStick·RightStick), `pad:LTrigger`·`RTrigger`(아날로그 1), `pad:StickLeft/Right/Up/Down`, `wait:N`(N×0.02초).

**11-21 `InputMigration.md` 미검증 항목("가상 장치 상태는 바뀌나 액션이 발화하지 않음")의 원인과 해결**
- 에디터가 최소화·비포커스면 Input System 내부 `InputManager.m_HasFocus` 가 false 라 동적 업데이트에서 이벤트를 처리하지 않는다. `backgroundBehavior`·`editorInputBehaviorInPlayMode` 값 변경은 소용없고(`IgnoreFocus` 로 두면 오히려 이벤트가 버려진다), `InputManager.OnFocusChanged(true)` 를 reflection 으로 불러 포커스를 알려 주면 된다. VirtualInput 이 Setup 과 매 프레임 이를 한다.
- 에디터 업데이트(`EditorApplication.update`)에서 큐에 넣으면 게임 프레임과 어긋나므로 Runner 를 쓴다. 키 이름은 Input System enum 기준(`Digit1`, 패드는 `LeftStick`/`RightStick`).

## 모드별 통과 여부
| 모드 | 결과 | 비고 |
|---|---|---|
| 끔 | 통과 | 타이틀→새 게임→캐릭터 생성→월드→전투(솔로·파티)→사망·엔딩 기록까지 부위 변화 없음, 골든 동일 |
| 표준 | 통과(단서 있음) | 전투 후 LimbToast, 파티 전투 부위 피격 확인. 단서: `LimbFlowDriver.Prep(…, 2)` 는 표준이 아니라 순화(Mild)였다(주석 정정함). 표준은 정수 1, 생성 UI 순환 순서는 표준→순화→끔 |

## 입력 경로 표
| 화면 | 키보드 | 패드 | 마우스 |
|---|---|---|---|
| 타이틀 메뉴 | 통과(Enter 확인은 이번에 추가) | 통과 | 기존 |
| 캐릭터 생성(스킬 배분) | 통과 | 통과 | 기존 |
| 대사 넘김·선택지 | 통과 | 통과 | 기존 |
| 수첩(키워드) | 통과 | 통과 | 기존 |
| 판정 룰렛 | 통과 | 통과 | 기존 |
| 파티 전투 행동 선택 | 통과 | 통과 | 기존 |
| 솔로 전투(1~2일차) | 통과(12-04 보강) | 통과(12-04 보강) | 기존 |
| 설정 | 통과 | 통과 | 기존 |
| 사망 화면 | 통과 | 통과 | 기존 |

## 해상도 (1280x720 · 1920x1080 · 2560x1440)
- 대부분 캔버스는 ScaleWithScreenSize(800x600, match 0)이라 세 해상도에서 비례해 맞는다. HUD 캔버스는 1920x1080 m0.5.
- **발견·수정:** `RolletCanvas` 만 ConstantPixelSize 라 1280x720 에서 판정 패널이 잘리고 2560x1440 에서 작았다 -> ScaleWithScreenSize(1920x1080, 0.5) 로 수정(a44226e), 세 해상도 재캡처로 확인(`pt_rlf_*`는 문서 용량상 1280 한 장만 보관).

## 해결한 것 / 버그
| 구분 | 내용 | 위치 | 상태 |
|---|---|---|---|
| 도구 | 11-21 "가상 장치는 바뀌나 액션 미발화" 원인 = 비포커스 시 `InputManager.m_HasFocus=false`, reflection `OnFocusChanged(true)` 로 해결 | `Assets/Editor/VirtualInput.cs` | 수정(c848d8e) |
| 버그 | 타이틀에서 Enter 가 확인으로 안 먹음 | `ManageMain.cs` Update·`EnterPressed()` | 수정(c848d8e) |
| 버그 | 파티 전투 중 설정 "to Main" 이동 시 파티 전투 화면·코루틴·LimbToast 상태가 남음 | `PartyBattleDirector.AbortForSceneExit`, `settingManager.GoToMain` | 수정(ece2065) |
| 버그 | 판정 룰렛 해상도 비례 안 됨 | `Main.unity` RolletCanvas | 수정(a44226e) |
| 버그 | 솔로 전투 키보드·패드 이동 불가 | `BattleSoloInput.cs`·`EnemySelectButton.cs`·`BattleManager` | 수정(12-04, 아래 후속) |

## UI/UX 문제 등급
| 등급 | 내용 | 처리 |
|---|---|---|
| P0 | 솔로 전투(1~2일차)가 마우스 전용: 행동·적 선택에 키보드·패드 경로 없음(3경로 원칙 위반) | 해결(12-04): 기존 솔로 UI 에 키·패드 경로 추가. 1인 파티 View 통합(Q-GP-6)은 GP 단계로 미룸 |
| P1 | 수첩 탭(능력·키워드·몸 등) 전환 키 없음, 마우스로만 전환 | 해결(12-04): Q/R·LB/RB 순환. 미해결: 패드 LB/RB 는 페이지 넘김(PageNext/Prev)과 같은 버튼이라 페이지 버튼이 보이는 항목에서 탭 전환과 페이지 넘김이 같이 일어난다(숨은 창의 페이지라 화면 영향은 없음) |
| P1 | 파티 전투 `hold` 모드가 BattlePlaytestDriver 에서 파티를 붙잡지 못해 자동 응답(검증 도구 한계) | `Stop()` 즉시 호출로 우회 |
| P2 | 스킬 90 상한 때문에 생성 화면에서 한 줄에 몰아 배분 불가(의도된 규칙이나 안내 문구 부족) | 보류 |
| P2 | Next/Complete 항목이 갱신되기 전에 이동하면 한 번 더 입력 필요 | 보류 |

## 스샷
`pt_settings_kb`(설정 키보드), `pt_c4`(대사 선택), `pt_r2`·`pt_rl2`(룰렛), `pt_toast`(LimbToast), `pt_pm1`(파티 전투), `pt_n0`(수첩), `pt_r720_world`(1280x720 월드), `pt_rl_2560`(룰렛 수정 전 2560), `pt_rlf_1280`(수정 후 1280).

## 미검증
엔딩 CSV 전 분기 전체 플레이는 하지 않았다(사망·엔딩 기록 경로와 장면 전환만 확인). 광기 자해·동료 부상(LimbHazard) 실화면은 도구로 유발해 확인했으나 상세 판정은 단위 테스트에 의존.

## 후속(12-04) 솔로 전투 키·패드, 수첩 탭 순환
- 구현: `Battle/BattleSoloInput.cs`(BattleManager 가 Awake 에서 붙임). 열린 메뉴(행동·공격·무기·재장전·조준 부위·도주 확인·적 공격 대응)의 첫 버튼(행동 메뉴는 Attack)을 EventSystem 선택으로 올려 방향키/WASD/D패드/스틱 이동·Enter/Space/A 확인은 uGUI 가, Esc/B 뒤로는 이 클래스가 처리. 적 선택은 좌우(A D 화살표 D패드 스틱)·W S 로 이동, Enter/Space/E/A 확인, Esc/B 취소. 고른 적만 밝고 나머지는 흐려진다(EnemySelectButton 기존 연출). 키보드·패드 중에는 `KeyTargeting` 으로 마우스 레이캐스트가 선택을 덮지 않게 했다.
- `GameInput.ConfirmDown`(Interact + Enter·Space·숫자 Enter) 신설, `BattleRollet`(솔로 전투 룰렛) 시작·정지·결과 넘김에 적용. 입력 에셋은 안 건드림.
- 수첩: `IntelManager.CycleTab`(Q·LB 이전, R·RB 다음; 인물→사건→장소→할 일→몸(꺼짐이면 건너뜀)). 기존 TodoTab 의 Q 는 탭 순환이 우선하고 패드 R스틱 눌림은 그대로 할 일/몸.
- 검증(VirtualInput, 플레이 모드): 키보드 Enter·Enter·D·Enter·Space·Enter·Enter 로 행동->무술->적 이동->확정->룰렛 시작·정지·결과, 패드 East(뒤로)·South·DpadRight·South 로 적 선택·대응(회피/반격) 선택, 수첩 R·Q·RB 순환 확인, 가상 마우스 클릭으로 적 선택 기존 경로 동작. EditMode 714(1 건너뜀) 통과, 콘솔 신규 에러 0. 스샷 `solo_target_pad.png`(패드로 고른 적만 밝음), `solo_choice_pad.png`(대응 선택), `notebook_tab_todo.png`.
- 미검증: 실제 물리 패드·키보드(가상 장치만), 마우스 실제 호버 연출, 아이템 사용 UI(BattleItemManager) 키 경로.
