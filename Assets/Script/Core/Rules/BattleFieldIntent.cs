using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>GP-5: 적 의도 사전 결정. 계획은 전투 안에서만 있고 저장하지 않는다.</summary>
    public sealed partial class BattleField
    {
        /// <summary>
        /// 계획이 없는 살아 있는 적에게 다음 행동(종류 + 대상 칸)을 미리 정한다(앞 칸부터, 난수는 DecideEnemy 와 같은 순서·같은 양).
        /// 전투 시작과 매 차례 직전에 부르면, 방금 행동한 적은 곧바로 다음 의도를 갖는다. 아군이 없으면 아무것도 안 한다.
        /// </summary>
        public void PlanIntents(IRng rng)
        {
            if (CountOn(Side.Ally) == 0)
            {
                return;
            }
            for (int i = 0; i < Ranks; i++)
            {
                EnemyUnit e = Enemies[i].Unit as EnemyUnit;
                if (e != null && e.HasTurns && !e.Planned.HasValue)
                {
                    e.Planned = DecideFresh(e, rng);
                }
            }
        }

        /// <summary>적의 계획된 의도(표시용). 계획이 없거나 대상이 없으면 null.</summary>
        public EnemyIntentView? IntentOf(EnemyUnit enemy)
        {
            if (enemy == null || !enemy.Planned.HasValue || enemy.Planned.Value.TargetRank < 0)
            {
                return null;
            }
            return EnemyIntentRules.ViewOf(enemy, enemy.Planned.Value);
        }

        /// <summary>다음 n 차례 중 이 적이 몇 번째에 오는지(0 = 다음). 순서 바 미리보기 밖이면 -1.</summary>
        public int TurnsUntil(IBattleUnit unit, int horizon)
        {
            List<IBattleUnit> next = Preview(horizon);
            for (int i = 0; i < next.Count; i++)
            {
                if (next[i] == unit)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
