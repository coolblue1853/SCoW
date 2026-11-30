using SCoW.Core.State;
using UnityEngine;

/// <summary>
/// 신체 손상 시계(LIMB-1 L5, View). 게임 시간(timeCount)이 바뀔 때마다(맵 이동·병원 진료·이벤트 어디서든) GameRoot.StateChanged 로
/// 받아 LimbTimeKeeper 가 자연 회복·고착을 1회만 돌리게 한다. 판단은 전부 Core(LimbTimeKeeper·LimbRuntime)에 있고 이 클래스는 통지 전달만 한다.
/// 끔 모드에서는 LimbRuntime 이 아무것도 하지 않는다.
/// </summary>
public sealed class LimbClock : MonoBehaviour
{
    private static LimbClock _instance;
    private readonly LimbTimeKeeper _keeper = new LimbTimeKeeper();

    /// <summary>Tick 을 부른 횟수(검증용). 시계가 없으면 -1.</summary>
    public static int TickCount
    {
        get { return _instance != null ? _instance._keeper.TickCount : -1; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (_instance != null)
        {
            return;
        }
        GameObject go = new GameObject("LimbClock");
        Persist.Keep(go);
        go.AddComponent<LimbClock>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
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
        if (GameRoot.Instance != null)
        {
            _keeper.OnKey(GameRoot.Instance.State, key);
        }
    }
}
