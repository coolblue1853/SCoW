using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;
using DamageNumbersPro;
using UnityEngine.Serialization;
using SCoW.Core.Rules;
public class BattleManager : MonoBehaviour
{
    public GameObject uiButton;
    public GameObject cam;
    public GameObject roundGameObject;
    [System.NonSerialized] public BattlePhase battleState;
    private int _actingEnemy;
    private float fDestroyTime = 0.01f;
    private float fTickTime;
    public bool startBattle = false;
    public TextMeshProUGUI roundText;
    private static BattleManager instance = null;
    public BattleResetUI battleResetUI;
    public DamageNumber numberPrefab;

    //플레이어 관련
    public GameObject player;
    public Vector3 originPoint;
    public SpriteRenderer playerRender;
    public Sprite stand;
    public Sprite punch;
    public Sprite hitted;
    public Sprite daggerReady;
    public Sprite daggerAttack;
    public Sprite batReady;
    public Sprite batAttack;
    public Sprite axeReady;
    public Sprite axeAttack;
    public Sprite smallPistolReady;
    public Sprite smallPistolAttack;
    public Sprite revolverReady;
    public Sprite revolverAttack;
    public Sprite rifleReady;
    public Sprite rifleAttack;
    public Sprite shotgunReady;
    public Sprite shotgunAttack;
    public Sprite rockReady;
    public Sprite molotovReady;
    public Sprite deftnessAttack;
    public Sprite smallPistolReload;
    public Sprite revolverReload;
    public Sprite rifleReload;
    public Sprite shotgunReload;

    public GameObject playerTrunSymbol;
    public GameObject enemyTrunSymbol1;
    public GameObject enemyTrunSymbol2;
    public GameObject enemyTrunSymbol3;
    public GameObject playerChoiceUi;
    public GameObject playerActionUi;
    public GameObject playerAttackUi;
    public GameObject playerSwordsUi;
    public GameObject playerMarkmenUi;
    public GameObject playerReloadUi;
    public GameObject playerReloadItemUI;
    public GameObject playerReloadCheckUi;
    public GameObject playerDeftnessUi;
    public GameObject enemySelectUI;
    public BattlePlayer battlePlayer;
    // 적 배열: 인덱스는 EnemyDefs.All 과 같다(0~3 혼혈 1~4, 4 심해인 1). 슬롯 상수는 옛 필드 이름과 1:1.
    private const int SlotHybrid1 = 0;
    private const int SlotHybrid2 = 1;
    private const int SlotHybrid3 = 2;
    private const int SlotHybrid4 = 3;
    private const int SlotDeepOne1 = 4;
    private readonly EnemyState[] _enemies = CreateEnemies();
    private GameObject[] _enemyObs;
    private EnemySpriteChanger[] _enemySCs;
    private GameObject[] _enemySymbols;
    //적 오브젝트 관련
    public GameObject deepOneHybrid1Ob;
    public GameObject deepOneHybrid2Ob;
    public GameObject deepOneHybrid3Ob;
    public GameObject deepOneHybrid4Ob;
    public GameObject deepOne1Ob;
    public EnemySpriteChanger deepOneHybrid1SC;
    public EnemySpriteChanger deepOneHybrid2SC;
    public EnemySpriteChanger deepOneHybrid3SC;
    public EnemySpriteChanger deepOneHybrid4SC;
    public EnemySpriteChanger deepOne1SC;
    public string playerAction = "";
    public string selectEnemy = "";
    public string onPointerEnemy = "";
    public GameObject runAwayButton;
    int enemyCount = 0;
    public GameObject runAwayObject;
    public TextMeshProUGUI runAwayText;
    public GameObject playerMAUI;
    public GameObject maBackButton;

