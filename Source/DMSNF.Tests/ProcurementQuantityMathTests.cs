using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class ProcurementQuantityMathTests
{
    [Fact]
    public void ReduceRequiredToFit_NoReductionNeeded_ReturnsOriginal()
    {
        int result = ProcurementQuantityMath.ReduceRequiredToFit(10, 1500f, 2000, 50f);

        Assert.Equal(10, result);
    }

    [Fact]
    public void ReduceRequiredToFit_AlreadyAtMinimum_ReturnsMinimum()
    {
        int result = ProcurementQuantityMath.ReduceRequiredToFit(1, 1000f, 100, 10f);

        Assert.Equal(1, result);
    }

    [Fact]
    public void ReduceRequiredToFit_ReductionWouldGoBelowMinimum_ClampsToOne()
    {
        int result = ProcurementQuantityMath.ReduceRequiredToFit(2, 3000f, 1840, 1000f);

        Assert.Equal(1, result);
    }

    [Fact]
    public void ReduceRequiredToFit_NormalReduction_RemovesWholeUnits()
    {
        int result = ProcurementQuantityMath.ReduceRequiredToFit(10, 2500f, 2000, 100f);

        Assert.Equal(5, result);
    }

    [Fact]
    public void ReduceRequiredToFit_ZeroQuotaPerUnit_ReturnsOriginal()
    {
        int result = ProcurementQuantityMath.ReduceRequiredToFit(10, 2500f, 2000, 0f);

        Assert.Equal(10, result);
    }
}
