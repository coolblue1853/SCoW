# 판정·전투 주사위 연출 전면 개편 (DICE-UX, DX)

사용자 지시(12-04): 판정·전투 주사위를 UI 창이 아니라 **캐릭터 머리 위에 d10 두 개(십의 자리+일의 자리)가 뜨는 형식**으로 바꾼다. 레퍼런스는 라이브러리 오브 루이나(Library of Ruina). 전투도 같은 방식. UI/UX·전투·주사위 쪽 전반을 손본다.

**주의: 라이브러리 오브 루이나 서술은 기억 기반이라 정확도가 낮다.** 아래 "루이나식"은 (a) 캐릭터 위에 주사위가 뜨고 (b) 굴러서 값이 정해지고 (c) 양쪽 값을 비교해 승패가 난다는 큰 틀만 가져온 것이다. 루이나의 세부(속도 주사위, 합 규칙, 연출 길이)는 확인하지 않았고 따라 하지 않는다. 구현 전에 사용자가 레퍼런스 영상을 한 번 확인하는 것을 권한다(Q-DX-1).

선행 문서: `GameplayGap.md` 2·3절(GP-1~10 구현 완료), `UxImprove.md` 1-8·1-10, `BattleFxProfile.md`, `ArtStyle.md`(320x180, 6배 격자), `LimbusReference.md`(같은 개발사, 연출 참고).

## 0. 결론 요약

1. 규칙(판정식·난수 소비·성공 단계)은 **한 줄도 바꾸지 않는다**. 바뀌는 것은 View 뿐이다. 굴림 결과는 기존 `SkillCheck.RollFaces`·`ResolveValueWithBonus` 가 먼저 정하고, 연출은 그 값으로 주사위를 **멈추는 쪽**이다(연출이 난수를 새로 쓰지 않는다).
2. 새 View `DiceOverhead`(월드 공간 스프라이트 2개 + 보너스/페널티 추가 십의 자리)를 만들어 `Rollet`(탐색)·`BattleRollet`(솔로)·`PartyBattleView`(파티) 셋이 공유한다.
3. 현 `RollChoicePanel`(행운·밀어붙이기 3줄 목록)은 주사위 옆 소형 프롬프트(`DiceChoiceChip`)로 대체한다. 확률 패널(GP-1)은 **굴리기 전에만** 머리 위 칩 + 하단 바 한 줄로 줄인다.
4. 전투는 공격자·방어자 머리 위에 각자 d100 이 뜨고 **성공 단계 비교**(`BattleEngine.ResolveContest`, `BattleEngine.cs:121`)로 승패를 보여준다. 한 행동 목표 1.5초, 빠른 판정 0.5초.
5. 옛 연출은 설정 `DiceStyle`(Overhead/Classic)로 되돌릴 수 있게 남긴다(시드 동치).
6. 그래픽은 만들지 않는다. 임시로 코드(사각 도형+글자)로 그리고 필요 목록만 `Docs/GraphicsNeeds.md` 에 쓴다.

## 1. 현행 실측

### 1-1. 탐색 판정 (`Assets/Script/Rollet/Rollet.cs`, 대사 캔버스 위 큰 액자 패널)

흐름: `SetRollet` → 패널 열림(`setUI`, 확률 `oddsText`·`Condition`·기능치) → E/클릭(`:93` `ActiveRollet`) → 0.5초 뒤 `ChangeRollet` 0.05초마다 눈 갱신(`:417~472`, 표시 6개: 일반·나쁨·좋음 x 십·일) → E/클릭 정지(`:103~108` `StopRollet`) → 0.5초 뒤 `GetIntResult`(`:477`, "Dice : n") → 0.5초 뒤 결과 문자열 → 행운·밀어붙이기 `RollChoicePanel`(`:513~572`) → 종료 E(`:98`). 빠른 판정(`FastRoll`)이면 굴림 0.3초 자동 정지·지연 0(`:422~440`).

문제:
| 번호 | 분류 | 내용 |
|---|---|---|
| 1 | 시선 이동 | 대사 중인 캐릭터(월드)에서 화면 중앙 큰 패널로 시선이 튄다. 판정이 "대사의 일부"가 아니라 "별도 미니게임 창"처럼 보인다 |
| 2 | 화면 가림 | 액자 패널이 화면 중앙 약 1/3~1/2 를 덮는다(`Docs/Review/GP2/gp2_choices.png`). 배경·인물 표정(판정 맥락)이 가려진다 |
| 3 | 긴장감 | 굴림 시작 0.5초 지연+정지 입력+결과 0.5초+0.5초로 2~3초를 쓰지만 연출 변화는 숫자 깜빡임뿐. 성공 단계별 색·흔들림·소리 차이가 약하다 |
| 4 | 정보 과다 | Condition·Probability·Bonus/Pen·기능치·보통/어려움/극단 %·Dice·Result 가 한 패널에 동시 표시 |
| 5 | 정보 부족 | 굴린 눈이 목표 숫자 **옆에서** 비교되지 않는다. 결과 "failure"의 거리(48 대 40)를 눈으로 비교할 도구 없음 |
| 6 | 선택지 | 행운·밀어붙이기 줄이 패널 하단 버튼 위에 겹쳐 글자가 어긋난다(GP2 스샷). 라벨이 영문 소문자 `1 luck -8 : success` |
| 7 | 겹침 | 확률 패널 왼쪽 위에 대사 UI 조각과 `Rhetoric : 40` 글자가 겹침(GP1 스샷) |

### 1-2. 솔로 전투 (`Assets/Script/Rollet/BattleRollet.cs`, 옛 손식)

