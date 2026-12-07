# 신체 손상·절단 시스템 설계 (LIMB-1)

사용자 요청(11-27): 신체 절단 시스템으로 이목을 끌 것. 결손에 따라 그래픽도 달라져야 한다.
범위: 기획·설계만(코드 없음). 수치는 전부 **초안**이며 플레이테스트 조정 대상(미검증).
**11-30 개정:** 11-28 결정(0-0절)에 맞춰 1~8절을 9부위·통짜 스프라이트 기준으로 다시 썼다. 11-27 원안(머리·몸통 8부위, 레이어·스티커)은 git 이력에 있다.

## 0-0. 11-28 사용자 결정 (범위 축소)

| 항목 | 11-28 결정 |
|---|---|
| 결손 대상 | **양손·양팔·양다리 + 얼굴은 눈·혀만**. 머리·몸통 결손은 없다 |
| 부위(임시 가정) | 9칸: `HandR, HandL, ArmR, ArmL, LegR, LegL, EyeR, EyeL, Tongue`. 손 = 손목 아래, 팔 = 팔꿈치 위. 팔 Lost 면 같은 쪽 손도 Lost (Q-LIMB-9) |
| 혀 | 혀 결손 = 대화가 온전히 진행되지 못하는 패널티. 구현은 후순위. 단계는 Hurt·Lost 두 개 (Q-LIMB-10) |
| 머리·몸통 | 부위 굴림에서 제거. 중상은 기존 HP 피해만 남는다. `MaxHpPenalty`·머리·몸통 보정·"Torso 로 고정" 재굴림은 삭제 |
| 그래픽 방식 | **결손 상태별 통짜 스프라이트를 전부 새로 그린다.** 스티커·레이어·앵커 표 폐기. 전환 애니 없이 세트 즉시 교체 |
| 파비안 기준 | `Docs/ArtCandidates/Fabian/noline/1_lineonly.png`(키 54px·64 캔버스·폭 22px) |
| 그리는 범위 | 35상태 전부가 아니라 **게임에 필요한 조합만**(5-2 세트 목록). 안 그린 조합은 가장 가까운 세트로 대체(5-3) |
| 부상·불구 | 별도 스프라이트 없음, HUD·코드 연출(Q-LIMB-11). 예외: 목발(2-6-1)·휠체어(2-6-2) |
| 얼굴 | 눈·혀 그림은 **사용자가 직접** 그린다(PixelLab 대상 아님). 눈 결손 = 눈을 감고 피가 흐르는 표현(안대 아님) |
| 빈도 판단 | Lost 하나에 같은 부위 중상 3회가 필요하다. Lost 2곳 이상은 매우 드물다. 한 부위 결손 세트가 가장 중요 |

## 0. 결정 요약

| 항목 | 결정 |
|---|---|
| 참고 범위 | "부위 손상이 능력·전투·탐색에 영향"이라는 장르 메커니즘만 참고. 부위·수치·연출은 SCoW 고유(CoC 7판 중상·응급처치 + 1921년 아캄 탐정 호러) |
| 부위 | 9칸: 오른손·왼손·오른팔·왼팔·오른다리·왼다리·오른눈·왼눈·혀 (1절) |
| 단계 | 0 멀쩡 / 1 부상 / 2 불구 / 3 절단. 혀는 부상·절단만, 눈은 한쪽만 절단 가능 |
| 발생 | **중상**(한 번에 MaxHp 절반 이상 피해 = 7판 Major Wound)과 적 대성공 피격에서만 부위를 굴린다 |
| 대상 | 파비안은 9칸 전체. 동료(알버트·메이브)는 손·팔·다리 6칸만, **절단 없음**(불구 상한) |
| 이동 | 다리 상태가 이동 모드(정상·B·A·C·W)를 정하고 속도·달리기·교환·도주를 바꾼다(2-3) |
| 적 부위 공격 | 넣는다(후순위 L8). 적 부위는 별도 `EnemyPart` (3절) |
| 난이도 | 새 게임 기본 "표준". "순화"(절단 없음)·"끔". 구세이브는 키가 없으므로 **끔 = 결손 없음**으로 열린다 (4절) |
| 그래픽 | 통짜 스프라이트 세트 약 11종(5절). 상태 → 세트 키는 순수 함수가 정하고 View 는 키대로 교체만 한다(6절) |

연결 문서: `CocDesign.md`, `Party.md`(3인 전투·쓰러짐·세이브), `Architecture.md`(GameState·저장), `BattleFxProfile.md`, `ArtStyle.md`, `Docs/GraphicsNeeds.md`, `Docs/ArtCandidates/Fabian/RECIPE.md`.

## 1. 부위 모델

### 1-1. 부위와 단계

```
enum LimbPart  { HandR, HandL, ArmR, ArmL, LegR, LegL, EyeR, EyeL, Tongue }   // 정수 0~8, 이 순서 고정
enum LimbState { Sound = 0, Hurt = 1, Crippled = 2, Lost = 3 }
```

| 단계 | 의미 | 되돌림 | 표시 |
|---|---|---|---|
| Sound | 멀쩡 | - | - |
| Hurt 부상 | 타박·열상·골절 의심. 기능 소폭 하락 | 시간 경과로 자연 회복(2-6) | HUD 아이콘·코드 연출(절룩임 등) |
| Crippled 불구 | 부러짐·깊은 열상·시력 손상. 기능 크게 하락 | 응급처치로 악화 정지, 병원 치료로 Hurt. **방치하면 영구 고착(Perm)** | HUD 아이콘·코드 연출 |
| Lost 절단 | 부위 상실 | **되돌릴 수 없음**. 의수·의족·목발·휠체어로 보완만 | 통짜 스프라이트 세트(5절) |

부위별 허용 단계와 불변식:

| 부위 | 허용 단계 | 규칙 |
|---|---|---|
| HandR/HandL | Sound·Hurt·Crippled·Lost | 손 단독 Lost 가능 |
| ArmR/ArmL | 동일 | **팔 Lost 이면 같은 쪽 손도 Lost 로 자동 설정**(Q-LIMB-9). 반대는 아님 |
| LegR/LegL | 동일 | |
| EyeR/EyeL | 동일, 단 **둘 다 Lost 불가**(남은 눈은 Crippled 상한, Q-LIMB-3) | 완전 실명은 판정·그래픽 폭발 위험 |
| Tongue | **Sound·Hurt·Lost 만**(Crippled 없음) | Hurt → 다음 중상에서 곧바로 Lost (Q-LIMB-10) |

`LimbSet` 은 값이 바뀔 때마다 **정규화**한다(팔 Lost ⇒ 같은 쪽 손 Lost). 저장 로드 직후에도 같은 정규화를 거친다.

### 1-2. 원인

| 원인 | 조건 | 결과 |
|---|---|---|
| 적 공격 중상 | 한 번의 피격 피해 >= `ceil(MaxHp / 2)` (7판 중상). 파비안 평균 MaxHp 52 → 임계 26. **심해인 반격(최대 30)만** 임계를 넘고 혼혈(10~15)은 못 넘는다 → 절단은 드물다 | 부위 1곳을 굴려 **+1 단계**(2-1) |
| 적 대성공 피격 | 적 판정이 대성공(현행 `Critical Success`, CocDesign R-2 수정 뒤 Extreme)이고 피해는 임계 미만 | 부위 굴림, 단 **Hurt 까지만**(Sound→Hurt) |
| 함정 | 하수도 철창·톱니·낙석 `LimbTrap` 데이터(부위·단계·회피 판정). L7 | 판정 실패 시 지정 부위 +1~2 단계 |
| 이벤트 | 스토리 장면 `limb.step` 효과. 필수 진행 장면에는 쓰지 않음 | 지정 부위 +n 단계 |
| 광기 자해 | 광기 단계 3 발현 시 낮은 확률 `SelfHarm`(HP -5) | 무작위 손·팔·다리 **Hurt 한정**(암시 톤) |
| 쓰러진 자를 또 맞힘 | `Party.md` 4-7 | 즉시 Fallen, 부위 굴림 없음 |

피격 부위 가중치(`EnemyDef.LimbWeights`, int 9개, 순서 = `LimbPart` 정수, **합 100**, 공격 종류별 덮어쓰기):

