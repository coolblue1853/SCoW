using System.Collections.Generic;

namespace SCoW.Core.Rules
{
    public enum Side { Ally, Enemy }

    /// <summary>전투 광기(발작) 종류. 정수 1~4 는 1d4 굴림과 같다.</summary>
    public enum BoutKind { None = 0, Flee = 1, Freeze = 2, Lash = 3, Despair = 4 }

    /// <summary>
    /// 전투 행동. 아군은 앞 7개, 적은 Melee/SanAttack/PoisonAttack.
    /// Item(GP-6b 구현: 소모품)·Special(GP-6b 구현: 동료 특수기)은 BattleCommand.Special 에 종류 이름을 싣는다. Throw·Reload 는 아직 Invalid.
    /// </summary>
    public enum ActionKind { Melee, Ranged, Guard, FirstAid, Calm, Swap, Run, SanAttack, PoisonAttack, Throw, Special, Reload, Item,
        /// <summary>호흡 정리(GP-6, 버티기 하위): 자기 SAN 소량 회복, 판정 없음, 전투당 2회.</summary>
        Breathe }

    public enum BattleOutcome { None, Win, Loss, Fled }

    /// <summary>파비안이 피격당했을 때 고르는 대응(View 가 룰렛을 돌린 뒤 ResolveResponse 로 넘긴다).</summary>
    public enum DefenseChoice { Evasion, Counter }

    public enum BattleEventKind
    {
        Turn, Skip, Hit, Miss, Evade, SanResist, SanLoss, BoutStart, BoutEnd, Down, Countdown, Stable, Fallen,
        EnemyDown, Heal, Calm, Swap, Guard, PoisonApplied, PoisonTick, Broken, RunSuccess, RunFail, Recovering, Died,
        Invalid,
        /// <summary>슬롯 압축으로 칸이 바뀐 유닛(Value = 옛 칸, Rank = 새 칸).</summary>
        Compact,
        /// <summary>Broken 동료가 전투 종료 후 파티를 떠난다(Settle).</summary>
        Departed,
        /// <summary>적의 이성·독 공격 시작(연출 시작점).</summary>
        ActionStart,
        /// <summary>파비안 대응 선택 대기. 이후 ResolveResponse.</summary>
        ResponseNeeded,
        /// <summary>신체 부위 손상(LIMB-1 L3). Value = BattleEvent.LimbValue(부위, 전 단계, 후 단계). 피해 이벤트 바로 뒤에 한 건.</summary>
        Limb,
        /// <summary>Lost 직후 출혈 피해(차례 시작, 대상 = 출혈자, Value = 피해).</summary>
        Bleed,
        /// <summary>조준 성공으로 적 부위 효과가 걸렸다(LIMB-1 L8, Value = (int)EnemyPart, 대상 = 적). Hit 바로 뒤에 한 건.</summary>
        EnemyPart,
        /// <summary>SAN 구간이 바뀌었다(GP-6, 대상 = 그 사람, Value = 새 StressTier).</summary>
        Stress,
        /// <summary>공황 판정에 성공해 결의를 얻었다(다음 행동 보너스 다이스 +1).</summary>
        Resolve,
        /// <summary>호흡 정리로 SAN 회복(Value = 회복량).</summary>
        Breathe,
        /// <summary>약화가 걸렸다(Value = 지속 턴).</summary>
        Weakened,
        /// <summary>상태이상이 풀렸다(Value = StatusKind).</summary>
        StatusEnd,
        /// <summary>아이템·특수기를 썼다(Value = 아이템이면 BattleItemKind, 특수기면 100 + SpecialKind). 대상 = 받는 쪽.</summary>
        ItemUse,
        /// <summary>아이템·특수기 판정 실패(효과 없음, 아이템은 그래도 소모).</summary>
        ItemFail,
        /// <summary>출혈이 멈췄다(신체 손상, 대상 = 파비안).</summary>
        BleedStop,
        /// <summary>아이템·특수기로 SAN 회복(Value = 회복량).</summary>
        SanRecover,
        /// <summary>특수기가 적에게 걸려 다음 차례를 잃는다.</summary>
        Stunned
    }

