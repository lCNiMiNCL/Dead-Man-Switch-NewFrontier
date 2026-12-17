using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class ProcurementSuspensionRulesTests
{
    [Fact]
    public void IsDefaultActiveForQuadrum_DefaultedInCurrentQuadrum_ReturnsTrue()
    {
        bool result = ProcurementSuspensionRules.IsDefaultActiveForQuadrum(
            defaulted: true,
            defaultQuadrumKey: 55004,
            currentQuadrumKey: 55004);

        Assert.True(result);
    }

    [Fact]
    public void IsDefaultActiveForQuadrum_DefaultedInPreviousQuadrum_ReturnsFalse()
    {
        bool result = ProcurementSuspensionRules.IsDefaultActiveForQuadrum(
            defaulted: true,
            defaultQuadrumKey: 55003,
            currentQuadrumKey: 55004);

        Assert.False(result);
    }

    [Fact]
    public void IsDefaultActiveForQuadrum_NotDefaulted_ReturnsFalse()
    {
        bool result = ProcurementSuspensionRules.IsDefaultActiveForQuadrum(
            defaulted: false,
            defaultQuadrumKey: 55004,
            currentQuadrumKey: 55004);

        Assert.False(result);
    }
}
