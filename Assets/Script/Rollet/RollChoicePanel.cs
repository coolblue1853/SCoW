using System;
using SCoW.Core.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// 판정 실패 직후 선택지 패널(GP-2): 행운 소모 / 밀어붙이기 / 받아들이기. 룰렛 UI 가 영문 픽셀 글꼴(한글 글리프 없음)이라 문구는 영문이다.
/// 입력 3경로: 마우스 클릭, 키보드 1/2/3 또는 위·아래+확인(E·Enter·Space), 패드 위·아래+A, X=행운, Y=밀어붙이기, B/Esc=받아들이기.
/// 기본 포커스는 받아들이기(실수로 행운·대가를 쓰지 않게). 보인 직후 한 프레임은 입력을 받지 않는다(룰렛을 멈춘 키가 곧바로 선택되지 않게).
/// </summary>
public sealed class RollChoicePanel : MonoBehaviour
{
    public enum Choice { Luck, Push, Accept }

    private const int MaxRows = 4;
    // 룰렛 창은 어두운 회색 바탕이라 밝은 글자를 쓴다.
    private static readonly Color Normal = new Color(0.88f, 0.85f, 0.8f, 1f);
    private static readonly Color Focused = new Color(1f, 0.82f, 0.25f, 1f);
    private static readonly Color Disabled = new Color(0.5f, 0.48f, 0.46f, 1f);
    // 결과 칸(result_End) 아래, 창 틀 안쪽의 빈 줄 3~4개. 부모(Down) 로컬 좌표(캔버스 비례라 해상도와 무관).
    private const float RowTopY = -148f;
    private const float RowPitch = 14.5f;
    private static readonly Vector2 RowSize = new Vector2(330f, 14f);

    private TextMeshProUGUI[] _rows;
    private Choice[] _choices = new Choice[MaxRows];
    private bool[] _enabled = new bool[MaxRows];
    private string[] _labels = new string[MaxRows];
    private int _count;
    private int _focus;
    private int _shownFrame;
    private Action<Choice> _onPick;
    private InputDeviceKind _shownDevice;

    public bool IsOpen { get { return gameObject.activeSelf; } }

    /// <summary>template(결과 글자) 글꼴을 복제해, 결과 칸의 부모(Down) 아래 창 틀 안쪽 빈 줄에 쌓는다.</summary>
    public static RollChoicePanel Create(TextMeshProUGUI template)
    {
        GameObject go = new GameObject("RollChoicePanel", typeof(RectTransform));
        Transform host = template.transform.parent != null && template.transform.parent.parent != null ? template.transform.parent.parent : template.transform.parent;
        go.transform.SetParent(host, false);
        RollChoicePanel p = go.AddComponent<RollChoicePanel>();
        p.Build(template);
        go.SetActive(false);
        return p;
    }

