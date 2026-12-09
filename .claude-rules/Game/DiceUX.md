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

## 3A. 전투 무대 통합 (12-04 사용자 결정, 3-3·3-4·DX-U3·DX-6 을 이 절이 덮어쓴다)

사용자 지시(12-04): "선택창은 상관없는데, 싸우는 뷰는 그런 역동적인 화면, 즉 림버스 컴퍼니의 전투 화면 정도로 뷰를 하고, 나머지 UI 를 입힌다." 앞선 지시: 전투 뷰는 사용자가 라이브러리 오브 루이나·림버스 뷰로 이미 만들어 뒀다(= 원래 전투 화면). 0b89560 에서 솔로를 원래 화면으로 되돌렸다.

### 3A-1. 원칙

1. **싸우는 무대 = 원래 전투 화면.** 솔로·파티 모든 전투가 같은 월드 무대(캐릭터 스프라이트가 직접 맞붙고 카메라가 줌·회전하는 화면)를 기반으로 쓴다.
2. 그 위에 **오버레이로만** 얹는다: 행동 4묶음 메뉴, 대상 선택, 적 의도, 순서 바, 상태이상·SAN 칩, 툴팁, 머리 위 d100. 무대는 선택 UI 를 모른다.
3. Core `BattleField`(규칙)는 그대로. 이벤트 -> 연출 변환만 새로 둔다. `PartyBattleView` 패널(단색 사각형 칸)은 단계적으로 걷어 낸다.
4. 솔로 전투는 지금 그대로(원래 화면). 솔로에 `DiceOverhead` 를 얹는 DX-5 만 남는다.
5. 3-3 의 "d100 띠(칸 위 y 130~190)" 는 패널 기준이라 폐기. 앵커는 무대 액터 머리 위(`DiceAnchor.World`)로 바뀐다.
6. DX-U3 "클로즈업 줌 안 함" 은 폐기. 원래 화면이 이미 줌 11~14.5·회전을 쓴다(`BattleCameraMove`). 320x180 격자 제약은 이 무대에 적용하지 않는다(스샷 `Docs/Review/FullPlaytest_1201/solo_target_pad.png` 는 비격자 해상도).

### 3A-2. 원래 화면 실측 (grep·스샷 12-04)

| 항목 | 실측 |
|---|---|
| 구성 | 월드 스프라이트 무대. 왼쪽 약 1/4 지점에 파비안(`BattleManager.player`, `playerRender`), 오른쪽에 적(`deepOneHybrid1Ob`~ 5슬롯, 슬롯마다 개별 `GameObject`·SC 스프라이트 컴포넌트). 하단에 액자 UI(스킬 설명·HP·SAN), 좌측 세로 턴 게이지(머리 초상화), 우하단 Note/Map/status/Menu 버튼 |
| 카메라 | `BattleCameraMove`(싱글턴). 기본 직교 크기 14.5216, 원점 (-774.6, 120.1). `ResetCam` 14.52/원점/회전 0, `ZoomPlayer` 11, `ZoomUp/Midle/Down` 13(+Y 122/120.1/119, 대상 적 슬롯 포인터에 따라 `Update` 가 선택). 회전은 `cam.DORotate(±RotateDeg)`. 하수도는 전부 무시(`nowPlace == "InSewer"`) |
| 대결 연출 | `BattleManager.PlayEvade/PlayCounter/PlayMartialAttack/PlayMelee/PlayShoot/PlayDeftness`(`BattleFxProfile.md` F1~F8, 슬롯 x 성공/실패 동치 입증). 패턴: 적이 파비안 앞(+2.5, -0.2)으로 접근 0.5초 -> 카메라 회전·줌 -> 피격은 파비안 -3~-4 밀려남, 회피는 x-4 이동 -> `TurnEnd`/`CamRotate(0)` 복귀. 값은 `EnemyFxProfile`(RotateDeg·Zoom·EvadeYFromEnemy 등) |
| 결합 | 전부 `BattleManager` 1000줄 이상 + 슬롯 5개·`player` 하나 고정. 아군 여러 명·임의 대상 개념이 없다 |
| 파티 View | `PartyBattleView`(uGUI 캔버스 칸) + `BattleEventPlayer`(칸 `PartyBattlePanel` RectTransform 을 DOTween 으로 `Lunge`·`Shake`). 무대 없음. 알버트·메이브 초상화 칸은 파란 사각형 임시(그래픽 없음, `gp5_2560_round.png`) |

### 3A-3. 림버스식 연출 문법 (CoC 로 바꾼 것)

`LimbusReference.md` 문법: 키 포즈를 길게 잡고 포즈 사이 흐림 1프레임, 타격 쐐기·별 이펙트, 큰 숫자, 대결 때 카메라가 두 사람에게 붙음. 합(동전 던지기·속도 주사위)은 쓰지 않는다.

| 림버스 | SCoW(CoC) |
|---|---|
| 합 클로즈업(양쪽 마주 보고 코인) | 대립 판정 클로즈업: 공격자·방어자가 중앙 충돌점으로 이동, 카메라가 둘의 중점으로 줌 |
| 코인 굴려 합 승패 | 머리 위 d100 두 개 -> 성공 단계 비교(`ResolveContest`) -> 승자 쪽 모션 |
| 승자 베기·패자 피격 | 공격 승: 타격 키 포즈 + 피해. 회피 승: 회피 포즈(x-4). 반격 승(`버티기`): 방어자가 반격 모션 |
| 큰 숫자·화면 흔들림·히트스톱 | 피해 숫자 등급(DX-U1), 피격 카메라 흔들림 2px 0.1초, 히트스톱 0.06초(`ReduceFlash` 시 생략) |
| 포커스 연출(비참가자 어두움) | 대결 중 비참가자 틴트 0.5(알파 아님), 끝나면 복귀 |

### 3A-4. 파티 3칸 대열 배치와 카메라

