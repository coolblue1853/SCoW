using I2.Loc;
using SCoW.Core.Ui;
using UnityEngine;

/// <summary>
/// Core UiTerms 의 조회 훅을 꽂는다(I2 정리). 화면 언어는 현행 규칙 그대로:
/// 옛 Text 화면은 SaveText.IsKorean, TMP 화면은 ObjectiveBoard.Pick(TMP 글꼴이 한글을 그릴 때만 한글).
/// 값은 I2 용어(같은 키)에서 그 언어로 읽고, I2 에 없거나 비어 있으면 Core 표의 값으로 폴백한다.
/// </summary>
public static class UiTermResolver
{
    private const string English = "English";
    private const string Korean = "Korean";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Install()
    {
        UiTerms.Resolver = Resolve;
    }

    /// <summary>에디터 도구에서 훅을 다시 꽂을 때 쓴다.</summary>
    public static void Reinstall()
    {
        Install();
    }

    private static string Resolve(UiTerm t, bool legacy)
    {
        bool ko = legacy ? SaveText.IsKorean : ObjectiveBoard.Pick("k", "e") == "k";
        string fallback = ko && !string.IsNullOrEmpty(t.Ko) ? t.Ko : t.En;
        string s = LocalizationManager.GetTranslation(t.Key, false, 0, true, false, null, ko ? Korean : English);
        return string.IsNullOrEmpty(s) ? fallback : s;
    }
}
