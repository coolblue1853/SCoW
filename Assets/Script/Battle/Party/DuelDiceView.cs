using DG.Tweening;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 파티 전투 d100 대결 표시(DX-6, 12-08 확정안 3A-9): 공격·방어 두 액터 머리 위에 d10 십·일 면과 d100 값 판이 동시에 놓인다.
/// 값은 Core 가 BattleEvent 에 실어 준 굴림(표시 전용). 승자 판 = ok(강조), 패자 판 = fail. 아트는 Resources/Dice, 하나라도 없으면 아무것도 안 그린다.
/// 캔버스는 DiceOverhead 와 같은 320x180 기준이라 도트 6배 격자에 맞는다.
/// </summary>
public sealed class DuelDiceView : MonoBehaviour
{
    private const float DieW = 18f;
    private const float DieH = 20f;
    private const float TickSeconds = 0.05f;
    private const float StackHeight = 36f;
    private const int ShardCount = 6;
    private static readonly Vector2[] ShardDir = { new Vector2(-14f, 9f), new Vector2(-6f, 14f), new Vector2(3f, 12f), new Vector2(12f, 10f), new Vector2(-10f, 3f), new Vector2(9f, 4f) };

    private sealed class Stack
    {
        public RectTransform Root;
        public Image Tens;
        public Image Ones;
        public Image Plate;
        public Text Value;
        public Text Label;
        public DiceAnchor Anchor;
        public Image Crack;
        public Image[] Shards;
    }

    private static DuelDiceView _instance;

    private readonly Stack[] _stacks = new Stack[2];
    private Canvas _canvas;
    private RectTransform _canvasRt;
    private Sprite[] _tensArt;
    private Sprite[] _onesArt;
    private Sprite _plateOk;
    private Sprite _plateFail;
    private bool _ready;
    private CanvasScaler _scaler;
    private Font _font;
    private Sequence _seq;
    private Tween _punch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    /// <summary>아트가 있으면 인스턴스, 없으면 null(호출 측은 연출을 건너뛴다).</summary>
    public static DuelDiceView Get(Font font)
    {
        if (_instance == null)
        {
            GameObject go = new GameObject("DuelDice");
            DuelDiceView v = go.AddComponent<DuelDiceView>();
            v._font = font;
            v.Build();
            if (v._ready)
            {
                _instance = v;
            }
            else
            {
                Destroy(go);
            }
        }
        return _instance;
    }

