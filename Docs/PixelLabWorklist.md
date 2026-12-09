# 픽셀렙 의뢰 작업 목록 (PixelLabWorklist)

작성: 12-05. 근거: `Docs/GraphicsPriority.md`(순서), `Docs/GraphicsNeeds.md`(원본), `Docs/ArtInventory.md`(폴더 실측), `.claude-rules/Game/ArtStyle.md`(규격).
생성 전에 상세 설정(대상·캔버스·외곽선·팔레트·방향·프레임 수)을 사용자에게 먼저 묻는다. 합의 없이 생성하지 않는다.

## 공통 규칙

- 스타일: 논리 320×180 · 6배 격자 · 팔레트 램프(4단) · 1921년 아캄 도트 탐정 호러 (`ArtStyle.md`).
- 원본 파일은 덮어쓰지 않는다. 결과는 `Docs/ArtCandidates/` 아래에 둔다.
- 사용자 합격분만 게임에 적용한다. 합격 전에는 `Assets/` 를 건드리지 않는다.

## 우선순위 표

열: # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격(캔버스·실제 크기·PPU·프레임·초/장) | 메모

### 1. 알버트·메이브 도트 (진행 중)

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 1-1 | 알버트 플레이어블 도트 | 월드 동행(PT-3) | `Assets/Sprite/Plice/Albert_Img.png` (기존 NPC, 174×342) | 키 목표: 파비안과 같은 54px·64 캔버스 계열, 폭 22px 전후 | 파비안 확정 방식 그대로. 대기·걷기·달리기 각 8프레임, 대기 0.16초/장, 걷기 0.11초/장, 달리기 0.085초/장 |
| 1-2 | 메이브 플레이어블 도트 | 월드 동행(PT-3) | `Assets/Sprite/Bar/Maeve_Img.png` (기존 NPC, 174×198) | 1-1과 동일 | 기존 NPC 이미지는 흉상 비율이라 전신 새로 그림 |
| 1-3 | 알버트 전투 초상 | 다인원 전투 `PartyBattlePanel` | 임시 색 사각형+이름 | 패널 칸 기준 캔버스 미정(사용자 결정 필요) | 시안 후보 `Docs/ArtCandidates/Party/alb_a.png`, `alb_b.png` 존재 |
| 1-4 | 메이브 전투 초상 | 다인원 전투 `PartyBattlePanel` | 임시 색 사각형+이름 | 1-3과 동일 | 시안 후보 `Docs/ArtCandidates/Party/mae_a.png`, `mae_b.png` 존재 |

메모: 1-1·1-2 은 파비안 결정(54px) 이후 같은 방식으로 한다. 파비안 시안 원본 `Docs/ArtCandidates/Fabian/noline/1_lineonly.png` 가 기준이다.

### 2. 전투 무대 인물 키 포즈 (파비안 · 적 5종)

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 2-1 | 파비안 전투 스탠드 포즈 | 전투 무대 | 실제 경로 미확인. 플레이어 전투 폴더는 `Assets/Sprite/Battle/Player/` (PlayerAxeReady, PlayerPunchAttack, PlayerHit 등 11종 이상, 무기별 준비·공격 모션). 파비안 전용 스탠드는 없음 | 전투 무대 기준 실측 필요. 나머지 기준은 `ArtStyle.md` 키 54~72px | 신규 작업. 무기별 준비 모션은 기존 파일을 확인 후 결정 |
| 2-2 | 파비안 전투 피격 포즈 | 전투 무대 | `Assets/Sprite/Battle/Player/PlayerHit_Img.png` | 기존 파일 크기 확인 필요 | 기존 피격 그림 재사용 가능 여부 판정 |

### 3. 적 전투 그림 개선 (딥원 등 5종)

