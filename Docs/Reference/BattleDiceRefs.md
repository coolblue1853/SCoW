# 전투·주사위 연출 레퍼런스 판 (12-05)

사용자 지시(`Docs/UserDirectives.md` 12-04): 지금 주사위·전투 UI 는 버리고 외부 좋은 예시를 요소별로 골라 다시 만든다.
방향: 선택은 다키스트 던전식 턴제, 싸움 화면은 림버스식으로 역동적(똑같이는 말고), 주사위는 캐릭터 머리 위 d10 두 개(d100, 라이브러리 오브 루이나 느낌).

## 고르는 법

- 요소 7개(①~⑦)마다 안이 2~4개 있다. **요소별로 안 번호만 골라 답하면 된다.** 예: "① 1-B, ② 2-A, ③ 3-C ..." 섞어 골라도 된다. 마음에 드는 안이 없으면 "없음 + 이유" 한 줄.
- 분류 두 가지: **참고만**(게임 연출·구조를 보고 SCoW 도트로 새로 그린다) / **에셋으로 가져올 수 있음**(보유·무료 에셋을 실제로 프로젝트에 넣는다. 가져오기 전 라이선스 재확인).
- 게임 아트·UI 는 **그대로 복제하지 않고 참고만** 한다. 구조·타이밍·읽히는 방식만 빌리고 그림은 SCoW 의 1921 아캄 도트 톤(`Game/ArtStyle.md`)으로 새로 그린다.
- "(기억, 확인 필요)" 표시는 이번 조사에서 확인하지 못한 기억 기반 서술이다. 링크는 검색 결과로 확인한 것과 기억 기반(표시)을 구분했다. 영상은 재생하지 않았고 URL 만 적었다.
- 선택 뒤 흐름: 사용자가 안 선택 → `Game/DiceUX.md`·`Game/BattleFxProfile.md` 갱신 → 시안(draft-board) → 반영.

## 보유·무료 에셋 요약 (SCoW 에 쓸 수 있는 것)

보유(`Reference/AssetInventory.md` 실측):
- **Damage Numbers Pro** — 이미 프로젝트에 있음. 피해 숫자 ③의 기본 수단.
- **DOTween(Pro)** — 이미 있음. 숫자 튕김·주사위 굴림·칩 팝 트윈.
- **Feel (More Mountains)** — 보유. 히트스톱·화면 흔들림·플래시(②). DOTween 과 역할 분담 필요.
- **Magic Slashes FX / Particle Pack** — 이미 `Assets/ThirdParty/MagicSlashesFX`. 타격 이펙트(②).
- **UI Particle Image** — 보유. 칩·숫자 주변 UI 파티클(③⑦).
- **Free Pixel Font - Thaleah** — 도트 숫자 폰트, 한글 미지원이라 숫자·영문 전용(③).
- **8-Bit Sfx / SoundBits / Pro Sound Collection** — 굴림·타격 효과음(①②).
- **2D Pixel - RPG Monsters Icon** — 이미 `Assets/ThirdParty/RPGMonstersIcon`(PPU 32). 적 아이콘, 상태 칩 소재로는 부족.

무료(링크는 검색 결과 확인, 라이선스·가격은 각 페이지에서 재확인):
- itch.io 도트 주사위 무료 목록: https://itch.io/game-assets/free/tag-dice/tag-pixel-art
- itch.io 주사위 무료 No AI 목록: https://itch.io/game-assets/free/tag-dice/tag-no-ai
- "Pixel Dice Pack CC0"(제목에 CC0 표기, itch.io 위 목록에서 검색). D10 포함 여부 미확인.
- "D20 dice by jonsperry" 64x64 d20 도트(.aseprite 포함, 페이웰 자유): https://jonsperry.itch.io/d20
- "36 Dice and Tokens Pixel Icons 32x32"(다면체 주사위·토큰, 무료 여부 목록에서 확인).
- Unity Asset Store 무료 도트 UI·아이콘:
  - Pixel UI Fantasy Free - RPG GUI Sampler(Unity 6.3+ UGUI): https://assetstore.unity.com/packages/2d/gui/pixel-ui-fantasy-free-rpg-gui-sampler-412098
  - Pixel Art Icon Pack - RPG (Cainos): https://assetstore.unity.com/packages/2d/gui/icons/pixel-art-icon-pack-rpg-158343
  - Simple Free Pixel art styled UI pack: https://assetstore.unity.com/packages/2d/gui/icons/simple-free-pixel-art-styled-ui-pack-165012
  - RPG icons free starter pack: https://assetstore.unity.com/packages/2d/gui/icons/rpg-icons-free-starter-pack-245521
  - (유료, 상태 아이콘 16x16 포함) Pixel Art RPG Icons Pack: https://assetstore.unity.com/packages/2d/gui/icons/pixel-art-rpg-icons-pack-236391