- 플레이어 d100(`nomalRollet1/10Txt`) 과 적 d100(`enemyNomalRollet1/10Txt`) 을 한 패널에 같이 보인다. 흐름은 `ActiveRollet:247` → `ChangeRollet:260` → 정지(`:105~113`, 0.5초) → `GetIntResult:278`(플레이어) → `GetStringResult:291` → 적 결과 0.5초 → `GetFinalResult`. 문자열 비교·`FastRoll` 미연동·행운 미연동(`UxImprove` 1-10 ④).
- 문제: 매 행동 2~4초, 같은 큰 패널이 반복(피로), 대결 구도(누가 누구를)가 패널 안 글자로만 전달됨, 적 굴림이 자동이라 플레이어 개입이 없다.

### 1-3. 파티 전투 (`Assets/Script/Battle/Party/*`)

- 파비안(리더) 판정만 기존 룰렛을 거친다(`PartyBattleDirector.cs:316,555~559`, 주제 `PT_Fabian`, 취소 시 재호출). 동료·적은 Core 가 자동으로 굴려 **주사위가 전혀 안 보이고** 로그 줄(`Albert hits Hybrid for 15 (Success)`)과 팝업 `-15` 만 남는다.
- 재생은 `BattleEventPlayer.Play`(`:32`): `BattleCueBuilder.Build`(`Core/Ui/BattleCue.cs:99~120`)가 이벤트를 `Banner·Lunge·Hit·Popup·Bars·Down·Status·Text` 큐로 바꾸고 DOTween 시퀀스(`beat.timeScale = FastRoll ? 2.5 : 1`, `:40`)로 돌린다. 판정 값·성공 단계는 큐에 **없다**(로그 문장에만).
- View 는 uGUI 캔버스 위 칸 사각형(`PartyBattleView.cs` `SlotPos`, 초상화 칸 + HP/SAN 막대 + 의도 칩 `ATK >1`). 월드 좌표 캐릭터가 아니라 캔버스 칸이므로 "머리 위"는 칸 위 앵커로 구현한다(`Docs/Review/GP5/gp5_1280_menu.png`).
- 문제: ① 리더만 큰 룰렛 창, 나머지는 무연출 → 일관성 없음 ② 왜 맞았는지(공격 대 회피 값)를 로그를 읽어야 안다 ③ 로그가 화면 오른쪽 아래에 작게(글자 겹침) ④ 순서 바·메뉴·툴팁·의도 칩이 상단·하단에 분산.

## 2. 머리 위 d100 설계 (탐색·솔로·파티 공통 `DiceOverhead`)

### 2-1. 구성

| 요소 | 내용 | 크기·위치(320x180 격자, 6배 = 1920x1080) |
|---|---|---|
| 십의 자리 d10 | 면 0~9(표시 00,10,...,90) | 16x16 도트 스프라이트, 머리 위 `y +24px` 왼쪽 |
| 일의 자리 d10 | 면 0~9 | 16x16, 오른쪽, 두 주사위 간격 2px |
| 목표 칩 | `목표 55` 작은 글자 칩(위 `Hard 27 / Ext 11` 2번째 줄은 `ShowHints` 일 때) | 주사위 위 `y +10px`, 가로 폭 최대 40px |
| 결과 칩 | 정지 후 합계 + 단계 이름(Success 등), 결과 색 | 주사위 아래 `y -4px` |
| 보너스/페널티 | 추가 십의 자리 d10 (2-5) | 같은 줄 왼쪽에 최대 2개 추가 |

- 좌표 규칙: **가로는 대상 중심 x, 세로는 `Renderer.bounds.max.y` 위**. 화면 가장자리에서 6px 안쪽으로 클램프(주사위가 화면 밖으로 안 나가게).
- 구현은 월드 스프라이트(`SpriteRenderer`, 정렬 레이어 UiOverlay 위, 대사 캔버스 아래)로 한다. 이유: 도트 격자·카메라 흔들림·카메라 확대에 같이 움직여 "머리 위에 뜬" 느낌이 산다. 파티 전투는 uGUI 칸이므로 같은 스프라이트를 `RectTransform` 앵커로 얹는 어댑터(`DiceAnchor`)로 같은 View 를 재사용한다(2-9).

### 2-2. 등장 위치

| 상황 | 앵커 | 비고 |
|---|---|---|
| 탐색 판정(대사 중) | 판정을 **하는 쪽 캐릭터**(보통 파비안, 도움 동료는 2-5) 월드 오브젝트 위. 초상화만 있는 장면(월드 캐릭터 없음)은 **대사창 초상화 위** | 앵커 오브젝트를 못 찾으면 화면 상단 1/3 중앙 폴백 |
| SAN 판정 | 파비안 머리 위, 팔레트는 보라 | 기존 `sanRollet` 대체 |
| 솔로 전투 | 플레이어 d100 은 파비안 위, 적 d100 은 적 위(2-1 규칙) | 3절 |
| 파티 전투 | 행위자·방어자 칸 위(칸 위 의도 칩과 겹치면 3-3 규칙) | 3절 |

- 대사 연출과의 관계: 판정 직전 대사 텍스트가 끝나는 지점에서 `DataBaseManager.isDirecting`(기존 `Rollet.cs:90` 의 정지 플래그)로 입력을 잠그고, 대사창은 **그대로 유지**(내리지 않음). 주사위는 대사창 위 월드 쪽에 떠서 대사 문장이 가려지지 않는다. 대사창 최상단이 화면 y 의 약 1/3 이므로 주사위 y 는 그 위(화면 상단 쪽)로 제한(2-1 클램프에 `minY = dialogueTop + 12px`).

### 2-3. 굴림 타이밍 (자동 기본, 입력 정지는 선택)

