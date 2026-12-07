using NUnit.Framework;
using SCoW.Core.Rules;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L0 ⑨: LimbSpriteTable.ResolveVisual(LimbLoss.md 5-2·5-3). near = 오른쪽(임시, Q-LIMB-16).</summary>
    public sealed class LimbSpriteTests
    {
        private static LimbSet Lost(params LimbPart[] parts)
        {
            LimbSet set = new LimbSet();
            for (int i = 0; i < parts.Length; i++)
            {
                set.Set(parts[i], LimbState.Lost, 0);
            }
            return set;
        }

        private static void AssertExact(string key, LimbSet set)
        {
            LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Idle);
            Assert.AreEqual(key, v.SetKey);
            Assert.IsTrue(v.Exact, key);
            Assert.AreEqual(0, v.Uncovered, key);
            Assert.IsTrue(LimbSpriteTable.HasSet(key));
        }

        [Test]
        public void FifteenSets_Exact()
        {
            Assert.AreEqual(15, LimbSpriteTable.SetCount);
            AssertExact("Sound", new LimbSet());
            AssertExact("ArmsOut", Lost(LimbPart.ArmR, LimbPart.ArmL));
            AssertExact("ArmN", Lost(LimbPart.ArmR));
            AssertExact("LegB_N", Lost(LimbPart.LegR));
            AssertExact("LegB_F", Lost(LimbPart.LegL));
            LimbSet an = Lost(LimbPart.LegR);
            an.HasCrutch = true;
            AssertExact("LegA_N", an);
            LimbSet af = Lost(LimbPart.LegL);
            af.HasCrutch = true;
            AssertExact("LegA_F", af);
            AssertExact("LegC", Lost(LimbPart.LegR, LimbPart.LegL));
            LimbSet w = Lost(LimbPart.LegR, LimbPart.LegL);
            w.HasWheelchair = true;
            AssertExact("LegW", w);
            AssertExact("ArmLeg_B", Lost(LimbPart.ArmR, LimbPart.LegR));
            AssertExact("HandLeg_B", Lost(LimbPart.HandR, LimbPart.LegR));
            AssertExact("HandN", Lost(LimbPart.HandR));
            AssertExact("HandF", Lost(LimbPart.HandL));
            AssertExact("ArmF", Lost(LimbPart.ArmL));
            LimbSet al = Lost(LimbPart.ArmL, LimbPart.LegL);
            al.HasCrutch = true;
            AssertExact("ArmLeg_A_F", al);
        }

        [Test]
        public void AddedSets_AppendedAfterExisting_OrderUnchanged()
        {
            string[] old = { "Sound", "ArmsOut", "ArmN", "LegB_N", "LegB_F", "LegA_N", "LegA_F", "LegC", "LegW", "ArmLeg_B", "HandLeg_B" };
            for (int i = 0; i < old.Length; i++)
            {
                Assert.AreEqual(old[i], LimbSpriteTable.SetKeyAt(i));
            }
        }

        [Test]
        public void RunGait_ArmAndHandSets_HaveRun()
        {
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(Lost(LimbPart.ArmR), Gait.Run).Gait);
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(Lost(LimbPart.ArmL), Gait.Run).Gait);
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(Lost(LimbPart.HandR), Gait.Run).Gait);
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(Lost(LimbPart.HandL), Gait.Run).Gait);
            LimbSet al = Lost(LimbPart.ArmL, LimbPart.LegL);
            al.HasCrutch = true;
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(al, Gait.Run).Gait);
        }

        [Test]
        public void HurtCrippledAndItemsOnly_AreSound()
        {
            LimbSet set = new LimbSet();
            set.Set(LimbPart.ArmR, LimbState.Crippled, 0);
            set.Set(LimbPart.HandL, LimbState.Hurt, 0);
            set.Set(LimbPart.LegR, LimbState.Crippled, 0);
            set.Set(LimbPart.EyeR, LimbState.Lost, 0);
            set.Set(LimbPart.Tongue, LimbState.Lost, 0);
            set.HasCrutch = true;
            set.HasWheelchair = true;
            LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Run);
            Assert.AreEqual("Sound", v.SetKey);
            Assert.IsTrue(v.Exact);
            Assert.AreEqual(Gait.Run, v.Gait);
        }

        [Test]
        public void SingleHand_NearUsesHandN_FarUsesHandF()
        {
            LimbVisual near = LimbSpriteTable.ResolveVisual(Lost(LimbPart.HandR), Gait.Idle);
            Assert.AreEqual("HandN", near.SetKey);
            Assert.IsTrue(near.Exact);
            LimbVisual far = LimbSpriteTable.ResolveVisual(Lost(LimbPart.HandL), Gait.Idle);
            Assert.AreEqual("HandF", far.SetKey);
            Assert.IsTrue(far.Exact);
            Assert.AreEqual("ArmF", LimbSpriteTable.ResolveVisual(Lost(LimbPart.ArmL), Gait.Idle).SetKey);
        }

        [Test]
        public void LegWithCrutchOwned_FarLegUsesLegA_F_And_WithoutCrutchUsesB()
        {
            LimbSet set = Lost(LimbPart.LegL);
            Assert.AreEqual("LegB_F", LimbSpriteTable.ResolveVisual(set, Gait.Idle).SetKey);
            set.HasCrutch = true;
            Assert.AreEqual("LegA_F", LimbSpriteTable.ResolveVisual(set, Gait.Idle).SetKey);
        }

        [Test]
        public void ArmsLostAndLeg_PrefersLegMatch_Uncovered1()
        {
            LimbVisual v = LimbSpriteTable.ResolveVisual(Lost(LimbPart.ArmR, LimbPart.ArmL, LimbPart.LegR), Gait.Idle);
            Assert.AreEqual(1, v.Uncovered);
            Assert.IsFalse(v.Exact);
            Assert.AreEqual("ArmLeg_B", v.SetKey);
        }

        [Test]
        public void BothLegsAndArm_Uncovered1_LegWWhenWheelchair()
        {
            LimbSet set = Lost(LimbPart.LegR, LimbPart.LegL, LimbPart.ArmR);
            LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Idle);
            Assert.AreEqual(1, v.Uncovered);
            Assert.AreEqual("LegC", v.SetKey);
            set.HasWheelchair = true;
            Assert.AreEqual("LegW", LimbSpriteTable.ResolveVisual(set, Gait.Idle).SetKey);
        }

        [Test]
        public void WheelchairWithArmLost_PicksLegW()
        {
            LimbSet set = Lost(LimbPart.LegR, LimbPart.LegL, LimbPart.ArmL);
            set.HasWheelchair = true;
            LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Idle);
            Assert.AreEqual("LegW", v.SetKey);
            Assert.AreEqual(1, v.Uncovered);
        }

        [Test]
        public void GaitFallbackChain()
        {
            LimbSet sound = new LimbSet();
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(sound, Gait.Run).Gait);
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(sound, Gait.Fast).Gait);
            Assert.AreEqual(Gait.Idle, LimbSpriteTable.ResolveVisual(sound, Gait.Idle).Gait);
            LimbSet b = Lost(LimbPart.LegR);
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(b, Gait.Run).Gait);
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(b, Gait.Fast).Gait);
            b.HasCrutch = true;
            Assert.AreEqual(Gait.Fast, LimbSpriteTable.ResolveVisual(b, Gait.Run).Gait);
            Assert.AreEqual(Gait.Fast, LimbSpriteTable.ResolveVisual(b, Gait.Fast).Gait);
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(b, Gait.Walk).Gait);
            Assert.AreEqual(Gait.Run, LimbSpriteTable.ResolveVisual(Lost(LimbPart.ArmR), Gait.Run).Gait);
            Assert.AreEqual(Gait.Walk, LimbSpriteTable.ResolveVisual(Lost(LimbPart.LegR, LimbPart.LegL), Gait.Run).Gait);
        }

        [Test]
        public void HasSet_UnknownKey_IsFalse()
        {
            Assert.IsFalse(LimbSpriteTable.HasSet("Nope"));
            Assert.IsFalse(LimbSpriteTable.HasSet(null));
        }

        // 브루트포스 오라클: 손·팔·다리 6비트 64조합 x 목발·휠체어 4조합.
        // 세트별 가린 부위(팔을 가리면 같은 쪽 손도)를 이 테스트가 따로 적어 두고, Uncovered 최소값·포함 여부를 대조한다.
        private static readonly LimbPart[] Bits =
        {
            LimbPart.HandR, LimbPart.HandL, LimbPart.ArmR, LimbPart.ArmL, LimbPart.LegR, LimbPart.LegL,
        };

        private static LimbPart[] Cover(string key)
        {
            switch (key)
            {
                case "Sound": return new LimbPart[0];
                case "ArmsOut": return new[] { LimbPart.ArmR, LimbPart.ArmL, LimbPart.HandR, LimbPart.HandL };
                case "ArmN": return new[] { LimbPart.ArmR, LimbPart.HandR };
                case "LegB_N":
                case "LegA_N": return new[] { LimbPart.LegR };
                case "LegB_F":
                case "LegA_F": return new[] { LimbPart.LegL };
                case "LegC":
                case "LegW": return new[] { LimbPart.LegR, LimbPart.LegL };
                case "ArmLeg_B": return new[] { LimbPart.ArmR, LimbPart.HandR, LimbPart.LegR };
                case "HandLeg_B": return new[] { LimbPart.HandR, LimbPart.LegR };
                case "HandN": return new[] { LimbPart.HandR };
                case "HandF": return new[] { LimbPart.HandL };
                case "ArmF": return new[] { LimbPart.ArmL, LimbPart.HandL };
                case "ArmLeg_A_F": return new[] { LimbPart.ArmL, LimbPart.HandL, LimbPart.LegL };
                default: return null;
            }
        }

        private static bool Contains(LimbPart[] list, LimbPart p)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == p)
                {
                    return true;
                }
            }
            return false;
        }

        private static int UncoveredBy(LimbSet set, LimbPart[] covered)
        {
            int n = 0;
            for (int i = 0; i < Bits.Length; i++)
            {
                LimbPart p = Bits[i];
                if (set.Get(p) != LimbState.Lost)
                {
                    continue;
                }
                // 팔 Lost 의 연쇄 손은 팔 하나로 센다
                if (p == LimbPart.HandR && set.Get(LimbPart.ArmR) == LimbState.Lost)
                {
                    continue;
                }
                if (p == LimbPart.HandL && set.Get(LimbPart.ArmL) == LimbState.Lost)
                {
                    continue;
                }
                if (!Contains(covered, p))
                {
                    n++;
                }
            }
            return n;
        }

        [Test]
        public void BruteForce_AllMasksAndItems_MatchOracle()
        {
            int checkedCount = 0;
            for (int mask = 0; mask < 64; mask++)
            {
                for (int item = 0; item < 4; item++)
                {
                    LimbSet set = new LimbSet();
                    for (int b = 0; b < 6; b++)
                    {
                        if ((mask & (1 << b)) != 0)
                        {
                            set.Set(Bits[b], LimbState.Lost, 0);
                        }
                    }
                    set.HasCrutch = (item & 1) != 0;
                    set.HasWheelchair = (item & 2) != 0;
                    int min = int.MaxValue;
                    for (int s = 0; s < LimbSpriteTable.SetCount; s++)
                    {
                        int u = UncoveredBy(set, Cover(LimbSpriteTable.SetKeyAt(s)));
                        min = u < min ? u : min;
                    }
                    string label = "mask " + mask + " item " + item;
                    LimbVisual v = LimbSpriteTable.ResolveVisual(set, Gait.Walk);
                    Assert.AreEqual(min, v.Uncovered, label);
                    LimbPart[] cover = Cover(v.SetKey);
                    Assert.IsNotNull(cover, label);
                    Assert.AreEqual(min, UncoveredBy(set, cover), label);
                    if (min == 0)
                    {
                        // 잃은 부위가 다시 보이는 세트는 고르지 않는다
                        for (int b = 0; b < 6; b++)
                        {
                            if (set.Get(Bits[b]) == LimbState.Lost)
                            {
                                Assert.IsTrue(Contains(cover, Bits[b]), label + " " + Bits[b]);
                            }
                        }
                    }
                    Assert.AreEqual(Gait.Walk, v.Gait, label);
                    checkedCount++;
                }
            }
            Assert.AreEqual(256, checkedCount);
        }

        [Test]
        public void FacingLeft_MirrorsNearFar()
        {
            // 오른손 Lost: 오른쪽을 보면 near 손 -> HandN, 왼쪽을 보면 far 손 -> HandF
            LimbSet set = Lost(LimbPart.HandR);
            Assert.AreEqual("HandN", LimbSpriteTable.ResolveVisual(set, Gait.Idle, false).SetKey);
            Assert.AreEqual("HandF", LimbSpriteTable.ResolveVisual(set, Gait.Idle, true).SetKey);
            // 왼다리 Lost: 오른쪽을 보면 far 다리, 왼쪽을 보면 near 다리
            LimbSet leg = Lost(LimbPart.LegL);
            Assert.AreEqual("LegB_F", LimbSpriteTable.ResolveVisual(leg, Gait.Idle, false).SetKey);
            Assert.AreEqual("LegB_N", LimbSpriteTable.ResolveVisual(leg, Gait.Idle, true).SetKey);
            // 기본 오버로드 = 오른쪽을 봄
            Assert.AreEqual(LimbSpriteTable.ResolveVisual(leg, Gait.Walk).SetKey, LimbSpriteTable.ResolveVisual(leg, Gait.Walk, false).SetKey);
        }

        [Test]
        public void FacingLeft_SoundAndBothSidesUnchanged()
        {
            Assert.AreEqual("Sound", LimbSpriteTable.ResolveVisual(new LimbSet(), Gait.Idle, true).SetKey);
            LimbSet both = Lost(LimbPart.LegR, LimbPart.LegL);
            Assert.AreEqual(LimbSpriteTable.ResolveVisual(both, Gait.Walk, false).SetKey, LimbSpriteTable.ResolveVisual(both, Gait.Walk, true).SetKey);
        }
    }
}