| 공격 | HandR | HandL | ArmR | ArmL | LegR | LegL | EyeR | EyeL | Tongue | 합 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 기본 | 12 | 12 | 14 | 14 | 17 | 17 | 5 | 5 | 4 | 100 |
| 찢기(손톱·물어뜯기) | 16 | 16 | 16 | 16 | 10 | 10 | 6 | 6 | 4 | 100 |
| 던진 돌 | 8 | 8 | 8 | 8 | 10 | 10 | 18 | 18 | 12 | 100 |

동료 굴림은 눈·혀 가중치를 0 으로 보고 나머지로 재정규화한다(2-7).

**재굴림:** 굴린 부위가 더 올라갈 수 없으면(이미 Lost, 마지막 눈의 상한, 순화 모드의 Lost 금지, 이미 Lost 인 손 등) **최대 3회 다시 굴린다.** 그래도 안 되면 **부위 굴림을 취소**한다. 취소하면 HP 피해만 남고 단계 변화·SAN 충격·`BattleEvent.Limb` 가 없다(Q-LIMB-15).

## 2. 규칙

### 2-1. 단계 진행

| 현재 → 중상 | 결과 |
|---|---|
| Sound → | Hurt |
| Hurt → (혀 외) | Crippled |
| Hurt → (혀) | Lost |
| Crippled → | Lost (표준). **순화 모드는 Crippled 유지 + 해당 전투 종료까지 해당 행동 불가 1턴** |

- 팔 Lost 는 같은 쪽 손을 Lost 로 끌고 간다(`LimbHit.CascadedHand`). 충격 판정·`Bleeding` 은 **1회**만 한다(팔 기준).
- Lost 직후 `Bleeding`: 전투 중 해당 행위자 차례 시작마다 HP -5. 응급처치(의술) 성공 또는 **전투 종료로 자동 지혈**. 동료가 지혈을 도울 근거(`Party.md` 5-4).
- 모드별: 끔 = 부위 기록 없음(HP 피해만), 표준 = 위 표, 순화 = Lost 불가(혀는 Hurt 상한).

### 2-2. 능력치·기능 보정

보정은 **목표치에 더하는 정수**(`SkillMod`). 하한 5, 상한은 기존 90 클램프(CocDesign R-3 수정 전). 보너스·페널티 다이스(Q-C3)에 의존하지 않는다.

| 부위 | 영향 기능 | Hurt | Crippled | Lost | 계산 |
|---|---|---:|---:|---:|---|
| 손(R·L) | 손재주, 맨손, 근접, 사격, 던지기, 응급처치(의술) | -5 | -10 | -25 | 한 손 행동: **덜 다친 쪽**의 (손+팔) 합. 다른 쪽도 Crippled 이상이면 추가 -10. 양손 행동: 더 다친 쪽 기준 |
| 팔(R·L) | 완력(Str) 및 위 기능에 가산 | -5 | -15 | -15 | 팔 Lost 는 손도 Lost 이므로 **한 쪽 합계 -40**(= 11-27 원안 팔 Lost -40) |
| 다리(R·L) | 회피, 수영, 은신, 도주 | -5 | -15 | -30 | 두 다리 **합산**, 하한 -50. 보조(목발·휠체어)가 있으면 합산을 절반으로 |
| 눈(R·L) | 관찰, 사격 | -5 | -10 | -20 | 두 눈 합산(최대 -30, 둘 다 Lost 불가) |
| 혀 | 화술, 설득 | -10 | - | -30 | **후순위·미구현**. L0 은 표만 두고 호출처 연결은 L5 이후. 대사 선택지 잠금은 별도(Q-LIMB-10) |

- 기능 ID 는 builder 가 `Rollet.cs` 목표치 계산부에서 실제 문자열을 확인해 표에 대응시킨다(추측 금지).
- 적용 위치는 **한 곳**: 목표치 산출 직후 `LimbRules.SkillMod(set, skillId, twoHanded)` 를 더한다. 호출처마다 즉석 보정 금지(CocDesign R-7).
- 수치는 11-27 원안 값을 손/팔로 나눈 것이다(미검증, Q-LIMB-18).

### 2-3. 전투 행동 제한과 이동

**무기 손.** 무기 `Hands`(데이터 추가): 한 손 = 단검·권총·리볼버·던지기(돌·화염병). 양손 = 소총·산탄·도끼·배트.
- 한 쪽이 **사용 가능**하려면 그 쪽 손·팔이 모두 Crippled 미만(Hurt 이하)이어야 한다. `UsableHands(set)` = 사용 가능한 쪽 수(0~2).
- 사용 가능한 손이 1개뿐이면 **양손 무기 불가**. 한 쪽이 Crippled 이상이면 재장전 2턴.
- 사용 가능한 손이 0개면 **무기·던지기·응급처치 불가**(Guard·Swap·Run·Calm 만).
- 갈고리 의수(손 Lost 쪽 장착)는 한 손 무기는 못 쥐나 양손 무기 **받침**으로 인정(-10 추가).
- 목발 보유·사용(이동 모드 A) 중엔 양손 무기 불가(한 손이 목발). 휠체어(W)도 양손 무기 불가(Q-LIMB-17).

**2-3a. 양팔 결손 무기 규칙(12-05 사용자 지시, 피어 앤 헝거식).** 구현 `Core/Rules/Limb/LimbWeapon.cs`(`WeaponUseOf`·`BodyStrikeOf`·`WeaponSkillMod`), 어댑터 `LimbRuntime`, 메뉴 `LimbMenuGate.RefreshAttackMenu`·파티 `PartyBattleDirector.Add`.
- 쓸 수 있는 손(UsableHands)이 0개(양팔·양손이 Crippled 이상): **무기(검·총·던지기) 전부 `Blocked`**, 사유 "양손을 쓸 수 없어 무기를 쥘 수 없다". 근접 공격은 **맨몸 공격**으로 대체: 다리가 하나라도 있으면 발차기, 다리가 없으면 물어뜯기, 혀도 없으면 박치기. 피해는 맨손과 같은 1D3(`BattleDamage.Hit1D3`), 목표치는 손 보정 대신 발차기만 다리 보정, 물어뜯기·박치기는 0. 응급처치·재장전은 기존대로 손 필요.
- 손이 1개뿐이면 **두손 무기는 한손 대체(`OneHandSub`)**: 막지 않고 목표치 `OneHandSubMod = -15`(페널티 다이스 1개 상당, 임시 가정 Q-LIMB-20). 한 손 기준(덜 다친 쪽) 보정을 쓴다. 목발(A)·휠체어(W)로 한 손이 막힌 경우도 같은 대체(이전엔 불가였음, 이 지시로 바뀜). 갈고리 받침이면 감점 없이 `Normal`.
- 플레이어·동료가 같은 규칙(`BattleField.Disarmed`가 파비안 `Limb.Set`·동료 `Limb.Companions` 를 본다). 적은 현재 무기·팔 결손 상태가 없어(`EnemyPart` 는 조준 효과뿐) 규칙은 같은 `LimbSet` 을 줄 때 그대로 적용된다(테스트 `EnemyLimbSet_FollowsSameRule`).
- 메뉴: 솔로는 공격 하위 메뉴에서 검·사격·던지기 버튼을 CanvasGroup 으로 잠그고(마우스·키보드·패드 같은 경로) 사유 한 줄(`LimbReason`)을 보이며 무술 버튼 이름을 발차기 등으로 바꾼다. 파티는 Attack 이 맨몸 공격 이름, Shoot 은 회색 + 사유. 새 문구는 `LimbText`(I2 키 Limb_Body_*·Limb_Weapon_*, 기존 키 불변). 모드 끔은 전부 통과.
- 세이브 키 추가 없음(기존 LimbSet 에서 계산).
- 남음: 동료 한손 대체 감점은 Core 자동 굴림에 아직 미반영(게이트·맨몸 공격만), 맨몸 공격 연출 그래픽(`ArmsOut` 발차기·물어뜯기 모션)은 그래픽 세션 몫.

**이동 모드 `LegMode`.** 다리 Lost 수와 보조 소품(`limb.item.*`)으로 결정한다.

| 모드 | 조건 | 월드 달리기 | 빠른 걷기 | `SpeedFactor` | 교환(Swap)·도주 |
|---|---|---|---|---|---|
| Normal | 다리 Lost 0 | 가능 | - | 두 다리 곱(아래) | 가능 |
| B | 한쪽 Lost + 목발 없음 | **불가**(입력은 걷기로) | 없음 | 0.70 x 반대 다리 계수 | **불가** |
| A | 한쪽 Lost + 목발 보유 | **불가**(달리기 입력 = 빠른 걷기) | 있음 | 0.85 x 반대 다리 계수 | 가능, 도주 판정 `DEX x SpeedFactor` |
| C | 양쪽 Lost + 휠체어 없음 | 불가 | 없음 | 0.40 (하한 예외) | **불가** |
| W | 양쪽 Lost + 휠체어 보유 | 불가 | 없음 | 0.75 | 가능, 도주 판정 `DEX x 0.75` |

