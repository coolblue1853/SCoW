using System.Collections.Generic;
using System.Text;
using SCoW.Core.State;
using SCoW.Core.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 수첩 "기록" 탭(GP-4). 판정 결과·주요 선택을 일차별로 보여 준다(Core ActionLog). 할 일 창 위에 겹쳐 뜨는 임시 글 창이다(씬 수정 없음, ART-2 교체 위치).
/// 열기: 탭 클릭, 또는 수첩 탭 순환 Q/R · LB/RB(IntelManager.CycleTab). 스크롤: 휠·W/S·방향키·패드 십자키(NotebookScroll). 닫기: 수첩 닫기와 같다.
/// 그림 없이 글만 쓴다. TODO(I2): 문구는 ObjectiveBoard.Pick 임시 방식.
/// </summary>
public static class IntelLogTab
{
    private static readonly Vector2 TabPos = new Vector2(362f, -10f);
    private static readonly Vector2 TabSize = new Vector2(60f, 96f);
    private static readonly Color TabOff = new Color(0.36f, 0.27f, 0.18f, 1f);
    private static readonly Color TabOn = new Color(0.62f, 0.46f, 0.26f, 1f);
    private const int VisibleLines = 9;

    private static readonly object HintOwner = new object();

    private static readonly Hint[] LogHints =
    {
        new Hint(HintAction.Scroll, "Scroll"),
        new Hint(HintAction.Cancel, "Close"),
    };

