using DMSNF.ColonialOffice;

namespace DMSNF.Tests;

public class MaterielEconomyRatesTests
{
    [Fact]
    public void QuotaPerUnit_TechnicalDocuments_AppliesMultiplier()
    {
        float result = MaterielEconomyRates.QuotaPerUnit(100f, MaterielCatalog.CatTechnicalDocuments);

        Assert.Equal(110f, result, 4);
    }

    [Fact]
    public void QuotaPerUnit_TinyValue_HasMinimum()
    {
        float result = MaterielEconomyRates.QuotaPerUnit(0.01f, MaterielCatalog.CatRawMaterials);

        Assert.Equal(0.1f, result, 4);
    }

    [Fact]
    public void QuotaPerUnit_RareManufacturing_UsesReducedMultiplier()
    {
        float normal = MaterielEconomyRates.QuotaPerUnit(100f, MaterielCatalog.CatManufacturingEngineering, manufacturingRare: false);
        float rare = MaterielEconomyRates.QuotaPerUnit(100f, MaterielCatalog.CatManufacturingEngineering, manufacturingRare: true);

        Assert.Equal(110f, normal, 4);
        Assert.Equal(60f, rare, 4);
    }

    [Fact]
    public void MaxPerOrder_Ammo_AllowsLargeQuantities()
    {
        int result = MaterielEconomyRates.MaxPerOrder(1, MaterielCatalog.CatAmmo);

        Assert.Equal(7, result);
    }

    [Fact]
    public void MaxPerOrder_TechnicalDocuments_ClampedToHardMax()
    {
        int result = MaterielEconomyRates.MaxPerOrder(1, MaterielCatalog.CatTechnicalDocuments);

        Assert.Equal(2, result);
    }

    [Fact]
    public void MaxPerOrder_ExpensiveItem_ReturnsAtLeastOne()
    {
        int result = MaterielEconomyRates.MaxPerOrder(5000, MaterielCatalog.CatFoodAndDrug);

        Assert.Equal(1, result);
    }


    [Fact]
    public void MaxPerOrder_RawMaterials_UsesCategoryShareAndHardMax()
    {
        int result = MaterielEconomyRates.MaxPerOrder(1, MaterielCatalog.CatRawMaterials);

        // floor(360 * 0.22) = 79
        Assert.Equal(79, result);
    }

    [Fact]
    public void MaxPerOrder_Weapons_ClampedToHardMax()
    {
        int result = MaterielEconomyRates.MaxPerOrder(1, MaterielCatalog.CatWeapons);

        Assert.Equal(2, result);
    }

    [Fact]
    public void QuotaPerUnit_FoodAndDrug_AppliesMultiplier()
    {
        float result = MaterielEconomyRates.QuotaPerUnit(100f, MaterielCatalog.CatFoodAndDrug);

        Assert.Equal(125f, result, 4);
    }
}