현행은 "E 로 굴림 시작 → E 로 정지"로 사용자 입력이 두 번 필요하다. 장르 관례(루이나·BG3·디스코)는 **굴림이 자동 시작**이다.

| 모드 | 설정 | 흐름 | 시간 |
|---|---|---|---|
| 기본(자동) | `DiceStyle=Overhead`, `FastRoll=OFF` | 등장 0.15초 → 굴림(눈 0.05초 갱신) 0.5초 → 정지 순서 십→일 0.12초 간격 → 결과 칩 0.25초 → 대기 0.4초 | 약 1.5초 |
| 입력 정지 | 설정 `DiceHold`(신규, 기본 OFF) | 등장 → 굴림 지속 → E/클릭/A 로 정지 → 결과 | 사용자 결정 |
| 빠른 판정 | `FastRoll=ON`(기존 설정 재사용) | 굴림 0.2초 → 두 주사위 동시 정지 → 결과 칩 0.1초 | 약 0.5초 |
| 스킵 | 어떤 모드든 굴림 중 `Shift`/우클릭/RT(`UxImprove` UX-B4 와 동일 매핑) | 즉시 정지, 연출 0.15초 | |

- 대성공(`CriticalSuccess`)·대실패(`Fumble`)는 빠른 판정에서도 0.3초 정지 컷을 **유지**(GP 2-5 규칙 유지). 단 `ReduceFlash=ON` 이면 정지 컷의 화면 번쩍임은 생략(색·글자만).
- 난수 소비: 현행은 `ChangeRollet` 가 0.05초마다 `UnityRng` 로 `RollFaces` 를 굴리고(`Rollet.cs:456,460`), 정지한 순간의 값이 결과가 된다. 이 소비 방식(횟수·순서)을 **DX-7 까지 그대로 둔다**(시드 동치·테스트 유지). 새 주사위는 그 값을 표시만 한다.
- 소비 방식을 "정지 시점에 한 번만 굴림, 굴러가는 눈은 연출 전용 난수"로 바꾸면 더 깔끔하지만 골든이 바뀌므로 별도 단계 DX-8 에서 골든을 재생성하고 Q-DX-5 로 사용자 확인 후에만 한다(임시 가정: 안 바꿈).

### 2-4. 목표치 표시

- 머리 위 작은 칩(2-1)이 기본. 정보량은 둘로 나눈다.
  - 기본 줄(항상): `기능명 목표 n`(예 `설득 40`).
  - 힌트 줄(`ShowHints` ON 일 때만, 굴리기 전): `어려움 20 / 극단 8` 와 `n%`.
- 하단 바(HintBar 위 한 줄): 컨디션·보정 요약 칩만(`컨디션 좋음  보너스 +1  운 55`). 확률 `n%`(GP-1) 도 이쪽으로 옮겨 머리 위가 비좁아지지 않게 한다(2-8).
- 정지 후 결과 칩과 목표 칩이 **같은 색 눈금**(결과 <= 목표면 초록 계열, 초과면 붉은 계열)으로 이어진다. 비교 거리(예 +8)는 결과 칩에 `(+8)` 로 작게 표시해 1-1 문제 5 를 해결한다.

### 2-5. 성공 단계 연출

단계는 현재 `SuccessLevel`(Fumble/Failure/Success/CriticalSuccess)이 4단계뿐이고 보통·어려움·극단은 `RollOdds` 임계(`HardDivisor=2`, `ExtremeDivisor=5`, `RollOdds.cs:9~10`)로만 표시용으로 있다. 연출은 **표시 전용 `RollTier`** 를 Core 에 둔다(규칙 enum 은 건드리지 않는다).

```
public enum RollTier { Fumble, Failure, Regular, Hard, Extreme, Critical }
public static RollTier TierOf(int value, int target, SuccessLevel level)   // Value <= target/5 -> Extreme, <= target/2 -> Hard, 대성공/대실패는 level 우선
```

| 단계 | 색(임시, 팔레트 램프는 `ArtStyle.md`) | 주사위 연출 | 화면 연출 | 소리 |
|---|---|---|---|---|
| 대실패 | 암적색 | 주사위 금 가고 어두워짐, 가로 흔들림 4px x 0.25초 | 화면 흔들림 약, 붉은 비네트 0.3초 | 낮은 깨짐음 |
| 실패 | 회색~탁한 붉은 | 주사위 흐려짐(알파 0.6), 아래로 1px | 없음 | 기존 `PenLine` |
| 보통 성공 | 흰색~연한 초록 | 작게 튕김 1회 | 없음 | 기존 |
| 어려움 | 노란 테두리 | 튕김 2회 | 칩 반짝 1회 | 기존+고음 |
| 극단 | 주황 테두리+작은 파티클 | 튕김 2회+위로 2px | 칩 확대 1.2배 | 기존+고음 2단 |
| 대성공 | 금색, 1~00 결과 | 금색 번쩍, 정지 컷 0.3초 | 카메라 확대 1.03배 0.3초(`ReduceFlash` 시 생략) | 종소리 |

- `ReduceFlash=ON`: 번쩍임·화면 흔들림·카메라 줌·파티클을 끄고, 색 변화와 칩 글자만 쓴다. 색만으로 단계를 구분하지 않도록 칩에 단계 글자(`Hard`)도 항상 쓴다(색각 대응).
- 대성공/대실패는 `ReduceFlash` 에서도 정지 컷 0.3초는 유지(글자만 표시).

### 2-6. 보너스·페널티·도움 주사위

7판: 보너스 다이스=십의 자리를 추가로 굴려 **낮은 쪽**을 쓴다, 페널티=**높은 쪽**. 현행 데이터는 `DiceFaces`(일반·Bad·Good 십/일, `SkillCheck.cs:9`)와 도움 `assistTens`(`:144`).

