using SCoW.Core.Rules;

/// <summary>
/// 신체 손상 UI 문구의 한 자리(LIMB-1 L4). 키 이름은 I2 용어 키 Limb_* 와 같게 맞춰 두었다.
/// 코드가 만드는 UI 는 I2 를 직접 조회하지 않는 현행 관례(SaveText.Pick, UiText)를 따르므로 I2Languages 에셋은 건드리지 않는다.
/// 번역이 필요해지면 이 클래스만 I2 조회로 바꾼다. 문구는 모두 임시.
/// TMP 화면(토스트·수첩)은 TMP 글꼴이 한글을 그릴 때만 한글(ObjectiveBoard.Pick), 옛 Text 화면(설정·캐릭터 생성)은 legacy 인자로 SaveText.Pick 을 쓴다.
/// </summary>
public static class LimbText
{
    private static readonly string[] PartKo = { "오른손", "왼손", "오른팔", "왼팔", "오른다리", "왼다리", "오른눈", "왼눈", "혀" };
    private static readonly string[] PartEn = { "R.Hand", "L.Hand", "R.Arm", "L.Arm", "R.Leg", "L.Leg", "R.Eye", "L.Eye", "Tongue" };
    private static readonly string[] StateKo = { "정상", "부상", "불구", "절단" };
    private static readonly string[] StateEn = { "Sound", "Hurt", "Crippled", "Lost" };
    private static readonly string[] ModeKo = { "끔", "표준", "순화" };
    private static readonly string[] ModeEn = { "Off", "Standard", "Mild" };

    private static string P(string ko, string en)
    {
        return ObjectiveBoard.Pick(ko, en);
    }

    /// <summary>I2 키 Limb_Part_HandR 등.</summary>
    public static string Part(LimbPart p)
    {
        int i = (int)p;
        return P(PartKo[i], PartEn[i]);
    }

    /// <summary>I2 키 Limb_State_Hurt 등.</summary>
    public static string State(LimbState s)
    {
        int i = (int)s;
        return P(StateKo[i], StateEn[i]);
    }

    /// <summary>I2 키 Limb_Mode_Standard 등. legacy 는 옛 Text 화면용.</summary>
    public static string Mode(LimbMode m, bool legacy = false)
    {
        int i = (int)m;
        return legacy ? SaveText.Pick(ModeKo[i], ModeEn[i]) : P(ModeKo[i], ModeEn[i]);
    }

    /// <summary>I2 키 Limb_ModeDesc_Standard 등. 새 게임 선택 화면(옛 Text)의 한 줄 설명.</summary>
    public static string ModeDesc(LimbMode m)
    {
        switch (m)
        {
            case LimbMode.Standard: return SaveText.Pick("다치면 부위가 상한다. 절단도 있다.", "Wounds hurt body parts. Loss is possible.");
            case LimbMode.Mild: return SaveText.Pick("부위가 상해도 절단은 없다.", "Wounds hurt body parts. No loss.");
            default: return SaveText.Pick("신체 손상 없음. 원래 규칙.", "No body injury. Original rules.");
        }
    }

    /// <summary>I2 키 Limb_Setting_Mode. 설정·생성(옛 Text) 화면용.</summary>
    public static string SettingLabel
    {
        get { return SaveText.Pick("신체 손상", "Body Injury"); }
    }

    /// <summary>I2 키 Limb_Tab_Body.</summary>
    public static string BodyTab
    {
        get { return P("몸", "Body"); }
    }

    /// <summary>I2 키 Limb_Toast_Change. 예: "오른팔: 불구".</summary>
    public static string Change(LimbChange c)
    {
        return Part(c.Part) + ": " + State(c.After);
    }

    /// <summary>I2 키 Limb_Toast_Shock.</summary>
    public static string Shock(int loss)
    {
        return P("충격으로 정신력 -" + loss, "Shock: SAN -" + loss);
    }

    /// <summary>I2 키 Limb_Toast_ShockHeld.</summary>
    public static string ShockHeld
    {
        get { return P("충격을 견뎠다", "You hold steady"); }
    }

    /// <summary>I2 키 Limb_Mode_TurnedOn.</summary>
    public static string ModeTurnedOn
    {
        get { return P("신체 손상을 켰다. 지금부터 적용", "Body injury on, from now"); }
    }

