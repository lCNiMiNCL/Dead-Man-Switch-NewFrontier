using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class ProcurementProgressMathTests
{
    [Fact]
    public void Remaining_PartiallyDelivered_ReturnsPositiveRemaining()
    {
        int result = ProcurementProgressMath.Remaining(10, 4);

        Assert.Equal(6, result);
    }

    [Fact]
    public void Remaining_FullyDelivered_ReturnsZero()
    {
        int result = ProcurementProgressMath.Remaining(10, 10);

        Assert.Equal(0, result);
    }

    [Fact]
    public void Remaining_OverDelivered_ClampsToZero()
    {
        int result = ProcurementProgressMath.Remaining(10, 12);

        Assert.Equal(0, result);
    }
}