- 주의: 도트 주사위 d10 은 무료 팩에서 드물다. d10 두 개(십·일)는 직접 도트로 그릴 가능성이 크다(`Docs/GraphicsNeeds.md` 에 올릴 후보).

---

## ① 주사위 굴림 연출

**1-A. 라이브러리 오브 루이나 — 머리 위 주사위 슬롯 (참고만)**
- 출처: Library of Ruina (Project Moon). 위키: https://libraryofruina.wiki.gg/wiki/Stats , 규칙 가이드: https://steamcommunity.com/sharedfiles/filedetails/?id=2413676227
- 영상: 공식/팬 전투 플레이 영상은 YouTube 에서 "Library of Ruina combat" 검색(URL 미확인, 재생 안 함).
- 좋은 점: 캐릭터 위에 주사위 칸이 떠 있고 굴린 값이 숫자로 튀어 상대 값과 바로 비교된다. 위치 자체가 "누구의 굴림인가"를 알려 준다.
- SCoW 변경: 칸 대신 d10 두 개(십·일)를 머리 위에 띄우고, 값이 정해지면 합쳐 d100 한 값으로 읽히게 한다.
- 분류: 참고만.

**1-B. 발더스 게이트 3 — d20 화면 중앙 굴림 (참고만)**
- 출처: Baldur's Gate 3 (Larian). 공식: https://baldursgate3.game
- 영상: YouTube "BG3 dice roll" 검색(URL 미확인).
- 좋은 점: 굴림 전 DC 와 보너스가 먼저 보이고, 굴리고, 결과 단계(대성공·실패)가 크게 읽힌다. 확률을 알고 굴리는 긴장. (기억, 확인 필요)
- SCoW 변경: 화면 중앙이 아니라 머리 위로 축소. 판정 목표값과 보너스/페널티 가산은 같은 줄 아래에 둔다.
- 분류: 참고만.

**1-C. 디스코 엘리시움 — 판정 확률 표시 + 2d6 (참고만)**
- 출처: Disco Elysium (ZA/UM). 공식: https://discoelysium.com
- 영상: URL 미확인.
- 좋은 점: 굴리기 전에 성공 확률(%)을 선택지 옆에 보여 주고, 결과를 텍스트로 길게 서술한다. 굴림 자체보다 "서사"가 보상. (기억, 확인 필요)
- SCoW 변경: 확률은 하단 바(`Game/DiceUX.md`)에 이미 계획. 실패 문장은 CSV 대사에 얹는다.
- 분류: 참고만.

**1-D. 도트 주사위 에셋 (에셋으로 가져올 수 있음)**
- 출처: itch.io 무료 팩들(위 에셋 요약 링크). d20 64x64 jonsperry, "Pixel Dice Pack CC0", "36 Dice and Tokens Pixel Icons".
- 좋은 점: 도트 주사위 면 스프라이트가 바로 있어 굴림 애니의 프레임 소재로 쓴다.
- SCoW 변경: d10 이 부족하면 면 숫자를 직접 그린다. 팔레트 램프를 SCoW 것으로 재색칠.
- 분류: 에셋으로 가져올 수 있음(라이선스 확인 후).

## ② 전투 대결(맞붙기) 연출