    private static EnemyState[] CreateEnemies()
    {
        EnemyState[] states = new EnemyState[EnemyDefs.All.Length];
        for (int i = 0; i < states.Length; i++)
        {
            states[i] = new EnemyState(EnemyDefs.All[i]);
        }
        return states;
    }
    private bool IsEnemyAttack(int slot)
    {
        return battleState == BattlePhase.EnemyAttack && _actingEnemy == slot;
    }
    private bool IsPointer(int slot)
    {
        return onPointerEnemy == EnemyDefs.All[slot].Id;
    }
    // 적 인덱스 <-> 턴 게이지 칸(0~2) 매핑은 이 표 한 곳에만 둔다.
    // 지금(1:1 외형 유지)은 장소별 고정표다: 귀가길 혼혈1~3 이 칸0~2, 하수도 혼혈4 가 칸0, 심해인1 이 칸1 을 쓴다(칸이 겹친다).
    // PT-2 에서 BattleField.Enemies[3]/Rank 로 "등장하는 적 -> 칸" 을 매 전투 만들며 이 표를 없앤다.
    private static readonly int[] RoadSymbolEnemy = { SlotHybrid1, SlotHybrid2, SlotHybrid3 };
    private static readonly int[] SewerSymbolEnemy = { SlotHybrid4, SlotDeepOne1, SlotHybrid3 }; // 3칸째는 파티 조우(PT-7)만 켠다
    private static readonly int[] EnemySymbolSlot = { 0, 1, 2, 0, 1 };
    private static int EnemyIndexForSymbol(int symbolSlot, bool inSewer)
    {
        return (inSewer ? SewerSymbolEnemy : RoadSymbolEnemy)[symbolSlot];
    }
    private static int SymbolSlotOf(int enemy)
    {
        return EnemySymbolSlot[enemy];
    }
    private static string KindName(EnemyDef def)
    {
        return def.Kind == EnemyKind.DeepOne ? "DeepOne" : "DeepOneHybrid";
    }
    public void OriginPointChange()
    {
        originPoint = player.transform.position;
    }
    void Update()
    {
        if (runAwayButton.activeSelf == true && DataBaseManager.isDebuffShortTempred == true)
        {
            runAwayButton.SetActive(false);
        }
        else if (runAwayButton.activeSelf == false && DataBaseManager.isDebuffShortTempred == false)
        {
            runAwayButton.SetActive(true);
        }
        if (startBattle == true && (enemyTrunSymbol1.activeSelf == true || enemyTrunSymbol2.activeSelf == true || enemyTrunSymbol3.activeSelf == true))
        {
            if (_partyChecked == false)
            {
                _partyChecked = true;
                if (PartyBattleDirector.TryStart(this))
                {
                    return;
                }
            }
            else if (PartyBattleDirector.Running)
            {
                return;
            }
            if (_limbChecked == false)
            {
                _limbChecked = true;
                _limb = SCoW.Core.State.LimbRuntime.BeginBattle(LimbGameState); // 끔이면 null: 부위 굴림·출혈·SAN 충격에 난수를 쓰지 않는다
                LimbToast.SetBattle(true); // 전투 중에는 신체 손상 토스트를 미룬다(전투 UI 와 겹치지 않게)
            }
            if (BattleEngine.IsPlayerDown(DataBaseManager.nowHP, DataBaseManager.nowSan))
            {
                // 사망 화면이 뜬 뒤에는 새 차례를 열지 않는다(사망 오버레이 밑에서 적이 계속 행동하던 문제).
                return;
            }
            EnemyHealthCheck();
            TimeWait();
            StateChecker();
        }
        else
        {
            _partyChecked = false;
            if (_limbChecked)
            {
                _limbChecked = false;
                SCoW.Core.State.LimbRuntime.EndBattle(LimbGameState, _limb); // 전투 종료: 자동 지혈, 부위 상태 기록
                _limb = null;
                LimbToast.SetBattle(false);
            }
        }
        if (DataBaseManager.nowPlace == "BattleRoad")
        {
            if (enemyTrunSymbol1.activeSelf == false && enemyTrunSymbol2.activeSelf == false && enemyTrunSymbol3.activeSelf == false && DataBaseManager.roadBattleEnd == false && DataBaseManager.iSRoadBattleStart == true)
            {
                DataBaseManager.iSRoadBattleStart = false;
                DataBaseManager.isDirecting = true;
                DataBaseManager.roadBattleEnd = true;
                FadingBackGround.Instance.FadeIn();
                Invoke("EndRoadBattle", 1f);
            }
        }
        if (enemyTrunSymbol1.activeSelf == false && enemyTrunSymbol2.activeSelf == false && enemyTrunSymbol3.activeSelf == false && DataBaseManager.sewerBattleChecker == true && DataBaseManager.nowPlace == "InSewer" && DataBaseManager.sewerBattleEndCheck == false)
        {
            DataBaseManager.sewerBattleChecker = false;
            DataBaseManager.sewerBattleEndCheck = true; SewerFlow.OnBattleWon(); // SEWER-1: 이 방의 적 처치 기록
            DataBaseManager.storyDirecting = false;
            FadingBackGround.Instance.FadeInOut();
            Invoke("EndSewerBattle", 1f);
        }
    }
    // ---- PT-5: 다인원 전투 View(PartyBattleDirector)가 칸·적을 가져가는 입구. 솔로(동료 없음)도 옛 룰렛 설정이 꺼져 있으면 1인 파티로 쓴다(GP-7). ----
    private bool _partyChecked;
    // ---- LIMB-1 L3: 솔로 전투의 신체 손상 상태. 모드 끔이면 null. ----
    private LimbBattle _limb;
    private bool _limbChecked;
    private bool _enemyCrit;
    // ---- LIMB-1 L8: 조준(Aimed). 부위를 고른 뒤 평소 공격 메뉴로 이어지고, 판정은 목표치 1/2, 성공하면 적 부위 효과. ----
    private EnemyPart? _aimPart;
    /// <summary>플레이 확인·프로브용: 지금 노리는 적 부위(없으면 null).</summary>
    public EnemyPart? AimPart => _aimPart;
    /// <summary>플레이 확인·프로브용: 이번 전투의 신체 손상 상태(끔이면 null).</summary>
    public LimbBattle Limb => _limb;
    /// <summary>지금 켜져 있는 턴 심볼의 적 상태와 적 인덱스(턴 심볼 칸 순서).</summary>
    public List<EnemyState> PartyEnemies(List<int> indices)
    {
        bool inSewer = DataBaseManager.nowPlace == "InSewer";
        List<EnemyState> list = new List<EnemyState>();
        for (int i = 0; i < _enemySymbols.Length; i++)
        {
            int enemy = EnemyIndexForSymbol(i, inSewer);
            if (enemy >= 0 && _enemySymbols[i].activeSelf == true)
            {
                list.Add(_enemies[enemy]);
                indices.Add(enemy);
            }
        }
        return list;
    }
    public Sprite PlayerSprite()
    {
        return playerRender != null ? playerRender.sprite : null;
    }
    public Sprite EnemySprite(int enemy)
    {
        SpriteRenderer r = enemy >= 0 && enemy < _enemyObs.Length && _enemyObs[enemy] != null ? _enemyObs[enemy].GetComponentInChildren<SpriteRenderer>(true) : null;
        return r != null ? r.sprite : null;
    }
    /// <summary>파티 전투 종료 정산: 죽은 적을 옛 EnemyHealthCheck 와 같이 처리하고, 승리면 옛 종료 흐름(턴 심볼 꺼짐 감지)에 맡기고, 도주는 옛 도주 성공 흐름을 부른다.</summary>
    public void PartyBattleEnd(List<int> enemyIndices, BattleOutcome outcome)
    {
        startBattle = false;
        for (int i = 0; i < enemyIndices.Count; i++)
        {
            int enemy = enemyIndices[i];
            if (_enemies[enemy].IsDead)
            {
                _enemies[enemy].DeathHandled = true;
                _enemyObs[enemy].SetActive(false);
                _enemySymbols[SymbolSlotOf(enemy)].SetActive(false);
                DataBaseManager.enemyDeathCount += 1;
            }
        }
        if (outcome == BattleOutcome.Win)
        {
            for (int i = 0; i < _enemySymbols.Length; i++)
            {
                _enemySymbols[i].SetActive(false);
            }
        }
        else if (outcome == BattleOutcome.Fled)
        {
            if (DataBaseManager.nowPlace != "InSewer")
            {
                ExBattleEnd();
            }
            else
            {
                EndSewerBattle();
            }
        }
    }
    public void CloseButtonUI()
    {
        uiButton.SetActive(false);
    }
    void EndRoadBattle()
    {
        playerActionUi.SetActive(false);
        uiButton.SetActive(true);
        InteractionController.Instance.BattleDialog("End");
        battleState = BattlePhase.SetTurn;
        enemyTrunSymbol1.transform.localPosition = new Vector2(enemyTrunSymbol1.transform.localPosition.x, -130);
        enemyTrunSymbol2.transform.localPosition = new Vector2(enemyTrunSymbol1.transform.localPosition.x, -130);
        enemyTrunSymbol3.transform.localPosition = new Vector2(enemyTrunSymbol1.transform.localPosition.x, -130);
        playerTrunSymbol.transform.localPosition = new Vector2(enemyTrunSymbol1.transform.localPosition.x, -130);
    }
    public void EndSewerBattle()
    {
        playerActionUi.SetActive(false);
        uiButton.SetActive(true);
        DataBaseManager.inSewerStealthSucc = true;
        DialogDatabaseManager.instance.check = true;
        DataBaseManager.isDirecting = false;
        DataBaseManager.storyDirecting = false;
        DataBaseManager.isRollet = false;
        DataBaseManager.endBattle = false;
        DirectingManager.Instance.EndBattle();
    }
    public static BattleManager Instance
    {
        get
        {
            if (null == instance)
            {
                return null;
            }
            return instance;
        }
    }
    public void ExBattleEnd()
    {
        DataBaseManager.roadBattleEnd = true;
        FadingBackGround.Instance.FadeIn();
        Invoke("EndRoadBattle", 1f);
    }
    /// <summary>키보드·패드 대상 선택용: 지금 고를 수 있는 적 오브젝트 이름을 화면 왼쪽부터 담는다.</summary>
    private readonly List<float> _selectXs = new List<float>(5);
    public void CollectSelectableEnemies(List<string> ids)
    {
        ids.Clear();
        _selectXs.Clear();
        for (int i = 0; i < _enemyObs.Length; i++)
        {
            GameObject ob = _enemyObs[i];
            if (ob == null || !ob.activeInHierarchy || _enemies[i].IsDead || ob.GetComponent<EnemySelectButton>() == null)
            {
                continue;
            }
            float x = ob.transform.position.x;
            int at = ids.Count;
            while (at > 0 && x < _selectXs[at - 1])
            {
                at--;
            }
            ids.Insert(at, ob.name);
            _selectXs.Insert(at, x);
        }
    }
    void Awake()
    {
        if (GetComponent<BattleSoloInput>() == null)
        {
            gameObject.AddComponent<BattleSoloInput>();
        }
        playerRender = player.GetComponent<SpriteRenderer>();
        _enemyObs = new[] { deepOneHybrid1Ob, deepOneHybrid2Ob, deepOneHybrid3Ob, deepOneHybrid4Ob, deepOne1Ob };
        _enemySCs = new[] { deepOneHybrid1SC, deepOneHybrid2SC, deepOneHybrid3SC, deepOneHybrid4SC, deepOne1SC };
        _enemySymbols = new[] { enemyTrunSymbol1, enemyTrunSymbol2, enemyTrunSymbol3 };
        for (int i = 0; i < _enemies.Length; i++)
        {
            RollEnemy(i);
        }
        if (null == instance)
        {
            instance = this;
        }
        else
        {
            Destroy(this.gameObject);
        }
    }
    /// <summary>적 한 마리 능력치 재굴림(옛 SetDeepOneHybrid1~4/SetDeepOne1 과 같은 난수 순서).</summary>
    public void RollEnemy(int slot)
    {
        _enemies[slot].Roll(UnityRng.Instance);
    }
    public void SetDeepOneHybrid1()
    {
        RollEnemy(SlotHybrid1);
    }
    public void SetDeepOneHybrid2()
    {
        RollEnemy(SlotHybrid2);
    }
    public void SetDeepOneHybrid3()
    {
        RollEnemy(SlotHybrid3);
    }
    public void SetDeepOneHybrid4()
    {
        RollEnemy(SlotHybrid4);
    }
    public void SetDeepOne1()
    {
        RollEnemy(SlotDeepOne1);
    }
    public void TimeWait()
    {
        if (battleState == BattlePhase.SetTurn)
        {
            fTickTime += Time.deltaTime;
            if (fTickTime >= fDestroyTime)
            {
                fTickTime = 0;
                fDestroyTime = fDestroyTime * 0.98f;
                if (playerTrunSymbol.activeSelf == true)
                {
                    SymbolUp(playerTrunSymbol, DataBaseManager.dex, true, -1, SCoW.Core.State.LimbRuntime.GaugeFactor(LimbGameState));
                }
                bool inSewer = DataBaseManager.nowPlace == "InSewer";
                for (int i = 0; i < _enemySymbols.Length; i++)
                {
                    int enemy = EnemyIndexForSymbol(i, inSewer);
                    if (enemy >= 0 && _enemySymbols[i].activeSelf == true)
                    {
                        SymbolUp(_enemySymbols[i], _enemies[enemy].Dex, false, enemy, EnemyPartRules.GaugeFactor(_enemies[enemy]));
                    }
                }
            }
        }
    }

