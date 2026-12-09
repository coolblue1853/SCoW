using SCoW.Core.Ui;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class IntelManager : MonoBehaviour
{
    public GameObject intelUI;
    public GameObject characterButton;
    public GameObject eventButton;
    public GameObject placeButton;
    public GameObject characterWindow;
    public GameObject eventWindow;
    public GameObject placeWindow;
    public GameObject uiObject;
    public GameObject intelWindow;
    public GameObject floatingTextObject;
    public GameObject floatingPlace;
    public GameObject floatingPlace2;
    public GameObject eventWindowOn;
    public GameObject characterWindowOn;
    public GameObject placeWindowOn;
    public void AddIntelFloating( string Category, string detail)
    {
        if (Category == "Character")
        {
            if(floatingPlace.transform.childCount == 0)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#1A6800>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
            else if(floatingPlace.transform.childCount == 1)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace2.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#1A6800>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace2.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }

        }
        if (Category == "Event")
        {
            if (floatingPlace.transform.childCount == 0)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#B30000>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
            else if (floatingPlace.transform.childCount == 1)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace2.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#B30000>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace2.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
        }
        if (Category == "Place")
        {
            if (floatingPlace.transform.childCount == 0)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#0026A9>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
            else if (floatingPlace.transform.childCount == 1)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace2.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "<color=#0026A9>(" + detail + ")</color> Acquisition".ToString();
                clone.transform.SetParent(floatingPlace2.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
        }
        if (Category == "Item")
        {
            if (floatingPlace.transform.childCount == 0)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "(" + detail + ")".ToString();
                clone.transform.SetParent(floatingPlace.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
            else if (floatingPlace.transform.childCount == 1)
            {
                var clone = Instantiate(floatingTextObject, floatingPlace2.transform.position, Quaternion.Euler(Vector3.zero));
                clone.GetComponent<IntelFloating>().text.text = "(" + detail + ")".ToString();
                clone.transform.SetParent(floatingPlace2.transform);
                clone.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            }
        }
    }

    public void OpenCharacter()
    {
        IntelTodoTab.Hide(this, false);
        SoundManager.Instance.ClickSoundPlay();
        characterWindowOn.SetActive(true);
        eventWindowOn.SetActive(false);
        placeWindowOn.SetActive(false);

        characterWindow.SetActive(true);
        eventWindow.SetActive(false);
        placeWindow.SetActive(false);
    }

    public void OpenEvent()
    {
        IntelTodoTab.Hide(this, false);
        SoundManager.Instance.ClickSoundPlay();
        characterWindowOn.SetActive(false);
        eventWindowOn.SetActive(true);
        placeWindowOn.SetActive(false);

        characterWindow.SetActive(false);
        eventWindow.SetActive(true);
        placeWindow.SetActive(false);
    }
    public void OpenPlace()
    {
        IntelTodoTab.Hide(this, false);
        SoundManager.Instance.ClickSoundPlay();
        characterWindowOn.SetActive(false);        
        eventWindowOn.SetActive(false);
        placeWindowOn.SetActive(true);

        characterWindow.SetActive(false);
        eventWindow.SetActive(false);
        placeWindow.SetActive(true);
    }
    public void OpenSetting()
    {
        if (UiGate.CanOpen(PanelKind.Intel))
        {
            SoundManager.Instance.PaperClipPlay();
            UiGate.Push(PanelKind.Intel, CloseSetting);
            HintBar.Push(this, IntelHints);
            intelUI.SetActive(true);
            IntelTodoTab.Ensure(this);
            IntelBodyTab.Ensure(this);
            IntelLogTab.Ensure(this);
            KeywordToast.OnIntelOpened();
        }
    }
    private static readonly SCoW.Core.Ui.Hint[] IntelHints =
    {
        new SCoW.Core.Ui.Hint(SCoW.Core.Ui.HintAction.Scroll, "Select"),
        new SCoW.Core.Ui.Hint(SCoW.Core.Ui.HintAction.Interact, "Open"),
        new SCoW.Core.Ui.Hint(SCoW.Core.Ui.HintAction.Adjust, "Page"),
        new SCoW.Core.Ui.Hint(SCoW.Core.Ui.HintAction.Swap, "Tab"),
        new SCoW.Core.Ui.Hint(SCoW.Core.Ui.HintAction.Cancel, "Close"),
    };

    public void CloseSetting()
    {
        UiGate.Remove(PanelKind.Intel);
        HintBar.Remove(this);
        IntelTodoTab.Hide(this, true);
        intelUI.SetActive(false);
        IntelKeywordUseButton.Hide();
        KeywordPicker.OnIntelClosed();
    }

    private int _fromPickerFrame = -1;

    /// <summary>K6: 키워드 제시 창 위로 수첩을 연다(스택: 제시 창 → 수첩). 열었으면 true.</summary>
    public bool OpenFromPicker(SCoW.Core.Keyword.KeywordCategory category)
    {
        if (intelUI.activeSelf || !UiGate.Stack.IsTop(PanelKind.Keyword))
        {
            return false;
        }
        SoundManager.Instance.PaperClipPlay();
        UiGate.Push(PanelKind.Intel, CloseSetting);
        HintBar.Push(this, IntelHints);
        intelUI.SetActive(true);
        IntelTodoTab.Ensure(this);
        IntelBodyTab.Ensure(this);
        IntelLogTab.Ensure(this);
        _fromPickerFrame = Time.frameCount;
        switch (category)
        {
            case SCoW.Core.Keyword.KeywordCategory.Character:
                OpenCharacter();
                break;
            case SCoW.Core.Keyword.KeywordCategory.Place:
                OpenPlace();
                break;
            default:
                OpenEvent();
                break;
        }
        KeywordToast.OnIntelOpened();
        IntelKeywordUseButton.Show(UseForQuestion);
        return true;
    }

    /// <summary>K6: 지금 펼친 수첩 페이지의 상위 키워드를 제시 창에서 선택 상태로 두고 수첩을 닫는다.</summary>
    public void UseForQuestion()
    {
        if (!intelUI.activeSelf || !KeywordPicker.HiddenForIntel)
        {
            return;
        }
        string upper = null;
        Transform[] all = intelUI.GetComponentsInChildren<Transform>(false);
        for (int i = 0; i < all.Length && upper == null; i++)
        {
            SCoW.Core.Keyword.IntelUpperMap.TryGetUpper(all[i].name, out upper);
        }
        if (upper == null)
        {
            return; // 펼친 페이지가 없거나 키워드 없는 페이지: 수첩을 그대로 둔다
        }
        CloseSetting();
        KeywordPicker.FocusUpper(upper);
    }
    // Update is called once per frame
    void Update()
    {
        if (intelUI.activeSelf == true && GameInput.OpenIntelDown && UiGate.Stack.IsTop(PanelKind.Intel) && Time.frameCount != _fromPickerFrame)
        {
            CloseSetting();
        }
        else if (intelUI.activeSelf == true && KeywordPicker.HiddenForIntel && GameInput.PresentDown && Time.frameCount != _fromPickerFrame)
        {
            UseForQuestion();
        }
        else if (intelUI.activeSelf && (GameInput.SwapLeftDown || GameInput.SwapRightDown) && UiGate.Stack.IsTop(PanelKind.Intel))
        {
            CycleTab(GameInput.SwapRightDown ? 1 : -1); // Q·LB 이전 탭, R·RB 다음 탭
        }
        else if (intelUI.activeSelf && GameInput.TodoTabDown && UiGate.Stack.IsTop(PanelKind.Intel))
        {
            IntelBodyTab.Cycle(this); // 할 일 -> 몸(신체 손상 켜짐일 때) -> 닫기
        }
        else if (GameInput.OpenIntelDown && intelUI.activeSelf == false && !IsPresentKeyDown() && !PartyBattleDirector.Running) // 파티 전투 중 1 키는 행동 선택(수첩 열기와 같은 키)
        {
            OpenSetting();
        }
        if (intelUI.activeSelf && IntelBodyTab.IsOpen && UiGate.Stack.IsTop(PanelKind.Intel))
        {
            IntelBodyTab.Poll(); // L5: 몸 탭 응급처치 커서·확인
        }
        if (intelUI.activeSelf && IntelLogTab.IsOpen && UiGate.Stack.IsTop(PanelKind.Intel))
        {
            IntelLogTab.Poll(); // GP-4: 기록 탭 스크롤
        }
    }

    private const int TabCount = 6; // 0 인물 · 1 사건 · 2 장소 · 3 할 일 · 4 몸(신체 손상 켜짐일 때만) · 5 기록

    private int CurrentTab()
    {
        if (IntelLogTab.IsOpen)
        {
            return 5;
        }
        if (IntelBodyTab.IsOpen)
        {
            return 4;
        }
        if (IntelTodoTab.IsOpen)
        {
            return 3;
        }
        return eventWindow.activeSelf ? 1 : (placeWindow.activeSelf ? 2 : 0);
    }

    /// <summary>수첩 탭 순환(Q-PT2): 인물 -> 사건 -> 장소 -> 할 일 -> 몸 -> 기록 -> 인물. 못 여는 탭(몸 꺼짐)은 건너뛴다.</summary>
    public void CycleTab(int dir)
    {
        int tab = CurrentTab();
        for (int i = 0; i < TabCount; i++)
        {
            tab = (tab + dir + TabCount) % TabCount;
            if (tab == 4 && !IntelBodyTab.Available)
            {
                continue;
            }
            break;
        }
        if (tab < 3)
        {
            IntelBodyTab.Hide();
            IntelLogTab.Hide();
        }
        switch (tab)
        {
            case 0:
                OpenCharacter();
                break;
            case 1:
                OpenEvent();
                break;
            case 2:
                OpenPlace();
                break;
            case 3:
                IntelBodyTab.Hide();
                IntelLogTab.Hide();
                if (!IntelTodoTab.IsOpen)
                {
                    IntelTodoTab.Show(this);
                }
                break;
            case 4:
                IntelBodyTab.Show(this);
                break;
            default:
                IntelLogTab.Show(this);
                break;
        }
    }

    // K5: 패드 Y 는 OpenIntel 과 Present 가 같은 버튼이다. 키워드 제시가 가능한 선택 행에서는 Present 가 우선이다.
    private static bool IsPresentKeyDown()
    {
        End_Look_Judge row = End_Look_Judge.Instance;
        return GameInput.PresentDown && row != null && row.CanPresentKeyword;
    }

    private static IntelManager instance = null;
    void Awake()
    {
        if (null == instance)
        {
            instance = this; // P15c: Main 씬 비루트 오브젝트라 DDOL 이 원래 효과가 없어 Persist.Keep 호출 제거(동작 불변)
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    //게임 매니저 인스턴스에 접근할 수 있는 프로퍼티. static이므로 다른 클래스에서 맘껏 호출할 수 있다.
    public static IntelManager Instance
    {
        get
        {
            if (null == instance)
            {
                return null;
            }
            return instance;
        }
    }
}