- 다리 계수: Sound 1.0, Hurt 0.95, Crippled 0.85. Normal 은 두 다리 곱. 목발 보유 시 **Hurt·Crippled 감소분의 절반을 돌려준다**(Normal 모드도, 단 그림은 정상 세트 + 코드 연출, 5-3). 하한 0.50(C 제외).
- 월드 걷기 속도 = 정상 걷기 x `SpeedFactor`. 달리기 입력: `CanRun` 이면 기존 달리기 x `SpeedFactor`, 아니면 `HasFastWalk` 일 때 **정상 걷기 x `SpeedFactor`**(빠른 걷기, 정상 달리기보다 느림), 아니면 걷기.
- 모드 A 의 일반 걷기는 `WalkSlowMul`(0.8)을 더 곱한다(빠른 걷기와 구분. Q-LIMB-17).
- **전투 게이지 속도**는 감소분의 절반만: `GaugeFactor = 1 - (1 - SpeedFactor) / 2`(`Party.md` 4-4 `StepGauge`).
- 하수도·지도 이동 시간(타임카운트)은 **바꾸지 않는다**(시간 압박 규칙 불변).

**기타.** 눈 한쪽 Lost: 2-2 의 사격·관찰만 줄고 시선 SAN 공격(`SanAttack`) 피해는 그대로. 솔로 전투는 같은 규칙, HP<=0 즉시 게임오버(Q17).

PT 3인 전투: `BattleField.ValidTargets`/`Resolve` 에서 `LimbRules.CanUse(set, ActionKind, weaponHands)` 를 질의해 행동 메뉴를 비활성화(회색+사유 한 줄). 동료도 같은 규칙.

### 2-4. 탐색·대화·월드

| 영역 | 규칙 |
|---|---|
| 월드 이동 | 2-3 의 `MoveProfile`. 사다리·계단 지점은 2-6-2 의 W 예외 |
| 하수도 시야 | 눈 한쪽 Lost 시 시야 마스크 반경 -10%(Crippled -5%). SEWER-1 S3 `SewerVision` 이 있을 때 연결 |
| 탐색 판정 | 2-2 의 SkillMod. 동료 도움·대신 판정(`Party.md` 3절)은 동료 자신의 보정을 받음 |
| 선택지 | `requires: limb.handFree >= 1` 같은 조건 키로 "한 손이 필요한" 행동(사다리·자물쇠·상자)을 막는다. `handFree` = `UsableHands`. **필수 진행 경로는 막지 않는다**: 결손 없이도 열리는 대체 경로(동료·시간·다른 단서)를 둔다 |
| 대화 | 눈 Lost·눈에 띄는 절단은 NPC 첫 대면 대사 한 줄 반응(`Limb_*` 대사 데이터, 사용자/스토리 담당이 작성, 지어내지 않음). 혀 Hurt·Lost 의 대화 패널티는 후순위(Q-LIMB-10) |
| 엔딩 | 에필로그에 결손 한 줄(`Limb_Epilogue_*`). 결말 분기는 바꾸지 않음 |

### 2-5. SAN 충격

| 사건 | 판정 | 성공 | 실패 |
|---|---|---:|---:|
| 불구(Crippled)가 됨 | SAN 판정 | 0 | 5 |
| 절단(Lost)이 됨(팔 Lost 의 연쇄 손 Lost 는 별도 판정 없음) | SAN 판정 | 5 | 10 |
| 혀 Hurt | 없음 | - | - |
| 동료가 불구·절단(불구 상한)되는 것을 봄 | 파비안 SAN 판정(개별) | 0 | 5 |
| 자신의 자해 | 광기 규칙 | 광기 자체의 손실 | |

- SAN 판정은 기존 `Rollet` SAN 체크 재사용. 손실량은 위 표 값을 쓰는 새 호출(`SanityLoss` 형태, `CocDesign.md` 4절). 연결 전까지는 기존 3칸 룰렛을 그대로 쓰고 손실량만 넘긴다.
- 한 번에 10 이상 손실 + INT 실패 → 전투 광기 `BoutKind`(`Party.md` 4-6) 발작 조건이 된다.
- 같은 부위의 두 번째 충격에는 판정 없음(적응). 새 부위만 판정(`limb.seen.<part>`).

### 2-6. 시간·치료·보조 소품 (1921년 소품)

| 항목 | 규칙 |
|---|---|
| 자연 회복 | Hurt 는 **4 타임카운트**(1일) 지나면 Sound. 비밀기지 휴식(Q-S2) 1회 = 2 타임 단축 |
| 응급처치 | 의술 판정(`Party.md` 5-4). 성공: Hurt 회복 시간 절반, **Crippled 의 `Untreated` 해제**, Lost 지혈. 붕대(`Gauze`) 1개 소비. 붕대 없으면 -20 |
| 고착(Perm) | Crippled 가 `Untreated` 로 **8 타임카운트** 지나면 영구 불구. 병원이 못 고치고 소품으로만 보완 |
| 병원 치료 | 병원(Kate, 낮에만): 시간 1 소모 + 치료비. 판정 없이 Crippled → Hurt(1회 한 부위). 비용은 "재산" 개념이 있으면 사용(Q-LIMB-5) |
| 절단 | 치료 불가 |
| 목발 | 2-6-1. 세이브 `limb.item.crutch` |
| 휠체어 | 2-6-2. 세이브 `limb.item.wheelchair` |
| 갈고리 의수 `Hook` | 손 Lost: -25 → -15, 양손 무기 받침(-10), 한 손 무기·맨손 불가 |
| 나무 의수 `WoodHand` | 손 Lost: 보정 -25 → -22, 외관 보정(화술 -5 면제). 전투 효과 거의 없음 |
| 의족 `Peg` | 다리 Lost: 합산 -30 → -15, 목발과 **택일 아닌 교체**(`Peg` 면 모드 B 의 `SpeedFactor` 0.85 로 취급, 손 점유 없음). 착용 그림은 없다(Q-LIMB-11) |
| 안대 `Patch` | 눈 Lost: 능력 변화 없음, 대화 반응 감소. 순수 외형 |
| 획득 | 기존 상점 UI 재사용. 목발·휠체어는 상점이 아닌 병원 진료 중 획득. 임시 가정: 병원 = 붕대, 총포상(잡화) = 의수·의족·안대. 4일 게임이라 절단 후 구입은 1회 방문으로 끝나게(Q-LIMB-5) |

- 지팡이 `Cane` 는 11-30 에 **삭제**했다. 병원이 주는 것은 목발 하나(2-6-1).
- 되돌릴 수 없는 것: 절단, 영구 불구. 회복되는 것: 부상, 방치 전의 불구.
- 소품 ID·I2 키(`Limb_*`)는 **추가만**.

### 2-6-1. 병원 목발과 다리 결손 2단계 (11-28)

목발은 갑자기 나타날 수 없다. 다리 결손 직후는 목발 없는 모습(B), 병원에서 얻은 뒤 목발 모습(A).

| 단계 | 조건 | 월드 표현 | 규칙(2-3) |
|---|---|---|---|
| B | 한쪽 다리 Lost, 목발 없음 | 무릎 아래 결손·바짓단 묶음. 작대기 없이 한 다리로 아파하며 버팀. 걷기는 숙인 채 작게 깡충 | 달리기 불가, 교환·도주 불가 |
| A | 한쪽 다리 Lost + 목발 보유 | 목발(**잘린 다리 쪽**에 짚음)로 절룩이며 걷는다. 달리기 없음, 걷기·빠른 걷기만 | 달리기 입력 = 빠른 걷기 |

병원 획득(임시 가정, Q-LIMB-12):
- 다리 중 하나라도 Hurt 이상이면 진료 대화에 "목발을 받는다" 선택지. 진료 1회에 포함(시간 추가 없음).
- 한 번 받으면 유지. 세이브 키 `limb.item.crutch`(Flag) **추가**, 구세이브는 미보유.
- 다리가 Lost 가 아니면(Hurt·Crippled) 목발은 규칙(속도 일부 회복)에만 쓰이고 **그림은 정상 세트**다. 목발 짚은 정상 다리 세트는 그리지 않았다(5-3).
- 문구는 지어내지 않는다. `Limb_Crutch_*` 새 I2 키로 자리만 만든다.
- 11-28 불합격: 작대기 짚고 서기(`legS_base1c`, "너무 당당하다"). B 에 작대기 없음.

