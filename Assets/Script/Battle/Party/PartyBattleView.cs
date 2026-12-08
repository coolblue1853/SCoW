using System;
using System.Collections.Generic;
using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>행동 메뉴 한 줄(PT-5).</summary>
public struct ActionOption
{
    public string Label;
    public string Tip;
    public bool Enabled;
    public ActionKind Kind;
    /// <summary>true 면 칸을 고르지 않는다(방어·도주).</summary>
    public bool NoTarget;
    /// <summary>true 면 조준(LIMB-1 L8): Kind 는 Melee/Ranged 그대로이고 대상을 고른 뒤 노릴 부위를 한 번 더 고른다.</summary>
    public bool Aim;
    /// <summary>부위 선택 줄이 싣는 EnemyPart 값(-1 = 돌아가기).</summary>
    public int PartValue;
    /// <summary>0 이 아니면 대상을 고르지 않고 (이 값 - 1) 칸으로 정해진다(개인 후퇴 = 바로 뒤 칸과 교환). 기본 0 = 없음.</summary>
    public int FixedRankPlusOne;
    /// <summary>아이템·특수기 줄이 싣는 종류 이름(BattleItemKind / SpecialKind). BattleCommand.Special 로 넘어간다. 그 외 줄은 null.</summary>
    public string Special;
    /// <summary>대열 교체 단축키(Q/R·LB/RB)를 이 줄에서 받을 수 있다(묶음 메뉴의 돕기 줄).</summary>
    public bool QuickSwap;
}

/// <summary>행동·대상 선택 결과를 코루틴에 돌려주는 상자.</summary>
public sealed class ViewPick
{
    public int Index = -1;
    public Side Side;
    public int Rank = -1;
    /// <summary>대열 교체 단축키(Q/R·LB/RB)로 메뉴에서 바로 정한 이웃 칸. 없으면 -1.</summary>
    public int QuickRank = -1;
    public bool Cancelled;
    public bool Done;
}

/// <summary>
/// 다인원 전투 View(PT-5): 3칸 아군 + 3칸 적 초상화·HP·SAN, 순서 바, 행동·대상 선택, 전투 로그.
/// 코드로 만드는 오버레이(씬 수정 없음). 입력은 GameInput(마우스·키보드·패드 같은 경로), 레거시 Input 없음.
/// 칸 교체·대열 드래그는 PT-6 범위라 여기서는 행동 메뉴의 Swap 항목까지만 쓴다. 문구는 임시 영문. TODO(I2).
/// </summary>
public sealed partial class PartyBattleView : MonoBehaviour
{
    private const float AllyX = 150f;
    private const float RankStep = 250f;
    private const float RowY = 105f; // 패널 아래끝이 대사창 이름표·버튼 위(참조 해상도 중앙 기준 -40)에 오도록
    private const int OrderChips = 8;
    private const int LogLines = 4;

    private enum Mode { None, Menu, Target }

    public static PartyBattleView Create()
    {
        GameObject go = new GameObject("PartyBattleView");
        Persist.Keep(go);
        PartyBattleView v = go.AddComponent<PartyBattleView>();
        v.Build();
        return v;
    }

    /// <summary>플레이 확인용 요약(한 줄).</summary>
    public string DebugSummary()
    {
        return "panels=" + Panels.Count + " chips=" + _chips.Count + " mode=" + _mode + " logLines=" + _log.Count;
    }

    public readonly Dictionary<string, PartyBattlePanel> Panels = new Dictionary<string, PartyBattlePanel>();
    private readonly List<GameObject> _chips = new List<GameObject>();
    private readonly List<string> _log = new List<string>();
    private readonly List<RectTransform> _menuRects = new List<RectTransform>();
    private readonly List<Image> _menuBgs = new List<Image>();
    private readonly List<ActionOption> _menu = new List<ActionOption>();
    private readonly List<bool> _menuEnabled = new List<bool>();
    private readonly List<PartyBattlePanel> _targets = new List<PartyBattlePanel>();
    private readonly List<(Side side, int rank)> _targetKeys = new List<(Side, int)>();

