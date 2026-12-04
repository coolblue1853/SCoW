using System;
using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    /// <summary>GP-6b: 아이템(돕기 하위)과 동료 특수기의 대상 규칙·해결.</summary>
    public sealed partial class BattleField
    {
        private bool CanAct(IBattleUnit actor, ActionKind kind)
        {
            if (actor == null || !actor.IsActing || actor.Side != Side.Ally)
            {
                return false;
            }
            if (ActionGate != null && !ActionGate(actor, kind))
            {
                return false;
            }
            PartyMember m = actor as PartyMember;
            return !(StressEnabled && m != null && StressRules.BlocksAction(TierOf(m), kind));
        }

        /// <summary>이 아이템을 지금 쓸 수 있는 아군 칸(재고 > 0). 키트·붕대 = 쓰러진 사람·HP 깎인 사람·출혈 중인 파비안, 진통제 = SAN 이 깎인 서 있는 사람.</summary>
        public List<int> ItemTargets(IBattleUnit actor, BattleItemKind kind)
        {
            List<int> result = new List<int>();
            if (Items == null || Items.Get(kind) <= 0 || !CanAct(actor, ActionKind.Item))
            {
                return result;
            }
            for (int i = 0; i < Ranks; i++)
            {
                PartyMember t = Allies[i].Unit as PartyMember;
                if (t != null && ItemHelps(kind, t))
                {
                    result.Add(i);
                }
            }
            return result;
        }

        private bool ItemHelps(BattleItemKind kind, PartyMember t)
        {
            bool standing = t.Status == UnitStatus.Ready || t.Status == UnitStatus.Broken;
            if (BattleItems.HealsSan(kind))
            {
                return standing && t.San < t.MaxSan;
            }
            if (t.Status == UnitStatus.Downed)
            {
                return true;
            }
            bool bleeding = t.IsLeader && Limb != null && Limb.Active && Limb.Bleeding;
            return standing && (t.Hp < t.MaxHp || bleeding);
        }

        /// <summary>이 특수기를 지금 쓸 수 있는 칸(StiffDrink = 아군 칸, 그 외 = 적 칸). 쓸 수 없으면 빈 목록.</summary>
        public List<int> SpecialTargets(IBattleUnit actor, SpecialKind kind)
        {
            List<int> result = new List<int>();
            PartyMember m = actor as PartyMember;
            if (m == null || !BattleSpecials.Has(m.Id, kind) || m.SpecialUses[(int)kind] >= BattleSpecials.MaxUses(kind) || !CanAct(actor, ActionKind.Special))
            {
                return result;
            }
            for (int i = 0; i < Ranks; i++)
            {
                if (BattleSpecials.TargetsEnemy(kind))
                {
                    EnemyUnit e = Enemies[i].Unit as EnemyUnit;
                    if (e != null && !e.State.IsDead && !e.Stunned && BattleSpecials.Affects(kind, e.State.Def))
                    {
                        result.Add(i);
                    }
                }
                else
                {
                    PartyMember t = Allies[i].Unit as PartyMember;
                    if (t != null && (t.Status == UnitStatus.Ready || t.Status == UnitStatus.Broken) && t.San < t.MaxSan)
                    {
                        result.Add(i);
                    }
                }
            }
            return result;
        }

        private List<int> ChoiceTargets(IBattleUnit actor, ActionKind kind, string special)
        {
            if (kind == ActionKind.Item)
            {
                BattleItemKind item;
                return BattleItems.TryParse(special, out item) ? ItemTargets(actor, item) : new List<int>();
            }
            SpecialKind sp;
            return BattleSpecials.TryParse(special, out sp) ? SpecialTargets(actor, sp) : new List<int>();
        }

        private void FillChoiceUnion(PartyMember m, ActionKind kind, List<int> result)
        {
            if (kind == ActionKind.Item)
            {
                for (int i = 0; i < BattleItems.All.Length; i++)
                {
                    if (ItemTargets(m, BattleItems.All[i]).Count > 0)
                    {
                        result.Add(m.Rank);
                        return;
                    }
                }
                return;
            }
            for (int i = 0; i < BattleSpecials.All.Length; i++)
            {
                if (SpecialTargets(m, BattleSpecials.All[i]).Count > 0)
                {
                    result.Add(m.Rank);
                    return;
                }
            }
        }

        private void UseItem(PartyMember a, BattleCommand cmd, IRng rng, List<BattleEvent> ev)
        {
            BattleItemKind kind;
            BattleItems.TryParse(cmd.Special, out kind);
            PartyMember t = (PartyMember)Allies[cmd.TargetRank].Unit;
            if (Items != null)
            {
                Items.Take(kind);
            }
            ev.Add(Make(BattleEventKind.ItemUse, a.Id, t, (int)kind));
            SuccessLevel lv = SuccessLevel.Success;
            if (BattleItems.NeedsRoll(kind))
            {
                lv = Level(cmd.PreRolled, rng, a.GetSkill(SCoW.Core.State.CounterKeys.medicinePoint) + BattleItems.RollBonus, NeighborPenalty(a));
                if (!PartyBattleRules.IsSuccess(lv))
                {
                    ev.Add(Make(BattleEventKind.ItemFail, a.Id, t, 0, BattleDetail.None, (int)lv));
                    return;
                }
            }
            if (BattleItems.HealsSan(kind))
            {
                RecoverSan(a, t, BattleItems.RollAmount(kind, rng), ev);
                return;
            }
            if (t.IsLeader && Limb != null && Limb.Active && Limb.Bleeding)
            {
                Limb.Bleeding = false;
                ev.Add(Make(BattleEventKind.BleedStop, a.Id, t));
            }
            if (t.Status == UnitStatus.Downed)
            {
                t.Status = UnitStatus.Stable;
                t.Hp = PartyBattleRules.StableHp;
                t.DownedCountdown = 0;
                ev.Add(Make(BattleEventKind.Stable, a.Id, t, t.Hp, BattleDetail.FirstAid, (int)lv));
                return;
            }
            if (t.Hp < t.MaxHp)
            {
                int before = t.Hp;
                t.Hp = Math.Min(t.MaxHp, t.Hp + BattleItems.RollAmount(kind, rng));
                ev.Add(Make(BattleEventKind.Heal, a.Id, t, t.Hp - before, BattleDetail.FirstAid, (int)lv));
            }
        }

        private void RecoverSan(PartyMember a, PartyMember t, int amount, List<BattleEvent> ev)
        {
            StressTier before = TierOf(t);
            int gain = Math.Min(amount, t.MaxSan - t.San);
            t.San += gain;
            ev.Add(Make(BattleEventKind.SanRecover, a.Id, t, gain));
            NoteTier(t, before, ev);
        }

        private void UseSpecial(PartyMember a, BattleCommand cmd, IRng rng, List<BattleEvent> ev)
        {
            SpecialKind kind;
            BattleSpecials.TryParse(cmd.Special, out kind);
            a.SpecialUses[(int)kind]++;
            if (!BattleSpecials.TargetsEnemy(kind))
            {
                PartyMember ally = (PartyMember)Allies[cmd.TargetRank].Unit;
                ev.Add(Make(BattleEventKind.ItemUse, a.Id, ally, 100 + (int)kind));
                RecoverSan(a, ally, BattleSpecials.StiffDrinkSan, ev);
                return;
            }
            EnemyUnit t = (EnemyUnit)Enemies[cmd.TargetRank].Unit;
            ev.Add(Make(BattleEventKind.ItemUse, a.Id, t, 100 + (int)kind));
            SuccessLevel pl = Level(cmd.PreRolled, rng, a.GetSkill(BattleSpecials.SkillKey(kind)), NeighborPenalty(a) + StressNet(a));
            SuccessLevel el = PartyBattleRules.RollPlain(rng, kind == SpecialKind.DirtyTrick ? t.State.Evasion : t.State.Intl);
            if (!BattleEngine.ResolveContest(ContestKind.MartialArts, pl, el))
            {
                ev.Add(Make(BattleEventKind.ItemFail, a.Id, t, 0, BattleDetail.None, (int)pl, (int)el));
                return;
            }
            t.Stunned = true;
            ev.Add(Make(BattleEventKind.Stunned, a.Id, t, 0, BattleDetail.Stun, (int)pl, (int)el));
        }
    }
}
