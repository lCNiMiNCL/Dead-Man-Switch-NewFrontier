using DMSNF.SpaceProject.Program;

namespace DMSNF.Tests;

public class AerospaceProgramMathTests
{
    [Fact]
    public void FirstCompletionReturnsFullReward()
    {
        Assert.Equal(150f, AerospaceProgramMath.CalculateCompletionReward(150f, 0.5f, 0));
    }

    [Fact]
    public void RepeatedCompletionUsesGeometricDiminishing()
    {
        Assert.Equal(75f, AerospaceProgramMath.CalculateCompletionReward(150f, 0.5f, 1));
        Assert.Equal(37.5f, AerospaceProgramMath.CalculateCompletionReward(150f, 0.5f, 2));
        Assert.Equal(18.75f, AerospaceProgramMath.CalculateCompletionReward(150f, 0.5f, 3));
    }

    [Fact]
    public void ZeroOrNegativeInputsReturnNoReward()
    {
        Assert.Equal(0f, AerospaceProgramMath.CalculateCompletionReward(0f, 0.5f, 0));
        Assert.Equal(0f, AerospaceProgramMath.CalculateCompletionReward(150f, 0.5f, -1));
    }
}
