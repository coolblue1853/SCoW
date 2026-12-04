using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 일차 끝 요약 화면(GP-3, View). timeCount 로 일차가 바뀌면 DayEndKeeper(Core)가 성장 판정·행운 회복을 돌리고,
/// 이 클래스는 결과를 "오늘 단련된 기능 +n / 행운 회복" 로 보인다. 연출 중(대사·룰렛 등 UiGate.IsBusy)이면 끝날 때까지 미룬다.
/// 닫기 3경로: 마우스 클릭, 키보드 E·Enter·Space·Esc, 패드 A·B(Esc/B 는 UiGate.Push 의 close 로 UxOverlay 가 부른다).
/// 그래픽은 임시(ART-2). TODO(I2): 문구를 새 I2 키(GP_Growth_*)로 옮긴다(ObjectiveBoard.Pick 글꼴 대체 방식).
/// </summary>
public sealed class DayEndSummaryView : MonoBehaviour
{
    private static DayEndSummaryView _instance;
    private readonly DayEndKeeper _keeper = new DayEndKeeper();

    private GameObject _panel;
    private TextMeshProUGUI _text;
    private CanvasGroup _group;
    private DayEndReport _pending;
    private bool _fontSet;
    private int _shownFrame;
    private Tween _tween;

    /// <summary>지금 열려 있나(검증용).</summary>
    public static bool IsShown
    {
        get { return _instance != null && _instance._panel != null && _instance._panel.activeSelf; }
    }

    /// <summary>화면 문구(검증용).</summary>
    public static string ShownText
    {
        get { return _instance != null && _instance._text != null ? _instance._text.text : string.Empty; }
    }

    /// <summary>열릴 차례를 기다리는 보고가 있나(검증용).</summary>
    public static bool HasPending
    {
        get { return _instance != null && _instance._pending != null; }
    }

