namespace SCoW.Core.Ui
{
    /// <summary>
    /// 판정 기능 키(martialArtsPoint, MarkmenshipPoint, Swin ...)를 화면 이름으로 바꾼다. 순수 C#.
    /// 이름은 UiTerms 의 Skill_&lt;소문자 키&gt; 항목. 표에 없는 키는 원문 그대로 돌려준다(새 기능이 추가돼도 깨지지 않는다).
    /// "Medicine+20", "Psychotherapy / 2" 같이 영문자 뒤에 붙은 보정 꼬리는 이름만 바꾸고 꼬리는 남긴다.
    /// </summary>
    public static class SkillLabel
    {
        public static string Of(string raw, bool korean)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }
            int n = 0;
            while (n < raw.Length && ((raw[n] >= 'a' && raw[n] <= 'z') || (raw[n] >= 'A' && raw[n] <= 'Z')))
            {
                n++;
            }
            if (n == 0)
            {
                return raw;
            }
            UiTerm term;
            if (!UiTerms.TryFind("Skill_" + raw.Substring(0, n).ToLowerInvariant(), out term))
            {
                return raw;
            }
            return (korean ? term.Ko : term.En) + raw.Substring(n);
        }
    }
}