**2-A. 라이브러리 오브 루이나 — 합(clash) (참고만)**
- 출처: Library of Ruina. 위키: https://libraryofruina.wiki.gg/wiki/Stats , 규칙: https://projectmoon.miraheze.org/wiki/LoR_Mechanics
- 좋은 점: 서로의 주사위가 맞붙어 높은 쪽이 이기고 낮은 쪽 값이 깎인다. 합 한 번마다 승패가 즉시 보이고 감정 코인(파랑 승·무, 빨강 패)이 쌓인다.
- SCoW 변경: 공격 d100 대 방어 d100 한 번 대결로 단순화(`Game/DiceUX.md` 계획). 승자 쪽으로 화면이 기울고 패자 주사위가 깨진다.
- 분류: 참고만.

**2-B. 림버스 컴퍼니 — 합 연출·컷인 (참고만)**
- 출처: Limbus Company (Project Moon). 공식: https://limbuscompany.com , 기존 분석 `Reference/LimbusReference.md`.
- 영상: YouTube "Limbus Company clash" 검색(URL 미확인).
- 좋은 점: 두 캐릭터가 화면 중앙에서 달려들어 맞부딪히고, 승자 코인이 뜨며 카메라가 흔들린다. 정적 화면이 아닌 "싸우는 몸"이 핵심. (기억, 확인 필요)
- SCoW 변경: 사용자 지시대로 너무 똑같이 하지 않는다. 대결 순간만 0.5초 줌·히트스톱, 나머지는 도트 2~3프레임 몸짓.
- 분류: 참고만(타격 이펙트는 보유 Magic Slashes FX + Feel 로 구성 가능).

**2-C. 슬레이 더 스파이어 — 단순 타격 후 의도 해소 (참고만)**
- 출처: Slay the Spire (Mega Crit). 공식: https://www.megacrit.com , 위키: https://slay-the-spire.fandom.com (기억, 확인 필요)
- 좋은 점: 짧은 돌진·흔들림·숫자로 끝나 반복해도 지루하지 않다. 속도가 곧 쾌적함.
- SCoW 변경: 대결 연출이 길어지지 않게 일반 전투는 1.0초 이내, 보스·위기만 길게.
- 분류: 참고만.

## ③ 피해 숫자

**3-A. Damage Numbers Pro (에셋으로 가져올 수 있음 — 이미 보유)**
- 출처: Damage Numbers Pro (Ekincan Aksoy), 프로젝트에 이미 있음. 스토어: https://assetstore.unity.com/packages/vfx/particles/damage-numbers-pro-168347 (기억, 확인 필요)
- 좋은 점: 풀링·크리티컬 별 프리팹·합산 표시까지 이미 들어 있다. 추가 비용 0.
- SCoW 변경: Thaleah 도트 폰트로 교체, 일반/치명/방어/SAN 피해를 색이 아닌 접두 기호로도 구분(색약).
- 분류: 에셋.

**3-B. 다키스트 던전 — 크게 붙는 짧은 숫자와 붉은 번쩍 (참고만)**
- 출처: Darkest Dungeon (Red Hook). 공식: https://www.darkestdungeon.com , 위키: https://darkestdungeon.wiki.gg (기억, 확인 필요)
- 영상: URL 미확인.
- 좋은 점: 피해는 대상 머리 위에 굵게 뜨고 치명타는 글씨·색·화면이 확 달라진다. 스트레스 피해는 별도 표기. (기억, 확인 필요)
- SCoW 변경: HP 피해는 빨강, SAN 피해는 보라, 막힘은 회색 괄호로 분리.
- 분류: 참고만.

**3-C. 림버스 — 큰 숫자 + 합 결과 직후 표기 (참고만)**
- 출처: Limbus Company. `Reference/LimbusReference.md` 참고.
- 좋은 점: 합 결과와 숫자가 한 호흡에 붙어 읽힌다. (기억, 확인 필요)
- SCoW 변경: 대결 승자 값을 크게, 최종 피해를 그 아래에 작게(두 단 표기).
- 분류: 참고만.

## ④ 순서(턴) 바

