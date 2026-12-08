using SCoW.Core.Rules;
using SCoW.Core.Ui;

/// <summary>
/// 신체 손상 UI 문구의 한 자리(LIMB-1 L4). 문구는 Core 표(UiTermTable, I2 용어 키 Limb_*)에서 UiTerms 로 조회한다.
/// 화면 언어는 UiTermResolver 가 정한다: TMP 화면은 TMP 글꼴이 한글을 그릴 때만 한글, 옛 Text 화면(설정·캐릭터 생성·진료 창)은 legacy 로 SaveText 기준.
/// </summary>
public static class LimbText
{
    private static readonly string[] PartKeys =
    {
        "Limb_Part_HandR", "Limb_Part_HandL", "Limb_Part_ArmR", "Limb_Part_ArmL", "Limb_Part_LegR", "Limb_Part_LegL",
        "Limb_Part_EyeR", "Limb_Part_EyeL", "Limb_Part_Tongue"
    };
    private static readonly string[] StateKeys = { "Limb_State_Sound", "Limb_State_Hurt", "Limb_State_Crippled", "Limb_State_Lost" };
    private static readonly string[] ModeKeys = { "Limb_Mode_Off", "Limb_Mode_Standard", "Limb_Mode_Mild" };
    private static readonly string[] EnemyPartKeys = { "Limb_Aim_Part_Head", "Limb_Aim_Part_Arm", "Limb_Aim_Part_Leg" };
    private static readonly string[] EnemyPartTipKeys = { "Limb_Aim_Tip_Head", "Limb_Aim_Tip_Arm", "Limb_Aim_Tip_Leg" };

    private static string T(string key)
    {
        return UiTerms.Get(key, false);
    }

    private static string TL(string key)
    {
        return UiTerms.Get(key, true);
    }

    /// <summary>I2 키 Limb_Part_HandR 등.</summary>
    public static string Part(LimbPart p)
    {
        return T(PartKeys[(int)p]);
    }

    /// <summary>I2 키 Limb_State_Hurt 등.</summary>
    public static string State(LimbState s)
    {
        return T(StateKeys[(int)s]);
    }

    /// <summary>I2 키 Limb_Mode_Standard 등. legacy 는 옛 Text 화면용.</summary>
    public static string Mode(LimbMode m, bool legacy = false)
    {
        return UiTerms.Get(ModeKeys[(int)m], legacy);
    }

    /// <summary>I2 키 Limb_ModeDesc_Standard 등. 새 게임 선택 화면(옛 Text)의 한 줄 설명.</summary>
    public static string ModeDesc(LimbMode m)
    {
        switch (m)
        {
            case LimbMode.Standard: return TL("Limb_ModeDesc_Standard");
            case LimbMode.Mild: return TL("Limb_ModeDesc_Mild");
            default: return TL("Limb_ModeDesc_Off");
        }
    }

    /// <summary>I2 키 Limb_Setting_Mode. 설정·생성(옛 Text) 화면용.</summary>
    public static string SettingLabel
    {
        get { return TL("Limb_Setting_Mode"); }
    }

    /// <summary>I2 키 Limb_Tab_Body.</summary>
    public static string BodyTab
    {
        get { return T("Limb_Tab_Body"); }
    }

    /// <summary>예: "오른팔: 불구". Part·State 를 이은 합성 문구(키 없음).</summary>
    public static string Change(LimbChange c)
    {
        return Part(c.Part) + ": " + State(c.After);
    }

    /// <summary>I2 키 Limb_Toast_Shock.</summary>
    public static string Shock(int loss)
    {
        return UiTerms.Format("Limb_Toast_Shock", loss);
    }

    /// <summary>I2 키 Limb_Toast_ShockHeld.</summary>
    public static string ShockHeld
    {
        get { return T("Limb_Toast_ShockHeld"); }
    }

    /// <summary>I2 키 Limb_Mode_TurnedOn.</summary>
    public static string ModeTurnedOn
    {
        get { return T("Limb_Mode_TurnedOn"); }
    }

    /// <summary>I2 키 Limb_Body_Title.</summary>
    public static string BodyTitle
    {
        get { return T("Limb_Body_Title"); }
    }

    /// <summary>I2 키 Limb_Body_Off.</summary>
    public static string BodyOff
    {
        get { return T("Limb_Body_Off"); }
    }

    // ---- L5 응급처치·병원(I2 Limb_Aid_* / Limb_Clinic_*) ----

    /// <summary>I2 키 Limb_Aid_Hint / Limb_Aid_HintNoGauze. 몸 탭 아래 안내.</summary>
    public static string AidHint(bool hasGauze)
    {
        return T(hasGauze ? "Limb_Aid_Hint" : "Limb_Aid_HintNoGauze");
    }

    /// <summary>I2 키 Limb_Aid_Skill. 판정 창 제목.</summary>
    public static string AidSkill(LimbPart p)
    {
        return UiTerms.Format("Limb_Aid_Skill", Part(p));
    }

    /// <summary>I2 키 Limb_Aid_Done.</summary>
    public static string AidDone(LimbPart p)
    {
        return UiTerms.Format("Limb_Aid_Done", Part(p));
    }

    /// <summary>I2 키 Limb_Aid_Failed.</summary>
    public static string AidFailed
    {
        get { return T("Limb_Aid_Failed"); }
    }

    /// <summary>I2 키 Limb_Clinic_Title. 진료·선택지 창은 옛 Text 글꼴이라 legacy 조회.</summary>
    public static string ClinicTitle
    {
        get { return TL("Limb_Clinic_Title"); }
    }