    // 턴 최소지점 -130, 최대지점 +130
    // Start is called before the first frame update
    void Start()
    {
        battleState = BattlePhase.SetTurn;
    }
    public void SymbolUp(GameObject symbol, float dex, bool isPlayer, int enemyIndex, float gaugeFactor = 1f)
    {
        if (battleState == BattlePhase.SetTurn)
        {
            if (!BattleEngine.IsGaugeFull(symbol.transform.localPosition.y))
            {
                symbol.transform.localPosition = new Vector2(symbol.transform.localPosition.x, BattleEngine.StepGauge(symbol.transform.localPosition.y, dex, isPlayer, gaugeFactor));
            }
            else
            {
                SoundManager.Instance.SetTrunSoundPlay();
                symbol.transform.localPosition = new Vector2(symbol.transform.localPosition.x, BattleEngine.GaugeReset);
                battleState = isPlayer ? BattlePhase.PlayerTurn : BattlePhase.EnemyTurn;
                _actingEnemy = enemyIndex;

                if (isPlayer)
                {
                    roundText.text = "Player Trun";
                }
                else
                {
                    roundText.text = "Enemy Trun";
                }

                roundGameObject.SetActive(true);
            }
        }
    }
    public void StateChecker()
    {
        if (battleState == BattlePhase.EnemyTurn)
        {
            battleState = BattlePhase.EnemyAttack;
            Invoke("EnemySetAction", 1);
        }
        if (battleState == BattlePhase.PlayerTurn)
        {
            if (DataBaseManager.posionDebuff > 0)
            {
                DataBaseManager.posionDebuff -= 1;
                OnDamageObject("player", BattleDamage.Poison.Roll(UnityRng.Instance));
            }
            if (_limb != null && _limb.Active && _limb.Bleeding)
            {
                OnDamageObject("player", LimbBattle.BleedDamage); // Lost 직후 출혈: 자기 차례 시작마다 HP -5(전투 종료 자동 지혈)
            }
            BattleItemManager.Instance.ManageItem();
            if (_limb != null && _limb.Active && _limb.ConsumeStagger())
            {
                // 순화 모드: Crippled 부위가 중상을 또 입으면 단계는 그대로, 이번 차례 1회를 잃는다.
                battleState = BattlePhase.PlayerChoice;
                OpenRoundObject("Your wounds leave you reeling.");
                InvokeEndStagger();
                return;
            }
            battleState = BattlePhase.PlayerChoice;
            Invoke("PlayerSetAction", 1);
        }
    }
    /// <summary>GameRoot 가 없으면 null(LimbRuntime 은 null 을 끔 모드로 취급한다).</summary>
    static SCoW.Core.State.GameState LimbGameState
    {
        get { return GameRoot.Instance != null ? GameRoot.Instance.State : null; }
    }
    void InvokeEndStagger()
    {
        CancelInvoke("EndStaggerTurn"); // 중복 예약 방어: 같은 차례 종료가 두 번 걸리지 않게
        Invoke("EndStaggerTurn", 1.5f);
    }
    void EndStaggerTurn()
    {
        CloseRoundObject();
        TurnEnd();
    }
    void PlayerSetAction()
    {
        roundGameObject.SetActive(false);
        _aimPart = null;
        LimbMenuGate.RefreshActions(this);
        LimbAimMenu.Refresh(this);
        playerActionUi.SetActive(true);
    }
    public void PlayerBackAction()
    {
        SoundManager.Instance.ClickSoundPlay();
        enemySelectUI.SetActive(false);
        playerAttackUi.SetActive(false);
        battleState = BattlePhase.PlayerChoice;
        _aimPart = null;
        LimbAimMenu.CloseParts(this);
        LimbMenuGate.RefreshActions(this);
        LimbAimMenu.Refresh(this);
        playerActionUi.SetActive(true);
    }
    public void PlayerSetAttack()
    {
        _aimPart = null;
        OpenAttackMenu();
    }
    // 조준 버튼: 행동 메뉴를 닫고 부위 고르기를 연다(마우스·키보드·패드 모두 같은 Button 경로).
    public void PlayerSetAimed()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerActionUi.SetActive(false);
        LimbAimMenu.OpenParts(this);
    }
    public void PlayerPickAim(EnemyPart part)
    {
        _aimPart = part;
        LimbAimMenu.CloseParts(this);
        OpenAttackMenu();
    }
    private void OpenAttackMenu()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerActionUi.SetActive(false);
        battleState = BattlePhase.PlayerAttack;
        LimbMenuGate.RefreshAttackMenu(this);
        playerAttackUi.SetActive(true);
    }
    public void PlayerSetSwords()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerAttackUi.SetActive(false);
        playerAction = "PlayerSwords";
        LimbMenuGate.RefreshWeapons(playerSwordsUi, ActionKind.Melee);
        playerSwordsUi.SetActive(true);
    }
    public void PlayerBackSwords()
    {
        SoundManager.Instance.ClickSoundPlay();
        enemySelectUI.SetActive(false);
        playerSwordsUi.SetActive(false);
        playerAction = "PlayerAttack";
        playerAttackUi.SetActive(true);
        playerRender.sprite = stand;
    }
    public void PlayerSetMarkmenship()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerAttackUi.SetActive(false);
        playerAction = "PlayerMarkmen";
        LimbMenuGate.RefreshWeapons(playerMarkmenUi, ActionKind.Ranged);
        playerMarkmenUi.SetActive(true);
    }
    public void PlayerBackMarkmenship()
    {
        SoundManager.Instance.ClickSoundPlay();
        enemySelectUI.SetActive(false);
        playerAttackUi.SetActive(true);
        playerAction = "PlayerAttack";
        playerMarkmenUi.SetActive(false);
        playerRender.sprite = stand;
    }
    public void PlayerSetDeftness()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerAttackUi.SetActive(false);
        playerAction = "PlayerDeftness";
        LimbMenuGate.RefreshWeapons(playerDeftnessUi, ActionKind.Throw);
        playerDeftnessUi.SetActive(true);
    }
    public void PlayerBackDeftness()
    {
        SoundManager.Instance.ClickSoundPlay();
        enemySelectUI.SetActive(false);
        playerAttackUi.SetActive(true);
        playerAction = "PlayerAttack";
        playerDeftnessUi.SetActive(false);
        playerRender.sprite = stand;
    }
    public void PlayerSetReload()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerActionUi.SetActive(false);
        playerAction = "PlayerReload";
        playerReloadUi.SetActive(true);
        playerReloadItemUI.SetActive(true);
    }
    public void PlayerBackReload()
    {
        SoundManager.Instance.ClickSoundPlay();
        playerActionUi.SetActive(true);
        playerAction = "PlayerChoice";
        playerReloadUi.SetActive(false);
        playerRender.sprite = stand;
    }
    public string nowReloadWeapon;
    public void OpenReloadUI(string subject)
    {
        nowReloadWeapon = subject;
        playerReloadItemUI.SetActive(false);
        playerReloadCheckUi.SetActive(true);
    }
    public void StartReload()
    {
        while (DataBaseManager.pistolAmmo > 0)
        {
            if (DataBaseManager.nowSmallPistol == 2)
            {
                break;
            }
            DataBaseManager.nowSmallPistol += 1;
            DataBaseManager.pistolAmmo -= 1;
        }
        while (DataBaseManager.pistolAmmo > 0)
        {
            if (DataBaseManager.nowRevolver == 6)
            {
                break;
            }
            DataBaseManager.nowRevolver += 1;
            DataBaseManager.pistolAmmo -= 1;
        }
        while (DataBaseManager.rifleAmmo > 0)
        {
            if (DataBaseManager.nowRifle == 5)
            {
                break;
            }
            DataBaseManager.nowRifle += 1;
            DataBaseManager.rifleAmmo -= 1;
        }
        while (DataBaseManager.shotgunAmmo > 0)
        {
            if (DataBaseManager.nowShotgun == 2)
            {
                break;
            }
            DataBaseManager.nowShotgun += 1;
            DataBaseManager.shotgunAmmo -= 1;
        }
    }

    public void ReloadOk()
    {
        playerReloadCheckUi.SetActive(false);
        BattleCameraMove.Instance.ZoomPlayer();
        if (nowReloadWeapon == "SmallPistol")
        {
            SoundManager.Instance.BattleSound("SmallPisol_Reload");
            while (DataBaseManager.pistolAmmo > 0)
            {
                if (DataBaseManager.nowSmallPistol == 2)
                {
                    break;
                }
                DataBaseManager.nowSmallPistol += 1;
                DataBaseManager.pistolAmmo -= 1;
            }
            Sequence sequence = NewSequence()
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, smallPistolReload))
            .AppendInterval(2f) // 2초 대기
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
            .AppendCallback(() => BattleCameraMove.Instance.ResetCam())
            .AppendCallback(() => TurnEnd());
        }
        if (nowReloadWeapon == "Revolver")
        {
            SoundManager.Instance.BattleSound("Revolver_Reload");
            while (DataBaseManager.pistolAmmo > 0)
            {
                if (DataBaseManager.nowRevolver == 6)
                {
                    break;
                }
                DataBaseManager.nowRevolver += 1;
                DataBaseManager.pistolAmmo -= 1;
            }
            Sequence sequence = NewSequence()
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, revolverReload))
            .AppendInterval(2f) // 2초 대기
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
            .AppendCallback(() => BattleCameraMove.Instance.ResetCam())
            .AppendCallback(() => TurnEnd());
        }
        if (nowReloadWeapon == "Rifle")
        {
            SoundManager.Instance.BattleSound("Rifle_Reload");
            while (DataBaseManager.rifleAmmo > 0)
            {
                if (DataBaseManager.nowRifle == 5)
                {
                    break;
                }
                DataBaseManager.nowRifle += 1;
                DataBaseManager.rifleAmmo -= 1;
            }
            Sequence sequence = NewSequence()
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, rifleReload))
            .AppendInterval(2f) // 2초 대기
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
            .AppendCallback(() => BattleCameraMove.Instance.ResetCam())
            .AppendCallback(() => TurnEnd());
        }
        if (nowReloadWeapon == "Shotgun")
        {
            SoundManager.Instance.BattleSound("Shotgun_Reload");
            while (DataBaseManager.shotgunAmmo > 0)
            {
                if (DataBaseManager.nowShotgun == 2)
                {
                    break;
                }
                DataBaseManager.nowShotgun += 1;
                DataBaseManager.shotgunAmmo -= 1;
            }
            Sequence sequence = NewSequence()
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, shotgunReload))
            .AppendInterval(2f) // 2초 대기
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
            .AppendCallback(() => BattleCameraMove.Instance.ResetCam())
            .AppendCallback(() => TurnEnd());
        }
    }
    public void ReloadClose()
    {
        playerReloadItemUI.SetActive(true);
        playerReloadCheckUi.SetActive(false);
        nowReloadWeapon = "";
    }

    public void RunAway()
    {
        Debug.Log("Check");
        if (!SCoW.Core.State.LimbRuntime.CanUse(LimbGameState, ActionKind.Run, 0))
        {
            return; // 신체 손상: 다리 결손(모드 B·C)이면 도주 불가(메뉴도 회색이다)
        }
        SoundManager.Instance.ClickSoundPlay();
        enemyCount = 0;
        runAwayObject.SetActive(true);
        for (int i = 0; i < _enemySymbols.Length; i++)
        {
            if (_enemySymbols[i].activeSelf == true)
            {
                enemyCount += 1;
            }
        }
        runAwayText.text = "Attempt to Runaway. You are penalized by the number of enemies.\n\nDex(" + DataBaseManager.dex + ") / " + enemyCount + " = " + DataBaseManager.dex / enemyCount + (RunBonus() > 0 ? " + " + RunBonus() : string.Empty);
    }
    public void RunYes()
    {
        SoundManager.Instance.ClickSoundPlay();
        BattleRollet.Instance.SetBattleRollet("Fabian : Runaway", "DEX / " + enemyCount, SCoW.Core.State.LimbRuntime.FleeTarget(LimbGameState, DataBaseManager.dex / enemyCount + RunBonus()), "RunAway", "DeepOneHybrid", "??? : Hold", "Dex", _enemies[RunAwayOpponentSlot()].Dex);
        runAwayObject.SetActive(false);
    }
    // 도망 판정 상대 Dex 슬롯: 출시판은 혼혈1 고정(프로필 RunAwayOpponent). 규칙 변경 여부는 OpenQuestions 참고.
    private static int RunAwayOpponentSlot()
    {
        for (int i = 0; i < EnemyFxProfiles.All.Length; i++)
        {
            if (EnemyFxProfiles.All[i].RunAwayOpponent)
            {
                return i;
            }
        }
        return SlotHybrid1;
    }
    public void RunNo()
    {
        SoundManager.Instance.ClickSoundPlay();
        runAwayObject.SetActive(false);
    }
    void EnemySetAction()
    {
        // 행동 종류는 슬롯 Def 의 IntentWeights/UsesDeftness 데이터가 정한다(BattleEngine.ChooseIntent).
        roundGameObject.SetActive(false);
        EnemyDef def = _enemies[_actingEnemy].Def;
        EnemyIntent intent = BattleEngine.ChooseIntent(def, UnityRng.Instance);
        if (intent == EnemyIntent.Deftness)
        {
            OpenRoundObject("An enemy tries to attack you with a Deftness.");
            Invoke("EnemyAttackWithDeftness", 1.5f);
        }
        else if (intent == EnemyIntent.SanAttack && EnemyPartRules.ConsumeSanBlock(_enemies[_actingEnemy])) // 머리 조준 효과: 시선 공격 불발
        {
            OpenRoundObject(LimbText.SanAttackFalters);
            InvokeEndStagger();
        }
        else if (intent == EnemyIntent.SanAttack) // 이성 공격
        {
            OpenRoundObject("An enemy tries to initiate suspicious behavior.");
            Invoke("DeepOneSanAttack", 1.5f);
        }
        else if (intent == EnemyIntent.PoisonAttack) // 독 도트 공격
        {
            OpenRoundObject("An enemy tries to initiate suspicious behavior.");
            Invoke("DeepOnePosionAttack", 1.5f);
        }
        else if (def.Kind == EnemyKind.DeepOne) // 일반 공격(심해인)
        {
            OpenRoundObject("An enemy tries to attack you with a Swordsmanship.");
            playerChoiceUi.SetActive(true);
        }
        else // 일반 공격(혼혈)
        {
            OpenRoundObject("An enemy tries to attack you with a MartialArt.");
            playerChoiceUi.SetActive(true);
        }
    }
    public void DeepOneSanAttack()
    {
        if (_actingEnemy < 0) { return; }
        _enemySCs[_actingEnemy].DeepOneSanAttackChange();
        cam.transform.DORotate(new Vector3(0, 0, -1), 0.5f);
        // 연출 삽입
        Sequence sequence = NewSequence()
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, hitted))
        .AppendCallback(() => battlePlayer.PlayerHittedSanAttack())
        .AppendCallback(() => SoundManager.Instance.BattleSound("San_Attack"))
        .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
        .Join(player.transform.DOMove(new Vector3(player.transform.position.x - 3f, player.transform.position.y, -1), 1f))
        .AppendInterval(0.5f) // 2초 대기
        .AppendCallback(() => Rollet.Instance.SetRollet("SAN : Check", "Sanity", DataBaseManager.nowSan, "BattleSan_DeepOne1"));
    }
    public void EndDeepOneSanAttack()
    {
        Sequence sequence = NewSequence()
        .AppendCallback(() => { if (_actingEnemy >= 0) { _enemySCs[_actingEnemy].StandChange(); } })
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
        .AppendCallback(() => battlePlayer.resetPlayer())
        .AppendCallback(() => TurnEnd())
        .AppendCallback(() => CamRotate(0));

    }
    public void DeepOnePosionAttack()
    {
        if (_actingEnemy < 0) { return; }
        Rollet.Instance.SetRollet("??? : Deftness", "Deftness", _enemies[_actingEnemy].Dex, "DeepOneDeftness", "DeepOne");
    }
    public void EnemyAttackWithDeftness()
    {
        if (_actingEnemy < 0) { return; }
        Rollet.Instance.SetRollet("??? : Deftness", "Deftness", _enemies[_actingEnemy].Dex, "EnemyDeftness", "DeepOneHybrid");
    }
    public void ChoiceEvasion()
    {
        playerAction = "evasion";
        if (battleState == BattlePhase.EnemyAttack)
        {
            playerChoiceUi.SetActive(false);
            CloseRoundObject();
            EnemyState e = _enemies[_actingEnemy];
            if (e.Def.Kind == EnemyKind.DeepOne)
            {
                BattleRollet.Instance.SetBattleRollet("Fabian : Evasion", "Evasion", DataBaseManager.evasionPoint, "evasion", KindName(e.Def), "??? : Poking", "SwordsManship", EnemyPartRules.AttackSkill(e, e.Swordsmanship));
            }
            else
            {
                BattleRollet.Instance.SetBattleRollet("Fabian : Evasion", "Evasion", DataBaseManager.evasionPoint, "evasion", KindName(e.Def), "??? : MartialArt", "MartialArt", EnemyPartRules.AttackSkill(e, e.MartialArts));
            }
        }
    }
    public void ChoiceCounterAttack()
    {
        playerAction = "counterattack";
        if (battleState == BattlePhase.EnemyAttack)
        {
            playerChoiceUi.SetActive(false);
            CloseRoundObject();
            EnemyState e = _enemies[_actingEnemy];
            if (e.Def.Kind == EnemyKind.DeepOne)
            {
                BattleRollet.Instance.SetBattleRollet("Fabian : CounterAttack", "MartialArt", DataBaseManager.martialArtsPoint, "counterattack", KindName(e.Def), "??? : Poking", "SwordsManship", EnemyPartRules.AttackSkill(e, e.Swordsmanship));
            }
            else
            {
                BattleRollet.Instance.SetBattleRollet("Fabian : CounterAttack", "MartialArt", DataBaseManager.martialArtsPoint, "counterattack", KindName(e.Def), "??? : MartialArt", "MartialArt", EnemyPartRules.AttackSkill(e, e.MartialArts));
            }
        }
    }
    // 연출 시퀀스는 BattleManager 오브젝트가 파괴되면 같이 죽게 묶는다(씬 전환 뒤 콜백이 파괴된 객체를 건드리는 것을 막음).
    private Sequence NewSequence()
    {
        return DOTween.Sequence().SetLink(gameObject);
    }
    // 룰렛 결과 문자열: evasion·counter·MA·SS 는 짧은 형식("Success"), 나머지는 "Result : ..." 형식.
    private static bool IsSuccess(string result, bool longForm)
    {
        if (longForm)
        {
            return result == "Result : Success" || result == "Result : Critical Success";
        }
        return result == "Success";
    }
    private static void ApplyZoom(CamZoom zoom)
    {
        switch (zoom)
        {
            case CamZoom.Up: BattleCameraMove.Instance.ZoomUp(); break;
            case CamZoom.Midle: BattleCameraMove.Instance.ZoomMidle(); break;
            case CamZoom.Down: BattleCameraMove.Instance.ZoomDown(); break;
        }
    }
    // P14b F1: evasion 5슬롯 x 성공/실패 복제 블록을 통합. 체인 순서·값은 출시판 그대로이고 슬롯 간 차이는 EnemyFxProfiles 값으로 재현한다.
    private void PlayEvade(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        Vector3 playerOrigin = player.transform.position;
        Vector3 enemyOrigin = obj.transform.position;
        if (success || fx.ZoomInEvadeFail)
        {
            ApplyZoom(fx.Zoom);
        }
        sc.DeepOneHybridPunchChange();
        cam.transform.DORotate(new Vector3(0, 0, -fx.RotateDeg), 0.5f);
        Sequence sequence = NewSequence()
        .Append(obj.transform.DOMove(new Vector3(player.transform.position.x + 2.5f, player.transform.position.y - 0.2f, -1), 0.5f));
        if (success)
        {
            // 옛 동작 보존: H1 만 이동 y 가 적 오브젝트 y 이고 z 는 0(나머지는 playerOrigin.y, z -1)
            Vector3 dodgeTo = fx.EvadeYFromEnemy
                ? new Vector3(player.transform.position.x - 4f, enemyOrigin.y)
                : new Vector3(playerOrigin.x - 4f, playerOrigin.y, -1);
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound("Evaision"))
            .Append(player.transform.DOMove(dodgeTo, fx.EvadeMoveSec))
            .Join(obj.transform.DOMove(new Vector3(player.transform.position.x + 1.5f, player.transform.position.y - 0.2f, -1), 0.7f))
            .AppendInterval(0.5f); // 2초 대기
        }
        else
        {
            AppendPlayerHit(sequence, slot, obj, fx.EvadeFailHit);
        }
        sequence
        .AppendCallback(() => sc.StandChange())
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        if (!success && fx.EvadeFailHit.ResetPlayer)
        {
            sequence.AppendCallback(() => battlePlayer.resetPlayer());
        }
        sequence
        .AppendCallback(() => TurnEnd())
        .AppendCallback(() => CamRotate(0))
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    // evasion·counterattack 실패(플레이어가 맞음) 공통 체인. 슬롯별 피격 스타일은 PlayerHitReaction 으로 재현한다.
    private void AppendPlayerHit(Sequence sequence, int slot, GameObject obj, PlayerHitReaction hit)
    {
        AppendHitDamage(sequence, slot, hit);
        sequence
        .AppendCallback(() => SoundManager.Instance.BattleSound(hit.HitSound))
        .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
        .Join(ShakeFx.Position(player.transform, 1, 2, 90))
        .Join(obj.transform.DOMove(new Vector3(player.transform.position.x + 1f, player.transform.position.y), 1.5f))
        .Join(player.transform.DOMove(new Vector3(player.transform.position.x - 3f, player.transform.position.y, -1), 1f))
        .AppendInterval(0.5f); // 2초 대기
    }
    // 플레이어가 맞는 순간 공통 체인: [단검 반응(앞)] hitted 스프라이트 → 피해 → [단검 반응(뒤)]. 앞·뒤는 프로필 DaggerBeforeDamage 로 정한다.
    private void AppendHitDamage(Sequence sequence, int slot, PlayerHitReaction hit)
    {
        bool dagger = hit.PlayerHit == PlayerHitStyle.Dagger;
        if (dagger && hit.DaggerBeforeDamage)
        {
            sequence.AppendCallback(() => battlePlayer.PlayerHittedDagger());
        }
        if (hit.HittedSprite)
        {
            sequence.AppendCallback(() => OnSpriteChangeComplete(playerRender, hitted));
        }
        sequence.AppendCallback(() => DamagePlayer(slot, null));
        if (dagger && !hit.DaggerBeforeDamage)
        {
            sequence.AppendCallback(() => battlePlayer.PlayerHittedDagger());
        }
    }
    // P14b F2: counterattack 5슬롯 x 성공/실패 복제 블록을 통합. 줌은 성공·실패 모두 슬롯 분기 첫 줄(evasion 과 달리 항상).
    private void PlayCounter(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        Vector3 playerOrigin = player.transform.position;
        ApplyZoom(fx.Zoom);
        Vector3 enemyOrigin = obj.transform.position;
        sc.DeepOneHybridPunchChange();
        cam.transform.DORotate(new Vector3(0, 0, -fx.RotateDeg), 0.5f);
        Sequence sequence = NewSequence()
        .Append(obj.transform.DOMove(new Vector3(player.transform.position.x + 2.5f, player.transform.position.y - 0.2f, -1), 0.5f));
        if (success)
        {
            string enemyId = _enemies[slot].Def.Id;
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound("Evaision"))
            .Append(player.transform.DOMove(new Vector3(playerOrigin.x - 4f, playerOrigin.y, -1), 0.5f))
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, punch))
            .Append(player.transform.DOMove(new Vector3(playerOrigin.x - 1f, playerOrigin.y, -1), 0.2f))
            .AppendCallback(() => sc.HittedByPunchChange())
            .AppendCallback(() => CamRotate(fx.RotateDeg))
            .AppendCallback(() => OnDamageObject(enemyId, BattleDamage.Hit1D3.Roll(UnityRng.Instance)))
            .AppendCallback(() => SoundManager.Instance.BattleSound("MartialArts"))
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(obj.transform.DOMove(new Vector3(player.transform.position.x + 8f, player.transform.position.y), 1.5f))
            .Join(player.transform.DOMove(new Vector3(player.transform.position.x + 2, player.transform.position.y, -1), 1f))
            .AppendInterval(0.5f); // 2초 대기
        }
        else
        {
            AppendPlayerHit(sequence, slot, obj, fx.EvadeFailHit);
        }
        sequence
        .AppendCallback(() => sc.StandChange())
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        if (!success && fx.EvadeFailHit.ResetPlayer)
        {
            sequence.AppendCallback(() => battlePlayer.resetPlayer());
        }
        sequence
        .AppendCallback(() => TurnEnd())
        .AppendCallback(() => CamRotate(0))
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    // P14b F3: MA_attack_Counter(맨손 격투) 5슬롯 x 성공/실패 복제 블록을 통합. 체인 순서·값은 출시판 그대로이고 슬롯 차이는 EnemyFxProfiles 값으로 재현한다.
    private void PlayMartialAttack(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        ApplyZoom(fx.Zoom);
        Vector3 enemyOrigin = obj.transform.position;
        playerRender.sprite = punch;
        cam.transform.DORotate(new Vector3(0, 0, fx.RotateDeg), 0.5f);
        // 연출 삽입
        Sequence sequence = NewSequence()
        .Append(player.transform.DOMove(new Vector3(obj.transform.position.x - 5.5f, obj.transform.position.y - 0.2f, -1), 0.5f));
        if (success)
        {
            string enemyId = _enemies[slot].Def.Id;
            sequence
            .AppendCallback(() => sc.HittedByPunchChange())
            .AppendCallback(() => OnDamageObject(enemyId, BattleDamage.Hit1D3.Roll(UnityRng.Instance)))
            .AppendCallback(() => SoundManager.Instance.BattleSound("MartialArts"))
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x + 3f, obj.transform.position.y), 1.5f))
            .Join(player.transform.DOMove(new Vector3(obj.transform.position.x - 3f, obj.transform.position.y, -1), 1f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange())
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        }
        else
        {
            PlayerHitReaction hit = fx.MartialFailHit;
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound("Evaision"))
            .Append(obj.transform.DOMove(new Vector3(obj.transform.position.x + 2f, obj.transform.position.y), 0.5f))
            .AppendCallback(() => sc.DeepOneHybridPunchChange())
            .Append(obj.transform.DOMove(new Vector3(obj.transform.position.x - 2f, obj.transform.position.y, -2), 0.2f));
            AppendHitDamage(sequence, slot, hit);
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound(hit.HitSound))
            .AppendCallback(() => CamRotate(-fx.RotateDeg))
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(player.transform.DOMove(new Vector3(obj.transform.position.x - 7f, obj.transform.position.y, -1), 1f))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x - 3f, obj.transform.position.y), 1.5f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange())
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
            if (hit.ResetPlayer)
            {
                sequence.AppendCallback(() => battlePlayer.resetPlayer());
            }
        }
        // 옛 동작 보존: H4 는 CamRotate(0) 이 TurnEnd 앞, D1 은 뒤, H1~H3 는 없음(TurnEnd 의 ResetCam 에 의존)
        bool camResetFirst = fx.CamRotateResetOnAttack && fx.CamResetBeforeTurnEnd;
        if (camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence.AppendCallback(() => TurnEnd());
        if (fx.CamRotateResetOnAttack && !camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    // P14b F4: Deftness_attack(플레이어 돌·화염병 투척) 5슬롯 x 성공/실패 x 2무기 복제 블록을 통합. 슬롯 차이는 EnemyFxProfiles 값으로 재현한다.
    private void PlayDeftness(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        bool rock = DataBaseManager.battleWeapon == "Rock";
        bool molotov = DataBaseManager.battleWeapon == "Molotov";
        ApplyZoom(fx.Zoom);
        Vector3 playerOrigin = player.transform.position;
        Vector3 enemyOrigin = obj.transform.position;
        if (rock)
        {
            playerRender.sprite = rockReady;
        }
        if (molotov)
        {
            playerRender.sprite = molotovReady;
        }
        cam.transform.DORotate(new Vector3(0, 0, fx.RotateDeg), 0.5f);
        if (!rock && !molotov)
        {
            // 옛 동작 보존: 연출 시퀀스(TurnEnd 포함)가 없다. 돌·화염병일 때만 Deftness_attack 룰렛을 여는 경로라 정상 경로에서는 도달하지 않는 방어 분기다.
            return;
        }
        Sequence sequence = NewSequence();
        if (success)
        {
            string enemyId = _enemies[slot].Def.Id;
            // 옛 동작 보존: H4 의 돌 명중은 피격 스프라이트를 H3 의 SC 로 바꾼다(화염병은 자기 SC)
            EnemySpriteChanger rockHitSc = slot == SlotHybrid4 ? _enemySCs[SlotHybrid3] : sc;
            if (rock)
            {
                sequence.AppendCallback(() => rockHitSc.HittedByShotgunChange());
            }
            else
            {
                sequence.AppendCallback(() => sc.HittedByMolotovChange());
            }
            sequence.AppendCallback(() => OnSpriteChangeComplete(playerRender, deftnessAttack));
            if (rock)
            {
                sequence
                .AppendCallback(() => OnDamageObject(enemyId, BattleDamage.Rock.Roll(UnityRng.Instance)))//1D6
                .AppendCallback(() => SoundManager.Instance.BattleSound("Rock_Attack"));
            }
            else
            {
                sequence
                .AppendCallback(() => OnDamageObject(enemyId, BattleDamage.Molotov.Roll(UnityRng.Instance)))//2d6+2
                .AppendCallback(() => SoundManager.Instance.BattleSound("Molotov_Attack"));
            }
            sequence
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x + 3f, obj.transform.position.y), 1.5f))
            .Join(player.transform.DOMove(new Vector3(playerOrigin.x + 2f, playerOrigin.y, -1), 1f));
        }
        else
        {
            sequence
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, deftnessAttack))
            .AppendCallback(() => SoundManager.Instance.BattleSound("DeftNess_Miss"))
            .Join(player.transform.DOMove(new Vector3(playerOrigin.x + 2f, playerOrigin.y, -1), 1f));
        }
        sequence
        .AppendInterval(0.5f) // 2초 대기
        .AppendCallback(() => sc.StandChange())
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        // 옛 동작 보존: H4 는 CamRotate(0) 이 TurnEnd 앞, D1 은 뒤, H1~H3 는 없음(TurnEnd 의 ResetCam 에 의존)
        bool camResetFirst = fx.CamRotateResetOnAttack && fx.CamResetBeforeTurnEnd;
        if (camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence.AppendCallback(() => TurnEnd());
        if (fx.CamRotateResetOnAttack && !camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    // P14b F4: EnemyDeftness(혼혈3 돌 투척)·DeepOneDeftness(심해인1 독) 적 손재주 공격. 성공=플레이어가 맞음, 실패=뒤로 피함.
    private void PlayEnemyDeftness(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        bool poison = slot == SlotDeepOne1;
        ApplyZoom(fx.Zoom);
        Vector3 playerOrigin = player.transform.position;
        Vector3 enemyOrigin = obj.transform.position;
        if (success && poison)
        {
            sc.DeepOnePoisonChange();
        }
        else
        {
            sc.DeepOneHybridPunchChange();
        }
        cam.transform.DORotate(new Vector3(0, 0, -fx.RotateDeg), 0.5f);
        // 연출 삽입
        Sequence sequence = NewSequence();
        if (success)
        {
            sequence.AppendCallback(() => OnSpriteChangeComplete(playerRender, hitted));
            if (poison)
            {
                sequence
                .AppendCallback(() => DataBaseManager.posionDebuff = 3)
                .AppendCallback(() => battlePlayer.PlayerHittedPosion())
                .AppendCallback(() => SoundManager.Instance.BattleSound("Posion_Attack"));
            }
            else
            {
                sequence
                .AppendCallback(() => DamagePlayer(slot, LimbAttackKind.Thrown))
                .AppendCallback(() => battlePlayer.PlayerHittedRock())
                .AppendCallback(() => SoundManager.Instance.BattleSound("MartialArts"));
            }
            sequence
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(player.transform, 1, 2, 90))
            .Join(player.transform.DOMove(new Vector3(player.transform.position.x - 3f, player.transform.position.y, -1), 1f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange())
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand))
            .AppendCallback(() => battlePlayer.resetPlayer());
        }
        else
        {
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound("Evaision"))
            .Append(player.transform.DOMove(new Vector3(playerOrigin.x - 4f, playerOrigin.y, -1), 1f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange())
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        }
        sequence
        .AppendCallback(() => TurnEnd())
        .AppendCallback(() => CamRotate(0))
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    private enum MeleeKind { None, Dagger, Bat, Axe }
    private static MeleeKind MeleeKindOf(string weapon)
    {
        switch (weapon)
        {
            case "Dagger": return MeleeKind.Dagger;
            case "Bat": return MeleeKind.Bat;
            case "Axe": return MeleeKind.Axe;
            default: return MeleeKind.None;
        }
    }
    // P14b F5: SS_attack_Counter(단검·배트·도끼) 5슬롯 x 성공/실패 x 3무기 복제 블록을 통합. 슬롯 차이는 EnemyFxProfiles(MeleeFailHit 포함)로 재현한다.
    private void PlayMelee(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        MeleeKind kind = MeleeKindOf(DataBaseManager.battleWeapon);
        bool dagger = kind == MeleeKind.Dagger;
        bool bat = kind == MeleeKind.Bat;
        ApplyZoom(fx.Zoom);
        Vector3 enemyOrigin = obj.transform.position;
        if (dagger)
        {
            playerRender.sprite = daggerReady;
        }
        else if (bat)
        {
            playerRender.sprite = batReady;
        }
        else if (kind == MeleeKind.Axe)
        {
            playerRender.sprite = axeReady;
        }
        cam.transform.DORotate(new Vector3(0, 0, fx.RotateDeg), 0.5f);
        if (kind == MeleeKind.None)
        {
            // 옛 동작 보존: 연출 시퀀스(TurnEnd 포함)가 없다. SetEnemy 가 단검·배트·도끼일 때만 SS_attack_Counter 룰렛을 열기 때문에 정상 경로에서는 도달하지 않는 방어 분기다.
            return;
        }
        Sprite attackSprite = dagger ? daggerAttack : (bat ? batAttack : axeAttack);
        Sequence sequence = NewSequence();
        if (success)
        {
            string enemyId = _enemies[slot].Def.Id;
            DiceExpr damage = dagger ? BattleDamage.Dagger : (bat ? BattleDamage.Bat : BattleDamage.Axe);
            string sound = dagger ? "Dagger_Attack" : (bat ? "Bat_Attack" : "Axe_Attack");
            // 옛 동작 보존: H1 의 단검만 사운드가 피해보다 앞, 나머지는 피해 뒤
            bool soundFirst = dagger && slot == SlotHybrid1;
            sequence
            .Append(player.transform.DOMove(new Vector3(obj.transform.position.x - 3.5f, obj.transform.position.y - 0.2f, -1), 0.5f))
            .AppendCallback(() =>
            {
                if (dagger)
                {
                    sc.HittedByNifeChange();
                }
                else if (bat)
                {
                    sc.HittedByBatChange();
                }
                else
                {
                    sc.HittedByAxeChange();
                }
            })
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, attackSprite));
            if (soundFirst)
            {
                sequence.AppendCallback(() => SoundManager.Instance.BattleSound(sound));
            }
            sequence.AppendCallback(() => OnDamageObject(enemyId, damage.Roll(UnityRng.Instance)));
            if (!soundFirst)
            {
                sequence.AppendCallback(() => SoundManager.Instance.BattleSound(sound));
            }
            sequence
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x + 3f, obj.transform.position.y), 1.5f))
            .Join(player.transform.DOMove(new Vector3(obj.transform.position.x - 3f, obj.transform.position.y, -1), 1f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange())
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        }
        else
        {
            PlayerHitReaction hit = fx.MeleeFailHit;
            // 옛 동작 보존: H2·D1 의 배트만 resetPlayer 가 서기 스프라이트 앞(나머지 무기는 뒤)
            bool resetBeforeStand = bat && (slot == SlotHybrid2 || slot == SlotDeepOne1);
            sequence
            .Append(player.transform.DOMove(new Vector3(obj.transform.position.x - 3.5f, obj.transform.position.y - 0.2f, -1), 0.5f))
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, attackSprite))
            .Append(obj.transform.DOMove(new Vector3(obj.transform.position.x + 2f, obj.transform.position.y), 0.5f))
            .AppendCallback(() => sc.DeepOneHybridPunchChange())
            .Append(obj.transform.DOMove(new Vector3(obj.transform.position.x - 2f, obj.transform.position.y, -2), 0.2f));
            AppendHitDamage(sequence, slot, hit);
            sequence
            .AppendCallback(() => SoundManager.Instance.BattleSound(hit.HitSound))
            .AppendCallback(() => CamRotate(-fx.RotateDeg))
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(player.transform.DOMove(new Vector3(obj.transform.position.x - 7f, obj.transform.position.y, -1), 1f))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x - 3f, obj.transform.position.y), 1.5f))
            .AppendInterval(0.5f) // 2초 대기
            .AppendCallback(() => sc.StandChange());
            if (hit.ResetPlayer && resetBeforeStand)
            {
                sequence.AppendCallback(() => battlePlayer.resetPlayer());
            }
            sequence.AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
            if (hit.ResetPlayer && !resetBeforeStand)
            {
                sequence.AppendCallback(() => battlePlayer.resetPlayer());
            }
        }
        // 옛 동작 보존: H4 는 CamRotate(0) 이 TurnEnd 앞, D1 은 뒤, H1~H3 는 없음(TurnEnd 의 ResetCam 에 의존)
        bool camResetFirst = fx.CamRotateResetOnAttack && fx.CamResetBeforeTurnEnd;
        if (camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence.AppendCallback(() => TurnEnd());
        if (fx.CamRotateResetOnAttack && !camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    private enum ShootKind { None = 0, SmallPistol = 1, Revolver = 2, Rifle = 3, Shotgun = 4 } // 값 1~4 는 플레이어 후퇴 거리(x)로도 쓴다
    private static ShootKind ShootKindOf(string weapon)
    {
        switch (weapon)
        {
            case "SmallPistol": return ShootKind.SmallPistol;
            case "Revolver": return ShootKind.Revolver;
            case "Rifle": return ShootKind.Rifle;
            case "Shotgun": return ShootKind.Shotgun;
            default: return ShootKind.None;
        }
    }
    private Sprite ShootAttackSprite(ShootKind kind)
    {
        switch (kind)
        {
            case ShootKind.SmallPistol: return smallPistolAttack;
            case ShootKind.Revolver: return revolverAttack;
            case ShootKind.Rifle: return rifleAttack;
            default: return shotgunAttack;
        }
    }
    private static DiceExpr ShootDamage(ShootKind kind)
    {
        switch (kind)
        {
            case ShootKind.SmallPistol: return BattleDamage.SmallPistol;
            case ShootKind.Revolver: return BattleDamage.Revolver;
            case ShootKind.Rifle: return BattleDamage.Rifle;
            default: return BattleDamage.Shotgun;
        }
    }
    // 사운드 키 접두(출시판 오디오 키라 권총의 "SmallPisol" 오타 유지)
    private static string ShootSoundPrefix(ShootKind kind)
    {
        switch (kind)
        {
            case ShootKind.SmallPistol: return "SmallPisol";
            case ShootKind.Revolver: return "Revolver";
            case ShootKind.Rifle: return "Rifle";
            default: return "Shotgun";
        }
    }
    private static void ShootHitSprite(EnemySpriteChanger sc, ShootKind kind)
    {
        switch (kind)
        {
            case ShootKind.SmallPistol: sc.HittedBySmallPistolChange(); break;
            case ShootKind.Revolver: sc.HittedByRevolverChange(); break;
            case ShootKind.Rifle: sc.HittedByRifleChnage(); break;
            default: sc.HittedByShotgunChange(); break;
        }
    }
    // P14b F6: MS_attack(권총·리볼버·소총·산탄) 5슬롯 x 성공/실패 x 4무기 복제 블록을 통합. 슬롯 차이는 EnemyFxProfiles 로 재현한다.
    private void PlayShoot(int slot, bool success)
    {
        EnemyFxProfile fx = EnemyFxProfiles.All[slot];
        GameObject obj = _enemyObs[slot];
        EnemySpriteChanger sc = _enemySCs[slot];
        string weapon = DataBaseManager.battleWeapon;
        ShootKind kind = ShootKindOf(weapon);
        ApplyZoom(fx.Zoom);
        Vector3 enemyOrigin = obj.transform.position;
        Vector3 playerOrigin = player.transform.position;
        if (kind == ShootKind.SmallPistol)
        {
            playerRender.sprite = smallPistolReady;
        }
        else if (kind == ShootKind.Revolver)
        {
            playerRender.sprite = revolverReady;
        }
        else if (kind == ShootKind.Rifle)
        {
            playerRender.sprite = rifleReady;
        }
        else if (kind == ShootKind.Shotgun)
        {
            playerRender.sprite = shotgunReady;
        }
        cam.transform.DORotate(new Vector3(0, 0, fx.RotateDeg), 0.5f);
        if (kind == ShootKind.None)
        {
            // 옛 동작 보존: 연출 시퀀스(TurnEnd 포함)가 없다. SetEnemy 가 4총일 때만 MS_attack 룰렛을 열기 때문에 정상 경로에서는 도달하지 않는 방어 분기다.
            return;
        }
        Sprite attackSprite = ShootAttackSprite(kind);
        string soundPrefix = ShootSoundPrefix(kind);
        float retreat = (int)kind; // 후퇴 거리: 권총 1, 리볼버 2, 소총 3, 산탄 4
        Sequence sequence = NewSequence();
        if (success)
        {
            string enemyId = _enemies[slot].Def.Id;
            DiceExpr damage = ShootDamage(kind);
            sequence
            .AppendCallback(() => ShootHitSprite(sc, kind))
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, attackSprite))
            .AppendCallback(() => OnDamageObject(enemyId, damage.Roll(UnityRng.Instance)))
            .AppendCallback(() => SoundManager.Instance.BattleSound(soundPrefix + "_Attack"));
            // 옛 동작 보존: H3·H4 의 권총만 명중 사운드(SmallPisol_Hit)가 없다(프로필 SkipPistolHitSound)
            if (kind != ShootKind.SmallPistol || !fx.SkipPistolHitSound)
            {
                sequence.AppendCallback(() => SoundManager.Instance.BattleSound(soundPrefix + "_Hit"));
            }
            sequence
            .Join(ShakeFx.Position(cam.transform, 1, 2, 90))
            .Join(ShakeFx.Position(obj.transform, 1, 2, 90))
            .Join(obj.transform.DOMove(new Vector3(obj.transform.position.x + 3f, obj.transform.position.y), 1.5f))
            .Join(player.transform.DOMove(new Vector3(playerOrigin.x - retreat, playerOrigin.y, -1), 1f));
        }
        else
        {
            sequence
            .AppendCallback(() => OnSpriteChangeComplete(playerRender, attackSprite))
            .AppendCallback(() => SoundManager.Instance.BattleSound(soundPrefix + "_Attack"))
            .Join(player.transform.DOMove(new Vector3(playerOrigin.x - retreat, playerOrigin.y, -1), 1f));
        }
        sequence
        .AppendInterval(0.5f) // 2초 대기
        .AppendCallback(() => sc.StandChange())
        .AppendCallback(() => OnSpriteChangeComplete(playerRender, stand));
        // 옛 동작 보존: H4 는 CamRotate(0) 이 TurnEnd 앞, D1 은 뒤, H1~H3 는 없음(TurnEnd 의 ResetCam 에 의존)
        bool camResetFirst = fx.CamRotateResetOnAttack && fx.CamResetBeforeTurnEnd;
        if (camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence.AppendCallback(() => TurnEnd());
        if (fx.CamRotateResetOnAttack && !camResetFirst)
        {
            sequence.AppendCallback(() => CamRotate(0));
        }
        sequence
        .Append(player.transform.DOMove(originPoint, 0.5f))
        .Join(obj.transform.DOMove(enemyOrigin, 0.5f));
    }
    // 룰렛 결과를 행동별 연출로 보낸다. 슬롯 하나만 고른다(첫 해당 슬롯).
    public void RetrunRolletResult(string PlayerAction, string Success, string Enemy)
    {
        // 적 판정 대성공 여부(신체 손상 대성공 피격용). 대립 판정(회피·반격)에서만 BattleRollet 의 적 결과가 유효하다.
        _enemyCrit = (PlayerAction == "evasion" || PlayerAction == "counterattack") && BattleRollet.Instance != null
            && BattleEngine.ParseLegacyLevel(BattleRollet.Instance.enemyResultEnd.text) == SuccessLevel.CriticalSuccess;
        switch (PlayerAction)
        {
            case "evasion":
                PlayOnFirstSlot(IsEnemyAttack, PlayEvade, IsSuccess(Success, false));
                break;
            case "counterattack":
                PlayOnFirstSlot(IsEnemyAttack, PlayCounter, IsSuccess(Success, false));
                break;
            case "MA_attack_Counter":
                PlayOnFirstSlot(IsPointer, AimWrap(PlayMartialAttack), IsSuccess(Success, false));
                break;
            case "SS_attack_Counter":
                PlayOnFirstSlot(IsPointer, AimWrap(PlayMelee), IsSuccess(Success, false));
                break;
            case "MS_attack":
                PlayOnFirstSlot(IsPointer, AimWrap(PlayShoot), IsSuccess(Success, true));
                break;
            case "Deftness_attack":
                PlayOnFirstSlot(IsPointer, AimWrap(PlayDeftness), IsSuccess(Success, true));
                break;
            case "EnemyDeftness":
                if (HasEnemyDef(SlotHybrid3))
                {
                    PlayEnemyDeftness(SlotHybrid3, IsSuccess(Success, true));
                }
                break;
            case "DeepOneDeftness":
                if (HasEnemyDef(SlotDeepOne1))
                {
                    PlayEnemyDeftness(SlotDeepOne1, IsSuccess(Success, true));
                }
                break;
        }
    }
    // ---- LIMB-1 L8 조준 도우미 ----
    // 조준이면 기능 목표치의 절반(룰렛이 신체 손상 보정을 그 위에 더한다). 조준이 아니면 값 그대로.
    private int AimedPoint(int point)
    {
        return _aimPart.HasValue ? EnemyPartRules.AimTarget(point) : point;
    }
    // 조준 공격의 결과 재생에 부위 효과 적용을 끼운다. 조준이 아니면 원래 재생 동작을 그대로 돌려준다(출시판 경로 불변).
    private System.Action<int, bool> AimWrap(System.Action<int, bool> play)
    {
        if (!_aimPart.HasValue)
        {
            return play;
        }
        EnemyPart part = _aimPart.Value;
        _aimPart = null;
        return (slot, ok) =>
        {
            if (ok && EnemyPartRules.Apply(_enemies[slot], part))
            {
                Debug.Log("[Limb] aim " + part + " on " + _enemies[slot].Def.Id);
                OpenRoundObject(LimbText.EnemyPartHit(part));
            }
            play(slot, ok);
        };
    }
    /// <summary>조준 메뉴를 보일지: 살아 있고 부위(EnemyDef.Parts)가 있는 적이 하나라도 있는가.</summary>
    public bool CanAimAny()
    {
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i] != null && _enemies[i].Def != null && !_enemies[i].IsDead && EnemyPartRules.CanAim(_enemies[i].Def))
            {
                return true;
            }
        }
        return false;
    }
    // 다리 효과가 걸린 적이 살아 있으면 도주 목표치 +20(한 번만).
    private int RunBonus()
    {
        int bonus = 0;
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i] != null)
            {
                bonus = System.Math.Max(bonus, EnemyPartRules.RunBonus(_enemies[i]));
            }
        }
        return bonus;
    }
    private bool HasEnemyDef(int slot)
    {
        return slot < _enemies.Length && slot < EnemyFxProfiles.All.Length && _enemies[slot] != null && _enemies[slot].Def != null;
    }
    private void PlayOnFirstSlot(System.Func<int, bool> isTarget, System.Action<int, bool> play, bool success)
    {
        for (int slot = 0; slot < _enemies.Length && slot < EnemyFxProfiles.All.Length; slot++)
        {
            if (isTarget(slot))
            {
                if (HasEnemyDef(slot))
                {
                    play(slot, success);
                }
                return;
            }
        }
    }
    // 적이 플레이어를 때리는 한 번: 피해(출시판과 같은 순서의 난수) -> 신체 손상 굴림(끔이면 난수 없음). over 가 null 이면 적 데이터의 공격 종류.
    private void DamagePlayer(int slot, LimbAttackKind? over)
    {
        EnemyDef def = _enemies[slot].Def;
        int damage = EnemyPartRules.AdjustDamage(_enemies[slot], def.AttackDamage.Roll(UnityRng.Instance)); // 팔 조준 효과 x0.7(효과 없으면 그대로)
        OnDamageObject("player", damage);
        if (_limb == null || !_limb.Active || DataBaseManager.nowHP <= 0)
        {
            return;
        }
        bool crit = _enemyCrit;
        _enemyCrit = false; // 한 번 쓰면 비운다(룰렛 없는 공격에 직전 값이 남지 않게)
        LimbOutcome o = _limb.Resolve(damage, DataBaseManager.hp, crit, LimbDefs.WeightsFor(over ?? def.LimbAttack, def.LimbWeights), UnityRng.Instance);
        if (o.Kind != LimbOutcome.Result.Hit)
        {
            return;
        }
        Debug.Log("[Limb] " + o.Hit.Part + " " + o.Hit.Before + "->" + o.Hit.After + (o.Hit.Bleeding ? " bleeding" : string.Empty));
        if (!o.NeedsShock)
        {
            return;
        }
        // SAN 충격 판정 1회(2-5). 솔로는 룰렛 UI 없이 자동 판정하고 SAN 만 깎는다(Q-LIMB-22: 3칸 룰렛은 쓰지 않고 결과 토스트만).
        RollResult r = SkillCheck.Roll(UnityRng.Instance, SkillCheck.ClampTarget(DataBaseManager.nowSan), Condition.Nomal);
        int loss = r.IsSuccess ? o.ShockOnSuccess : o.ShockOnFail;
        if (loss > 0)
        {
            BillowUIManager.Instance.SanDown(loss);
            LimbToast.Post(LimbText.Shock(loss));
        }
        else
        {
            LimbToast.Post(LimbText.ShockHeld);
        }
    }
    void OnDamageObject(string subject, int damage, string Weapon = "")
    {
        int enemyIndex = EnemyDefs.IndexOf(subject);
        if (enemyIndex >= 0)
        {
            _enemies[enemyIndex].TakeDamage(damage);
            DamageNumber damageNumber = numberPrefab.Spawn(_enemyObs[enemyIndex].transform.position, damage);
        }
        if (subject == "player")
        {
            if (DataBaseManager.masochism == true)
            {
                BillowUIManager.Instance.HpBattleDown(damage);
            }
            else
            {
                BillowUIManager.Instance.HpBattleDown(damage);
            }
        }
    }
    void OnSpriteChangeComplete(SpriteRenderer subject, Sprite sprite)
    {
        subject.sprite = sprite;
        subject.DOBlendableColor(Color.white, 1);
    }
    void CamRotate(int R)
    {
        cam.transform.DORotate(new Vector3(0, 0, R), 0.5f);
    }
    void EnemyHealthCheck()
    {
        for (int i = 0; i < _enemies.Length; i++)
        {
            if (_enemies[i].IsDead && !_enemies[i].DeathHandled && battleState == BattlePhase.SetTurn)
            {
                // 의도적 차이: 옛 코드는 죽은 적을 매 프레임 다시 처리해 사망 수가 계속 늘고, 이전 전투에서 죽은 적의 칸이 다른 적의 턴 심볼을 껐다. 한 번만 처리한다.
                _enemies[i].DeathHandled = true;
                _enemyObs[i].SetActive(false);
                _enemySymbols[SymbolSlotOf(i)].SetActive(false);
                DataBaseManager.enemyDeathCount += 1;
            }
        }
    }
    public void CloseRoundObject()
    {
        roundText.text = "";
        roundGameObject.SetActive(false);
    }
    public void OpenRoundObject(string text)
    {
        roundText.text = text;
        roundGameObject.SetActive(true);
    }
    public void TurnEnd()
    {
        DataBaseManager.battleWeapon = "";
        battleResetUI.EndTrunReset();
        onPointerEnemy = "";
        playerAction = "";
        selectEnemy = "";
        battleState = BattlePhase.SetTurn;
        _aimPart = null;
        LimbAimMenu.CloseParts(this);
        fDestroyTime = 0.01f;
        BattleCameraMove.Instance.ResetCam();

        playerChoiceUi.SetActive(false);
        playerActionUi.SetActive(false);
        playerAttackUi.SetActive(false);
        playerSwordsUi.SetActive(false);
        playerMarkmenUi.SetActive(false);
        playerReloadUi.SetActive(false);
        playerReloadCheckUi.SetActive(false);
        playerDeftnessUi.SetActive(false);

        player.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, 0);
        // 출시판은 혼혈1 만 z 를 되돌린다(프로필 ResetZOnTurnEnd).
        for (int i = 0; i < _enemyObs.Length && i < EnemyFxProfiles.All.Length; i++)
        {
            if (EnemyFxProfiles.All[i].ResetZOnTurnEnd)
            {
                Vector3 pos = _enemyObs[i].transform.position;
                _enemyObs[i].transform.position = new Vector3(pos.x, pos.y, 0);
            }
        }
    }

    public void SetAciton(string action)
    {
        maBackButton.SetActive(true);
        SoundManager.Instance.ClickSoundPlay();
        BattleManager.Instance.enemySelectUI.SetActive(true);
        playerActionUi.SetActive(false);
        playerAttackUi.SetActive(false);
        playerMAUI.SetActive(true);
        battleState = BattlePhase.SelectEnemy;
        playerAction = action;
    }

    public void BackMA()
    {
        maBackButton.SetActive(false);
        SoundManager.Instance.ClickSoundPlay();
        enemySelectUI.SetActive(false);
        playerAttackUi.SetActive(true);
        playerMAUI.SetActive(false);
        battleState = BattlePhase.PlayerAttack;
    }
    public void SetEnemy(string enemy)
    {
        enemySelectUI.SetActive(false);
        int slot = EnemyDefs.IndexOf(enemy);
        if (slot < 0)
        {
            return;
        }
        EnemyState target = _enemies[slot];
        string kind = KindName(target.Def);
        if (_aimPart.HasValue && !EnemyPartRules.Has(target.Def, _aimPart.Value))
        {
            _aimPart = null; // 부위가 없는 적(보스·면역)을 고르면 평소 공격으로 돌린다
        }
        {
            if (playerAction == "martialarts")
            {
                if (slot == SlotHybrid1)
                {
                    // 옛 코드는 혼혈1 만 여기서 무술 UI 를 닫았다(동치 유지).
                    maBackButton.SetActive(false);
                    playerMAUI.SetActive(false);
                    BattleManager.Instance.enemySelectUI.SetActive(false);
                }
                battleState = BattlePhase.Rollet;
                BattleRollet.Instance.SetBattleRollet("Fabian : Punching", "martialArtsPoint", AimedPoint(DataBaseManager.martialArtsPoint), "MA_attack_Counter", kind, "??? : CounterAttack", "CounterAttack", target.MartialArts);
            }
            if (playerAction == "PlayerSwords")
            {
                playerSwordsUi.SetActive(false);
                if (DataBaseManager.battleWeapon == "Dagger")
                {
                    battleState = BattlePhase.Rollet;
                    BattleRollet.Instance.SetBattleRollet("Fabian : Stab", "swordPoint", AimedPoint(DataBaseManager.swordPoint), "SS_attack_Counter", kind, "??? : CounterAttack", "CounterAttack", target.MartialArts, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Bat")
                {
                    battleState = BattlePhase.Rollet;
                    BattleRollet.Instance.SetBattleRollet("Fabian : Strike", "swordPoint", AimedPoint(DataBaseManager.swordPoint), "SS_attack_Counter", kind, "??? : CounterAttack", "CounterAttack", target.MartialArts, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Axe")
                {
                    battleState = BattlePhase.Rollet;
                    BattleRollet.Instance.SetBattleRollet("Fabian : Strike", "swordPoint", AimedPoint(DataBaseManager.swordPoint), "SS_attack_Counter", kind, "??? : CounterAttack", "CounterAttack", target.MartialArts, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
            }
            if (playerAction == "PlayerMarkmen")
            {
                playerMarkmenUi.SetActive(false);
                if (DataBaseManager.battleWeapon == "SmallPistol")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Shot", "MarkmenshipPoint", AimedPoint(DataBaseManager.gunShotPoint), "MS_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Rifle")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Shot", "MarkmenshipPoint", AimedPoint(DataBaseManager.gunShotPoint), "MS_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Revolver")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Shot", "MarkmenshipPoint", AimedPoint(DataBaseManager.gunShotPoint), "MS_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Shotgun")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Shot", "MarkmenshipPoint", AimedPoint(DataBaseManager.gunShotPoint), "MS_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
            }
            if (playerAction == "PlayerDeftness")
            {
                playerDeftnessUi.SetActive(false);
                if (DataBaseManager.battleWeapon == "Rock")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Throw", "DeftnessPoint", AimedPoint(DataBaseManager.deftnessPoint), "Deftness_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }
                if (DataBaseManager.battleWeapon == "Molotov")
                {
                    battleState = BattlePhase.Rollet;
                    Rollet.Instance.SetRollet("Fabian : Throw", "DeftnessPoint", AimedPoint(DataBaseManager.deftnessPoint), "Deftness_attack", kind, LimbDefs.WeaponHands(DataBaseManager.battleWeapon));
                }

            }
        
        }
    }
}