### 2-6-2. 양다리 절단과 병원 휠체어 (11-28 사용자 아이디어, 검토 단계)

| 단계 | 조건 | 월드 표현 | 이동(2-3) |
|---|---|---|---|
| C | 양다리 Lost, 휠체어 없음 | 앉은 자세 대기, 팔로 바닥을 기기 | `SpeedFactor` 0.40, 달리기 없음, 교환·도주 불가 |
| W | 양다리 Lost + 휠체어 | 1920년대 나무 휠체어, 바퀴 굴리기 | 0.75, 달리기 없음 |

- 획득: 병원 진료 중 양다리 Lost 면 휠체어를 준다(진료 1회 포함). `limb.item.wheelchair`(Flag) **추가**.
- 한쪽만 Lost 면 목발, 양쪽이면 휠체어. 한쪽 Lost + 목발 상태에서 반대쪽도 Lost 되면 휠체어를 받기 전까지 C.
- **위험(미결, Q-LIMB-13):** 사다리·계단에서 휠체어로 못 간다. 임시 가정: 그 지점에서 휠체어를 두고 C(기기)로 바꿔 지나간 뒤 다시 탄다(연출만). 또는 동료 부축 컷.
- 양다리 + 팔/손 Lost 의 기기·휠체어 모습은 그려지지 않았다. 5-3 대체 규칙을 따르고 그림 요청은 Q-LIMB-16 에 둔다.
- 정상↔결손, B↔A 등 어떤 전환도 전환 애니 없이 즉시 교체.

### 2-7. 동료

- 동료 `PartyMember` 도 `LimbSet` 보유(키 `party.<id>.limb.<part>`, 6절). **손·팔·다리 6칸만** 굴린다(눈·혀 가중치 0 → 재정규화).
- **절단 불가**(Crippled 상한). 팔·다리 Crippled: 해당 행동 -25 + **전투 후 `Recovering` 1 타임**(`Party.md` 4-7). Perm 고착 없음(병원 권장 대사만).
- 동료는 그래픽 변형이 없다(오버레이 폐기). 표시는 HUD 아이콘·초상 틴트 같은 코드 연출만(Q-LIMB-18).
- 동료는 이동 모드 B~W 에 들어가지 않는다(Lost 불가).

## 3. 적 쪽 부위 공격 (추천: 넣는다, 후순위 L8)

적 부위는 플레이어 `LimbPart` 와 **별개 enum `EnemyPart { Head, Arm, Leg }`**(`EnemyDef.Parts`)이다. 11-28 플레이어 머리 제거와 무관하다.

| 항목 | 내용 |
|---|---|
| 추천 | 새 행동 `Aimed`(조준), 부위 3종(머리·팔·다리), 근접·사격·던지기에 적용 |
| 근거 | (1) `BATTLE-BAL-1`/Q-BAL1: 적 HP(혼혈 54·심해인 104)가 높아 HP 깎기만으로는 승산이 낮다. 조준은 HP 외의 수단 (2) 부상이 쌍방 규칙이 되어 "싸우지 말고 피하라" 톤 유지 (3) 대열 전투에서 "누구를 먼저 막나" 판단이 생긴다 |
| 비용 | `EnemyDef.Parts`, 판정 -50%, 행동 1개. 적 그래픽 변형은 **없이** 시작(아이콘·피 튐 이펙트만) |
| 판정 | 기능 목표치의 **절반** 성공 시 부위 효과, 실패해도 일반 명중 판정 한 번은 인정(실패 시 빗나감, 행동 소모) |

| 적 부위 | 효과(전투 종료까지, 중첩 없음) |
|---|---|
| 머리 | 적 시선 공격(`SanAttack`) 2턴 불발, 적 명중 -10 |
| 팔 | 적 `AttackDamage` x0.7(반올림) |
| 다리 | 적 게이지 속도 x0.8, 파비안 도주 판정 +1 보너스 다이스(미결 시 +20 목표치) |

- `Parts` 가 빈 적(보스·`SanAttack` 면역)은 `Aimed` 메뉴 숨김. 끔 모드도 숨김.
- 순수 C#: `BattleCommand` 에 `AimPart`(`EnemyPart?`, 기본 null) 추가. 기존 호출 불변.

## 4. 출시작 호환·난이도 옵션

| 항목 | 규칙 |
|---|---|
| 구세이브 | `GameState` 에 `limb.*` 키가 없다 = 전부 Sound·`limb.mode` 0(끔)·목발/휠체어 미보유. `SchemaVersion` 1 유지, `SaveMigrator` 변경 없음(`SaveCodec` 가 새 키를 그대로 저장·복원, `Party.md` 6절과 같은 근거) |
| 새 게임 | `limb.mode = 1`(표준). 캐릭터 생성 화면에 3택(표준·순화·끔) + 한 줄 설명 |
| 설정 | **슬롯(GameState)별**. 진행 중에도 **더 쉬운 쪽으로만**(표준→순화→끔). 끔에서 켜기는 안내 팝업과 함께 허용(현재 부위는 모두 Sound 로 시작) |
| 끔의 의미 | 부위 굴림·SAN 충격·`Aimed`·결손 대사 모두 없음. 월드·전투는 출시판과 동일 |
| 되돌리기 | 모드를 낮추면 기존 Lost 는 그대로 유지하되 기능 보정은 Crippled 값. 결손 스프라이트 유지. 끔으로 내리면 모든 보정 해제 + **View 는 정상 세트·이동 Normal** |
| I2·ES3 | 새 키 `Limb_*` 만 추가. 기존 키 불변(`CodeStyle.md` 3절) |

난이도 근거: 출시작 유저의 기존 세이브를 원치 않게 어렵게 하지 않고, 새 게임은 "이목을 끄는 요소"가 기본값으로 켜지게 한다. 영구 손실이 불편한 유저에겐 순화·끔(장르 관례).

## 5. 그래픽 요구

### 5-1. 방식 요약

- 결손 상태마다 **통짜 스프라이트 세트**를 새로 그린다(PixelLab, 매번 사용자 허락, 사용자 검토 후 적용). 레이어·스티커·앵커 표·정적 오버레이 약 75장은 폐기됐다.
- 한 세트 = 정지 + 대기·걷기 (+ 달리기 또는 빠른 걷기). 조합은 필요한 것만 그린다.
- 스프라이트는 오른쪽 향함 + flipX. 다리는 앞·뒤 두 벌이라 flip 해도 맞다. 팔·손은 화면 쪽 한 벌뿐이라 왼쪽을 보면 잃은 쪽이 해부학적으로 반대가 된다(빈 소매는 늘 화면 쪽). 그래서 세트는 R/L 이 아니라 **near/far**(화면 가까운 쪽/먼 쪽)로 키를 둔다. near ↔ R/L 대응은 `LimbSpriteTable` 데이터 한 곳에서만 정한다(Q-LIMB-16).
- 부상·불구·의수·의족·목발 짚은 정상 다리는 별도 그림 없음(Q-LIMB-11). 눈·혀 그림은 사용자가 직접(PixelLab 아님).
- 동료·NPC·적은 대상 아님. 전투 초상·대화 일러스트의 눈 결손 얼굴은 사용자 그림 요청으로 `GraphicsNeeds.md` 에 쌓는다.

### 5-2. 합격한 세트 목록 (11-28, 경로 `Docs/ArtCandidates/Fabian/limb/`, 게임 미적용)

세트 키(`SetKey`)는 6절 표의 값이다. 재생 ms 는 `RECIPE.md` 기준.

