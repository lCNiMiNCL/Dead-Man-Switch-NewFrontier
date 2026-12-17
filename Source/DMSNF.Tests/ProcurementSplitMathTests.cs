using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class ProcurementSplitMathTests
{
    [Fact]
    public void ClampTriplet_AlreadyBalanced_StaysUnchanged()
    {
        int a = 100;
        int b = 0;
        int c = 0;

        ProcurementSplitMath.ClampTriplet(ref a, ref b, ref c);

        Assert.Equal(100, a);
        Assert.Equal(0, b);
        Assert.Equal(0, c);
    }

    [Fact]
    public void ClampTriplet_ClampsOutOfRangeValues()
    {
        int a = 120;
        int b = -10;
        int c = 30;

        ProcurementSplitMath.ClampTriplet(ref a, ref b, ref c);

        Assert.InRange(a, 0, 100);
        Assert.InRange(b, 0, 100);
        Assert.InRange(c, 0, 100);
        Assert.Equal(100, a + b + c);
    }

    [Fact]
    public void ClampTriplet_AllZero_FallsBackToDefaultSplit()
    {
        int a = 0;
        int b = 0;
        int c = 0;

        ProcurementSplitMath.ClampTriplet(ref a, ref b, ref c);

        Assert.Equal(50, a);
        Assert.Equal(30, b);
        Assert.Equal(20, c);
    }

    [Fact]
    public void ClampTriplet_AlwaysSumsToOneHundred()
    {
        for (int a = -20; a <= 120; a += 7)
        {
            for (int b = -20; b <= 120; b += 11)
            {
                int x = a;
                int y = b;
                int z = 40;

                ProcurementSplitMath.ClampTriplet(ref x, ref y, ref z);

                Assert.Equal(100, x + y + z);
                Assert.InRange(x, 0, 100);
                Assert.InRange(y, 0, 100);
                Assert.InRange(z, 0, 100);
            }
        }
    }

    [Fact]
    public void AdjustPrimary_IncreasesPrimaryAndRebalancesOthers()
    {
        int primary = 50;
        int otherA = 30;
        int otherB = 20;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, 10);

        Assert.Equal(60, primary);
        Assert.Equal(100, primary + otherA + otherB);
        Assert.InRange(otherA, 0, 40);
        Assert.InRange(otherB, 0, 40);
    }

    [Fact]
    public void AdjustPrimary_DecreaseToZero_GivesRemainderToOthers()
    {
        int primary = 50;
        int otherA = 30;
        int otherB = 20;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, -50);

        Assert.Equal(0, primary);
        Assert.Equal(100, otherA + otherB);
        Assert.InRange(otherA, 0, 100);
        Assert.InRange(otherB, 0, 100);
    }

    [Fact]
    public void AdjustPrimary_WhenOthersZero_SplitsEvenly()
    {
        int primary = 100;
        int otherA = 0;
        int otherB = 0;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, -40);

        Assert.Equal(60, primary);
        Assert.Equal(40, otherA + otherB);
    }


    [Fact]
    public void AdjustPrimary_LargeIncrease_ClampsToHundred()
    {
        int primary = 80;
        int otherA = 10;
        int otherB = 10;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, 100);

        Assert.Equal(100, primary);
        Assert.Equal(0, otherA + otherB);
    }

    [Fact]
    public void AdjustPrimary_LargeDecrease_ClampsToZero()
    {
        int primary = 20;
        int otherA = 40;
        int otherB = 40;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, -100);

        Assert.Equal(0, primary);
        Assert.Equal(100, otherA + otherB);
    }
    [Fact]
    public void AdjustPrimary_DeterministicForSameInputs()
    {
        int primary = 45;
        int otherA = 35;
        int otherB = 20;

        ProcurementSplitMath.AdjustPrimary(ref primary, ref otherA, ref otherB, 10);

        Assert.Equal(55, primary);
        Assert.Equal(29, otherA);
        Assert.Equal(16, otherB);
        Assert.Equal(100, primary + otherA + otherB);
    }

}
