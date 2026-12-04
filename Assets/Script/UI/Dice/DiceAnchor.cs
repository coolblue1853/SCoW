using UnityEngine;

/// <summary>머리 위 주사위가 따라갈 자리(DiceUX.md 2-1). 월드 오브젝트의 렌더러 위쪽 중앙, 없으면 화면 상단 1/3 중앙 폴백.</summary>
public sealed class DiceAnchor
{
    private readonly Transform _world;
    private readonly Renderer _renderer;

    public DiceAnchor(Transform world)
    {
        _world = world;
        _renderer = world != null ? world.GetComponentInChildren<Renderer>() : null;
    }

    public bool HasTarget
    {
        get { return _world != null; }
    }

    /// <summary>대상 머리 위(가로 중심, 세로 렌더러 위끝)의 화면 픽셀 좌표. 대상이 없거나 카메라가 없으면 false.</summary>
    public bool TryResolve(Camera cam, out Vector2 screen)
    {
        screen = Vector2.zero;
        if (_world == null || cam == null)
        {
            return false;
        }
        Vector3 top;
        if (_renderer != null)
        {
            Bounds b = _renderer.bounds;
            top = new Vector3(b.center.x, b.max.y, b.center.z);
        }
        else
        {
            top = _world.position;
        }
        Vector3 p = cam.WorldToScreenPoint(top);
        if (p.z < 0f)
        {
            return false;
        }
        screen = new Vector2(p.x, p.y);
        return true;
    }

    /// <summary>판정을 하는 쪽(파비안) 월드 오브젝트. 못 찾으면 대상 없는 앵커(폴백 위치).</summary>
    public static DiceAnchor ForPlayer()
    {
        GameObject p = GameObject.FindWithTag("Player");
        return new DiceAnchor(p != null && p.activeInHierarchy ? p.transform : null);
    }
}