| SetKey | 가린 부위 | 정지 | 대기 | 걷기 | 빠른 걷기·달리기 |
|---|---|---|---|---|---|
| `Sound` | 없음 | (기존 파비안) | 기존 | 기존 | 기존 달리기 |
| `ArmsOut` | 양팔(+양손) | `arm2_still` | `a2idle_1` 170ms | `a2walk_1` 120ms | 달리기 `a2run_2` 90ms |
| `ArmN` | near 팔(+손) | `limb/grab_1/f4`(기준 자세) | `limb/idle_1` | `limb/walk_1`(8프레임) | 없음 |
| `LegB_N` | near 다리 | `legB_still` | `lidle_7`(6프레임 170ms) | `lwalk_2`(8프레임 120ms) | 없음(달리기 불가) |
| `LegB_F` | far 다리 | `legF_still` | `fidle_1`(7프레임 170ms) | `fwalk_1`(8프레임 120ms) | 없음 |
| `LegA_N` | near 다리 + 목발 | `legA_still` | `aidle_3`(8프레임 150ms) | `awalk_5c`(7프레임 130ms) | 빠른 걷기 `afast_2c`(8프레임 100ms) |
| `LegA_F` | far 다리 + 목발 | `legFA_still2` | `faidle_2` 150ms | `fawalk_5c` 150ms | 빠른 걷기 `fawalk_3c` 100ms |
| `LegC` | 양다리(기기) | - | `l2idle_4` | 기기 `l2crawl_1c` | 없음 |
| `LegW` | 양다리 + 휠체어 | `wheel_still` | `widle_6` 170ms | 굴리기 `wroll_5` 130ms(제자리) | 없음 |
| `ArmLeg_B` | 팔(+손) + 다리, 목발 없음 | `armleg_still` | `alidle_1` | 깡충 `alwalk_1` | 없음 |
| `HandLeg_B` | 손 + 다리, 목발 없음 | `handleg_still2` | `hlidle_2` | 깡충 `hlwalk_2` | 없음 |
| `HandN` *(12-07 추가)* | near 손 | `hgrab_1/f4` | `hidle_1` 170ms(추정) | `hwalk_1` 120ms(추정) | 달리기 `hrun_2` 90ms(추정) |
| `HandF` *(12-07 추가)* | far 손 | `handL_still` | `lhidle_1` f2~f8 170ms | `lhwalk_1` 120ms | 달리기 `lhrun_2` 90ms |
| `ArmF` *(12-07 추가)* | far 팔(+손) | `armL_still` | `lidleA_1` 170ms | `lwalkA_1` 120ms | 달리기 `lrunA_2` 90ms |
| `ArmLeg_A_F` *(12-07 추가)* | far 팔(+손) + far 다리 + 목발 | `alc_still` | `acidle_1` 170ms | `acwalk_1` 150ms | 없음 |

- 12-07: 위 4키는 `LimbSpriteTable.Rows` 끝에 덧붙였다(기존 11키 순서·값 불변). `ArmN` 행에 달리기가 추가됐다(`run_2` f1~f8 90ms). 손/팔 결손은 이제 정확한 세트(HandN·HandF·ArmF)를 고른다(전엔 ArmN·ArmsOut 대체). 월드 입력은 걷기까지만 있어(Q-LIMB-19) 달리기 칸은 데이터다. 그림 위치 `Assets/Sprite/Player/Fabian/<원본이름>/`. near 팔+near 다리+목발(`ArmLeg_A_N`)은 그림이 없어 미제작(5-3 대체).
- `LegC`·`LegW` 의 기기·굴리기는 걷기 슬롯으로 취급한다.
- 걷기 2종(`awalk_5c`·`fawalk_5c`)은 앞으로 걷게 생성한 뒤 프레임 전체를 옮겨 제자리로 맞췄다.
- `ArmN` 달리기는 12-07 `run_2` 로 채웠다.
- **측면 정보 부족(Q-LIMB-16):** `ArmLeg_B`·`HandLeg_B`·`ArmN` 의 near/far 와, 목록의 "왼다리/오른다리" 와 near/far 의 대응은 기록에 없다. L6 에서 이미지 확인 후 `LimbSpriteTable` 에 채운다. 그 전엔 임시로 `ArmLeg_B`·`HandLeg_B` 를 near 팔·near 다리 기준으로 둔다.
- 미확정 후보(픽셀렙 추천): 양손 없음, 한 팔 + 반대 손 없음(Q-LIMB-14).

### 5-3. 대체 규칙 (Q-LIMB-14, 11-28 보강)

그리지 않은 상태에 도달하면 가장 가까운 세트로 대체한다. `LimbSpriteTable` 이 세트별 "그려진 결손 마스크"를 가지고, 아래 순서로 고른다.

1. **잃은 부위가 다시 보이면 안 된다.** 후보 세트가 가린 마스크가 실제 결손 마스크를 **포함(superset)** 해야 한다. 팔 세트는 손도 가린 것으로 본다(팔 Lost 후보는 손 Lost 요구를 채움, 반대는 아님). 결손을 더 많이 그린 세트(손 대신 팔)나 목발 없는 B 세트로 내려가는 것은 허용.
2. 허용 후보 중 점수가 낮은 세트: **다리 불일치 > 팔 불일치 > 손 불일치** 순(사전식). 다리 불일치: 요구 모드와 세트의 다리 모드(Normal/B/A/C/W)가 다르면 가산, 단 A→B·W→C 로 내려간 것이 가장 가볍고 그 외(그린 것보다 다리를 더 잃은 세트 등)는 무겁다. 팔 불일치 = 실제로는 멀쩡한데 가린 팔 수, 손 불일치도 같다.
3. 동점이면 `LimbSpriteTable` 의 행 순서(5-2 표 순서).
4. 포함하는 후보가 없으면(예: 양팔 + 다리 Lost, 양다리 + 팔 Lost) 가려지지 않은 결손 수가 가장 적은 세트를 고르고 `Exact=false`, `Uncovered > 0` 로 표시한다. View 는 경고 로그 1회 + 그림 요청(`GraphicsNeeds.md`).
5. 요청 걸음(gait)이 세트에 없으면 달리기 → 빠른 걷기 → 걷기 → 대기 순으로 내려간다.

예: 손 하나만 Lost → far 손이면 `ArmN`(near 팔만 결손)은 far 손이 보이므로 금지, `ArmsOut`(양팔) 허용. Hurt·Crippled·목발 보유(다리 Lost 없음) → `Sound`.

## 6. 순수 C# 엔진 인터페이스 (Core/Rules, `SCoW.Core.Rules`, UnityEngine 참조 없음)

새 파일(`BattleEngine.cs` 불변, `Party.md` 4-8 방식): `Core/Rules/Limb/LimbPart.cs`, `LimbSet.cs`, `LimbRules.cs`, `LimbMove.cs`, `LimbSpriteTable.cs`(스프라이트 키 표 + `ResolveVisual`), `LimbDefs.cs`, 테스트 `Tests/EditMode/LimbRulesTests.cs`·`LimbSpriteTests.cs`. 난수는 기존 `IRng`, 피해식은 `DiceExpr`.

