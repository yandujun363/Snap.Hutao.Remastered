using Snap.Hutao.Remastered.ViewModel.Guide;

namespace Snap.Hutao.Remastered.Test.RuntimeBehavior;

[TestClass]
public sealed class GuideNavigationTest
{
    [TestMethod]
    public void MaterialIsTheLastInteractiveStep()
    {
        Assert.IsFalse(GuideNavigation.IsFinalStep((uint)GuideState.CommonSetting));
        Assert.IsFalse(GuideNavigation.IsFinalStep((uint)GuideState.StaticResource));
        Assert.IsTrue(GuideNavigation.IsFinalStep((uint)GuideState.Material));
        Assert.IsTrue(GuideNavigation.IsFinalStep((uint)GuideState.Completed));
    }

    [TestMethod]
    public void ResourceStepSitsBetweenCommonSettingsAndMaterial()
    {
        Assert.AreEqual((uint)GuideState.StaticResource, GuideNavigation.Next((uint)GuideState.CommonSetting));
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.Next((uint)GuideState.StaticResource));
        Assert.AreEqual((uint)GuideState.Completed, GuideNavigation.Next((uint)GuideState.Material));
    }

    [TestMethod]
    public void CompletedStateCollapsesOntoTheMaterialStep()
    {
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.VisibleState((uint)GuideState.Completed));
        Assert.AreEqual(GuideNavigation.StepIndex((uint)GuideState.Material), GuideNavigation.StepIndex((uint)GuideState.Completed));
    }

    [TestMethod]
    [DataRow((uint)0)]
    [DataRow((uint)1)]
    [DataRow((uint)4)]
    public void KnownStepsKeepTheirIndex(uint state)
    {
        Assert.AreEqual(state, GuideNavigation.Normalize(state));
        Assert.AreEqual((int)state, GuideNavigation.StepIndex(state));
    }

    [TestMethod]
    public void OutOfRangeStateIsClampedInsteadOfThrowing()
    {
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.Normalize(uint.MaxValue));
        Assert.AreEqual((uint)GuideState.Material, GuideNavigation.VisibleState(uint.MaxValue));
        Assert.AreEqual(GuideNavigation.StepIndex((uint)GuideState.Material), GuideNavigation.StepIndex(uint.MaxValue));
    }
}
