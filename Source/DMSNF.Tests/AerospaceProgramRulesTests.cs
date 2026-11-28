using DMSNF.SpaceProject.EngineTesting;

namespace DMSNF.Tests;

public class AerospaceProgramRulesTests
{
    [Fact]
    public void ValidTestStandActivityReturnsNone()
    {
        Assert.Equal(
            AerospaceStartBlock.None,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, false, true));
    }

    [Fact]
    public void InvalidActivityReturnsInvalid()
    {
        Assert.Equal(
            AerospaceStartBlock.Invalid,
            AerospaceProgramRules.GetStartBlock(false, true, false, true, false, true));
    }

    [Fact]
    public void ExternalActivityIsNotStartable()
    {
        Assert.Equal(
            AerospaceStartBlock.NotStartable,
            AerospaceProgramRules.GetStartBlock(true, false, false, true, false, true));
    }

    [Fact]
    public void RunningOperationBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.Busy,
            AerospaceProgramRules.GetStartBlock(true, true, true, true, false, true));
    }

    [Fact]
    public void MissingResearchBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.ResearchMissing,
            AerospaceProgramRules.GetStartBlock(true, true, false, false, false, true));
    }

    [Fact]
    public void RoofBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.Roofed,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, true, true));
    }

    [Fact]
    public void RoofIsCheckedBeforeLoading()
    {
        Assert.Equal(
            AerospaceStartBlock.Roofed,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, true, false));
    }

    [Fact]
    public void NotLoadedBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.NotLoaded,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, false, false));
    }

    [Theory]
    [InlineData(200, 0.5f, 100)]
    [InlineData(200, 1f, 200)]
    [InlineData(200, 1.65f, 330)]
    [InlineData(200, 2f, 400)]
    [InlineData(0, 2f, 0)]
    public void RequiredFuelScalesWithCharge(int fuelCost, float charge, int expected)
    {
        Assert.Equal(expected, AerospaceProgramRules.RequiredFuel(fuelCost, charge));
    }

    [Theory]
    [InlineData(0, 330, 75, 75)]
    [InlineData(300, 330, 75, 30)]
    [InlineData(100, 100, 75, 0)]
    [InlineData(0, 330, 0, 330)]
    public void TripAmountNeverExceedsMissing(int loaded, int required, int cap, int expected)
    {
        Assert.Equal(expected, AerospaceProgramRules.TripAmount(loaded, required, cap));
    }

    [Fact]
    public void FullyLoadedNeedsAtLeastRequired()
    {
        Assert.True(AerospaceProgramRules.IsFullyLoaded(330, 330));
        Assert.True(AerospaceProgramRules.IsFullyLoaded(331, 330));
        Assert.False(AerospaceProgramRules.IsFullyLoaded(329, 330));
    }

    [Theory]
    [InlineData(0f, 6000f, 1f)]
    [InlineData(3000f, 6000f, 0.5f)]
    [InlineData(6000f, 6000f, 0f)]
    [InlineData(9000f, 6000f, 0f)]
    public void ProgressIsClamped(float workLeft, float totalWork, float expected)
    {
        Assert.Equal(expected, AerospaceProgramRules.GetProgress01(workLeft, totalWork), 3);
    }

    [Fact]
    public void ZeroTotalWorkIsTreatedAsComplete()
    {
        Assert.Equal(1f, AerospaceProgramRules.GetProgress01(100f, 0f));
    }

    [Fact]
    public void ApplyWorkNeverGoesNegative()
    {
        Assert.Equal(0f, AerospaceProgramRules.ApplyWork(100f, 250f));
        Assert.Equal(50f, AerospaceProgramRules.ApplyWork(100f, 50f));
        Assert.Equal(100f, AerospaceProgramRules.ApplyWork(100f, 0f));
    }
}