```csharp
namespace SCoW.Core.Rules {
  public enum LimbPart { HandR, HandL, ArmR, ArmL, LegR, LegL, EyeR, EyeL, Tongue }
  public enum LimbState { Sound = 0, Hurt = 1, Crippled = 2, Lost = 3 }
  public enum LimbMode { Off = 0, Standard = 1, Mild = 2 }
  public enum LimbCause { EnemyMajor, EnemyCritical, Trap, SelfHarm, Event }
  public enum LimbAid { None, Hook, WoodHand, Peg, Patch }     // 손·다리·눈 한 칸당 하나
  public enum LegMode { Normal, B, A, C, W }
  public enum Gait { Idle, Walk, Fast, Run }                   // C·W 의 기기·굴리기는 Walk 슬롯

  public sealed class LimbSet {
    public bool IsParty;                                       // true 면 Lost 불가, 눈·혀 굴림 제외
    public bool HasCrutch { get; set; }                        // limb.item.crutch
    public bool HasWheelchair { get; set; }                    // limb.item.wheelchair
    public LimbState Get(LimbPart p);
    public bool IsPerm(LimbPart p); public bool IsUntreated(LimbPart p);
    public int SinceTime(LimbPart p);                          // 마지막 악화 timeCount
    public LimbAid AidOf(LimbPart p);
    public void Set(LimbPart p, LimbState s, int timeCount);   // 테스트·로드용. 호출 뒤 정규화(팔 Lost => 같은 쪽 손 Lost)
    public int UsableHands { get; }                            // 손·팔 모두 Crippled 미만인 쪽 수 0~2
    public LimbSet Clone();
  }

  public readonly struct LimbHit {
    public LimbPart Part; public LimbState Before, After;
    public bool Bleeding, CascadedHand, Cancelled; public int Rerolls;   // Cancelled: 재굴림 실패, 변화 없음
  }
  public readonly struct LimbTrap { public LimbPart Part; public int Steps; public int AvoidTarget; }

  public readonly struct MoveProfile {
    public LegMode Mode; public float SpeedFactor;
    public bool CanRun, HasFastWalk, CanSwap, CanFlee; public float WalkSlowMul;   // A: 0.8, 그 외 1.0
  }
  public readonly struct LimbVisual {
    public string SetKey;                                      // 5-2 표의 SetKey
    public Gait Gait;                                          // 세트에 실제로 있는 걸음(대체 후)
    public bool Exact; public int Uncovered;                   // Uncovered: 가려지지 않은(다시 보이는) 결손 수
  }

  public static class LimbRules {
    public static bool ShouldRoll(LimbMode mode, int damage, int maxHp, bool enemyCritical);
    // 가중치 9개(합 100). 상한 불가 부위는 최대 3회 재굴림, 그래도 안 되면 Cancelled 로 반환(Torso 같은 고정 없음)
    public static bool TryPickPart(LimbSet set, int[] weights9, LimbMode mode, IRng rng, out LimbPart part, out int rerolls);
    public static LimbHit Apply(LimbSet set, LimbPart part, int steps, LimbMode mode, int timeCount);
    public static int SkillMod(LimbSet set, string skillId, bool twoHanded);
    public static MoveProfile Move(LimbSet set);               // 2-3 표. SpeedFactor/CanRun/모드 판정의 단일 출처
    public static float SpeedFactor(LimbSet set);              // Move(set).SpeedFactor 의 편의 래퍼
    public static float GaugeFactor(LimbSet set);              // 1 - (1-SpeedFactor)/2
    public static bool CanUse(LimbSet set, ActionKind kind, int weaponHands);   // 손 규칙 + Move().CanSwap/CanFlee
    public static (int onSuccess, int onFail) ShockLoss(LimbHit hit);           // 2-5 표. 새 부위만 판정
    public static void Tick(LimbSet set, int timeCount);       // 자연 회복·Perm 고착, 시간 경과 시 1회
    public static bool FirstAid(LimbSet set, LimbPart p, bool success, bool hasGauze);
    public static bool HospitalTreat(LimbSet set, LimbPart p, int timeCount);   // Crippled -> Hurt
    public static bool HospitalGivesCrutch(LimbSet set);       // 다리 중 하나라도 Hurt 이상
    public static bool HospitalGivesWheelchair(LimbSet set);   // 양다리 Lost
    public static string LegacySummary(LimbSet set);
  }

  public static class LimbSpriteTable {
    // 상태 -> 스프라이트 세트 키. 표(5-2)는 데이터, 못 찾으면 5-3 대체 규칙. 끔 모드 처리는 View(호출자가 Off 면 호출 안 함)
    public static LimbVisual ResolveVisual(LimbSet set, Gait requested);
    public static bool HasSet(string setKey);
  }
}
```

연결점(어댑터, View 쪽):

| 위치 | 연결 |
|---|---|
| `PartyBattleRules`/`BattleFieldActions.cs`(적 공격 피해 적용부, 273·283줄 근처) | 피해 확정 후 `ShouldRoll → TryPickPart → Apply` → `BattleEvent` 신규 타입 `Limb`(부위·단계, Cancelled 면 발행 안 함). `EnemyDef.LimbWeights`(데이터 추가, 기본값 1-2 표) |
| `BattleManager`(구 View) | `BattleEvent.Limb` 수신 → 소리·텍스트·`PlayerHitted*` 후 `LimbSpriteView.Refresh()`. 피격 연출(`BattleFxProfile.md`)은 불변 |
| `Rollet.cs` 목표치 산출 | `SkillMod` 더하기 한 곳 |
| `BattleField.ValidTargets`·행동 메뉴 | `CanUse` |
| `BattleTimeline.StepGauge` | `GaugeFactor` |
| 월드 이동 입력(`CanRun`·`HasFastWalk`) | `Move(set)` 로 속도·달리기 입력 변환. 월드 속도 곱은 이 한 곳 |
| 월드 파비안 스프라이트 | `LimbSpriteView`(새 View): 상태 변화·이동 입력 때 `ResolveVisual` → 세트 교체. 전환 애니 없음 |
| 시간 경과(`TimeManagere`·`TimeCount` 증가 지점) | `Tick` 1회 |
| 대사 조건·효과 | 조건 `limb.<part>.state`, `limb.handFree`, 효과 `limb.step:<part>:<n>`. onEnter 문법은 builder 가 `Architecture.md` 2-4 로 확인 |
| 병원·상점 | `HospitalGivesCrutch`·`HospitalGivesWheelchair` 로 선택지 노출, 수령 시 아이템 Flag set |

GameState 새 키(**추가만**, `FlagKeys`/`CounterKeys` 상수화). 머리·몸통 키는 만들지 않는다(출시된 적 없음).

| 종류 | 키 | 값 |
|---|---|---|
| Counter | `limb.mode` | 0 끔 / 1 표준 / 2 순화. 없으면 0 |
| Counter | `limb.<part>` | `LimbState` 정수. `<part>` = handr, handl, armr, arml, legr, legl, eyer, eyel, tongue. 없으면 0 |
| Counter | `limb.<part>.since` | 마지막 악화 `timeCount` |
| Flag | `limb.<part>.perm` / `.untreated` | 영구 고착 / 불구 방치 중 |
| Text | `limb.aid.<part>` | 소품 ID(`hook`/`woodhand`/`peg`/`patch`). 없으면 없음 |
| Flag | `limb.item.crutch` | 목발 보유. 없으면 false |
| Flag | `limb.item.wheelchair` | 휠체어 보유. 없으면 false |
| Counter | `party.<id>.limb.<part>` | 동료 부위(손·팔·다리만). 없음 = Sound |
| Flag | `limb.seen.<part>` | 해당 부위 충격 판정 완료 |

- `SaveCodec` 는 `Flags`/`Counters`/`Texts` 를 일반 레코드로 기록하므로 코드 변경 없이 저장된다. 로드 후 `LimbSet` 은 `GameState` 에서 **재구성 + 정규화**(사본을 따로 저장하지 않음).
- 전투 중 `Bleeding` 은 저장하지 않는다(전투 중 저장 금지, `BusyRules`).
- 이 문서의 11-27 `limb.support`(`cane`/`crutch` Text)는 쓰지 않는다. 목발은 Flag.

## 7. 함정

- `Rollet.cs` 상한 90 클램프(R-3)와 하한 5 는 SkillMod 합산 **뒤**에 적용한다.
- 팔 Lost ⇒ 손 Lost 정규화를 `Set`·로드·`Apply` 모두에서 거친다. 정규화를 빼면 팔만 Lost 인 상태가 생기고 5-3 의 손 마스크가 어긋난다.
- near/far ↔ R/L 대응은 `LimbSpriteTable` 한 곳. flip 되면 near 쪽이 바뀐다.
- 중상 임계 = `ceil(MaxHp/2)`. `MaxHp` 는 부위로 줄지 않으므로 순환 문제 없음(몸통 `MaxHp` 감소 삭제).
- 심해인 반격 최대 30 이 임계 경계라 `MaxHp` 60 이하면 항상 중상. `BATTLE-BAL-1` 과 함께 본다.
- 동료 Lost 불가 때문에 파비안과 규칙이 다르다. 도움말에 명시.
- 끔 모드 로드 시 `limb.<part>` 값이 남아 있으면 View·`Move` 호출자가 Sound·Normal 로 취급(데이터 보존, 다시 켜면 복원).
- 이동 모드가 바뀔 때(목발 획득, 두 번째 다리 Lost) 달리기 키를 누르고 있는 중이면 즉시 걸음을 바꾼다(키 상태 캐시 금지).
- 새 UI 문구는 I2 `Limb_*` 새 키만. 한글은 글꼴에 글리프가 있을 때만(`SaveText.IsKorean` 패턴).
- 입력은 마우스·키보드·패드 3경로(설정·치료·소품 수령). `gamepad-always`.

## 8. 단계·검증