| 항목 | 설계 |
|---|---|
| 아군 | 왼쪽 반. 앞 칸(Rank 0)이 화면 중앙에 가깝고, 중·뒤는 왼쪽으로 일정 간격. 앞 알버트·중 파비안·뒤 메이브(`Party.md` 4-2 기본 배치). 뒤 칸은 y 를 살짝 올리고 스프라이트 정렬 순서를 낮춰 깊이감(원근 크기 변화 없음) |
| 적 | 오른쪽 반, 같은 규칙으로 좌우 반전(앞 적이 중앙 쪽) |
| 간격 | 값은 DX-S0 에서 실측한다. 기준: 기본 직교 14.5216 에서 6명이 모두 보여야 한다(가로 약 51.6 월드 단위 = 14.5216 x 2 x 16/9). 솔로(1v1~1v2)는 지금 위치 그대로 |
| 액터 | 파비안은 기존 `player` 오브젝트 재사용. 알버트·메이브는 `StageActor`(스프라이트 + 상태 키 포즈 + 발 아래 막대 앵커)를 새로 만든다. 스프라이트가 없으므로 임시로 파비안 스프라이트 색 틴트 실루엣(그래픽 필요 -> `Docs/GraphicsNeeds.md`, 자동 생성 금지) |
| 적 액터 | 기존 슬롯 오브젝트(`deepOneHybrid*Ob`)를 `StageActor` 로 감싼다. 적 4번째 이상은 적 칸이 3 이므로 필요 없음 |
| 기본 카메라 | 6명 전체 프레임(`ResetCam` 값, 칸 수에 맞춰 직교 크기만 `BattleStageLayout` 이 계산) |
| 대상 선택 | 포인터가 가리키는 적 액터 쪽으로 카메라 약한 이동(기존 `SelectEnemy` 의 `ZoomUp/Midle/Down` 를 3칸 일반화 `ZoomTo(actor)`) + 외곽선. 3경로 같은 대상 이동 |
| 대결 | 3A-5 의 박자. 카메라 중점 = 두 액터 중점, 줌 11~13, 회전 = 프로필 `RotateDeg` 부호만 방향에 맞춤 |
| 복귀 | 대결 끝 0.3초 안에 `ResetCam` + 액터 제자리 |
| 단차(12-05 사용자) | 일렬 금지. 슬롯마다 발 y 를 약 ±7px(320×180 기준) 엇갈리게, 뒷줄 밝기 0.82, 발밑 타원 그림자, y 가 작은 쪽(화면 아래=앞)이 위에 그려지도록 정렬 순서, HP/SAN 바는 유닛 위 레이어. 목업 `Docs/ArtCandidates/preview_battle_mock2.png`(_x4), 원판 `preview_battle_mock.png` |
| 적 아트(12-05) | `Docs/ArtCandidates/Enemy/e2_mass.png`(96) 만 합격, 나머지 적 시안 보류 — 기존 적 스프라이트 유지 |

### 3A-5. 한 행동 박자 (3-2 시간 목표 유지, 기본 1.5초·빠른 0.5초)

1. 차례 시작(0.2초): 행위자 하이라이트, 카메라 행위자·대상 중점으로 이동, 순서 바 NOW 이동.
2. 접근(0.25초): 근접이면 공격자가 방어자 앞 충돌점으로 이동(원래 `PlayMelee` 접근 거리 2.5). 사격이면 이동 없이 총구 연출.
3. d100(0.7초): 두 머리 위 d100 동시 굴림 -> 공격자 -> 방어자 순 정지 -> 단계 칩 두 개, 승자 테두리(3-1).
4. 결과(0.3초): 공격 승 = 타격 포즈·히트스톱·피해 숫자. 방어 승 = 회피 포즈. 반격 승 = 반격 포즈 후 공격자 피해.
5. 복귀(0.3초): 둘 다 제자리, 카메라 리셋, HP·SAN 막대 갱신, 쓰러지면 Down 포즈.

대사 길이는 3-2 규칙(동료·적 10% 단축, `FastRoll` 2.5배속)을 그대로 따른다.

### 3A-6. 어댑터 구조 (Core 불변)

- `BattleField`·`BattleEngine`·`BattleCueBuilder` 는 그대로(큐 목록은 이미 View 와 분리). `BattleEvent` 에 굴림 값 필드만 추가(3-2 마지막 항목, 기존 필드 불변).
- `BattleEventPlayer` 가 지금 `PartyBattleView` 에 직접 붙어 있다. 사용하는 표면만 뽑아 `IBattleStage`(`ActorOf(id)`, `SetActiveUnit`, `SpawnPopup`, `SetBars`, `SetDown`, `SetStatus`, `Remove`, `MoveRank`, `AppendLog`, `RefreshAll`)로 만든다. 구현 둘: `PanelStage`(기존 View, 폐지 예정), `WorldStage`(새 무대, 3A-4).
- 큐 -> 무대 대응: Banner = 카메라 이동+하이라이트, Lunge = 접근(근접)·총구(사격), Hit = 피격 포즈·번쩍·흔들림, Popup = 피해 숫자(DX-U1), Bars = 발 아래 막대 갱신, Down = 눕기, Move/Remove = 액터 슬라이드·페이드, Status = 칩, Text = 로그. 신규 `Dice`(3-2)와 `Clash`(공격자·방어자·결과 종류)를 추가.
- 대결 연출 본체 `BattleDuelFx`(View): `BattleFxProfile` 표(`EnemyFxProfile`)의 값(RotateDeg·Zoom·접근 거리·밀림)을 읽고, 대상이 `player` 고정이 아니라 `StageActor` 두 개를 받는다. **`BattleManager.Play*` 는 이번 계획에서 건드리지 않는다**(솔로 동치 입증 F1~F8 보존). 두 구현이 값 표를 공유하므로 중복은 표 수준이다. 후속(DX-S6)에서 솔로 `Play*` 가 `BattleDuelFx` 를 부르게 합친다.
- 카메라: `BattleCameraMove` 의 `Zoom*/ResetCam` 은 슬롯 이름 분기. `ZoomTo(Vector3 focus, float size)` 일반 메서드를 추가하고 기존 메서드는 위임만 한다(동작 값 불변).
- 오버레이 앵커: 월드 -> 화면 변환(`DiceAnchor`). 의도 칩·상태 칩·HP 막대는 액터 위(머리)·아래(발) 앵커. 메뉴·순서 바·툴팁·힌트 바는 화면 고정 캔버스.

