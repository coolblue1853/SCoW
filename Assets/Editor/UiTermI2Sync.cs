using I2.Loc;
using SCoW.Core.Ui;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Core UiTermTable 의 키를 I2 용어(Assets/Resources/I2Languages.asset)에 추가한다(I2 API, YAML 직접 쓰기 아님).
/// 추가만 한다: 이미 있는 용어와 그 번역은 건드리지 않는다. 영어 값은 옛 하드코딩 문구, 한국어 값은 표의 Ko.
/// 메뉴 SCoW/I2/Sync UiTerms. 같은 메서드가 검증(누락 개수)도 돌려준다.
/// </summary>
public static class UiTermI2Sync
{
    private const string AssetName = "I2Languages";

    [MenuItem("SCoW/I2/Sync UiTerms")]
    public static void Sync()
    {
        Debug.Log(Run());
    }

    /// <summary>추가·누락 결과 한 줄. 프로브에서도 호출한다.</summary>
    public static string Run()
    {
        LanguageSourceAsset asset = Resources.Load<LanguageSourceAsset>(AssetName);
        if (asset == null)
        {
            return "UiTermI2Sync: " + AssetName + " 없음";
        }
        LanguageSourceData src = asset.SourceData;
        int en = src.GetLanguageIndex("English", false, false);
        int ko = src.GetLanguageIndex("Korean", false, false);
        if (en < 0 || ko < 0)
        {
            return "UiTermI2Sync: English/Korean 언어 없음";
        }
        int added = 0;
        int existed = 0;
        UiTerm[] all = UiTermTable.All;
        for (int i = 0; i < all.Length; i++)
        {
            if (src.GetTermData(all[i].Key) != null)
            {
                existed++;
                continue;
            }
            TermData t = src.AddTerm(all[i].Key, eTermType.Text, false);
            t.SetTranslation(en, all[i].En);
            t.SetTranslation(ko, all[i].Ko);
            added++;
        }
        // 에셋 자체를 더럽혀야 디스크에 쓴다(SourceData 만 표시하면 저장 안 됨). 이미 메모리에 있는 경우도 저장되게 항상 호출.
        src.Editor_SetDirty();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        int missing = 0;
        for (int i = 0; i < all.Length; i++)
        {
            TermData t = src.GetTermData(all[i].Key);
            if (t == null || t.GetTranslation(en) != all[i].En)
            {
                missing++;
            }
        }
        return "UiTermI2Sync: 표 " + all.Length + " 추가 " + added + " 기존 " + existed + " 불일치/누락 " + missing;
    }
}
