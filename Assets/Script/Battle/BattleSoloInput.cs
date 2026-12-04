using System.Collections.Generic;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 솔로 전투(옛 룰렛 전투 UI) 키보드·패드 입력(입력 3경로, Q-PT1). 마우스 경로는 건드리지 않는다.
/// 메뉴: 열린 패널의 첫 버튼을 EventSystem 선택으로 올려 방향키/WASD/D패드/스틱 이동·Enter/Space/A 확인을 uGUI 가 처리한다. 뒤로가기는 Esc/B.
/// 적 선택: 좌우(A D 화살표 D패드 스틱)로 대상 이동, Enter/Space/E/A 확인, Esc/B 취소. 고른 적만 밝게 남고 나머지는 흐려진다(EnemySelectButton).
/// Q-GP-6(1인 파티 View 통합) 전까지의 최소 보강이다.
/// </summary>
[DefaultExecutionOrder(-50)]
public sealed class BattleSoloInput : MonoBehaviour
{
    private const string PreferredName = "Attack";
    private const string AimPartsName = "AimParts";

    /// <summary>키보드·패드로 적을 고르는 중이면 true. EnemySelectButton 이 마우스 레이캐스트로 선택을 덮어쓰지 않게 한다.</summary>
    public static bool KeyTargeting { get; private set; }