### 3A-7. 걷어 내는 순서 (PartyBattleView)

패널형 칸(`PartyBattlePanel` 단색 사각형·초상화)은 마지막에 지운다. 순서: ① 무대 병행(설정 `battle.stageView` 로 전환, 패널 유지) ② 오버레이(메뉴·바·툴팁)를 무대 기준으로 이식 ③ 이벤트를 `WorldStage` 로 ④ 패널 기본 끔 ⑤ 안정 후 `PartyBattlePanel`·`PanelStage` 삭제. 메뉴·툴팁·순서 바·`PartyBattleView.Input` 은 재사용(삭제 아님).

### 3A-7b. 림버스 강화 (사용자 추가 지시 12-04)

지시: "내가 만들어 둔 방식 이상으로 림버스식 화면. 선택은 턴제(다키스트 던전식), 보이는 화면은 림버스식." 레퍼런스 영상 없음 -> `LimbusReference.md` 문법만 근거. 선택 단계(행동 4묶음·대상 선택·의도 공개)는 다키스트식 턴제 그대로, **연출 단계**만 키운다. 기존 `PlayMelee` 등 값은 바닥(최소선)이고 아래를 그 위에 얹는다(솔로·파티 공통, 솔로에는 `BattleDuelFx` 합류 DX-S6 이후).

| 문법 요소 | 림버스 출처(LimbusReference) | SCoW 적용 | 수치(임시, S5 에서 눈으로 조정) |
|---|---|---|---|
| 키 포즈 정지 | "키 포즈 몇 장을 길게 잡고, 포즈 사이 흐림 1프레임" | 공격 3포즈(준비 -> 타격 -> 여운). 타격 포즈는 길게 잡고 사이에 모션 블러 1프레임(스프라이트 잔상 1장 알파 0.5) | 준비 0.12, 타격 0.18, 여운 0.15초 |
| 베기 궤적 | 기울어진 타원 고리 + 바늘 꼬리, 2~3프레임 | 기존 `Px_WSmear` 계열(칼 스미어 v7, 보유 에셋) 재사용. 새 그래픽 만들지 않음 | 3프레임 36fps |
| 타격 이펙트 | 방향성 쐐기·불규칙 바늘 별·금 간 선 | 기존 `Px_WHit7` 재사용. 단계별 크기(보통 1.0, 어려움 1.2, 극단 1.5), 대성공에 잔금 연출은 후순위 | 4프레임 30fps |
| 대결 클로즈업 | 카메라가 두 사람에게 붙음 | 충돌점 중점으로 팬+줌(3A-4). 줌은 기존 값 11~13 보다 약간 더(대결 한정 10.5) 하고 0.25초 만에 도달, 끝나면 0.3초 복귀 | 팬 0.25초 |
| 속도선·집중선 | 돌진·타격 순간 방사형 줄 | 접근 구간 가로 속도선 파티클(공격자 뒤), 타격 순간 중심 방사선 1프레임. 임시 코드 그리기(선 스프라이트), 그래픽은 `GraphicsNeeds` | 접근 0.25초, 방사 0.06초 |
| 히트스톱 | 타격 순간 짧은 정지 | 타격 시점 `timeScale` 0.05 로 0.06초(대성공 0.1초), `ReduceFlash` 면 생략 | 0.06초 |
| 큰 숫자 | 피해 숫자 대형·단계색 | 피해 숫자 등급(DX-U1) 확대: 보통 36/어려움 44/극단 52/대성공 64, 타격 지점에서 위로 튀며 0.15초 확대 후 정착 | 위 크기 |
| 카메라 흔들림 | 타격·큰 피해 시 | 피격 2px 0.1초(기존 DX-U3), 대성공 4px 0.2초 + 줌 인 1.03배, `ReduceFlash` 끔 | |
| 대사·이름 컷인 | 필살 시 초상화 컷인 | 대성공·극단 성공 공격에만 행위자 초상화 컷인(화면 가장자리 대각선 슬라이드 0.3초). 초상화는 기존 사용. 후순위(S5 선택) | 0.3초 |
| 배경 어두움 | 대결 시 주변 눌림 | 비참가자 틴트 0.5 + 배경 비네트 한 단계 | 0.15초 |
| 소리 | 층 쌓인 타격음 | 기존 사운드 키 재사용, 단계별 3종은 DX-U10 | |

- 길이 예산: 위 요소를 더해도 한 행동 기본 1.5초(3-2)를 넘기지 않는다. 늘어나는 구간(키 포즈·클로즈업)은 d100 정지 구간과 겹쳐 쓴다. `FastRoll`·`ReduceFlash` 는 정지·번쩍·흔들림·줌·속도선을 순서대로 끈다.
- 선택 단계 보존: 행동 선택·대상 선택 중에는 카메라가 대상 쪽 약한 팬만(3A-4), 클로즈업·히트스톱은 **결과 재생 때만**. 선택 UI 는 오버레이라 클로즈업 중 잠깐 숨긴다(0.3초 페이드).
- 한계: 림버스 연출의 정확한 타이밍·카메라 곡선은 기억·정지 캡처 근거라 정확도가 낮다. S5 에서 사용자 눈으로 조정한다(Q-DX-10).

### 3A-7c. 가져올 것·바꿀 것·뺄 것·우리만 더할 것 (사용자 추가 12-04: "너무 똑같이는 하지 말고 발전시키거나 더하거나 뺄 연출")

참고 느낌 영상(재생하지 않음, URL 만 기록): `https://www.youtube.com/shorts/uO98fPEsjy8`. 따라서 아래는 영상 내용이 아니라 `LimbusReference.md` 문법 기준이다. 림버스 고유 표현(캐릭터·스킬 이름, UI 모양, 아트, 코인 아이콘)은 베끼지 않는다. 가져오는 것은 "연출 문법"(카메라·타이밍·정지) 뿐이다.

