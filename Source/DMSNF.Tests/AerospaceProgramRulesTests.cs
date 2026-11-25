using DMSNF.SpaceResearch;

namespace DMSNF.Tests;

public class AerospaceProgramRulesTests
{
    [Fact]
    public void ValidTestStandActivityReturnsNone()
    {
        Assert.Equal(
            AerospaceStartBlock.None,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, 1000f, 100f));
    }

    [Fact]
    public void InvalidActivityReturnsInvalid()
    {
        Assert.Equal(
            AerospaceStartBlock.Invalid,
            AerospaceProgramRules.GetStartBlock(false, true, false, true, 1000f, 100f));
    }

    [Fact]
    public void ExternalActivityIsNotStartable()
    {
        Assert.Equal(
            AerospaceStartBlock.NotStartable,
            AerospaceProgramRules.GetStartBlock(true, false, false, true, 1000f, 0f));
    }

    [Fact]
    public void RunningOperationBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.Busy,
            AerospaceProgramRules.GetStartBlock(true, true, true, true, 1000f, 100f));
    }

    [Fact]
    public void MissingResearchBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.ResearchMissing,
            AerospaceProgramRules.GetStartBlock(true, true, false, false, 1000f, 100f));
    }

    [Fact]
    public void InsufficientFuelBlocksStart()
    {
        Assert.Equal(
            AerospaceStartBlock.FuelMissing,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, 99f, 100f));
    }

    [Fact]
    public void FuelToleranceAllowsNearlyEnoughFuel()
    {
        Assert.Equal(
            AerospaceStartBlock.None,
            AerospaceProgramRules.GetStartBlock(true, true, false, true, 99.999f, 100f));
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
