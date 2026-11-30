using System.Collections.Generic;
using SCoW.Core.Rules;
using SCoW.Core.State;

/// <summary>
/// 병원 진료(LIMB-1 L5, View). 케이트(Kate Lizzie)와 대화 선택 행의 "판정" 칸에서 연다(문 경찰 선택지와 같은 방식).
/// 선택지: 부위 치료(불구 -> 부상, 한 부위, 진료비) / 목발·휠체어 수령(무료) / 붕대 구입 / 그만둔다. 부위 치료·수령은 진료 1회 = 시간 1.
/// 규칙은 전부 Core(LimbCare·LimbRuntime). 낮에만 열리고 신체 손상이 꺼져 있으면 칸 자체가 생기지 않는다(출시판과 같음).
/// 문구는 임시(LimbText, I2 Limb_Clinic_*).
/// </summary>
public static class HospitalClinic
{
    /// <summary>케이트 대화 선택 행에 진료 칸을 보일 때인가.</summary>
    public static bool Available
    {
        get
        {
            if (GameRoot.Instance == null || DataBaseManager.kateDisapear || DataBaseManager.nowPlace != "Hospital")
            {
                return false;
            }
            return LimbRuntime.ClinicOpen(GameRoot.Instance.State);
        }
    }

    private enum Kind { Treat, Crutch, Wheelchair, Bandage, Leave }

    /// <summary>진료 선택지를 연다. 어떤 길로 닫혀도 onClosed 가 불린다(판정 칸 되돌리기).</summary>
    public static bool Open(System.Action onClosed)
    {
        if (GameRoot.Instance == null || !Available)
        {
            return false;
        }
        GameState s = GameRoot.Instance.State;
        LimbSet set = LimbStore.Load(s);
        List<Kind> kinds = new List<Kind>();
        List<LimbPart> parts = new List<LimbPart>();
        List<string> labels = new List<string>();
        foreach (LimbPart p in LimbCare.Treatable(set))
        {
            kinds.Add(Kind.Treat);
            parts.Add(p);
            labels.Add(LimbText.ClinicTreat(p, LimbCare.ClinicFee));
        }
        if (LimbCare.OffersWheelchair(set))
        {
            kinds.Add(Kind.Wheelchair);
            parts.Add(LimbPart.HandR);
            labels.Add(LimbText.ClinicWheelchair);
        }
        else if (LimbCare.OffersCrutch(set))
        {
            kinds.Add(Kind.Crutch);
            parts.Add(LimbPart.HandR);
            labels.Add(LimbText.ClinicCrutch);
        }
        kinds.Add(Kind.Bandage);
        parts.Add(LimbPart.HandR);
        labels.Add(LimbText.ClinicBandage(LimbRuntime.BandagePrice(s)));
        kinds.Add(Kind.Leave);
        parts.Add(LimbPart.HandR);
        labels.Add(LimbText.ClinicLeave);
        return NpcChoiceView.Show(LimbText.ClinicTitle, labels.ToArray(),
            i =>
            {
                Pick(kinds[i], parts[i]);
                Close(onClosed);
            },
            () => Close(onClosed));
    }

    private static void Close(System.Action onClosed)
    {
        if (onClosed != null)
        {
            onClosed();
        }
    }

    /// <summary>선택 한 건 처리(검증에서도 직접 부른다).</summary>
    private static void Pick(Kind kind, LimbPart part)
    {
        GameState s = GameRoot.Instance.State;
        switch (kind)
        {
            case Kind.Treat:
            case Kind.Crutch:
            case Kind.Wheelchair:
                Visit(s, kind == Kind.Treat ? (LimbPart?)part : null);
                break;
            case Kind.Bandage:
                LimbToast.Post(LimbRuntime.BuyBandage(s) ? LimbText.ClinicBandageBought : LimbText.ClinicNoWealth);
                break;
        }
    }

    private static void Visit(GameState s, LimbPart? treat)
    {
        ClinicVisit v;
        LimbRuntime.ClinicStatus status = LimbRuntime.TryClinicVisit(s, treat, out v);
        if (status == LimbRuntime.ClinicStatus.NoWealth)
        {
            LimbToast.Post(LimbText.ClinicNoWealth);
            return;
        }
        if (status != LimbRuntime.ClinicStatus.Done)
        {
            return;
        }
        if (v.Treated)
        {
            LimbToast.Post(LimbText.ClinicTreated(v.TreatedPart));
        }
        if (v.GotWheelchair)
        {
            LimbToast.Post(LimbText.ClinicGotWheelchair);
        }
        if (v.GotCrutch)
        {
            LimbToast.Post(LimbText.ClinicGotCrutch);
        }
    }

    /// <summary>플레이 확인용: 선택지 한 건을 코드로 실행한다(치료 부위 또는 목발·휠체어).</summary>
    public static void DebugVisit(LimbPart? treat)
    {
        if (GameRoot.Instance != null)
        {
            Visit(GameRoot.Instance.State, treat);
        }
    }
}