적 5종은 `Assets/Sprite/Battle/Enemy/` 의 CoatHybrid, DeepOne, Hybrid1, Hybrid2, Hybrid3 이다. 각 종 Stand·Attack·Hit 이 있고 DeepOne 은 Buff·Debuff 도 있다.

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격(실측 px) | 메모 |
|---|------|---------------|--------------------|---------------|------|
| 3-1 | 딥원 Stand·Attack·Hit·Buff·Debuff (5장) | 전투 무대 (클라이맥스 적) | `Assets/Sprite/Battle/Enemy/DeepOne{Stand,Attack,Hit,Buff,Debuff}_Img.png` (Stand 947×745) | 도트 격자로 환산 필요 | 회화풍, 11,000~12,400색. 최우선 개선 대상. `ArtInventory.md` 61항 |
| 3-2 | 딥원 심볼 | 턴 순서·적 표시 | `Assets/Sprite/Battle/DeepOneSymbol_Img.png` | 5,268색 | 도트 톤으로 재작업 |
| 3-3 | 하이브리드3 Stand·Attack·Hit | 전투 무대 | `Assets/Sprite/Battle/Enemy/Hybrid3{Stand,Attack,Hit}_Img.png` | 3,100~4,300색 | 3-1 세트 이후 |
| 3-4 | CoatHybrid · Hybrid1 · Hybrid2 | 전투 무대 | `Assets/Sprite/Battle/Enemy/CoatHybrid*`, `Hybrid1*`, `Hybrid2*` (CoatHybrid 300×520, Hybrid1Attack 385×510) | 420~530색, 도트 톤 | 개선 우선순위 낮음. 방향 확인 후 필요 시 |

### 4. 대화 일러스트 주연 3 + 표정 2종

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 4-1 | 주인공 대화 일러스트 (검은 실루엣 → 도트) | 대사창 | 실루엣 상태, 별도 파일 경로 미확인. 대화 상자는 `Assets/Sprite/Main/DialogBox_Img.png` (2934×612) | 가슴 위 3/4, 1배 80×80 (사용자 결정) | 플레이어블 도트 확정 뒤 진행 |
| 4-2 | 알버트 대화 일러스트 + 표정 2종 | 대사창 | `Docs/ArtCandidates/Party/alb_*.png` 참고 | 80×80 | 주인공 다음 |
| 4-3 | 메이브 대화 일러스트 + 표정 2종 | 대사창 | `Docs/ArtCandidates/Party/mae_*.png` 참고 | 80×80 | 4-2 와 동시 |

### 5. NPC 대화 일러스트 약 10명

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 5-1 | NPC 대화 일러스트 약 10명 | 대사창 | 치비풍 기존 초상. 폴더 `Assets/Sprite/Hospital`, `Bar`, `Plice`, `News`, `Slum`, `Univercity`, `SetCharcter` 등 (ArtInventory 27행) | 80×80 (주연 확정 후) | 주연 3 확정 뒤. 실루엣 규칙은 `ArtStyle.md` 3절 |

### 6. 배경

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격(실측) | 메모 |
|---|------|---------------|--------------------|-----------|------|
| 6-1 | 하수도 방 배경 (15방) | 하수도 탐색 | `Assets/Sprite/Sewer/` 17장: `SewerGround_Img.png`(815×185), `SewerLight_Img.png`(145×170), `SewerLightBack2/3_Img.png`, `SewerRoundBack_Img.png`, `SewerStraightBack_Img.png`, `SewerPipe_Img.png`, `SewerWater_Img.png`, `SewerLadder_Img.png` 등 | 5배 12장 (ArtInventory 24행). 6배 격자로 재샘플 필요. 논리 320~540 폭 | 배경은 후순위(사용자 결정). 1순위 아님 |
| 6-2 | 하수도 지도 | 하수도 지도 UI | `Assets/Sprite/UI/SewerMap_Img.png` (1770×930) | 지도 3~5배 | 6배로 재제작 |
| 6-3 | 주요 장소 배경 (수첩·튜토리얼 통일 포함) | 월드 | 폴더별 상이 (`Myroom`, `Hospital`, `Bar`, `River`, `Slum` 등 78장, ArtInventory 27행) | 대부분 5·6배, 폭 논리 320~540 | 조각 생성 후 조립 또는 직접 도트 (큰 배경은 PixelLab 한도 초과) |