**4-A. 다키스트 던전 2 / 슬레이 더 스파이어 계열 — 상단 초상 줄 (참고만)**
- 출처: Darkest Dungeon II (Red Hook). 공식: https://www.darkestdungeon.com (기억, 확인 필요)
- 좋은 점: 화면 위 초상화가 순서대로 나열되고 현재 차례가 강조된다. 읽기 쉽고 공간이 적다. (기억, 확인 필요)
- SCoW 변경: 초상은 도트 얼굴 32px 칩. 현재 차례만 위로 8px 들림. 의도 없는 동료는 흐리게.
- 분류: 참고만.

**4-B. 라이브러리 오브 루이나 — 속도 주사위 순서 (참고만)**
- 출처: Library of Ruina. 위키: https://libraryofruina.wiki.gg/wiki/Stats (속도 주사위가 높은 순, 같으면 왼쪽부터)
- 좋은 점: 순서가 "굴린 속도 값" 자체라서 주사위와 순서가 하나의 언어로 통일된다.
- SCoW 변경: 행동 순서를 d10 속도 굴림 + 민첩 보정으로 정하고 바에 값 숫자를 붙인다(Q-DX 후보).
- 분류: 참고만.

**4-C. 파이널 판타지 X식 CTB 바 (참고만)**
- 출처: Final Fantasy X (Square). (기억, 확인 필요)
- 좋은 점: 다음 몇 차례가 미리 보여 계획이 선다.
- SCoW 변경: 4칸 미리보기까지만.
- 분류: 참고만.

## ⑤ 행동 메뉴

**5-A. 다키스트 던전 — 하단 스킬 줄 (참고만)**
- 출처: Darkest Dungeon. 공식: https://www.darkestdungeon.com
- 좋은 점: 화면 하단 가로 한 줄에 기술 아이콘 4~7개, 위치 조건(앞·뒤)이 안 되면 흐려진다. 선택 즉시 대상이 강조된다. (기억, 확인 필요)
- SCoW 변경: 행동 4개(공격·방어·도움·특수, `Game/GameplayGap.md`)로 줄이고 패드 4방향에 대응. 마우스·키보드·패드 3경로 같이.
- 분류: 참고만.

**5-B. 슬레이 더 스파이어 — 손패 카드 (참고만)**
- 출처: Slay the Spire. 공식: https://www.megacrit.com
- 좋은 점: 효과 수치가 카드에 그대로 적혀 선택 결과를 예상하기 쉽다.
- SCoW 변경: 카드 대신 행동 칩 위에 예상 확률·피해 범위 표시.
- 분류: 참고만.

**5-C. 인스크립션 — 전술 판 위 직접 조작 (참고만)**
- 출처: Inscryption (Daniel Mullins). 공식: https://www.devolverdigital.com/games/inscryption (기억, 확인 필요)
- 좋은 점: 메뉴 대신 판 위 물체를 눌러 행동한다. 연출·몰입이 크다. 1921 오컬트 탁자 톤과 맞음.
- SCoW 변경: 메뉴는 하단 줄 유지하되 선택 중 배경을 어둡게 해 탁자 위 촛불 느낌만 가져온다.
- 분류: 참고만.

**5-D. 무료 도트 UI 에셋 (에셋으로 가져올 수 있음)**
- 출처: Pixel UI Fantasy Free(위 링크)·Simple Free Pixel art styled UI pack. 
- 좋은 점: 슬롯·프레임·버튼이 바로 있다. 단 판타지 톤이라 아캄 탐정 호러와는 색을 바꿔야 한다.
- 분류: 에셋(프레임 틀만 가져와 재색칠).

## ⑥ 적 의도 표시

**6-A. 슬레이 더 스파이어 — 머리 위 의도 아이콘 (참고만)**
- 출처: Slay the Spire. 공식: https://www.megacrit.com
- 좋은 점: 적 머리 위 아이콘 하나로 공격/방어/강화가 읽히고 숫자가 피해량이다. 의도 시스템의 표준.
- SCoW 변경: 아이콘은 도트 16px 기호(발톱·방패·눈), 숫자는 d100 목표 기준값("대결 목표 62"). 광기 시 일부 아이콘이 "?"로 가려지게(SAN 연동).
- 분류: 참고만.

