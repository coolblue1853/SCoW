# 핵심 단서 판정 전수 점검표 (GP-0, GAMEPLAY-1 G2)

근거: `Assets/Resources/Story/Judge.json` 판정 노드 41개, `Game/Story.md` 5절 핵심 사슬, `Game/StoryImprove.md` 2-2. 분류는 코드·JSON 실측 + 문서 근거이며 **플레이로 막힘을 재현한 것은 아님(미검증)**.

## 규칙(구현 완료)

- 판정 노드에 `"core": true` 를 달면 실패·대실패에도 **실패 줄 → 전진 한 줄(`failText`) → 성공 가지(줄·효과)** 순으로 이어지고, 대가 `failCost` 를 치른다.
- `failCost` 기본값은 `time:1`(신규 효과 `AdvanceTime`, 시간 1칸). 마지막 칸(`WorldClock.LastSlot`=16)을 넘기지 않는다(`DirectingManager` 가 `==16` 로 엔딩을 가르므로). 효과 문법은 기존 `set/clear/add/setc` + `time:n`(JSON 한 줄, 예 `"failCost":"time:1;set:foo"`). `core` 가 아닌 노드에 `failText`·`failCost` 가 있으면 로드 오류.
- 대성공/성공에는 대가 없음. 기존 노드(`core` 없음)는 동작 불변. 세이브 키 추가 없음(기존 `timeCount` 카운터만 사용, 구세이브 그대로 로드).
- 전진 한 줄 문구: `2nd_NoonEvent.csv` 9001(영문 한 줄, 한글화는 현지화 단계에서).
- 코드: `StoryNode.Core/FailCost/FailText`, `StoryResolver.ResolveJudge` → `FailForward`, `StoryResolution.FailedForward`(GP-4 기록 탭이 읽을 표지).

## 핵심(core:true) 4곳

| 판정 | 단서 | 근거 | 대가 |
|---|---|---|---|
| `Sewer : Picking` | 강변 하수도 자물쇠(`sewerPicingSucc`) | 하수도 진입의 마지막 관문. 열쇠 4경로가 모두 판정 | 시간 +1 |
| `DeadBody : Diagnosis` | 사인 키워드 | 2일차 낮 사건 사슬(Story 5-1 ●4) | 시간 +1 |
| `DeadBody : Look` | 물갈퀴 키워드 | 같은 사슬(●5), 시신은 `t>=7` 에 사라져 재시도 불가 | 시간 +1 |
| `Accident Site : Check` | 맨홀 키워드 | 같은 사슬(●6), 맨홀 활성(`deadBodyGotoSwere`) 근거 | 시간 +1 |

## 대체 경로가 있어 core 아님

`Warden : Persuade`, `Warden : Steal`, `Window : Break`, `Locker : Take a Look`, `Door : Picking doors`(열쇠·진입 4경로 중 하나), `Police : Persuasion`(알버트가 보내면 비판정 경로 `NoonEvent_DoorPolice_AlbertSent`).

## 부가·보너스(실패 시 놓침, 밀어붙이기 대상 GP-2)

`Aiden : Diagnosis/Look/Calming down/Persuasion/TakeAway`, `Safe : Open`, `Newspaper : Read`, `Stove : Making coffee`, `Swain : Look`, `Maeve : Persuasion`, `Coat : Disguise`, `Sewer : Graffiti/Workwear/Footprints/Signboard/Look`, `DeadBody : Check/Stealing`, `Case2IntCheck`, `Fabian : Sneak Out`, `Book : Decryption`, `Symbol : Decryption/Break`, `??? : Give Excuse`.

## 검토 후보(다음 단계에서 판단, 임시 보류)

- `Witness : Eavesdropping`(목격자 작업복 ●1): 사물함·소장에서도 작업복을 얻을 수 있어 보류.
- `Book/Symbol` 계열은 엔딩 분기라 실패가 곧 엔딩 의미 — 전진 대상 아님.

## SAN·상태 판정(전진 대상 아님)

`SAN : Check`, `SanCheck/Day_4_case1Health`, `Fabian : Swimming`.

## 시험

`Assets/Tests/EditMode/FailForwardTests.cs`: 기본 대가·성공 무대가·비핵심 불변·사용자 대가·잘못된 대가·비핵심 대가 로드 오류·마지막 칸 상한·Judge.json core 집합 4곳 고정·핵심 4곳 실패/대실패의 정확한 줄 순서(실패 줄→9001→성공 줄)·시간 +1·`sewerPicingSucc` 획득. 동치 골든(`DialogP12Judge`)은 core 4곳의 실패 행만 건너뛴다(성공 행·나머지 전부 그대로).