- 십의 자리 d10 이 하나 더 떠서 총 `1 + 추가` 개의 십의 자리 + 일의 자리 1개를 가로로 나열한다. 같은 굴림에서 일의 자리는 공유(현행 규칙과 동일).
- 정지 후 **채택된 십의 자리**에 테두리와 밝은 색, **버려진 십의 자리**는 알파 0.35 로 흐려지고 위로 3px 떠오른 뒤 0.3초 후 사라진다. 보너스=초록 화살표 칩 `v`, 페널티=붉은 칩 `^`(낮은 쪽/높은 쪽을 의미).
- 최대 개수: 보너스·페널티 합계 -2~+2 클램프(`GameplayGap.md` 2-6, `Party.md` 3-1)이므로 십의 자리 최대 3개. 폭은 3x16+2x2=52px, 머리 위 폭 한계 내.
- 도움 다이스(동료 보조): 동료 머리 위에 **작은 d10 하나**(12x12)가 따로 떠서 십의 자리를 굴리고, 정지 후 파비안 쪽 십의 자리 줄로 0.2초 날아가 합류한다(현 `AssistChipsView` 대체). 선택 사항 DX-7, 기본은 파비안 머리 위에 같은 줄로 합류만.
- 원인 칩(컨디션·도움·상황)은 하단 바로(2-4). 머리 위에는 개수만.

### 2-7. 행운 소모·밀어붙이기를 주사위 옆 프롬프트로

현 `RollChoicePanel`(`Rollet/RollChoicePanel.cs:69` `Show(count, choices, labels, enabled, onPick)`)는 하단 3줄 목록. 대체:

| 요소 | 내용 |
|---|---|
| `DiceChoiceChip` | 결과 칩 오른쪽(오른쪽 공간 없으면 아래)에 칩 최대 3개 가로 배치: `[1 운 -8]` `[2 밀어붙이기]` `[3 받아들이기]` |
| 칩 내용 | 운 칩은 `운 -8 → 성공`, 부족 시 회색 + `운 부족(55<...)`. 밀어붙이기 칩은 대가 **먼저** 표시: `밀기 (실패 시 SAN -5~15)` |
| 표시 시점 | 결과 칩이 확정된 0.25초 뒤, 선택 가능 항목이 하나도 없으면 칩 자체를 띄우지 않고 바로 결과 확정 |
| 입력 | 키보드 `1/2/3` 직접 또는 `A/D`(왼쪽·오른쪽) 이동 + `E`, 마우스 클릭·호버 하이라이트, 패드 십자키 좌우 + A, B(= 받아들이기). `RollChoicePanel.RowView` 의 호버/클릭 로직 재사용 |
| 선택 시 연출 | 운: 주사위 눈이 숫자만큼 **카운트다운**(0.4초 이내)으로 목표 이하로 내려간 뒤 단계 재평가. 밀어붙이기: 주사위가 다시 굴러(`FastRoll` 약 1.5배 속도) 새 값, 이전 값은 `+` 취소선 칩으로 남는다 |
| 가림 | 칩 높이 12px. 대사창 위쪽 공간, 화면 최상단 클램프 |

- 규칙은 `SkillCheck.LuckNeeded/SpendLuck`(`SkillCheck.cs:301,332`, `RollKind`, `afterPush`)를 그대로 호출한다. 이 칩은 표시·입력만.
- `RollChoicePanel` 은 `DiceStyle=Classic` 용으로 남기고 삭제하지 않는다.

### 2-8. 확률 정보(GP-1 패널)의 이동

| 현행(`Rollet.cs:258~311`, `oddsText`) | 이동 후 |
|---|---|
| `Probability : Very Hard (n%)` + Bonus/Pen 줄 | **하단 바 한 줄**(굴리기 전·굴리는 중만): `성공 n%  어려움 n%  극단 n%  보너스 +1`. `ShowHints` OFF 면 숨김(Q-UX2 가정 유지) |
| `Condition : Nomal` | 하단 바 칩(컨디션 5단계는 한글 새 I2 키) |
| `Dice : n`, `Result : …` | 머리 위 결과 칩이 대체. 패널 제거 |

- 확률 숫자를 굴림 **전**에만 보이고 굴림 시작 시 흐려진다(긴장감: 눈이 굴러갈 때는 주사위만 본다). 결과 후 다시 나타나지 않는다.
- `RollOdds.Compute`(최대 10^6 계산, 캐시 `oddsCache`)는 그대로. 위치만 바뀐다.

### 2-9. 입력 3경로 (마우스·키보드·패드)

| 동작 | 마우스 | 키보드 | 패드 |
|---|---|---|---|
| 굴림 시작(`DiceHold` ON 일 때만) | 클릭 | E | A |
| 정지 | 클릭 | E | A |
| 스킵(즉시 정지) | 우클릭 | Shift | RT |
| 칩 선택 | 칩 클릭 | 1/2/3 또는 A/D+E | 십자키 좌우+A |
| 받아들이기(취소) | 칩 3 클릭 | 3 또는 Esc | B |
| 확률 힌트 토글(굴리기 전) | 힌트 칩 클릭 | H | Y |

- `GameInput.LastDevice`(`UxImprove` UX-1)에 따라 `HintBar` 가 해당 기기 키 안내를 하단에 표시한다. 새 Input 액션을 만들지 않고 기존 `InteractDown`·`AdvanceDown`·`CancelDown` 을 재사용(레거시 `Input.*` 금지, `.claude/rules/csharp.md`).
- 패드 포커스: 칩 3개는 `FocusScope`(UX-1) 에 등록, 기본 포커스는 "받아들이기"(실수 방지)가 아니라 **성공 가능한 첫 칩**(운 칩이 활성이면 운 칩). Q-DX-4.
- UiStack: 칩 표시 중 설정 창을 열면 칩은 잠시 숨고(`UiGate`), 닫으면 복귀. Esc 한 번은 한 겹만 닫는다(`UxImprove` 4-6).

