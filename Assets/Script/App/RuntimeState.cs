/// <summary>
/// 저장하지 않는 일시 플래그(연출·선택·대기 신호). Architecture.md 3절 "일시" 26개 중 호출처가 적은 15개를 DataBaseManager 파사드에서 분리했다(P15 3차).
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
    }
}