### 7. 말풍선 · 시야 마스크 · 키 글리프

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 7-1 | 상호작용 말풍선 | 월드 `InteractHintView` | 임시 (코드) | 6배 격자 기준 소형 | 월드에서 항상 보임, P0 |
| 7-2 | 하수도 시야 마스크 | 하수도 S3 | 코드 생성 계단형 원 | 그림 1장 | 모양을 사용자가 검토 |
| 7-3 | 키 안내 글리프 (키보드·Xbox 패드) | 전 화면 HintBar | 텍스트 `[E]` 등 | 아이콘 세트 1벌 | 3경로(마우스·키보드·패드) 원칙 |
| 7-4 | 툴팁 상자 9칸 자르기 | 전투·수첩 공용 | 임시 | 9-slice 1장 | `ArtStyle.md` UI 톤 |

### 8. 주사위·전투 UI (샘플만)

레퍼런스 선택 대기 상태다. 샘플 1장만 만든다. 본 제작은 레퍼런스 결정 뒤.

| # | 대상 | 용도·쓰는 화면 | 지금 쓰는 파일 경로 | 규격 | 메모 |
|---|------|---------------|--------------------|------|------|
| 8-1 | 다인원 전투 패널 프레임·HP/SAN 바·순서 바 칩 | `PartyBattleView` | 임시 단색 사각형 | 6칸 패널, 순서 칩 64px | 샘플 1장. 참고 `Docs/Review/` |
| 8-2 | 행동 메뉴·대상 선택 링 | 전투 | 임시 | 8-1 과 같은 세트 | 샘플 1장 |
| 8-3 | 주사위 d100 (머리 위) | 판정 연출 `DiceOverhead` | 임시 | 미정 | 레퍼런스 대기 |

## 미확인 항목 (에디터·실측 필요)

- 파비안 월드 스프라이트 실제 `Assets/...` 경로 (파일명 검색으로 못 찾음).
- 2-1 파비안 전투 스탠드 실제 크기, 4-1 주인공 대화 일러스트 실제 파일.
- 전투 무대 인물의 씬 노출 크기 (`Main.unity` 통독 금지 방침상 미확인).

## 정식 적용 때 반영할 검수 결과 (12-06 그래픽 세션 눈 검수)
- 배경: 15장 중 riverL 만 불투명 수정판 `BG/riverL_v1_op.png` 로 교체(riverD 물 투명은 물 레이어용이라 유지).
- 대화창 B(noline): 옛 검은 "Fabian" 이름표 제거, 화자 이름은 마닐라 탭(x14~62·y4~12) 위에 한 번만, 본문 첫 줄 이름 생략 가능. 대사 장면에서 화면 아래 1/4 검은 빈칸 금지(배경이 화면을 채우거나 박스를 맨 아래에 붙임).
- 전투 HUD: `UI/v4_hud_clean.png`(256x56) 사용, 초상은 x5~43·y5~46 칸에 코드로. 선택 괄호 위치 재조정.
- FX: 총구 화염(muzzle) x 0.7배.
- 파비안·동료 결손 모션: 무대에서 작아 디테일이 안 보임 → 파티 무대(DiceUX S0~S2) 인물 배율 확대로 해결.
- 스탠딩: 알버트 약 85% 작음 → 1/0.85 확대 또는 재생성.
- 결손 상태 그림 연결: 전투 무대 파비안이 결손이어도 양팔 그림 그대로 → 정식 적용 때 결손 상태별 전투 그림(`Fabian/battle/atk_*`)·정지(결손 세트, LimbSpriteSets.asset)를 LimbRuntime 상태에 연결(동료 `Party/limb/*` 도 같게). **[12-09 파비안 무대 정지/대기 연결 완료, 공격 포즈·동료는 미착수]**
