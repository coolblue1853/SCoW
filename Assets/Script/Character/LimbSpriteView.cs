using SCoW.Core.Rules;
using SCoW.Core.State;
using UnityEngine;

/// <summary>
/// 월드 파비안 결손 스프라이트 세트 교체 View(LIMB-1 L6, LimbLoss.md 5·6절). 전투·초상·대화는 범위 밖.
/// 상태(limb.* 키)가 바뀌거나 자세·방향이 바뀔 때 LimbSpriteTable.ResolveVisual 로 세트를 고르고, 그림 칸(LimbSpriteSets)에 그림이 있으면
/// LateUpdate 에서 Animator 가 쓴 스프라이트를 덮어쓴다(전환 애니 없음, 즉시). 그림이 비면 Animator 의 기존 정상 스프라이트를 그대로 둔다.
/// 끔 모드·정상 상태(Sound)에서는 아무것도 바꾸지 않아 출시판과 같다.
/// 월드엔 달리기 입력이 없어 움직이면 걷기 세트를 요청한다(Q-LIMB-19, 달리기·빠른 걷기 그림은 데이터만).
/// 방향: 월드 파비안은 localScale.x 음수로 좌우 반전한다. 왼쪽을 보면 near(화면 가까운 쪽)가 캐릭터 왼쪽이다(Q-LIMB-16 임시: 오른쪽을 보면 near = 오른쪽).
/// Player 가 Start 에서 붙인다(씬 변경 없음).
/// </summary>
public sealed class LimbSpriteView : MonoBehaviour
{
    private const Gait MovingGait = Gait.Walk;
    private const int DefaultFrameMs = 150;

    private SpriteRenderer _sr;
    private LimbSpriteSets _sets;
    private LimbSet _set;
    private bool _dirty = true;

    private LimbVisual _visual;
    private bool _hasVisual;
    private LimbPose _pose;
    private bool _facingLeft;
    private bool _stateKnown;

    private LimbSpriteSets.Slot _slot;
    private float _slotStart;
    private bool _overriding;
    private string _warned;

    private Color _baseColor = Color.white;
    private bool _tinted;
    private string _marker = string.Empty;

    /// <summary>검증용: 현재 View(월드 파비안이 없으면 null).</summary>
    public static LimbSpriteView Current { get; private set; }

