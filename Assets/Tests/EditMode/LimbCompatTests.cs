using NUnit.Framework;
using SCoW.Core.Rules;
using SCoW.Core.Save;
using SCoW.Core.State;

namespace SCoW.Tests
{
    /// <summary>LIMB-1 L9: LIMB 도입 전(limb.* 키 없음) 구세이브 3종이 끔·결손 없음으로 열리고, 어떤 신체 손상 경로도 상태를 쓰지 않는지(메모리 내 SaveCodec, 슬롯 파일 미사용).</summary>
    public sealed class LimbCompatTests
    {
        private const string Early =
            "SCOW-STATE 1\nC\tdex\t60\nC\thp\t60\nC\tnowHP\t60\nC\tnowSan\t65\nC\tsan\t65\nC\tstr\t60\nC\ttimeCount\t0\nEND 7\n";

        private const string Mid =
            "SCOW-STATE 1\nF\tparty.albert.joined\nF\tstory.met_albert\nC\tdex\t60\nC\thp\t60\nC\tnowHP\t22\nC\tnowSan\t30\nC\tsan\t65\nC\tstr\t60\nC\ttimeCount\t14\nC\tweal\t41\nT\tnowPlace\tInSewer\nEND 11\n";

        private const string Late =
            "SCOW-STATE 1\nF\tparty.albert.joined\nF\tparty.maeve.joined\nF\tstory.ending\nF\tstory.met_albert\nC\tdex\t75\nC\thp\t70\nC\tnowHP\t3\nC\tnowSan\t9\nC\tsan\t70\nC\tstr\t65\nC\ttimeCount\t58\nC\tweal\t12\nT\tnowPlace\tOffice\nEND 13\n";

        private static readonly string[] Fixtures = { Early, Mid, Late };

        private static GameState Open(string text)
        {
            GameState s;
            Assert.AreEqual(SaveError.None, SaveCodec.TryDecodeState(text, out s));
            return s;
        }

        [Test]
        public void OldSaves_OpenOffAndAllSound()
        {
            for (int f = 0; f < Fixtures.Length; f++)
            {
                GameState s = Open(Fixtures[f]);
                Assert.AreEqual(LimbMode.Off, LimbStore.GetMode(s), "fixture " + f);
                Assert.IsFalse(LimbRuntime.IsOn(s), "fixture " + f);
                LimbSet set = LimbStore.Load(s);
                LimbSet party = LimbStore.LoadParty(s, "albert");
                for (int i = 0; i < LimbDefs.PartCount; i++)
                {
                    LimbPart p = (LimbPart)i;
                    Assert.AreEqual(LimbState.Sound, set.Get(p), "fixture " + f + " " + p);
                    Assert.AreEqual(LimbState.Sound, party.Get(p), "fixture " + f + " party " + p);
                }
                Assert.IsFalse(set.HasCrutch);
                Assert.IsFalse(set.HasWheelchair);
            }
        }

        [Test]
        public void OldSaves_OffModePathsPassThroughAndWriteNothing()
        {
            for (int f = 0; f < Fixtures.Length; f++)
            {
                GameState s = Open(Fixtures[f]);
                GameState before = s.Clone();
                Assert.AreEqual(0, LimbRuntime.SkillMod(s, "shoot", false));
                Assert.IsTrue(LimbRuntime.CanUse(s, ActionKind.Melee, 1));
                Assert.AreEqual(1f, LimbRuntime.SpeedFactor(s));
                Assert.AreEqual(1f, LimbRuntime.GaugeFactor(s));
                Assert.IsNull(LimbRuntime.BeginBattle(s));
                LimbRuntime.EndBattle(s, null);
                Assert.IsFalse(LimbRuntime.OnTimeAdvanced(s));
                Assert.IsFalse(LimbRuntime.StepPart(s, LimbPart.LegL, 2));
                Assert.IsTrue(before.Equals(s), "fixture " + f + " mutated");
                Assert.AreEqual(SaveCodec.EncodeState(before), SaveCodec.EncodeState(s));
            }
        }

        [Test]
        public void OldSaves_ReSaveWritesNoLimbKeys()
        {
            for (int f = 0; f < Fixtures.Length; f++)
            {
                GameState s = Open(Fixtures[f]);
                LimbStore.Save(s, LimbStore.Load(s));
                LimbStore.SaveParty(s, "albert", LimbStore.LoadParty(s, "albert"));
                Assert.AreEqual(Fixtures[f], SaveCodec.EncodeState(s), "fixture " + f);
            }
        }
    }
}
