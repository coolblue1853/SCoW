namespace SCoW.Core.Rules
{
    /// <summary>사망 판정. 캐릭터 생성 전(최대 HP·SAN 이 0)의 빈 상태는 죽은 것이 아니다 — 에디터에서 Main 을 바로 열면 이 상태다.</summary>
    public static class DeathRules
    {
        public static bool IsDead(int maxHp, int nowHp, int maxSan, int nowSan)
        {
            if (maxHp <= 0 || maxSan <= 0)
            {
                return false;
            }
            return nowHp <= 0 || nowSan <= 0;
        }
    }
}