### 2-10. 클래스·메서드 시그니처(요약, 구현은 builder)

```
// Assets/Script/Core/Ui/DiceView 순수 C#
public enum RollTier { Fumble, Failure, Regular, Hard, Extreme, Critical }
public static class RollTierRules { public static RollTier TierOf(int value, int target, SuccessLevel level); }
public readonly struct DiceShow { int[] Tens; int Unit; int ChosenTensIndex; int Value; int Target; RollTier Tier; int Distance; }
public static class DiceShowBuilder { public static DiceShow From(DiceFaces f, Condition c, int target, int assist, int[] assistTens); }  // 기존 ResolveValueWithBonus 와 같은 선택 규칙

// Assets/Script/UI/Dice/ (View)
public sealed class DiceOverhead : MonoBehaviour {
    public IEnumerator Play(DiceShow show, DiceAnchor anchor, DiceTiming t);   // 굴림~정지~결과
    public void Dismiss();
}
public sealed class DiceAnchor { Transform World; RectTransform Ui; Vector2 Offset; public Vector3 Resolve(Camera cam); }
public sealed class DiceChoiceChip : MonoBehaviour { public void Show(DiceChoiceSet set, Action<Choice> onPick); }  // RollChoicePanel.Choice 재사용
public sealed class DiceTiming { float Appear, Roll, Settle, Hold; static DiceTiming For(bool fast, bool hold, bool critical); }
```

## 3. 전투 적용

### 3-1. 루이나식 "합"을 쓰지 않는 이유와 CoC 매핑

루이나는 속도 주사위 대 속도 주사위를 굴려 겹치는 "합"으로 진행하고 높은 쪽이 이기는 구조로 **기억**한다(정확도 낮음). SCoW 는 CoC 7판이므로 합 규칙은 가져오지 않는다. 대결 구도만 가져온다.

| CoC 규칙 | 판정 | 연출 |
|---|---|---|
| 공격 대 회피(대립 판정) | 공격자 d100, 방어자 d100 각각 성공 단계 → `ResolveContest(kind, attackerLevel, defenderLevel)` | 두 머리 위에 d100 동시 등장, **같은 박자**로 굴러 순서(공격자 먼저→방어자) 정지 |
| 반격(Fighting Back) | 방어자가 `버티기` 태세면 반격 성공 시 상대에게 피해 | 방어자 칩에 `반격` 아이콘, 승패 뒤 반격 피해 팝업 |
| 사격 | 일반 기능 판정(대립 없음) | 공격자 위 d100 한 개 + 목표 칩 + 거리 보정 칩 |
| 도주 | 대립(`ContestKind.RunAway`, `BattleFieldActions.cs:663`) | 파비안 위 d100 대 적 위 d100 |
| 적의 공격(플레이어가 방어) | 대립 | 적 위 d100 대 방어자 위 d100 |

- 결과 비교는 성공 단계 서열(현행 `ResolveContest` 가 정한 규칙을 그대로 호출). View 는 **단계 칩 두 개를 나란히** 보이고 승자 쪽 칩에 테두리, 패자 쪽은 흐려진다. 동률 규칙은 `ResolveContest` 결과를 따른다(View 가 비교하지 않는다).

### 3-2. 한 행동 연출 시간 목표

| 단계 | 기본 | 빠른 판정(`FastRoll`) |
|---|---|---|
| 의도 배너·돌진 시작 | 0.2초 | 0.1초 |
| d100 등장+굴림 | 0.45초 | 0.15초 |
| 순차 정지(공격자→방어자) | 0.25초 | 동시 0.05초 |
| 승패 칩 표시 | 0.3초 | 0.1초 |
| 타격 `Lunge/Hit`+피해 팝업 | 0.3초 | 0.1초(`beat.timeScale` 2.5 이미 있음) |
| **합계 목표** | **약 1.5초 이내** | **약 0.5초** |

- 대성공·대실패 한정 +0.3초(정지 컷). 동료·적 행동은 플레이어 행동보다 10% 짧게(관전 시간 단축).
- 파티원 3명+적 3명 전투 한 라운드가 약 6~8행동이므로 기본 설정에서 한 라운드 약 10초. 사용자가 "5턴 전투 1분 이내"를 느끼도록 `FastRoll` 이 자동 전투 가속(`UxImprove` F-5)과 묶인다.
- 큐 변경: `BattleCue`(`Core/Ui/BattleCue.cs`)에 `BattleCueKind.Dice`(공격자·방어자 `DiceShow` 쌍, `Parallel` 가능)를 추가하고 `BattleCueBuilder.Build` 가 순서 규칙(Banner→Dice→Lunge→Hit→Popup)을 정한다. `BattleEventPlayer.AddCue`(`:74`)에 `case Dice` 추가. 큐 순서는 순수 C# 테스트로 검증한다(`BattleCue` 는 이미 View 와 분리돼 있음).
- 큐가 `DiceShow` 를 만들려면 **Core 이벤트가 굴림 값(Value·Target·Level)을 실어야** 한다. `BattleEvent` 에 `ActorRoll`/`TargetRoll`(`RollResult`) 필드를 **추가**한다(기존 필드 불변, 골든은 문자열 로그라 영향 없음, 단 `BattleCue.ToString` 골든이 있으면 재생성 점검).

