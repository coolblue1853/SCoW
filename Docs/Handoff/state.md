# 상태

- 11-20: Project B 에서 규칙·에이전트·출력 스타일·훅·에디터 자동화 도구를 옮겨 옴(`Docs/Handoff/PortedFromProjectB.md`). 다음: 큐 SETUP-1~3.
- 11-20 총괄: 이식 파일 커밋(b6ebde6). unity-mcp 를 manifest 에 등록했으나 **Unity 2021.3.21f1 미설치**(Hub 에 6000.4 만) → 컴파일·플레이 검증 불가, 설치 허락 대기(Q2).
- SETUP-2 완료: `GameOverview.md`. 코드에 ES3·PlayerPrefs 호출 0(저장 없음, Q3), I2 는 에셋만 있고 미사용(Q4).
- INPUT-1 ①② 완료: `Docs/Playtest/InputMigration.md`(20파일 69줄, 정적 래퍼 GameInput 방식). ③ 코드 교체부터는 에디터 설치 후. 비 UTF-8 .cs 다수 → 인코딩 보존 필요.
- SETUP-3 완료: `Docs/Playtest/ImproveAudit.md`. P0: 출시판에 RolletTest 치트(F1~F12·P) 노출, ResetData 누락 변수, BattleManager.cs:331 피해 고정 5, 저장·백로그·스킵 없음.
- 11-21 UPG-1 완료: Unity 6000.4.0f1 업그레이드(태그 `pre-unity6`), unity-mcp v10.3.0 이 8080 공유 서버에 `SCoW@…` 로 연결. 업그레이드 후 TMP 글자 네모 깨짐 → 옛 TMP 셰이더를 ugui 2.0 판으로 교체해 해결, ES3 Stadia 에러 우회.
- 씬 3개(Insert 타이틀·SetCharacter·Main 첫 대사) 플레이·콘솔 error 0 확인. 처음부터 엔딩까지 흐름은 미검증.
- 문서 트랙: A-1 `CocDesign.md`(규칙 버그 7건)·C-1 `Architecture.md`(P0~P16)·B-1 `dialog_lint.py`+`DialogAudit.md`(오류 6·경고 262) 완료. 다음: FIX-P0 → C-2(Architecture P0 부터) → B-1 CSV 수정.
- 11-21 한도 정지(5시간 100%, 03:50 재개 예약): C-2 P0~P3·FIX-P0·INPUT-1 push 완료. **P4 저장·불러오기 커밋 b5cb2f3·76833a6·084dc0e 는 로컬만(push 전)** — 재개하면 reviewer-code·reviewer-arch 리뷰 → [필수] 반영 → push.
- P4 미해결: 한글 글꼴 없음(타이틀 "Continue" 영문), 텍스트 속도 UI·ReadLog 미착수, 실제 입력·전체 플레이 미검증. 사용자 플레이 확인 필요: 키·패드 동작(INPUT-1), 저장/불러오기.
- 다음 큐: P4 리뷰·push → C-2 P5(UiStack·SceneRouter) → B-1 CSV 수정 반영. 문서: Architecture.md 단계표, CocDesign.md, DialogAudit.md.
- 11-21 오전: C-2 P4~P10 완료·push(최신 7775d18). 저장/불러오기·UiStack/SceneRouter·판정 규칙 Core·스토리 파서·DialogueRunner(백로그·스킵·자동·속도)·장소 12곳 데이터 주도(동치 골든). EditMode 168. B-1 완료.
- P11 완료·push(8855d13, 골든 2054줄 diff 0, 리뷰 필수 0). 5시간 94% 로 정지, 08:53 재개 예약. 재개 시 P11 후속(로그 2곳) → P12(판정 결과 대사·InteractionController 축소).
- 사용자 플레이 확인 필요: 실제 키·마우스·패드 입력 전반(비포커스라 자동 확인 불가), 저장/불러오기, 백로그·스킵, 대사창 버튼 클릭. 미결: OpenQuestions Q1·Q3~Q5, Q-P0a/b.
- 11-21 P13 완료·push(167dbe9): WorldBinder+WorldRules, 상태 변경 단일 통지, 0.5초 안전망(창문·사물함 canJudge 밤 복구 플레이 확인). EditMode 195. 다음 P14a(전투 엔진 Core) builder 진행 중.
- 11-21 오후: P14a push(4bbac2e, 실전투 플레이 미검증 — MCP 8080 서버 다운). 기획 문서 push: Story·StoryImprove·KeywordUX·SewerImprove·Party·ArtStyle·AssetPlan·ArtInventory. 다음: MCP 복구 후 P14a 실전투 확인 → PT-0~(P14b 포함)·KEYWORD K1~·SEWER S0~·스토리 P0 수정. 질문 Q7~Q19·Q-K·Q-S·Q-ART 임시 가정으로 진행.
- 11-21 저녁: P14a 실전투 플레이 확인(귀가길 하이브리드 적 처치까지·하수도 DeepOne1 다수 턴, 콘솔 error 0, 룰렛·피해 정상, 시드 동치는 EditMode). PT-0 구현: Core/Rules/CompanionDef.cs(CompanionDefs), Core/State/PartyState.cs(PartyKeys `party.*`·PartyState), PartyTests 9개. EditMode 216/216. SaveCodec·FlagKeys.cs(자동생성) 불변. 다음 PT-1(P14b-a).
- 11-21 저녁: P14a 실전투 확인, PT-0(34b5d83)·PT-1(7a2d008·dba6cb8)·PT-2(88a045a·b2fd2b3)·KEYWORD K1~K4(d98b289·9a19ca1·cbf95f5·ec17159) push. EditMode 285. 에디터 포커스 원인 = MCP 서버 focus nudge(UNITY_MCP_DISABLE_FOCUS_NUDGE=1). 5시간 86% 로 정지, 11-22 10:03 재개 예약.
- 다음: KEYWORD K5~K7 → PT-3(합류 스토리)·PT-4(탐색 보조) → PT-5(전투 View 다인원) → SEWER S0~ → 스토리 P0. 사용자 확인 필요: 실제 키보드로 KeywordPicker(비포커스라 주입 불가), 동료 복귀 HP 절반 가정, Q-K5.
- 11-25 오전: KEYWORD K5~K7(effcef5·b4f3796·6f896de), UX 설계(d15d6c5), UX-1~6(988bfda·fed18ed·a4e192f·110b32d·828d4fd·a6864b6·ea628f9) push. EditMode 332. 에디터 기동 시 'Recovering Scene Backups' 모달 주의(백업 보관 후 No). 5시간 80% 로 정지, 14:52 재개.
- 다음: UX-7(HUD SAN·HP·비네트·흔들림 끄기)·UX-8(대사창·글자 크기)·UX-9(수첩·힌트)·UX-10(타이틀·한글 글꼴) → PT-3·PT-4 → PT-5·UX-11 → SEWER → 스토리 P0 → ART-2(PixelLab, 생성 전 사용자 확인). 사용자 실조작 확인 필요: 키보드 F/F5/F9·마우스 경로 전반.
- 11-25 오후: UX-7·UX-8(59bbad0·12c4af7), UX-9(2522288·ec6e604), UX-10(02950e5·198b8e2, Galmuri 후보 미적용·미리보기 `Docs/Review/UX10_font_preview.png`), PT-3(2e4372f, 플레이 미검증), PT-4(844b923) push. EditMode 377. 임시 가정 Q-PT3·Q-PT4 기록.
- 다음: PT-5(다인원 전투 View)·UX-11 → SEWER → 스토리 P0 → ART-2. 사용자 확인 필요: 글꼴 미리보기 검토, PT-3 합류 대사·엔딩 초안, 실조작(F/F5/F9·W/S·십자키·칩 A/D·LB/RB·마우스).
- 11-25 오후 2: PT-5·UX-11(5900ba8·4d01791), 전투 화면 겹침 수정(f877e6a), SEWER S0(aff336d, 분포표 SewerImprove 2-1)·S1(a1f5c86, 고정 그래프 15방·SewerState·구세이브 매핑) push. EditMode 411. 5시간 77% 로 정지, 19:53 재개.
- 다음: SEWER S2(조사 포인트·단서) → S3(시야·깜빡임, 마스크는 사용자 검토) → S4·S7 → PT-6(입력 3경로) → PT-7 → 스토리 P0 → ART-2. 미검증: 하수도 실키 이동·실전투 후 승리 기록·실제 하수도 세이브 로드, 전투 1920x1080·패배/도주 경로. S1 임시 가정은 SewerImprove.md 6절.
- 11-25 저녁: SEWER S2(03f00d4, 조사 포인트 5곳·intelSewerClue* 5개, 임시 가정 SewerImprove 7절) push. EditMode 415. 5시간 98% 까지 사용(사용자: 5시간 창은 꽉 채움), 19:53 재개. ART-2 PixelLab 은 '픽셀렙 모션생성' 세션에 위임(파비안 시안 2판, 10회, `Docs/ArtCandidates/Fabian/`, 사용자 판정 대기).
- 다음: S3 → S4·S7 → PT-6 → PT-7 → 스토리 P0. 미검증: S2 실제 E 키 흐름, 새 단서 플래그 수첩 미표시.
- 11-25 밤: UX-12(키 리바인딩·엔딩 목록) + 리뷰 권장 3건. 설정창 탭 5개(키·엔딩 추가), `GameInput.Rebind`·`BindingStore`(SCoW.InputStore asmdef)·`EndingService`(endings.es3/endingsSeen). 미검증: 실제 키보드·패드 물리 입력 재지정(큐 이벤트로만 확인), 엔딩 기록 실제 엔딩 도달 경로.
- 11-25 밤: SEWER S3(f8cace1)·S3 반경 너비(81f1f91)·S4(b46b606)·S7(f14b9e1), PT-6(a8f777b, 교체 Q/R·LB/RB), PT-7(809ec73, 3인 연속 승률 161/200 vs 솔로 19), 스토리 P0(96f31bb·ea98990), UX-12(ccbdd0c·0144a60·93e4252, 설정 탭 5개), S9 일부(a0fea5d, 씬 복제 14쌍 합치기는 보류 — 전투 카메라 좌표 재배치·육안 확인 필요) push. EditMode 489. 주간 약 36%(주중 상한 65%).
- 다음: P15(싱글턴·DDOL 정리)·P16(오타·데드 코드) → S5(지도 UI, 아이콘 임시)·S9 씬 합치기(육안 필요) → 금요일 GraphicsNeeds 전달(cron). 사용자 확인 대기: 글꼴 미리보기, 동료·P0 영문 대사 초안(1st_DetectiveOffice 416~425 등), 하수도 시야 마스크 캡처, 실조작 전반(키 재설정·Q/R·F5/F9 등), OpenQuestions Q-PT3·Q-PT4·Q-P0-1~4.
- 11-27 스토리 P1 C-1·C-4: 2일차 사건 미루기(`NoonEventRules`, 플래그 `noonEventDelayed`)와 문 경찰 "알버트가 보냈다" 선택지(`NpcChoiceView`, `doorPolicePersuadeTried`, 2nd_NoonEvent 276-281) 구현. EditMode 532 통과, 콘솔 error 0, FlowPlaytestDriver.StoryC1*/StoryC4* 로 플레이 확인(`Logs/playtest/story_c1_*`·`story_c4_*`). 미검증: 실제 키·패드 입력, Esc 취소, 미룬 날 전체 흐름(의뢰인의 집 방문→사건→바). 해석·초안 Q-P1-5.
- 11-27 (주간 상한 60%): P15a(4d88a39·596fd89, DDOL→Persist.Keep, isTest·Test.cs·EnemyClass 삭제), P16(6219d7a·f1f85d5 데드 코드·GameOverview), S5 미니맵(d796d02·727f8be), P14b 일부(8ac2b9d·1bbe268), 전투 실플레이 검증(a4fd265·bda1625, 사망 후 차례 버그 수정, BattlePlaytestDriver), BATTLE-UI-1(00a9bea·d152f1e·9b3a0d6), 흐름 실플레이 2차(88fab9f, FlowPlaytestDriver), HUD·토스트(6e89320), S9 일부(b79d745, 13쌍은 전투 재작업 때), 스토리 P1 A-6~A-12(f6be03d)·C-1·C-4(b2e721a) push. EditMode 532. 금요일 그래픽 목록 픽셀렙 세션 전달 완료(cron 미발동이라 직접).
- 남은 것: P14b RetrunRolletResult 슬롯 복제(연출 프로필 먼저), DataBaseManager 파사드 치환(보류), Story P1 M급(C-2·C-3·B-5~7, 새 대사 필요), B-4 보류, DDOL 비루트 경고 8건(씬 수정), Missing script 5(BillowUI HPBar 4·End_Look 1). 사용자 확인: Q-BAL1·Q-ENC1·Q-P1-1~5·Q-S5. 미검증: 실제 키·패드·마우스 입력 전반, 1280x720·2560x1440.
- 11-27 밤: 6800edd push — Persist.Keep 비루트 건너뜀(DDOL 경고 8건 제거, 동작 불변), Main 씬 Missing script 5개 제거(스크립트 GUID 실존 0 확인). EditMode 532. 남은 콘솔 경고: SRP Batcher 머티리얼, MonoBehaviour 'new' 키워드(위치 미상).
- 11-27 밤: P14b 설계 BattleFxProfile.md(08b8159, Hit1D3=플레이어 맨손 피해·수치 보존, Q-FX1), F0(5436277, EnemyFxProfiles 표·값 고정 테스트, BattleManager 무변경). EditMode 537. 다음: F1~(문서 단계표, 단계마다 BattlePlaytestDriver 전후 스샷).
- 11-27 밤: P14b F1(be93047·후속 가드) push — evasion 5슬롯 통합, 구·신 120프레임 트레이스 10조합 동일(시드 777). 로컬 태그 p14b-f1-pre(push 안 함). 남은 임시 파일 Assets/Editor/FxF1Capture.cs(+meta) untracked — 삭제가 권한 분류기에 막혀 사용자 삭제 대기. 다음: F2~.
- 11-27 밤: P14b F2(354ff79, counterattack 5슬롯 통합, 트레이스 10조합 동일) push. 리뷰 권장(시퀀스 SetLink, RotateDeg int 명시)은 F8 정리 때. LIMB-1 설계(c169eae, LimbLoss.md, Q-LIMB-1~8) push, 파비안 레이어 분리 규격을 픽셀렙 세션에 공유. 임시 Assets/Editor/FxF1Capture.cs untracked(사용자 삭제 대기, 또는 BattlePlaytestDriver 로 이관). 다음: P14b F3~, LIMB-1 L0.
- 11-30: P14b F4(9452c3d, Deftness 돌·화염병 5슬롯 + 적 손재주 2종 → PlayDeftness·PlayEnemyDeftness, 약 -400줄) push. 트레이스 24조합 동일, EditMode 537. 리뷰 필수 없음, 권장 2건은 F8.
- 11-30: P14b F5(29dada9, SS_attack_Counter 3무기x5슬롯 → PlayMelee, 약 -700줄) push. 트레이스 30조합 동일(2회차), EditMode 537. 리뷰 필수 없음, 권장은 F8.
- 11-30: P14b F6(b6f7007, MS_attack 4무기x5슬롯 → PlayShoot, 약 -750줄) push. 트레이스 40조합 동일(조합 사이 KillAll), EditMode 537, 리뷰 필수 없음. 옛 버그 발견: 권총 준비 스프라이트 "SmallPistoll" 오타로 미표시 → F8.
- 11-30: P14b 완료 — F7(80e2429 TurnEnd z 리셋·RunYes Dex 프로필 플래그), F8(02a16db switch 정리·SetLink·DaggerBeforeDamage·SkipPistolHitSound·Def 가드), 권총 준비 자세 오타 수정(e48b6c4, 스샷 Logs/playtest/pistol_ready_*.png, 정상 속도에선 1프레임 이하). 트레이스 94조합 동일, EditMode 539, 리뷰 필수 없음. 권장: SetLink 추가 후 씬 전환 검증 1회. 남음: FxF1Capture.cs·cmp_tmp.py 임시 파일(사용자 삭제 대기).
- 11-30: LIMB-1 문서 개정(58bc71b, 9부위·통짜 스프라이트, Q-LIMB-15~18), L0 순수 엔진(23baab6, Core/Rules/Limb 7파일 + 테스트 65개, EditMode 604) push. 게임 연동 미검증(L1~). 권장 넘김: LimbSet 일괄 로드, SkillMod 문자열 할당, LimbWeights 중복, LegacySummary 이름.
- 11-30: LIMB-1 L1(35003d0, LimbStore·LimbKeys·LimbSet.LoadAll, GameState Flags/Counters/Texts 위에 얹음, SaveCodec 무변경) push. EditMode 619, 리뷰 필수 없음. 실제 슬롯 파일·게임 연동 미검증(L2~).
- 11-30: LIMB-1 L2(a2d65ab, SkillMod·CanUse 메뉴 회색(LimbMenuGate)·GaugeFactor·월드 SpeedFactor, 끔 모드 원래 값 통과) push. EditMode 629, 실측 사격 60→45·속도 끔14.0/B9.8/A11.9/C5.6. 미검증: 실제 패드·키보드 메뉴 이동, 파티 게이지 실플레이, PreviewAttack 보정 없음. Q-LIMB-19(월드 달리기 입력 없음).
- 11-30: LIMB-1 L3(피격 부위 굴림·출혈·SAN 충격, LimbBattle/BattleField.Limb/BattleManager.DamagePlayer) 구현. EditMode 648 통과(골든 끔 모드 동일 확인), 솔로·파티 실플레이로 부위 변화·저장 확인. 미검증: 솔로 Crippled/Lost·SAN 판정 실플레이(단위 테스트만), 순화 모드 솔로 행동 불가, 월드 복귀 후 부위 유지. Q-LIMB-20~22.
- 11-30: LIMB-1 L4(부위 HUD 수첩 "몸" 탭·LimbToast·설정/생성 난이도 선택) 구현. EditMode 657 통과, 스샷 Docs/Screenshots/LimbL4/(미커밋). 미검증: 실제 솔로·파티 전투에서 피격 후 토스트, 타이틀->새 게임 실흐름, 실패널 마우스 클릭 경로.
- 11-30 저녁: LIMB-1 L3(e7a0744)·L4(65c0914, 몸 탭·토스트·난이도)·L5(9c1d49a, 응급처치·병원·목발/휠체어·회복·고착)·UI 눈 검증 보정(187b7f3)·L7(8b382c7, 함정 엔진·limb.step·광기 자해·동료)·L6(139b38a, 스프라이트 세트 교체 View, 그림 칸 33개 비움 — 사용자 수정 그림 대기, 데이터 Assets/Resources/Limb/LimbSpriteSets.asset) push. EditMode 693.
- 미검증: 실제 전투 종료 직후 부위 토스트, 몸 탭 마우스 클릭, 광기 자해·동료 실플레이, 연속 이동 걷기 프레임. 미연결: 함정(하수도에 위험 지점 없음), limb.step 장면 배치, 의수·의족·안대 상점. 한 손 결손이 오른쪽을 볼 때 양팔 없음 세트로 대체됨(뒤쪽 팔 세트 사용자 결정 대기). Assets/Screenshots/ 원본 PNG 남음(gitignore, 사용자 삭제).
- 11-30: LIMB-1 L9 통합 검증 완료. 구세이브 3종(LimbCompatTests)·끔 모드 골든 동일(EditMode 714)·표준 모드 목발/휠체어 하수도 진행·리뷰 필수 없음. 미검증: 옛 커밋 플레이 로그 글자 비교, 타이틀~엔딩 전 구간(LimbLoss.md 8절 아래 단락).
- 11-30 밤: LIMB-1 L8(0eb76d2, 조준 — E3 승 162→197/400)·L9(5a41a57, 구세이브 3종·골든 12종 불변·표준 하수도 진행)·권장 방어 보강(10e6374, PopCount·Invoke 중복·토스트·null 가드·Parts 복사, 승률 시뮬 [Explicit]) push. EditMode 713+1 건너뜀. LIMB-1 L0~L9 완료(그림 칸·뒤쪽 팔 세트·함정 배치·의수 상점은 대기). 다음 후보: Story P1 M급(새 대사 필요), DataBaseManager 파사드(보류), UX 미검증 실조작.
- 12-01 밤: PLAYTEST-FULL 은 21:56 착수라 실검증 못함. 타이틀 플레이 진입·콘솔 0만 확인. 준비 메모(가상 입력 장치 계획) `Docs/Review/FullPlaytest_1201.md`, 큐 항목은 열어 둠.
- 12-04: PLAYTEST-FULL 완료(c848d8e·ece2065·a44226e): VirtualInput(비포커스 시 reflection OnFocusChanged 로 액션 발화 해결) 도구, 끔·표준 모드 통과, 키보드·패드 입력 경로 표 작성. 수정: 타이틀 Enter, 파티 전투 중 to Main 잔여, RolletCanvas 해상도 비례. EditMode 714.
- 12-04: 남음: 솔로 전투 키·패드 불가(P0, Q-PT1/Q-GP-6), 수첩 탭 전환 키(P1, Q-PT2). 결과 `Docs/Review/FullPlaytest_1201.md`.
- 12-04: 솔로 전투 키보드·패드 경로(`BattleSoloInput`, `GameInput.ConfirmDown`)·수첩 탭 순환(Q/R·LB/RB) 추가, Q-PT1·Q-PT2 갱신. EditMode 714 통과. 미검증: 실제 물리 패드, 전투 아이템 UI 키 경로. 결과 `Docs/Review/FullPlaytest_1201.md` 후속 절.
- 12-04: GP-1 완료(G1 룰렛 확률 패널 `RollOdds`·Core, G2 핵심 단서 4곳 실패 전진 `core/failText/failCost`·`time:n` 효과). EditMode 737 통과, 플레이 모드로 패널·실패 전진(줄 3개·시간 +1)·스샷 `Docs/Review/GP1/` 확인. 전수 점검표 `Docs/Playtest/CoreClues.md`, Q-GP-7. 미검증: 실제 플레이 흐름에서 핵심 4곳 실패 재현, 패드 실장치.
- 12-04: GP-2 완료(행운 소모 `SkillCheck.SpendLuck`·밀어붙이기 `PushPolicy/PushCost`·노드 `pushCost`, 룰렛 선택지 `RollChoicePanel` 클릭·1/2/3·방향+확인·패드 X/Y/B·Esc). 새 카운터 `luck.spent`(구세이브 0), I2 키 추가 없음(룰렛 패널은 영문 픽셀 글꼴). EditMode 756 통과, 플레이 모드 행운(키 1)·밀어붙이기(패드 Y·방향+Enter)·Esc 받아들이기 확인, 스샷 `Docs/Review/GP2/`. 미구현: 일차 끝 행운 회복(GP-3 훅), HUD 행운 표시, 실제 물리 패드. Q-GP-8.
- 12-04: GP-3 완료(성장): Core `SkillGrowth`·`GrowthRuntime`·`DayEndKeeper`(timeCount 일차 전환 1회), 체크 `grow.chk.<기능>`·보너스 `skill.bonus.<기능>`(구세이브 0), 일차 끝 행운 회복(2d10, 소모량 한도), 요약 화면 `DayEndSummaryView`(Esc·E·Enter·패드 A 닫기). EditMode 774 통과(SkillGrowthTests 18), 플레이 모드 판정 성공 체크→일차 전환→요약→패드 A·Esc 닫기 확인, 스샷 `Docs/Review/GP3/`. 미검증: 마우스 클릭 닫기, 한글 문구(에디터는 영문 폴백), 전투·파티에는 보너스 미반영. Q-GP-9.
- 12-04: GP-5 완료(전투 개편 1): Core `BattleField.PlanIntents`·`EnemyUnit.Planned`·`EnemyIntentRules`/`IntentLevel`(Core `EnemyIntentPlan.cs`, `BattleFieldIntent.cs`), `DecideEnemy` 가 계획 사용. 시드 골든: PT-2 골든 불변(계획 안 쓰는 경로), 계획 경로 새 골든 `PartyBattleGP5.golden.txt`(난수 순서 변경, 기존과 달라야 통과). View: 적 머리 위 의도 글자·노려지는 칸 붉은 윤곽·순서 바 NOW/+1/+2·의도 글자·툴팁 줄. 설정 `BattleIntentLevel`(기본 2, 구파일 호환). EditMode 전부 통과, 플레이: 키보드(E·A/D)·패드(A·D-Pad) 목표 툴팁에 의도 확인, 의도 표시=실행 일치 6회, 스샷 `Docs/Review/GP5/`. 미검증: 마우스 호버(메뉴 중엔 호버 툴팁 없음), 설정 화면 항목, 한글 문구. Q-GP-10.

