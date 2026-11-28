using Snap.Hutao.Remastered.ViewModel.Guide;

namespace Snap.Hutao.Remastered.Test.RuntimeBehavior;

[TestClass]
public sealed class GuideNavigationTest
{
    [TestMethod]
    public void MaterialIsTheLastVisibleStep()
    {
        Assert.IsFalse(GuideNavigation.IsFinalStep((uint)GuideState.CommonSetting));
        Assert.IsTrue(GuideNavigation.IsFinalStep((uint)GuideState.Material));
        Assert.IsTrue(GuideNavigation.IsFinalStep((uint)GuideState.Completed));
    }

    [TestMethod]
    public void CompletedStateCollapsesOntoTheMaterialStep()
    {
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.VisibleState((uint)GuideState.Completed));
        Assert.AreEqual((uint)GuideState.Completed, GuideNavigation.Normalize((uint)GuideState.Completed));
    }

    [TestMethod]
    [DataRow((uint)0)]
    [DataRow((uint)1)]
    [DataRow((uint)5)]
    public void KnownStepsKeepTheirIndex(uint state)
    {
        Assert.AreEqual(state, GuideNavigation.Normalize(state));
        Assert.AreEqual((int)state, GuideNavigation.StepIndex(state));
    }

    [TestMethod]
    public void OutOfRangeStateIsClampedInsteadOfThrowing()
    {
        Assert.AreEqual((uint)GuideState.Completed, GuideNavigation.Normalize(uint.MaxValue));
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.VisibleState(uint.MaxValue));
        Assert.AreEqual((int)GuideState.Material, GuideNavigation.StepIndex(uint.MaxValue));
    }
}
