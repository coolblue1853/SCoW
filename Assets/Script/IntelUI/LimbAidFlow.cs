using SCoW.Core.Rules;
using SCoW.Core.State;

/// <summary>
/// 응급처치 흐름(LIMB-1 L5, View). 수첩 "몸" 탭에서 부위를 고르면 의술 판정 룰렛(subject "LimbAid")을 띄우고,
/// 결과가 오면 붕대를 쓰고 효과를 반영한다. 판정은 기존 Rollet 흐름 그대로, 규칙·붕대·저장은 LimbRuntime 이 한다.
/// 붕대가 없으면 목표치 -20(LimbCare.NoGauzeMod). 판정을 Esc 로 취소하면 아무것도 쓰지 않는다.
/// </summary>
public static class LimbAidFlow
{
    private static LimbPart _part;
    private static bool _usedGauze;
    private static bool _active;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _active = false;
    }

    /// <summary>판정을 시작한다. 이미 판정 중이거나 효과가 없는 부위면 false.</summary>
    public static bool Begin(LimbPart p)
    {
        if (GameRoot.Instance == null || Rollet.Instance == null || DataBaseManager.isRollet)
        {
            return false;
        }
        GameState s = GameRoot.Instance.State;
        if (!LimbRuntime.CanFirstAid(s, p))
        {
            return false;
        }
        _part = p;
        _usedGauze = LimbRuntime.HasGauze(s);
        _active = true;
        Rollet.Instance.SetRollet(LimbText.AidSkill(p), "Medicine", LimbRuntime.FirstAidTarget(s, DataBaseManager.medicinePoint), "LimbAid");
        return true;
    }

    /// <summary>판정 시작 전에 Esc 로 취소했을 때(Rollet 취소 경로). 붕대·부위는 건드리지 않는다.</summary>
    public static void OnCancel()
    {
        _active = false;
    }

    /// <summary>Rollet 가 판정을 끝냈을 때(subject "LimbAid") 부른다.</summary>
    public static void OnResult(bool success)
    {
        if (!_active || GameRoot.Instance == null)
        {
            return;
        }
        _active = false;
        bool effect = LimbRuntime.FinishFirstAid(GameRoot.Instance.State, _part, success, _usedGauze);
        LimbToast.Post(effect ? LimbText.AidDone(_part) : LimbText.AidFailed);
        IntelBodyTab.Refresh();
    }
}
