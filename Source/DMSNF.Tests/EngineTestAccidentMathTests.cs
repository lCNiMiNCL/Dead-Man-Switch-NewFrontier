using DMSNF.SpaceProject.EngineTesting;

namespace DMSNF.Tests;

public class EngineTestAccidentMathTests
{
    [Theory]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void FireIsZeroInGreenZone(float charge)
    {
        Assert.Equal(0f, EngineTestAccidentMath.FireChance(charge));
    }

    [Fact]
    public void FireReachesQuarterCapAtYellowTop()
    {
        Assert.Equal(0.10f, EngineTestAccidentMath.FireChance(1.5f), 4);
    }

    [Fact]
    public void FireReachesCapAtMaxCharge()
    {
        Assert.Equal(EngineTestAccidentMath.FireCap, EngineTestAccidentMath.FireChance(2f), 4);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.25f)]
    [InlineData(1.5f)]
    public void ExplosionIsZeroUntilRedZone(float charge)
    {
        Assert.Equal(0f, EngineTestAccidentMath.ExplosionChance(charge));
    }

    [Fact]
    public void ExplosionReachesCapAtMaxCharge()
    {
        Assert.Equal(EngineTestAccidentMath.ExplosionCap, EngineTestAccidentMath.ExplosionChance(2f), 4);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(1.89f)]
    public void SeparationIsZeroBelowThreshold(float charge)
    {
        Assert.Equal(0f, EngineTestAccidentMath.SeparationChance(charge));
    }

    [Fact]
    public void SeparationReachesCapAtMaxCharge()
    {
        Assert.Equal(EngineTestAccidentMath.SeparationCap, EngineTestAccidentMath.SeparationChance(2f), 4);
    }

    [Fact]
    public void TotalAtMaxChargeMatchesDesign()
    {
        float total = EngineTestAccidentMath.TotalChance(2f);
        Assert.Equal(0.54f, total, 4);
    }

    [Fact]
    public void ChancesAreMonotonic()
    {
        float previous = -1f;
        for (float c = 0.5f; c <= 2.0001f; c += 0.05f)
        {
            float total = EngineTestAccidentMath.TotalChance(c);
            Assert.True(total >= previous, $"total chance dropped at charge {c}");
            previous = total;
        }
    }

    [Fact]
    public void RollBelowFireChanceIsFire()
    {
        Assert.Equal(EngineTestAccidentType.Fire, EngineTestAccidentMath.RollAccident(0.01f, 2f));
    }

    [Fact]
    public void RollInExplosionBandIsExplosion()
    {
        // 2.0 时火灾 40%、爆炸 10%、脱落 4%：0.45 落在爆炸带。
        Assert.Equal(EngineTestAccidentType.Explosion, EngineTestAccidentMath.RollAccident(0.45f, 2f));
    }

    [Fact]
    public void RollInSeparationBandIsSeparation()
    {
        // 0.52 落在 0.50..0.54 的脱落带。
        Assert.Equal(EngineTestAccidentType.Separation, EngineTestAccidentMath.RollAccident(0.52f, 2f));
    }

    [Fact]
    public void HighRollIsNoAccident()
    {
        Assert.Equal(EngineTestAccidentType.None, EngineTestAccidentMath.RollAccident(0.99f, 2f));
        Assert.Equal(EngineTestAccidentType.None, EngineTestAccidentMath.RollAccident(0f, 0.9f));
    }

    [Theory]
    [InlineData(1.62f, 1.60f)]
    [InlineData(1.63f, 1.65f)]
    [InlineData(0.4f, 0.5f)]
    [InlineData(2.4f, 2f)]
    public void SnapChargeRoundsToStepAndClamps(float input, float expected)
    {
        Assert.Equal(expected, EngineTestAccidentMath.SnapCharge(input, 0.5f, 2f, 0.05f), 4);
    }

    [Fact]
    public void ExplosionRadiusGrowsWithCharge()
    {
        Assert.Equal(0f, EngineTestAccidentMath.ExplosionRadius(1.5f));
        Assert.Equal(2f, EngineTestAccidentMath.ExplosionRadius(1.5001f), 3);
        Assert.Equal(4f, EngineTestAccidentMath.ExplosionRadius(2f), 3);
    }

    [Fact]
    public void SeparationCrashDelayShrinksWithCharge()
    {
        Assert.True(
            EngineTestAccidentMath.SeparationCrashDelayTicks(1.9f)
            > EngineTestAccidentMath.SeparationCrashDelayTicks(2f));
    }
}
