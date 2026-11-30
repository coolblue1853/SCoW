using System.Collections.Generic;
using DG.Tweening;
using SCoW.Core.Keyword;
using SCoW.Core.Rules;
using SCoW.Core.State;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 신체 손상 토스트(LIMB-1 L4, View). GameState 의 limb.* 키가 바뀌면 다음 프레임에 이전 9부위와 비교해 단계가 바뀐 부위를 알린다
/// (전투 종료 기록·함정·이벤트·치료 어디서 바뀌든 한 곳에서 잡는다). 솔로 SAN 충격 결과는 Post 로 직접 올린다(Q-LIMB-22).
/// 겹침 방지: KeywordNotice.CanShowToast 규칙(연출 중·패널 열림이면 미룸) + 전투 중(Hold)에는 쌓아 두었다가 끝나면 띄운다.
/// 위치는 키워드 토스트(우상단) 바로 아래라 둘이 동시에 떠도 겹치지 않는다. 끔 모드는 아무것도 띄우지 않는다. 그래픽은 임시(ART-2).
/// </summary>
public sealed class LimbToast : MonoBehaviour
{
    private const float FadeIn = 0.2f;
    private const float Hold = 1.8f;
    private const float FadeOut = 0.3f;
    private const int MaxNamed = 3;

    private static LimbToast _instance;
    private static int _holdCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _holdCount = 0;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (_instance != null)
        {
            return;
        }
        GameObject go = new GameObject("LimbToast");
        Persist.Keep(go);
        go.AddComponent<LimbToast>();
    }

    /// <summary>전투 시작(true)·끝(false). 전투 중에는 토스트를 미룬다(전투 UI 와 겹치지 않게). 짝을 맞춰 부른다.</summary>
    public static void SetBattle(bool active)
    {
        _holdCount = Mathf.Max(0, _holdCount + (active ? 1 : -1));
    }

    /// <summary>임의 한 줄(SAN 충격 결과 등)을 큐에 올린다. 끔 모드면 무시.</summary>
    public static void Post(string message)
    {
        if (_instance != null && GameRoot.Instance != null && LimbRuntime.IsOn(GameRoot.Instance.State))
        {
            _instance._queue.Enqueue(message);
        }
    }

    /// <summary>지금 큐에 남은 메시지 수(검증용).</summary>
    public static int Pending
    {
        get { return _instance != null ? _instance._queue.Count : 0; }
    }

    /// <summary>지금 화면에 떠 있는 글(검증용).</summary>
    public static string ShownText
    {
        get { return _instance != null && _instance._showing ? _instance._text.text : string.Empty; }
    }

    private readonly Queue<string> _queue = new Queue<string>();
    private CanvasGroup _group;
    private TextMeshProUGUI _text;
    private Sequence _seq;
    private bool _showing;
    private bool _dirty;
    private LimbSet _snapshot;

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
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Reseed();
    }

    // 전투가 EndBattle 없이 씬 전환으로 끝나도 전투 보류가 남지 않게 한다.
    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        _holdCount = 0;
    }

    private void OnDisable()
    {
        GameRoot.StateChanged -= OnState;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        if (_seq != null)
        {
            _seq.Kill();
            _seq = null;
        }
        _showing = false;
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
        if (key == null || key == LimbKeys.Mode)
        {
            _dirty = false;
            _queue.Clear();
            if (key == null)
            {
                _holdCount = 0; // 새 게임·불러오기: 끝나지 못한 전투가 있어도 토스트가 영영 막히지 않게
            }
            Reseed(); // 새 게임·불러오기·난이도 변경은 알림 없이 기준만 다시 잡는다
            return;
        }
        if (key.StartsWith("limb.", System.StringComparison.Ordinal) && !key.StartsWith("limb.seen.", System.StringComparison.Ordinal))
        {
            _dirty = true;
        }
    }

    private void Reseed()
    {
        GameState s = GameRoot.Instance != null ? GameRoot.Instance.State : null;
        _snapshot = s != null && LimbRuntime.IsOn(s) ? LimbStore.Load(s) : null;
    }

    private void Update()
    {
        if (_dirty)
        {
            _dirty = false;
            Collect();
        }
        if (_holdCount > 0 || !KeywordNotice.CanShowToast(_showing, _queue.Count, UiGate.IsBusy, UiGate.AnyOpen))
        {
            return;
        }
        Show(_queue.Dequeue());
    }

    private void Collect()
    {
        GameState s = GameRoot.Instance != null ? GameRoot.Instance.State : null;
        if (s == null || !LimbRuntime.IsOn(s))
        {
            _snapshot = null;
            return;
        }
        LimbSet now = LimbStore.Load(s);
        if (now.SameStates(_snapshot))
        {
            _snapshot = now;
            return; // 단계 변화 없음(since·치료 표시만 바뀜): 목록 할당·재표시 없음
        }
        List<LimbChange> changes = LimbChange.Diff(_snapshot, now);
        _snapshot = now;
        if (changes.Count > 0)
        {
            _queue.Enqueue(Join(changes));
        }
    }

    private static string Join(List<LimbChange> changes)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        int named = Mathf.Min(changes.Count, MaxNamed);
        for (int i = 0; i < named; i++)
        {
            if (i > 0)
            {
                sb.Append("  ");
            }
            sb.Append(LimbText.Change(changes[i]));
        }
        if (changes.Count > named)
        {
            sb.Append(" +").Append(changes.Count - named);
        }
        return sb.ToString();
    }

    private void Show(string message)
    {
        _showing = true;
        if (DialogManager.Instance != null && DialogManager.Instance.DialogFont != null)
        {
            _text.font = DialogManager.Instance.DialogFont;
        }
        _text.text = message;
        _group.alpha = 0f;
        if (_seq != null)
        {
            _seq.Kill();
        }
        _seq = DOTween.Sequence();
        _seq.Append(_group.DOFade(1f, FadeIn));
        _seq.AppendInterval(Hold);
        _seq.Append(_group.DOFade(0f, FadeOut));
        _seq.OnComplete(() => _showing = false);
        _seq.SetLink(gameObject);
    }

    // ---- 화면(임시 그래픽) ----

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 39;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("Toast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)panel.transform;
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40f, -130f);
        rt.sizeDelta = new Vector2(800f, 64f);
        Image bg = panel.GetComponent<Image>();
        bg.color = new Color(0.16f, 0.06f, 0.06f, 0.92f);
        bg.raycastTarget = false;
        _group = panel.GetComponent<CanvasGroup>();
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        _group.interactable = false;

        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);
        _text = go.AddComponent<TextMeshProUGUI>();
        _text.fontSize = 28;
        _text.alignment = TextAlignmentOptions.Center;
        _text.color = new Color(1f, 0.55f, 0.45f, 1f);
        _text.textWrappingMode = TextWrappingModes.NoWrap;
        _text.enableAutoSizing = true; // 여러 부위가 한꺼번에 바뀐 긴 줄이 상자 밖으로 안 넘치게 줄인다
        _text.fontSizeMin = 16f;
        _text.fontSizeMax = 28f;
        _text.raycastTarget = false;
        RectTransform tr = _text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(16f, 0f);
        tr.offsetMax = new Vector2(-16f, 0f);
    }
}
