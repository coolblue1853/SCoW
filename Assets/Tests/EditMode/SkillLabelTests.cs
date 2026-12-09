using NUnit.Framework;
using SCoW.Core.Ui;

namespace SCoW.Tests
{
    public sealed class SkillLabelTests
    {
        [Test]
        public void RawKeysBecomeDisplayNames()
        {
            Assert.AreEqual("격투", SkillLabel.Of("martialArtsPoint", true));
            Assert.AreEqual("Martial Arts", SkillLabel.Of("martialArtsPoint", false));
            Assert.AreEqual("사격", SkillLabel.Of("MarkmenshipPoint", true));
            Assert.AreEqual("수영", SkillLabel.Of("Swin", true));
        }

        [Test]
        public void ModifierTailIsKept()
        {
            Assert.AreEqual("의학+20", SkillLabel.Of("Medicine+20", true));
            Assert.AreEqual("심리치료 / 2", SkillLabel.Of("Psychotherapy / 2", true));
        }

        [Test]
        public void UnknownAndEmptyPassThrough()
        {
            Assert.AreEqual("Unknown", SkillLabel.Of("Unknown", true));
            Assert.AreEqual(string.Empty, SkillLabel.Of(null, true));
        }
    }
}