### 3-3. 3칸 대열·의도 표시와 겹치지 않는 배치

현 View: 칸(초상화·HP/SAN 막대) y 약 190~385, 칸 위에 의도 칩(`ATK >1`, 칸 위 y~160~190), 팝업 `-15` 가 칸 위 150px(`PartyBattleView.cs:421`), 순서 바 y~20~65, `Choose a target` 문구 y~92.

| 영역(1280x720 기준) | 사용처 |
|---|---|
| y 0~70 | 순서 바(현행) |
| y 70~130 | 프롬프트 한 줄(`Choose a target`)(현행) |
| **y 130~190** | **d100 + 목표/결과 칩 전용 띠**(신규, 칸 바로 위, 의도 칩 위쪽) |
| y 160~190 | 의도 칩(현행) — **적 칸에서는 의도 칩을 d100 띠 아래로 20px 내려** 겹침 회피, 아군 칸은 의도 칩 없음이라 그대로 |
| y 190~385 | 초상화 칸 |
| 피해 팝업 | 현행 칸 위 150px 에서 **d100 띠 위 y 100~130 으로 올린다**(굴림 중 가림 방지), 굴림 끝난 뒤에만 표시 |

- 공격자 칸 위 d100 은 칸 중심 x, 방어자 칸 위 d100 도 같다. 두 칸이 인접(예 앞 칸 아군 대 앞 칸 적)이어도 칸 폭 약 150px 안에서 d100 폭이 52px 이내이므로 겹치지 않는다.
- 해상도 대응: 위치는 `Canvas` 기준 비율(칸 `RectTransform` 앵커 상대 +y), 폰트·주사위는 `CanvasScaler`(Scale With Screen Size, 기준 1280x720)로 같이 확대. 2560x1440 에서도 같은 배치(`Docs/Review/GP5/gp5_2560_round.png` 기준 확인).
- 대상 선택 중(커서)에는 d100 띠를 숨기고 의도 칩만 보인다(선택 UI 가림 방지).

### 3-4. 솔로 전투 통합

- `GameplayGap.md` 3-9: 솔로를 1인 파티 View 로 통합하는 것은 GP-5 이후 별도. DX 에서는 **`BattleRollet` 의 큰 패널을 `DiceOverhead` 로 먼저 교체**한다(DX-5). 적 d100 과 플레이어 d100 이 각각 머리 위에 뜬다. 문자열 비교 `ToLegacyString`(`BattleRollet.cs:295`)은 `SuccessLevel` 직접 비교로 바꾼다(`UxImprove` 4-6 함정).
- `FastRoll` 미연동(1-2)을 연동한다.

## 4. 기타 전투·판정 UI/UX 개선 목록 (P0~P2)

관례 대비: 다키스트 던전(DD, 슬롯 위 정보·판정 문구), 루이나(Ruina, 책장 UI·합 결과), BG3(주사위 굴림 오버레이·로그 상시). 기억 기반이라 세부는 낮은 정확도.

| 번호 | 항목 | 현행 | 관례 대비 | 개선 | 우선 | 규모 |
|---|---|---|---|---|---|---|
| DX-U1 | 피해 숫자 | 칸 위 붉은 `-15` 한 종류(`PartyBattleView.cs:421`) | DD: 크기·색이 치명/일반 구분, BG3: 흰/노란 | 성공 단계별 색·크기(보통 흰 36, 어려움 노랑 40, 극단 주황 44, 대성공 금 52+흔들림), 힐 초록, SAN 보라. DamageNumbersPro 이미 보유(`AssetPlan`) 적용 검토 | P0 | S |
| DX-U2 | 턴 전환 | 순서 바 NOW 강조만 | DD: 행위자 확대, 루이나: 속도 순서 표시 | 행위자 칸 위로 4px 들썩임+테두리, 바 이동 0.2초 트윈, 적 턴은 화면 가장자리 어두워짐 한 단계 | P1 | S |
| DX-U3 | 카메라 | 정적(전투 칸 고정) | DD: 공격 시 줌·밀기, 루이나: 대결 시 클로즈업 | 대성공 줌 1.03배(`ReduceFlash` 끔), 피격 시 카메라 흔들림 2px 0.1초. 클로즈업 줌은 하지 않음(320x180 격자 깨짐 방지) | P2 | M |
| DX-U4 | 로그 | 오른쪽 아래 작은 글씨 6줄(`PartyBattleView.cs:130`, 글자 겹침, GP5 스샷) | BG3: 상시 로그+스크롤, DD: 하단 한 줄 | 마지막 1줄만 하단 바 위 표시 + `L` 키/패드 Y 로 최근 20줄 패널(굴림 값 `55 대 31` 포함). 글자 겹침 수정 | P0 | M |
| DX-U5 | 툴팁 | 칸·메뉴 포커스 시 `TooltipView`(GP5·GP6 스샷) | BG3: 호버 정보 풍부 | d100 칩에도 툴팁(`목표 55 = 기능 55`, 보너스 내역). 칸 툴팁에 `전투 예상 성공률`(기존 `PreviewAttack`) 항목 추가 | P1 | S |
| DX-U6 | 행동 메뉴 위치 | 왼쪽 아래(40,40, 340x46 행)(`PartyBattleView.cs:139`) | DD: 하단 중앙 아이콘 줄, 루이나: 하단 | 4묶음 아이콘 줄(GP-6 십자 레이아웃)로 하단 중앙. 지금은 목록, 아이콘은 `GraphicsNeeds`(ART-2) | P1 | M |
| DX-U7 | 해상도 대응 | 1280x720·2560x1440 정상(GP5) | BG3: 울트라와이드 앵커 | 16:9 외(21:9, 4:3)에서 d100 띠·칩이 화면 밖으로 안 나가게 클램프 테스트, 프로브로 3개 비율 스샷 | P1 | S |
| DX-U8 | 적 d100 공개 시점 | 적 행동 자동 | 루이나: 상대 주사위 공개 | 적 굴림을 **플레이어 행동 결과와 동일 규칙으로** 보임. 숨기는 옵션(`ShowEnemyRoll`)은 난이도 설정, 기본 공개 | P1 | S |
| DX-U9 | 판정 사전 정보 | 확률 문구(탐색) / 전투 예상 성공률(`PreviewAttack`) | BG3: 클릭 전 확률 표시 | 하단 바 한 줄(2-8)과 일치. 전투 대상 포커스 시도 같은 줄 | P1 | S |
| DX-U10 | 소리 | `PlayDice/EndDice/PenLine` | BG3: 주사위 구르는 소리·단계별 | 단계별 3종(일반/강/대성공·대실패 깨짐). 오디오 에셋은 사용자 검토(Master Audio 불채택, `AssetPlan`) | P2 | M |
| DX-U11 | 사망·패배 | 원인 안내 있음(UX-A6) | 루이나: 패배 컷 | 마지막 판정 d100 을 사망 화면에 한 장 정지 컷으로(`DiceShow` 재사용). 미정, 후순위 | P2 | S |
| DX-U12 | 진행 막힘 | 룰렛 취소 시 재호출(`PartyBattleDirector.cs:555`) | - | 칩 `취소(B)` 가 의미하는 바를 "받아들이기"로 통일, Esc 이중 열림 방지(UiStack) | P0 | S |