| 구분 | 연출 | 내용 |
|---|---|---|
| 가져올 것 | 키 포즈 정지+흐림 1프레임 | 3A-7b 와 같음(문법만) |
| 가져올 것 | 대결 때 카메라가 두 사람에게 붙음 | 충돌점 중점 팬·줌 |
| 가져올 것 | 히트스톱·큰 피해 숫자·화면 흔들림 | 단계별 크기·길이로 조정 |
| 가져올 것 | 비참가자 눌림 | 틴트 0.5 |
| 바꿀 것 | 합(코인 던지기·속도 주사위) | CoC 공격 대 회피·반격 d100 비교. 코인 대신 머리 위 d100 |
| 바꿀 것 | 방사형 속도선·화려한 컬러 이펙트 | 1921년 도트 톤: 선은 거친 잉크 획 느낌 2색(팔레트는 `ArtStyle.md`), 고채도 번쩍임 금지 |
| 바꿀 것 | 필살 초상화 컷인 | 초상화 컷인 대신 **신문 사진·판화풍 한 컷**(흑백 2~3색 정지 프레임 0.25초). 후순위 |
| 바꿀 것 | 연속 합 여러 번 | 한 대결 = 한 번 비교. 길어지지 않게 한 행동 1.5초 유지 |
| 뺄 것 | 림버스식 UI 틀(코인 아이콘, 속도 슬롯, 스킬 카드 모양) | 쓰지 않는다. 선택 UI 는 다키스트식 4묶음 메뉴 그대로 |
| 뺄 것 | 과한 카메라 회전·긴 컷신 | 회전은 기존 `RotateDeg` 수준(작게)만, 컷은 0.3초 이내. 반복 관람 피로 방지 |
| 뺄 것 | 대사 컷 연출 | 전투 중 대사 말풍선 없음(대사 연출은 이 문서 범위 아님) |
| 우리만 더할 것 | SAN 연동 시야 | 파티 평균 SAN 이 낮을수록(예 40% 이하) 무대 가장자리 어둠이 넓어지고 적 실루엣이 가끔 한 프레임 흔들림. `ReduceFlash` 면 어둠 변화만 |
| 우리만 더할 것 | SAN 손실 순간 | SAN 판정 실패 시 화면이 한 프레임 색 반전·잡음 줄 + 심장 소리, 대상 머리 위 보라 d100(2-1) |
| 우리만 더할 것 | 광기 발작 포즈 | 도주·얼어붙음·난동·낙담(`Party.md` 4-6)별 키 포즈 한 장씩(후순위, 그래픽 필요) |
| 우리만 더할 것 | 쓰러짐 연출 | 눕기+주변 아군 한 프레임 시선 돌림(SAN -5 목격 규칙 표시). 응급처치 성공 시 일으킴 포즈 |
| 우리만 더할 것 | 대실패의 불길함 | 대실패는 소리가 한 박 끊기고(무음 0.2초) 화면이 어두워짐. 대성공은 번쩍임 대신 **조용한 정지**+글자 |
| 우리만 더할 것 | 적 의도 예고 | 선택 단계에서 적 머리 위 의도 칩 + 무대에서 적이 **자세를 미리 잡음**(공격은 몸 낮춤, SAN 공격은 시선 돌출). 다키스트 턴제의 정보 공개를 무대로 보여줌 |
| 우리만 더할 것 | 도트 1921 질감 | 대결 클로즈업 중 약한 필름 그레인·세피아 비네트(`ReduceFlash` 끔), 배경은 하수도 습기 입자 |

- 위 "더할 것"은 전부 규칙 불변·View 전용이고 설정으로 끌 수 있다(`battle.limbusFx` 하위로 묶음, 광기·SAN 연출은 `ReduceFlash` 존중). 그래픽이 필요한 항목은 `Docs/GraphicsNeeds.md` 에 쌓고 자동 생성하지 않는다.
- 우선순위: S5 에서 먼저 켜는 것은 가져올 것 4개+바꿀 것(합 -> d100, 도트 톤 선), 그 뒤 SAN 연동 시야·의도 예고 자세, 나머지(판화 컷, 발작 포즈)는 후순위.
- 정확도: 영상을 보지 않았으므로 "느낌" 일치 여부는 사용자 확인이 필요하다(Q-DX-10).

### 3A-9. 전투 UI·주사위 확정 (12-08 사용자 "추천으로 알아서 진행")

BattleDiceRefs 추천 조합 확정. 시안 `Docs/ArtCandidates/BattleUI/`·`Dice/`(그래픽 세션 작, 임시 적용은 런타임 로드, 정식 커밋은 사용자 결정 뒤).

| 요소 | 확정 | 구현 메모 |
|---|---|---|
| 주사위 | 1-A+1-D 머리 위 d10 둘(십·일) → d100 판(`d100_plate_ok/fail`) | DX-6 무대 액터 머리 위, 기존 `DiceOverhead` 재사용 |
| 대결 | 2-A+2-B 짧게: 공격 d100 대 방어 d100 한 번, 승자 쪽 기울기·패자 판 금 | S4 `BattleDuelFx`, 1.5초/0.5초 |
| 피해 숫자 | 3-A Damage Numbers Pro, HP 빨강·SAN 보라·막힘 회색 괄호·치명 `dmg_*` | 접두 기호 병용(색약) |
| 순서 바 | 4-A 상단 초상 줄 `turn_chip_0~4`, 현재 차례 금테·8px 들림 | 기존 순서 바 교체 |
| 행동 메뉴 | 5-A 하단 행동 4칸 `action_attack/defend/aid/special` | 패드 4방향·키보드·마우스 3경로, 툴팁 유지 |
| 적 의도 | 6-A 머리 위 원형 칩 `intent_plate_*`+대결 목표 숫자, 광기 시 `unknown` | S2 의도 칩 교체 |
| 상태 | 7-B+7-C 발밑 아이콘 줄 `status_bleed/fear/injury/madness` + 턴 수 | S2 상태 칩 교체 |

