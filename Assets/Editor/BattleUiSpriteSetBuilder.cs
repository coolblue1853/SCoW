using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 전투 UI·주사위 승인 아트 임포트 설정(Sprite, Point, 압축 없음)과 BattleUiSpriteSet 에셋 채우기. 다시 돌려도 같은 결과(멱등).
/// </summary>
public static class BattleUiSpriteSetBuilder
{
    private const string UiDir = "Assets/Sprite/BattleUI";
    private const string DiceDir = "Assets/Resources/Dice";
    private const string SetPath = "Assets/Resources/BattleUI/BattleUiSpriteSet.asset";

    [MenuItem("SCoW/Battle UI/Rebuild Sprite Set")]
    public static void Rebuild()
    {
        Configure(UiDir);
        Configure(DiceDir);
        Directory.CreateDirectory("Assets/Resources/BattleUI");
        BattleUiSpriteSet set = AssetDatabase.LoadAssetAtPath<BattleUiSpriteSet>(SetPath);
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<BattleUiSpriteSet>();
            AssetDatabase.CreateAsset(set, SetPath);
        }
        List<Sprite> list = new List<Sprite>();
        string[] prefixes = { "action_", "intent_", "status_", "turn_chip_", "dmg_" };
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { UiDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(p);
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (n.StartsWith(prefixes[i]))
                {
                    list.Add(AssetDatabase.LoadAssetAtPath<Sprite>(p));
                    break;
                }
            }
        }
        list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        set.SetSprites(list.ToArray());
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
        Debug.Log("BattleUiSpriteSet: " + list.Count + " sprites");
    }

    private static void Configure(string dir)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string n = Path.GetFileNameWithoutExtension(p);
            if (dir == UiDir && !(n.StartsWith("action_") || n.StartsWith("intent_") || n.StartsWith("status_") || n.StartsWith("turn_chip_") || n.StartsWith("dmg_")))
            {
                continue; // 기존 Battle UI 배경 이미지는 건드리지 않는다
            }
            TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null)
            {
                continue;
            }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 16f;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
    }
}