    private void Build()
    {
        if (!LoadArt())
        {
            return;
        }
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 6;
        CanvasScaler cs = gameObject.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(320f, 180f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = BattleStageLayout.UiMatch(AspectNow());
        _scaler = cs;
        _canvasRt = (RectTransform)transform;
        for (int i = 0; i < 2; i++)
        {
            _stacks[i] = NewStack("Stack" + i);
        }
        _canvas.enabled = false;
        _ready = true;
    }

    private bool LoadArt()
    {
        _tensArt = new Sprite[10];
        _onesArt = new Sprite[10];
        for (int i = 0; i < 10; i++)
        {
            _tensArt[i] = Resources.Load<Sprite>("Dice/d10_tens_" + i);
            _onesArt[i] = Resources.Load<Sprite>("Dice/d10_ones_" + i);
            if (_tensArt[i] == null || _onesArt[i] == null)
            {
                return false;
            }
        }
        Sprite ok = Resources.Load<Sprite>("Dice/d100_plate_ok");
        Sprite fail = Resources.Load<Sprite>("Dice/d100_plate_fail");
        if (ok == null || fail == null)
        {
            return false;
        }
        // DiceOverhead 와 같은 자름: 판의 아래 값 칸(36x11)만 쓴다.
        _plateOk = Sprite.Create(ok.texture, new Rect(6f, 1f, 36f, 11f), new Vector2(0.5f, 0.5f), 16f);
        _plateFail = Sprite.Create(fail.texture, new Rect(6f, 1f, 36f, 11f), new Vector2(0.5f, 0.5f), 16f);
        return true;
    }

    private Stack NewStack(string name)
    {
        Stack s = new Stack();
        GameObject rg = new GameObject(name, typeof(RectTransform));
        rg.transform.SetParent(transform, false);
        s.Root = (RectTransform)rg.transform;
        s.Root.anchorMin = new Vector2(0.5f, 0.5f);
        s.Root.anchorMax = new Vector2(0.5f, 0.5f);
        s.Root.pivot = new Vector2(0.5f, 0f);
        s.Root.sizeDelta = Vector2.zero;
        s.Plate = NewImage("Plate", s.Root, new Vector2(0f, 6f), new Vector2(36f, 11f));
        Image cv = NewImage("Cover", s.Plate.rectTransform, Vector2.zero, new Vector2(34f, 9f));
        cv.color = new Color32(18, 13, 17, 255);
        GameObject t = new GameObject("Value", typeof(RectTransform));
        t.transform.SetParent(s.Plate.rectTransform, false);
        s.Value = t.AddComponent<Text>();
        s.Value.font = _font;
        s.Value.fontSize = 9;
        s.Value.alignment = TextAnchor.MiddleCenter;
        s.Value.color = new Color(0.93f, 0.89f, 0.78f, 1f);
        s.Value.raycastTarget = false;
        s.Value.horizontalOverflow = HorizontalWrapMode.Overflow;
        s.Value.verticalOverflow = VerticalWrapMode.Overflow;
        ((RectTransform)t.transform).sizeDelta = new Vector2(34f, 9f);
        GameObject lb = new GameObject("TierLabel", typeof(RectTransform));
        lb.transform.SetParent(s.Root, false);
        s.Label = lb.AddComponent<Text>();
        s.Label.font = _font;
        s.Label.fontSize = 6;
        s.Label.alignment = TextAnchor.UpperCenter;
        s.Label.raycastTarget = false;
        s.Label.horizontalOverflow = HorizontalWrapMode.Overflow;
        s.Label.verticalOverflow = VerticalWrapMode.Overflow;
        Outline lo = lb.AddComponent<Outline>();
        lo.effectColor = new Color(0.04f, 0.03f, 0.05f, 1f);
        lo.effectDistance = new Vector2(0.6f, -0.6f);
        RectTransform lrt = (RectTransform)lb.transform;
        lrt.anchorMin = new Vector2(0.5f, 0.5f);
        lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 1f);
        lrt.anchoredPosition = new Vector2(0f, 0f);
        lrt.sizeDelta = new Vector2(44f, 8f);
        s.Label.gameObject.SetActive(false);
        s.Crack = NewImage("Crack", s.Plate.rectTransform, Vector2.zero, new Vector2(40f, 1f));
        s.Crack.color = new Color(0.06f, 0.04f, 0.05f, 1f);
        s.Crack.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 24f);
        s.Crack.gameObject.SetActive(false);
        s.Shards = new Image[ShardCount];
        for (int i = 0; i < ShardCount; i++)
        {
            s.Shards[i] = NewImage("Shard" + i, s.Root, new Vector2(0f, 6f), new Vector2(3f, 2f));
            s.Shards[i].color = i % 2 == 0 ? new Color(0.93f, 0.89f, 0.78f, 1f) : new Color(0.55f, 0.2f, 0.18f, 1f);
            s.Shards[i].gameObject.SetActive(false);
        }
        s.Tens = NewImage("Tens", s.Root, new Vector2(-10f, 24f), new Vector2(DieW, DieH));
        s.Ones = NewImage("Ones", s.Root, new Vector2(10f, 24f), new Vector2(DieW, DieH));
        return s;
    }

    private static Image NewImage(string name, RectTransform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = new Vector2(0.5f, 0.5f);
        r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        Image img = go.AddComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    /// <summary>두 액터 머리 위 d100 대결. 반환한 시퀀스는 호출 측이 박자에 넣는다(끝에 스스로 숨는다).</summary>
    public Sequence Play(Transform attacker, Transform defender, int rollA, int rollB, bool attackerWins, bool reduceFlash, float seconds, bool breakLoser = false, int tierA = -1, int tierB = -1)
    {
        if (_seq != null)
        {
            _seq.Kill();
        }
        if (_punch != null)
        {
            _punch.Kill(true);
        }
        _scaler.matchWidthOrHeight = BattleStageLayout.UiMatch(AspectNow());
        Camera cam = Camera.main;
        _stacks[0].Anchor = new DiceAnchor(attacker);
        _stacks[1].Anchor = new DiceAnchor(defender);
        _canvas.enabled = true;
        for (int i = 0; i < 2; i++)
        {
            Place(_stacks[i], cam);
            _stacks[i].Plate.gameObject.SetActive(false);
            _stacks[i].Root.localScale = Vector3.one;
            ClearBreak(_stacks[i]);
        }
        Sequence seq = DOTween.Sequence().SetLink(gameObject);
        _seq = seq;
        float rollEnd = reduceFlash ? 0f : seconds * 0.5f;
        if (rollEnd > 0f)
        {
            int ticks = Mathf.Max(1, Mathf.RoundToInt(rollEnd / TickSeconds));
            for (int k = 0; k < ticks; k++)
            {
                seq.InsertCallback(k * TickSeconds, ShowRandomFaces);
            }
        }
        seq.InsertCallback(rollEnd, () => Settle(_stacks[0], rollA, attackerWins, tierA));
        seq.InsertCallback(rollEnd, () => Settle(_stacks[1], rollB, !attackerWins, tierB));
        if (breakLoser)
        {
            seq.InsertCallback(rollEnd + 0.05f, () => BreakPlate(_stacks[attackerWins ? 1 : 0], reduceFlash));
        }
        if (!reduceFlash)
        {
            seq.InsertCallback(rollEnd, () => _punch = _stacks[attackerWins ? 0 : 1].Root.DOPunchScale(Vector3.one * 0.25f, 0.2f, 6, 0.6f).SetLink(gameObject));
        }
        seq.InsertCallback(seconds, Hide); // 시퀀스 길이 = seconds(끝 콜백이 길이를 정한다)
        return seq;
    }

    private static float AspectNow()
    {
        return Screen.height > 0 ? (float)Screen.width / Screen.height : BattleStageLayout.AspectRatio;
    }

    private void Place(Stack s, Camera cam)
    {
        Vector2 screen;
        if (cam != null && s.Anchor.TryResolve(cam, out screen))
        {
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screen, null, out local))
            {
                // 적 머리 위에는 의도 판이 있어 겹치지 않게 얼굴 높이로 내리고, 위쪽 순서 바 아래로 넘지 않게 자른다.
                float dy = local.x > 0f ? -30f : 2f;
                float maxY = _canvasRt.rect.height * 0.5f - _canvasRt.rect.height * 0.16f - StackHeight;
                s.Root.anchoredPosition = new Vector2(local.x, Mathf.Min(local.y + dy, maxY));
                s.Root.gameObject.SetActive(true);
                return;
            }
        }
        s.Root.gameObject.SetActive(false);
    }

    private void ShowRandomFaces()
    {
        for (int i = 0; i < 2; i++)
        {
            _stacks[i].Tens.sprite = _tensArt[Random.Range(0, 10)];
            _stacks[i].Ones.sprite = _onesArt[Random.Range(0, 10)];
        }
    }

    private void Settle(Stack s, int roll, bool won, int tier)
    {
        int v = roll % 100; // d100 의 100 은 00·0 면
        s.Tens.sprite = _tensArt[v / 10];
        s.Ones.sprite = _onesArt[v % 10];
        s.Plate.sprite = won ? _plateOk : _plateFail;
        s.Value.text = roll.ToString();
        string label = LimbusFxPlan.TierLabel(tier);
        s.Label.gameObject.SetActive(label.Length > 0);
        if (label.Length > 0)
        {
            float r, g, b;
            LimbusFxPlan.TierRgb(tier, out r, out g, out b);
            Color tc = new Color(r, g, b, 1f);
            s.Label.text = label; // 색과 함께 글자도 항상 쓴다(색약 대응)
            s.Label.color = tc;
            s.Value.color = tc;
            s.Plate.color = Color.Lerp(Color.white, tc, 0.45f);
        }
        else
        {
            s.Value.color = new Color(0.93f, 0.89f, 0.78f, 1f);
        }
        s.Plate.gameObject.SetActive(true);
    }

    private static void ClearBreak(Stack s)
    {
        s.Crack.gameObject.SetActive(false);
        s.Label.gameObject.SetActive(false);
        s.Plate.rectTransform.anchoredPosition = new Vector2(0f, 6f);
        s.Plate.color = Color.white;
        for (int i = 0; i < s.Shards.Length; i++)
        {
            s.Shards[i].DOKill();
            s.Shards[i].gameObject.SetActive(false);
        }
    }

    /// <summary>패자 판 깨짐(DX-S5): 금이 가고 판이 가라앉아 어두워지며 조각이 튄다. ReduceFlash 면 금과 어두움만(움직임 없음).</summary>
    private void BreakPlate(Stack s, bool reduceFlash)
    {
        s.Crack.gameObject.SetActive(true);
        s.Plate.color = new Color(0.62f, 0.55f, 0.55f, 1f);
        if (reduceFlash)
        {
            return;
        }
        s.Plate.rectTransform.DOKill();
        s.Plate.rectTransform.DOAnchorPosY(3f, 0.12f).SetEase(Ease.OutQuad).SetLink(gameObject);
        for (int i = 0; i < s.Shards.Length; i++)
        {
            Image sh = s.Shards[i];
            sh.gameObject.SetActive(true);
            sh.color = new Color(sh.color.r, sh.color.g, sh.color.b, 1f);
            sh.rectTransform.anchoredPosition = new Vector2(ShardDir[i].x * 0.2f, 6f);
            sh.rectTransform.DOAnchorPos(new Vector2(ShardDir[i].x, 6f + ShardDir[i].y - 14f), 0.3f).SetEase(Ease.OutQuad).SetLink(sh.gameObject);
            sh.DOFade(0f, 0.3f).SetLink(sh.gameObject);
        }
    }

    private void Hide()
    {
        _canvas.enabled = false;
    }
}