    public bool HasVisual { get { return _hasVisual; } }
    public LimbVisual Visual { get { return _visual; } }
    public LimbPose Pose { get { return _pose; } }
    public bool FacingLeft { get { return _facingLeft; } }
    /// <summary>그림 칸의 그림으로 스프라이트를 덮어쓰는 중인가.</summary>
    public bool Overriding { get { return _overriding; } }
    /// <summary>개발용 표시 문구(그림 칸이 비어 기존 스프라이트로 대신하는 중). 정상·끔·그림 있음이면 빈 문자열.</summary>
    public string Marker { get { return _marker; } }
    /// <summary>세트가 바뀐 횟수(검증용).</summary>
    public int SwitchCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
    }

    /// <summary>검증·교체용으로 그림 칸 에셋을 직접 지정한다.</summary>
    public void SetSets(LimbSpriteSets sets)
    {
        _sets = sets;
        _dirty = true;
    }

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr != null)
        {
            _baseColor = _sr.color;
        }
        _sets = Resources.Load<LimbSpriteSets>(LimbSpriteSets.ResourcePath);
        if (_sets == null)
        {
            _sets = ScriptableObject.CreateInstance<LimbSpriteSets>();
            _sets.FillDefaults();
        }
    }

    private void OnEnable()
    {
        Current = this;
        _dirty = true;
        GameRoot.StateChanged += OnState;
    }

    private void OnDisable()
    {
        GameRoot.StateChanged -= OnState;
        if (Current == this)
        {
            Current = null;
        }
        RestoreColor();
        _overriding = false;
    }

    private void OnState(string key)
    {
        if (key == null || key.StartsWith("limb.", System.StringComparison.Ordinal))
        {
            _dirty = true;
        }
    }

    private void LateUpdate()
    {
        if (_sr == null)
        {
            return;
        }
        LimbPose pose = CurrentPose();
        bool left = transform.localScale.x < 0f;
        if (_dirty || !_stateKnown || pose != _pose || left != _facingLeft)
        {
            _dirty = false;
            _stateKnown = true;
            _pose = pose;
            _facingLeft = left;
            Resolve();
        }
        if (_overriding)
        {
            _sr.sprite = FrameAt(_slot, Time.unscaledTime - _slotStart);
        }
    }

    private static LimbPose CurrentPose()
    {
        if (!UiGate.CanMove)
        {
            return LimbPose.Still;
        }
        return GameInput.MoveX != 0 ? PoseOf(MovingGait) : LimbPose.Idle;
    }

    private static LimbPose PoseOf(Gait g)
    {
        switch (g)
        {
            case Gait.Walk:
                return LimbPose.Walk;
            case Gait.Fast:
                return LimbPose.Fast;
            case Gait.Run:
                return LimbPose.Run;
            default:
                return LimbPose.Idle;
        }
    }

    private static Gait GaitOf(LimbPose p)
    {
        switch (p)
        {
            case LimbPose.Walk:
                return Gait.Walk;
            case LimbPose.Fast:
                return Gait.Fast;
            case LimbPose.Run:
                return Gait.Run;
            default:
                return Gait.Idle;
        }
    }

    private void Resolve()
    {
        GameState state = GameRoot.Instance != null ? GameRoot.Instance.State : null;
        string prev = _hasVisual ? _visual.SetKey : null;
        LimbPose prevPose = _pose;
        _slot = null;
        _overriding = false;
        _hasVisual = false;
        _marker = string.Empty;
        if (LimbRuntime.IsOn(state))
        {
            _set = LimbStore.Load(state);
            Gait requested = _pose == LimbPose.Still ? Gait.Idle : GaitOf(_pose);
            _visual = LimbSpriteTable.ResolveVisual(_set, requested, _facingLeft);
            _hasVisual = true;
            if (_visual.SetKey != "Sound")
            {
                PickSlot();
            }
            WarnIfUncovered();
        }
        if (prev != (_hasVisual ? _visual.SetKey : null) || prevPose != _pose)
        {
            SwitchCount++;
        }
        ApplyMarker();
    }

    private void PickSlot()
    {
        // 정지(대화·조작 불가)는 Still 칸, 그 외는 ResolveVisual 이 고른 걸음(세트에 없는 걸음은 이미 내려가 있다).
        LimbPose slotPose = _pose == LimbPose.Still ? LimbPose.Still : PoseOf(_visual.Gait);
        LimbSpriteSets.Slot slot = _sets != null ? _sets.Find(_visual.SetKey, slotPose) : null;
        if (LimbSpriteSets.HasArt(slot))
        {
            _slot = slot;
            _slotStart = Time.unscaledTime;
            _overriding = true;
        }
        else
        {
            _marker = _visual.SetKey + "/" + slotPose + (_facingLeft ? " L" : " R");
        }
    }

    private void WarnIfUncovered()
    {
        if (!_hasVisual || _visual.Exact || _visual.Uncovered <= 0)
        {
            return;
        }
        string key = _visual.SetKey + ":" + _visual.Uncovered;
        if (_warned == key)
        {
            return;
        }
        _warned = key;
        Debug.LogWarning("[LimbSpriteView] 가려지지 않은 결손 " + _visual.Uncovered + "곳: 대체 세트 " + _visual.SetKey + " (그림 요청 GraphicsNeeds.md)");
    }

    private static Sprite FrameAt(LimbSpriteSets.Slot slot, float seconds)
    {
        Sprite[] frames = slot.frames;
        if (frames.Length == 1)
        {
            return frames[0];
        }
        float ms = slot.frameMs > 0 ? slot.frameMs : DefaultFrameMs;
        int i = (int)(seconds * 1000f / ms) % frames.Length;
        return frames[i];
    }

    // 개발용 표시: 결손 세트인데 그림 칸이 비어 기존 스프라이트로 대신할 때 색 틴트 + 화면 라벨. 출시 빌드에는 없다.
    private void ApplyMarker()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (_marker.Length > 0)
        {
            if (!_tinted)
            {
                _baseColor = _sr.color;
            }
            _tinted = true;
            _sr.color = new Color(1f, 0.55f, 0.55f, _baseColor.a);
            return;
        }
#endif
        RestoreColor();
    }

    private void RestoreColor()
    {
        if (_tinted && _sr != null)
        {
            _sr.color = _baseColor;
        }
        _tinted = false;
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void OnGUI()
    {
        if (_marker.Length == 0 || Camera.main == null)
        {
            return;
        }
        Vector3 p = Camera.main.WorldToScreenPoint(transform.position);
        GUI.Label(new Rect(p.x - 80f, Screen.height - p.y - 150f, 200f, 24f), "[LIMB] " + _marker);
    }
#endif
}