    private BattleManager _bm;
    private readonly List<string> _ids = new List<string>(5);
    private int _cursor;
    private bool _inSelect;
    private int _selectFrame = -1;
    private float _prevMoveX;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        KeyTargeting = false;
    }

    private void Awake()
    {
        _bm = GetComponent<BattleManager>();
    }

    private void Update()
    {
        if (_bm == null || !_bm.startBattle || UiGate.Stack.Any)
        {
            KeyTargeting = false;
            _inSelect = false;
            return;
        }
        float mx = GameInput.MoveX;
        int edge = mx != 0f && mx != _prevMoveX ? (mx > 0f ? 1 : -1) : 0;
        _prevMoveX = mx;
        if (_bm.battleState == BattlePhase.SelectEnemy)
        {
            UpdateTarget(edge);
            return;
        }
        KeyTargeting = false;
        _inSelect = false;
        if (_bm.battleState == BattlePhase.PlayerChoice || _bm.battleState == BattlePhase.PlayerAttack || _bm.battleState == BattlePhase.EnemyAttack)
        {
            UpdateMenus();
        }
    }

    private void UpdateTarget(int edge)
    {
        if (!_inSelect)
        {
            _inSelect = true;
            _selectFrame = Time.frameCount;
            _cursor = 0;
            KeyTargeting = GameInput.LastDevice != InputDeviceKind.Mouse;
        }
        if (Time.frameCount <= _selectFrame)
        {
            return; // 메뉴를 확인한 같은 입력이 대상까지 확정하지 않게 한 프레임 쉰다
        }
        _bm.CollectSelectableEnemies(_ids);
        if (GameInput.CancelDown)
        {
            _bm.onPointerEnemy = "";
            KeyTargeting = false;
            UiGate.ConsumeCancel(); // 같은 키(Esc)로 설정창이 열리지 않게
            _bm.BackMA();
            return;
        }
        if (_ids.Count == 0)
        {
            return;
        }
        int step = edge + (GameInput.NavDownDown ? 1 : 0) - (GameInput.NavUpDown ? 1 : 0);
        if (step != 0)
        {
            int at = _ids.IndexOf(_bm.onPointerEnemy);
            if (!KeyTargeting && at >= 0)
            {
                _cursor = at;
            }
            else if (!KeyTargeting)
            {
                _cursor = step > 0 ? -1 : 0; // 첫 입력은 끝에서 시작: 오른쪽이면 첫 적, 왼쪽이면 마지막 적
            }
            KeyTargeting = true;
            _cursor = ((_cursor + step) % _ids.Count + _ids.Count) % _ids.Count;
        }
        else if (GameInput.LastDevice == InputDeviceKind.Mouse)
        {
            KeyTargeting = false;
        }
        if (!KeyTargeting)
        {
            return;
        }
        if (_cursor >= _ids.Count)
        {
            _cursor = _ids.Count - 1;
        }
        _bm.onPointerEnemy = _ids[_cursor];
        if (GameInput.ConfirmDown)
        {
            string id = _ids[_cursor];
            KeyTargeting = false;
            _bm.SetEnemy(id);
        }
    }

    private void UpdateMenus()
    {
        Transform actionParent = _bm.playerActionUi != null ? _bm.playerActionUi.transform.parent : null;
        Transform parts = actionParent != null ? actionParent.Find(AimPartsName) : null;
        GameObject panel = null;
        System.Action back = null;
        if (Open(_bm.runAwayObject))
        {
            panel = _bm.runAwayObject; // 도주 확인(Yes/No)
            back = _bm.RunNo;
        }
        else if (_bm.battleState == BattlePhase.EnemyAttack)
        {
            if (Open(_bm.playerChoiceUi))
            {
                panel = _bm.playerChoiceUi; // 적 공격 대응: 회피/반격
            }
        }
        else if (parts != null && parts.gameObject.activeInHierarchy)
        {
            panel = parts.gameObject;
            back = _bm.PlayerBackAction;
        }
        else if (Open(_bm.playerReloadCheckUi))
        {
            panel = _bm.playerReloadCheckUi;
            back = _bm.ReloadClose;
        }
        else if (Open(_bm.playerReloadItemUI))
        {
            panel = _bm.playerReloadItemUI;
            back = _bm.PlayerBackReload;
        }
        else if (Open(_bm.playerSwordsUi))
        {
            panel = _bm.playerSwordsUi;
            back = _bm.PlayerBackSwords;
        }
        else if (Open(_bm.playerMarkmenUi))
        {
            panel = _bm.playerMarkmenUi;
            back = _bm.PlayerBackMarkmenship;
        }
        else if (Open(_bm.playerDeftnessUi))
        {
            panel = _bm.playerDeftnessUi;
            back = _bm.PlayerBackDeftness;
        }
        else if (Open(_bm.playerAttackUi))
        {
            panel = _bm.playerAttackUi;
            back = _bm.PlayerBackAction;
        }
        else if (Open(_bm.playerActionUi))
        {
            panel = _bm.playerActionUi;
        }
        if (panel == null)
        {
            return;
        }
        EnsureSelection(panel);
        if (back != null && GameInput.CancelDown && !UiGate.CancelConsumedThisFrame)
        {
            UiGate.ConsumeCancel();
            back();
        }
    }

    private static bool Open(GameObject go)
    {
        return go != null && go.activeInHierarchy;
    }

    /// <summary>패널 안에 선택이 없으면 첫 누를 수 있는 버튼을 고른다. 이미 패널 안에 선택이 있으면 건드리지 않는다.</summary>
    private static void EnsureSelection(GameObject panel)
    {
        EventSystem es = EventSystem.current;
        if (es == null)
        {
            return;
        }
        GameObject cur = es.currentSelectedGameObject;
        if (cur != null && cur.activeInHierarchy && cur.transform.IsChildOf(panel.transform))
        {
            Selectable s = cur.GetComponent<Selectable>();
            if (s != null && s.IsInteractable())
            {
                return;
            }
        }
        Selectable[] all = panel.GetComponentsInChildren<Selectable>(false);
        Selectable first = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (!all[i].IsInteractable() || all[i].navigation.mode == Navigation.Mode.None)
            {
                continue;
            }
            if (all[i].name == PreferredName)
            {
                first = all[i]; // 행동 메뉴는 도주(Run)가 아니라 공격(Attack)에서 시작한다
                break;
            }
            if (first == null)
            {
                first = all[i];
            }
        }
        if (first != null)
        {
            es.SetSelectedGameObject(first.gameObject);
        }
    }
}
