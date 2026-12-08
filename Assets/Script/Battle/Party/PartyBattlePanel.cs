using System.Collections.Generic;
using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 초상화 한 칸(PT-5, View). 초상화(기존 스프라이트 재사용, 없으면 색 사각형)·이름·HP/SAN 막대·상태 글자.
/// 코드로 만든다(씬 수정 없음). 글자·색은 임시(그래픽은 사용자 검토 후 교체).
/// </summary>
public sealed class PartyBattlePanel
{
    public const float Width = 220f;
    public const float Height = 290f;
    private const float BarWidth = 200f;

    public readonly string Id;
    public readonly Side Side;
    public readonly RectTransform Rect;
    public int Rank;
    public bool Gone;

    private readonly Image _portrait;
    private readonly Image _outline;
    private readonly Image _hpFill;
    private readonly Image _sanFill;
    private readonly Text _name;
    private readonly Text _status;
    private readonly Text _hpText;
    private readonly Color _baseColor;
    private readonly CanvasGroup _group;
    private readonly Text _intent;
    private readonly Image _tierBox;
    private readonly Text _tier;
    private readonly Image[] _chipBoxes = new Image[StatusRules.MaxEffects];
    private readonly Text[] _chipTexts = new Text[StatusRules.MaxEffects];
    private readonly bool _stage;
    private readonly RectTransform _below;
    private readonly RectTransform _above;
    private readonly Image[] _edges;
    private readonly Image _threatMark;
    private Image _plate;
    private Text _plateNum;
    private Image _plateNumBox;
    private readonly Image[] _fxIcons = new Image[4];
    private readonly Text[] _fxNums = new Text[4];
    private bool _fxArt;
    private bool _focused;
    private bool _threatened;
    private int _maxHp;
    private int _maxSan;

