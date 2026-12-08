using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 머리 위 d100(DX-2). 규칙·난수는 모르고 Rollet 이 넘겨 준 DiceShow 를 그릴 뿐이다. 그래픽은 코드로 그린 임시 사각 + 글자(생성 금지).
/// 320x180 격자 캔버스 위에 십의 자리 d10 1~3개 + 일의 자리 d10, 위 목표 칩, 아래 결과 칩. 대상 머리 위를 매 프레임 따라간다.
/// </summary>
public sealed class DiceOverhead : MonoBehaviour
{
    private const int MaxTens = 3;
    private const float Die = 16f;
    private const float Gap = 2f;
    private const float GroupGap = 4f;
    private const float EdgeMargin = 6f;
    private const float DialogTopRatio = 0.4f;

    private static readonly Color Dark = new Color(0.08f, 0.07f, 0.1f, 0.92f);
    private static readonly Color Neutral = new Color(0.93f, 0.9f, 0.82f, 1f);

    private static DiceOverhead _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static DiceOverhead Get()
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("DiceOverhead");
            Persist.Keep(go);
            _instance = go.AddComponent<DiceOverhead>();
            _instance.Build();
        }
        return _instance;
    }

    /// <summary>선택지 줄(RollChoicePanel)이 놓이는 자리: 결과 칩 바로 아래.</summary>
    public RectTransform ChoiceHost
    {
        get { return _choiceHost; }
    }

    public static bool IsShowing
    {
        get { return _instance != null && _instance._open; }
    }

    /// <summary>플레이 확인용 요약.</summary>
    public static string DebugSummary
    {
        get { return _instance == null || !_instance._open ? "closed" : _instance._targetText.text.Replace("\n", " / ") + " | " + _instance.DiceText() + " | " + _instance._resultText.text; }
    }

    private sealed class DieView
    {
        public RectTransform Rt;
        public Image Border;
        public Image Face;
        public TextMeshProUGUI Num;
        public Image Art; // 승인 아트(Resources/Dice) 면. 슬롯이 비면 null 이고 코드 그리기(Border·Face·Num)를 쓴다
    }

    private Canvas _canvas;
    private RectTransform _canvasRt;
    private RectTransform _root;
    private RectTransform _row;
    private RectTransform _choiceHost;
    private readonly DieView[] _tens = new DieView[MaxTens];
    private DieView _unit;
    private TextMeshProUGUI _targetText;
    private Image _targetBg;
    private TextMeshProUGUI _resultText;
    private Image _resultBg;
    private TextMeshProUGUI _promptText;
    private DiceAnchor _anchor;
    private bool _open;
    private int _tensCount = 1;
    private Tween _luckTween;
    private float _dw = Die;
    private float _dh = Die;
    private Sprite[] _tensArt;
    private Sprite[] _onesArt;
    private Sprite _plateOk;
    private Sprite _plateFail;
    private Image _plate;
    private TextMeshProUGUI _plateValue;

    private void Build()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 6;
        CanvasScaler cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(320f, 180f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        _canvasRt = (RectTransform)transform;
        _root = NewRect("Root", transform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), Vector2.zero);
        _row = NewRect("Row", _root, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero);
        for (int i = 0; i < MaxTens; i++)
        {
            _tens[i] = NewDie("Tens" + i);
        }
        _unit = NewDie("Unit");
        LoadArt();
        float above = _dh + 3f;
        _targetBg = NewChip("TargetChip", out _targetText, 4.4f, new Vector2(0f, above), 0f);
        _resultBg = NewChip("ResultChip", out _resultText, 5.6f, new Vector2(0f, _plate != null ? -14f : -3f), 1f);
        _choiceHost = NewRect("ChoiceHost", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(190f, 8f));
        _choiceHost.anchoredPosition = new Vector2(0f, _plate != null ? -24f : -13f);
        _promptText = NewText("Prompt", _root, 4.4f);
        _promptText.rectTransform.pivot = new Vector2(0.5f, 1f);
        _promptText.rectTransform.anchoredPosition = new Vector2(0f, _plate != null ? -25f : -14f);
        _promptText.rectTransform.sizeDelta = new Vector2(120f, 8f);
        _promptText.color = new Color(0.85f, 0.82f, 0.7f, 1f);
        _canvas.enabled = false;
    }

    /// <summary>
    /// Resources/Dice 슬롯(DiceUX 5절): d10_tens_0~9(00~90)·d10_ones_0~9·d100_plate_ok/fail. 하나라도 비면 전부 코드 그리기로 폴백.
    /// 그림이 있으면 주사위는 18x20. d100 판(48x34)은 위쪽에 예시 주사위 두 개가 그려진 합성이라, 결과 때는 아래 값 칸(36x11)만 잘라
    /// 주사위 줄 아래에 놓고 구워진 예시 숫자("73")를 칸 색으로 덮은 뒤 실제 값을 쓴다(성공 = ok 칸, 실패 = fail 칸).
    /// </summary>
    private void LoadArt()
    {
        Sprite[] tens = new Sprite[10];
        Sprite[] ones = new Sprite[10];
        for (int i = 0; i < 10; i++)
        {
            tens[i] = Resources.Load<Sprite>("Dice/d10_tens_" + i);
            ones[i] = Resources.Load<Sprite>("Dice/d10_ones_" + i);
            if (tens[i] == null || ones[i] == null)
            {
                return;
            }
        }
        _plateOk = Resources.Load<Sprite>("Dice/d100_plate_ok");
        _plateFail = Resources.Load<Sprite>("Dice/d100_plate_fail");
        if (_plateOk == null || _plateFail == null)
        {
            return;
        }
        _tensArt = tens;
        _onesArt = ones;
        _dw = 18f;
        _dh = 20f;
        _plateOk = Sprite.Create(_plateOk.texture, new Rect(6f, 1f, 36f, 11f), new Vector2(0.5f, 0.5f), 16f);
        _plateFail = Sprite.Create(_plateFail.texture, new Rect(6f, 1f, 36f, 11f), new Vector2(0.5f, 0.5f), 16f);
        RectTransform pr = NewRect("Plate", _row, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(36f, 11f));
        pr.anchoredPosition = new Vector2(0f, -1f);
        _plate = pr.gameObject.AddComponent<Image>();
        _plate.raycastTarget = false;
        RectTransform cr = NewRect("Cover", pr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34f, 9f));
        Image cover = cr.gameObject.AddComponent<Image>();
        cover.color = new Color32(18, 13, 17, 255);
        cover.raycastTarget = false;
        _plateValue = NewText("Value", pr, 6f);
        _plateValue.rectTransform.sizeDelta = new Vector2(34f, 9f);
        _plateValue.color = new Color(0.93f, 0.89f, 0.78f, 1f);
        _plate.gameObject.SetActive(false);
        for (int i = 0; i < MaxTens; i++)
        {
            ArtDie(_tens[i]);
        }
        ArtDie(_unit);
    }

    private void ArtDie(DieView d)
    {
        d.Rt.sizeDelta = new Vector2(_dw, _dh);
        d.Border.enabled = false;
        d.Face.enabled = false;
        d.Num.enabled = false;
        RectTransform a = NewRect("Art", d.Rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(_dw, _dh));
        d.Art = a.gameObject.AddComponent<Image>();
        d.Art.raycastTarget = false;
    }

    private static RectTransform NewRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        return rt;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, float size)
    {
        RectTransform rt = NewRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Die, Die));
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        t.lineSpacing = 20f;
        t.color = Color.white;
        return t;
    }

    private DieView NewDie(string name)
    {
        DieView d = new DieView();
        d.Rt = NewRect(name, _row, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(Die, Die));
        d.Border = d.Rt.gameObject.AddComponent<Image>();
        d.Border.color = Dark;
        d.Border.raycastTarget = false;
        RectTransform f = NewRect("Face", d.Rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Die - 2f, Die - 2f));
        d.Face = f.gameObject.AddComponent<Image>();
        d.Face.color = Neutral;
        d.Face.raycastTarget = false;
        d.Num = NewText("Num", d.Rt, 9f);
        d.Num.color = new Color(0.1f, 0.08f, 0.1f, 1f);
        d.Num.rectTransform.sizeDelta = new Vector2(Die + 6f, Die);
        return d;
    }

    private Image NewChip(string name, out TextMeshProUGUI text, float size, Vector2 pos, float pivotY)
    {
        RectTransform rt = NewRect(name, _root, new Vector2(0.5f, 0f), new Vector2(0.5f, pivotY), new Vector2(60f, 9f));
        rt.anchoredPosition = pos;
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.color = Dark;
        bg.raycastTarget = false;
        text = NewText("Text", rt, size);
        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = tr.offsetMax = Vector2.zero;
        return bg;
    }

    private void SetFont(TMP_FontAsset font)
    {
        if (font == null || _targetText.font == font)
        {
            return;
        }
        foreach (TextMeshProUGUI t in GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            t.font = font;
        }
    }

    private static void FitChip(Image bg, TextMeshProUGUI t)
    {
        t.ForceMeshUpdate();
        Vector2 s = t.GetPreferredValues();
        bg.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, s.x + 6f), Mathf.Max(9f, s.y + 2f));
    }

    /// <summary>판정이 시작됐다. 주사위가 머리 위에 뜨고 목표 칩이 보인다. hintLine 이 비면 둘째 줄 없음.</summary>
    public void Open(string label, int target, string hintLine, DiceAnchor anchor, TMP_FontAsset font, string prompt)
    {
        SetFont(font);
        KillTweens();
        _anchor = anchor ?? new DiceAnchor(null);
        _open = true;
        _canvas.enabled = true;
        HidePlate();
        _targetText.text = string.IsNullOrEmpty(hintLine) ? label + " " + target : label + " " + target + "\n" + hintLine;
        FitChip(_targetBg, _targetText);
        _resultBg.gameObject.SetActive(false);
        SetPrompt(prompt);
        LayoutDice(1);
        ShowIdleFaces();
        PlaceRoot();
        _root.localScale = Vector3.one * 0.2f;
        _root.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>도움 선택으로 목표가 바뀌었을 때 목표 칩만 갱신한다.</summary>
    public void SetTarget(string label, int target, string hintLine)
    {
        if (!_open)
        {
            return;
        }
        _targetText.text = string.IsNullOrEmpty(hintLine) ? label + " " + target : label + " " + target + "\n" + hintLine;
        FitChip(_targetBg, _targetText);
    }

    public void SetPrompt(string prompt)
    {
        _promptText.text = prompt ?? string.Empty;
        _promptText.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
    }

    /// <summary>굴림 시작: 칩·프롬프트를 정리하고 주사위를 중립색으로.</summary>
    public void BeginRoll()
    {
        if (!_open)
        {
            return;
        }
        KillTweens();
        _root.localScale = Vector3.one;
        SetPrompt(null);
        _resultBg.gameObject.SetActive(false);
        HidePlate();
        _row.anchoredPosition = Vector2.zero;
        _row.localScale = Vector3.one;
        TintAll(Neutral, 1f);
    }

    /// <summary>굴러가는 중의 눈. Rollet 이 눈을 갱신할 때마다 부른다(표시만).</summary>
    public void ShowRolling(DiceShow s)
    {
        if (!_open)
        {
            return;
        }
        LayoutDice(s.Tens.Length);
        Fill(s);
    }

    /// <summary>정지: 십의 자리가 먼저 서고 0.12초 뒤 일의 자리. 채택되지 않은 십의 자리는 흐려진다.</summary>
    public void Settle(DiceShow s, bool fast)
    {
        if (!_open)
        {
            return;
        }
        KillTweens();
        LayoutDice(s.Tens.Length);
        Fill(s);
        TintAll(Neutral, 1f);
        float delay = fast ? 0f : 0.12f;
        for (int i = 0; i < s.Tens.Length; i++)
        {
            Punch(_tens[i].Rt, 0f);
        }
        Punch(_unit.Rt, delay);
        for (int i = 0; i < s.Tens.Length; i++)
        {
            if (i != s.ChosenTensIndex)
            {
                DieView d = _tens[i];
                float at = delay + 0.1f;
                d.Face.DOFade(0.35f, 0.2f).SetDelay(at).SetUpdate(true).SetLink(gameObject);
                d.Border.DOFade(0.35f, 0.2f).SetDelay(at).SetUpdate(true).SetLink(gameObject);
                d.Num.DOFade(0.35f, 0.2f).SetDelay(at).SetUpdate(true).SetLink(gameObject);
                if (d.Art != null)
                {
                    d.Art.DOFade(0.35f, 0.2f).SetDelay(at).SetUpdate(true).SetLink(gameObject);
                }
                d.Rt.DOAnchorPosY(3f, 0.2f).SetDelay(at).SetUpdate(true).SetLink(gameObject);
            }
        }
    }

    /// <summary>결과 칩과 단계 연출. reduceFlash 면 번쩍임·흔들림 없이 색과 글자만.</summary>
    public void ShowResult(DiceShow s, string prompt, bool reduceFlash)
    {
        if (!_open)
        {
            return;
        }
        Color c = TierColor(s.Tier);
        string dist = s.Distance > 0 ? " (+" + s.Distance + ")" : " (" + s.Distance + ")";
        _resultText.text = TierName(s.Tier) + " " + s.Value + dist;
        _resultText.color = c;
        FitChip(_resultBg, _resultText);
        _resultBg.gameObject.SetActive(true);
        SetPrompt(prompt);
        TintDice(s, c);
        if (_plate != null)
        {
            _plate.sprite = s.IsSuccess ? _plateOk : _plateFail;
            _plateValue.text = s.Value.ToString();
            _plate.gameObject.SetActive(true);
        }
        PlayTier(s.Tier, reduceFlash);
    }

    /// <summary>행운 소모: 값이 새 값으로 0.4초 안에 세어 내려간 뒤 새 결과를 보인다.</summary>
    public void ShowLuck(int from, DiceShow after, string prompt, bool reduceFlash)
    {
        if (!_open)
        {
            return;
        }
        KillTweens();
        LayoutDice(1);
        TintAll(Neutral, 1f);
        _resultBg.gameObject.SetActive(false);
        HidePlate();
        int shown = from;
        _luckTween = DOVirtual.Float(from, after.Value, 0.4f, v =>
        {
            int n = Mathf.RoundToInt(v);
            if (n != shown)
            {
                shown = n;
                Fill(DiceShowBuilder.FromValue(n, after.Target, after.Level));
            }
        }).SetEase(Ease.Linear).SetUpdate(true).SetLink(gameObject).OnComplete(() =>
        {
            Fill(DiceShowBuilder.FromValue(after.Value, after.Target, after.Level));
            ShowResult(after, prompt, reduceFlash);
        });
    }

    public void Close()
    {
        if (!_open)
        {
            return;
        }
        KillTweens();
        _open = false;
        _canvas.enabled = false;
        _anchor = null;
    }

    private void HidePlate()
    {
        if (_plate != null)
        {
            _plate.gameObject.SetActive(false);
        }
    }

    private void KillTweens()
    {
        if (_luckTween != null)
        {
            _luckTween.Kill();
            _luckTween = null;
        }
        _root.DOKill();
        _row.DOKill();
        _resultBg.rectTransform.DOKill();
        for (int i = 0; i < MaxTens; i++)
        {
            KillDie(_tens[i]);
        }
        KillDie(_unit);
    }

    private static void KillDie(DieView d)
    {
        d.Rt.DOKill();
        d.Face.DOKill();
        d.Border.DOKill();
        d.Num.DOKill();
    }

    private void LateUpdate()
    {
        if (_open)
        {
            PlaceRoot();
        }
    }

    private void PlaceRoot()
    {
        float cw = _canvasRt.rect.width;
        float ch = _canvasRt.rect.height;
        float scale = _canvas.scaleFactor;
        Vector2 screen;
        Vector2 pos = new Vector2(cw * 0.5f, ch * 0.72f);
        if (_anchor != null && scale > 0f && _anchor.TryResolve(Camera.main, out screen))
        {
            pos = screen / scale + new Vector2(0f, 3f);
        }
        float half = RowWidth(_tensCount) * 0.5f;
        pos.x = Mathf.Clamp(pos.x, half + EdgeMargin, Mathf.Max(half + EdgeMargin, cw - half - EdgeMargin));
        float minY = ch * DialogTopRatio + 26f;
        float maxY = ch - EdgeMargin - 30f;
        pos.y = Mathf.Clamp(pos.y, minY, Mathf.Max(minY, maxY));
        _root.anchoredPosition = pos;
    }

    private float RowWidth(int tensCount)
    {
        return tensCount * _dw + (tensCount - 1) * Gap + GroupGap + _dw;
    }

    private void LayoutDice(int tensCount)
    {
        _tensCount = Mathf.Clamp(tensCount, 1, MaxTens);
        float x = -RowWidth(_tensCount) * 0.5f + _dw * 0.5f;
        // 추가 십의 자리는 왼쪽(채택 기본 주사위가 일의 자리에 가장 가깝다).
        for (int i = _tensCount - 1; i >= 0; i--)
        {
            _tens[i].Rt.gameObject.SetActive(true);
            _tens[i].Rt.anchoredPosition = new Vector2(x, 0f);
            x += _dw + Gap;
        }
        for (int i = _tensCount; i < MaxTens; i++)
        {
            _tens[i].Rt.gameObject.SetActive(false);
        }
        x += GroupGap - Gap;
        _unit.Rt.anchoredPosition = new Vector2(x, 0f);
    }

    private void ShowIdleFaces()
    {
        _tens[0].Num.text = "--";
        _unit.Num.text = "-";
        if (_tensArt != null)
        {
            _tens[0].Art.sprite = _tensArt[0];
            _unit.Art.sprite = _onesArt[0];
        }
        TintAll(Neutral, 1f);
    }

    private void Fill(DiceShow s)
    {
        for (int i = 0; i < s.Tens.Length && i < MaxTens; i++)
        {
            _tens[i].Num.text = s.Tens[i] == 0 ? "00" : s.Tens[i].ToString();
            if (_tensArt != null)
            {
                _tens[i].Art.sprite = _tensArt[Mathf.Clamp(s.Tens[i] / 10, 0, 9)];
            }
        }
        _unit.Num.text = s.Unit.ToString();
        if (_onesArt != null)
        {
            _unit.Art.sprite = _onesArt[Mathf.Clamp(s.Unit, 0, 9)];
        }
    }

    private string DiceText()
    {
        string t = string.Empty;
        for (int i = _tensCount - 1; i >= 0; i--)
        {
            t += _tens[i].Num.text + " ";
        }
        return t + "| " + _unit.Num.text;
    }

    private void TintAll(Color face, float alpha)
    {
        for (int i = 0; i < MaxTens; i++)
        {
            ApplyTint(_tens[i], face, alpha);
            _tens[i].Rt.anchoredPosition = new Vector2(_tens[i].Rt.anchoredPosition.x, 0f);
            _tens[i].Rt.localScale = Vector3.one;
        }
        ApplyTint(_unit, face, alpha);
        _unit.Rt.localScale = Vector3.one;
    }

    private static void ApplyTint(DieView d, Color face, float alpha)
    {
        d.Face.color = new Color(face.r, face.g, face.b, alpha);
        d.Border.color = new Color(Dark.r, Dark.g, Dark.b, Dark.a * alpha);
        Color n = d.Num.color;
        d.Num.color = new Color(n.r, n.g, n.b, alpha);
        if (d.Art != null)
        {
            // 그림 면은 단계색을 절반만 섞어 도트가 뭉개지지 않게(중립이면 원색)
            d.Art.color = new Color(Mathf.Lerp(1f, face.r, 0.5f), Mathf.Lerp(1f, face.g, 0.5f), Mathf.Lerp(1f, face.b, 0.5f), alpha);
        }
    }

    private void TintDice(DiceShow s, Color tier)
    {
        if (s.ChosenTensIndex < MaxTens)
        {
            ApplyTint(_tens[s.ChosenTensIndex], tier, 1f);
        }
        ApplyTint(_unit, tier, 1f);
    }

    private static void Punch(RectTransform rt, float delay)
    {
        rt.localScale = Vector3.one;
        rt.DOPunchScale(Vector3.one * 0.25f, 0.18f, 6, 0.6f).SetDelay(delay).SetUpdate(true).SetLink(rt.gameObject);
    }

    // 단계별 임시 연출(DiceUX.md 2-5). 번쩍임·흔들림은 reduceFlash 에서 끈다.
    private void PlayTier(RollTier tier, bool reduceFlash)
    {
        switch (tier)
        {
            case RollTier.Fumble:
                if (!reduceFlash)
                {
                    _row.DOShakeAnchorPos(0.25f, new Vector2(4f, 0f), 20, 90f, false, false).SetUpdate(true).SetLink(gameObject);
                }
                break;
            case RollTier.Failure:
                _row.anchoredPosition = new Vector2(0f, -1f);
                break;
            case RollTier.Regular:
                _row.DOPunchScale(Vector3.one * 0.12f, 0.2f, 4, 0.5f).SetUpdate(true).SetLink(gameObject);
                break;
            case RollTier.Hard:
                _row.DOPunchScale(Vector3.one * 0.16f, 0.3f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
                break;
            case RollTier.Extreme:
                _row.DOPunchScale(Vector3.one * 0.2f, 0.3f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
                if (!reduceFlash)
                {
                    _resultBg.rectTransform.localScale = Vector3.one * 1.2f;
                    _resultBg.rectTransform.DOScale(1f, 0.3f).SetUpdate(true).SetLink(gameObject);
                }
                break;
            case RollTier.Critical:
                _row.DOPunchScale(Vector3.one * 0.3f, 0.35f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
                if (!reduceFlash)
                {
                    Flash();
                }
                break;
        }
    }

    private void Flash()
    {
        Color gold = TierColor(RollTier.Critical);
        for (int i = 0; i < MaxTens; i++)
        {
            _tens[i].Face.color = Color.white;
            _tens[i].Face.DOColor(gold, 0.2f).SetDelay(0.08f).SetUpdate(true).SetLink(gameObject);
        }
        _unit.Face.color = Color.white;
        _unit.Face.DOColor(gold, 0.2f).SetDelay(0.08f).SetUpdate(true).SetLink(gameObject);
        if (_unit.Art != null)
        {
            _unit.Art.color = Color.white;
            _unit.Art.DOColor(new Color(1f, 0.93f, 0.6f, 1f), 0.2f).SetDelay(0.08f).SetUpdate(true).SetLink(gameObject);
        }
    }

    public static Color TierColor(RollTier t)
    {
        switch (t)
        {
            case RollTier.Fumble: return new Color(0.6f, 0.12f, 0.14f, 1f);
            case RollTier.Failure: return new Color(0.66f, 0.5f, 0.5f, 1f);
            case RollTier.Regular: return new Color(0.8f, 0.96f, 0.8f, 1f);
            case RollTier.Hard: return new Color(1f, 0.92f, 0.4f, 1f);
            case RollTier.Extreme: return new Color(1f, 0.64f, 0.25f, 1f);
            default: return new Color(1f, 0.82f, 0.2f, 1f);
        }
    }

    public static string TierName(RollTier t)
    {
        switch (t)
        {
            case RollTier.Fumble: return "FUMBLE";
            case RollTier.Failure: return "FAIL";
            case RollTier.Regular: return "SUCCESS";
            case RollTier.Hard: return "HARD";
            case RollTier.Extreme: return "EXTREME";
            default: return "CRITICAL";
        }
    }
}
