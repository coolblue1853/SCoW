using System.Collections.Generic;
using NUnit.Framework;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    public sealed class UiTermsTests
    {
        [TearDown]
        public void TearDown()
        {
            UiTerms.Resolver = null;
        }

        [Test]
        public void KeysAreUniqueAndFilled()
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (UiTerm t in UiTermTable.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(t.Key), "빈 키");
                Assert.IsTrue(seen.Add(t.Key), "중복 키 " + t.Key);
                Assert.IsFalse(string.IsNullOrEmpty(t.En), "영문 없음 " + t.Key);
                Assert.IsFalse(string.IsNullOrEmpty(t.Ko), "한글 없음 " + t.Key);
            }
        }

        [Test]
        public void PlaceholdersMatchBetweenLanguages()
        {
            foreach (UiTerm t in UiTermTable.All)
            {
                for (int i = 0; i < 3; i++)
                {
                    string p = "{" + i + "}";
                    Assert.AreEqual(t.En.Contains(p), t.Ko.Contains(p), "자리표시자 " + p + " 불일치 " + t.Key);
                }
            }
        }

        [Test]
        public void WithoutResolverEveryTermEqualsEnglish()
        {
            UiTerms.Resolver = null;
            foreach (UiTerm t in UiTermTable.All)
            {
                Assert.AreEqual(t.En, UiTerms.Get(t.Key), t.Key);
            }
        }

        [Test]
        public void EmptyResolverResultFallsBackToEnglish()
        {
            UiTerms.Resolver = (t, legacy) => null;
            Assert.AreEqual("Hurt", UiTerms.Get("Limb_State_Hurt"));
            UiTerms.Resolver = (t, legacy) => string.Empty;
            Assert.AreEqual("Hurt", UiTerms.Get("Limb_State_Hurt"));
        }

        [Test]
        public void ResolverCanPickKoreanAndLegacyFlagPasses()
        {
            bool sawLegacy = false;
            UiTerms.Resolver = (t, legacy) =>
            {
                sawLegacy = legacy;
                return t.Ko;
            };
            Assert.AreEqual("부상", UiTerms.Get("Limb_State_Hurt", true));
            Assert.IsTrue(sawLegacy);
        }

        [Test]
        public void FormatFillsPlaceholdersAndUnknownKeyReturnsKey()
        {
            Assert.AreEqual("Shock: SAN -3", UiTerms.Format("Limb_Toast_Shock", 3));
            Assert.AreEqual("Treat R.Arm (fee 4)", UiTerms.Format("Limb_Clinic_Treat", "R.Arm", 4));
            Assert.AreEqual("Damage: 2-6", UiTerms.Format("Battle_Tip_Damage", 2, 6));
            Assert.AreEqual("No_Such_Key", UiTerms.Get("No_Such_Key"));
        }

        [Test]
        public void OldHardcodedEnglishIsPreserved()
        {
            Assert.AreEqual("Recover 5 SAN, no roll. Twice per battle.", UiTerms.Get("Battle_Act_Breathe_Tip"));
            Assert.AreEqual("Kate's clinic", UiTerms.Get("Limb_Clinic_Title"));
            Assert.AreEqual("Kind+Target", UiTerms.Get("Set_Intent_KindTarget"));
            Assert.AreEqual("Down (2)", UiTerms.Format("Battle_Status_Down", 2));
        }
    }
}
