/// <summary>
/// 저장하지 않는 일시 플래그(연출·선택·대기 신호). Architecture.md 3절 "일시" 26개 중 15개(P15 3차)와 호출처가 많은 15개(P15 4차: 연출·판정 대기 bool 9·문자열 6)를 DataBaseManager 파사드에서 분리했다.
/// 세이브(GameState·ES3 키)와 무관한 정적 필드이고, 값·초기값(false)·리셋 시점(DataBaseManager.ResetTransientStatics)은 그대로다.
/// </summary>
public static class RuntimeState
{
    /// <summary>포탈(장소 이동) 대기 중.</summary>
    public static bool potalWait;

    /// <summary>인물 상세 열림 표시(쓰기만 있음).</summary>
    public static bool setIntelCharDetail;

    /// <summary>지도 이동 연출 중.</summary>
    public static bool isOpenMap;

    /// <summary>키워드 행에 마우스가 닿음(쓰기만 있음).</summary>
    public static bool conntectMouse;

    /// <summary>전투 룰렛 진행 중.</summary>
    public static bool isBattleRollet;

    /// <summary>씬 전환 중(UiGate 가 읽음).</summary>
    public static bool isScene;

    /// <summary>미사용(옛 옵션 표시).</summary>
    public static bool isOption;

    /// <summary>대사 줄 끝 신호.</summary>
    public static bool endDialogLine;

    /// <summary>대사 스킵 중(DialogManager 가 동기화).</summary>
    public static bool skipActive;

    /// <summary>선택지 행 선택 중.</summary>
    public static bool isSelect;

    /// <summary>판정 취소 신호.</summary>
    public static bool cancelJudge;

    /// <summary>키워드 행 모드.</summary>
    public static bool isKeyword;

    /// <summary>판정 행 모드.</summary>
    public static bool isJudge;

    /// <summary>선택지 표시 중.</summary>
    public static bool selectionOn;

    /// <summary>2번 대사 활성.</summary>
    public static bool isActiveDialog2;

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

    /// <summary>연출 대기 신호(DialogManager→DirectingManager 1프레임).</summary>
    public static bool barMove;

    /// <summary>전투 SAN 연출 대기 신호.</summary>
    public static bool battleSan;

    /// <summary>STR 대사 연출 대기 신호.</summary>
    public static bool strDialogOn;

    /// <summary>두 번째 연출 중.</summary>
    public static bool secondisDirecting;

    /// <summary>스토리 연출 중.</summary>
    public static bool storyDirecting;

    /// <summary>연출 중(대사·입력 대기).</summary>
    public static bool isDirecting;

    /// <summary>걷는 소리 재생 중.</summary>
    public static bool workSound;

    /// <summary>월드 판정 룰렛 진행 중.</summary>
    public static bool isRollet;

    /// <summary>1번 대사 활성.</summary>
    public static bool isActiveDialog1;

    /// <summary>선택한 아이템 키.</summary>
    public static string nowItem = "";

    /// <summary>룰렛 컨디션 이름(Nomal·Good·Bad 등, 룰렛이 읽음).</summary>
    public static string condition = "Nomal";

    /// <summary>조사 중 오브젝트 키(초기값 null, 리셋 시 빈 문자열).</summary>
    public static string selectObject;

    /// <summary>미사용(바라본 오브젝트).</summary>
    public static string lookObject = "";

    /// <summary>현재 판정 선택자(End_Look_Judge 존재).</summary>
    public static string nowSelecter = "End";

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