**적용 1단계(12-08, 무대형 `battle.stageView` ON)** 아트는 `Assets/Sprite/BattleUI/`·`Assets/Resources/Dice/`, 이름 조회는 `Resources/BattleUI/BattleUiSpriteSet.asset`(Editor `SCoW/Battle UI/Rebuild Sprite Set` 이 임포트·채움, 비면 기존 글자·단색 폴백). 로직 불변, 표시만.

| 표시 | 매핑 |
|---|---|
| 상태(발밑 줄, 최대 4칸, 숫자 = 남은 턴) | 중독 `Poison` = `status_bleed`, 공황 `Panic` = `status_fear`, 약화 `Weakened` = `status_injury`, 스트레스 `Crisis` = `status_madness`(턴 수 없음) |
| 적 의도 판 | `Attack`·`Poison` = `intent_plate_claw`(+적 공격 기능치 숫자), `Guard` = `_guard`, `Gaze`·`Special` = `_curse`, 난이도·광기로 종류 가림 = `_unknown`. 시안 판에 구워진 예시 숫자("62")는 같은 자리를 판 색으로 덮고 실제 숫자를 씀 |
| 순서 바 | `turn_chip_0` 파비안, `_2` 알버트, `_3` 메이브, `_1`·`_4` 적(칸 짝수·홀수). 현재 차례 = 금테 + 8px 들림 |
| 행동 메뉴(묶음 4줄만, 세부 줄은 글자) | 공격 `action_attack`, 돕기 `action_aid`, 버티기 `action_defend`, 물러서기 `action_special`. 세로 줄 유지(위·아래·숫자·십자키·마우스 그대로), 가로 4칸 배치는 좌우 이동 입력 추가가 필요해 후속 |
| 피해 숫자 색 | HP 빨강·SAN 보라(바꿈)·막힘 회색. `dmg_*` 스프라이트 접두 표시는 후속(DX-7) |
| 머리 위 주사위 | `d10_tens_N`(N = 십의 자리/10)·`d10_ones_N` 면, 결과 때 `d100_plate_ok/fail` 의 아래 값 칸(36x11)만 잘라 주사위 줄 아래에 놓음(위쪽 예시 주사위 그림은 안 씀) |


### 3A-9b. 파비안 룰렛 모달은 특수 상황 전용 (12-08 사용자 지시)

- 평소(파티·솔로-파티 View, `battle.stageView` ON, `DiceStyle=Overhead`): 모달 없이 파비안 머리 위 d100 자동 굴림 -> 결과 0.55초(빠른 굴림 0.28) 뒤 자동 닫힘, 입력 없음. 앵커는 `StageActor.Root`(`Rollet.BattleAnchor`).
- 모달(옛 "Fabian : Counter" 액자)이 뜨는 경우: ① `DiceStyle=Classic`(되돌리기) ② `stageView` 끔(패널형) ③ 파비안 광기 발현 중 = SAN 위기 구간(`StressTier.Crisis`) 또는 완벽주의 광기. 결정은 Core `DiceModalPolicy.WantsModal`.
- 로직 분리는 이미 돼 있었다: 행운·밀어붙이기·성장 체크는 `RollKind.Skill`(탐색)만, 무기 손상 보정은 `SetRollet` 안(UI 무관)이라 전투에서 모달이 하던 일은 표시뿐. 난수 소비(`ChangeRollet`)·`PreRolledValue` 전달 불변. 전투에는 행운·밀어붙이기 칩이 없다(Combat 종류 불가) -> `DiceChoiceChip`(DX-4)은 탐색용으로만 남음.
- 모달 후보(미적용, `Docs/OpenQuestions.md` Q-DX-11): 대성공/대실패 결정 굴림, 보스전.
### 3A-8. 위험