## 5. 그래픽

필요 목록은 `Docs/GraphicsNeeds.md` "판정·전투 주사위(DX)" 절에 쓴다. **생성 금지**(PixelLab·도구 호출 안 함, 금요일 픽셀렙 세션 전달). 임시: 코드로 그린다 — 16x16 흰 사각(`Sprite.Create` 단색 텍스처, `FilterMode.Point`) + TMP/레거시 `Text` 숫자, 단계는 `SpriteRenderer.color` 틴트, 금 가는 연출은 사각 2~3개 조각으로 대체. 이 임시 구현은 `Resources/Dice/` 에 스프라이트 슬롯을 두고, 비어 있으면 코드 그리기 폴백(`LimbSpriteSets.asset` 의 "비면 기존+틴트" 방식과 동일 규약).

## 6. 구현 단계 DX-0~

공통: 난수 소비(`UnityRng.Next`) 호출 순서·횟수는 **DX-8 전까지 불변**. 단계마다 `unity-verify`, EditMode, 플레이 스샷 전후(1280x720·2560x1440).

| 단계 | 내용 | 바꾸는 파일 | Core 순수 계산·테스트 | 검증 |
|---|---|---|---|---|
| DX-0 | 설정 `DiceStyle`(Overhead/Classic)·`DiceHold` 추가, 기본 Overhead(탐색)/Classic(전투는 DX-5 전까지) | `Core/Save/SettingsData.cs`(필드 추가만, 키 불변), `UI/SettingsView.cs`(`:155~168` 부근 토글 추가), I2 신규 키(추가만) | 설정 직렬화 테스트(구세이브 로드 시 기본값) | 구세이브 로드 후 설정 화면 스샷 |
| DX-1 | `RollTier`·`DiceShow` 순수 계산 | `Core/Ui/DiceShow.cs`(신규), `Tests/EditMode/DiceShowTests.cs` | `TierOf` 경계(target 55: 55 보통, 27 어려움, 11 극단, 1·대성공/100·대실패 우선), 보너스/페널티 채택 인덱스가 `ResolveValueWithBonus` 와 일치(전수 10^4 눈 x 보정) | EditMode 통과 |
| DX-2 | `DiceOverhead`·`DiceAnchor` View(코드 그리기), 탐색 `Rollet` 연동. 표시 값은 기존 `ChangeRollet` 소비 그대로 | `UI/Dice/DiceOverhead.cs`·`DiceAnchor.cs`(신규), `Rollet/Rollet.cs`(`:93~110`, `:417~486` 표시 호출 분기, `DiceStyle` 로 옛 패널 병행) | 없음 | 대사 중 판정 스샷 전후, `FastRoll` 0.5초 측정, 시드 고정 판정 결과 동치 |
| DX-3 | 성공 단계 연출·`ReduceFlash` 반영·소리 호출점 | `DiceOverhead.cs`, `Rollet.cs`(`GetStringResult` 이후) | 단계별 시간·색 테이블 | 6단계 스샷 모음, `ReduceFlash` ON 번쩍임 없음 |
| DX-4 | `DiceChoiceChip`, 확률 하단 바 이동, `RollChoicePanel` Classic 전용으로 | `UI/Dice/DiceChoiceChip.cs`, `Rollet/RollChoicePanel.cs`(재사용 부분 추출만), `Rollet.cs`(`:513~572`, `:258~311`) | 선택 가능 여부는 기존 `LuckNeeded`·`SpendLuck`(변경 없음) | 운·밀기·받아들이기 3경로 스샷, 패드 입력 프로브 |
| DX-5 | 솔로 전투 `BattleRollet` → `DiceOverhead`(플레이어·적 d100) | `Rollet/BattleRollet.cs`(`:247~296`), `Battle/BattleManager.cs`(필요한 호출만) | `ToLegacyString` 비교를 `SuccessLevel` 로 | 솔로 전투 1회 스샷, 결과 동치 |
| DX-6 | 파티 전투: `BattleCueKind.Dice`, `BattleEvent` 에 굴림 필드 추가, 칸 위 d100 띠 | `Core/Rules/BattleField*.cs`(이벤트에 값 실어주기, 규칙 불변), `Core/Ui/BattleCue.cs`, `Battle/Party/BattleEventPlayer.cs:74`, `PartyBattleView.cs` | 큐 순서 테스트, 이벤트 값이 로그 문장과 일치, 기존 골든 `PartyBattlePT2.golden.txt` 유지 | 3v3 라운드 스샷(`gp5_2560_round` 대응), 한 행동 시간 측정 1.5초·0.5초 |
| DX-7 | 도움 주사위 날아가기·대성공 카메라·피해 숫자 등급(DX-U1)·로그(DX-U4)·메뉴 위치(DX-U6) | `AssistChipsView`, `PartyBattleView*`, `BattleEventPlayer` | - | 스샷 전후 |
| DX-8 | (선택) 굴림 난수 정지 시점 1회 소비로 변경 | `Rollet.cs`, `BattleRollet.cs`, `Core` 골든 재생성 | 시드 동치 골든 재생성(`PT2` 처럼) | Q-DX-5 승인 후에만 |
| DX-9 | 해상도 대응·툴팁(DX-U5, U7)·소리 3종(DX-U10) | 각 View, 사용자 검토 | - | 21:9·4:3 스샷 |