**6-B. 라이브러리 오브 루이나 — 속도 주사위가 대상 지정 (참고만)**
- 출처: Library of Ruina. 위키: https://libraryofruina.wiki.gg/wiki/Stats
- 좋은 점: 적 주사위에서 아군 칸으로 선이 이어져 "누가 누구를 노리는가"가 한눈에 보인다.
- SCoW 변경: 가는 선은 얇은 점선, 3칸 대열이라 선 겹침이 적다.
- 분류: 참고만.

**6-C. 다키스트 던전 2 — 적 다음 행동 일부 공개 (참고만)**
- 출처: Darkest Dungeon II. (기억, 확인 필요)
- 좋은 점: 정보를 일부만 공개해 긴장과 예측의 균형을 잡는다.
- SCoW 변경: 6-A 와 병용해 정보 공개량을 조사(정찰) 성공 단계에 연동.
- 분류: 참고만.

## ⑦ 상태이상 칩

**7-A. 슬레이 더 스파이어 — 체력바 아래 작은 아이콘+숫자 (참고만)**
- 출처: Slay the Spire. 위키: https://slay-the-spire.fandom.com (기억, 확인 필요)
- 좋은 점: 아이콘 + 중첩 수치 한 칸이 간결하다. 마우스 올리면 설명 툴팁.
- SCoW 변경: 16px 칩, 패드 선택 시 설명이 HintBar 에 뜬다.
- 분류: 참고만.

**7-B. 다키스트 던전 — 초상 아래 상태 아이콘 줄 (참고만)**
- 출처: Darkest Dungeon. 위키: https://darkestdungeon.wiki.gg (기억, 확인 필요)
- 좋은 점: 출혈·중독·스턴 등이 색 코딩된 아이콘으로 캐릭터 발 밑에 나란히 뜬다. 지속 턴 수가 숫자로.
- SCoW 변경: 출혈·공포·광기·부상(`Game/LimbLoss.md`)을 같은 줄에. 색 + 모양 병용(색약).
- 분류: 참고만.

**7-C. 무료 도트 상태 아이콘 에셋 (에셋으로 가져올 수 있음)**
- 출처: itch.io "RPG Status & Ability Icons - 120 Buffs, Debuffs, Skills (32x32)"(검색 결과에 있으나 무료 여부 미확인, itch.io 에서 제목으로 검색), Cainos "Pixel Art Icon Pack - RPG"(무료): https://assetstore.unity.com/packages/2d/gui/icons/pixel-art-icon-pack-rpg-158343
- 좋은 점: 출혈·독 등 기본 아이콘을 바로 확보.
- SCoW 변경: CoC 특화(광기·공포·미신) 아이콘은 없어 직접 그린다(`Docs/GraphicsNeeds.md`).
- 분류: 에셋.

---

## 영상 URL 상태

- 영상은 이번 조사에서 확인하지 않았다. 요소별 영상은 사용자가 고른 안에 한해 다음 단계에서 URL 을 확정한다(재생 금지 규칙).

## 종합 후보 조합 (총괄 추천, 선택 아님)

- ① 1-A+1-D, ② 2-A+2-B(짧게), ③ 3-A, ④ 4-A, ⑤ 5-A, ⑥ 6-A, ⑦ 7-B+7-C.
- 근거: 사용자 지시(다키스트식 선택 + 림버스식 대결 + 머리 위 d10)와 보유 에셋 재활용 최대. 사용자 선택이 우선.

## 출처 (검색 확인)

- https://itch.io/game-assets/free/tag-dice/tag-pixel-art
- https://itch.io/game-assets/free/tag-dice/tag-no-ai
- https://libraryofruina.wiki.gg/wiki/Stats
- https://projectmoon.miraheze.org/wiki/LoR_Mechanics
- https://steamcommunity.com/sharedfiles/filedetails/?id=2413676227
- https://assetstore.unity.com/packages/2d/gui/pixel-ui-fantasy-free-rpg-gui-sampler-412098
- https://assetstore.unity.com/packages/2d/gui/icons/pixel-art-icon-pack-rpg-158343