    /// <summary>I2 키 Limb_Clinic_Treat. 예: "오른팔 치료 (진료비 4)".</summary>
    public static string ClinicTreat(LimbPart p, int fee)
    {
        return UiTerms.Format("Limb_Clinic_Treat", true, UiTerms.Get(PartKeys[(int)p], true), fee);
    }

    /// <summary>I2 키 Limb_Clinic_Crutch.</summary>
    public static string ClinicCrutch
    {
        get { return TL("Limb_Clinic_Crutch"); }
    }

    /// <summary>I2 키 Limb_Clinic_Wheelchair.</summary>
    public static string ClinicWheelchair
    {
        get { return TL("Limb_Clinic_Wheelchair"); }
    }

    /// <summary>I2 키 Limb_Clinic_Bandage.</summary>
    public static string ClinicBandage(int price)
    {
        return UiTerms.Format("Limb_Clinic_Bandage", true, price);
    }

    /// <summary>I2 키 Limb_Clinic_Leave.</summary>
    public static string ClinicLeave
    {
        get { return TL("Limb_Clinic_Leave"); }
    }

    /// <summary>I2 키 Limb_Clinic_Treated.</summary>
    public static string ClinicTreated(LimbPart p)
    {
        return UiTerms.Format("Limb_Clinic_Treated", Part(p));
    }

    /// <summary>I2 키 Limb_Clinic_GotCrutch.</summary>
    public static string ClinicGotCrutch
    {
        get { return T("Limb_Clinic_GotCrutch"); }
    }

    /// <summary>I2 키 Limb_Clinic_GotWheelchair.</summary>
    public static string ClinicGotWheelchair
    {
        get { return T("Limb_Clinic_GotWheelchair"); }
    }

    /// <summary>I2 키 Limb_Clinic_NoWealth.</summary>
    public static string ClinicNoWealth
    {
        get { return T("Limb_Clinic_NoWealth"); }
    }

    /// <summary>I2 키 Limb_Clinic_BandageBought.</summary>
    public static string ClinicBandageBought
    {
        get { return T("Limb_Clinic_BandageBought"); }
    }

    // ---- L8 적 부위 조준(I2 Limb_Aim_*) ----

    /// <summary>I2 키 Limb_Body_Kick·Headbutt·Bite. 양손을 못 쓸 때 공격 버튼 이름.</summary>
    public static string BodyStrikeLabel(BodyStrike b)
    {
        switch (b)
        {
            case BodyStrike.Kick: return T("Limb_Body_Kick");
            case BodyStrike.Bite: return T("Limb_Body_Bite");
            default: return T("Limb_Body_Headbutt");
        }
    }

    /// <summary>I2 키 Limb_Weapon_Locked. 잠긴 무기 메뉴의 사유 한 줄.</summary>
    public static string WeaponLocked
    {
        get { return T("Limb_Weapon_Locked"); }
    }

    /// <summary>I2 키 Limb_Weapon_OneHand. 두손 무기를 한손으로 쓸 때 안내(감점).</summary>
    public static string WeaponOneHand
    {
        get { return UiTerms.Format("Limb_Weapon_OneHand", -LimbRules.OneHandSubMod); }
    }

    /// <summary>다인원 View 영문 사유(I2 키 Limb_Weapon_Locked 와 같은 뜻, 마침표 포함).</summary>
    public const string WeaponLockedEn = "No usable hands: cannot hold a weapon.";

    /// <summary>I2 키 Limb_Aim_Label / Limb_Aim_LabelShot. 메뉴 줄. shot 이면 사격 조준.</summary>
    public static string AimedLabel(bool shot)
    {
        return T(shot ? "Limb_Aim_LabelShot" : "Limb_Aim_Label");
    }

    /// <summary>I2 키 Limb_Aim_Tip. 메뉴 설명.</summary>
    public static string AimedTip()
    {
        return T("Limb_Aim_Tip");
    }

    /// <summary>I2 키 Limb_Aim_Part_Head 등. 다인원 View 부위 줄.</summary>
    public static string EnemyPartName(EnemyPart p)
    {
        return T(EnemyPartKeys[(int)p]);
    }

    /// <summary>I2 키 Limb_Aim_Tip_Head 등. 다인원 View 부위 설명.</summary>
    public static string EnemyPartTip(EnemyPart p)
    {
        return T(EnemyPartTipKeys[(int)p]);
    }

    /// <summary>I2 키 Limb_Aim_Label. 솔로 행동 메뉴 버튼.</summary>
    public static string AimedButton
    {
        get { return T("Limb_Aim_Label"); }
    }

    /// <summary>I2 키 Limb_Aim_Part_Head 등. 솔로 부위 버튼.</summary>
    public static string EnemyPartButton(EnemyPart p)
    {
        return T(EnemyPartKeys[(int)p]);
    }

    /// <summary>I2 키 Limb_Aim_Back.</summary>
    public static string AimBack
    {
        get { return T("Limb_Aim_Back"); }
    }

    /// <summary>I2 키 Limb_Aim_Hit. 솔로 전투 안내 한 줄(부위 효과가 걸렸을 때).</summary>
    public static string EnemyPartHit(EnemyPart p)
    {
        return UiTerms.Format("Limb_Aim_Hit", T(EnemyPartKeys[(int)p]));
    }

    /// <summary>I2 키 Limb_Aim_Falter. 머리 효과로 시선 공격이 불발됐을 때.</summary>
    public static string SanAttackFalters
    {
        get { return T("Limb_Aim_Falter"); }
    }
}