- 12-04: GP-6 완료(전투 개편 2): Core `StressRules`(SAN 4구간·공황·결의)·`StatusEffect/StatusRules`(중독·공황·약화)·`ActionGroups`(4묶음)·`ActionKind.Breathe`·`BattleOptions.StressEnabled`(기본 꺼짐 = 옛 골든 불변, 게임은 켬). View: 2단 행동 메뉴(숫자 1~9·십자키 직접 선택·취소로 뒤로)·상태 칩·SAN 구간 꼬리표·메뉴 중 호버 툴팁(GP-5 잔여 해결). EditMode 809 통과(신규 28), 플레이: 키보드·패드·마우스 메뉴·공황·약화·호흡 정리·구간 변화 확인, 스샷 `Docs/Review/GP6/`. 시뮬(Explicit): 솔로 E3 승률 123/300 -> 99/300, 3인 E3 279 불변(`Temp/StressBalance.txt`). 미검증: 결의 연출(단위 시험만), 설정 토글·난이도 연동(GP-8), 한글 문구. Q-GP-11.
- 12-04: GP-7 완료(솔로 통합): `PartyBattleBridge.UsesPartyView`(Core)로 솔로(명단 1명)도 1인 파티 View, 설정 `SettingsData.LegacyRoulette`(기본 끔)를 켜면 솔로만 옛 BattleManager 룰렛. 설정 게임 탭에 "적 의도 공개"(BattleIntentLevel)·"옛 룰렛 전투 (솔로)" 추가, 성급함 디버프 중 View 도주 불가(옛 버튼 규칙). EditMode 811개 중 809 통과·2 건너뜀(신규 시험 2개+설정 기본값 단언), 플레이: 1일차 솔로 키보드(W/S·E) 전투 끝까지·옛 룰렛 옵션 1회, 스샷 `Docs/Review/GP7/`. 시뮬(Explicit, `Temp/StressBalance.txt`): 솔로 E1 292/300(옛 경로 동일)·E2 253→237·E3 123→99, E1 평균 2.5행동이라 조정 없음. 미검증: 설정 화면 9행 시각(씬 상태 문제로 스샷 실패), 패드 실장치·마우스 직접, 솔로 아이템(View 에 아직 없음, Q-GP-6).
- 12-04: GP-4 완료(결과 가시화): Core `ActionLog`(판정·선택 기록, 텍스트 키 `log.entries` 최대 60줄, 구세이브 빈 기록)·`ClueMarkers`, Rollet 확정 판정·실패 전진·동료 합류/쓰러짐 기록, 수첩 `IntelLogTab`(6번째 탭, Q/R·LB/RB 순환·휠/W·S/십자 스크롤), 핵심 4곳 `?` 표지 `ClueMarker`, `DeathMenuView` 원인·마지막 판정. EditMode 829 통과(ActionLogTests 18), 플레이 모드 판정 2회(행운 소모 포함)→기록 탭(패드 RB 순환·십자 스크롤)·사망 화면 확인, 스샷 `Docs/Review/GP4/`. 미검증: 키보드·마우스로 탭 열기, `?` 표지 실제 화면(부착 3곳만 확인), 한글 문구(영문 폴백), 전투 사망 원인(적 이름). Q-GP-12.
- 12-04: GP-8 완료(난이도·접근성): Core `DifficultyProfile`(이야기/표준/도전 수치 표, 정적 Active, 표준 항등)·`SettingsData.DifficultyIndex`·`ReduceFlash`(구설정 기본 표준·꺼짐), Rollet 목표치·`LuckNeeded` 상한·`EnemyState.Roll` HP·시선/동료 SAN 손실에 적용. 설정 6번째 탭 "난이도"로 전투 행 이동(게임 탭 넘침 해결). EditMode 837 통과, 플레이 모드로 패드·키보드 조작·옛 settings.es3 로드 확인, 스샷 `Docs/Review/GP8/`. 미구현: 색약 아이콘·밀어붙이기 대가 상향·Rollet 탐험 SAN 배율(Q-GP-13).
- 12-04: GP-9 완료(엔딩 수집·이어달리기): Core `EndingCollection`·`CarryOver`, `EndingRecord.Runs/CarryChoice`(구세이브 0), 설정 "엔딩" 탭에 획득 n/전체·회차·미획득 ??? + 힌트·이어달리기 행(기능+5/행운+10, NewGame 적용). EditMode 846 중 844 통과·2 건너뜀(신규 9), 플레이 모드 패드 D-Pad 탭 이동·B 닫기 확인, 스샷 `Docs/Review/GP9/`. 미검증: 키보드·마우스 직접, 행운 보너스가 캐릭터 생성 뒤에도 남는지, 엔딩 장면 재로드 시 회차 중복(Q-GP-14). 타이틀 별도 화면·놓친 분기 요약은 미구현.
- 12-04: GP 잔여 버그 5건 처리(a8cb33a·9969172·cba62e4·384a063): (1) HP 0 사망 화면은 새 게임 버그 아님(에디터에서 Main 직행 = 캐릭터 미생성), DeathRules.IsDead 로 방어 (2) 엔딩 회차 CountRunOnce 회차당 1회 (3) 설정 좌우 입력이 조절 없는 행에서 탭 전환 (4) 행운 보너스 LuckAfterRoll 재적용 (5) 핵심 판정 clueDone.* 플래그. EditMode 851 통과. 미검증: 3·4 실제 플레이(endings.es3 쓰기 금지로 생략), 드라이버 정리는 불필요로 판단(상태는 재생마다 초기화).
- 12-04: GP-10 데이터 완료: Core `RiskRewards`/`RiskRewardDef`(지점별 판정·보상·실패 대가·배경 태그), `SewerPoint.Risk` 조회 추가(동작 변화 없음). EditMode 854 중 852 통과·2 건너뜀(신규 3). 미검증: 플레이 모드(런타임 변화 없어 생략). 남은 일: 보상·대가 런타임 적용, 태그 선택지, 위험 아이콘(Q-GP-15·16).
- 12-04: GP-10 후속(Q-GP-15): 실패 대가 런타임 연결. Core `RiskPenalties`(Plan·FindByTopic·AdvanceTime·LoseSan·AmbushEncounter), `InteractionController.RetrunDialogResult` -> `SewerFlow.ApplyPointRisk`(낙서 실패 timeCount+1, 표지판 SAN-1, 발자국 매복=다음 조우 적 보상 없음). 성공 보상은 기존 단서 플래그라 불변. EditMode 전체 통과, 플레이 모드 낙서 실판정 실패로 시간 +1 확인, 표지판/발자국은 훅 직접 호출 확인(스샷 `Docs/Review/GP10/`). 미해결: 매복 전투 실전투 미검증(대사 창 비활성 드라이버 한계), 위험 선택·태그 선택지 대기.
- 12-04: GP-6b 완료(파티 전투 아이템·특수): Core `BattleItems`/`BattleItemStock`/`BattleSpecials`/`BattleFieldChoices`(돕기 하위 Item·Special, 키트·붕대·진통제 옛 효과 동치+출혈 지혈, 메이브 Drink·Trick·알버트 Warning, 적 스턴 BeginTurn 스킵), Director 3단 메뉴·재고 WriteBack. EditMode 877 통과(새 17), 플레이 모드 파티 전투에서 키트(실패)·진통제(SAN+5)·Drink·Trick 스턴 확인, 스샷 `Docs/Review/GP6b/`. 솔로 View 통합은 취소(총괄 결정). Cover 보류(Q-GP-17).
- 12-04: DX-0·DX-1·DX-2 완료(주사위 머리 위 d100, 탐색 판정): `SettingsData.DiceStyle`(0 머리 위/1 옛 창)·`DiceHold`, Core `DiceShow`(RollTier·값 채택 전수 일치), View `DiceOverhead`·`DiceAnchor`·`Rollet.Overhead.cs`(자동 시작·0.5초 굴림·정지·단계 색/연출·행운 카운트다운, 선택지는 주사위 밑 줄 목록 임시). EditMode 884 통과, GIF `Docs/Review/DX1/dice_roll.gif`·`battle_now.gif`. 미검증: 설정 화면 스샷·DiceHold 입력·스킵 키·마우스/패드 실입력·ReduceFlash·실제 월드 캐릭터 앵커(플레이어 비활성 폴백만 확인). 미구현: 칩 DX-4(선택지는 임시 줄 목록), DX-3 소리, SAN 판정(옛 패널 유지), 전투(DX-5).
- 12-06: 주간 상한 100%(12-05 사용자). 그래픽 세션 4~14차 시안을 커밋 없이 런타임 임시 적용해 촬영(`Docs/Screenshots/art4/`·`art6/`, 도구 ArtPreview4·5 untracked), 눈 검수 결과는 `Docs/PixelLabWorklist.md` 끝 절. 적 아트는 e2_mass 만 합격, 나머지 보류. 대화창 B noline·스탠딩 허리 위 128x160 확정.
- 12-06: DX-S0~S2 완료(6acb12d·9f2d404) — 파티 전투가 원래 림버스식 무대에 6칸 단차로 섬(설정 battle.stageView 기본 true, 끄면 패널형). EditMode 895/897(2 스킵). 미해결: 동료 틴트 실루엣, S3 이후(회전·히트스톱·머리 위 d100·IBattleStage), 다른 해상도·패드 대상 선택 미검증. 다음: 양팔 결손 무기 금지(builder 진행) → 합격 아트 정식 적용(Docs/ArtCandidates 커밋 여부 사용자 결정 대기).
- 12-08: 플레이 확인(부분). (2) UI_Dialog inactive error 는 시험 드라이버 전용 — 게임 코드의 dialogManager.SetActive 는 DirectingManager.EndBattleInvoke 의 true 한 곳뿐(끄는 곳 없음), 실제 경로(SewerFlow 매복 -> PrintBattleDialog)로 대사가 떠도 error 0 이라 코드 수정 없음. (4) 플레이 진입 시 UiTermResolver 예외 없음(경고만, error 0). (1) 매복 -> 대사 -> SAN 판정 창까지만 도달, 이후 전투 진입·종료 미검증. (3) 마우스: 대사 클릭 진행은 확인했으나 UI 버튼 포인터 주입은 비포커스 에디터에서 입력 이벤트가 버려져 실패(포커스 강제 리플렉션은 분류기 차단), 미검증. 스샷 Docs/Screenshots/verify1208/(untracked).