    /// <summary>머리 위 주사위(DX-2) 밑에 선택지 줄만 띄운다(큰 액자 없이). host 는 DiceOverhead 의 선택지 자리이고 줄 크기는 320x180 격자 단위다.</summary>
    public static RollChoicePanel CreateIn(Transform host, TextMeshProUGUI template)
    {
        GameObject go = new GameObject("RollChoicePanel", typeof(RectTransform));
        go.transform.SetParent(host, false);
        RectTransform grt = (RectTransform)go.transform;
        grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 1f);
        grt.pivot = new Vector2(0.5f, 1f);
        grt.sizeDelta = Vector2.zero;
        grt.anchoredPosition = Vector2.zero;
        RollChoicePanel p = go.AddComponent<RollChoicePanel>();
        p._compact = true;
        p.Build(template);
        go.SetActive(false);
        return p;
    }

    private bool _compact;
    private const float CompactPitch = 7.5f;
    private static readonly Vector2 CompactSize = new Vector2(190f, 7f);

    private void Build(TextMeshProUGUI template)
    {
        _rows = new TextMeshProUGUI[MaxRows];
        for (int i = 0; i < MaxRows; i++)
        {
            TextMeshProUGUI t = Instantiate(template, transform);
            t.name = "Row" + i;
            t.raycastTarget = true;
            t.enableWordWrapping = false;
            t.alignment = TextAlignmentOptions.Center;
            RectTransform rt = t.rectTransform;
            if (_compact)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = CompactSize;
                rt.anchoredPosition = new Vector2(0f, -i * CompactPitch);
                t.fontSize = 4.4f;
            }
            else
            {
                rt.sizeDelta = RowSize;
                rt.anchoredPosition = new Vector2(0f, RowTopY - i * RowPitch);
            }
            RowView v = t.gameObject.AddComponent<RowView>();
            v.Init(this, i);
            _rows[i] = t;
        }
    }

    /// <summary>선택지를 띄운다. labels·choices·enabled 는 count 개까지 쓴다. 받아들이기(Accept)는 반드시 하나 있어야 한다.</summary>
    public void Show(int count, Choice[] choices, string[] labels, bool[] enabled, Action<Choice> onPick)
    {
        _count = Mathf.Min(count, MaxRows);
        _onPick = onPick;
        _focus = 0;
        for (int i = 0; i < _count; i++)
        {
            _choices[i] = choices[i];
            _labels[i] = labels[i];
            _enabled[i] = enabled[i];
            if (choices[i] == Choice.Accept)
            {
                _focus = i;
            }
        }
        for (int i = 0; i < MaxRows; i++)
        {
            _rows[i].gameObject.SetActive(i < _count);
        }
        _shownFrame = Time.frameCount;
        _shownDevice = GameInput.LastDevice;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        _onPick = null;
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        for (int i = 0; i < _count; i++)
        {
            bool f = i == _focus;
            _rows[i].text = (f ? "> " : "  ") + KeyLabel(i) + " " + _labels[i];
            _rows[i].color = !_enabled[i] ? Disabled : (f ? Focused : Normal);
        }
    }

    /// <summary>선택지 앞 글쇠. 패드는 실제 버튼(행운 X · 밀어붙이기 Y · 받아들이기 B), 그 외는 숫자(1~3).</summary>
    private string KeyLabel(int i)
    {
        if (GameInput.LastDevice != InputDeviceKind.Gamepad)
        {
            return (i + 1).ToString();
        }
        switch (_choices[i])
        {
            case Choice.Luck: return "X";
            case Choice.Push: return "Y";
            default: return "B";
        }
    }

    internal void Hover(int index)
    {
        if (index >= 0 && index < _count && _focus != index)
        {
            _focus = index;
            Refresh();
        }
    }

    internal void Click(int index)
    {
        if (Time.frameCount > _shownFrame)
        {
            Pick(index);
        }
    }

    private void Pick(int index)
    {
        if (index < 0 || index >= _count || !_enabled[index] || _onPick == null)
        {
            return;
        }
        Action<Choice> cb = _onPick;
        Choice c = _choices[index];
        Hide();
        cb(c);
    }

    private int IndexOf(Choice c)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_choices[i] == c)
            {
                return i;
            }
        }
        return -1;
    }

    private void Update()
    {
        if (Time.frameCount <= _shownFrame)
        {
            return;
        }
        int move = (GameInput.NavDownDown ? 1 : 0) - (GameInput.NavUpDown ? 1 : 0);
        InputDeviceKind device = GameInput.LastDevice;
        if (device != _shownDevice)
        {
            _shownDevice = device;
            Refresh(); // 키보드 ↔ 패드로 바꾸면 글쇠 표기를 바꾼다
        }
        if (move != 0 && _count > 0)
        {
            _focus = ((_focus + move) % _count + _count) % _count;
            Refresh();
        }
        Keyboard kb = Keyboard.current;
        Gamepad pad = Gamepad.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame) { Pick(0); return; }
            if (kb.digit2Key.wasPressedThisFrame) { Pick(1); return; }
            if (kb.digit3Key.wasPressedThisFrame) { Pick(2); return; }
        }
        if (pad != null)
        {
            if (pad.buttonWest.wasPressedThisFrame) { Pick(IndexOf(Choice.Luck)); return; }
            if (pad.buttonNorth.wasPressedThisFrame) { Pick(IndexOf(Choice.Push)); return; }
        }
        if (GameInput.CancelDown || (pad != null && pad.buttonEast.wasPressedThisFrame))
        {
            UiGate.ConsumeCancel(); // 같은 키(Esc)로 설정창이 열리지 않게
            Pick(IndexOf(Choice.Accept));
            return;
        }
        if (GameInput.ConfirmDown)
        {
            Pick(_focus);
        }
    }

    private sealed class RowView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        private RollChoicePanel _panel;
        private int _index;

        public void Init(RollChoicePanel panel, int index)
        {
            _panel = panel;
            _index = index;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            _panel.Hover(_index);
        }

        public void OnPointerClick(PointerEventData e)
        {
            _panel.Click(_index);
        }
    }
}
