using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class MaterielAllowanceMathTests
{
    private static MaterielCatalog.Offer Offer(int maxPerOrder, MaterielAllowanceFormula formula)
    {
        return new MaterielCatalog.Offer(maxPerOrder, formula);
    }

    [Fact]
    public void ComputePeriodCap_ZeroBase_ReturnsZero()
    {
        var offer = Offer(0, MaterielAllowanceFormula.Bulk);

        Assert.Equal(0, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
    }

    [Fact]
    public void ComputePeriodCap_Bulk_MultipliesByBranchCount()
    {
        var offer = Offer(10, MaterielAllowanceFormula.Bulk);

        Assert.Equal(10, MaterielAllowanceMath.ComputePeriodCap(offer, 1));
        Assert.Equal(20, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
        Assert.Equal(30, MaterielAllowanceMath.ComputePeriodCap(offer, 3));
    }

    [Fact]
    public void ComputePeriodCap_Bulk_ZeroBranchesUsesAtLeastOne()
    {
        var offer = Offer(10, MaterielAllowanceFormula.Bulk);

        Assert.Equal(10, MaterielAllowanceMath.ComputePeriodCap(offer, 0));
    }

    [Fact]
    public void ComputePeriodCap_HighValue_UsesCertStepMultiplier()
    {
        var offer = Offer(10, MaterielAllowanceFormula.HighValue);

        // 10 * (1 + (2 - 1) * 0.5) = 15
        Assert.Equal(15, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
    }

    [Fact]
    public void ComputePeriodCap_SmallCaliberAmmo_UsesFactor()
    {
        var offer = Offer(10, MaterielAllowanceFormula.SmallCaliberAmmo);

        // ceil(10 * 2 * 1.5) = 30
        Assert.Equal(30, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
    }

    [Fact]
    public void ComputePeriodCap_LargeCaliberShell_UsesFactor()
    {
        var offer = Offer(10, MaterielAllowanceFormula.LargeCaliberShell);

        // ceil(10 * 2 * 0.5) = 10
        Assert.Equal(10, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
    }

    [Fact]
    public void ComputePeriodCap_UnknownFormula_FallsBackToBulk()
    {
        var offer = Offer(10, (MaterielAllowanceFormula)999);

        Assert.Equal(20, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
    }


    [Fact]
    public void ComputePeriodCap_HighValue_SingleBranch_UsesBase()
    {
        var offer = Offer(10, MaterielAllowanceFormula.HighValue);

        Assert.Equal(10, MaterielAllowanceMath.ComputePeriodCap(offer, 1));
    }

    [Fact]
    public void ComputePeriodCap_HighValue_MoreBranches_ScalesLinearly()
    {
        var offer = Offer(10, MaterielAllowanceFormula.HighValue);

        Assert.Equal(15, MaterielAllowanceMath.ComputePeriodCap(offer, 2));
        Assert.Equal(20, MaterielAllowanceMath.ComputePeriodCap(offer, 3));
    }

    [Fact]
    public void ComputePeriodCap_SmallCaliber_SingleBranch()
    {
        var offer = Offer(10, MaterielAllowanceFormula.SmallCaliberAmmo);

        // ceil(10 * 1 * 1.5) = 15
        Assert.Equal(15, MaterielAllowanceMath.ComputePeriodCap(offer, 1));
    }

    [Fact]
    public void ComputePeriodCap_LargeCaliber_SingleBranch()
    {
        var offer = Offer(10, MaterielAllowanceFormula.LargeCaliberShell);

        // ceil(10 * 1 * 0.5) = 5
        Assert.Equal(5, MaterielAllowanceMath.ComputePeriodCap(offer, 1));
    }
}
