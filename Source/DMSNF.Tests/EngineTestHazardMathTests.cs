using DMSNF.SpaceResearch;

namespace DMSNF.Tests;

public class EngineTestHazardMathTests
{
    [Fact]
    public void FalloffIsFullAtCenterAndZeroAtRadius()
    {
        Assert.Equal(1f, EngineTestHazardMath.FalloffAt(0f, 6f));
        Assert.Equal(0.5f, EngineTestHazardMath.FalloffAt(3f, 6f));
        Assert.Equal(0f, EngineTestHazardMath.FalloffAt(6f, 6f));
    }

    [Fact]
    public void FalloffIsZeroOutsideRadiusOrWithInvalidRadius()
    {
        Assert.Equal(0f, EngineTestHazardMath.FalloffAt(9f, 6f));
        Assert.Equal(0f, EngineTestHazardMath.FalloffAt(1f, 0f));
        Assert.Equal(0f, EngineTestHazardMath.FalloffAt(1f, -2f));
    }

    [Fact]
    public void BurnDamageScalesWithDistance()
    {
        Assert.Equal(4f, EngineTestHazardMath.BurnDamagePerSecondAt(0f, 8f, 4f));
        Assert.Equal(2f, EngineTestHazardMath.BurnDamagePerSecondAt(4f, 8f, 4f));
        Assert.Equal(0f, EngineTestHazardMath.BurnDamagePerSecondAt(8f, 8f, 4f));
        Assert.Equal(0f, EngineTestHazardMath.BurnDamagePerSecondAt(0f, 8f, 0f));
        Assert.Equal(0f, EngineTestHazardMath.BurnDamagePerSecondAt(0f, 8f, -1f));
    }

    [Fact]
    public void DamagePerIntervalConvertsSecondsToTicks()
    {
        Assert.Equal(1f, EngineTestHazardMath.DamagePerInterval(1f, 60));
        Assert.Equal(2f, EngineTestHazardMath.DamagePerInterval(1f, 120));
        Assert.Equal(0.5f, EngineTestHazardMath.DamagePerInterval(2f, 15));
        Assert.Equal(0f, EngineTestHazardMath.DamagePerInterval(1f, 0));
        Assert.Equal(0f, EngineTestHazardMath.DamagePerInterval(0f, 60));
    }

    [Fact]
    public void HeatEnergyPerIntervalConvertsSecondsToTicks()
    {
        Assert.Equal(120f, EngineTestHazardMath.HeatEnergyPerInterval(120f, 60));
        Assert.Equal(240f, EngineTestHazardMath.HeatEnergyPerInterval(120f, 120));
        Assert.Equal(0f, EngineTestHazardMath.HeatEnergyPerInterval(120f, 0));
        Assert.Equal(0f, EngineTestHazardMath.HeatEnergyPerInterval(-5f, 60));
    }

    [Fact]
    public void SmokeRateIsDenseAtIgnitionSteadyInMiddleAndThinAtTail()
    {
        Assert.Equal(2f, EngineTestHazardMath.SmokeRateAt(0f, 0.5f));
        Assert.Equal(0.5f, EngineTestHazardMath.SmokeRateAt(0.5f, 0.5f));
        Assert.Equal(0.325f, EngineTestHazardMath.SmokeRateAt(0.95f, 0.5f), 4);
        Assert.Equal(0.15f, EngineTestHazardMath.SmokeRateAt(1f, 0.5f), 4);
        Assert.Equal(0f, EngineTestHazardMath.SmokeRateAt(0.5f, 0f));
        Assert.Equal(0.15f, EngineTestHazardMath.SmokeRateAt(1.5f, 0.5f), 4);
        Assert.Equal(2f, EngineTestHazardMath.SmokeRateAt(-0.5f, 0.5f));
    }
}