## 12-08 전투 UI 확정 적용 1단계 (976ffa2)
- 사용자 추천 조합 확정(DiceUX 3A-9). 승인 아트 → `Assets/Sprite/BattleUI/`·`Assets/Resources/Dice/`, `BattleUiSpriteSet.asset`.
- 의도 판·발밑 상태 아이콘·순서 초상·행동 아이콘·머리 위 d10/d100 판 적용, SAN 피해 보라. EditMode 917/919, 플레이 스샷 `Docs/Screenshots/battleui1208/`.
- 남음: 행동 메뉴 가로 4칸(지금 세로+아이콘), `dmg_*` 접두, 파티 d100 대결(DX-6)·S3/S4, 패드·키보드 실입력 미검증.

## 12-08 전투 UI 2단계 (메뉴 가로 4칸·DX-6 d100 대결)
- 행동 메뉴 하단 가로 4칸(좌우 A·D·패드·마우스 호버/클릭), 세부 목록은 위로. 대결 d100: Core 이벤트에 굴림 값(표시 전용)+Dice 큐+`DuelDiceView`(머리 위 d10·판). EditMode 924/926(신규 5, 골든 유지), 스샷·GIF `Docs/Screenshots/battleui1208b/`(untracked).
- 남음: 파비안 룰렛 모달은 유지(행운·성장 때문, 대체 보류), 키보드·패드 좌우 실입력 미검증(비포커스 에디터 입력 불가, 마우스 호버만 확인), `dmg_*`·막힘·치명 접두, "left/right" 프롬프트 영문(I2 키 미추가).