① `BattleManager`·`BattleRollet` 인코딩(8절 위험 ①). ② 미커밋 전투 파일(8절 위험 ③) 정리 후 시작. ③ 카메라 싱글턴이 `Update` 에서 `battleState` 로 줌을 자동 호출한다: 파티 전투 중에는 `BattleManager.battleState` 가 의미 없으므로 `BattleStage` 가 켜진 동안 `BattleCameraMove.Update` 를 끈다(플래그 하나). ④ 알버트·메이브 스프라이트·키 포즈 없음: 임시 틴트로 진행하고 그래픽 필요 목록에 올린다. ⑤ 파티 씬 로드 방식(`PartyBattleDirector.TryStart`)이 `BattleManager` 무대 오브젝트를 켜는지 DX-S0 에서 확인.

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
| DX-0 | **완료(12-04)** 설정 `DiceStyle`(Overhead/Classic)·`DiceHold` 추가, 기본 Overhead(탐색)/Classic(전투는 DX-5 전까지) | `Core/Save/SettingsData.cs`(필드 추가만, 키 불변), `UI/SettingsView.cs`(`:155~168` 부근 토글 추가), I2 신규 키(추가만) | 설정 직렬화 테스트(구세이브 로드 시 기본값) | 구세이브 로드 후 설정 화면 스샷 |
| DX-1 | **완료(12-04)** `RollTier`·`DiceShow` 순수 계산 | `Core/Ui/DiceShow.cs`(신규), `Tests/EditMode/DiceShowTests.cs` | `TierOf` 경계(target 55: 55 보통, 27 어려움, 11 극단, 1·대성공/100·대실패 우선), 보너스/페널티 채택 인덱스가 `ResolveValueWithBonus` 와 일치(전수 10^4 눈 x 보정) | EditMode 통과 |
| DX-2 | **완료(12-04)** `DiceOverhead`·`DiceAnchor` View(코드 그리기), 탐색 `Rollet` 연동. 표시 값은 기존 `ChangeRollet` 소비 그대로 | `UI/Dice/DiceOverhead.cs`·`DiceAnchor.cs`(신규), `Rollet/Rollet.cs`(`:93~110`, `:417~486` 표시 호출 분기, `DiceStyle` 로 옛 패널 병행) | 없음 | 대사 중 판정 스샷 전후, `FastRoll` 0.5초 측정, 시드 고정 판정 결과 동치 |
| DX-3 | 성공 단계 연출·`ReduceFlash` 반영·소리 호출점 | `DiceOverhead.cs`, `Rollet.cs`(`GetStringResult` 이후) | 단계별 시간·색 테이블 | 6단계 스샷 모음, `ReduceFlash` ON 번쩍임 없음 |
| DX-4 | `DiceChoiceChip`, 확률 하단 바 이동, `RollChoicePanel` Classic 전용으로 | `UI/Dice/DiceChoiceChip.cs`, `Rollet/RollChoicePanel.cs`(재사용 부분 추출만), `Rollet.cs`(`:513~572`, `:258~311`) | 선택 가능 여부는 기존 `LuckNeeded`·`SpendLuck`(변경 없음) | 운·밀기·받아들이기 3경로 스샷, 패드 입력 프로브 |
| DX-5 | (3A 로 순서 재배열: 아래 6-1 표 참고) 솔로 전투 `BattleRollet` → `DiceOverhead`(플레이어·적 d100) | `Rollet/BattleRollet.cs`(`:247~296`), `Battle/BattleManager.cs`(필요한 호출만) | `ToLegacyString` 비교를 `SuccessLevel` 로 | 솔로 전투 1회 스샷, 결과 동치 |
| DX-6 | (3A 로 재배열: d100 은 칸 위 띠가 아니라 무대 액터 머리 위) 파티 전투: `BattleCueKind.Dice`, `BattleEvent` 에 굴림 필드 추가 | `Core/Rules/BattleField*.cs`(이벤트에 값 실어주기, 규칙 불변), `Core/Ui/BattleCue.cs`, `Battle/Party/BattleEventPlayer.cs:74`, `PartyBattleView.cs` | 큐 순서 테스트, 이벤트 값이 로그 문장과 일치, 기존 골든 `PartyBattlePT2.golden.txt` 유지 | 3v3 라운드 스샷(`gp5_2560_round` 대응), 한 행동 시간 측정 1.5초·0.5초 |
| DX-7 | 도움 주사위 날아가기·대성공 카메라·피해 숫자 등급(DX-U1)·로그(DX-U4)·메뉴 위치(DX-U6) | `AssistChipsView`, `PartyBattleView*`, `BattleEventPlayer` | - | 스샷 전후 |
| DX-8 | (선택) 굴림 난수 정지 시점 1회 소비로 변경 | `Rollet.cs`, `BattleRollet.cs`, `Core` 골든 재생성 | 시드 동치 골든 재생성(`PT2` 처럼) | Q-DX-5 승인 후에만 |
| DX-9 | **해상도·성공 단계 완료(12-08, 소리 3종 미착수)** 해상도 5종(1280x720·1920x1080·2560x1440·21:9·4:3) 실제 게임 뷰 크기 스샷: 무대 카메라 비율 대응(`CameraSize(ranks, aspect)`: 넓으면 16:9 유지, 좁으면 폭 맞춤)·UI 스케일러 match(`UiMatch`: 넓음 1/좁음 0)·안내 글 왼쪽 위 모서리(두 줄·자동 줄임)·의도 판 상한 `AboveMaxY` 296(순서 바 아래)·하단 4칸 글자 한 줄 줄임·가로 메뉴 툴팁은 위쪽·넓게(`PlaceAbove`). 성공 단계: `BattleEvent.ActorTier/TargetTier`(RollTier, 표시 전용) -> `BattleCue.Tier/TierA/TierB` -> 히트스톱 4단계(보통 .05·어려움 .065·극단 .08·대성공 .10, 반격 +.01 상한 .10)·방사선(극단 10)·컷인(대성공)·d100 판 색·단계 글자(`DuelDiceView`) | 각 View, `LimbusFxPlan`, `DuelTierTests` | 골든 불변, EditMode 946/948 | 5해상도 메뉴·대결 스샷 `Docs/Screenshots/dx9_1208/`, 단계별 `tiers/` |

### 6-1. 전투 무대 통합 단계 DX-S0~S6 와 합친 순서 (12-04, 이 순서가 실행 순서)

실행 순서: DX-0 -> DX-1 -> **S0** -> S1 -> DX-2 -> DX-3 -> DX-4 -> S2 -> S3 -> S4 -> DX-5 -> DX-6 -> S5 -> S6 -> DX-7 -> DX-9 (DX-8 보류). 공통: 세이브는 설정 필드 추가만(`SettingsData` 키 불변, 새 키 `battle.stageView`·`battle.limbusFx` 둘 모두 기본값으로 구세이브 동작 유지), 입력은 마우스·키보드·패드 3경로 동일(기존 `GameInput` 액션 재사용, 레거시 `Input.*` 금지), 전후 스샷은 `Docs/Review/DXS<n>/` 에 저장하고 연출 단계는 연속 캡처 GIF.

