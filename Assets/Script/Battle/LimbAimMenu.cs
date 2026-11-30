using SCoW.Core.Rules;
using SCoW.Core.State;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 솔로 전투(옛 씬 UI) 조준 메뉴(LIMB-1 L8, LimbLoss.md 3절). 씬은 건드리지 않고 "Attack" 버튼을 복제해 런타임에 만든다.
/// - Aimed 버튼: 행동 메뉴(Attack·Run·Reroad 그룹)에 하나 더. 모드 끔이거나 부위를 가진 적이 없으면 아예 숨긴다(출시판 메뉴와 같다).
/// - 부위 고르기 패널(머리·팔·다리·뒤로): 같은 자리에 2x2 버튼. 전부 uGUI Button 이라 마우스·키보드·패드가 기존 메뉴와 같은 경로(EventSystem 이동·제출)다.
/// 조준을 고르면 평소 공격 메뉴(무기·적 선택)로 이어지고, 판정 목표치 1/2·부위 효과는 BattleManager 가 처리한다. 그래픽은 임시(ART-2).
/// </summary>
public static class LimbAimMenu
{
    private const string AimedName = "Aimed";
    private const string PartsName = "AimParts";

    /// <summary>Aimed 버튼에 붙여 Reroad 원래 자리를 기억한다(조준 버튼이 숨으면 되돌린다).</summary>
    private sealed class AimedMark : MonoBehaviour
    {
        public Vector2 ReroadHome;
        public bool Captured;
    }

    /// <summary>행동 메뉴를 열 때 부른다. Aimed 버튼을 보이거나(켠 모드·부위 있는 적) 숨긴다.</summary>
    public static void Refresh(BattleManager bm)
    {
        if (bm == null || bm.playerActionUi == null || GameRoot.Instance == null)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        Transform existing = bm.playerActionUi.transform.Find(AimedName);
        Button reroad = FindButton(bm.playerActionUi, "Reroad");
        bool show = LimbRuntime.IsOn(s) && bm.CanAimAny();
        if (!show)
        {
            if (existing != null)
            {
                RestoreReroad(existing.gameObject, reroad);
                existing.gameObject.SetActive(false);
            }
            return;
        }
        Button attack = FindButton(bm.playerActionUi, "Attack");
        Button run = FindButton(bm.playerActionUi, "Run");
        if (attack == null || run == null || reroad == null)
        {
            return;
        }
        GameObject go = existing != null ? existing.gameObject : CreateAimed(bm, attack);
        AimedMark mark = go.GetComponent<AimedMark>();
        if (!mark.Captured)
        {
            mark.ReroadHome = ((RectTransform)reroad.transform).anchoredPosition;
            mark.Captured = true;
        }
        // 아래 줄 왼쪽에 조준, 도주 칸 아래로 재장전을 밀어 2x2 로 맞춘다.
        RectTransform ar = (RectTransform)attack.transform;
        RectTransform rr = (RectTransform)run.transform;
        ((RectTransform)go.transform).anchoredPosition = new Vector2(ar.anchoredPosition.x, mark.ReroadHome.y);
        ((RectTransform)reroad.transform).anchoredPosition = new Vector2(rr.anchoredPosition.x, mark.ReroadHome.y);
        go.SetActive(true);
        SetUsable(go, LimbRuntime.CanUse(s, ActionKind.Melee, 0)); // 공격과 같은 손 규칙(양손이 모두 막히면 회색)
    }

    private static void RestoreReroad(GameObject aimed, Button reroad)
    {
        AimedMark mark = aimed.GetComponent<AimedMark>();
        if (mark != null && mark.Captured && reroad != null)
        {
            ((RectTransform)reroad.transform).anchoredPosition = mark.ReroadHome;
        }
    }

    private static GameObject CreateAimed(BattleManager bm, Button attack)
    {
        GameObject go = Object.Instantiate(attack.gameObject, attack.transform.parent);
        go.name = AimedName;
        go.AddComponent<AimedMark>();
        Strip(go);
        Button b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent(); // 복제된 영속 리스너(PlayerSetAttack)를 버리고 새로 건다
        b.onClick.AddListener(bm.PlayerSetAimed);
        SetLabel(go, LimbText.AimedButton);
        return go;
    }