| 단계 | 내용 | 검증 기준(프로브) |
|---|---|---|
| L0 **완료(11-30)** | 순수 엔진 `LimbSet`·`LimbRules`·`LimbSpriteTable`·`LimbDefs`·`EnemyDef.LimbWeights`·EditMode 테스트(`Assets/Script/Core/Rules/Limb/`, 테스트 65개 통과). 문서와 다른 점: `TryPickPart`·`Apply` 에 선택 인자 `cap`(대성공 Hurt 상한) 추가, 한 손 행동 "다른 쪽도 Crippled" = 양쪽 손·팔 중 최악이 모두 Crippled 이상, 완력 = 두 팔 합, 다리 절반 = 정수 나눗셈(0 쪽), `FirstAid` 의 Hurt 단축은 부위당 1회(저장 안 함), 병원 목발·휠체어는 이미 보유하면 false, 근 = 오른쪽 임시(Q-LIMB-16) | ①`ShouldRoll` 경계(임계 -1/임계/+1, 모드 3종) ②가중치 표 3종 합 100, `TryPickPart` 시드 고정 1만 회 분포 ±3% ③`Apply` 단계 전수: 혀는 Crippled 건너뛰고 Lost, 팔 Lost 는 같은 쪽 손 Lost(`CascadedHand`), 마지막 눈 Lost 금지, 순화는 Lost 금지, 동료는 눈·혀 굴림 0 ④재굴림 3회 후 `Cancelled`(변화 없음) ⑤`SkillMod`(손+팔 합, 팔 Lost 한 쪽 -40) 표 전수 ⑥`Move`: Normal·B·A·C·W 의 `SpeedFactor`·`CanRun`·`HasFastWalk`·`CanSwap`·`CanFlee`, 목발 보유 Hurt/Crippled 의 절반 회복, 하한 0.5(C 제외), `GaugeFactor` ⑦`UsableHands`·`CanUse` ⑧`Tick` 4/8 타임 경계 ⑨**`ResolveVisual`**: 5-2 표의 정확 상태 11종 `Exact`, 손/팔/다리 결손 마스크 전수(64x4 아이템 조합)에서 포함 세트가 존재하면 `Uncovered==0`, 존재하지 않으면 최소 `Uncovered`(브루트포스 오라클과 일치), Hurt·Crippled·목발만 보유는 `Sound`, 걸음 대체 사슬. 테스트 통과 + 콘솔 에러 0 |
| L1 **완료(11-30)** | GameState 키·`SaveCodec` 왕복·구세이브(`Core/State/LimbStore.cs`: `LimbKeys`·`LimbStore` Load/Save/LoadParty/SaveParty/GetMode/SetMode, `LimbSet.LoadAll` 일괄 로드, 테스트 15개 `LimbStoreTests`). 문서와 다른 점: Sound 부위는 since 를 저장하지 않고 perm·untreated 도 지운다(Sound 값은 읽을 때 무시), 범위 밖 단계·모드는 Sound·끔으로 읽음, 소품 ID `woodhand` 는 `LimbAid.WoodHand`, `limb.seen.*` 키 이름만 정의(쓰기는 L3), 동료는 손·팔·다리 카운터만 | 새 키(`limb.item.*` 포함) 슬롯 저장→로드 동일, 키 없는 구 슬롯 로드→전부 Sound·mode 0·목발/휠체어 없음, 임의 키 정렬 무관. 로드 정규화(팔만 Lost 로 저장된 슬롯도 손 Lost). 슬롯 목록 `ReadMeta` 불변 |
| L2 **완료(11-30)** | 판정·전투·월드 연동(`SkillMod`·`CanUse`·`GaugeFactor`·`Move`). 어댑터 `Core/State/LimbRuntime.cs`(끔이면 보정 0·가능·배율 1), `Rollet.SetRollet`·`BattleRollet.SetBattleRollet` 에서 목표치 합산(선택 인자 `weaponHands`, "???" 판정 제외), `BattleField.ActionGate`/`GaugeFactorOf` 훅(파티 전투 파비안만), 솔로 메뉴 `LimbMenuGate`(CanvasGroup 회색·선택 불가), `Player.Move` 속도 배율, 도주 목표치 `DEX x SpeedFactor`. 월드엔 달리기 키가 없어 이동 입력 하나를 달리기 입력으로 보며(B 걷기 x0.7, A 빠른 걷기 x0.85 모두 같은 식), A 의 일반 걷기 `WalkSlowMul` 은 걷기 전용 입력이 생길 때 연결. 실측: 속도 끔 14.0, B 9.8, A 11.9, C 5.6. 파티 전투 예측 확률(PreviewAttack)은 보정 전 값(미연결) | 손 Crippled 세팅 후 사격 목표치 -10(양쪽이면 -20) 확인, 양손 무기 메뉴 회색, 다리 Lost 도주·교환 불가(B), 목발 보유(A) 도주 가능, 월드 속도 B 0.7배·A 빠른 걷기 0.85배·C 0.4배(실측 시간), B 에서 달리기 입력이 걷기로 처리 |
| L3 **완료(11-30)** | 피격 연동 + SAN 충격. 순수 `Core/Rules/Limb/LimbBattle.cs`(전투 한 판의 상태: `Resolve`·`Seen`·`Bleeding`·`StaggerPending`, `LimbAttackKind`, `PickResult`, `LimbRules.TryPickPartEx`), `BattleField.Limb` 훅(`EnemyHit` 피해 뒤 `LimbHitOnLeader`, `BeginTurn` 출혈·순화 행동 불가, `Settle` 지혈), `BattleEventKind.Limb`(Value 인코딩 `BattleEvent.LimbValue`)·`Bleed`, 어댑터 `LimbRuntime.BeginBattle/EndBattle`(끔이면 null, 종료 때 부위·`limb.seen.*` 한 번 기록), 솔로 `BattleManager.DamagePlayer`(룰렛 없이 자동 SAN 판정), `EnemyDef.LimbWeights` 는 `LimbDefs.DefaultWeights` 와 같은 배열로 통합·`EnemyDef.LimbAttack`(찢기·던진 돌 덮어쓰기, 솔로 던진 돌은 `Thrown`). 순화 모드: Crippled 부위가 중상을 또 입으면 단계 유지 + 자기 다음 차례 1회 건너뜀(Q-LIMB-20). 테스트 `LimbBattleTests` |  시드 고정 시뮬: 심해인 반격 30 → 부위 1곳 단계+1, `BattleEvent.Limb` 1건, SAN 판정 1회. 혼혈 15 → 굴림 없음. 재굴림 취소 시 이벤트·SAN 없음. 순화·끔 분기 |
| L4 **완료(11-30)** | UI. 순수 `Core/Rules/Limb/LimbModeRules`(화면 순서 표준·순화·끔, `CanChange`: 진행 중은 쉬운 쪽·끔에서 켜기만, 생성 화면은 free)·`LimbChange.Diff`(부위 변화, 팔 Lost 연쇄 손 제외), 어댑터 `LimbRuntime.TrySetMode`. View: `IntelBodyTab`(수첩 "몸" 탭, 할 일 키로 할 일 -> 몸 -> 닫기, 끔이면 탭 없음, 실루엣 코드 사각형 임시), `LimbToast`(limb.* 키 변화를 다음 프레임에 비교해 한 줄 토스트, 연출·패널 중 `KeywordNotice.CanShowToast` 규칙으로 미룸, 전투 중 `SetBattle` 로 미룸, 키워드 토스트 바로 아래, 끔이면 없음), 솔로 SAN 충격 결과 토스트(Q-LIMB-22, 룰렛 없음), 설정 게임 탭 "신체 손상" 행(`SettingsView.Limb.cs`, 막힌 값은 건너뜀, 게임 탭 행 간격 축소), 캐릭터 생성 첫 화면 선택 띠(`CharacterCreateController`, 기본 표준, W 로 맨 아래 항목, A/D·LB/RB·클릭), 문구 `LimbText`(키 이름 Limb_*, I2 에셋은 안 건드리고 SaveText/ObjectiveBoard.Pick 관례). 문서와 다른 점: 끔에서 켜기 "안내 팝업" 대신 토스트 한 줄, 켜도 저장된 부위는 그대로(원래 Sound), 타이틀(진행 게임 없음)에서는 설정 행이 "-" 로 잠김 | 스크린샷으로 9부위 단계 표시, 패드·키보드만으로 모드 변경, 토스트가 대사·전투 UI 와 안 겹침. 혀 칸은 Hurt·Lost 만 |
| L5 **완료(11-30, 일부 넘김)** | 순수 `Core/Rules/Limb/LimbCare.cs`(응급처치 목표치·대상·병원 진료·`ClearSeenOnRecovery`), `LimbRuntime`(`OnTimeAdvanced`·`FinishFirstAid`·`TryClinicVisit`·`BuyBandage`), `LimbTimeKeeper`+View `LimbClock`(timeCount 변화 때 `Tick` 1회, 끔이면 무동작), 신규 키 `limb.<part>.aided`(Hurt 응급처치 1회 기록), 병원 `HospitalClinic`(케이트 "판정" 칸, 낮에만·끔이면 칸 없음), 응급처치는 수첩 몸 탭(부위 클릭 / W·S + E, 판정 subject `LimbAid`). 넘김: 소품(의수·의족·안대) 상점 항목, 혀 보정 연결, 동료 응급처치 | EditMode `LimbCareTests` 16개, 플레이 모드 GameState 직접 세팅(Tick·Perm·병원·목발·붕대). 수첩 몸 탭 스크린샷은 사망 화면이 가려 미확인 |
| L6 **View 완료·그림 미적용(11-30)** | 스프라이트 세트 교체 View(`LimbSpriteView`) + `LimbSpriteTable` near/far 데이터. 구현: `Assets/Script/Character/LimbSpriteView.cs`(Player.Start 가 AddComponent, 씬 불변, LateUpdate 로 Animator 스프라이트를 덮어씀·limb.* 키 변화·자세·방향 변화 때만 `ResolveVisual`), 그림 칸 `LimbSpriteSets`(ScriptableObject, `Assets/Resources/Limb/LimbSpriteSets.asset`, (SetKey, 자세 Still/Idle/Walk/Fast/Run) 33칸에 frames 비움·frameMs·원본 이름 note), `LimbSpriteTable.ResolveVisual(set, gait, facingLeft)`(왼쪽 보면 near = 왼쪽). 월드 이동 = 걷기 요청(Q-LIMB-19), 대화·조작 불가 = Still 칸. 칸이 비면 기존 스프라이트 유지 + 개발 빌드에서만 빨간 틴트·`[LIMB]` 라벨. 끔·Sound 는 무변경. 미적용: 합격 그림(사용자 손질 뒤 칸에 넣기), 전투·초상·대화 | 임시 그림(색 사각형·기존 후보 시트)으로 부위 상태를 바꿔 월드에서 세트가 즉시 교체되는지(전환 애니 없음) 스크린샷. 정지·대기·걷기·달리기·빠른 걷기 입력별 걸음 변환, flip 시 near/far 가 맞는지, 5-3 대체(예: far 손만 Lost → `ArmsOut`)에서 잃은 부위가 다시 보이지 않는지. 합격 세트를 실제 시트로 교체하는 작업은 사용자 그래픽 검토 후(ART-2 연계) |
| L7 **완료(11-30, 엔진·어댑터·테스트, 장면 배치는 안 함)** | 순수 `Core/Rules/Limb/LimbHazard.cs`(`ApplyTrap`·`ApplyStep`·`SelfHarm`), `LimbRuntime.TriggerTrap/StepPart/TrySelfHarm/AttachCompanions/RecoverCompanion`, 효과 DSL `limb.step:부위,n`(`LimbStep`, `GameStateAccess.State`), `LimbBattle.Companions/ResolveCompanion/CompanionNeedsRecovery`(동료 피격 굴림: 눈·혀 제외·Crippled 상한·SAN 충격 없음), `BattleField.Settle` 동료 Crippled → Recovering(Value 0), 복귀 시 Crippled → Hurt, Rollet 광기 단계 3 뒤 자해 훅. 하수도에는 위험 지점이 없어(조사 지점 5곳은 모두 단서) `LimbTrap` 은 연결하지 않음. 테스트 `LimbHazardTests` 18개 | 이벤트·함정·광기 자해·동료 `LimbSet` | 함정 판정 실패 시 지정 부위 +n, 광기 자해 Hurt 한정, 동료 절단 불가·눈/혀 제외, 동료 Crippled → `Recovering` |
| L8 **완료(11-30)** | 적 부위 조준: 순수 `Core/Rules/Limb/EnemyPartRules.cs`(`EnemyPart` 머리·팔·다리, 목표치 1/2, 효과 3종), `EnemyDef.Parts`(기본 3종·빈 배열이면 숨김), `BattleCommand.AimPart`(근접·사격 지시에 붙임, 새 ActionKind 없음), `BattleEventKind.EnemyPart`. 파티: `PartyBattleDirector` 메뉴 `Aimed`/`Aimed Shot`->대상->부위 메뉴(Back). 솔로: `Battle/LimbAimMenu.cs` 가 씬 수정 없이 Attack 버튼 복제(조준 버튼 + 부위 2x2 패널), `BattleManager.AimWrap/AimedPoint`. 끔·Parts 빈 적은 줄 자체가 없고 엔진도 Invalid(난수 0). 문구 `LimbText` Limb_Aim_*. 시뮬 `LimbAimTests.Balance_SoloAimPolicies_WritesTable`: E1 솔로 392(끔)/391(표준)->팔 397·다리 395·머리 391·연속 397 (/400), E3 162->191·181·162·197. | 판정 1/2, 3종 효과, Parts 빈 적 메뉴 숨김, 끔에서 숨김, 시뮬(PT-7)으로 솔로 E1 승률 변화 측정 |
| L9 **완료(11-30)** | 통합: 구세이브·끔 동일성·표준 흐름·리뷰. 구세이브: `LimbCompatTests` 3개(limb.* 없는 초·중·후반 상태 3종, 메모리 SaveCodec)로 끔·결손 없음·모든 진입점 무쓰기·재저장 바이트 동일 확인. 끔 동일성: 골든 12종(LIMB 이전 생성, 변경 없음)·EditMode 711 통과 + 끔 모드 플레이(하수도 25걸음·솔로 전투)에서 limb.* 키 0·세이브 파일 불변. 표준 흐름: 목발(속도 0.85)·휠체어/의족(0.75) 상태 하수도 걷기가 끔과 같은 경로로 막힘 없이 진행, 전투 Guard 는 항상 가능. 리뷰: reviewer-arch·code 필수 없음. 도구 `Assets/Editor/LimbFlowDriver.cs` | 구세이브 3종 로드 정상, 끔 모드 플레이가 출시판과 동일(엔진 골든 + 플레이 불변식), 필수 리뷰 반영 |

