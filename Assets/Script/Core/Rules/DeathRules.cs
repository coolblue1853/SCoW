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

        /// <summary>패배한 전투 뒤 HP. SAN 0 으로 졌고 HP 가 남았으면 그대로 둔다(솔로 SAN 0 처리와 같이 사망 원인이 광기로 남는다). 그 밖의 패배는 HP 0 이하로.</summary>
        public static int HpAfterLoss(int hp, int san)
        {
            if (san <= 0 && hp > 0)
            {
                return hp;
            }
            return hp < 0 ? hp : 0;
        }
    }
}