    /// <summary>부위 고르기를 연다. 첫 항목(머리)을 선택해 패드·키보드가 바로 움직인다.</summary>
    public static void OpenParts(BattleManager bm)
    {
        if (bm == null || bm.playerActionUi == null)
        {
            return;
        }
        Transform parent = bm.playerActionUi.transform.parent;
        Transform t = parent.Find(PartsName);
        GameObject panel = t != null ? t.gameObject : CreateParts(bm);
        if (panel == null)
        {
            bm.PlayerBackAction();
            return;
        }
        panel.SetActive(true);
        Button first = panel.GetComponentInChildren<Button>(true);
        if (first != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    public static void CloseParts(BattleManager bm)
    {
        if (bm == null || bm.playerActionUi == null)
        {
            return;
        }
        Transform t = bm.playerActionUi.transform.parent.Find(PartsName);
        if (t != null && t.gameObject.activeSelf)
        {
            t.gameObject.SetActive(false);
        }
    }

    private static GameObject CreateParts(BattleManager bm)
    {
        Button attack = FindButton(bm.playerActionUi, "Attack");
        Button run = FindButton(bm.playerActionUi, "Run");
        Button reroad = FindButton(bm.playerActionUi, "Reroad");
        if (attack == null || run == null || reroad == null)
        {
            return null;
        }
        RectTransform group = (RectTransform)bm.playerActionUi.transform;
        GameObject panel = new GameObject(PartsName, typeof(RectTransform));
        RectTransform pr = (RectTransform)panel.transform;
        pr.SetParent(group.parent, false);
        pr.anchorMin = group.anchorMin;
        pr.anchorMax = group.anchorMax;
        pr.pivot = group.pivot;
        pr.anchoredPosition = group.anchoredPosition;
        pr.sizeDelta = group.sizeDelta;
        pr.localScale = group.localScale;
        float left = ((RectTransform)attack.transform).anchoredPosition.x;
        float right = ((RectTransform)run.transform).anchoredPosition.x;
        float top = ((RectTransform)attack.transform).anchoredPosition.y;
        float bottom = ((RectTransform)reroad.transform).anchoredPosition.y; // x 만 옮기므로 y 는 원래 자리 그대로
        AddButton(attack, pr, LimbText.EnemyPartButton(EnemyPart.Head), new Vector2(left, top), () => bm.PlayerPickAim(EnemyPart.Head));
        AddButton(attack, pr, LimbText.EnemyPartButton(EnemyPart.Arm), new Vector2(right, top), () => bm.PlayerPickAim(EnemyPart.Arm));
        AddButton(attack, pr, LimbText.EnemyPartButton(EnemyPart.Leg), new Vector2(left, bottom), () => bm.PlayerPickAim(EnemyPart.Leg));
        AddButton(attack, pr, LimbText.AimBack, new Vector2(right, bottom), bm.PlayerBackAction);
        panel.SetActive(false);
        return panel;
    }

    private static void AddButton(Button template, RectTransform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = Object.Instantiate(template.gameObject, parent);
        go.name = label;
        Strip(go);
        ((RectTransform)go.transform).anchoredPosition = pos;
        Button b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(onClick);
        SetLabel(go, label);
        go.SetActive(true);
    }

    /// <summary>복제본에 딸려 온 신체 손상 회색(CanvasGroup)을 푼다(Destroy 는 프레임 끝이라 값만 되돌린다).</summary>
    private static void Strip(GameObject go)
    {
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.interactable = true;
            cg.alpha = 1f;
        }
    }

    private static void SetLabel(GameObject go, string text)
    {
        TMP_Text t = go.GetComponentInChildren<TMP_Text>(true);
        if (t != null)
        {
            t.text = text;
        }
    }

    private static void SetUsable(GameObject go, bool ok)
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
        cg.alpha = ok ? 1f : 0.4f;
    }

    private static Button FindButton(GameObject root, string name)
    {
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            if (b.name == name)
            {
                return b;
            }
        }
        return null;
    }
}