    /// <summary>I2 키 Limb_Body_Title.</summary>
    public static string BodyTitle
    {
        get { return P("몸 상태", "Body"); }
    }

    /// <summary>I2 키 Limb_Body_Off.</summary>
    public static string BodyOff
    {
        get { return P("신체 손상 끔", "Body injury is off"); }
    }

    // ---- L5 응급처치·병원(전부 임시 문구, I2 Limb_Aid_* / Limb_Clinic_*) ----

    /// <summary>I2 키 Limb_Aid_Hint. 몸 탭 아래 안내.</summary>
    public static string AidHint(bool hasGauze)
    {
        return hasGauze
            ? P("부위를 눌러 응급처치 (붕대 사용)", "Select a part to treat (uses a bandage)")
            : P("부위를 눌러 응급처치 (붕대 없음 -20)", "Select a part to treat (no bandage: -20)");
    }

    /// <summary>I2 키 Limb_Aid_Skill. 판정 창 제목.</summary>
    public static string AidSkill(LimbPart p)
    {
        return "Fabian : First aid (" + PartEn[(int)p] + ")";
    }

    /// <summary>I2 키 Limb_Aid_Done.</summary>
    public static string AidDone(LimbPart p)
    {
        return P("응급처치 성공: " + PartKo[(int)p], "First aid: " + PartEn[(int)p]);
    }

    /// <summary>I2 키 Limb_Aid_Failed.</summary>
    public static string AidFailed
    {
        get { return P("응급처치에 실패했다", "First aid failed"); }
    }

    /// <summary>I2 키 Limb_Clinic_Title. 진료·선택지 창은 옛 Text 글꼴이라 SaveText.Pick(legacy) 를 쓴다.</summary>
    public static string ClinicTitle
    {
        get { return SaveText.Pick("케이트의 진료", "Kate's clinic"); }
    }

    /// <summary>I2 키 Limb_Clinic_Treat. 예: "오른팔 치료 (진료비 4)".</summary>
    public static string ClinicTreat(LimbPart p, int fee)
    {
        return SaveText.Pick(PartKo[(int)p] + " 치료 (진료비 " + fee + ")", "Treat " + PartEn[(int)p] + " (fee " + fee + ")");
    }

    /// <summary>I2 키 Limb_Clinic_Crutch.</summary>
    public static string ClinicCrutch
    {
        get { return SaveText.Pick("목발을 받는다", "Receive a crutch"); }
    }

    /// <summary>I2 키 Limb_Clinic_Wheelchair.</summary>
    public static string ClinicWheelchair
    {
        get { return SaveText.Pick("휠체어를 받는다", "Receive a wheelchair"); }
    }

    /// <summary>I2 키 Limb_Clinic_Bandage.</summary>
    public static string ClinicBandage(int price)
    {
        return SaveText.Pick("붕대를 산다 (" + price + ")", "Buy a bandage (" + price + ")");
    }

    /// <summary>I2 키 Limb_Clinic_Leave.</summary>
    public static string ClinicLeave
    {
        get { return SaveText.Pick("그만둔다", "Never mind"); }
    }

    /// <summary>I2 키 Limb_Clinic_Treated.</summary>
    public static string ClinicTreated(LimbPart p)
    {
        return P(PartKo[(int)p] + ": 치료로 부상 단계로", PartEn[(int)p] + ": treated, now Hurt");
    }

    /// <summary>I2 키 Limb_Clinic_GotCrutch.</summary>
    public static string ClinicGotCrutch
    {
        get { return P("목발을 받았다", "Received a crutch"); }
    }

    /// <summary>I2 키 Limb_Clinic_GotWheelchair.</summary>
    public static string ClinicGotWheelchair
    {
        get { return P("휠체어를 받았다", "Received a wheelchair"); }
    }

    /// <summary>I2 키 Limb_Clinic_NoWealth.</summary>
    public static string ClinicNoWealth
    {
        get { return P("돈이 모자란다", "Not enough wealth"); }
    }

    /// <summary>I2 키 Limb_Clinic_BandageBought.</summary>
    public static string ClinicBandageBought
    {
        get { return P("붕대 +1", "Bandage +1"); }
    }

