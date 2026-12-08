using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;

/// <summary>무대 인물 한 명의 겉모습 재료(스프라이트·배율·좌우 반전·색). 파티 전투 Director 가 기존 전투 오브젝트에서 읽어 넘긴다.</summary>
public struct ActorLook
{
    public Sprite Sprite;
    public Vector3 Scale;
    public bool FlipX;
    public Color Tint;
}

/// <summary>
/// 전투 무대 인물 한 명(DX-S1, View). 몸 스프라이트 + 발밑 타원 그림자. 뿌리 위치 = 발 위치(월드).
/// 알버트·메이브는 아직 스프라이트가 없어 파비안 스프라이트 색 틴트 임시 실루엣(Docs/GraphicsNeeds.md).
/// </summary>
public sealed class StageActor
{
    private static Sprite _shadowSprite;

    public readonly string Id;
    public readonly Side Side;
    public int Rank;
    public bool Gone;
    public readonly Transform Root;

    private readonly SpriteRenderer _body;
    private readonly SpriteRenderer _shadow;
    private readonly Color _tint;
    private StagePlacement _place;
    private bool _dimmed;

    public StageActor(Transform parent, IBattleUnit unit, ActorLook look, Vector2 center)
    {
        Id = unit.Id;
        Side = unit.Side;
        Rank = unit.Rank;
        _tint = look.Tint;
        GameObject go = new GameObject("Stage_" + unit.Id);
        go.transform.SetParent(parent, false);
        Root = go.transform;
        Vector3 scale = look.Scale;
        StagePlacement slot = BattleStageLayout.SlotWorldPos(unit.Side, unit.Rank);
        if (look.Sprite != null)
        {
            Vector3 size = look.Sprite.bounds.size;
            scale *= BattleStageLayout.FitScale(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y), slot.FootY); // 거대한 적(심해인)이 이웃을 가리지 않게
        }
        Root.localScale = scale;
        GameObject b = new GameObject("Body");
        b.transform.SetParent(Root, false);
        _body = b.AddComponent<SpriteRenderer>();
        _body.sprite = look.Sprite;
        _body.flipX = look.FlipX;
        _body.sortingLayerName = "Background";
        float lift = look.Sprite != null ? -look.Sprite.bounds.min.y : 0f;
        b.transform.localPosition = new Vector3(0f, lift, 0f);
        GameObject s = new GameObject("Shadow");
        s.transform.SetParent(Root, false);
        _shadow = s.AddComponent<SpriteRenderer>();
        _shadow.sprite = ShadowSprite();
        _shadow.sortingLayerName = "Background";
        float width = look.Sprite != null ? look.Sprite.bounds.size.x * 0.9f : 2f;
        s.transform.localScale = new Vector3(width, width * 0.28f, 1f);
        SetPlacement(slot, center);
    }

    public StagePlacement Place
    {
        get { return _place; }
    }

    public Vector3 HomeWorld(Vector2 center)
    {
        return new Vector3(center.x + _place.X, center.y + _place.FootY, 0f);
    }

    public Bounds BodyBounds
    {
        get { return _body.bounds; }
    }

    public void SetPlacement(StagePlacement p, Vector2 center)
    {
        _place = p;
        Root.position = HomeWorld(center);
        _body.sortingOrder = p.SortOrder;
        _shadow.sortingOrder = p.SortOrder - 1;
        Paint();
    }

    /// <summary>새 칸 배치로 정렬 순서·밝기만 바꾸고 월드 위치는 그대로 둔다(옮겨 가는 트윈이 이어서 이동시킨다).</summary>
    public void SetPlacementKeepWorld(StagePlacement p)
    {
        _place = p;
        _body.sortingOrder = p.SortOrder;
        _shadow.sortingOrder = p.SortOrder - 1;
        Paint();
    }

    public void SetDimmed(bool dimmed)
    {
        _dimmed = dimmed;
        Paint();
    }

    public void SetAlpha(float a)
    {
        Color c = BaseColor();
        c.a = a;
        _body.color = c;
        Color sc = _shadow.color;
        sc.a = a;
        _shadow.color = sc;
    }

    private Color BaseColor()
    {
        float k = _place.Brightness * (_dimmed ? 0.45f : 1f);
        return new Color(_tint.r * k, _tint.g * k, _tint.b * k, 1f);
    }

    private void Paint()
    {
        _body.color = BaseColor();
    }

    /// <summary>피격 번쩍: 붉게 칠했다가 원래 색으로.</summary>
    public Tween FlashRed(float duration)
    {
        _body.DOKill();
        _body.color = new Color(1f, 0.25f, 0.25f, 1f);
        return _body.DOColor(BaseColor(), duration).SetLink(Root.gameObject);
    }

    public Tween Shake(float duration, float strength)
    {
        return Root.DOShakePosition(duration, new Vector3(strength, 0f, 0f), 25, 90f, false, true).SetLink(Root.gameObject);
    }

    /// <summary>몸을 발 기준으로 degrees 만큼 기울였다가 돌아온다(대결 승자·휘청임). 이동 트윈과 따로 돌도록 회전만 건다.</summary>
    public Tween TiltPulse(float degrees, float seconds)
    {
        Sequence s = DOTween.Sequence().SetLink(Root.gameObject);
        s.Append(Root.DORotate(new Vector3(0f, 0f, degrees), seconds * 0.4f).SetEase(Ease.OutQuad));
        s.Append(Root.DORotate(Vector3.zero, seconds * 0.6f).SetEase(Ease.InOutQuad));
        return s;
    }

    public void ClearTilt()
    {
        Root.rotation = Quaternion.identity;
    }

    private static Sprite ShadowSprite()
    {
        if (_shadowSprite != null)
        {
            return _shadowSprite;
        }
        const int w = 32;
        const int h = 12;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                tex.SetPixel(x, y, dx * dx + dy * dy <= 1f ? new Color(0f, 0f, 0f, 0.55f) : new Color(0f, 0f, 0f, 0f));
            }
        }
        tex.Apply();
        _shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        return _shadowSprite;
    }
}
