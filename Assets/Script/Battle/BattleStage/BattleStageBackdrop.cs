using SCoW.Core.Ui;
using UnityEngine;

/// <summary>
/// 파티 전투 무대 배경 확대(12-09 림버스 뷰). 카메라를 넓히면 원래 배경 스프라이트가 화면을 다 못 덮으므로,
/// 활성 맵 루트(Battle/Map 아래 켜진 자식)를 발 기준선 고정점으로 키운다(배율은 BattleStageLayout 순수 계산, 도트 배율은 정수로 맞춤).
/// 무대가 닫히면 위치·배율을 되돌린다. 배경 그림 자체는 바꾸지 않는다.
/// </summary>
public sealed class BattleStageBackdrop
{
    private readonly Transform _root;
    private readonly Vector3 _pos;
    private readonly Vector3 _scale;

    /// <summary>확대된 배경 바닥(무대 중심 기준 월드 y). 맵을 못 찾으면 상수 BackdropFloorY.</summary>
    public float Bottom { get; private set; }

    /// <summary>적용한 배율(1 = 변화 없음).</summary>
    public float Scale { get; private set; }

    private BattleStageBackdrop(Transform root)
    {
        _root = root;
        if (root != null)
        {
            _pos = root.position;
            _scale = root.localScale;
        }
        Bottom = BattleStageLayout.BackdropFloorY;
        Scale = 1f;
    }

    public static BattleStageBackdrop Begin(Vector2 center, float frameSize, Camera cam)
    {
        Transform root = FindActiveMap();
        BattleStageBackdrop b = new BattleStageBackdrop(root);
        if (root == null)
        {
            return b;
        }
        bool any = false;
        Bounds bounds = new Bounds();
        float worldPerPx = 0f;
        float bestWidth = 0f;
        foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(false))
        {
            if (!r.enabled || r.sprite == null || r.bounds.size.x < 1f)
            {
                continue;
            }
            if (!any)
            {
                bounds = r.bounds;
                any = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
            if (r.bounds.size.x > bestWidth)
            {
                bestWidth = r.bounds.size.x;
                worldPerPx = r.bounds.size.x / r.sprite.rect.width;
            }
        }
        if (!any)
        {
            return b;
        }
        float bottom = bounds.min.y - center.y;
        float k = BattleStageLayout.BackdropMinScale(bottom, bounds.max.y - center.y, bounds.min.x - center.x, bounds.max.x - center.x, frameSize, cam.aspect);
        float screenPx = worldPerPx * cam.pixelHeight / (2f * frameSize);
        k = BattleStageLayout.SnapBackdropScale(k, screenPx);
        b.Apply(center, k);
        b.Bottom = BattleStageLayout.ScaledBackdropBottom(bottom, k);
        return b;
    }

    private static Transform FindActiveMap()
    {
        GameObject map = GameObject.Find("Battle/Map");
        if (map == null)
        {
            return null;
        }
        foreach (Transform t in map.transform)
        {
            if (t.gameObject.activeSelf)
            {
                return t;
            }
        }
        return null;
    }

    private void Apply(Vector2 center, float k)
    {
        if (_root == null || Mathf.Approximately(k, 1f))
        {
            return;
        }
        Scale = k;
        Vector3 anchor = new Vector3(center.x, center.y + BattleStageLayout.BaseFootY, _pos.z);
        Vector3 p = anchor + (_pos - anchor) * k;
        _root.position = new Vector3(p.x, p.y, _pos.z);
        _root.localScale = _scale * k;
    }

    /// <summary>원래 위치·배율로 되돌린다.</summary>
    public void Restore()
    {
        if (_root == null)
        {
            return;
        }
        _root.position = _pos;
        _root.localScale = _scale;
    }
}
