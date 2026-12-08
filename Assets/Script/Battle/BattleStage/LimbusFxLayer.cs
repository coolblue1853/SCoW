using DG.Tweening;
using SCoW.Core.Rules;
using SCoW.Core.Ui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 림버스식 강화 연출의 그리기 층(DX-S5, View). 새 그림 없이 1x1 흰 스프라이트와 기존 인물 스프라이트만 쓴다:
/// 배경 어두움, 접근 속도선(크림·잉크 2색 획), 타격 방사선, 타격 잔상, 대성공 컷인 띠. 값은 Core LimbusFxPlan.
/// 임시 오브젝트는 Clear 가 치우고, 층 뿌리는 무대 뿌리 밑에 있어 무대가 닫히면 같이 사라진다.
/// </summary>
public sealed class LimbusFxLayer
{
    private static readonly Color Cream = new Color(0.93f, 0.89f, 0.78f, 1f);
    private static readonly Color Ink = new Color(0.1f, 0.07f, 0.09f, 1f);
    private static readonly float[] LineY = { 0.3f, 0.9f, 1.5f, 2.1f, 2.7f, 3.3f };
    private static readonly float[] LineLen = { 1.6f, 1.1f, 2.0f, 1.3f, 1.8f, 1.0f };
    private static readonly float[] RayLen = { 1.7f, 1.0f, 2.1f, 1.2f, 1.9f, 1.1f, 2.3f, 1.4f, 1.8f, 1.0f, 2.0f, 1.3f };

    private static Sprite _px;

    private readonly BattleStage _stage;
    private readonly Transform _root;
    private SpriteRenderer _backdrop;
    private Tween _backdropTween;
    private RectTransform _cutBand;

    public LimbusFxLayer(BattleStage stage)
    {
        _stage = stage;
        GameObject go = new GameObject("LimbusFx");
        go.transform.SetParent(stage.Root, false);
        _root = go.transform;
    }

