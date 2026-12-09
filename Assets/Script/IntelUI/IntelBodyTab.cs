using SCoW.Core.Rules;
using SCoW.Core.State;
using SCoW.Core.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 수첩 "몸" 탭(LIMB-1 L4). 할 일 창 위에 겹쳐 뜨는 인체 실루엣 + 9부위 단계 색 + 부위별 글자 목록.
/// 신체 손상이 꺼져 있으면 탭 자체가 보이지 않는다(출시판과 같음). 열기: 탭 클릭, 또는 수첩에서 할 일 키(Q / 패드 오른쪽 스틱 누름)를
/// 한 번 더 누르면 할 일 -> 몸 -> 닫기 순서로 돈다. 그림은 전부 코드로 만든 사각형 임시 그래픽(ART-2 교체 위치, GraphicsNeeds.md 신체 손상 HUD 행).
/// 파비안 오른쪽이 화면 왼쪽이다(마주 본 인체).
/// </summary>
public static class IntelBodyTab
{
    // 윗줄 탭(사건·장소·인물·할 일)이 꽉 차서 종이 오른쪽 바깥 틀(닫기 버튼 아래)에 둔다.
    private static readonly Vector2 TabPos = new Vector2(362f, 100f);
    private static readonly Vector2 TabSize = new Vector2(60f, 96f);
    private static readonly Color TabOff = new Color(0.36f, 0.27f, 0.18f, 1f);
    private static readonly Color TabOn = new Color(0.62f, 0.46f, 0.26f, 1f);
    private static readonly Color Torso = new Color(0.55f, 0.5f, 0.42f, 1f);

    // 부위 순서 = LimbPart 정수(HandR..Tongue). 중심(x,y)·크기(w,h)는 패널(600x340) 중앙 기준. 몸통·머리는 부위가 아니라 틀.
    private static readonly Vector2[] PartPos =
    {
        new Vector2(-232f, -36f), new Vector2(-108f, -36f), new Vector2(-232f, 24f), new Vector2(-108f, 24f),
        new Vector2(-188f, -96f), new Vector2(-152f, -96f), new Vector2(-189f, 112f), new Vector2(-151f, 112f), new Vector2(-170f, 92f),
    };

    private static readonly Vector2[] PartSize =
    {
        new Vector2(26f, 26f), new Vector2(26f, 26f), new Vector2(26f, 80f), new Vector2(26f, 80f),
        new Vector2(32f, 100f), new Vector2(32f, 100f), new Vector2(16f, 12f), new Vector2(16f, 12f), new Vector2(20f, 8f),
    };

    // 부위 칸이 종이 왼쪽 위 HUD(오늘의 목표 박스)에 머리가 가리지 않게 인체 틀 전체를 오른쪽으로 민다.
    private const float FigureX = 72f;

    private static readonly object HintOwner = new object();

    private static readonly Hint[] BodyHints =
    {
        new Hint(HintAction.Navigate, "Part"),
        new Hint(HintAction.Interact, "Treat"),
        new Hint(HintAction.Cancel, "Close"),
    };

