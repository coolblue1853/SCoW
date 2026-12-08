using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 UI 승인 아트(12-08, Assets/Sprite/BattleUI) 묶음. Resources 폴더 밖 스프라이트를 이름으로 찾게 해 주는 데이터 에셋이다.
/// 에셋: Assets/Resources/BattleUI/BattleUiSpriteSet.asset (Editor 메뉴 SCoW/Battle UI/Rebuild Sprite Set 이 채운다).
/// 에셋이 없거나 이름이 비면 호출부가 기존 코드 그리기(글자·단색 칩)로 대신한다.
/// </summary>
public sealed class BattleUiSpriteSet : ScriptableObject
{
    public const string ResourcePath = "BattleUI/BattleUiSpriteSet";

    [SerializeField] private Sprite[] _sprites = new Sprite[0];

    private static BattleUiSpriteSet _cached;
    private static bool _tried;
    private Dictionary<string, Sprite> _map;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _cached = null;
        _tried = false;
    }

    /// <summary>세트가 있으면 반환, 없으면 null(폴백).</summary>
    public static BattleUiSpriteSet Instance
    {
        get
        {
            if (!_tried)
            {
                _tried = true;
                _cached = Resources.Load<BattleUiSpriteSet>(ResourcePath);
            }
            return _cached;
        }
    }

    /// <summary>이름(확장자 없는 파일명)으로 스프라이트를 찾는다. 세트·이름이 없으면 null.</summary>
    public static Sprite Find(string name)
    {
        BattleUiSpriteSet set = Instance;
        return set == null ? null : set.Get(name);
    }

    public Sprite Get(string name)
    {
        if (_map == null)
        {
            _map = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            for (int i = 0; i < _sprites.Length; i++)
            {
                if (_sprites[i] != null)
                {
                    _map[_sprites[i].name] = _sprites[i];
                }
            }
        }
        Sprite s;
        return name != null && _map.TryGetValue(name, out s) ? s : null;
    }

#if UNITY_EDITOR
    public void SetSprites(Sprite[] sprites)
    {
        _sprites = sprites;
        _map = null;
    }
#endif
}
