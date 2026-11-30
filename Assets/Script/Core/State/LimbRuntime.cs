using SCoW.Core.Rules;

namespace SCoW.Core.State
{
    /// <summary>
    /// 신체 손상 엔진(LimbRules)을 게임 상태에 연결하는 단일 어댑터(LimbLoss.md 6절 연결점).
    /// 모드가 끔(구세이브 기본)이면 모든 질의가 "손상 없음" 값(보정 0, 행동 가능, 배율 1)을 즉시 돌려줘 출시판과 같다.
    /// 호출처는 이 클래스만 거치고 LimbSet 을 직접 만지지 않는다. 파비안(주인공) 전용이다(동료는 L7).
    /// </summary>
    public static class LimbRuntime
    {
        public static bool IsOn(GameState s)
        {
            return s != null && LimbStore.GetMode(s) != LimbMode.Off;
        }

        public enum ModeChange { Changed, Same, Blocked }

        /// <summary>
        /// 난이도 바꾸기(LimbLoss.md 4절). free 는 새 게임 생성 화면(어느 쪽이든), 아니면 더 쉬운 쪽이거나 끔에서 켜기만.
        /// 끔에서 켜도 저장된 부위는 그대로 둔다(구세이브·새 게임은 원래 전부 Sound). 슬롯 파일은 건드리지 않고 GameState 만 바꾼다.
        /// </summary>
        public static ModeChange TrySetMode(GameState s, LimbMode to, bool free)
        {
            if (s == null)
            {
                return ModeChange.Blocked;
            }
            LimbMode from = LimbStore.GetMode(s);
            if (from == to)
            {
                return ModeChange.Same;
            }
            if (!LimbModeRules.CanChange(from, to, free))
            {
                return ModeChange.Blocked;
            }
            LimbStore.SetMode(s, to);
            return ModeChange.Changed;
        }

        /// <summary>
        /// 전투 시작: 신체 손상 전투 상태를 만든다. 끔이면 null(전투가 부위 굴림·출혈·SAN 충격에 난수를 쓰지 않아 출시판과 같다).
        /// 전투 중에는 GameState 를 건드리지 않고, 종료 때 EndBattle 로 한 번 기록한다(전투 중 저장 금지).
        /// </summary>
        public static LimbBattle BeginBattle(GameState s)
        {
            if (!IsOn(s))
            {
                return null;
            }
            LimbBattle lb = new LimbBattle(LimbStore.GetMode(s), LimbStore.Load(s), s.GetCounter(CounterKeys.timeCount));
            LimbStore.LoadSeen(s, lb.Seen);
            return lb;
        }

        /// <summary>전투 종료: 지혈하고 바뀐 부위·충격 기록(limb.seen.*)을 GameState 에 쓴다. null 이면 아무 일도 없다.</summary>
        public static void EndBattle(GameState s, LimbBattle lb)
        {
            if (s == null || lb == null)
            {
                return;
            }
            lb.EndBattle();
            LimbStore.Save(s, lb.Set);
            LimbStore.SaveSeen(s, lb.Seen);
        }

        /// <summary>목표치에 더할 정수 보정(2-2). 끔이면 0.</summary>
        public static int SkillMod(GameState s, string skillId, bool twoHanded)
        {
            if (!IsOn(s))
            {
                return 0;
            }
            return LimbRules.SkillMod(LimbStore.Load(s), skillId, twoHanded);
        }

        /// <summary>행동 가능 여부(2-3). 끔이면 항상 true. weaponHands: 0 맨손, 1 한 손, 2 양손.</summary>
        public static bool CanUse(GameState s, ActionKind kind, int weaponHands)
        {
            if (!IsOn(s))
            {
                return true;
            }
            return LimbRules.CanUse(LimbStore.Load(s), kind, weaponHands);
        }

        /// <summary>월드 이동 속도 배율(2-3). 끔이면 1.</summary>
        public static float SpeedFactor(GameState s)
        {
            if (!IsOn(s))
            {
                return 1f;
            }
            return LimbRules.SpeedFactor(LimbStore.Load(s));
        }

        /// <summary>전투 게이지 속도 배율(감소분의 절반). 끔이면 1.</summary>
        public static float GaugeFactor(GameState s)
        {
            if (!IsOn(s))
            {
                return 1f;
            }
            return LimbRules.GaugeFactor(LimbStore.Load(s));
        }

        /// <summary>도주 판정 목표치. 이동 모드 A·W 는 DEX x SpeedFactor(2-3). 끔이면 그대로. 소수점은 버린다.</summary>
        public static int FleeTarget(GameState s, int target)
        {
            if (!IsOn(s))
            {
                return target;
            }
            float f = LimbRules.SpeedFactor(LimbStore.Load(s));
            return (int)(target * f);
        }
    }
}