    private static Sprite Px()
    {
        if (_px == null)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            _px = Sprite.Create(t, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
        return _px;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _px = null;
    }

    /// <summary>배경 어두움: 무대 전체를 덮는 어두운 판(배경 위·인물 아래)의 알파를 올리고 내린다.</summary>
    public void Backdrop(bool on)
    {
        if (_backdrop == null)
        {
            GameObject go = new GameObject("Backdrop");
            go.transform.SetParent(_root, false);
            go.transform.position = new Vector3(_stage.Center.x, _stage.Center.y, 0f);
            go.transform.localScale = new Vector3(200f, 100f, 1f);
            _backdrop = go.AddComponent<SpriteRenderer>();
            _backdrop.sprite = Px();
            _backdrop.sortingLayerName = "Background";
            _backdrop.sortingOrder = BattleStageLayout.SortBase - 1;
            _backdrop.color = new Color(0.02f, 0.01f, 0.03f, 0f);
        }
        if (_backdropTween != null)
        {
            _backdropTween.Kill();
        }
        _backdropTween = _backdrop.DOFade(on ? LimbusFxPlan.DimBackdropAlpha : 0f, LimbusFxPlan.DimSeconds).SetLink(_backdrop.gameObject);
    }

    private SpriteRenderer Line(string name, Color c, Vector3 pos, Vector3 scale, float rotZ, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(_root, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
        go.transform.localScale = scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Px();
        sr.sortingLayerName = "Background";
        sr.sortingOrder = order;
        sr.color = c;
        return sr;
    }

    /// <summary>접근 속도선: 공격자 뒤에서 돌진 방향 반대로 늘어선 가로 획. 공격자와 같은 이징으로 같이 달리며 사라진다.</summary>
    public void SpeedLines(Sequence beat, StageActor actor, Vector3 home, Vector3 clash, float dir, float seconds, int count)
    {
        int order = actor.Place.SortOrder - 2;
        for (int i = 0; i < count; i++)
        {
            float len = LineLen[i % LineLen.Length];
            Vector3 start = new Vector3(home.x - dir * (0.4f + len * 0.5f), home.y + LineY[i % LineY.Length], 0f);
            Vector3 end = new Vector3(clash.x - dir * (0.4f + len * 0.5f), start.y, 0f);
            SpriteRenderer sr = Line("Speed", (i & 1) == 0 ? Cream : Ink, start, new Vector3(len, 0.07f, 1f), 0f, order);
            Color c = sr.color;
            c.a = 0.9f;
            sr.color = c;
            beat.Insert(0f, sr.transform.DOMove(end, seconds).SetEase(Ease.OutQuad).SetLink(sr.gameObject));
            beat.Insert(0f, sr.DOFade(0f, seconds).SetLink(sr.gameObject));
        }
    }

    /// <summary>타격 방사선: 한 점에서 퍼지는 거친 획. 짧게 보이고 지운다(히트스톱 동안 유지).</summary>
    public void Burst(Sequence beat, Vector3 center, int rays, float seconds)
    {
        for (int i = 0; i < rays; i++)
        {
            float ang = i * (360f / rays) + (i % 3) * 4f;
            float len = RayLen[i % RayLen.Length];
            Vector3 dirv = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f);
            SpriteRenderer sr = Line("Ray", (i & 1) == 0 ? Cream : Ink, center + dirv * (0.5f + len * 0.5f), new Vector3(len, 0.09f, 1f), ang, 900);
            GameObject g = sr.gameObject;
            beat.InsertCallback(seconds, () =>
            {
                if (g != null)
                {
                    Object.Destroy(g);
                }
            });
        }
    }

    /// <summary>키 포즈 잔상: 돌진 도착 순간의 자세 한 장을 반투명으로 남겨 흐림 1프레임처럼 보이게 한다.</summary>
    public void Afterimage(Sequence beat, StageActor actor, Vector3 clashFoot, float at)
    {
        beat.InsertCallback(at, () => actor.SpawnGhost(_root, clashFoot, LimbusFxPlan.AfterimageAlpha, LimbusFxPlan.AfterimageSeconds, actor.Place.SortOrder - 1));
    }

    /// <summary>대성공 컷인: 인물 상반신을 크림·잉크 2색으로 눌러 신문 사진처럼, 비스듬한 띠로 옆에서 들어왔다 나간다(0.3초).</summary>
    public void CutIn(Sequence beat, StageActor actor, float at)
    {
        Sprite body = actor.BodySprite;
        if (body == null)
        {
            return;
        }
        beat.InsertCallback(at, () => BuildCutIn(actor, body));
    }

    private void BuildCutIn(StageActor actor, Sprite body)
    {
        if (_cutBand == null)
        {
            _cutBand = NewCutBand();
        }
        bool fromLeft = actor.Side == Side.Ally;
        RectTransform band = _cutBand;
        band.gameObject.SetActive(true);
        Image portrait = band.GetChild(0).GetComponent<Image>();
        portrait.sprite = body;
        portrait.color = new Color(0.82f, 0.78f, 0.68f, 1f);
        RectTransform pr = portrait.rectTransform;
        pr.localScale = new Vector3(fromLeft ? 1f : -1f, 1f, 1f);
        float w = band.rect.width;
        float x0 = fromLeft ? -w : w;
        float sec = LimbusFxPlan.CutInSeconds;
        band.DOKill();
        band.anchoredPosition = new Vector2(x0, band.anchoredPosition.y);
        Sequence s = DOTween.Sequence().SetLink(band.gameObject).SetUpdate(true);
        s.Append(band.DOAnchorPosX(0f, sec * 0.33f).SetEase(Ease.OutQuad));
        s.AppendInterval(sec * 0.34f);
        s.Append(band.DOAnchorPosX(-x0, sec * 0.33f).SetEase(Ease.InQuad));
        s.OnComplete(() =>
        {
            if (band != null)
            {
                band.gameObject.SetActive(false);
            }
        });
    }

    private RectTransform NewCutBand()
    {
        GameObject cg = new GameObject("CutInCanvas");
        cg.transform.SetParent(_root, false);
        Canvas cv = cg.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 5;
        CanvasScaler cs = cg.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(320f, 180f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        GameObject bg = new GameObject("Band", typeof(RectTransform));
        bg.transform.SetParent(cg.transform, false);
        RectTransform band = (RectTransform)bg.transform;
        band.anchorMin = new Vector2(0f, 0.5f);
        band.anchorMax = new Vector2(1f, 0.5f);
        band.pivot = new Vector2(0.5f, 0.5f);
        band.sizeDelta = new Vector2(0f, 26f);
        band.anchoredPosition = new Vector2(0f, 44f);
        band.localRotation = Quaternion.Euler(0f, 0f, 3f);
        Image fill = bg.AddComponent<Image>();
        fill.color = Ink;
        fill.raycastTarget = false;
        bg.AddComponent<RectMask2D>();
        GameObject pg = new GameObject("Portrait", typeof(RectTransform));
        pg.transform.SetParent(band, false);
        RectTransform pr = (RectTransform)pg.transform;
        pr.anchorMin = new Vector2(0.5f, 1f);
        pr.anchorMax = new Vector2(0.5f, 1f);
        pr.pivot = new Vector2(0.5f, 1f);
        pr.sizeDelta = new Vector2(180f, 180f);
        pr.anchoredPosition = new Vector2(0f, 19f);
        Image img = pg.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        NewEdge(band, 12.5f);
        NewEdge(band, -12.5f);
        bg.SetActive(false);
        return band;
    }

    private static void NewEdge(RectTransform band, float y)
    {
        GameObject eg = new GameObject("Edge", typeof(RectTransform));
        eg.transform.SetParent(band, false);
        RectTransform er = (RectTransform)eg.transform;
        er.anchorMin = new Vector2(0f, 0.5f);
        er.anchorMax = new Vector2(1f, 0.5f);
        er.sizeDelta = new Vector2(0f, 1f);
        er.anchoredPosition = new Vector2(0f, y);
        Image e = eg.AddComponent<Image>();
        e.color = Cream;
        e.raycastTarget = false;
    }

    /// <summary>임시 오브젝트를 치우고 어두움을 푼다.</summary>
    public void Clear()
    {
        for (int i = _root.childCount - 1; i >= 0; i--)
        {
            Transform t = _root.GetChild(i);
            if (t.name == "Speed" || t.name == "Ray" || t.name == "Ghost")
            {
                Object.Destroy(t.gameObject);
            }
        }
        if (_cutBand != null)
        {
            _cutBand.DOKill();
            _cutBand.gameObject.SetActive(false);
        }
        if (_backdrop != null)
        {
            Backdrop(false);
        }
    }
}
