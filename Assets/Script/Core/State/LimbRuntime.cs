using SCoW.Core.Rules;
using SCoW.Core.World;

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
            foreach (System.Collections.Generic.KeyValuePair<string, LimbSet> c in lb.Companions)
            {
                LimbStore.SaveParty(s, c.Key, c.Value);
            }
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

        /// <summary>무기 공격 목표치 보정(2-3a). 두손 무기 한손 대체 감점·맨몸 공격 보정 포함. 끔이면 0.</summary>
        public static int WeaponSkillMod(GameState s, string skillId, int weaponHands)
        {
            if (!IsOn(s))
            {
                return 0;
            }
            return LimbRules.WeaponSkillMod(LimbStore.Load(s), skillId, weaponHands);
        }

        /// <summary>무기 사용 방식(2-3a). 끔이면 Normal.</summary>
        public static WeaponUse WeaponUseOf(GameState s, int weaponHands)
        {
            return IsOn(s) ? LimbRules.WeaponUseOf(LimbStore.Load(s), weaponHands) : WeaponUse.Normal;
        }

        /// <summary>양손을 못 써 맨몸 공격만 가능한가(2-3a). 끔이면 false.</summary>
        public static bool NeedsBodyStrike(GameState s)
        {
            return IsOn(s) && LimbRules.NeedsBodyStrike(LimbStore.Load(s));
        }

        /// <summary>맨몸 공격 종류(2-3a). NeedsBodyStrike 가 참일 때 의미가 있다.</summary>
        public static BodyStrike BodyStrikeOf(GameState s)
        {
            return LimbRules.BodyStrikeOf(LimbStore.Load(s));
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

        // ---- L7: 함정·이벤트·광기 자해·동료 ----

        /// <summary>이벤트 효과 limb.step: 부위를 steps 단계 올리고 저장한다. 끔이면 아무것도 안 한다. 바뀌었으면 true.</summary>
        public static bool StepPart(GameState s, LimbPart part, int steps)
        {
            if (!IsOn(s))
            {
                return false;
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            LimbHit hit = LimbRules.ApplyStep(after, part, steps, LimbStore.GetMode(s), s.GetCounter(CounterKeys.timeCount));
            return !hit.Cancelled && Commit(s, before, after);
        }

        /// <summary>
        /// 함정 발동: 회피(avoided)에 실패하면 지정 부위 +Steps 단계를 저장하고 그 결과를 돌려준다(끔·회피면 Cancelled, 아무것도 안 씀).
        /// 회피 판정(룰렛)은 호출 쪽이 돌린다. 하수도에 위험 지점이 생기면 이 한 줄로 연결한다.
        /// </summary>
        public static LimbHit TriggerTrap(GameState s, LimbTrap trap, bool avoided)
        {
            if (!IsOn(s))
            {
                return LimbRules.CancelledHit(new LimbSet(), trap.Part, 0);
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            LimbHit hit = LimbRules.ApplyTrap(after, trap, avoided, LimbStore.GetMode(s), s.GetCounter(CounterKeys.timeCount));
            if (!hit.Cancelled)
            {
                Commit(s, before, after);
            }
            return hit;
        }

        /// <summary>
        /// 광기 단계 3 발현 때 호출(Rollet). 끔이면 난수 없이 false. 확률에 걸리면 true(호출 쪽이 HP -SelfHarmHp 를 깎는다)이고,
        /// 팔·다리 하나가 Hurt 가 됐으면 hit 에 담긴다(Cancelled 가 아님). 절단·불구는 없다.
        /// </summary>
        public static bool TrySelfHarm(GameState s, IRng rng, out LimbHit hit)
        {
            hit = default(LimbHit);
            if (!IsOn(s))
            {
                return false;
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            hit = LimbRules.SelfHarm(after, LimbStore.GetMode(s), s.GetCounter(CounterKeys.timeCount), rng, out bool triggered);
            if (!hit.Cancelled)
            {
                Commit(s, before, after);
            }
            return triggered;
        }

        /// <summary>
        /// 파티 전투 시작 때 동료 LimbSet 을 붙인다(끔이면 lb 가 null 이라 아무것도 안 함). 동료 id 목록은 파비안 제외.
        /// 저장된 값은 LoadParty 가 Lost 를 Crippled 로 보정한다.
        /// </summary>
        public static void AttachCompanions(GameState s, LimbBattle lb, System.Collections.Generic.IEnumerable<string> ids)
        {
            if (s == null || lb == null)
            {
                return;
            }
            foreach (string id in ids)
            {
                lb.Companions[id] = LimbStore.LoadParty(s, id);
            }
        }

        /// <summary>Recovering 복귀 때 동료의 Crippled 부위를 Hurt 로 낮춘다(휴식으로 회복, Q-LIMB-25). 끔이면 키를 건드리지 않는다.</summary>
        public static void RecoverCompanion(GameState s, string id)
        {
            if (!IsOn(s))
            {
                return;
            }
            LimbSet set = LimbStore.LoadParty(s, id);
            bool changed = false;
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                if (set.Get(p) == LimbState.Crippled)
                {
                    set.Set(p, LimbState.Hurt, 0);
                    changed = true;
                }
            }
            if (changed)
            {
                LimbStore.SaveParty(s, id, set);
            }
        }

        // ---- L5: 시간 경과·응급처치·병원 ----

        /// <summary>
        /// 시간이 앞으로 갔을 때 1회(LimbTimeKeeper 가 부른다): 자연 회복(Hurt 4 타임)·고착(방치 Crippled 8 타임)을 적용하고,
        /// Sound 로 돌아온 부위의 충격 기록(limb.seen)을 지운다. 끔이면 아무것도 하지 않는다. 바뀐 게 있으면 true.
        /// </summary>
        public static bool OnTimeAdvanced(GameState s)
        {
            if (!IsOn(s))
            {
                return false;
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            LimbRules.Tick(after, s.GetCounter(CounterKeys.timeCount));
            return Commit(s, before, after);
        }

        // 바뀐 부위만 기록한다. Sound 로 돌아온 부위는 충격 기록도 지운다.
        private static bool Commit(GameState s, LimbSet before, LimbSet after)
        {
            if (LimbRules.LegacySummary(before) == LimbRules.LegacySummary(after) && SameMarks(before, after))
            {
                return false;
            }
            LimbStore.Save(s, after);
            bool[] seen = new bool[LimbDefs.PartCount];
            LimbStore.LoadSeen(s, seen);
            if (LimbCare.ClearSeenOnRecovery(before, after, seen) > 0)
            {
                LimbStore.ReplaceSeen(s, seen);
            }
            return true;
        }

        private static bool SameMarks(LimbSet a, LimbSet b)
        {
            for (int i = 0; i < LimbDefs.PartCount; i++)
            {
                LimbPart p = (LimbPart)i;
                if (a.IsPerm(p) != b.IsPerm(p) || a.IsUntreated(p) != b.IsUntreated(p) || a.IsAided(p) != b.IsAided(p) || a.SinceTime(p) != b.SinceTime(p))
                {
                    return false;
                }
            }
            return a.HasCrutch == b.HasCrutch && a.HasWheelchair == b.HasWheelchair;
        }

        /// <summary>붕대가 있는가(응급처치 목표치 -20 면제).</summary>
        public static bool HasGauze(GameState s)
        {
            return s.GetCounter(CounterKeys.bandages) > 0;
        }

        /// <summary>이 부위에 응급처치를 시도할 수 있는가. 끔이면 false.</summary>
        public static bool CanFirstAid(GameState s, LimbPart p)
        {
            return IsOn(s) && LimbCare.CanFirstAid(LimbStore.Load(s), p);
        }

        /// <summary>응급처치 판정 목표치(의술 + 붕대 보정). 손 보정은 판정 룰렛(SetRollet)이 더한다.</summary>
        public static int FirstAidTarget(GameState s, int medicine)
        {
            return LimbCare.FirstAidTarget(medicine, HasGauze(s));
        }

        /// <summary>
        /// 응급처치 판정 결과 반영. 붕대는 판정 결과와 무관하게 1개 쓴다(usedGauze). 효과가 있었으면 true.
        /// </summary>
        public static bool FinishFirstAid(GameState s, LimbPart p, bool success, bool usedGauze)
        {
            if (!IsOn(s))
            {
                return false;
            }
            if (usedGauze && s.GetCounter(CounterKeys.bandages) > 0)
            {
                s.SetCounter(CounterKeys.bandages, s.GetCounter(CounterKeys.bandages) - 1);
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            bool effect = LimbRules.FirstAid(after, p, success, usedGauze);
            Commit(s, before, after);
            return effect;
        }

        public enum ClinicStatus { Done, Unavailable, NoWealth, Nothing }

        /// <summary>병원은 낮에만, 마지막 칸 전에만 연다(2-6).</summary>
        public static bool ClinicOpen(GameState s)
        {
            if (!IsOn(s))
            {
                return false;
            }
            int t = s.GetCounter(CounterKeys.timeCount);
            return WorldClock.Phase(t) == LimbCare.ClinicPhase && WorldClock.SlotsLeft(t) >= LimbCare.ClinicTimeCost;
        }

        /// <summary>
        /// 진료 1회: 부위 치료(treat, 비용 ClinicFee) 와/또는 목발·휠체어 수령을 하고 시간 1을 쓴다.
        /// 받을 것이 없으면 Nothing(시간·돈 안 씀). 재산이 모자라면 NoWealth(아무것도 안 함).
        /// </summary>
        public static ClinicStatus TryClinicVisit(GameState s, LimbPart? treat, out ClinicVisit result)
        {
            result = default(ClinicVisit);
            if (!ClinicOpen(s))
            {
                return ClinicStatus.Unavailable;
            }
            LimbSet before = LimbStore.Load(s);
            LimbSet after = before.Clone();
            int t = s.GetCounter(CounterKeys.timeCount);
            bool paid = treat.HasValue && after.Get(treat.Value) == LimbState.Crippled && !after.IsPerm(treat.Value);
            if (paid && s.GetCounter(CounterKeys.weal) < LimbCare.ClinicFee)
            {
                return ClinicStatus.NoWealth;
            }
            result = LimbCare.Visit(after, treat, t);
            if (!result.Any)
            {
                return ClinicStatus.Nothing;
            }
            if (result.Treated)
            {
                s.SetCounter(CounterKeys.weal, s.GetCounter(CounterKeys.weal) - LimbCare.ClinicFee);
            }
            Commit(s, before, after);
            s.SetCounter(CounterKeys.timeCount, t + LimbCare.ClinicTimeCost);
            return ClinicStatus.Done;
        }

        /// <summary>병원 붕대 구입가(재산). 사치 성향이면 3, 아니면 2(상점과 같음).</summary>
        public static int BandagePrice(GameState s)
        {
            return s.GetFlag(FlagKeys.extravagant) ? 3 : 2;
        }

        /// <summary>병원에서 붕대 1개를 산다. 재산이 모자라거나 끔이면 false.</summary>
        public static bool BuyBandage(GameState s)
        {
            int price = BandagePrice(s);
            if (!IsOn(s) || s.GetCounter(CounterKeys.weal) < price)
            {
                return false;
            }
            s.SetCounter(CounterKeys.weal, s.GetCounter(CounterKeys.weal) - price);
            s.SetCounter(CounterKeys.bandages, s.GetCounter(CounterKeys.bandages) + 1);
            return true;
        }
    }
}