## 12-08 전투 UI 3단계 (S4 BattleDuelFx)
- 대결 연출 `BattleDuelFx`+Core `BattleDuelPlan`, 피해 접두·프롬프트 I2 키(I2Languages 추가만), 겹침 해소, DuelDiceView 2배 길이 버그 수정. EditMode 931/933(신규 7).
- 박자 측정: 타격 1.35~1.45초·회피 1.25초(배너 0.2 별도), 빠른 판정 약 0.5초. 스샷·GIF `Docs/Screenshots/battleui1208c/`(untracked).
- 남음: 사격 전용·1280x720 실해상도·키보드/패드 실입력 미검증, S5 림버스 강화.

## 12-08 DiceUX S5 림버스 강화
- 설정 `battle.limbusFx`(기본 ON, ReduceFlash 우선)·`LimbusFxPlan`(Core, 테스트 5)·`LimbusFxLayer`: 눌림·속도선·잔상·방사선·히트스톱 4단계·대성공 컷인·판 깨짐. EditMode 934/936(스킵 2 명시).
- 박자 타격 1.37~1.40초·빗나감 1.27초. 스샷·GIF `Docs/Screenshots/s5_1208/`(untracked, 960폭, OFF 비교 포함).
- 남음: 사용자 눈 조정(Q-DX-10, 컷인 초상 크롭·세기), 어려움/극단 단계 구분 없음, 1280 실해상도·빠른 판정·ReduceFlash 실플레이·reviewer 리뷰 미실시.