    /// <summary>BattleEvent 의 부가 설명(문자열 대신).</summary>
    public enum BattleDetail { None, Lash, Despair, Flee, Freeze, FirstAid, Calm, Poison, SanAttack, PoisonAttack, Counter, Limb, Stun }

    /// <summary>
    /// 해결 결과 한 줄(View 재생·골든 로그). Rank/Hp/San 은 대상의 변화 후 값(해당 없으면 -1),
    /// ActorLevel/TargetLevel 은 판정 단계(SuccessLevel 정수, 없으면 -1).
    /// </summary>
    public readonly struct BattleEvent
    {
        public readonly BattleEventKind Kind;
        public readonly string ActorId;
        public readonly string TargetId;
        public readonly int Value;
        public readonly BattleDetail Detail;
        public readonly int ActorLevel;
        public readonly int TargetLevel;
        public readonly int Rank;
        public readonly int Hp;
        public readonly int San;
        /// <summary>d100 대결의 굴림 값(표시용, 없으면 -1). ActorRoll 은 ActorLevel 과 같은 쪽, TargetRoll 은 TargetLevel 쪽. 규칙·난수 순서에는 쓰이지 않는다.</summary>
        public readonly int ActorRoll;
        public readonly int TargetRoll;
        /// <summary>표시용 성공 단계(RollTier 정수, 없으면 -1). ActorTier 는 ActorLevel 쪽, TargetTier 는 TargetLevel 쪽. 규칙·난수·로그 문장에는 쓰이지 않는다.</summary>
        public readonly int ActorTier;
        public readonly int TargetTier;

        public BattleEvent(BattleEventKind kind, string actorId, string targetId, int value = 0, BattleDetail detail = BattleDetail.None,
            int actorLevel = -1, int targetLevel = -1, int rank = -1, int hp = -1, int san = -1, int actorRoll = -1, int targetRoll = -1,
            int actorTier = -1, int targetTier = -1)
        {
            Kind = kind;
            ActorId = actorId;
            TargetId = targetId;
            Value = value;
            Detail = detail;
            ActorLevel = actorLevel;
            TargetLevel = targetLevel;
            Rank = rank;
            Hp = hp;
            San = san;
            ActorRoll = actorRoll;
            TargetRoll = targetRoll;
            ActorTier = actorTier;
            TargetTier = targetTier;
        }

        /// <summary>같은 이벤트에 굴림 값만 채운 복사본.</summary>
        public BattleEvent WithRolls(int actorRoll, int targetRoll)
        {
            return new BattleEvent(Kind, ActorId, TargetId, Value, Detail, ActorLevel, TargetLevel, Rank, Hp, San, actorRoll, targetRoll, ActorTier, TargetTier);
        }

        /// <summary>같은 이벤트에 성공 단계(RollTier 정수)만 채운 복사본.</summary>
        public BattleEvent WithTiers(int actorTier, int targetTier)
        {
            return new BattleEvent(Kind, ActorId, TargetId, Value, Detail, ActorLevel, TargetLevel, Rank, Hp, San, ActorRoll, TargetRoll, actorTier, targetTier);
        }

        /// <summary>Limb 이벤트 Value 인코딩: 부위 | 전 단계 << 8 | 후 단계 << 16.</summary>
        public static int LimbValue(LimbPart part, LimbState before, LimbState after)
        {
            return (int)part | ((int)before << 8) | ((int)after << 16);
        }

        public LimbPart LimbPartOf => (LimbPart)(Value & 0xFF);
        public LimbState LimbBefore => (LimbState)((Value >> 8) & 0xFF);
        public LimbState LimbAfter => (LimbState)((Value >> 16) & 0xFF);

        public override string ToString()
        {
            if (Kind == BattleEventKind.Limb)
            {
                return Kind + " " + ActorId + ">" + TargetId + " " + LimbPartOf + " " + LimbBefore + "->" + LimbAfter + " r" + Rank + " hp" + Hp + " san" + San;
            }
            string levels = ActorLevel >= 0 ? " " + (SuccessLevel)ActorLevel + "/" + (TargetLevel >= 0 ? ((SuccessLevel)TargetLevel).ToString() : "-") : string.Empty;
            return Kind + " " + ActorId + ">" + TargetId + " " + Value + (Detail == BattleDetail.None ? string.Empty : " " + Detail) + levels
                + " r" + Rank + " hp" + Hp + " san" + San;
        }
    }

