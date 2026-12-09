/// <summary>
/// 저장하지 않는 일시 플래그(연출·선택·대기 신호). Architecture.md 3절 "일시" 필드 30개(P15 3·4차)와 keywordDowner(5차)를 DataBaseManager 파사드에서 분리했다. 소유자별(대사·연출·룰렛·지도·아이템) 구역으로 나눴고 외부 호출 이름은 그대로다(호출 치환은 후속).
/// 세이브(GameState·ES3 키)와 무관한 정적 필드이고, 값·초기값(false)·리셋 시점(DataBaseManager.ResetTransientStatics)은 그대로다.
/// </summary>
public static class RuntimeState
{
    // ---- 대사(DialogManager·InteractionController·선택지·키워드 행) ----

    /// <summary>대사 줄 끝 신호.</summary>
    public static bool endDialogLine;

    /// <summary>대사 스킵 중(DialogManager 가 동기화).</summary>
    public static bool skipActive;

    /// <summary>1번 대사 활성.</summary>
    public static bool isActiveDialog1;

    /// <summary>2번 대사 활성.</summary>
    public static bool isActiveDialog2;

    /// <summary>STR 대사 연출 대기 신호.</summary>
    public static bool strDialogOn;

    /// <summary>선택지 행 선택 중.</summary>
    public static bool isSelect;

    /// <summary>선택지 표시 중.</summary>
    public static bool selectionOn;

    /// <summary>키워드 행 모드.</summary>
    public static bool isKeyword;

    /// <summary>판정 행 모드.</summary>
    public static bool isJudge;

    /// <summary>키워드 행에 마우스가 닿음(쓰기만 있음).</summary>
    public static bool conntectMouse;

    /// <summary>키워드 대사에 쓸 키워드(수첩 키워드 사용 때 설정). Reset 대상이 아니다(옛 DataBaseManager.keywordDowner 와 같음, P15 5차).</summary>
    public static string keywordDowner;

    // ---- 연출(DirectingManager·FadingBackGround·UiGate) ----

    /// <summary>연출 중(대사·입력 대기).</summary>
    public static bool isDirecting;

    /// <summary>스토리 연출 중.</summary>
    public static bool storyDirecting;

    /// <summary>두 번째 연출 중.</summary>
    public static bool secondisDirecting;

    /// <summary>연출 대기 신호(DialogManager→DirectingManager 1프레임).</summary>
    public static bool barMove;

    /// <summary>전투 SAN 연출 대기 신호.</summary>
    public static bool battleSan;

    /// <summary>걷는 소리 재생 중.</summary>
    public static bool workSound;

    /// <summary>씬 전환 중(UiGate 가 읽음).</summary>
    public static bool isScene;

    // ---- 룰렛·판정(Rollet·BattleRollet·End_Look_Judge) ----

    /// <summary>월드 판정 룰렛 진행 중.</summary>
    public static bool isRollet;

    /// <summary>전투 룰렛 진행 중.</summary>
    public static bool isBattleRollet;

    /// <summary>룰렛 컨디션 이름(Nomal·Good·Bad 등, 룰렛이 읽음).</summary>
    public static string condition = "Nomal";

    /// <summary>판정 취소 신호.</summary>
    public static bool cancelJudge;

    /// <summary>현재 판정 선택자(End_Look_Judge 존재).</summary>
    public static string nowSelecter = "End";

    // ---- 지도·조사(MapManager·PotalPoint·Intel_ObtoUI) ----

    /// <summary>포탈(장소 이동) 대기 중.</summary>
    public static bool potalWait;

    /// <summary>지도 이동 연출 중.</summary>
    public static bool isOpenMap;

    /// <summary>조사 중 오브젝트 키(초기값 null, 리셋 시 빈 문자열).</summary>
    public static string selectObject;

    /// <summary>미사용(바라본 오브젝트).</summary>
    public static string lookObject = "";

    // ---- 아이템·수첩(ItemUI·IntelManager) ----

    /// <summary>GameRoot.StateChanged 로 알리는 일시 키 이름(isItemUI).</summary>
    public const string ItemUiKey = "isItemUI";

    private static bool _isItemUI;

    /// <summary>인벤토리(아이템 UI) 열림. 바뀔 때 GameRoot.StateChanged(ItemUiKey)를 올린다(DialogDatabaseManager 가 아이템 CSV 로 바꿨다 되돌린다, C-2 P12·P13).</summary>
    public static bool isItemUI
    {
        get => _isItemUI;
        set
        {
            if (_isItemUI == value) { return; }
            _isItemUI = value;
            GameRoot.NotifyTransient(ItemUiKey);
        }
    }

    /// <summary>선택한 아이템 키.</summary>
    public static string nowItem = "";

    /// <summary>인물 상세 열림 표시(쓰기만 있음).</summary>
    public static bool setIntelCharDetail;

    /// <summary>미사용(옛 옵션 표시).</summary>
    public static bool isOption;

    /// <summary>새 게임·타이틀 복귀 때 모두 false 로(옛 ResetTransientStatics 와 같은 값).</summary>
    public static void Reset()
    {
        potalWait = false;
        setIntelCharDetail = false;
        isOpenMap = false;
        conntectMouse = false;
        isBattleRollet = false;
        isScene = false;
        isOption = false;
        endDialogLine = false;
        skipActive = false;
        isSelect = false;
        cancelJudge = false;
        isKeyword = false;
        isJudge = false;
        selectionOn = false;
        isActiveDialog2 = false;
        barMove = false;
        battleSan = false;
        strDialogOn = false;
        secondisDirecting = false;
        storyDirecting = false;
        isItemUI = false;
        workSound = false;
        isDirecting = false;
        isRollet = false;
        isActiveDialog1 = false;
        nowItem = "";
        condition = "Nomal";
        selectObject = "";
        lookObject = "";
        nowSelecter = "End";
    }
}