    private static GameObject _tab;
    private static Image _tabImage;
    private static GameObject _panel;
    private static Image[] _parts;
    private static TextMeshProUGUI _list;
    private static bool _open;
    private static int _cursor = -1; // 응급처치 커서(LimbPart 정수, 없으면 -1)
    private static Outline[] _cursorMarks;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _tab = null;
        _tabImage = null;
        _panel = null;
        _parts = null;
        _list = null;
        _open = false;
        _cursor = -1;
        _cursorMarks = null;
    }

    /// <summary>응급처치 커서가 가리키는 부위(검증용). 없으면 -1.</summary>
    public static int Cursor
    {
        get { return _cursor; }
    }

    /// <summary>
    /// 몸 탭이 열려 있을 때 매 프레임 부르는 입력(IntelManager.Update). 응급처치 가능한 부위 사이를 위/아래(키보드 W·S, 패드 십자)로 옮기고
    /// 확인(Interact, E / 패드 A)으로 의술 판정을 시작한다. 마우스는 부위 칸 클릭(Build 의 버튼).
    /// </summary>
    public static void Poll()
    {
        if (!_open || GameRoot.Instance == null)
        {
            return;
        }
        if (GameInput.NavDownDown)
        {
            MoveCursor(1);
        }
        else if (GameInput.NavUpDown)
        {
            MoveCursor(-1);
        }
        else if (GameInput.InteractDown && _cursor >= 0)
        {
            Aid(_cursor);
        }
    }

    private static void MoveCursor(int dir)
    {
        LimbSet set = LimbStore.Load(GameRoot.Instance.State);
        int n = LimbDefs.PartCount;
        int start = _cursor < 0 ? (dir > 0 ? -1 : n) : _cursor;
        for (int step = 1; step <= n; step++)
        {
            int i = ((start + dir * step) % n + n) % n;
            if (LimbCare.CanFirstAid(set, (LimbPart)i))
            {
                SetCursor(i);
                Refresh(); // 글자 목록의 "> " 표시를 갱신
                return;
            }
        }
    }

    private static void SetCursor(int i)
    {
        _cursor = i;
        if (_cursorMarks == null)
        {
            return;
        }
        for (int k = 0; k < _cursorMarks.Length; k++)
        {
            _cursorMarks[k].enabled = k == i;
        }
    }

    /// <summary>부위를 골라 응급처치 판정을 시작한다(클릭·확인 공통). 효과 없는 부위면 false.</summary>
    public static bool Aid(int partIndex)
    {
        if (partIndex < 0 || partIndex >= LimbDefs.PartCount)
        {
            return false;
        }
        return LimbAidFlow.Begin((LimbPart)partIndex);
    }

    public static bool IsOpen
    {
        get { return _open; }
    }

    /// <summary>탭을 보여 줄 때인가(신체 손상이 켜져 있다).</summary>
    public static bool Available
    {
        get { return GameRoot.Instance != null && LimbRuntime.IsOn(GameRoot.Instance.State); }
    }

    /// <summary>부위 칸의 현재 색(검증용). 패널이 없으면 투명.</summary>
    public static Color PartColor(LimbPart p)
    {
        return _parts != null ? _parts[(int)p].color : Color.clear;
    }

    /// <summary>수첩을 열 때 호출. 탭·창이 없으면 만들고, 켜짐 여부에 따라 탭을 보이거나 숨긴다.</summary>
    public static void Ensure(IntelManager im)
    {
        if (_tab == null || _panel == null)
        {
            Build(im);
        }
        _tab.SetActive(Available);
    }

    public static Color StateColor(LimbState s)
    {
        switch (s)
        {
            case LimbState.Hurt: return new Color(0.93f, 0.78f, 0.2f, 1f);
            case LimbState.Crippled: return new Color(0.86f, 0.38f, 0.12f, 1f);
            case LimbState.Lost: return new Color(0.2f, 0.12f, 0.12f, 0.55f);
            default: return new Color(0.4f, 0.62f, 0.4f, 1f);
        }
    }

    /// <summary>베이지 종이 위 글자색(칸 색보다 어둡게, 노랑이 안 읽히는 문제).</summary>
    private static Color TextColor(LimbState s)
    {
        switch (s)
        {
            case LimbState.Hurt: return new Color(0.62f, 0.42f, 0f, 1f);
            case LimbState.Crippled: return new Color(0.74f, 0.24f, 0.04f, 1f);
            case LimbState.Lost: return new Color(0.2f, 0.1f, 0.1f, 1f);
            default: return new Color(0.2f, 0.4f, 0.2f, 1f);
        }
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
        if (!Available)
        {
            return;
        }
        IntelLogTab.Hide();
        if (!IntelTodoTab.IsOpen)
        {
            IntelTodoTab.Show(im); // 아래 창들을 가리는 일은 할 일 탭이 맡는다(닫을 때 원래 창 복원도 같이)
        }
        _panel.transform.SetAsLastSibling(); // 할 일 창 위에 겹친다
        _open = true;
        _tabImage.color = TabOn;
        IntelTodoTab.RefreshTabColor();
        HintBar.Push(HintOwner, BodyHints);
        Refresh();
        _panel.SetActive(true);
    }

    /// <summary>몸 창만 닫는다(할 일 창은 그대로).</summary>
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

    /// <summary>수첩 할 일 키: 할 일 -> 몸(켜짐일 때) -> 닫기.</summary>
    public static void Cycle(IntelManager im)
    {
        if (_open)
        {
            Hide();
            IntelTodoTab.Toggle(im);
        }
        else if (IntelTodoTab.IsOpen && Available)
        {
            Show(im);
        }
        else
        {
            IntelTodoTab.Toggle(im);
        }
    }

    /// <summary>현재 상태로 색·글자를 다시 그린다.</summary>
    public static void Refresh()
    {
        if (_parts == null || GameRoot.Instance == null)
        {
            return;
        }
        GameState s = GameRoot.Instance.State;
        if (!LimbRuntime.IsOn(s))
        {
            _list.text = LimbText.BodyOff;
            return;
        }
        LimbSet set = LimbStore.Load(s);
        if (_cursor >= 0 && !LimbCare.CanFirstAid(set, (LimbPart)_cursor))
        {
            SetCursor(-1);
        }
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append(LimbText.BodyTitle).Append(" - ").Append(LimbText.Mode(LimbStore.GetMode(s))).Append("\n\n");
        for (int i = 0; i < LimbDefs.PartCount; i++)
        {
            LimbPart p = (LimbPart)i;
            LimbState st = set.Get(p);
            _parts[i].color = StateColor(st);
            sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(TextColor(st))).Append('>')
                .Append(i == _cursor ? "> " : string.Empty).Append(LimbText.Part(p)).Append(": ").Append(LimbText.State(st)).Append("</color>\n");
        }
        bool anyAid = false;
        for (int i = 0; i < LimbDefs.PartCount; i++)
        {
            anyAid |= LimbCare.CanFirstAid(set, (LimbPart)i);
        }
        if (anyAid)
        {
            sb.Append('\n').Append(LimbText.AidHint(LimbRuntime.HasGauze(s)));
        }
        _list.text = sb.ToString();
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

        _tab = new GameObject("BodyTab", typeof(RectTransform), typeof(Image), typeof(Button));
        _tab.transform.SetParent(tabParent, false);
        RectTransform rt = (RectTransform)_tab.transform;
        rt.anchoredPosition = TabPos;
        rt.sizeDelta = TabSize;
        _tabImage = _tab.GetComponent<Image>();
        _tabImage.color = TabOff;
        _tab.GetComponent<Button>().onClick.AddListener(() => Toggle(im));
        TextMeshProUGUI label = MakeText(_tab.transform, "Label", 14, TextAlignmentOptions.Center);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = LimbText.BodyTab;
        label.color = Color.white;
        Stretch(label.rectTransform, 0f);

        _panel = new GameObject("BodyPanel", typeof(RectTransform), typeof(Image));
        _panel.transform.SetParent(im.intelUI.transform, false);
        RectTransform prt = (RectTransform)_panel.transform;
        prt.anchoredPosition = new Vector2(31f, -15f);
        prt.sizeDelta = new Vector2(600f, 340f);
        _panel.GetComponent<Image>().color = new Color(0.86f, 0.80f, 0.68f, 1f);
        BuildSilhouette(_panel.transform);
        _list = MakeText(_panel.transform, "List", 14, TextAlignmentOptions.TopLeft);
        _list.color = new Color(0.12f, 0.08f, 0.04f, 1f);
        _list.richText = true;
        RectTransform lr = _list.rectTransform;
        lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0.5f, 0.5f);
        lr.anchoredPosition = new Vector2(150f, 0f);
        lr.sizeDelta = new Vector2(250f, 300f);
        _panel.SetActive(false);
        _open = false;
    }

    private static void BuildSilhouette(Transform parent)
    {
        MakeBox(parent, "Head", new Vector2(-170f + FigureX, 110f), new Vector2(56f, 56f), Torso);
        MakeBox(parent, "Torso", new Vector2(-170f + FigureX, 20f), new Vector2(80f, 110f), Torso);
        _parts = new Image[LimbDefs.PartCount];
        for (int i = 0; i < _parts.Length; i++)
        {
            _parts[i] = MakeBox(parent, ((LimbPart)i).ToString(), PartPos[i] + new Vector2(FigureX, 0f), PartSize[i], StateColor(LimbState.Sound));
        }
        // L5: 부위 칸을 누르면 응급처치(효과 없는 부위는 아무 일도 없음). 커서 표시는 테두리.
        _cursorMarks = new Outline[_parts.Length];
        for (int i = 0; i < _parts.Length; i++)
        {
            int idx = i;
            _parts[i].raycastTarget = true;
            Button b = _parts[i].gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => Aid(idx));
            Outline o = _parts[i].gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.1f, 0.05f, 0f, 1f);
            o.effectDistance = new Vector2(2f, -2f);
            o.enabled = false;
            _cursorMarks[i] = o;
        }
    }

    private static Image MakeBox(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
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
