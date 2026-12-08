namespace SCoW.Core.Rules
{
    /// <summary>
    /// 전투 판정(파비안)을 큰 룰렛 창(모달)으로 열지 머리 위 d100 으로 굴릴지 정한다(순수 C#, DiceUX 3A-9b).
    /// 평소는 머리 위 자동 굴림, 모달은 옛 설정(Classic)·패널형 전투(stageView 끔)·광기 발현 중에만.
    /// 난수·규칙은 건드리지 않는다(어느 쪽이든 Rollet 이 같은 순서로 굴린다).
    /// </summary>
    public static class DiceModalPolicy
    {
        /// <param name="classicStyle">설정 DiceStyle=Classic</param>
        /// <param name="stageView">설정 battle.stageView(무대형 전투)</param>
        /// <param name="madness">파비안이 광기 발현 중(SAN 위기 구간 또는 완벽주의 광기)</param>
        public static bool WantsModal(bool classicStyle, bool stageView, bool madness)
        {
            return classicStyle || !stageView || madness;
        }
    }
}