    private BattleField _field;
    private BattleStage _stage;
    private Image _dim;
    private RectTransform _root;
    private RectTransform _menuRoot;
    private RectTransform _orderRoot;
    private const float PromptY = -176f; // 순서 바(-70, 칩 글자까지 약 -128)와 의도 배지 아래
    private const float PromptLeftMargin = 24f;
    private const float PromptTopMargin = 24f;
    private const float PromptStageWidth = 470f;   // 4:3(캔버스 폭 약 1663)에서도 순서 바(반폭 304) 왼쪽에 들어간다
    private const float PromptStageHeight = 96f;
    private const float PopupMaxY = 230f; // 확대된 대결 때 팝업이 순서 바·프롬프트 위로 올라가지 않게(캔버스 위끝 540)
    private Text _prompt;
    private Text _logText;
    private Font _font;

    public Font UiFont
    {
        get { return _font; }
    }
    private Mode _mode;
    private int _cursor;
    private ViewPick _pick;
    private float _prevMoveX;
    private int _armedFrame;
    private Vector2 _lastPointer;
    private PartyMember _actor;
    private ActionKind _targetKind;
    private string _activeId;
    private bool _blocked;
    private int _swapMenuIndex = -1;
    private bool _menuGroups;
    private bool _menuHorizontal;
    private CanvasScaler _scaler;
    private bool _menuCancelable;
    private bool _hoverUnitShown;


    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20; // 대사 UI(4)보다 위, 룰렛 중에는 통째로 숨긴다(룰렛 캔버스 5)
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = BattleStageLayout.UiMatch(AspectNow());
        _scaler = scaler;
        _font = TooltipView.SharedFont();

        _root = NewAnchored("Root", transform, Vector2.zero, Vector2.one);
        _root.offsetMin = Vector2.zero;
        _root.offsetMax = Vector2.zero;
        _dim = _root.gameObject.AddComponent<Image>();
        _dim.color = new Color(0f, 0f, 0f, 0.55f);
        _dim.raycastTarget = false;

        _orderRoot = NewAnchored("Order", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        _orderRoot.anchoredPosition = new Vector2(0f, -70f);
        _orderRoot.sizeDelta = new Vector2(OrderChips * 76f, 64f);

        _prompt = PartyBattleUi.Label(NewAnchored("Prompt", _root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f)), _font, "PromptText",
            new Vector2(900f, 40f), Vector2.zero, 30, TextAnchor.MiddleCenter);
        ((RectTransform)_prompt.transform.parent).anchoredPosition = new Vector2(0f, PromptY);

        RectTransform logRoot = NewAnchored("Log", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        // 대사창 안쪽 오른쪽(▼ 표시 왼쪽), 창 폭 안에서 줄바꿈한다
        logRoot.anchoredPosition = new Vector2(400f, 165f); // 아래끝은 HintBar 위
        logRoot.sizeDelta = new Vector2(640f, 180f);
        _logText = PartyBattleUi.Label(logRoot, _font, "LogText", new Vector2(640f, 180f), Vector2.zero, 22, TextAnchor.LowerLeft);
        _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
        _logText.color = new Color(0.9f, 0.9f, 0.85f);

        _menuRoot = NewAnchored("Menu", _root, new Vector2(0f, 0f), new Vector2(0f, 0f));
        _menuRoot.anchoredPosition = new Vector2(40f, 40f);
        _menuRoot.pivot = new Vector2(0f, 0f);
        _root.gameObject.SetActive(false);
    }

    private static RectTransform NewAnchored(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.pivot = new Vector2(0.5f, 0.5f);
        return r;
    }

    // ---------- 판 구성 ----------

    /// <summary>무대형(DX-S1~S2)이면 원래 전투 무대 위에 얹는 오버레이 칸을 쓰고 화면 어둡힘을 끈다. null 이면 옛 패널형.</summary>
    public BattleStage Stage
    {
        get { return _stage; }
    }

    public void Setup(BattleField field, Func<IBattleUnit, Sprite> spriteOf, BattleStage stage = null)
    {
        ClearPanels();
        _field = field;
        _stage = stage;
        _dim.enabled = stage == null;
        PlacePrompt(stage != null);
        _scaler.matchWidthOrHeight = BattleStageLayout.UiMatch(AspectNow());
        _root.gameObject.SetActive(true);
        TimeHudView.Compact = true;
        _log.Clear();
        _logText.text = string.Empty;
        for (int side = 0; side < 2; side++)
        {
            BattleSlot[] slots = side == 0 ? field.Allies : field.Enemies;
            for (int i = 0; i < BattleField.Ranks; i++)
            {
                IBattleUnit u = slots[i].Unit;
                if (u == null)
                {
                    continue;
                }
                Color c = u.Side == Side.Ally ? new Color(0.3f, 0.45f, 0.7f) : new Color(0.65f, 0.3f, 0.3f);
                PartyBattlePanel p = stage != null
                    ? new PartyBattlePanel(_root, _font, u)
                    : new PartyBattlePanel(_root, _font, u, spriteOf == null ? null : spriteOf(u), c);
                if (stage == null)
                {
                    p.Rect.anchoredPosition = SlotPos(u.Side, u.Rank);
                }
                Panels[u.Id] = p;
            }
        }
        RefreshOrder();
        RefreshIntents();
    }