## 12-08 파비안 룰렛 모달 특수 상황 전용
- `DiceModalPolicy`(Core)+`Rollet.BattleAnchor`: 파티 전투 파비안 판정은 평소 머리 위 d100 자동 굴림·자동 닫힘, 모달은 Classic·패널형·광기 발현(SAN 위기/완벽주의)만. 전투에 행운·밀기·성장 체크는 원래 없어 로직 분리 불필요. EditMode 938/940(신규 4, 스킵 2).
- 스샷·GIF 프레임 `Docs/Screenshots/nomodal_1208/`(untracked). 미검증: Classic 설정 실플레이, 솔로 옛 BattleManager 경로(MS_, 불변), 패드 입력(자동이라 입력 없음), 후보 Q-DX-11.

## 12-08 DX-9 해상도·성공 단계
- 파티 전투 이벤트·큐에 성공 단계(`BattleEvent.ActorTier/TargetTier` -> `BattleCue.Tier/TierA/TierB`, 표시 전용·난수/로그 불변)를 싣고 히트스톱 4단계·방사선·컷인·d100 판 색/단계 글자에 반영. EditMode 946/948(신규 8, 골든 유지).
- 5해상도 실제 게임 뷰 크기 정렬: 무대 카메라 비율 대응·UI match·안내 글 왼쪽 위·의도 판 상한·하단 4칸 글자·툴팁 위쪽. 스샷 `Docs/Screenshots/dx9_1208/`(untracked).
- 미검증: 실제 사용자 눈 조정, 패드·키보드 실입력, 소리 3종(DX-U10) 미착수, ReduceFlash 실플레이.