    public PartyBattlePanel(Transform parent, Font font, IBattleUnit unit, Sprite sprite, Color color)
    {
        Id = unit.Id;
        Side = unit.Side;
        Rank = unit.Rank;
        _baseColor = color;
        GameObject go = new GameObject("Panel_" + unit.Id, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        Rect = (RectTransform)go.transform;
        Rect.sizeDelta = new Vector2(Width, Height);
        _group = go.GetComponent<CanvasGroup>();

        _outline = PartyBattleUi.Box(Rect, "Outline", new Vector2(Width + 12f, Height + 12f), new Vector2(0f, 0f), new Color(1f, 0.85f, 0.3f, 0f));
        Image back = PartyBattleUi.Box(Rect, "Back", new Vector2(Width, Height), Vector2.zero, new Color(0.08f, 0.08f, 0.1f, 0.85f));
        _portrait = PartyBattleUi.Box(Rect, "Portrait", new Vector2(Width - 20f, 130f), new Vector2(0f, 38f), sprite == null ? color : Color.white);
        if (sprite != null)
        {
            _portrait.sprite = sprite;
            _portrait.preserveAspect = true;
        }
        _name = PartyBattleUi.Label(Rect, font, "Name", new Vector2(Width, 34f), new Vector2(0f, 122f), 26, TextAnchor.MiddleCenter);
        _status = PartyBattleUi.Label(Rect, font, "Status", new Vector2(Width, 28f), new Vector2(0f, -46f), 20, TextAnchor.MiddleCenter);
        _hpFill = PartyBattleUi.Bar(Rect, "Hp", new Vector2(0f, -72f), BarWidth, new Color(0.75f, 0.15f, 0.15f, 1f));
        _sanFill = PartyBattleUi.Bar(Rect, "San", new Vector2(0f, -92f), BarWidth, new Color(0.25f, 0.45f, 0.85f, 1f));
        _hpText = PartyBattleUi.Label(Rect, font, "Vitals", new Vector2(Width, 44f), new Vector2(0f, -120f), 16, TextAnchor.MiddleCenter);
        _hpText.lineSpacing = 1.35f; // HP·SAN 두 줄이 붙어 겹쳐 보이던 문제
        back.raycastTarget = true;
        if (unit.Side == Side.Enemy)
        {
            Image tag = PartyBattleUi.Box(Rect, "IntentTag", new Vector2(150f, 40f), new Vector2(0f, Height * 0.5f + 28f), new Color(0.45f, 0.08f, 0.08f, 0.92f));
            _intent = PartyBattleUi.Label((RectTransform)tag.transform, font, "IntentText", new Vector2(150f, 40f), Vector2.zero, 26, TextAnchor.MiddleCenter);
            tag.gameObject.SetActive(false);
        }
        if (unit.Side == Side.Ally)
        {
            // GP-6: SAN 구간 꼬리표(왼쪽 위)와 상태이상 칩 3칸(초상화 아래쪽). 임시 글자·단색(그래픽은 GraphicsNeeds 에 기록).
            _tierBox = PartyBattleUi.Box(Rect, "TierTag", new Vector2(96f, 26f), new Vector2(-Width * 0.5f + 62f, 82f), new Color(0.2f, 0.2f, 0.3f, 0.9f));
            _tier = PartyBattleUi.Label((RectTransform)_tierBox.transform, font, "TierText", new Vector2(96f, 26f), Vector2.zero, 18, TextAnchor.MiddleCenter);
            _tierBox.gameObject.SetActive(false);
            for (int i = 0; i < _chipBoxes.Length; i++)
            {
                _chipBoxes[i] = PartyBattleUi.Box(Rect, "Fx" + i, new Vector2(64f, 24f), new Vector2(-70f + i * 70f, -12f), Color.gray);
                _chipTexts[i] = PartyBattleUi.Label((RectTransform)_chipBoxes[i].transform, font, "FxText", new Vector2(64f, 24f), Vector2.zero, 16, TextAnchor.MiddleCenter);
                _chipBoxes[i].gameObject.SetActive(false);
            }
        }
        _name.text = BattleTooltipText.UnitName(unit);
        Refresh(unit);
    }

    /// <summary>
    /// 무대형 오버레이 칸(DX-S2). 초상화·배경 없이 인물 몸 위치에 겹치는 투명 판: Rect = 몸 상자(대상 고르기·툴팁 앵커),
    /// 발 아래에 이름·HP/SAN 막대, 머리 위에 의도·SAN 구간·상태이상 칩, 대상 윤곽은 몸 테두리 4변.
    /// 위치·크기는 View 가 매 프레임 SetBody 로 맞춘다.
    /// </summary>
    public PartyBattlePanel(Transform parent, Font font, IBattleUnit unit)
    {
        Id = unit.Id;
        Side = unit.Side;
        Rank = unit.Rank;
        _stage = true;
        _baseColor = Color.white;
        GameObject go = new GameObject("Panel_" + unit.Id, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        Rect = (RectTransform)go.transform;
        Rect.sizeDelta = new Vector2(Width, Height);
        _group = go.GetComponent<CanvasGroup>();
        _below = PartyBattleUi.Holder(Rect, "Below");
        _above = PartyBattleUi.Holder(Rect, "Above");
        _edges = new Image[8];
        for (int i = 0; i < 8; i++)
        {
            _edges[i] = PartyBattleUi.Corner(Rect, "Corner" + i, i);
        }
        _outline = _edges[0];
        _threatMark = PartyBattleUi.Box(_above, "ThreatMark", new Vector2(72f, 10f), new Vector2(0f, 14f), new Color(0.95f, 0.2f, 0.2f, 0f));
        _portrait = PartyBattleUi.Box(Rect, "Hit", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
        _portrait.gameObject.SetActive(false);
        _name = PartyBattleUi.Label(_below, font, "Name", new Vector2(220f, 30f), new Vector2(0f, -18f), 24, TextAnchor.MiddleCenter);
        _name.gameObject.AddComponent<Outline>().effectColor = Color.black;
        _hpFill = PartyBattleUi.Bar(_below, "Hp", new Vector2(0f, -44f), 150f, new Color(0.75f, 0.15f, 0.15f, 1f));
        _sanFill = PartyBattleUi.Bar(_below, "San", new Vector2(0f, -62f), 150f, new Color(0.25f, 0.45f, 0.85f, 1f));
        _hpText = PartyBattleUi.Label(_below, font, "Vitals", new Vector2(220f, 44f), new Vector2(0f, -96f), 16, TextAnchor.MiddleCenter);
        _hpText.gameObject.SetActive(false); // 수치는 툴팁에(막대만 두어 아래 메뉴·이웃 칸과 겹치지 않게, 목업 기준)
        _status = PartyBattleUi.Label(Rect, font, "Status", new Vector2(Width, 28f), Vector2.zero, 22, TextAnchor.MiddleCenter);
        _status.gameObject.AddComponent<Outline>().effectColor = Color.black;
        if (unit.Side == Side.Enemy)
        {
            Image tag = PartyBattleUi.Box(_above, "IntentTag", new Vector2(150f, 40f), new Vector2(0f, 30f), new Color(0.45f, 0.08f, 0.08f, 0.92f));
            _intent = PartyBattleUi.Label((RectTransform)tag.transform, font, "IntentText", new Vector2(150f, 40f), Vector2.zero, 26, TextAnchor.MiddleCenter);
            tag.gameObject.SetActive(false);
            BuildIntentPlate(font);
        }
        else
        {
            BuildStatusIcons(font);
            _tierBox = PartyBattleUi.Box(_above, "TierTag", new Vector2(96f, 26f), new Vector2(0f, 60f), new Color(0.2f, 0.2f, 0.3f, 0.9f));
            _tier = PartyBattleUi.Label((RectTransform)_tierBox.transform, font, "TierText", new Vector2(96f, 26f), Vector2.zero, 18, TextAnchor.MiddleCenter);
            _tierBox.gameObject.SetActive(false);
            for (int i = 0; i < _chipBoxes.Length; i++)
            {
                _chipBoxes[i] = PartyBattleUi.Box(_above, "Fx" + i, new Vector2(64f, 24f), new Vector2(-70f + i * 70f, 24f), Color.gray);
                _chipTexts[i] = PartyBattleUi.Label((RectTransform)_chipBoxes[i].transform, font, "FxText", new Vector2(64f, 24f), Vector2.zero, 16, TextAnchor.MiddleCenter);
                _chipBoxes[i].gameObject.SetActive(false);
            }
        }
        _name.text = BattleTooltipText.UnitName(unit);
        Refresh(unit);
    }

    /// <summary>승인 아트(12-08) 머리 위 의도 판: intent_plate_* + 아래 대결 목표 숫자. 세트가 없으면 만들지 않는다(글자 칩 폴백).</summary>
    private void BuildIntentPlate(Font font)
    {
        if (BattleUiSpriteSet.Find("intent_plate_claw") == null)
        {
            return;
        }
        _plate = PartyBattleUi.Box(_above, "IntentPlate", new Vector2(80f, 100f), new Vector2(0f, 76f), Color.white);
        // 시안 판(40x50)의 아래 칸(20x11)에는 예시 숫자("62")가 구워져 있다. 같은 자리(2배 = 40x22)를 판 색(테두리·바닥)으로 덮고 실제 숫자를 쓴다.
        Image cover = PartyBattleUi.Box((RectTransform)_plate.transform, "NumCover", new Vector2(40f, 22f), new Vector2(0f, -35f), new Color32(92, 24, 28, 255));
        _plateNumBox = PartyBattleUi.Box((RectTransform)cover.transform, "NumBox", new Vector2(36f, 18f), Vector2.zero, new Color32(18, 13, 17, 255));
        _plateNum = PartyBattleUi.Label((RectTransform)_plateNumBox.transform, font, "Num", new Vector2(36f, 18f), Vector2.zero, 16, TextAnchor.MiddleCenter);
        _plate.gameObject.SetActive(false);
    }

    /// <summary>승인 아트 발밑 상태 아이콘 줄(status_*) + 턴 수. 세트가 없으면 만들지 않는다(글자 칩 폴백).</summary>
    private void BuildStatusIcons(Font font)
    {
        if (BattleUiSpriteSet.Find("status_bleed") == null)
        {
            return;
        }
        _fxArt = true;
        for (int i = 0; i < _fxIcons.Length; i++)
        {
            _fxIcons[i] = PartyBattleUi.Box(_below, "FxIcon" + i, new Vector2(42f, 44f), new Vector2(0f, -100f), Color.white);
            _fxNums[i] = PartyBattleUi.Label((RectTransform)_fxIcons[i].transform, font, "Turns", new Vector2(30f, 22f), new Vector2(14f, -14f), 20, TextAnchor.MiddleRight);
            _fxNums[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
            _fxIcons[i].gameObject.SetActive(false);
        }
    }

    /// <summary>적 의도 판을 그린다(승인 아트). kind 없음 = 숨김, masked = 물음표 판(종류 가림), number 0 이하면 숫자 없음.</summary>
    public bool SetIntentArt(IntentKind? kind, bool masked, int number)
    {
        if (_plate == null)
        {
            return false;
        }
        _plate.gameObject.SetActive(kind.HasValue);
        if (!kind.HasValue)
        {
            return true;
        }
        string key = masked ? "unknown" : (kind.Value == IntentKind.Guard ? "guard"
            : (kind.Value == IntentKind.Attack || kind.Value == IntentKind.Poison ? "claw" : "curse"));
        _plate.sprite = BattleUiSpriteSet.Find("intent_plate_" + key);
        _plateNum.text = !masked && number > 0 ? number.ToString() : string.Empty;
        return true;
    }

    public bool HasIntentArt
    {
        get { return _plate != null; }
    }

    private const float AboveMaxY = 296f; // 판 위끝(+126)이 순서 바 아래(캔버스 위끝 540 기준 약 -110)를 넘지 않게

    public bool IsStage
    {
        get { return _stage; }
    }

    /// <summary>무대형: 몸 상자(캔버스 로컬 좌표)에 맞춘다.</summary>
    public void SetBody(Vector2 center, Vector2 size)
    {
        Rect.anchoredPosition = center;
        Rect.sizeDelta = size;
        _below.anchoredPosition = new Vector2(0f, -size.y * 0.5f);
        // 대결 클로즈업으로 머리가 화면 위로 올라가도 의도 판이 순서 바(캔버스 위끝 540 기준 약 -128 아래)를 가리지 않게 자른다.
        _above.anchoredPosition = new Vector2(0f, Mathf.Min(size.y * 0.5f, AboveMaxY - center.y));
    }

    /// <summary>무대형: 몸 아래 이름·막대 영역(캔버스 로컬)이 메뉴와 겹칠 때 통째로 가린다.</summary>
    public void SetBelowVisible(bool visible)
    {
        if (_stage && _below.gameObject.activeSelf != visible)
        {
            _below.gameObject.SetActive(visible);
        }
    }

    /// <summary>무대형: 몸 아래 이름·막대가 차지하는 캔버스 로컬 사각형.</summary>
    public Rect BelowRect()
    {
        float h = _fxArt ? 128f : 80f; // 상태 아이콘 줄(-100~-122)까지 포함
        Vector2 c = Rect.anchoredPosition;
        float bottom = c.y - Rect.sizeDelta.y * 0.5f;
        return new Rect(c.x - 80f, bottom - h, 160f, h);
    }

    public void Refresh(IBattleUnit unit)
    {
        PartyMember m = unit as PartyMember;
        EnemyUnit e = unit as EnemyUnit;
        _maxHp = m != null ? m.MaxHp : (e != null ? e.State.FullHp : 1);
        _maxSan = m != null ? m.MaxSan : 0;
        SetBars(unit.Hp, unit.San, false);
        _status.text = BattleTooltipText.StatusLabel(unit);
        SetEffects(unit);
    }

    private static readonly Color[] TierColors =
    {
        new Color(0.25f, 0.45f, 0.3f, 0.9f), new Color(0.65f, 0.55f, 0.15f, 0.95f), new Color(0.8f, 0.4f, 0.1f, 0.95f), new Color(0.75f, 0.12f, 0.12f, 0.95f)
    };

    /// <summary>SAN 구간 꼬리표(안정이면 숨김)와 상태이상 칩(중독 초록·공황 보라·약화 주황)을 갱신한다. 적은 해당 없음.</summary>
    public void SetEffects(IBattleUnit unit)
    {
        PartyMember m = unit as PartyMember;
        if (m == null || _tierBox == null)
        {
            return;
        }
        StressTier tier = StressRules.TierOf(m.San, m.MaxSan);
        _tierBox.gameObject.SetActive(tier != StressTier.Stable);
        _tierBox.color = TierColors[(int)tier];
        _tier.text = StressRules.Label(tier).ToUpperInvariant();
        List<StatusEffect> fx = StatusRules.Of(m);
        if (_fxArt)
        {
            SetEffectIcons(fx, tier);
            for (int i = 0; i < _chipBoxes.Length; i++)
            {
                _chipBoxes[i].gameObject.SetActive(false);
            }
            return;
        }
        for (int i = 0; i < _chipBoxes.Length; i++)
        {
            bool on = i < fx.Count;
            _chipBoxes[i].gameObject.SetActive(on);
            if (on)
            {
                _chipTexts[i].text = BattleTooltipText.EffectChip(fx[i]);
                _chipBoxes[i].color = fx[i].Kind == StatusKind.Poison ? new Color(0.2f, 0.55f, 0.25f, 0.95f)
                    : (fx[i].Kind == StatusKind.Panic ? new Color(0.5f, 0.25f, 0.65f, 0.95f) : new Color(0.8f, 0.5f, 0.15f, 0.95f));
            }
        }
    }

    /// <summary>
    /// 상태 종류 -> 아이콘 매핑(DiceUX 3A-9 메모): 중독 Poison = status_bleed, 공황 Panic = status_fear, 약화 Weakened = status_injury,
    /// 스트레스 Crisis = status_madness(턴 수 없음). 이름 있는 아이콘이 없는 종류는 생기면 여기에 추가한다.
    /// </summary>
    private void SetEffectIcons(List<StatusEffect> fx, StressTier tier)
    {
        int n = 0;
        for (int i = 0; i < fx.Count && n < _fxIcons.Length; i++)
        {
            string key = fx[i].Kind == StatusKind.Poison ? "status_bleed" : (fx[i].Kind == StatusKind.Panic ? "status_fear" : "status_injury");
            ShowFxIcon(n++, key, fx[i].Turns.ToString());
        }
        if (tier == StressTier.Crisis && n < _fxIcons.Length)
        {
            ShowFxIcon(n++, "status_madness", string.Empty);
        }
        for (int i = 0; i < _fxIcons.Length; i++)
        {
            bool on = i < n;
            _fxIcons[i].gameObject.SetActive(on);
            if (on)
            {
                _fxIcons[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 50f, -100f);
            }
        }
    }

    private void ShowFxIcon(int slot, string key, string turns)
    {
        _fxIcons[slot].sprite = BattleUiSpriteSet.Find(key);
        _fxNums[slot].text = turns;
    }

    /// <summary>막대 길이를 바꾼다. animate 면 짧게 줄어든다.</summary>
    public void SetBars(int hp, int san, bool animate)
    {
        float h = _maxHp <= 0 ? 0f : Mathf.Clamp01((float)hp / _maxHp);
        float s = _maxSan <= 0 ? 0f : Mathf.Clamp01((float)san / _maxSan);
        _hpFill.rectTransform.DOKill();
        _sanFill.rectTransform.DOKill();
        if (animate)
        {
            _hpFill.rectTransform.DOScaleX(h, 0.2f).SetLink(_hpFill.gameObject);
            _sanFill.rectTransform.DOScaleX(s, 0.2f).SetLink(_sanFill.gameObject);
        }
        else
        {
            _hpFill.rectTransform.localScale = new Vector3(h, 1f, 1f);
            _sanFill.rectTransform.localScale = new Vector3(s, 1f, 1f);
        }
        _hpText.text = _maxSan > 0 ? "HP " + hp + "/" + _maxHp + "\nSAN " + san + "/" + _maxSan : "HP " + hp + "/" + _maxHp;
        _sanFill.transform.parent.gameObject.SetActive(_maxSan > 0);
    }

    public void SetStatusText(string text)
    {
        _status.text = text ?? string.Empty;
    }

    public void SetFocus(bool on)
    {
        _focused = on;
        PaintOutline();
    }

    /// <summary>적 의도가 이 칸을 노린다(GP-5). 포커스 노랑이 우선, 아니면 붉은 윤곽.</summary>
    public void SetThreat(bool on)
    {
        _threatened = on;
        PaintOutline();
    }

    private void PaintOutline()
    {
        if (_stage)
        {
            // 대상(포커스) = 노란 모서리 괄호, 적 의도 노림 = 머리 위 붉은 막대(상자 아님, 동시에 여러 개여도 구분됨)
            Color edge = _focused ? new Color(1f, 0.85f, 0.3f, 0.95f) : new Color(1f, 0.85f, 0.3f, 0f);
            _threatMark.color = new Color(0.95f, 0.2f, 0.2f, _threatened ? 0.9f : 0f);
            for (int i = 0; i < _edges.Length; i++)
            {
                _edges[i].color = edge;
            }
            return;
        }
        _outline.color = _focused ? new Color(1f, 0.85f, 0.3f, 0.95f) : (_threatened ? new Color(0.95f, 0.2f, 0.2f, 0.85f) : new Color(1f, 0.85f, 0.3f, 0f));
    }

    /// <summary>머리 위 의도 글자(GP-5). 빈 문자열이면 숨김. 임시 그래픽(글자)이며 아이콘은 GraphicsNeeds 에 기록.</summary>
    public void SetIntent(string badge)
    {
        if (_intent == null)
        {
            return;
        }
        _intent.text = badge ?? string.Empty;
        _intent.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(badge));
    }

    public void SetActive(bool on)
    {
        _name.color = on ? new Color(1f, 0.9f, 0.4f) : Color.white;
    }

    public void SetDimmed(bool dimmed)
    {
        if (_stage)
        {
            return; // 무대형은 인물 스프라이트(StageActor)가 어두워진다
        }
        Color normal = _portrait.sprite == null ? _baseColor : Color.white;
        _portrait.color = dimmed ? normal * new Color(0.4f, 0.4f, 0.4f, 1f) : normal;
    }

    public void SetAlpha(float a)
    {
        _group.alpha = a;
    }

    public Tween FlashRed(float duration)
    {
        if (_stage)
        {
            return DOTween.Sequence();
        }
        Color keep = _portrait.sprite == null ? _baseColor : Color.white;
        _portrait.DOKill();
        _portrait.color = new Color(1f, 0.25f, 0.25f, 1f);
        return _portrait.DOColor(keep, duration).SetLink(_portrait.gameObject);
    }

    public bool Contains(Vector2 screenPoint)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(Rect, screenPoint, null);
    }
}

/// <summary>PartyBattleView 가 쓰는 uGUI 조립 도우미.</summary>
public static class PartyBattleUi
{
    /// <summary>크기 0 자리 잡이(무대형 칸의 위·아래 묶음).</summary>
    public static RectTransform Holder(RectTransform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.sizeDelta = Vector2.zero;
        r.anchoredPosition = Vector2.zero;
        return r;
    }

    /// <summary>몸 상자 테두리 한 변(0 위 1 아래 2 왼 3 오른), 두께 5.</summary>
    /// <summary>모서리 괄호 조각: corner 0~3 = 가로 팔(좌상·우상·좌하·우하), 4~7 = 세로 팔.</summary>
    public static Image Corner(RectTransform parent, string name, int index)
    {
        Image img = Box(parent, name, Vector2.zero, Vector2.zero, new Color(1f, 0.85f, 0.3f, 0f));
        RectTransform r = img.rectTransform;
        int c = index % 4;
        float x = (c == 1 || c == 3) ? 1f : 0f;
        float y = c < 2 ? 1f : 0f;
        r.anchorMin = new Vector2(x, y);
        r.anchorMax = new Vector2(x, y);
        r.pivot = new Vector2(x, y);
        r.sizeDelta = index < 4 ? new Vector2(40f, 6f) : new Vector2(6f, 40f);
        r.anchoredPosition = Vector2.zero;
        return img;
    }

    public static Image Edge(RectTransform parent, string name, int side)
    {
        Image img = Box(parent, name, Vector2.zero, Vector2.zero, new Color(1f, 0.85f, 0.3f, 0f));
        RectTransform r = img.rectTransform;
        bool horizontal = side < 2;
        float y = side == 0 ? 1f : 0f;
        float x = side == 3 ? 1f : 0f;
        r.anchorMin = horizontal ? new Vector2(0f, y) : new Vector2(x, 0f);
        r.anchorMax = horizontal ? new Vector2(1f, y) : new Vector2(x, 1f);
        r.sizeDelta = horizontal ? new Vector2(0f, 5f) : new Vector2(5f, 0f);
        r.anchoredPosition = Vector2.zero;
        return img;
    }

    public static Image Box(RectTransform parent, string name, Vector2 size, Vector2 pos, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(RectTransform parent, Font font, string name, Vector2 size, Vector2 pos, int fontSize, TextAnchor align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>막대(배경 + 왼쪽 기준으로 줄어드는 채움). 채움 Image 를 돌려준다.</summary>
    public static Image Bar(RectTransform parent, string name, Vector2 pos, float width, Color fill)
    {
        GameObject root = new GameObject(name + "Bar", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        RectTransform rr = (RectTransform)root.transform;
        rr.sizeDelta = new Vector2(width, 16f);
        rr.anchoredPosition = pos;
        UnityEngine.UI.Image bg = root.GetComponent<UnityEngine.UI.Image>();
        bg.color = new Color(0f, 0f, 0f, 0.7f);
        bg.raycastTarget = false;
        GameObject f = new GameObject(name + "Fill", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(root.transform, false);
        RectTransform fr = (RectTransform)f.transform;
        fr.anchorMin = Vector2.zero;
        fr.anchorMax = Vector2.one;
        fr.pivot = new Vector2(0f, 0.5f);
        fr.offsetMin = new Vector2(2f, 2f);
        fr.offsetMax = new Vector2(-2f, -2f);
        fr.anchorMin = new Vector2(0f, 0f);
        fr.anchorMax = new Vector2(1f, 1f);
        UnityEngine.UI.Image img = f.GetComponent<UnityEngine.UI.Image>();
        img.color = fill;
        img.raycastTarget = false;
        return img;
    }
}