    /// <summary>
    /// 행동 지시. TargetSide 는 행동 종류로 정해진다(공격류 = 반대편, 그 외 = 자기편). 대상 없는 행동은 자기 칸을 넣는다.
    /// PreRolled 가 있으면 행위자 자신의 판정은 굴리지 않고 이 단계를 쓴다(파비안 룰렛 결과 주입).
    /// </summary>
    public readonly struct BattleCommand
    {
        public readonly IBattleUnit Actor;
        public readonly ActionKind Kind;
        public readonly int TargetRank;
        public readonly Side TargetSide;
        public readonly string Special;
        public readonly SuccessLevel? PreRolled;
        /// <summary>조준(Aimed, LIMB-1 L8): 근접·사격 지시에 붙이면 목표치 1/2 판정으로 이 부위를 노린다. 기본 null = 일반 공격(기존 호출 불변).</summary>
        public readonly EnemyPart? AimPart;

        public BattleCommand(IBattleUnit actor, ActionKind kind, int targetRank, SuccessLevel? preRolled = null, string special = null, EnemyPart? aimPart = null)
        {
            Actor = actor;
            Kind = kind;
            TargetRank = targetRank;
            Special = special;
            PreRolled = preRolled;
            AimPart = aimPart;
            TargetSide = PartyBattleRules.TargetSideOf(actor == null ? Side.Ally : actor.Side, kind);
        }
    }

    /// <summary>파비안·동료·적 공통 행위자(Party.md 4-8절).</summary>
    public interface IBattleUnit
    {
        string Id { get; }
        Side Side { get; }
        int Dex { get; }
        int Hp { get; }
        int San { get; }
        UnitStatus Status { get; }
        /// <summary>자기 차례에 행동할 수 있다(Ready, 살아 있는 적).</summary>
        bool IsActing { get; }
        /// <summary>게이지가 도는가. Ready 와 Downed(카운트다운이 자기 차례 도달로 줄어든다), 살아 있는 적.</summary>
        bool HasTurns { get; }
        float Gauge { get; set; }
        int Rank { get; set; }
    }

    public sealed class BattleSlot
    {
        public readonly Side Side;
        public readonly int Rank;
        public IBattleUnit Unit;

        public BattleSlot(Side side, int rank)
        {
            Side = side;
            Rank = rank;
        }
    }

    /// <summary>EnemyState 를 IBattleUnit 으로 감싼 어댑터. 같은 Def 의 적이 여럿이면 id 로 구분한다.</summary>
    public sealed class EnemyUnit : IBattleUnit
    {
        public readonly EnemyState State;
        private readonly string _id;
        /// <summary>미리 정해 둔 다음 행동(GP-5, BattleField.PlanIntents). null 이면 아직 안 정했다. 전투 안에서만 쓰며 저장하지 않는다.</summary>
        public BattleCommand? Planned;
        /// <summary>특수기에 걸려 다음 차례를 건너뛴다(GP-6b). 전투 안에서만 쓰며 저장하지 않는다.</summary>
        public bool Stunned;

        public EnemyUnit(EnemyState state, string id = null)
        {
            State = state;
            _id = id ?? state.Def.Id;
            Gauge = BattleEngine.GaugeReset;
        }

        public string Id => _id;
        public Side Side => Side.Enemy;
        public int Dex => State.Dex;
        public int Hp => State.NowHp;
        public int San => State.San;
        public UnitStatus Status => State.IsDead ? UnitStatus.Fallen : UnitStatus.Ready;
        public bool IsActing => !State.IsDead;
        public bool HasTurns => !State.IsDead;
        public float Gauge { get; set; }
        public int Rank { get; set; }
    }
}