    /// <summary>지금까지 요약이 열린 횟수(검증용).</summary>
    public static int ShownCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        ShownCount = 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (_instance != null)
        {
            return;
        }
        GameObject go = new GameObject("DayEndSummaryView");
        Persist.Keep(go);
        go.AddComponent<DayEndSummaryView>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        Build();
    }

    private void OnEnable()
    {
        GameRoot.StateChanged += OnState;
        if (GameRoot.Instance != null)
        {
            _keeper.Reseed(GameRoot.Instance.State);
        }
    }

    private void OnDisable()
    {
        GameRoot.StateChanged -= OnState;
        KillTween();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void OnState(string key)
    {
        if (GameRoot.Instance == null)
        {
            return;
        }
        if (key == null)
        {
            _pending = null; // 새 게임·불러오기
        }
        DayEndReport r = _keeper.OnKey(GameRoot.Instance.State, key, UnityRng.Instance);
        if (r != null && r.HasContent)
        {
            _pending = r;
        }
    }

    private void Update()
    {
        if (_panel == null)
        {
            return; // 중복 인스턴스(Destroy 대기 중)
        }
        if (_panel.activeSelf)
        {
            PollClose();
            return;
        }
        if (_pending != null && SceneRouter.IsActive(SceneIds.Main) && !UiGate.IsBusy && !UiGate.Stack.Any)
        {
            Show(_pending);
            _pending = null;
        }
    }

    private void PollClose()
    {
        if (Time.frameCount <= _shownFrame + 1)
        {
            return;
        }
        Gamepad pad = Gamepad.current;
        if (GameInput.ConfirmDown || (pad != null && pad.buttonSouth.wasPressedThisFrame))
        {
            Close();
        }
    }

    private void Show(DayEndReport r)
    {
        EnsureFont();
        _text.text = Compose(r);
        _shownFrame = Time.frameCount;
        _panel.SetActive(true);
        ShownCount++;
        UiGate.Push(PanelKind.DaySummary, Close, true);
        KillTween();
        _group.alpha = 0f;
        _tween = _group.DOFade(1f, 0.4f).SetUpdate(true).SetLink(gameObject);
    }

    private void Close()
    {
        if (!_panel.activeSelf)
        {
            return;
        }
        KillTween();
        _panel.SetActive(false);
        UiGate.Remove(PanelKind.DaySummary);
    }

    private void KillTween()
    {
        if (_tween != null)
        {
            _tween.Kill();
            _tween = null;
        }
    }

    private void EnsureFont()
    {
        if (!_fontSet && DialogManager.Instance != null && DialogManager.Instance.DialogFont != null)
        {
            _text.font = DialogManager.Instance.DialogFont;
            _fontSet = true;
        }
    }

    private static string SkillName(string skill)
    {
        string ko;
        switch (skill)
        {
            case "Observation": ko = "관찰"; break;
            case "Medicine": ko = "의학"; break;
            case "Deftness": ko = "손재주"; break;
            case "Analysis": ko = "분석"; break;
            case "Rhetoric": ko = "화술"; break;
            case "Occult": ko = "오컬트"; break;
            case "Stealth": ko = "은신"; break;
            case "Listening": ko = "청취"; break;
            case "Disguise": ko = "변장"; break;
            case "Intelligence": ko = "지능"; break;
            default: ko = skill; break;
        }
        return ObjectiveBoard.Pick(ko, skill);
    }

    /// <summary>요약 문구(순수 문자열 조립, 줄 단위).</summary>
    public static string Compose(DayEndReport r)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append(ObjectiveBoard.Pick(r.Day + "일차가 끝났다", "Day " + r.Day + " is over")).Append("\n\n");
        List<GrowthEntry> g = r.Growth;
        if (g.Count > 0)
        {
            sb.Append(ObjectiveBoard.Pick("오늘 단련된 기능", "Skills trained today")).Append('\n');
            for (int i = 0; i < g.Count; i++)
            {
                GrowthEntry e = g[i];
                sb.Append("  ").Append(SkillName(e.Skill)).Append("  ");
                if (e.Grew)
                {
                    sb.Append(e.Before).Append(" > ").Append(e.After).Append("  (+").Append(e.Gain).Append(')');
                }
                else if (e.Capped)
                {
                    sb.Append(ObjectiveBoard.Pick("한계에 이르렀다", "At the limit"));
                }
                else
                {
                    sb.Append(ObjectiveBoard.Pick("변화 없음", "No change"));
                }
                sb.Append('\n');
            }
            sb.Append('\n');
        }
        if (r.Luck.Spent > 0)
        {
            sb.Append(ObjectiveBoard.Pick("행운", "Luck")).Append("  ").Append(r.Luck.Before);
            if (r.Luck.Recovered > 0)
            {
                sb.Append(" > ").Append(r.Luck.After).Append("  (+").Append(r.Luck.Recovered).Append(')');
            }
            else
            {
                sb.Append(ObjectiveBoard.Pick("  (회복하지 못했다)", "  (no recovery)"));
            }
            sb.Append("\n\n");
        }
        sb.Append(ObjectiveBoard.Pick("[E / Enter / A] 닫기", "[E / Enter / A] Close"));
        return sb.ToString();
    }

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        _panel = new GameObject("DayEndSummary", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        _panel.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)_panel.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image dim = _panel.GetComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.78f); // 전체를 덮어 뒤 화면 클릭을 막는다
        _group = _panel.GetComponent<CanvasGroup>();
        _panel.AddComponent<ClickCatcher>().Init(this);

        GameObject textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(_panel.transform, false);
        _text = textGo.AddComponent<TextMeshProUGUI>();
        _text.fontSize = 40;
        _text.alignment = TextAlignmentOptions.Center;
        _text.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        _text.textWrappingMode = TextWrappingModes.Normal;
        _text.lineSpacing = 18f;
        _text.raycastTarget = false;
        RectTransform tr = _text.rectTransform;
        tr.anchorMin = new Vector2(0.2f, 0.15f);
        tr.anchorMax = new Vector2(0.8f, 0.85f);
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;
        _panel.SetActive(false);
    }

    private sealed class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        private DayEndSummaryView _owner;

        public void Init(DayEndSummaryView owner)
        {
            _owner = owner;
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (Time.frameCount > _owner._shownFrame + 1)
            {
                _owner.Close();
            }
        }
    }
}
