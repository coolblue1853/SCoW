using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// 가상 키보드·패드 입력 주입(에디터 플레이 모드 전용 시험 도구). 실제 장치처럼 상태 이벤트를 큐에 넣고,
/// 누름→뗌을 서로 다른 프레임에 보낸다(WasPressedThisFrame 이 잡도록). 에디터 비포커스에서도 입력이 게임에 닿게 설정을 올리고 Teardown 에서 되돌린다.
/// 사용(execute_code): VirtualInput.Setup(); VirtualInput.Seq("kb:Enter kb:Down pad:South"); VirtualInput.Teardown();
/// 토큰: kb:<Key 이름>, pad:<GamepadButton 이름>(South·East·West·North·DpadUp·DpadDown·DpadLeft·DpadRight·LeftShoulder·RightShoulder·Start·Select·LeftStickButton·RightStickButton),
/// 토큰@N(N*0.02초 누름 유지), shot:이름(그 시점 스샷, ShotDir), pad:A+B(동시 누름), pad:LTrigger·RTrigger(아날로그 1), pad:StickLeft/StickRight/StickUp/StickDown(왼쪽 스틱), wait:N(N*0.02초 대기). 토큰 사이 간격은 기본 hold+gap 시간(각 0.12초).
/// </summary>
public static class VirtualInput
{
    private const float HoldSec = 0.12f;
    private const float GapSec = 0.12f;

    private static Keyboard _kb;
    private static Gamepad _pad;
    private static Mouse _mouse;
    private static InputSettings.EditorInputBehaviorInPlayMode _savedBehavior;
    private static bool _behaviorSaved;
    private static InputSettings.UpdateMode _savedUpdate;
    private static readonly Queue<Step> Steps = new Queue<Step>();
    private static Step _current;
    private static bool _hasCurrent;
    private static float _stepStart;
    private static bool _released;
    private static bool _hooked;
    private static readonly StringBuilder LogBuf = new StringBuilder();

    private struct Step
    {
        public string Token;
        public float Hold;
        public float Gap;
    }

    public static string Setup()
    {
        if (_kb == null)
        {
            for (int i = InputSystem.devices.Count - 1; i >= 0; i--)
            {
                InputDevice d = InputSystem.devices[i];
                if (d.name.StartsWith("Virtual"))
                {
                    InputSystem.RemoveDevice(d);
                }
            }
        }

        if (_kb == null || !_kb.added)
        {
            _kb = InputSystem.AddDevice<Keyboard>("VirtualKeyboard");
        }

        if (_pad == null || !_pad.added)
        {
            _pad = InputSystem.AddDevice<Gamepad>("VirtualGamepad");
        }

        if (_mouse == null || !_mouse.added)
        {
            _mouse = InputSystem.AddDevice<Mouse>("VirtualMouse");
        }

        if (!_behaviorSaved)
        {
            _savedBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            _savedUpdate = InputSystem.settings.updateMode;
            _behaviorSaved = true;
        }

        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        if (Manual)
        {
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
        }
        ForceFocus();
        EnsureRunner();
        _hooked = true;

        return "ok kb=" + _kb.deviceId + " pad=" + _pad.deviceId;
    }

    public static string Teardown()
    {
        Steps.Clear();
        _hasCurrent = false;
        if (_hooked)
        {
            if (_runner != null)
            {
                Object.Destroy(_runner.gameObject);
            }

            _hooked = false;
        }

        if (_kb != null && _kb.added)
        {
            InputSystem.RemoveDevice(_kb);
        }

        if (_pad != null && _pad.added)
        {
            InputSystem.RemoveDevice(_pad);
        }

        if (_mouse != null && _mouse.added)
        {
            InputSystem.RemoveDevice(_mouse);
        }

        _kb = null;
        _pad = null;
        _mouse = null;
        if (_behaviorSaved)
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = _savedBehavior;
            InputSystem.settings.updateMode = _savedUpdate;
            _behaviorSaved = false;
        }