    private static GameObject _tab;
    private static Image _tabImage;
    private static GameObject _panel;
    private static TextMeshProUGUI _text;
    private static bool _open;
    private static List<string> _lines = new List<string>();
    private static int _offset;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _tab = null;
        _tabImage = null;
        _panel = null;
        _text = null;
        _open = false;
        _lines = new List<string>();
        _offset = 0;
    }

    public static bool IsOpen
    {
        get { return _open; }
    }

    /// <summary>창에 지금 그려진 글(검증용).</summary>
    public static string ShownText
    {
        get { return _text != null ? _text.text : string.Empty; }
    }

    /// <summary>수첩을 열 때 호출. 탭·창이 없으면 만든다.</summary>
    public static void Ensure(IntelManager im)
    {
        if (_tab == null || _panel == null)
        {
            Build(im);
        }
    }

    /// <summary>열려 있을 때 매 프레임(IntelManager.Update): 목록 스크롤.</summary>
    public static void Poll()
    {
        if (!_open)
        {
            return;
        }
        int step = NotebookScroll.Step();
        if (step != 0)
        {
            Scroll(step);
        }
    }

    /// <summary>step: -1 위(과거), +1 아래(최근).</summary>
    public static void Scroll(int step)
    {
        int max = Mathf.Max(0, _lines.Count - VisibleLines);
        _offset = Mathf.Clamp(_offset + step, 0, max);
        Draw();
    }

    public static void Toggle(IntelManager im)
    {
        if (_open)
        {
            Hide();
        }
        else
        {
            Show(im);
        }
    }

    public static void Show(IntelManager im)
    {
        Ensure(im);
        IntelBodyTab.Hide();
        if (!IntelTodoTab.IsOpen)
        {
            IntelTodoTab.Show(im); // 아래 창들을 가리는 일은 할 일 탭이 맡는다
        }
        _panel.transform.SetAsLastSibling();
        _open = true;
        _tabImage.color = TabOn;
        IntelTodoTab.RefreshTabColor();
        HintBar.Push(HintOwner, LogHints);
        Refresh();
        _panel.SetActive(true);
    }

    /// <summary>기록 창만 닫는다(할 일 창은 그대로).</summary>
    public static void Hide()
    {
        if (!_open)
        {
            return;
        }
        _open = false;
        HintBar.Remove(HintOwner);
        if (_panel != null)
        {
            _panel.SetActive(false);
        }
        if (_tabImage != null)
        {
            _tabImage.color = TabOff;
        }
        IntelTodoTab.RefreshTabColor();
    }

    /// <summary>저장된 기록을 읽어 목록을 다시 만들고 맨 아래(최근)로 맞춘다.</summary>
    public static void Refresh()
    {
        _lines = BuildLines(GameRoot.Instance != null ? GameRoot.Instance.State : null);
        _offset = Mathf.Max(0, _lines.Count - VisibleLines);
        Draw();
    }

    private static List<string> BuildLines(GameState s)
    {
        List<string> lines = new List<string>();
        List<LogEntry> all = ActionLog.Load(s);
        int day = -1;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Day != day)
            {
                day = all[i].Day;
                lines.Add("<b>" + ObjectiveBoard.Pick(day + "일차", "Day " + day) + "</b>");
            }
            lines.Add("- " + ActionLog.Line(all[i], KoreanNow()));
        }
        return lines;
    }

    private static bool KoreanNow()
    {
        return ObjectiveBoard.Pick("k", "e") == "k";
    }

    private static void Draw()
    {
        if (_text == null)
        {
            return;
        }
        StringBuilder sb = new StringBuilder();
        if (_lines.Count == 0)
        {
            sb.Append(ObjectiveBoard.Pick("아직 기록이 없다.", "Nothing recorded yet."));
        }
        int end = Mathf.Min(_lines.Count, _offset + VisibleLines);
        for (int i = _offset; i < end; i++)
        {
            sb.Append(_lines[i]).Append('\n');
        }
        if (_lines.Count > VisibleLines)
        {
            sb.Append("<size=70%>").Append(_offset + 1).Append('-').Append(end).Append(" / ").Append(_lines.Count).Append("</size>");
        }
        _text.text = sb.ToString();
    }

    private static void Build(IntelManager im)
    {
        if (_tab != null)
        {
            Object.Destroy(_tab);
        }
        if (_panel != null)
        {
            Object.Destroy(_panel);
        }
        Transform sprite = im.intelUI.transform.Find("Sprite");
        Transform tabParent = sprite != null ? sprite : im.intelUI.transform;

        _tab = new GameObject("LogTab", typeof(RectTransform), typeof(Image), typeof(Button));
        _tab.transform.SetParent(tabParent, false);
        RectTransform rt = (RectTransform)_tab.transform;
        rt.anchoredPosition = TabPos;
        rt.sizeDelta = TabSize;
        _tabImage = _tab.GetComponent<Image>();
        _tabImage.color = TabOff;
        _tab.GetComponent<Button>().onClick.AddListener(() => Toggle(im));
        TextMeshProUGUI label = MakeText(_tab.transform, "Label", 14, TextAlignmentOptions.Center);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = ObjectiveBoard.Pick("기록", "Log");
        label.color = Color.white;
        Stretch(label.rectTransform, 0f);

        _panel = new GameObject("LogPanel", typeof(RectTransform), typeof(Image));
        _panel.transform.SetParent(im.intelUI.transform, false);
        RectTransform prt = (RectTransform)_panel.transform;
        prt.anchoredPosition = new Vector2(31f, -15f);
        prt.sizeDelta = new Vector2(600f, 340f);
        _panel.GetComponent<Image>().color = new Color(0.86f, 0.80f, 0.68f, 1f);
        _text = MakeText(_panel.transform, "Text", 11, TextAlignmentOptions.TopLeft);
        _text.richText = true;
        _text.overflowMode = TextOverflowModes.Truncate;
        _text.color = new Color(0.12f, 0.08f, 0.04f, 1f);
        Stretch(_text.rectTransform, 24f);
        _text.rectTransform.offsetMax = new Vector2(-24f, -90f); // 왼쪽 위 목표 HUD 아래에서 시작한다
        _panel.SetActive(false);
        _open = false;
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, float size, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        if (DialogManager.Instance != null && DialogManager.Instance.DialogFont != null)
        {
            t.font = DialogManager.Instance.DialogFont;
        }
        return t;
    }

    private static void Stretch(RectTransform rt, float pad)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }
}
