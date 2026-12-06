using SCoW.Core.Rules;
using SCoW.Core.State;
using UnityEngine;
using TMPro;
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

    private const string ReasonName = "LimbReason";

    /// <summary>
    /// 공격 하위 메뉴(LimbLoss.md 2-3a): 양손을 못 쓰면 무기 계열(검·사격·던지기) 잠금 + 사유 한 줄, 무술 버튼은 발차기·물어뜯기·박치기 이름으로.
    /// uGUI interactable 이라 마우스·키보드·패드가 같게 막힌다. 손이 돌아오면(또는 끔) 원래대로 되돌린다.
    /// </summary>
    public static void RefreshAttackMenu(BattleManager bm)
    {
        if (bm == null || bm.playerAttackUi == null || GameRoot.Instance == null)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        bool body = LimbRuntime.NeedsBodyStrike(s);
        foreach (Button b in bm.playerAttackUi.GetComponentsInChildren<Button>(true))
        {
            switch (FirstMethod(b))
            {
                case "PlayerSetSwords":
                case "PlayerSetMarkmenship":
                case "PlayerSetDeftness":
                    if (body || b.GetComponent<CanvasGroup>() != null)
                    {
                        Set(b.gameObject, !body);
                    }
                    break;
                case "SetAciton":
                case "ClickButton": // 무술 버튼(martialarts)은 실제 프리팹에서 ClickButton 을 부른다
                    if (b.name != "martialarts" && FirstMethod(b) == "ClickButton")
                    {
                        break;
                    }
                    RelabelBody(b.gameObject, body ? LimbText.BodyStrikeLabel(LimbRuntime.BodyStrikeOf(s)) : null);
                    break;
            }
        }
        ShowReason(bm.playerAttackUi, body ? LimbText.WeaponLocked : null);
    }

    private static string FirstMethod(Button b)
    {
        return b.onClick.GetPersistentEventCount() > 0 ? b.onClick.GetPersistentMethodName(0) : string.Empty;
    }

    private static void RelabelBody(GameObject go, string text)
    {
        TMP_Text t = go.GetComponentInChildren<TMP_Text>(true);
        if (t == null)
        {
            return;
        }
        LimbLabelMark mark = go.GetComponent<LimbLabelMark>();
        if (text != null)
        {
            if (mark == null)
            {
                mark = go.AddComponent<LimbLabelMark>();
                mark.Original = t.text;
            }
            t.text = text;
        }
        else if (mark != null)
        {
            t.text = mark.Original;
            Object.Destroy(mark);
        }
    }

    private static void ShowReason(GameObject menu, string text)
    {
        Transform existing = menu.transform.Find(ReasonName);
        if (text == null)
        {
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
            }
            return;
        }
        if (existing == null)
        {
            TMP_Text src = menu.GetComponentInChildren<TMP_Text>(true);
            if (src == null)
            {
                return;
            }
            GameObject go = Object.Instantiate(src.gameObject, menu.transform);
            go.name = ReasonName;
            Button stray = go.GetComponent<Button>();
            if (stray != null)
            {
                Object.Destroy(stray);
            }
            existing = go.transform;
            RectTransform rt = (RectTransform)go.transform;
            // 메뉴 중심은 화면 아래 패널 안이라 아래로 내리면 화면 밖이다. 버튼 줄 바로 위 장면 영역에 띄운다(실측: 화면 1캔버스 단위 약 2.6픽셀).
            rt.anchoredPosition = new Vector2(-120f, ((RectTransform)menu.transform).rect.height * 0.5f + 50f);
            rt.sizeDelta = new Vector2(520f, 40f);
            TMP_Text label = go.GetComponent<TMP_Text>();
            label.enableAutoSizing = false;
            label.fontSize = 12f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1f, 0.85f, 0.5f, 1f);
        }
        existing.gameObject.SetActive(true);
        existing.GetComponent<TMP_Text>().text = text;
    }

    /// <summary>무술 버튼의 원래 이름을 기억해 두는 표식(양손이 돌아오면 복구).</summary>
    private sealed class LimbLabelMark : MonoBehaviour
    {
        public string Original;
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