    private void ClearPanels()
    {
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            kv.Value.Rect.DOKill();
            Destroy(kv.Value.Rect.gameObject);
        }
        Panels.Clear();
    }

    /// <summary>무대형: 인물 몸(월드 스프라이트 경계)을 화면으로 옮겨 오버레이 칸에 맞춘다. 무대 카메라가 움직여도 막대·칩이 따라간다.</summary>
    private static float AspectNow()
    {
        return Screen.height > 0 ? (float)Screen.width / Screen.height : BattleStageLayout.AspectRatio;
    }

    private void LateUpdate()
    {
        if (_stage == null || Panels.Count == 0)
        {
            return;
        }
        Camera cam = _stage.Cam;
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            StageActor a = _stage.ActorOf(kv.Key);
            if (a == null || kv.Value.Gone)
            {
                continue;
            }
            Bounds b = a.BodyBounds;
            Vector2 lo;
            Vector2 hi;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, cam.WorldToScreenPoint(b.min), null, out lo)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, cam.WorldToScreenPoint(b.max), null, out hi))
            {
                kv.Value.SetBody((lo + hi) * 0.5f, new Vector2(Mathf.Abs(hi.x - lo.x), Mathf.Abs(hi.y - lo.y)));
            }
        }
        HideBelowUnderMenu();
    }

    private static readonly Vector3[] Corners = new Vector3[4];

    /// <summary>메뉴가 열려 있으면 메뉴와 겹치는 유닛의 이름·막대를 숨긴다(겹침 0). 메뉴가 없으면 모두 보인다.</summary>
    private void HideBelowUnderMenu()
    {
        bool open = _mode == Mode.Menu && _menuRoot.gameObject.activeSelf && _menuRects.Count > 0;
        Rect menu = default(Rect);
        if (open)
        {
            Vector2 lo = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 hi = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < _menuRects.Count; i++)
            {
                _menuRects[i].GetWorldCorners(Corners);
                for (int c = 0; c < 4; c++)
                {
                    Vector3 p = _root.InverseTransformPoint(Corners[c]);
                    lo = Vector2.Min(lo, p);
                    hi = Vector2.Max(hi, p);
                }
            }
            menu = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            bool zoomed = _stage != null && _stage.Zoomed;
            kv.Value.SetBelowVisible(!zoomed && (!open || !menu.Overlaps(kv.Value.BelowRect())));
        }
    }

    public Vector2 SlotPos(Side side, int rank)
    {
        float x = AllyX + rank * RankStep;
        return new Vector2(side == Side.Ally ? -x : x, RowY);
    }

    public PartyBattlePanel PanelOf(string id)
    {
        PartyBattlePanel p;
        return id != null && Panels.TryGetValue(id, out p) ? p : null;
    }

    public void Close()
    {
        _stage = null;
        SetMode(Mode.None);
        TooltipView.HideAll();
        ClearPanels();
        HintBar.Remove(this);
        PartyBattleOldUi.Restore();
        TimeHudView.Compact = false;
        _root.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        HintBar.Remove(this);
        TooltipView.HideAll();
        PartyBattleOldUi.Restore();
    }

    // ---------- 표시 ----------

    public void AppendLog(string line)
    {
        _log.Add(line);
        while (_log.Count > LogLines)
        {
            _log.RemoveAt(0);
        }
        _logText.text = string.Join("\n", _log);
    }

    /// <summary>
    /// 안내 글 자리(DX-9). 무대형은 적 의도 판이 순서 바 아래 줄까지 올라와 가운데 글을 가리므로, 순서 바 왼쪽 위 모서리로 옮겨 두 줄·글자 자동 줄임으로 쓴다.
    /// 패널형(옛)은 기존 가운데 자리.
    /// </summary>
    private void PlacePrompt(bool stageForm)
    {
        RectTransform holder = (RectTransform)_prompt.transform.parent;
        RectTransform tr = _prompt.rectTransform;
        if (stageForm)
        {
            holder.anchorMin = new Vector2(0f, 1f);
            holder.anchorMax = new Vector2(0f, 1f);
            holder.pivot = new Vector2(0f, 1f);
            holder.anchoredPosition = new Vector2(PromptLeftMargin, -PromptTopMargin);
            holder.sizeDelta = new Vector2(PromptStageWidth, PromptStageHeight);
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            _prompt.alignment = TextAnchor.UpperLeft;
            _prompt.horizontalOverflow = HorizontalWrapMode.Wrap;
            _prompt.verticalOverflow = VerticalWrapMode.Truncate;
            _prompt.resizeTextForBestFit = true;
            _prompt.resizeTextMinSize = 16;
            _prompt.resizeTextMaxSize = 30;
        }
        else
        {
            holder.anchorMin = new Vector2(0.5f, 1f);
            holder.anchorMax = new Vector2(0.5f, 1f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.anchoredPosition = new Vector2(0f, PromptY);
            holder.sizeDelta = Vector2.zero;
            tr.anchorMin = new Vector2(0.5f, 0.5f);
            tr.anchorMax = new Vector2(0.5f, 0.5f);
            tr.sizeDelta = new Vector2(900f, 40f);
            tr.anchoredPosition = Vector2.zero;
            _prompt.alignment = TextAnchor.MiddleCenter;
            _prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
            _prompt.verticalOverflow = VerticalWrapMode.Overflow;
            _prompt.resizeTextForBestFit = false;
        }
    }

    public void SetPrompt(string text)
    {
        _prompt.text = text ?? string.Empty;
    }

    public void SetActiveUnit(string id)
    {
        _activeId = id;
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            kv.Value.SetActive(kv.Key == id);
        }
        RefreshOrder();
    }

    public void RefreshAll()
    {
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            IBattleUnit u = FindUnit(kv.Key);
            if (u != null)
            {
                kv.Value.Refresh(u);
                kv.Value.SetDimmed(u.Status == UnitStatus.Downed || u.Status == UnitStatus.Stable);
            }
        }
        RefreshOrder();
        RefreshIntents();
    }

    public IBattleUnit FindUnit(string id)
    {
        if (_field == null || id == null)
        {
            return null;
        }
        for (int i = 0; i < BattleField.Ranks; i++)
        {
            if (_field.Allies[i].Unit != null && _field.Allies[i].Unit.Id == id)
            {
                return _field.Allies[i].Unit;
            }
            if (_field.Enemies[i].Unit != null && _field.Enemies[i].Unit.Id == id)
            {
                return _field.Enemies[i].Unit;
            }
        }
        for (int i = 0; i < _field.Roster.Count; i++)
        {
            if (_field.Roster[i].Id == id)
            {
                return _field.Roster[i];
            }
        }
        return null;
    }

    /// <summary>순서 바: 현재 행위자 + 다음 차례 예측(BattleTimeline.Preview, 게이지를 건드리지 않는다).</summary>
    public void RefreshOrder()
    {
        for (int i = 0; i < _chips.Count; i++)
        {
            Destroy(_chips[i]);
        }
        _chips.Clear();
        if (_field == null)
        {
            return;
        }
        // GP-5: 맨 앞 칸 = 지금 행동자(NOW), 뒤로 다음 차례. 처음 두 칸은 NEXT 번호를 붙이고 적 칸은 의도 글자를 덧붙인다.
        IBattleUnit now = FindUnit(_activeId);
        List<IBattleUnit> next = _field.Preview(now != null ? OrderChips - 1 : OrderChips);
        int offset = 0;
        if (now != null)
        {
            AddChip(now, 0, "NOW", true);
            offset = 1;
        }
        for (int i = 0; i < next.Count; i++)
        {
            AddChip(next[i], i + offset, i < 2 ? "+" + (i + 1) : null, false);
        }
    }

    private void AddChip(IBattleUnit u, int slot, string tag, bool current)
    {
        bool ally = u.Side == Side.Ally;
        Sprite art = TurnChipSprite(u);
        Image chip = PartyBattleUi.Box(_orderRoot, "Chip" + slot, new Vector2(64f, art != null ? 64f : 56f), new Vector2((slot - (OrderChips - 1) * 0.5f) * 76f, current && art != null ? 8f : 0f),
            art != null ? Color.white : (ally ? new Color(0.25f, 0.4f, 0.65f, 0.95f) : new Color(0.6f, 0.25f, 0.25f, 0.95f)));
        chip.raycastTarget = true;
        if (art != null)
        {
            chip.sprite = art;
            if (current)
            {
                // 현재 차례: 금테(초상 뒤 사각)로 강조하고 8px 들어 올린다
                Image gold = PartyBattleUi.Box(_orderRoot, "Gold", new Vector2(72f, 72f), chip.rectTransform.anchoredPosition, new Color(1f, 0.82f, 0.25f, 1f));
                gold.transform.SetSiblingIndex(chip.transform.GetSiblingIndex());
                _chips.Add(gold.gameObject);
            }
        }
        string name = BattleTooltipText.UnitName(u);
        Text t = PartyBattleUi.Label((RectTransform)chip.transform, _font, "L", new Vector2(64f, 56f), Vector2.zero, 18, TextAnchor.MiddleCenter);
        t.text = art != null ? string.Empty : (name.Length > 3 ? name.Substring(0, 3) : name);
        if (current && art == null)
        {
            chip.color = new Color(0.9f, 0.75f, 0.2f, 1f);
            t.color = Color.black;
        }
        if (tag != null)
        {
            Text tg = PartyBattleUi.Label((RectTransform)chip.transform, _font, "Tag", new Vector2(64f, 20f), new Vector2(0f, 38f), 16, TextAnchor.MiddleCenter);
            tg.text = tag;
            tg.color = current ? new Color(1f, 0.9f, 0.4f) : new Color(0.8f, 0.8f, 0.8f);
        }
        EnemyUnit e = u as EnemyUnit;
        string badge = e != null ? IntentBadge(e) : string.Empty;
        if (badge.Length > 0)
        {
            Text bt = PartyBattleUi.Label((RectTransform)chip.transform, _font, "Intent", new Vector2(64f, 20f), new Vector2(0f, -36f), 16, TextAnchor.MiddleCenter);
            bt.text = badge;
            bt.color = new Color(1f, 0.55f, 0.45f);
        }
        TooltipTarget tt = chip.gameObject.AddComponent<TooltipTarget>();
        IBattleUnit captured = u;
        tt.Provider = () => BattleTooltipText.ForUnit(captured, default, IntentTip(captured));
        _chips.Add(chip.gameObject);
    }

    /// <summary>순서 바 초상: 파티는 이름별(fabian 0·albert 2·maeve 3), 적은 실루엣 1·4 를 번갈아. 세트가 없으면 null(색 칩 폴백).</summary>
    private static Sprite TurnChipSprite(IBattleUnit u)
    {
        int idx = u.Id == CompanionDefs.LeaderId ? 0 : (u.Id == CompanionDefs.AlbertId ? 2 : (u.Id == CompanionDefs.MaeveId ? 3 : (u.Side == Side.Enemy ? (u.Rank % 2 == 0 ? 1 : 4) : -1)));
        return idx < 0 ? null : BattleUiSpriteSet.Find("turn_chip_" + idx);
    }

    // ---------- 적 의도(GP-5) ----------

    private static int IntentLevelNow()
    {
        return IntentLevel.Clamp(SettingsService.Current.BattleIntentLevel);
    }

    private string IntentBadge(EnemyUnit e)
    {
        EnemyIntentView? v = _field == null ? null : _field.IntentOf(e);
        // 순서 바 칸은 폭이 좁아 종류 글자만(대상은 머리 위 표시·툴팁)
        return v.HasValue ? EnemyIntentRules.Badge(v.Value, Mathf.Min(IntentLevelNow(), IntentLevel.KindOnly)) : string.Empty;
    }

    /// <summary>적 툴팁에 덧붙일 의도 설명(숨김·계획 없음이면 빈 문자열). 아군은 빈 문자열.</summary>
    public string IntentTip(IBattleUnit u)
    {
        EnemyUnit e = u as EnemyUnit;
        EnemyIntentView? v = e == null || _field == null ? null : _field.IntentOf(e);
        return v.HasValue ? EnemyIntentRules.Describe(v.Value, IntentLevelNow()) : string.Empty;
    }

    /// <summary>의도 판 아래 대결 목표 숫자(적 공격 기능치). 공격·독만 있고 나머지는 0(숫자 없음).</summary>
    private static int IntentTarget(EnemyUnit e, EnemyIntentView v)
    {
        return v.Kind == IntentKind.Attack || v.Kind == IntentKind.Poison ? EnemyPartRules.AttackSkill(e.State, e.State.MartialArts) : 0;
    }

    /// <summary>적 머리 위 의도 글자를 다시 쓰고, 노려지는 아군 칸에 붉은 윤곽을 칠한다(대상 공개 수준 이상일 때).</summary>
    public void RefreshIntents()
    {
        if (_field == null)
        {
            return;
        }
        int level = IntentLevelNow();
        bool[] threatened = new bool[BattleField.Ranks];
        for (int i = 0; i < BattleField.Ranks; i++)
        {
            EnemyUnit e = _field.Enemies[i].Unit as EnemyUnit;
            if (e == null)
            {
                continue;
            }
            PartyBattlePanel p = PanelOf(e.Id);
            EnemyIntentView? v = e.HasTurns ? _field.IntentOf(e) : null;
            if (p != null)
            {
                string badge = v.HasValue ? EnemyIntentRules.Badge(v.Value, level) : string.Empty;
                if (p.HasIntentArt)
                {
                    bool masked = v.HasValue && badge.Length == 0; // 종류 가림(난이도·광기) = 물음표 판
                    p.SetIntentArt(v.HasValue ? v.Value.Kind : (IntentKind?)null, masked, v.HasValue && !masked ? IntentTarget(e, v.Value) : 0);
                }
                else
                {
                    p.SetIntent(badge);
                }
            }
            if (v.HasValue && IntentLevel.ShowsTarget(level) && v.Value.TargetRank < BattleField.Ranks)
            {
                threatened[v.Value.TargetRank] = true;
            }
        }
        for (int i = 0; i < BattleField.Ranks; i++)
        {
            IBattleUnit ally = _field.Allies[i].Unit;
            PartyBattlePanel ap = ally == null ? null : PanelOf(ally.Id);
            if (ap != null)
            {
                ap.SetThreat(threatened[i]);
            }
        }
    }

    public void SpawnPopup(PartyBattlePanel panel, string text, CueTone tone, bool crit = false)
    {
        Color c = tone == CueTone.Damage ? new Color(1f, 0.35f, 0.3f)
            : tone == CueTone.SanLoss ? new Color(0.72f, 0.45f, 0.95f)
            : tone == CueTone.Heal ? new Color(0.4f, 1f, 0.5f)
            : tone == CueTone.Miss ? new Color(0.8f, 0.8f, 0.8f) : Color.white;
        Vector2 at = panel.Rect.anchoredPosition + new Vector2(0f, panel.IsStage ? panel.Rect.sizeDelta.y * 0.5f + 60f : 150f);
        at.y = Mathf.Min(at.y, PopupMaxY);
        Text t = PartyBattleUi.Label(_root, _font, "Popup", new Vector2(320f, 50f), at, crit ? 46 : 40, TextAnchor.MiddleCenter);
        t.text = PopupText(text, tone, crit);
        t.color = c;
        t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        RectTransform r = t.rectTransform;
        Sequence s = DOTween.Sequence().SetLink(t.gameObject);
        s.Join(r.DOAnchorPosY(r.anchoredPosition.y + 70f, 0.8f).SetEase(Ease.OutQuad));
        s.Insert(0.45f, t.DOFade(0f, 0.35f));
        s.OnComplete(() => Destroy(t.gameObject));
    }

    /// <summary>색약 대비: 색 말고 접두 글자로도 구분한다. HP 피해·회복은 'HP', SAN 은 'SAN', 치명은 앞에 '치명', 막힘(피해 0)은 회색 괄호. 문구는 UiTerms.</summary>
    private static string PopupText(string text, CueTone tone, bool crit)
    {
        bool signed = text.Length > 0 && (text[0] == '-' || text[0] == '+');
        if ((tone == CueTone.Damage || tone == CueTone.Heal) && signed)
        {
            text = UiTerms.Get("Battle_Dmg_Hp", true) + " " + text;
        }
        else if ((tone == CueTone.SanLoss || tone == CueTone.Heal) && text.StartsWith("SAN "))
        {
            text = UiTerms.Get("Battle_Dmg_San", true) + text.Substring(3);
        }
        return crit ? UiTerms.Get("Battle_Dmg_Crit", true) + " " + text : text;
    }

    // ---------- 선택 ----------

    /// <summary>행동 메뉴를 연다. 결과는 pick.Index(선택한 줄). 비활성 줄은 고를 수 없다.</summary>
    public void OpenMenu(PartyMember actor, List<ActionOption> options, ViewPick pick, bool groups = false, bool cancelable = false)
    {
        _actor = actor;
        _pick = pick;
        _menuGroups = groups;
        _menuHorizontal = groups && options.Count == 4 && ActionIcon(0) != null && ActionIcon(1) != null && ActionIcon(2) != null && ActionIcon(3) != null;
        _menuCancelable = cancelable;
        _hoverUnitShown = false;
        _menu.Clear();
        _menu.AddRange(options);
        for (int i = 0; i < _menuRects.Count; i++)
        {
            Destroy(_menuRects[i].gameObject);
        }
        _menuRects.Clear();
        _menuBgs.Clear();
        for (int i = 0; i < _menu.Count; i++)
        {
            Sprite icon = groups && _menu.Count == 4 ? ActionIcon(i) : null;
            if (icon != null && _menuHorizontal)
            {
                AddActionCell(i, icon);
                continue;
            }
            float rowH = 46f;
            float step = 52f;
            Image bg = PartyBattleUi.Box(_menuRoot, "Opt" + i, new Vector2(360f, rowH), new Vector2(180f, SubMenuBaseY + (_menu.Count - 1 - i) * step), Color.gray);
            bg.raycastTarget = true;
            Text t = PartyBattleUi.Label((RectTransform)bg.transform, _font, "L", new Vector2(340f, rowH), Vector2.zero, 28, TextAnchor.MiddleLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true; // 긴 항목명(First Aid)이 칸 밖으로 넘치지 않게
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = 28;
            t.text = (i + 1) + ". " + _menu[i].Label;
            t.color = _menu[i].Enabled ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            _menuRects.Add((RectTransform)bg.transform);
            _menuBgs.Add(bg);
        }
        _swapMenuIndex = -1;
        for (int i = 0; i < _menu.Count; i++)
        {
            if (_menu[i].Enabled && _menu[i].FixedRankPlusOne == 0 && (_menu[i].QuickSwap || (!_menuGroups && _menu[i].Kind == ActionKind.Swap && !_menu[i].Aim)))
            {
                _swapMenuIndex = i;
            }
        }
        _cursor = FirstEnabled();
        _menuRoot.gameObject.SetActive(true);
        SetPrompt(UiTerms.Format(groups ? "Battle_Prompt_ChooseAction" : "Battle_Prompt_Choose", true, BattleTooltipText.UnitName(actor)));
        SetMode(Mode.Menu);
        PaintMenu();
    }

    private const float SubMenuBaseY = 150f; // 세부 목록은 하단 가로 4칸(높이 ~120) 위에 열린다
    private const float CellW = 168f;
    private const float CellH = 112f;
    private const float CellGap = 8f;

    /// <summary>묶음 메뉴 한 칸(12-08 확정안 5-A): 하단 가로 4칸, 위 아이콘·아래 글자. 입력은 줄 메뉴와 같은 인덱스를 쓴다.</summary>
    private void AddActionCell(int i, Sprite icon)
    {
        Color tint = _menu[i].Enabled ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        Image bg = PartyBattleUi.Box(_menuRoot, "Opt" + i, new Vector2(CellW, CellH), new Vector2(CellW * 0.5f + i * (CellW + CellGap), 60f), Color.gray);
        bg.raycastTarget = true;
        Image ic = PartyBattleUi.Box((RectTransform)bg.transform, "Icon", icon.rect.size * 2f, new Vector2(0f, 14f), tint);
        ic.sprite = icon;
        Text t = PartyBattleUi.Label((RectTransform)bg.transform, _font, "L", new Vector2(CellW - 8f, 24f), new Vector2(0f, -40f), 18, TextAnchor.MiddleCenter);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.text = (i + 1) + " " + _menu[i].Label;
        float maxTextW = CellW - 14f; // 한 줄 고정: 가장 긴 이름(Withdraw·긴 한글)이 칸 밖으로 나가면 글자 크기를 줄인다
        if (t.preferredWidth > maxTextW)
        {
            t.fontSize = Mathf.Max(10, Mathf.FloorToInt(t.fontSize * maxTextW / t.preferredWidth));
        }
        t.color = tint;
        _menuRects.Add((RectTransform)bg.transform);
        _menuBgs.Add(bg);
    }

    /// <summary>대상 고르기. 대상은 (편, 칸). 결과는 pick.Side/Rank, 취소는 pick.Cancelled.</summary>
    public void OpenTargets(PartyMember actor, ActionKind kind, Side side, List<int> ranks, ViewPick pick)
    {
        _actor = actor;
        _targetKind = kind;
        _pick = pick;
        _targets.Clear();
        _targetKeys.Clear();
        for (int i = 0; i < ranks.Count; i++)
        {
            PartyBattlePanel p = PanelOf(_field.At(side, ranks[i]) == null ? null : _field.At(side, ranks[i]).Id);
            if (p != null)
            {
                _targets.Add(p);
                _targetKeys.Add((side, ranks[i]));
            }
        }
        _cursor = 0;
        SetPrompt(UiTerms.Get("Battle_Prompt_Target", true));
        SetMode(Mode.Target);
        PaintTarget();
    }

    private void SetMode(Mode mode)
    {
        _mode = mode;
        _armedFrame = Time.frameCount + 1;
        _prevMoveX = GameInput.MoveX;
        _menuRoot.gameObject.SetActive(mode == Mode.Menu);
        if (mode == Mode.None)
        {
            ClearFocus();
            HintBar.Remove(this);
            SetPrompt(string.Empty);
            return;
        }
        HintBar.Push(this, BuildHints(mode));
    }

    private Hint[] BuildHints(Mode mode)
    {
        if (mode == Mode.Target)
        {
            return new[] { new Hint(HintAction.Adjust, "Target"), new Hint(HintAction.Confirm, "Select"), new Hint(HintAction.Cancel, "Back") };
        }
        if (_menuHorizontal)
        {
            return _swapMenuIndex >= 0
                ? new[] { new Hint(HintAction.Adjust, "Choose"), new Hint(HintAction.Confirm, "Select"), new Hint(HintAction.Swap, "Swap") }
                : new[] { new Hint(HintAction.Adjust, "Choose"), new Hint(HintAction.Confirm, "Select") };
        }
        if (_swapMenuIndex >= 0)
        {
            return _menuCancelable
                ? new[] { new Hint(HintAction.Navigate, "Choose"), new Hint(HintAction.Confirm, "Select"), new Hint(HintAction.Cancel, "Back"), new Hint(HintAction.Swap, "Swap") }
                : new[] { new Hint(HintAction.Navigate, "Choose"), new Hint(HintAction.Confirm, "Select"), new Hint(HintAction.Swap, "Swap") };
        }
        return _menuCancelable
            ? new[] { new Hint(HintAction.Navigate, "Choose"), new Hint(HintAction.Confirm, "Select"), new Hint(HintAction.Cancel, "Back") }
            : new[] { new Hint(HintAction.Navigate, "Choose"), new Hint(HintAction.Confirm, "Select") };
    }

    /// <summary>묶음 메뉴 4줄(공격·돕기·버티기·물러서기 = ActionGroups.MenuOrder) -> action_attack/aid/defend/special. 세트가 없으면 null(글자 줄).</summary>
    private static Sprite ActionIcon(int row)
    {
        string[] names = { "action_attack", "action_aid", "action_defend", "action_special" };
        return row >= 0 && row < names.Length ? BattleUiSpriteSet.Find(names[row]) : null;
    }

    private int FirstEnabled()
    {
        for (int i = 0; i < _menu.Count; i++)
        {
            if (_menu[i].Enabled)
            {
                return i;
            }
        }
        return 0;
    }

    private void ClearFocus()
    {
        foreach (KeyValuePair<string, PartyBattlePanel> kv in Panels)
        {
            kv.Value.SetFocus(false);
        }
        TooltipView.Hide(this);
    }

    private void PaintMenu()
    {
        for (int i = 0; i < _menuBgs.Count; i++)
        {
            _menuBgs[i].color = i == _cursor ? new Color(0.75f, 0.6f, 0.2f, 0.95f) : new Color(0.15f, 0.15f, 0.2f, 0.9f);
        }
        if (_cursor >= 0 && _cursor < _menu.Count)
        {
            TooltipView.Show(this, _menu[_cursor].Label + "\n" + _menu[_cursor].Tip, _menuRects[_cursor], !_menuHorizontal, _menuHorizontal);
        }
    }

    private void PaintTarget()
    {
        ClearFocus();
        if (_targets.Count == 0)
        {
            return;
        }
        PartyBattlePanel p = _targets[_cursor];
        p.SetFocus(true);
        IBattleUnit u = FindUnit(p.Id);
        AttackPreview preview = default;
        if (_actor != null && (_targetKind == ActionKind.Melee || _targetKind == ActionKind.Ranged))
        {
            preview = _field.PreviewAttack(_actor, _targetKind, _targetKeys[_cursor].rank);
        }
        TooltipView.Show(this, BattleTooltipText.ForUnit(u, preview, IntentTip(u)), p.Rect);
    }

}