- **세이브**: 새 설정 필드만 추가(`SettingsData`, ES3 키 불변). 판정 중 상태는 저장하지 않는다.
- **I2**: 새 문구(`목표`, `보통/어려움/극단`, `운`, `밀어붙이기`, `받아들이기`, `반격`)는 새 키로 추가만. 기존 `Nomal` 등 옛 키는 이름 불변.
- **옛 연출 되돌리기**: `DiceStyle=Classic` 이면 `Rollet.cs`·`BattleRollet.cs` 의 옛 패널·`RollChoicePanel` 경로를 그대로 쓴다. 옛 코드는 DX-9 까지 삭제하지 않는다.
- **위험**: ① `Rollet.cs`·`BattleRollet.cs`·`BattleManager.cs` 중 비 UTF-8(`ImproveAudit.md` D-2)이 남아 있으면 Edit 거부 → 인코딩 변환 커밋을 먼저 분리 ② `BattleFxProfile.md` F 단계가 `RetrunRolletResult` 를 건드리므로 **같은 파일 직렬**(F 단계 후 DX-5) ③ 현재 작업 트리에 미커밋 전투 파일(`BattleFieldChoices.cs`·`BattleItems.cs` 등)이 있다 → 커밋 정리 후 DX-6 시작 ④ 눈 갱신 때마다 `UnityRng` 소비(`Rollet.cs:456,460`)는 월드 연출 프레임률에 영향받는다 — 시드 재현 테스트는 연출 없이 Core 직접 호출로 한다.

## 7. 검증 시나리오(프로브)

1. 탐색: 대사 중 판정 → 머리 위 주사위 등장, 대사창 가림 없음(스샷). `FastRoll` ON 에서 시작~확정 0.5초 이내(Time 로그).
2. 6단계 각각 강제 값(디버그 훅으로 `DiceFaces` 주입)으로 스샷. `ReduceFlash` ON 에서 번쩍임·줌 없음.
3. 보너스 1/페널티 1/도움 1: 십의 자리 2개 이상 표시, 채택·버려진 주사위 구분 스샷.
4. 칩: 운 가능/부족/밀기 후 재굴림, 3경로(마우스·`1/2/3`·패드) 입력 프로브, 각각 결과가 기존 `SpendLuck` 값과 일치.
5. 전투: 3v3 파티 한 라운드를 1280x720·2560x1440·21:9 로 스샷, 의도 칩·팝업·d100 띠 겹침 없음, 행동당 시간 측정.
6. 시드 동치: 같은 시드로 `DiceStyle` Classic/Overhead 각각 같은 `RollResult`(DX-8 전).
7. 구세이브: 기존 세이브 로드 후 `DiceStyle` 기본값·판정 정상.

## 8. 미결 (임시 가정, 장르 관례 추천대로)

| 번호 | 질문 | 임시 가정 |
|---|---|---|
| Q-DX-1 | 루이나식 연출의 어느 부분을 따를지(대결 클로즈업·주사위 크기·길이) | 대결 구도(두 머리 위 주사위 비교)만 따름. 사용자가 영상/스샷 레퍼런스를 줄 때까지 이 문서 수치(1.5초·0.5초·16x16)로 진행 |
| Q-DX-2 | 굴림 자동 시작 vs 입력 정지 | 자동 시작(기본), 입력 정지는 설정 `DiceHold`(기본 OFF) |
| Q-DX-3 | 동료·적 굴림도 모두 d100 을 띄울지 | 모두 띄움(기본), 빠른 판정에서는 동시 정지 0.15초 |
| Q-DX-4 | 칩 패드 기본 포커스 | 성공 가능한 첫 칩, 없으면 받아들이기 |
| Q-DX-5 | 굴림 난수를 정지 시점 1회로 바꿔 골든을 재생성할지(DX-8) | 바꾸지 않음(DX-8 보류) |
| Q-DX-6 | 솔로 전투를 이번에 `DiceOverhead` 로 교체할지 vs 파티 View 통합까지 기다릴지 | 먼저 교체(DX-5), 통합은 GP-5 이후 그대로 |
| Q-DX-7 | 확률 `n%` 를 굴림 중 숨길지 | 굴리기 시작 시 숨김(긴장감), 결과 후 재표시 안 함 |
| Q-DX-8 | 적 굴림 숨기는 옵션(`ShowEnemyRoll`) | 기본 공개, 난이도 설정으로 끌 수 있게 |