        return "torn down";
    }

    /// <summary>토큰 목록(공백 구분)을 큐에 넣는다. 큐가 비는 것은 Pending 으로 확인한다.</summary>
    public static string Seq(string tokens)
    {
        Setup();

        string[] parts = tokens.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            Steps.Enqueue(new Step { Token = parts[i], Hold = HoldSec, Gap = GapSec });
        }

        return "queued " + parts.Length;
    }

    /// <summary>씬 오브젝트(이름 또는 경로, 활성만)의 화면 중심 좌표 "x,y". UI 는 RectTransform 중심, 그 외는 렌더러·콜라이더 중심.</summary>
    public static string ScreenPos(string objName)
    {
        GameObject go = GameObject.Find(objName);
        if (go == null)
        {
            return null;
        }

        RectTransform rt = go.transform as RectTransform;
        Vector2 p;
        if (rt != null)
        {
            Canvas c = go.GetComponentInParent<Canvas>();
            Camera cam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? (c.worldCamera != null ? c.worldCamera : Camera.main) : null;
            p = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
        }
        else
        {
            Renderer r = go.GetComponentInChildren<Renderer>();
            Vector3 w = r != null ? r.bounds.center : go.transform.position;
            p = Camera.main.WorldToScreenPoint(w);
        }

        return p.x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "," + p.y.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>오브젝트를 실제 마우스 클릭(Mouse 상태 이벤트)으로 누른다. 좌표 이동 → 대기 → 클릭 순.</summary>
    public static string Click(string objName)
    {
        string xy = ScreenPos(objName);
        return xy == null ? "not found " + objName : Seq("ms:move:" + xy + " wait:5 ms:click:" + xy) + " @" + xy;
    }

    /// <summary>오브젝트 위로 마우스를 옮긴다(호버).</summary>
    public static string Hover(string objName)
    {
        string xy = ScreenPos(objName);
        return xy == null ? "not found " + objName : Seq("ms:move:" + xy) + " @" + xy;
    }

    /// <summary>화면 좌표 클릭/호버.</summary>
    public static string ClickAt(float x, float y)
    {
        string xy = x.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "," + y.ToString("F1", System.Globalization.CultureInfo.InvariantCulture);
        return Seq("ms:move:" + xy + " wait:5 ms:click:" + xy);
    }

    /// <summary>화면 좌표 아래 EventSystem 이 잡는 UI 목록(위→아래, 진단용).</summary>
    public static string Pick(float x, float y)
    {
        UnityEngine.EventSystems.EventSystem es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null)
        {
            return "no EventSystem";
        }

        List<UnityEngine.EventSystems.RaycastResult> rr = new List<UnityEngine.EventSystems.RaycastResult>();
        es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = new Vector2(x, y) }, rr);
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < rr.Count && i < 6; i++)
        {
            sb.Append(rr[i].gameObject.name).Append(" | ");
        }

        return sb.ToString();
    }

    public static int Pending { get { return Steps.Count + (_hasCurrent ? 1 : 0); } }

    public static string Log()
    {
        string s = LogBuf.ToString();
        LogBuf.Length = 0;
        return s;
    }

    public static bool Trace;

    /// <summary>shot: 토큰이 저장할 Docs/Screenshots 하위 폴더.</summary>
    public static string ShotDir = "pad_1209";

    /// <summary>
    /// 에디터가 비포커스(최소화)면 Input System 이 앱 포커스 없음으로 보고 동적 업데이트로 이벤트를 처리하지 않는다(액션이 안 움직임).
    /// 내부 InputManager 에 포커스를 알려 준다(reflection). 매 프레임 재확인(실제 포커스 이벤트가 되돌릴 수 있다).
    /// </summary>
    private static void ForceFocus()
    {
        object mgr = typeof(InputSystem).GetField("s_Manager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        System.Reflection.FieldInfo has = mgr.GetType().GetField("m_HasFocus", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (!(bool)has.GetValue(mgr))
        {
            mgr.GetType().GetMethod("OnFocusChanged", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(mgr, new object[] { true });
        }
    }
    public static bool Manual;

    private static Runner _runner;

    private static void EnsureRunner()
    {
        if (_runner != null || !Application.isPlaying)
        {
            return;
        }

        GameObject go = new GameObject("VirtualInputRunner");
        go.hideFlags = HideFlags.HideAndDontSave;
        Object.DontDestroyOnLoad(go);
        _runner = go.AddComponent<Runner>();
    }

    /// <summary>게임 플레이어 루프 안에서 Tick 을 부른다(에디터 업데이트가 아니라 게임 프레임에서 입력을 주입).</summary>
    [DefaultExecutionOrder(-32000)]
    private class Runner : MonoBehaviour
    {
        private void Update()
        {
            ForceFocus();
            if (InputSystem.settings.updateMode == InputSettings.UpdateMode.ProcessEventsManually)
            {
                InputSystem.Update();
            }

            if (Trace && _hasCurrent && !_released && _kb != null)
            {
                LogBuf.Append(Time.frameCount).Append(":kbS=").Append(_kb[Key.S].isPressed).Append(" nav=").Append(GameInput.NavDownDown).Append('|');
            }

            Tick();
        }
    }

    private static void Tick()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        float f = Time.realtimeSinceStartup;
        if (_hasCurrent)
        {
            if (!_released && f - _stepStart >= _current.Hold)
            {
                Apply(_current.Token, false);
                _released = true;
            }

            if (f - _stepStart >= _current.Hold + _current.Gap)
            {
                _hasCurrent = false;
            }
            else
            {
                return;
            }
        }

        if (Steps.Count == 0)
        {
            return;
        }

        _current = Steps.Dequeue();
        _hasCurrent = true;
        _stepStart = f;
        _released = false;
        if (_current.Token.StartsWith("wait:"))
        {
            int n;
            int.TryParse(_current.Token.Substring(5), out n);
            _current.Hold = n * 0.02f;
            _current.Gap = 0;
            return;
        }

        int at = _current.Token.IndexOf('@');
        if (at > 0)
        {
            // 토큰@N: N*0.02초 동안 누르고 있는다(스킵 길게 누르기·스틱 이동 등)
            int n2;
            int.TryParse(_current.Token.Substring(at + 1), out n2);
            _current.Hold = n2 * 0.02f;
            _current.Token = _current.Token.Substring(0, at);
        }

        Apply(_current.Token, true);
    }

    private static void Apply(string token, bool down)
    {
        if (token.StartsWith("wait:"))
        {
            return;
        }

        int c = token.IndexOf(':');
        string dev = token.Substring(0, c);
        string name = token.Substring(c + 1);
        if (dev == "shot")
        {
            // shot:이름 -> Docs/Screenshots/pad_1209/이름.png (순서대로 찍히므로 입력 뒤 화면 확인용)
            if (down)
            {
                ScreenCapture.CaptureScreenshot("Docs/Screenshots/" + ShotDir + "/" + name + ".png");
            }

            return;
        }

        if (dev == "kb")
        {
            Key key;
            if (!System.Enum.TryParse(name, true, out key))
            {
                LogBuf.AppendLine("bad key " + name);
                return;
            }

            InputSystem.QueueStateEvent(_kb, down ? new KeyboardState(key) : new KeyboardState());
        }
        else if (dev == "ms")
        {
            // ms:move:x,y  ms:click:x,y(누름→뗌, 화면 픽셀 좌표, 원점 왼쪽 아래)  ms:rclick:x,y
            string[] a = name.Split(':');
            string[] xy = a[1].Split(',');
            Vector2 pos = new Vector2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
            MouseState ms = new MouseState { position = pos };
            if (down && a[0] == "click")
            {
                ms = ms.WithButton(MouseButton.Left, true);
            }
            else if (down && a[0] == "rclick")
            {
                ms = ms.WithButton(MouseButton.Right, true);
            }

            InputSystem.QueueStateEvent(_mouse, ms);
        }
        else if (dev == "pad")
        {
            GamepadState st = new GamepadState();
            if (down)
            {
                switch (name)
                {
                    case "LTrigger": st.leftTrigger = 1f; break;
                    case "RTrigger": st.rightTrigger = 1f; break;
                    case "StickLeft": st.leftStick = new Vector2(-1f, 0f); break;
                    case "StickRight": st.leftStick = new Vector2(1f, 0f); break;
                    case "StickUp": st.leftStick = new Vector2(0f, 1f); break;
                    case "StickDown": st.leftStick = new Vector2(0f, -1f); break;
                    default:
                        // 칩 조합: pad:LeftShoulder+DpadDown 처럼 + 로 여러 버튼 동시 누름
                        foreach (string part in name.Split('+'))
                        {
                            GamepadButton b;
                            if (!System.Enum.TryParse(part, true, out b))
                            {
                                LogBuf.AppendLine("bad button " + part);
                                return;
                            }

                            st.buttons |= 1u << (int)b;
                        }

                        break;
                }
            }

            InputSystem.QueueStateEvent(_pad, st);
        }
    }
}
