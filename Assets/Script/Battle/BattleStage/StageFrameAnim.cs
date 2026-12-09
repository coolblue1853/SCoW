using UnityEngine;

/// <summary>무대 인물 몸 스프라이트 프레임 순환(결손 세트 대기 그림). 히트스톱에도 흐르도록 unscaledTime 을 쓴다.</summary>
public sealed class StageFrameAnim : MonoBehaviour
{
    private const int DefaultFrameMs = 150;

    private SpriteRenderer _sr;
    private Sprite[] _frames;
    private int _frameMs;
    private float _start;

    public void Play(Sprite[] frames, int frameMs)
    {
        _sr = GetComponent<SpriteRenderer>();
        _frames = frames;
        _frameMs = frameMs > 0 ? frameMs : DefaultFrameMs;
        _start = Time.unscaledTime;
        enabled = frames != null && frames.Length > 1;
    }

    private void LateUpdate()
    {
        if (_sr == null || _frames == null || _frames.Length < 2)
        {
            return;
        }
        int i = (int)((Time.unscaledTime - _start) * 1000f / _frameMs) % _frames.Length;
        _sr.sprite = _frames[i];
    }
}