## 12-09 무대 파비안 결손 그림
- `LimbStageLook.PickIdle`(LimbSpriteTable+LimbSpriteSets 재사용)·`StageActor.SetLimbArt`·`StageFrameAnim`: 파티 전투 파비안이 LimbBattle.Set 의 결손 세트 대기 그림으로 표시(턴마다 갱신, 세트·그림 칸 없으면 기존 스프라이트 폴백). 동료·적 불변.
- 대결 성공 단계 글자 I2 `Dice_Tier_*` 6키(추가만, Sync UiTerms). EditMode 946/948.
- 스샷 `Docs/Screenshots/stagelimb_1209/`(untracked: 왼팔·양팔·오른다리 결손). 미검증: 공격 포즈(Fabian/battle/atk_* 는 Assets 에 없음, 발차기·물기·박치기 몸짓), 전투 중 새 결손 즉시 반영 실플레이, 한국어 표시.

## 12-09 전투 무대 넓힘(림버스 뷰)
- `BattleStageLayout` 직교 13(기존 10.0125)·클로즈업 9.75·슬롯 간격 6.5/5로 인물 화면 비율 약 23% 감소. 배경은 `BattleStageBackdrop`(신규, View)이 활성 맵을 발 기준선 고정점으로 확대(하수도 약 1.58, 배경 도트 화면 정수 픽셀), 대결 카메라는 확대 배경 바닥 기준. 상세 DiceUX 3A-4.
- EditMode 952/954(신규 6, 골든 유지). 5해상도(1280x720·1920x1080·2560x1440·2560x1080·1440x1080) 메뉴 상태 스샷 + 대결 이동 순간 스샷, 전후 1920 비교 `Docs/Screenshots/wide_1209/`(untracked).
- 미검증: 길(Road) 배경 실플레이, 거대 적 별도 조우 실측(심해인 FitScale 은 월드 단위 불변), 패드 실입력, 솔로 옛 경로(불변).

