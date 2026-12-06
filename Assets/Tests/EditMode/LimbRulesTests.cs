using NUnit.Framework;
using SCoW.Core.Rules;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L0: 신체 손상 순수 규칙(LimbLoss.md 1~2절, 8절 검증 기준 ①~⑧).</summary>
    public sealed class LimbRulesTests
    {
        private const float Eps = 0.0001f;

        private sealed class ScriptedRng : IRng
        {
            private readonly int[] _values;
            private int _i;

            public int Calls;

            public ScriptedRng(params int[] values)
            {
                _values = values;
            }

            public int Next(int minInclusive, int maxExclusive)
            {
                Calls++;
                int v = _values[_i < _values.Length ? _i : _values.Length - 1];
                _i++;
                return v;
            }
        }

        private static LimbSet Make(params (LimbPart part, LimbState state)[] states)
        {
            LimbSet set = new LimbSet();
            for (int i = 0; i < states.Length; i++)
            {
                set.Set(states[i].part, states[i].state, 0);
            }
            return set;
        }

        private static LimbState NextExpected(LimbPart p, LimbState s)
        {
            if (p == LimbPart.Tongue)
            {
                return s == LimbState.Sound ? LimbState.Hurt : LimbState.Lost;
            }
            return s + 1;
        }

        // ① ShouldRoll

        [Test]
        public void ShouldRoll_Boundary_AroundThreshold()
        {
            // MaxHp 52 -> 임계 26
            Assert.AreEqual(26, LimbRules.MajorThreshold(52));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Standard, 25, 52, false));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Standard, 26, 52, false));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Standard, 27, 52, false));
            // 홀수 MaxHp 51 -> ceil = 26
            Assert.AreEqual(26, LimbRules.MajorThreshold(51));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Standard, 25, 51, false));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Standard, 26, 51, false));
        }

        [Test]
        public void ShouldRoll_Modes()
        {
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Off, 30, 52, false));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Off, 5, 52, true));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Mild, 26, 52, false));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Mild, 25, 52, false));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Standard, 26, 52, false));
        }

        [Test]
        public void ShouldRoll_Critical_BelowThresholdAndZeroDamage()
        {
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Standard, 5, 52, true));
            Assert.IsTrue(LimbRules.ShouldRoll(LimbMode.Mild, 5, 52, true));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Standard, 5, 52, false));
            Assert.IsFalse(LimbRules.ShouldRoll(LimbMode.Standard, 0, 52, true));
        }

        // ② 가중치·분포

        [Test]
        public void WeightTables_SumTo100_AndEnemyDefsUseDefault()
        {
            Assert.AreEqual(9, LimbDefs.DefaultWeights.Length);
            Assert.AreEqual(100, Sum(LimbDefs.DefaultWeights));
            Assert.AreEqual(100, Sum(LimbDefs.ClawWeights));
            Assert.AreEqual(100, Sum(LimbDefs.ThrownWeights));
            for (int i = 0; i < EnemyDefs.All.Length; i++)
            {
                Assert.AreEqual(LimbDefs.DefaultWeights, EnemyDefs.All[i].LimbWeights, EnemyDefs.All[i].Id);
            }
        }

        private static int Sum(int[] a)
        {
            int s = 0;
            for (int i = 0; i < a.Length; i++)
            {
                s += a[i];
            }
            return s;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void TryPickPart_Distribution_Within3Percent(int table)
        {
            int[] w = table == 0 ? LimbDefs.DefaultWeights : (table == 1 ? LimbDefs.ClawWeights : LimbDefs.ThrownWeights);
            LimbSet set = new LimbSet();
            SeededRng rng = new SeededRng(20261130 + table);
            int[] counts = new int[9];
            for (int i = 0; i < 10000; i++)
            {
                Assert.IsTrue(LimbRules.TryPickPart(set, w, LimbMode.Standard, rng, out LimbPart part, out int rerolls));
                Assert.AreEqual(0, rerolls);
                counts[(int)part]++;
            }
            for (int p = 0; p < 9; p++)
            {
                Assert.AreEqual(w[p] * 100, counts[p], 300, "part " + (LimbPart)p);
            }
        }

        [Test]
        public void TryPickPart_Party_SkipsEyesAndTongue()
        {
            LimbSet set = new LimbSet();
            set.IsParty = true;
            SeededRng rng = new SeededRng(7);
            int[] counts = new int[9];
            for (int i = 0; i < 10000; i++)
            {
                Assert.IsTrue(LimbRules.TryPickPart(set, LimbDefs.DefaultWeights, LimbMode.Standard, rng, out LimbPart part, out int rerolls));
                counts[(int)part]++;
            }
            Assert.AreEqual(0, counts[(int)LimbPart.EyeR]);
            Assert.AreEqual(0, counts[(int)LimbPart.EyeL]);
            Assert.AreEqual(0, counts[(int)LimbPart.Tongue]);
            // 나머지 6칸(합 86)으로 재정규화
            Assert.AreEqual(10000f * 12f / 86f, counts[(int)LimbPart.HandR], 300f);
            Assert.AreEqual(10000f * 17f / 86f, counts[(int)LimbPart.LegL], 300f);
        }

        // ④ 재굴림·취소

        [Test]
        public void TryPickPart_RerollsThenSucceeds()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Lost));
            int[] w = { 1, 1, 0, 0, 0, 0, 0, 0, 0 };
            ScriptedRng rng = new ScriptedRng(0, 1); // HandR(Lost) -> 다시 -> HandL
            Assert.IsTrue(LimbRules.TryPickPart(set, w, LimbMode.Standard, rng, out LimbPart part, out int rerolls));
            Assert.AreEqual(LimbPart.HandL, part);
            Assert.AreEqual(1, rerolls);
            Assert.AreEqual(2, rng.Calls);
        }

        [Test]
        public void TryPickPart_FailsAfterThreeRerolls_Cancelled()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Lost));
            int[] w = { 1, 0, 0, 0, 0, 0, 0, 0, 0 };
            ScriptedRng rng = new ScriptedRng(0);
            Assert.IsFalse(LimbRules.TryPickPart(set, w, LimbMode.Standard, rng, out LimbPart part, out int rerolls));
            Assert.AreEqual(3, rerolls);
            Assert.AreEqual(4, rng.Calls);
            LimbHit hit = LimbRules.CancelledHit(set, part, rerolls);
            Assert.IsTrue(hit.Cancelled);
            Assert.AreEqual(hit.Before, hit.After);
            Assert.AreEqual(3, hit.Rerolls);
            Assert.IsFalse(hit.Bleeding);
        }

        [Test]
        public void TryPickPart_OffMode_AndBadWeights_Fail()
        {
            LimbSet set = new LimbSet();
            SeededRng rng = new SeededRng(1);
            Assert.IsFalse(LimbRules.TryPickPart(set, LimbDefs.DefaultWeights, LimbMode.Off, rng, out LimbPart p1, out int r1));
            Assert.IsFalse(LimbRules.TryPickPart(set, null, LimbMode.Standard, rng, out LimbPart p2, out int r2));
            Assert.IsFalse(LimbRules.TryPickPart(set, new int[9], LimbMode.Standard, rng, out LimbPart p3, out int r3));
        }

        [Test]
        public void TryPickPart_Cap_Hurt_RerollsPartsAlreadyHurt()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Hurt));
            int[] w = { 1, 1, 0, 0, 0, 0, 0, 0, 0 };
            ScriptedRng rng = new ScriptedRng(0, 1);
            Assert.IsTrue(LimbRules.TryPickPart(set, w, LimbMode.Standard, rng, out LimbPart part, out int rerolls, LimbState.Hurt));
            Assert.AreEqual(LimbPart.HandL, part);
            Assert.AreEqual(1, rerolls);
        }

        // ③ Apply

        [Test]
        public void Apply_Progression_AllNonTonguePartsAllStates()
        {
            for (int p = 0; p < 9; p++)
            {
                LimbPart part = (LimbPart)p;
                if (part == LimbPart.Tongue)
                {
                    continue;
                }
                for (int s = 0; s < 3; s++)
                {
                    LimbSet set = Make((part, (LimbState)s));
                    LimbHit hit = LimbRules.Apply(set, part, 1, LimbMode.Standard, 5);
                    Assert.IsFalse(hit.Cancelled, part + " " + (LimbState)s);
                    Assert.AreEqual((LimbState)s, hit.Before);
                    Assert.AreEqual(NextExpected(part, (LimbState)s), hit.After, part + " " + (LimbState)s);
                    Assert.AreEqual(hit.After, set.Get(part));
                    Assert.AreEqual(hit.After == LimbState.Lost, hit.Bleeding);
                    Assert.AreEqual(5, set.SinceTime(part));
                }
                LimbSet lost = Make((part, LimbState.Lost));
                Assert.IsTrue(LimbRules.Apply(lost, part, 1, LimbMode.Standard, 5).Cancelled, part + " Lost");
            }
        }

        [Test]
        public void Apply_Tongue_SkipsCrippled()
        {
            LimbSet set = new LimbSet();
            LimbHit a = LimbRules.Apply(set, LimbPart.Tongue, 1, LimbMode.Standard, 1);
            Assert.AreEqual(LimbState.Hurt, a.After);
            LimbHit b = LimbRules.Apply(set, LimbPart.Tongue, 1, LimbMode.Standard, 2);
            Assert.AreEqual(LimbState.Lost, b.After);
            Assert.IsTrue(b.Bleeding);
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.Tongue, 1, LimbMode.Standard, 3).Cancelled);
        }

        [Test]
        public void Apply_ArmLost_CascadesSameSideHand()
        {
            LimbSet set = Make((LimbPart.ArmR, LimbState.Crippled), (LimbPart.HandR, LimbState.Hurt));
            LimbHit hit = LimbRules.Apply(set, LimbPart.ArmR, 1, LimbMode.Standard, 9);
            Assert.AreEqual(LimbState.Lost, hit.After);
            Assert.IsTrue(hit.CascadedHand);
            Assert.IsTrue(hit.Bleeding);
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.HandR));
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.HandL));
        }

        [Test]
        public void Apply_ArmLost_HandAlreadyLost_NoCascadeFlag()
        {
            LimbSet set = Make((LimbPart.ArmL, LimbState.Crippled), (LimbPart.HandL, LimbState.Lost));
            LimbHit hit = LimbRules.Apply(set, LimbPart.ArmL, 1, LimbMode.Standard, 9);
            Assert.AreEqual(LimbState.Lost, hit.After);
            Assert.IsFalse(hit.CascadedHand);
        }

        [Test]
        public void Set_ArmLost_NormalizesHand_AndHandCannotBeLowered()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.ArmR, LimbState.Lost, 3);
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.HandR));
            set.Set(LimbPart.HandR, LimbState.Sound, 4);
            Assert.AreEqual(LimbState.Lost, set.Get(LimbPart.HandR));
        }

        [Test]
        public void Apply_LastEye_CannotBeLost()
        {
            LimbSet set = Make((LimbPart.EyeL, LimbState.Lost), (LimbPart.EyeR, LimbState.Crippled));
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.EyeR, 1, LimbMode.Standard, 1).Cancelled);
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.EyeR));
            // 올릴 수 있는 단계까지는 간다
            LimbSet other = Make((LimbPart.EyeL, LimbState.Lost));
            Assert.AreEqual(LimbState.Hurt, LimbRules.Apply(other, LimbPart.EyeR, 1, LimbMode.Standard, 1).After);
            // Set 으로도 둘 다 Lost 는 안 된다
            LimbSet both = new LimbSet();
            both.Set(LimbPart.EyeR, LimbState.Lost, 0);
            both.Set(LimbPart.EyeL, LimbState.Lost, 0);
            Assert.AreEqual(LimbState.Lost, both.Get(LimbPart.EyeR));
            Assert.AreEqual(LimbState.Crippled, both.Get(LimbPart.EyeL));
        }

        [Test]
        public void Apply_Mild_NeverLost()
        {
            LimbSet set = Make((LimbPart.LegR, LimbState.Crippled), (LimbPart.Tongue, LimbState.Hurt));
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.LegR, 1, LimbMode.Mild, 1).Cancelled);
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.Tongue, 1, LimbMode.Mild, 1).Cancelled);
            Assert.AreEqual(LimbState.Crippled, LimbRules.Apply(new LimbSet(), LimbPart.LegR, 2, LimbMode.Mild, 1).After);
        }

        [Test]
        public void Apply_Off_Cancelled()
        {
            Assert.IsTrue(LimbRules.Apply(new LimbSet(), LimbPart.LegR, 1, LimbMode.Off, 1).Cancelled);
        }

        [Test]
        public void Apply_Party_CrippledCap()
        {
            LimbSet set = new LimbSet();
            set.IsParty = true;
            Assert.AreEqual(LimbState.Crippled, LimbRules.Apply(set, LimbPart.LegL, 2, LimbMode.Standard, 1).After);
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.LegL, 1, LimbMode.Standard, 1).Cancelled);
        }

        [Test]
        public void Apply_CapHurt_And_Steps()
        {
            LimbSet set = new LimbSet();
            LimbHit a = LimbRules.Apply(set, LimbPart.HandR, 1, LimbMode.Standard, 1, LimbState.Hurt);
            Assert.AreEqual(LimbState.Hurt, a.After);
            Assert.IsTrue(LimbRules.Apply(set, LimbPart.HandR, 1, LimbMode.Standard, 1, LimbState.Hurt).Cancelled);
            LimbSet two = new LimbSet();
            Assert.AreEqual(LimbState.Crippled, LimbRules.Apply(two, LimbPart.LegR, 2, LimbMode.Standard, 1).After);
            Assert.IsTrue(LimbRules.Apply(two, LimbPart.LegR, 0, LimbMode.Standard, 1).Cancelled);
        }

        [Test]
        public void Apply_Crippled_SetsUntreated_NotPerm()
        {
            LimbSet set = Make((LimbPart.LegR, LimbState.Hurt));
            LimbRules.Apply(set, LimbPart.LegR, 1, LimbMode.Standard, 12);
            Assert.IsTrue(set.IsUntreated(LimbPart.LegR));
            Assert.IsFalse(set.IsPerm(LimbPart.LegR));
            Assert.AreEqual(12, set.SinceTime(LimbPart.LegR));
        }

        [Test]
        public void ShockLoss_ByResult()
        {
            LimbSet set = new LimbSet();
            LimbHit hurt = LimbRules.Apply(set, LimbPart.ArmR, 1, LimbMode.Standard, 1);
            Assert.AreEqual((0, 0), LimbRules.ShockLoss(hurt));
            LimbHit crippled = LimbRules.Apply(set, LimbPart.ArmR, 1, LimbMode.Standard, 1);
            Assert.AreEqual((0, 5), LimbRules.ShockLoss(crippled));
            LimbHit lost = LimbRules.Apply(set, LimbPart.ArmR, 1, LimbMode.Standard, 1);
            Assert.AreEqual((5, 10), LimbRules.ShockLoss(lost));
            Assert.AreEqual((0, 0), LimbRules.ShockLoss(LimbRules.CancelledHit(set, LimbPart.ArmR, 3)));
            LimbSet t = new LimbSet();
            LimbRules.Apply(t, LimbPart.Tongue, 1, LimbMode.Standard, 1);
            Assert.AreEqual((5, 10), LimbRules.ShockLoss(LimbRules.Apply(t, LimbPart.Tongue, 1, LimbMode.Standard, 2)));
        }

        // ⑤ SkillMod

        [Test]
        public void SkillMod_Sound_IsZero()
        {
            LimbSet set = new LimbSet();
            string[] ids = { "Str", "Deftness", "MartialArt", "swordPoint", "MarkmenshipPoint", "Medicine", "Observation", "Evasion", "Swin", "Stealth", "Rhetoric" };
            for (int i = 0; i < ids.Length; i++)
            {
                Assert.AreEqual(0, LimbRules.SkillMod(set, ids[i], false), ids[i]);
                Assert.AreEqual(0, LimbRules.SkillMod(set, ids[i], true), ids[i]);
            }
        }

        [Test]
        public void SkillMod_UnknownOrNull_IsZero()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Lost), (LimbPart.LegR, LimbState.Lost));
            Assert.AreEqual(0, LimbRules.SkillMod(set, "Occult", false));
            Assert.AreEqual(0, LimbRules.SkillMod(set, null, false));
            Assert.AreEqual(0, LimbRules.SkillMod(set, "", true));
        }

        [Test]
        public void SkillMod_Hand_OneHanded_UsesLessHurtSide()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Lost));
            Assert.AreEqual(0, LimbRules.SkillMod(set, "Deftness", false));
            Assert.AreEqual(-25, LimbRules.SkillMod(set, "Deftness", true));
            LimbSet mixed = Make((LimbPart.HandR, LimbState.Crippled), (LimbPart.HandL, LimbState.Hurt));
            Assert.AreEqual(-5, LimbRules.SkillMod(mixed, "MarkmenshipPoint", false));
            Assert.AreEqual(-10, LimbRules.SkillMod(mixed, "MarkmenshipPoint", true));
        }

        [Test]
        public void SkillMod_Hand_BothSidesCrippled_ExtraMinus10()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Crippled), (LimbPart.HandL, LimbState.Crippled));
            Assert.AreEqual(-20, LimbRules.SkillMod(set, "swordPoint", false));
            Assert.AreEqual(-10, LimbRules.SkillMod(set, "swordPoint", true));
            // 팔 Crippled 도 그 쪽을 Crippled 로 센다
            LimbSet arms = Make((LimbPart.ArmR, LimbState.Crippled), (LimbPart.HandL, LimbState.Crippled));
            Assert.AreEqual(-10 + -10, LimbRules.SkillMod(arms, "Medicine", false));
        }

        [Test]
        public void SkillMod_ArmLost_OneSideMinus40()
        {
            LimbSet set = Make((LimbPart.ArmR, LimbState.Lost));
            Assert.AreEqual(-40, LimbRules.SkillMod(set, "Deftness", true));
            Assert.AreEqual(0, LimbRules.SkillMod(set, "Deftness", false));
            // 완력은 두 팔 합
            Assert.AreEqual(-15, LimbRules.SkillMod(set, "Str", false));
            LimbSet both = Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Crippled));
            Assert.AreEqual(-30, LimbRules.SkillMod(both, "STR", false));
            // 두 팔 Lost: 한 손 행동도 -40 + 추가 -10
            LimbSet armsOut = Make((LimbPart.ArmR, LimbState.Lost), (LimbPart.ArmL, LimbState.Lost));
            Assert.AreEqual(-50, LimbRules.SkillMod(armsOut, "Deftness", false));
            Assert.AreEqual(-40, LimbRules.SkillMod(armsOut, "Deftness", true));
        }

        [Test]
        public void SkillMod_HandTable_AllStates_ArmAndHandSum()
        {
            int[] hand = { 0, -5, -10, -25 };
            int[] arm = { 0, -5, -15, -15 };
            for (int h = 0; h < 4; h++)
            {
                for (int a = 0; a < 3; a++)
                {
                    LimbSet set = Make((LimbPart.HandR, (LimbState)h), (LimbPart.ArmR, (LimbState)a));
                    Assert.AreEqual(hand[h] + arm[a], LimbRules.SkillMod(set, "Deftness", true), h + "/" + a);
                }
            }
        }

        [Test]
        public void SkillMod_Aids_HookWoodHand()
        {
            LimbSet hook = Make((LimbPart.HandR, LimbState.Lost));
            hook.SetAid(LimbPart.HandR, LimbAid.Hook);
            Assert.AreEqual(-15 + -10, LimbRules.SkillMod(hook, "Deftness", true));
            LimbSet wood = Make((LimbPart.HandR, LimbState.Lost));
            wood.SetAid(LimbPart.HandR, LimbAid.WoodHand);
            Assert.AreEqual(-22, LimbRules.SkillMod(wood, "Deftness", true));
            // 의수는 손 Lost 에만 효과
            LimbSet hurt = Make((LimbPart.HandR, LimbState.Hurt));
            hurt.SetAid(LimbPart.HandR, LimbAid.Hook);
            Assert.AreEqual(-5, LimbRules.SkillMod(hurt, "Deftness", true));
        }

        [Test]
        public void SkillMod_Legs_SumFloorAndSupport()
        {
            LimbSet hurt = Make((LimbPart.LegR, LimbState.Hurt), (LimbPart.LegL, LimbState.Crippled));
            Assert.AreEqual(-20, LimbRules.SkillMod(hurt, "Evasion", false));
            Assert.AreEqual(-20, LimbRules.SkillMod(hurt, "Swin", false));
            Assert.AreEqual(-20, LimbRules.SkillMod(hurt, "Stealth", false));
            Assert.AreEqual(-20, LimbRules.SkillMod(hurt, "RunAway", false));
            Assert.AreEqual(0, LimbRules.SkillMod(hurt, "Deftness", false));
            LimbSet lost = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            Assert.AreEqual(-50, LimbRules.SkillMod(lost, "Evasion", false));
            lost.HasWheelchair = true;
            Assert.AreEqual(-25, LimbRules.SkillMod(lost, "Evasion", false));
            LimbSet one = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Hurt));
            Assert.AreEqual(-35, LimbRules.SkillMod(one, "Evasion", false));
            one.HasCrutch = true;
            Assert.AreEqual(-17, LimbRules.SkillMod(one, "Evasion", false));
            LimbSet peg = Make((LimbPart.LegR, LimbState.Lost));
            peg.SetAid(LimbPart.LegR, LimbAid.Peg);
            Assert.AreEqual(-15, LimbRules.SkillMod(peg, "Evasion", false));
        }

        [Test]
        public void SkillMod_Eyes_SumCapAndShot()
        {
            LimbSet set = Make((LimbPart.EyeR, LimbState.Hurt), (LimbPart.EyeL, LimbState.Crippled));
            Assert.AreEqual(-15, LimbRules.SkillMod(set, "Observation", false));
            // 사격 = 손 + 눈
            Assert.AreEqual(-15, LimbRules.SkillMod(set, "MarkmenshipPoint", false));
            LimbSet lost = Make((LimbPart.EyeR, LimbState.Lost), (LimbPart.EyeL, LimbState.Crippled));
            Assert.AreEqual(-30, LimbRules.SkillMod(lost, "Observation", false));
            LimbSet patch = Make((LimbPart.EyeR, LimbState.Lost));
            patch.SetAid(LimbPart.EyeR, LimbAid.Patch);
            Assert.AreEqual(-20, LimbRules.SkillMod(patch, "Observation", false));
        }

        [Test]
        public void SkillMod_Tongue()
        {
            Assert.AreEqual(-10, LimbRules.SkillMod(Make((LimbPart.Tongue, LimbState.Hurt)), "Rhetoric", false));
            Assert.AreEqual(-30, LimbRules.SkillMod(Make((LimbPart.Tongue, LimbState.Lost)), "rhetoric", false));
            Assert.AreEqual(0, LimbRules.SkillMod(Make((LimbPart.Tongue, LimbState.Lost)), "Observation", false));
        }

        // ⑥ Move

        [Test]
        public void Move_Normal()
        {
            MoveProfile m = LimbRules.Move(new LimbSet());
            Assert.AreEqual(LegMode.Normal, m.Mode);
            Assert.AreEqual(1f, m.SpeedFactor, Eps);
            Assert.IsTrue(m.CanRun);
            Assert.IsFalse(m.HasFastWalk);
            Assert.IsTrue(m.CanSwap);
            Assert.IsTrue(m.CanFlee);
            Assert.AreEqual(1f, m.WalkSlowMul, Eps);
            Assert.AreEqual(1f, LimbRules.GaugeFactor(new LimbSet()), Eps);
        }

        [Test]
        public void Move_Normal_HurtCrippled_AndCrutchGivesBackHalf()
        {
            LimbSet set = Make((LimbPart.LegR, LimbState.Hurt), (LimbPart.LegL, LimbState.Hurt));
            Assert.AreEqual(0.9025f, LimbRules.SpeedFactor(set), Eps);
            set.HasCrutch = true;
            Assert.AreEqual(0.95125f, LimbRules.SpeedFactor(set), Eps);
            Assert.AreEqual(LegMode.Normal, LimbRules.Move(set).Mode);
            LimbSet c = Make((LimbPart.LegR, LimbState.Crippled), (LimbPart.LegL, LimbState.Crippled));
            Assert.AreEqual(0.7225f, LimbRules.SpeedFactor(c), Eps);
            c.HasCrutch = true;
            Assert.AreEqual(0.86125f, LimbRules.SpeedFactor(c), Eps);
        }

        [Test]
        public void Move_B_OneLegLost_NoCrutch()
        {
            LimbSet set = Make((LimbPart.LegL, LimbState.Lost));
            MoveProfile m = LimbRules.Move(set);
            Assert.AreEqual(LegMode.B, m.Mode);
            Assert.AreEqual(0.70f, m.SpeedFactor, Eps);
            Assert.IsFalse(m.CanRun);
            Assert.IsFalse(m.HasFastWalk);
            Assert.IsFalse(m.CanSwap);
            Assert.IsFalse(m.CanFlee);
            Assert.AreEqual(1f, m.WalkSlowMul, Eps);
            set.Set(LimbPart.LegR, LimbState.Hurt, 0);
            Assert.AreEqual(0.70f * 0.95f, LimbRules.SpeedFactor(set), Eps);
            set.Set(LimbPart.LegR, LimbState.Crippled, 0);
            Assert.AreEqual(0.70f * 0.85f, LimbRules.SpeedFactor(set), Eps);
        }

        [Test]
        public void Move_B_Peg_Uses085()
        {
            LimbSet set = Make((LimbPart.LegR, LimbState.Lost));
            set.SetAid(LimbPart.LegR, LimbAid.Peg);
            MoveProfile m = LimbRules.Move(set);
            Assert.AreEqual(LegMode.B, m.Mode);
            Assert.AreEqual(0.85f, m.SpeedFactor, Eps);
        }

        [Test]
        public void Move_A_OneLegLost_Crutch()
        {
            LimbSet set = Make((LimbPart.LegR, LimbState.Lost));
            set.HasCrutch = true;
            MoveProfile m = LimbRules.Move(set);
            Assert.AreEqual(LegMode.A, m.Mode);
            Assert.AreEqual(0.85f, m.SpeedFactor, Eps);
            Assert.IsFalse(m.CanRun);
            Assert.IsTrue(m.HasFastWalk);
            Assert.IsTrue(m.CanSwap);
            Assert.IsTrue(m.CanFlee);
            Assert.AreEqual(0.8f, m.WalkSlowMul, Eps);
            set.Set(LimbPart.LegL, LimbState.Hurt, 0);
            Assert.AreEqual(0.85f * 0.975f, LimbRules.SpeedFactor(set), Eps);
            set.Set(LimbPart.LegL, LimbState.Crippled, 0);
            Assert.AreEqual(0.85f * 0.925f, LimbRules.SpeedFactor(set), Eps);
        }

        [Test]
        public void Move_C_And_W()
        {
            LimbSet c = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            c.HasCrutch = true; // 목발은 양다리에 소용없다
            MoveProfile mc = LimbRules.Move(c);
            Assert.AreEqual(LegMode.C, mc.Mode);
            Assert.AreEqual(0.40f, mc.SpeedFactor, Eps);
            Assert.IsFalse(mc.CanRun);
            Assert.IsFalse(mc.HasFastWalk);
            Assert.IsFalse(mc.CanSwap);
            Assert.IsFalse(mc.CanFlee);
            Assert.AreEqual(0.70f, LimbRules.GaugeFactor(c), Eps);
            c.HasWheelchair = true;
            MoveProfile mw = LimbRules.Move(c);
            Assert.AreEqual(LegMode.W, mw.Mode);
            Assert.AreEqual(0.75f, mw.SpeedFactor, Eps);
            Assert.IsFalse(mw.CanRun);
            Assert.IsFalse(mw.HasFastWalk);
            Assert.IsTrue(mw.CanSwap);
            Assert.IsTrue(mw.CanFlee);
            Assert.AreEqual(0.875f, LimbRules.GaugeFactor(c), Eps);
        }

        [Test]
        public void Move_GaugeFactor_IsHalfOfReduction()
        {
            LimbSet b = Make((LimbPart.LegR, LimbState.Lost));
            Assert.AreEqual(0.85f, LimbRules.GaugeFactor(b), Eps);
        }

        // ⑦ UsableHands · CanUse

        [Test]
        public void UsableHands_CountsSidesBelowCrippled()
        {
            Assert.AreEqual(2, new LimbSet().UsableHands);
            Assert.AreEqual(2, Make((LimbPart.HandR, LimbState.Hurt), (LimbPart.ArmL, LimbState.Hurt)).UsableHands);
            Assert.AreEqual(1, Make((LimbPart.HandR, LimbState.Crippled)).UsableHands);
            Assert.AreEqual(1, Make((LimbPart.ArmL, LimbState.Lost)).UsableHands);
            Assert.AreEqual(0, Make((LimbPart.HandR, LimbState.Lost), (LimbPart.ArmL, LimbState.Crippled)).UsableHands);
        }

        [Test]
        public void CanUse_Hands()
        {
            LimbSet sound = new LimbSet();
            Assert.IsTrue(LimbRules.CanUse(sound, ActionKind.Ranged, 2));
            LimbSet one = Make((LimbPart.HandR, LimbState.Crippled));
            Assert.IsTrue(LimbRules.CanUse(one, ActionKind.Melee, 1));
            Assert.IsTrue(LimbRules.CanUse(one, ActionKind.Throw, 1));
            Assert.IsTrue(LimbRules.CanUse(one, ActionKind.Ranged, 2)); // 두손 무기는 한손 대체(감점)
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(one, 2));
            LimbSet none = Make((LimbPart.HandR, LimbState.Lost), (LimbPart.HandL, LimbState.Crippled));
            Assert.IsFalse(LimbRules.CanUse(none, ActionKind.Melee, 1));
            Assert.IsTrue(LimbRules.CanUse(none, ActionKind.Melee, 0)); // 발차기·물어뜯기·박치기로 대체
            Assert.IsFalse(LimbRules.CanUse(none, ActionKind.Ranged, 2));
            Assert.IsFalse(LimbRules.CanUse(none, ActionKind.Throw, 1));
            Assert.IsFalse(LimbRules.CanUse(none, ActionKind.FirstAid, 0));
            Assert.IsTrue(LimbRules.CanUse(none, ActionKind.Guard, 0));
            Assert.IsTrue(LimbRules.CanUse(none, ActionKind.Calm, 0));
            Assert.IsTrue(LimbRules.CanUse(none, ActionKind.Swap, 0));
            Assert.IsTrue(LimbRules.CanUse(none, ActionKind.Run, 0));
        }

        [Test]
        public void CanUse_Hook_SupportsTwoHandedOnly()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Lost));
            set.SetAid(LimbPart.HandR, LimbAid.Hook);
            Assert.IsTrue(LimbRules.CanUse(set, ActionKind.Ranged, 2));
            Assert.IsTrue(LimbRules.CanUse(set, ActionKind.Melee, 1)); // 왼손으로
            LimbSet noAid = Make((LimbPart.HandR, LimbState.Lost));
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(noAid, 2)); // 받침 없으면 한손 대체
            Assert.AreEqual(WeaponUse.Normal, LimbRules.WeaponUseOf(set, 2));
            // 팔이 불구면 받침 못 함
            LimbSet badArm = Make((LimbPart.HandR, LimbState.Lost), (LimbPart.ArmR, LimbState.Crippled));
            badArm.SetAid(LimbPart.HandR, LimbAid.Hook);
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(badArm, 2));
        }

        [Test]
        public void CanUse_CrutchAndWheelchair_BlockTwoHanded()
        {
            LimbSet a = Make((LimbPart.LegR, LimbState.Lost));
            a.HasCrutch = true;
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(a, 2));
            Assert.IsTrue(LimbRules.CanUse(a, ActionKind.Ranged, 1));
            LimbSet w = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            w.HasWheelchair = true;
            Assert.AreEqual(WeaponUse.OneHandSub, LimbRules.WeaponUseOf(w, 2));
            Assert.IsTrue(LimbRules.CanUse(w, ActionKind.Melee, 1));
        }

        [Test]
        public void CanUse_SwapRun_FollowMoveProfile()
        {
            LimbSet b = Make((LimbPart.LegR, LimbState.Lost));
            Assert.IsFalse(LimbRules.CanUse(b, ActionKind.Swap, 0));
            Assert.IsFalse(LimbRules.CanUse(b, ActionKind.Run, 0));
            b.HasCrutch = true;
            Assert.IsTrue(LimbRules.CanUse(b, ActionKind.Swap, 0));
            Assert.IsTrue(LimbRules.CanUse(b, ActionKind.Run, 0));
            LimbSet c = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            Assert.IsFalse(LimbRules.CanUse(c, ActionKind.Run, 0));
            c.HasWheelchair = true;
            Assert.IsTrue(LimbRules.CanUse(c, ActionKind.Run, 0));
        }

        // ⑧ Tick · 치료

        [Test]
        public void Tick_Hurt_Recovers_AtFour()
        {
            LimbSet set = Make();
            set.Set(LimbPart.HandR, LimbState.Hurt, 10);
            LimbRules.Tick(set, 13);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.HandR));
            LimbRules.Tick(set, 14);
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.HandR));
        }

        [Test]
        public void Tick_UntreatedCrippled_PermAtEight()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.LegR, LimbState.Crippled, 10);
            LimbRules.Tick(set, 17);
            Assert.IsFalse(set.IsPerm(LimbPart.LegR));
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.LegR));
            LimbRules.Tick(set, 18);
            Assert.IsTrue(set.IsPerm(LimbPart.LegR));
            Assert.IsFalse(set.IsUntreated(LimbPart.LegR));
            Assert.AreEqual(LimbState.Crippled, set.Get(LimbPart.LegR));
        }

        [Test]
        public void Tick_TreatedCrippled_NeverPerm_PartyNeverPerm_LostUnchanged()
        {
            LimbSet treated = new LimbSet();
            treated.Set(LimbPart.LegR, LimbState.Crippled, 0);
            treated.SetUntreated(LimbPart.LegR, false);
            LimbRules.Tick(treated, 100);
            Assert.IsFalse(treated.IsPerm(LimbPart.LegR));
            LimbSet party = new LimbSet();
            party.IsParty = true;
            party.Set(LimbPart.LegR, LimbState.Crippled, 0);
            LimbRules.Tick(party, 100);
            Assert.IsFalse(party.IsPerm(LimbPart.LegR));
            LimbSet lost = Make((LimbPart.LegR, LimbState.Lost));
            LimbRules.Tick(lost, 100);
            Assert.AreEqual(LimbState.Lost, lost.Get(LimbPart.LegR));
        }

        [Test]
        public void FirstAid_Hurt_HalvesRecovery_OncePerPart()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.HandR, LimbState.Hurt, 10);
            Assert.IsFalse(LimbRules.FirstAid(set, LimbPart.HandR, false, true));
            Assert.IsTrue(LimbRules.FirstAid(set, LimbPart.HandR, true, true));
            Assert.IsFalse(LimbRules.FirstAid(set, LimbPart.HandR, true, true));
            LimbRules.Tick(set, 11);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.HandR));
            LimbRules.Tick(set, 12);
            Assert.AreEqual(LimbState.Sound, set.Get(LimbPart.HandR));
        }

        [Test]
        public void FirstAid_Crippled_ClearsUntreated_LostStopsBleeding_SoundNoEffect()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.LegR, LimbState.Crippled, 0);
            Assert.IsTrue(LimbRules.FirstAid(set, LimbPart.LegR, true, false));
            Assert.IsFalse(set.IsUntreated(LimbPart.LegR));
            LimbRules.Tick(set, 50);
            Assert.IsFalse(set.IsPerm(LimbPart.LegR));
            set.Set(LimbPart.LegL, LimbState.Lost, 0);
            Assert.IsTrue(LimbRules.FirstAid(set, LimbPart.LegL, true, true));
            Assert.IsFalse(LimbRules.FirstAid(set, LimbPart.EyeR, true, true));
        }

        [Test]
        public void Hospital_TreatCrippledToHurt_NotPermNotLost()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.LegR, LimbState.Crippled, 0);
            Assert.IsTrue(LimbRules.HospitalTreat(set, LimbPart.LegR, 20));
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.LegR));
            Assert.AreEqual(20, set.SinceTime(LimbPart.LegR));
            Assert.IsFalse(LimbRules.HospitalTreat(set, LimbPart.LegR, 21));
            LimbSet perm = new LimbSet();
            perm.Set(LimbPart.LegR, LimbState.Crippled, 0);
            perm.SetPerm(LimbPart.LegR, true);
            Assert.IsFalse(LimbRules.HospitalTreat(perm, LimbPart.LegR, 21));
            Assert.IsFalse(LimbRules.HospitalTreat(Make((LimbPart.LegR, LimbState.Lost)), LimbPart.LegR, 21));
        }

        [Test]
        public void Hospital_CrutchAndWheelchairOffers()
        {
            LimbSet set = new LimbSet();
            Assert.IsFalse(LimbRules.HospitalGivesCrutch(set));
            set.Set(LimbPart.LegL, LimbState.Hurt, 0);
            Assert.IsTrue(LimbRules.HospitalGivesCrutch(set));
            set.HasCrutch = true;
            Assert.IsFalse(LimbRules.HospitalGivesCrutch(set));
            Assert.IsFalse(LimbRules.HospitalGivesWheelchair(set));
            LimbSet legs = Make((LimbPart.LegR, LimbState.Lost), (LimbPart.LegL, LimbState.Lost));
            Assert.IsTrue(LimbRules.HospitalGivesWheelchair(legs));
            legs.HasWheelchair = true;
            Assert.IsFalse(LimbRules.HospitalGivesWheelchair(legs));
            Assert.IsFalse(LimbRules.HospitalGivesWheelchair(Make((LimbPart.LegR, LimbState.Lost))));
        }

        [Test]
        public void Clone_IsIndependent_AndSummary()
        {
            LimbSet set = Make((LimbPart.HandR, LimbState.Hurt), (LimbPart.LegL, LimbState.Lost));
            set.HasCrutch = true;
            set.SetAid(LimbPart.LegL, LimbAid.Peg);
            LimbSet copy = set.Clone();
            copy.Set(LimbPart.HandR, LimbState.Lost, 4);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.HandR));
            Assert.IsTrue(copy.HasCrutch);
            Assert.AreEqual(LimbAid.Peg, copy.AidOf(LimbPart.LegL));
            Assert.AreEqual("Sound", LimbRules.LegacySummary(new LimbSet()));
            Assert.AreEqual("HandR:Hurt LegL:Lost", LimbRules.LegacySummary(set));
        }

        [Test]
        public void Set_TongueCrippled_NormalizedToHurt_PartyLostToCrippled()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.Tongue, LimbState.Crippled, 0);
            Assert.AreEqual(LimbState.Hurt, set.Get(LimbPart.Tongue));
            LimbSet party = new LimbSet();
            party.IsParty = true;
            party.Set(LimbPart.ArmR, LimbState.Lost, 0);
            Assert.AreEqual(LimbState.Crippled, party.Get(LimbPart.ArmR));
            Assert.AreEqual(LimbState.Sound, party.Get(LimbPart.HandR));
        }
    }
}
