using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class ProcurementPayoutMathTests
{
    [Fact]
    public void ComputeMilitaryGain_SmallContract_ReturnsGuaranteedOne()
    {
        long result = ProcurementPayoutMath.ComputeMilitaryGain(200, 20, 256);

        Assert.Equal(1L, result);
    }

    [Fact]
    public void ComputeMilitaryGain_ZeroPercent_ReturnsZero()
    {
        long result = ProcurementPayoutMath.ComputeMilitaryGain(1600, 0, 256);

        Assert.Equal(0L, result);
    }

    [Fact]
    public void ComputeMilitaryGain_NormalContract_UsesTruncatedQuotaConversion()
    {
        long result = ProcurementPayoutMath.ComputeMilitaryGain(20000, 20, 256);

        Assert.Equal(15L, result);
    }

    [Fact]
    public void ComputeQuotaGain_TruncatesToWholeQuotaPoints()
    {
        long result = ProcurementPayoutMath.ComputeQuotaGain(1600, 30);

        Assert.Equal(480L, result);
    }

    [Fact]
    public void ComputeQuotaGain_LargeValue_DoesNotOverflow()
    {
        long expected = (long)int.MaxValue * 30L / 100L;

        long result = ProcurementPayoutMath.ComputeQuotaGain(int.MaxValue, 30);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ComputeSilverGain_TruncatesToWholeSilver()
    {
        long result = ProcurementPayoutMath.ComputeSilverGain(1600, 50);

        Assert.Equal(800L, result);
    }
}