- 12-09 P15b: `DataBaseManager` 모노 DDOL·instance 제거(ResetData 정적), `nowPage*`·`buttonCount*` 68개를 `App/IntelPageState` 로 분리, 죽은 정적 3개 삭제. EditMode 952/954, 플레이(Main)에서 ResetData·IntelPageState 리셋 확인 + 파티 전투 진행 콘솔 error 0. 리뷰 [필수] 없음(EOL 지적은 저장소 text=auto 정상). 남은 묶음·실측표는 Architecture.md 5-1절.
- 미검증: 타이틀→새 게임→1일차 대화·판정·장소 이동 전 구간(Insert 시작 흐름은 안 돌림), 실 수첩 UI 열기, 사망 메뉴 타이틀 경로 실클릭.

- 12-09 P15c: Main 씬 비루트 9종의 무효 `Persist.Keep`(DDOL) 호출 제거(동작 불변). EditMode 952/954, Main 플레이에서 싱글턴 9종 생존·ResetData·수첩 OpenElla/NextPage 콘솔 game error 0, 세이브 파일 불변. `new MonoBehaviour` 경고 2건=서드파티 HealthSystem.cs:26.
- 미검증: 타이틀→새 게임→대화·판정→사망 메뉴 타이틀 복귀 실클릭 전 구간(세이브 쓰기 위험으로 안 돌림), 수첩 페이지 2쪽 이상 실표시.

- 12-09 격리 세이브 모드: `SaveSandbox`(런타임, 기본 꺼짐)·`PlaytestSaveSandbox`(에디터) 추가. 사용 `EditorAutomation.md` §3. 사용자 세이브 파일 mtime·크기 불변 확인.
- 12-09 전 구간 실플레이(격리): 타이틀→캐릭터 생성→1일차 대사→판정(머리 위 d100·행운/밀어붙이기/수락)→SAN 룰렛→지도 이동→수첩→F5/F9 저장·불러오기→하수도 파티 전투(가로 메뉴·d100 대결)→사망 메뉴→타이틀→새 게임 상태 리셋. 콘솔 error 0. 스샷 `Docs/Screenshots/fullflow_1209/`(커밋 안 함).
- 12-09 관찰(미수정): 시간·목표 HUD 카드(TimeHudView, sortingOrder 80)가 수첩·지도·사망 메뉴 위/아래로 비친다. 수첩 탭 강조가 To-Do 에 머문 채 Body/Log 내용이 뜬다. 판정·사망 문구에 스킬 키 원문(`martialArtsPoint 30`)이 그대로 나온다. 수영 판정 실패는 성공할 때까지 재판정(HP -5 씩).

- 12-09 격리 실플레이 발견 수정: ①`TimeHudView` 가 수첩·지도·사망 패널(UiGate.Stack) 열리면 숨김 ②수첩 몸·기록 탭이 열리면 To-Do 탭 강조 끔(`IntelTodoTab.RefreshTabColor`) ③`SkillLabel`(Core)+UiTerms `Skill_*` 24키(I2 동기화)로 판정 문구·사망 요약·룰렛 라벨의 스킬 키 원문 제거(룰렛은 영문 고정, 로그·사망은 언어별) ④수영 판정 최대 3번, 3번째 실패는 탈진 통과(HP 손실 적용·성공 대사, HP 0 이면 사망 유지) `JudgeSceneRules.Plan(sub,o,swimAttempt)`, Q-SWIM-1 ⑤파티 전투 파비안 쓰러짐→Fallen→Loss→nowHP 0→사망 메뉴 실플레이 정상(수정 없음).
- EditMode 958/960(신규 6). 스샷 `Docs/Screenshots/fixes_1209/`(untracked). 미검증: 한국어 모드 로그 탭 표시, 수영 탈진 뒤 성공 대사 화면(대사창 숨긴 채 시험), 패드 LB/RB 실입력.