    // ---- L8 적 부위 조준(전부 임시 문구, I2 Limb_Aim_*). 다인원 View 는 옛 영문 임시 문구 관례(TODO(I2)), 솔로 TMP 화면은 P() ----

    private static readonly string[] EnemyPartKo = { "머리", "팔", "다리" };
    private static readonly string[] EnemyPartEn = { "Head", "Arm", "Leg" };

    /// <summary>I2 키 Limb_Body_Kick·Headbutt·Bite. 양손을 못 쓸 때 공격 버튼 이름(다인원 View 는 영문 임시, 룰렛 UI 와 같은 영문).</summary>
    public static string BodyStrikeLabel(BodyStrike b)
    {
        switch (b)
        {
            case BodyStrike.Kick: return P("발차기", "Kick");
            case BodyStrike.Bite: return P("물어뜯기", "Bite");
            default: return P("박치기", "Headbutt");
        }
    }

    /// <summary>I2 키 Limb_Weapon_Locked. 잠긴 무기 메뉴의 사유 한 줄.</summary>
    public static string WeaponLocked
    {
        get { return P("양손을 쓸 수 없어 무기를 쥘 수 없다", "No usable hands: cannot hold a weapon"); }
    }

    /// <summary>I2 키 Limb_Weapon_OneHand. 두손 무기를 한손으로 쓸 때 안내(감점).</summary>
    public static string WeaponOneHand
    {
        get { return P("한 손으로 쥔다: 명중 -" + (-LimbRules.OneHandSubMod), "One-handed grip: hit -" + (-LimbRules.OneHandSubMod)); }
    }

    /// <summary>다인원 View 영문 사유(I2 키 Limb_Weapon_Locked 와 같은 뜻).</summary>
    public const string WeaponLockedEn = "No usable hands: cannot hold a weapon.";

    /// <summary>I2 키 Limb_Aim_Label. 다인원 View 메뉴 줄(영문 임시). shot 이면 사격 조준.</summary>
    public static string AimedLabel(bool shot)
    {
        return shot ? "Aimed Shot" : "Aimed";
    }

    /// <summary>I2 키 Limb_Aim_Tip. 다인원 View 메뉴 설명(영문 임시).</summary>
    public static string AimedTip()
    {
        return "Target a body part at half your skill. Success cripples it for the fight.";
    }

    /// <summary>I2 키 Limb_Aim_Part_Head 등. 다인원 View 부위 줄(영문 임시).</summary>
    public static string EnemyPartName(EnemyPart p)
    {
        return EnemyPartEn[(int)p];
    }

    /// <summary>I2 키 Limb_Aim_Tip_Head 등. 다인원 View 부위 설명(영문 임시).</summary>
    public static string EnemyPartTip(EnemyPart p)
    {
        switch (p)
        {
            case EnemyPart.Head: return "Its gaze attack fails twice; its attacks are easier to dodge.";
            case EnemyPart.Arm: return "Its attack damage is cut to 70%.";
            default: return "It acts slower; fleeing gets easier.";
        }
    }

    /// <summary>I2 키 Limb_Aim_Button. 솔로 행동 메뉴 버튼.</summary>
    public static string AimedButton
    {
        get { return P("조준", "Aimed"); }
    }

    /// <summary>I2 키 Limb_Aim_Part_Head 등. 솔로 부위 버튼.</summary>
    public static string EnemyPartButton(EnemyPart p)
    {
        return P(EnemyPartKo[(int)p], EnemyPartEn[(int)p]);
    }

    /// <summary>I2 키 Limb_Aim_Back.</summary>
    public static string AimBack
    {
        get { return P("뒤로", "Back"); }
    }

    /// <summary>I2 키 Limb_Aim_Hit. 솔로 전투 안내 한 줄(부위 효과가 걸렸을 때).</summary>
    public static string EnemyPartHit(EnemyPart p)
    {
        return P("적의 " + EnemyPartKo[(int)p] + "을 맞혔다", "The enemy's " + EnemyPartEn[(int)p] + " is struck");
    }

    /// <summary>I2 키 Limb_Aim_Falter. 머리 효과로 시선 공격이 불발됐을 때.</summary>
    public static string SanAttackFalters
    {
        get { return P("적의 시선이 흔들린다", "The enemy's gaze falters"); }
    }
}
