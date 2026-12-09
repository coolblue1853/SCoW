using System.Collections.Generic;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 수첩 3목록(인물·사건·장소) 공통 스크롤 입력(UX-9). 휠·W/S·방향키·패드 십자키가 모두 같은 한 칸 이동이 된다.
/// 수첩이 맨 위 패널일 때만 반응한다. 매핑 규칙은 순수 C#(ScrollMapping)에 있다.
/// </summary>
public static class NotebookScroll
{
    /// <summary>-1 = 위, +1 = 아래, 0 = 없음.</summary>
    public static int Step()
    {
        if (!UiGate.Stack.IsTop(PanelKind.Intel))
        {
            return 0;
        }
        return ScrollMapping.Resolve(GameInput.NavUpDown, GameInput.NavDownDown, GameInput.ScrollY);
    }

    private static readonly Color MarkColor = new Color(1f, 0.85f, 0.2f, 1f);
    private static readonly List<Button> Items = new List<Button>(8);
    private static int _cursor;
    private static Outline _marked;
    private static Transform _list;
    private static int _refreshUntil;

    /// <summary>
    /// 북마크 목록(list 의 보이는 자식 버튼)이 있으면 키·패드는 위/아래로 커서를 옮기고 확인(E·A)으로 그 북마크를 연다.
    /// 목록 끝을 넘으면 기존 쪽 넘김 값(-1/+1)을 돌려준다. 마우스 사용 중엔 커서를 그리지 않고 클릭 그대로다.
    /// </summary>
    public static int Step(Transform list)
    {
        int step = Step();
        if (list == null || !UiGate.Stack.IsTop(PanelKind.Intel))
        {
            Mark(null); // 다른 패널이 위에 열리면 북마크 표시를 끈다
            return step;
        }
        bool keyed = GameInput.LastDevice != InputDeviceKind.Mouse;
        bool interact = keyed && GameInput.InteractDown;
        // 목록은 입력이 있을 때(와 쪽 넘김 직후 몇 프레임)만 다시 모은다(매 프레임 GetComponent 방지)
        if (_list != list || step != 0 || interact || Time.frameCount <= _refreshUntil)
        {
            Collect(list);
            _list = list;
        }
        if (Items.Count == 0)
        {
            Mark(null);
            return step;
        }
        int pass;
        _cursor = BookmarkCursor.Apply(_cursor, Items.Count, keyed ? step : 0, out pass);
        if (pass != 0)
        {
            _refreshUntil = Time.frameCount + 3;
        }
        if (!keyed)
        {
            Mark(null);
            return step;
        }
        Button cur = Items[BookmarkCursor.Clamp(_cursor, Items.Count)];
        Mark(cur);
        if (interact && cur != null)
        {
            cur.onClick.Invoke();
        }
        return pass;
    }

    private static void Collect(Transform list)
    {
        Items.Clear();
        for (int i = 0; i < list.childCount; i++)
        {
            Button b = list.GetChild(i).GetComponent<Button>();
            if (b != null && b.gameObject.activeInHierarchy && b.interactable)
            {
                Items.Add(b);
            }
        }
    }

    private static void Mark(Button b)
    {
        Outline o = null;
        if (b != null)
        {
            o = b.GetComponent<Outline>();
            if (o == null)
            {
                o = b.gameObject.AddComponent<Outline>();
                o.effectColor = MarkColor;
                o.effectDistance = new Vector2(2f, -2f);
            }
        }
        if (_marked != null && _marked != o)
        {
            _marked.enabled = false;
        }
        if (o != null)
        {
            o.enabled = true;
        }
        _marked = o;
    }
}
