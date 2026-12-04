using SCoW.Core.State;
using UnityEngine;

/// <summary>
/// 핵심 단서 지점 위의 "?" 표지(GP-4). 아직 안 한 핵심 판정이 있을 때만 보인다(Core ClueMarkers). 설정 "힌트 표시"를 끄면 숨는다.
/// 임시 그래픽(글자 하나, Docs/GraphicsNeeds.md 기록)이다. 0.5초마다 상태를 다시 읽는다.
/// </summary>
public sealed class ClueMarker : MonoBehaviour
{
    private const float Refresh = 0.5f;
    private string _key;
    private GameObject _mark;
    private float _next;

    /// <summary>objectName 이 핵심 단서 지점이면 target 에 표지를 붙인다.</summary>
    public static ClueMarker Attach(GameObject target, string objectName)
    {
        string[] labels;
        if (target == null || !ClueMarkers.TryGetLabels(objectName, out labels) || target.GetComponent<ClueMarker>() != null)
        {
            return null;
        }
        ClueMarker m = target.AddComponent<ClueMarker>();
        m._key = objectName;
        return m;
    }

    /// <summary>표지가 지금 보이는가(검증용).</summary>
    public bool Visible
    {
        get { return _mark != null && _mark.activeSelf; }
    }

    private void Awake()
    {
        _mark = new GameObject("ClueMark");
        _mark.transform.SetParent(transform, false);
        Collider2D col = GetComponent<Collider2D>();
        float top = col != null ? col.bounds.max.y + 0.8f : transform.position.y + 3f;
        _mark.transform.position = new Vector3(col != null ? col.bounds.center.x : transform.position.x, top, 0f);
        TextMesh tm = _mark.AddComponent<TextMesh>();
        tm.text = "?";
        tm.anchor = TextAnchor.LowerCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = 0.1f;
        tm.color = new Color(1f, 0.78f, 0.2f, 1f);
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null)
        {
            tm.font = f;
        }
        MeshRenderer mr = _mark.GetComponent<MeshRenderer>();
        if (f != null)
        {
            mr.sharedMaterial = f.material;
        }
        mr.sortingOrder = 60;
        _mark.SetActive(false);
    }

    private void OnEnable()
    {
        _next = 0f;
    }

    private void Update()
    {
        if (Time.unscaledTime < _next)
        {
            return;
        }
        _next = Time.unscaledTime + Refresh;
        GameRoot root = GameRoot.Instance;
        bool show = root != null && SettingsService.Current.ShowHints && ClueMarkers.IsPending(root.State, _key);
        if (_mark.activeSelf != show)
        {
            _mark.SetActive(show);
        }
    }
}