- 12-09 한국어 모드 실플레이(격리·언어 비저장, 끝나면 영어 복귀·세이브 파일 불변 확인): 데이터 감사 UiTerms 144키 이상 없음. 발견 표는 UxImprove "한국어 모드 전 구간 실플레이 발견".
- 수정 2건: 파티 전투 SAN 0 패배 시 HP 를 0 으로 만들던 것 `DeathRules.HpAfterLoss`(사망 원인이 SAN 으로 표시, 실측 확인), 전투 중 `1` 키가 수첩을 여는 충돌(`IntelManager`). EditMode 959/961(신규 1).
- 미검증: 판정 머리 위 단계 글자 한국어, 수영 탈진 통과 대사, 수첩 로그 탭 한국어, 설정창. 스샷 `Docs/Screenshots/ko_1209/`(untracked).

- 12-09 한국어 모드 후속 수정: 캐릭터 생성 안내 줄 간격(한/영 스샷), HUD·룰렛 `Nomal` 표시 오타, 사망 제목 `Death_Title`(I2 추가), 파티 전투 중 2·3 키(지도·SIS) 차단. EditMode 959/961, 격리 실플레이 확인(스샷 `Docs/Screenshots/ko2_1209/`, untracked), 콘솔 error 0, 격리 Disable·PlayerPrefs 언어 불변.
- 미검증: 수영 탈진 대사 화면, 로그 탭 강조 키 경로, 리뷰어 미실행(상위 에이전트 지시상 생략).

- 12-09 UI 잔여: 수첩 꺼진 To-Do 탭 글자도 흐리게, 설정창 `to Main` 을 오른쪽 버튼 열로 이동(1280/1920 스샷 `Docs/Screenshots/ui3_1209/`, untracked). 실제 마우스 클릭(Input System 주입)·R 키 탭 색 확인. 미검증: 패드 LB/RB.
- 12-09 P15 3차: 일시 bool 15개를 `App/RuntimeState` 로 이동(세이브 키 영향 0). EditMode 959/961, 격리 전 구간(타이틀→생성→대사→지도 이동→수첩→F5/F9→하수도 파티 전투→사망→타이틀, 플래그 전부 false 복귀) 콘솔 error 0, 격리 Disable·세이브 불변. 리뷰어 [필수] 없음. 미검증: 월드 판정 UI(룰렛) 직접 조작.
- 12-09 P15 4차: 연출·판정 대기 일시 필드 15개를 `App/RuntimeState` 로 추가 이동(호출 420줄/34파일, 세이브 키 영향 0, Reset 30개 동일 시점). EditMode 959/961, 격리 전 구간(타이틀→생성→대사→판정 머리 위 d100·행운/수락→지도 이동→수첩→F5/F9→수영 판정→하수도 파티 전투→사망→타이틀 복귀, 플래그 전부 리셋) 확인. 타이틀 복귀 때 `Intel_ObtoUI.OnTriggerExit2D` NRE 가드 추가. 리뷰어 [필수] 없음. 미검증: 타이틀 복귀 뒤 두 번째 새 게임 전 구간(시작 버튼만).
- 12-09 P15 5차: `keywordDowner` 를 `RuntimeState` 로 이동, `RuntimeState` 31개를 소유자별 구역(대사·연출·룰렛·지도·아이템)으로 재배치(외부 시그니처 불변, 세이브 키 영향 0). `Intel_ObtoUI.OnTriggerEnter2D` BillowUIManager null 가드. EditMode 959/961, 격리 전 구간(타이틀→새 게임→타이틀 복귀→두 번째 새 게임 생성→대사→선택지 행 A/D·E→판정 d100 수락→지도 이동→수첩→파티 전투→사망→타이틀) 콘솔 error 0, 격리 Disable·세이브 파일 mtime·크기 불변. 미검증: 수첩 키워드 사용 경로(keywordDowner 실사용 대사), 한 판 내 거치지 않은 장소.

- 12-09 마우스 전 화면 점검(격리·Input System 가상 마우스): `Judge_` 행 클릭 무반응(씬 버튼이 가리키는 `End_Look_Judge` 메서드 4개 누락) 수정, 판정 수락 클릭(`UiGate.ConfirmOrClickDown`), 지도 열 때 능력치 갱신, To-Do 탭 잔상, 불러오기 직후 검은 화면(`RestoreFromSave` 에서 대사 배경 끔). 표는 UxImprove 마지막 절.
- EditMode 959/961, 콘솔 error 0, 격리 Disable·씬 dirty=False. 스샷 `Docs/Screenshots/mouse_1209/`(untracked). 미검증: 패드, 칩(행운·밀어붙이기) 마우스, 키워드 실사용 대사, To-Do 수정 실플레이 재확인.

- 12-09 persistent 이벤트 감사: `PersistentEventAudit`(SCoW/Audit/Persistent Events)로 씬 3개·프리팹 호출 693개 전수 판정. 새로 깨진 것은 `UseItemBox.CloseUseUI` 1건(메서드 추가), 나머지 145건은 의도적 방치(구 RightSide 프리팹·사운드 슬라이더 폴링·스킬 minus 코드 배선). 표는 Architecture.md 해당 절. EditMode 시험은 Explicit.

- 12-09 패드·키보드 실입력 점검(격리·가상 장치 주입): 타이틀→생성→대사→선택행→판정(행운 X)→지도→수첩→KeywordPicker→설정→저장/불러오기(LB+십자)→파티 전투→사망→타이틀 슬롯 불러오기 패드 통과. 표는 UxImprove 마지막 절.
- 수정 3건: 수첩 북마크를 키·패드로 열 수 없던 것(`BookmarkCursor`·`NotebookScroll.Step(list)`), 판정 칩 글쇠 패드 표기(X/Y/B), 설정창 연 채 키가 파티 전투 메뉴로 새던 것. EditMode 963/966(3 skip), 콘솔 error 0, 격리 Disable·세이브 불변.
- 미검증: 밀어붙이기(Y)·칩 마우스 클릭, 키보드 판정 칩·사망 메뉴, 스킵 토글. 미수정 관찰: 생성 화면 설명 겹침, 월드 카드 "(Interaction - E)" 고정 문구, 대사 중 설정창 가림.

