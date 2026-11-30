using SCoW.Core.Rules;
using SCoW.Core.State;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 솔로 전투(옛 씬 UI) 메뉴의 신체 손상 제한(LimbLoss.md 2-3). 쓸 수 없는 버튼은 CanvasGroup 으로 회색 + 선택 불가로 만든다.
/// uGUI 의 interactable 이 꺼지므로 마우스 클릭·키보드 이동·패드 이동 세 경로가 모두 막힌다.
/// 모드 끔(구세이브 기본)이면 CanvasGroup 을 만들지 않고 그대로 둔다(출시판과 같은 오브젝트 상태).
/// </summary>
public static class LimbMenuGate
{
    private const float DisabledAlpha = 0.4f;

    /// <summary>행동 메뉴: 공격(손)·재장전(손)·도주(다리).</summary>
    public static void RefreshActions(BattleManager bm)
    {
        if (bm == null || bm.playerActionUi == null || GameRoot.Instance == null)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        if (!LimbRuntime.IsOn(s))
        {
            return;
        }
        foreach (Button b in bm.playerActionUi.GetComponentsInChildren<Button>(true))
        {
            switch (b.name)
            {
                case "Attack":
                    Set(b.gameObject, LimbRuntime.CanUse(s, ActionKind.Melee, 0));
                    break;
                case "Reroad":
                    Set(b.gameObject, LimbRuntime.CanUse(s, ActionKind.Reload, 0));
                    break;
                case "Run":
                    Set(b.gameObject, LimbRuntime.CanUse(s, ActionKind.Run, 0));
                    break;
            }
        }
        if (bm.runAwayButton != null)
        {
            Set(bm.runAwayButton, LimbRuntime.CanUse(s, ActionKind.Run, 0));
        }
    }

    /// <summary>무기 목록(근접·사격·던지기): 무기 이름 버튼마다 손 수 규칙을 적용한다. Back 버튼은 건드리지 않는다.</summary>
    public static void RefreshWeapons(GameObject root, ActionKind kind)
    {
        if (root == null || GameRoot.Instance == null)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        if (!LimbRuntime.IsOn(s))
        {
            return;
        }
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            int hands = LimbDefs.WeaponHands(b.name);
            if (hands > 0)
            {
                Set(b.gameObject, LimbRuntime.CanUse(s, kind, hands));
            }
        }
    }

    private static void Set(GameObject go, bool ok)
    {
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg == null)
        {
            if (ok)
            {
                return;
            }
            cg = go.AddComponent<CanvasGroup>();
        }
        cg.interactable = ok;
        cg.alpha = ok ? 1f : DisabledAlpha;
    }
}