| 단계 | 내용 | 바꾸는 파일 | 검증(전후 스샷·GIF) | 되돌리기 |
|---|---|---|---|---|
| **S0 (완료 12-06, 6acb12d)** | 레이아웃 순수 계산·실측. `BattleStageLayout.SlotWorldPos(side, rank, count)`·`CameraSize(count)`, 테스트. 프로브가 솔로 원래 화면의 `player`·적 슬롯·카메라 월드 좌표를 로그로 남기고 파티 전투를 켰을 때 `BattleManager` 무대 오브젝트가 켜지는지 확인(3A-8 ⑤). **게임 동작 변화 없음** | `Core/Ui/BattleStageLayout.cs`(신규), `Tests/EditMode/BattleStageLayoutTests.cs`, `Editor/` 프로브(신규 또는 `BattlePlaytestDriver` 추가만) | EditMode 통과, 솔로 원래 화면 스샷 1장(기준선 `DXS0/solo_base.png`) | 파일 삭제만 |
| S1 (완료 12-06) | 정적 3v3 배치: `StageActor`·무대 병행. 설정 `battle.stageView`(기본 OFF) ON 이면 파티 전투가 원래 무대에서 시작하고 `PartyBattleView` 패널은 숨김(메뉴는 기존 목록 그대로 표시) | `Battle/BattleStage/StageActor.cs`·`BattleStage.cs`(신규), `PartyBattleDirector.cs`(분기 한 곳), `Core/Save/SettingsData.cs` | 3v3 스샷 1280x720·2560x1440(`gp5_2560_round` 대응), 6명 전부 화면 안 | 설정 OFF |
| S2 (완료 12-06) | 오버레이 이식: 의도 칩·상태 칩·HP/SAN 막대·순서 바를 액터 앵커로. 메뉴·툴팁·힌트 바 유지 | `PartyBattleView*.cs`, `DiceAnchor` 재사용 | 메뉴·대상 선택 3경로 스샷(`gp5_1280_menu` 대응), 겹침 없음 | `stageView` OFF |
| S3 | `IBattleStage` 추출 + `WorldStage` 이벤트 재생(Banner·Hit·Popup·Bars·Down·Move·Status, 연출은 기본 이동만) | `Battle/Party/BattleEventPlayer.cs`, `Battle/BattleStage/WorldStage.cs`, `BattleCameraMove.cs`(`ZoomTo` 추가, 기존 위임) | 시드 고정 한 라운드 GIF, 기존 골든 `PartyBattlePT2.golden.txt` 유지, 로그 문장 동치 | `PanelStage` 사용 |
| S4 | 대결 연출 `BattleDuelFx`(충돌점·카메라 줌·회전·회피·반격, 프로필 표 재사용). 솔로 `Play*` 는 불변 | `Battle/BattleStage/BattleDuelFx.cs`, `Core/Ui/BattleCue.cs`(`Clash` 큐), `BattleEvent` 굴림 필드 | 행동별(근접·사격·회피·반격) 연속 캡처 GIF 8종, 시간 1.5초 측정 | `stageView` OFF |
| DX-5 | 솔로 `BattleRollet` -> `DiceOverhead` | 위 DX-5 행 | 솔로 1회 스샷 | `DiceStyle=Classic` |
| DX-6 | 파티 d100: `BattleCueKind.Dice`, 무대 액터 머리 위 | 위 DX-6 행(칸 위 띠 대신 액터 앵커) | 3v3 한 라운드 GIF, 행동당 시간 | 설정 |

**완료 표시(12-08, 전투 UI 2단계)**: DX-6 완료 — `BattleEvent.ActorRoll/TargetRoll`(표시 전용, 난수 순서 불변)·`BattleCueKind.Dice`·`DuelDiceView`(두 액터 머리 위 d10 십·일+d100 판, 승자 ok·패자 fail, 0.7초, 적은 의도 판을 피해 얼굴 높이). 파비안 룰렛은 **모달 유지**(행운·밀어붙이기·성장 체크가 모달 안에 있어 대체하면 퇴행) — 모달이 끝난 값(`resultInt`)을 `BattleField.PreRolledValue` 로 넘겨 대결 판에 표시. 행동 메뉴 5-A 가로 4칸 완료(좌우=A·D·화살표·패드 십자·스틱, 숫자 1~4 직접, 세로 십자 직접 선택은 가로에서 해제, 세부 목록은 칸 위로 150 올려 열림). 피해 숫자는 `HP ` 접두(색약 대비), `dmg_*` 스프라이트·막힘·치명 접두는 미해결.

**완료 표시(12-08, 전투 UI 3단계)**: S4 완료 — `BattleDuelFx`(대결 시작에 클로즈업 7.5, 타격 히트스톱 0.05/치명·반격 0.1, 카메라·승자·패자 기울기(프로필 RotateDeg 0.6배), 회피 승 뒤로 물러남, 반격 InBack 돌진, 빗나감 휘청), 순수 표 `BattleDuelPlan`(박자·세기, 테스트 7). 박자: Dice 0.6+돌진 0.3+결과 0.35 (+배너 0.2) 측정 타격 1.35~1.45초·회피/빗나감 1.25초(배너 별도), 빠른 판정 3배속 약 0.5초. `DuelDiceView` 시퀀스가 2배 길던 버그 수정. ReduceFlash 면 히트스톱·기울기 끔. 피해 숫자 접두(체력/정신력/치명/(막힘), UiTerms 새 키)·프롬프트 문구 키·프롬프트·의도 판·팝업 순서 바 겹침 해소. 미검증: 사격 전용 캡처, 실제 1280x720(1366x768 근사 미촬영, 2560x1440 확인), 키보드·패드 실입력.
| S5 **완료 12-08** | 림버스 강화(3A-7b) 요소를 한 가지씩 켜서 눈 조정. 설정 `battle.limbusFx`(기본 ON, `ReduceFlash` 우선) | `BattleDuelFx.cs`, `DiceOverhead.cs`, 이펙트 기존 에셋 재사용 | 요소별 전후 GIF(키 포즈·속도선·히트스톱·컷인), 사용자 눈 검토(Q-DX-10) | `limbusFx` OFF |
| S6 | 솔로도 `BattleDuelFx` 로 합류(`Play*` 가 부르게). 동치(F 단계 120프레임 트레이스) 재입증 후만 | `BattleManager.cs`, `BattleFxProfile.md` F 절 | 94조합 트레이스 동일 + 스샷 | 구 `Play*` 되돌림(커밋 단위) |
| 마무리 | `PartyBattlePanel`·`PanelStage` 삭제, `stageView` 기본 ON | `Battle/Party/*` | 전체 전투 시나리오 회귀(프로브 7절) | 삭제 커밋 revert |

