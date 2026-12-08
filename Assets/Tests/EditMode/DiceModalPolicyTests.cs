using NUnit.Framework;
using SCoW.Core.Rules;

namespace SCoW.Tests
{
public class DiceModalPolicyTests
{
    [Test]
    public void Normal_NoModal()
    {
        Assert.IsFalse(DiceModalPolicy.WantsModal(false, true, false));
    }

    [Test]
    public void Classic_Modal()
    {
        Assert.IsTrue(DiceModalPolicy.WantsModal(true, true, false));
    }

    [Test]
    public void PanelBattle_Modal()
    {
        Assert.IsTrue(DiceModalPolicy.WantsModal(false, false, false));
    }

    [Test]
    public void Madness_Modal()
    {
        Assert.IsTrue(DiceModalPolicy.WantsModal(false, true, true));
    }
}
}