- 각 단계마다 컴파일·EditMode 테스트·`unity-verify`. 확인 못 하면 커밋 메시지·문서에 "미검증".
- L0~L1 은 그래픽 없이 가능. L6 은 사용자 검토 전 임시 그래픽.

**L9 남은 미검증(11-30):** (1) LIMB 도입 전 커밋(58bc71b)의 플레이 로그와 글자 단위 비교는 못 했다(작업 트리·두 번째 에디터 없이 옛 코드를 돌릴 수 없어, 같은 시점에 만든 변경 없는 골든 12종과 끔 모드 불변식으로 대체). (2) 타이틀 -> 새 게임 -> 엔딩 전 구간 실플레이는 안 했다(하수도 구간·솔로 전투만). (3) 표준 모드 전투 종료 직후 부위 토스트, 몸 탭 마우스 클릭, 광기 자해·동료 실플레이, 연속 이동 걷기 프레임. (4) 하수도 사다리 Q-LIMB-13: 사다리는 대사 선택(movement 막힘 없음)이라 휠체어를 두고 가는 연출이 코드에 없고, 진행은 막히지 않는다. (5) 함정·`limb.step` 장면 배치·의수·의족·안대 상점 미연결, 그림 칸 33개와 뒤쪽 팔 세트는 사용자 결정 대기. (6) 리뷰 권장: `LimbSpriteTable.PopCount` 음수 무한 루프 방어, `EndStaggerTurn` Invoke 중복 방어, LimbToast 증분 비교.

## 9. 미결 (임시 가정 → `Docs/OpenQuestions.md` Q-LIMB-*)

Q-LIMB-1 기본 난이도, -2 중상 임계, -3 양눈 실명 금지, -4 동료 절단 금지, -5 치료·소품 획득처·비용, -6 Perm 시한, -7 적 부위 공격, -8 그래픽 방식(해결), -9 손/팔, -10 혀, -11 부상·불구 표시, -12 병원 목발, -13 휠체어, -14 대체 규칙, **-15 재굴림 실패 시 굴림 취소(11-30)**, **-16 세트 near/far·미확인 측면·빠진 그림(11-30)**, **-17 이동 수치(11-30)**, **-18 손/팔/혀 수치·동료 표시·지팡이 삭제(11-30)**. 상세는 해당 파일.