- **S0~S2 실측·결정(12-06, 스샷 `Docs/Screenshots/s0s2/`)**: 솔로 원래 화면 실측 = 카메라 직교 14.5216·중심 (-776.8,119.8)(하수도)·(-774.6,120.1)(길), `player` (-791,120.8) 배율 2.12, 적 슬롯 x -765~-757, 스프라이트 피벗이 몸 중앙이라 발 기준 배치를 위해 `bounds.min.y` 로 올린다. `BattleManager` 무대 오브젝트는 파티 전투에서도 그대로 켜져 있고 렌더러만 `PartyBattleOldUi` 가 가린다(3A-8 ⑤ 확인). 배치(`BattleStageLayout`): 앞 칸 |x| 6.0, 칸 간격 4.2, 발 기준선 -2.4, 단차 ±0.8(앞줄·뒤줄 번갈아), 뒷줄 밝기 0.82, 직교 크기 10.0125(6명이 16:9 에 들어옴, 솔로보다 인물 약 1.45배), 대결 클로즈업 7.5, 거대한 적(심해인 18.9x14.9)은 폭 9·높이 10.5 로 `FitScale`. 구현: `BattleStage`·`StageActor`(새 인물 오브젝트, 옛 오브젝트 불변), `PartyBattlePanel` 무대형 생성자(몸 상자 오버레이: 발 아래 이름·HP/SAN 막대(수치는 툴팁), 머리 위 의도·상태 칩, 대상 윤곽 4변), `PartyBattleView.LateUpdate` 가 월드->캔버스 변환, `BattleEventPlayer` 의 Lunge·Hit·Down·Remove·Move 무대 분기와 대결 중점 카메라(S3·S4 일부를 먼저 넣음: 회전·히트스톱·d100 은 아직). 설정 `SettingsData.StageView`(battle.stageView) **기본 true**(사용자 요구 12-05, Q-DX-13 갱신), 끄면 옛 패널형. 동료는 파비안 스프라이트 색 틴트 임시.
- **림버스 뷰 넓힘(12-09, 스샷 `Docs/Screenshots/wide_1209/`)**: 사용자 지시로 무대 카메라를 넓혀 인물을 화면에서 약 23% 작게(위 "직교 10.0125·솔로보다 1.45배"·클로즈업 7.5 를 이 문단이 대체). `BattleStageLayout`: `MinCameraSize` 10→**13**(솔로 원래 14.52 아래), `ClashCameraSize` 7.5→**9.75**(기본 틀의 0.75 비율 유지, 대결은 여전히 당겨 옴), `CenterGap` 6→6.5, `RankStep` 4.2→5(축소로 겹침 줄이려 간격은 월드 단위로 넓힘; 6명 폭 17.5+2.6<23.1 로 16:9 에 여유). 배경은 `BattleStageBackdrop`(View)이 켜진 `Battle/Map` 자식을 발 기준선(BaseFootY, x 중심) 고정점으로 확대: 순수 계산 `BackdropMinScale`(화면 아래는 하단 UI 위 경계 `UiBottomFraction` 0.19·위·좌우를 빈틈없이 덮는 최소 배율)·`SnapBackdropScale`(배경 도트 1개의 화면 픽셀 수를 올림해 정수로, 증가 12% 이내일 때만, 아니면 근사)·`ClashFocus(…, floorY, …)`(확대된 배경 바닥 기준으로 대결 카메라 y 보정). 하수도는 배율 약 1.58(1080 에서 배경 도트 3px, 720 은 2px·1440 은 4px 로 정수 유지), 길은 원래 배경이 커서 1.0 근처. 무대가 끝나면 `Restore`. 21:9·4:3 도 아래·좌우 빈 곳 없음 확인. 정수 배율이 안 맞는 경우(길·클로즈업 줌 중)는 근사. 배경 그림은 바꾸지 않음.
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
| Q-DX-9 | 파티 전투 HP·SAN 표시 위치(원래 화면 하단 액자는 파비안 1명 기준) | 액터 발 아래 얇은 막대 + 행동 중 인물만 하단 액자에 상세. 3인 상세 카드는 만들지 않음 |
| Q-DX-10 | 림버스 강화 요소(3A-7b)의 강도·타이밍(레퍼런스 영상 없음) | 참고 느낌 영상 URL `https://www.youtube.com/shorts/uO98fPEsjy8`(재생하지 않음, 기록만). 영상을 직접 분석하지 않고 `LimbusReference.md` 문법 + 3A-7b·7c 임시 수치로 시작, S5 에서 사용자가 GIF 보고 조정 |
| Q-DX-11 | 알버트·메이브 스프라이트 부재 | 파비안 스프라이트 틴트 실루엣 임시, `GraphicsNeeds.md` 에 필요 목록(생성 금지, 금요일 세션) |
| Q-DX-12 | 솔로 `Play*` 를 `BattleDuelFx` 로 합칠지(S6) | 파티 쪽 안정 후 동치 입증 조건으로만 합침. 안 합쳐도 동작은 같다(값 표 공유) |
| Q-DX-13 | `stageView` 기본값 | **ON(12-06 사용자 요구로 변경)**, 끄면 패널형 유지 |

- S5 구현(12-08): 설정 `battle.limbusFx`(`SettingsData.LimbusFx` 기본 true, 난이도 탭 토글, I2 `Set_LimbusFx`)·Core `LimbusFxPlan`·View `LimbusFxLayer`. 요소: 비참가자 눌림 0.5+배경 어두움(ReduceFlash 에도 유지), 접근 속도선(크림·잉크 2색), 도착 잔상(키 포즈 흐림), 타격 방사선 8/12가닥, 히트스톱 4단계(0.05/0.07/0.09/0.10), 대성공 컷인 띠 0.3초, 진 쪽 주사위 판 깨짐. ReduceFlash 는 눌림만 남기고 전부 끔. 판정 단계는 이벤트에 Success/Critical 만 실려 어려움·극단 단계 구분은 못 함(후속). 박자 타격 1.37~1.40초·빗나감 1.27초(배너 별도). 눈 조정(Q-DX-10)은 사용자 GIF 검토 대기.
